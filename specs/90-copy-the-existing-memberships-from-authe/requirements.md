# Requirements

- REQ-1 (event): When the backfill script runs, the backfill script shall create in CommunityMemberships one joined membership for each autheo community membership that has no left_at and whose community exists.
- REQ-2 (ubiquitous): The backfill script shall set JoinedAt and ActivatedAt of each membership that it creates to the joined_at of the autheo row.
- REQ-3 (unwanted): If an autheo community membership has a left_at, then the backfill script shall create no membership for it.
- REQ-4 (unwanted): If the community of an autheo community membership does not exist in Communities, then the backfill script shall skip that row and print the number of skipped rows.
- REQ-5 (unwanted): If a membership for the same user and community already exists in CommunityMemberships, then the backfill script shall leave that row unchanged.
- REQ-6 (event): When the backfill script runs again on data that it has already copied, the backfill script shall change no row.
- REQ-7 (ubiquitous): The backfill script shall write no outbox message.
- REQ-8 (ubiquitous): The backfill script shall create memberships that GET /api/communities/memberships/me lists with the community marked active and that the member can leave.
- REQ-9 (unwanted): If AUTHEO_DATABASE_URL or COMMUNITIES_DATABASE_URL is not set, then the backfill script shall exit with a non-zero status and change no row.
- REQ-10 (ubiquitous): The backfill script shall be described in README.md with when to run it and an example command.
