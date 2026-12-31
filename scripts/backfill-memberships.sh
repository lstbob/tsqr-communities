#!/usr/bin/env bash
# Copies the active memberships of autheo into CommunityMemberships.
# Re-runnable: rows that already exist (including rows that users changed) are left alone.
# Requires AUTHEO_DATABASE_URL and COMMUNITIES_DATABASE_URL (libpq connection URIs).
set -euo pipefail

: "${AUTHEO_DATABASE_URL:?AUTHEO_DATABASE_URL is required}"
: "${COMMUNITIES_DATABASE_URL:?COMMUNITIES_DATABASE_URL is required}"

rows="$(mktemp)"
trap 'rm -f "$rows"' EXIT

psql "$AUTHEO_DATABASE_URL" -qX -v ON_ERROR_STOP=1 -c "\copy (
  SELECT user_id, community_id, joined_at
  FROM community_memberships
  WHERE left_at IS NULL
) TO '$rows' WITH (FORMAT csv)"

psql "$COMMUNITIES_DATABASE_URL" -qXAt -v ON_ERROR_STOP=1 <<SQL
BEGIN;
CREATE TEMP TABLE membership_import (
    user_id UUID NOT NULL,
    community_id INTEGER NOT NULL,
    joined_at TIMESTAMPTZ NOT NULL
) ON COMMIT DROP;
\copy membership_import FROM '$rows' WITH (FORMAT csv)
SELECT 'Skipped (community does not exist): ' || COUNT(*)
FROM membership_import i
WHERE NOT EXISTS (SELECT 1 FROM Communities c WHERE c.Id = i.community_id);
WITH copied AS (
    INSERT INTO CommunityMemberships (UserId, CommunityId, JoinedAt, ActivatedAt)
    SELECT i.user_id, i.community_id, i.joined_at, i.joined_at
    FROM membership_import i
    JOIN Communities c ON c.Id = i.community_id
    ON CONFLICT (UserId, CommunityId) DO NOTHING
    RETURNING 1
)
SELECT 'Copied: ' || COUNT(*) FROM copied;
COMMIT;
SQL
