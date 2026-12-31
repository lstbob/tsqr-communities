# tsqr-communities

The registry of communities and their geography (Country → City → Neighbourhood → Community). It also owns the membership: which user belongs to which community.

## Copy the existing memberships from autheo

`scripts/backfill-memberships.sh` copies the active memberships of autheo into `CommunityMemberships`. Members who joined before version 0.1.7 then see their community in the membership list, and they can leave it.

When to run it: one time for each environment that has members from before version 0.1.7. Do it after the `migrate` service of `tsqr-deploy` created the table `CommunityMemberships`.

```bash
AUTHEO_DATABASE_URL="postgresql://<user>:<password>@localhost:5432/tsqr_autheo" \
COMMUNITIES_DATABASE_URL="postgresql://<user>:<password>@localhost:5432/tsqr_communities" \
bash scripts/backfill-memberships.sh
```

- The script needs `psql`.
- A second run changes nothing. A membership that a user changed in the meantime stays as it is.
- The script skips a membership when its community does not exist, and it prints the number of skipped rows.
- The script writes no event, because autheo has these memberships already.
