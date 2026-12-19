# supabase

Runs SQL on the Supabase **test** project, for development on request. `psql` runs in a `postgres:17-alpine` container, so the only thing needed is Docker. Shared rules for every tool: [../README.md](../README.md).

## Setup (owner, once)
1. Copy `.env.example` to `.env` in this folder. The `.env` is git-ignored.
2. Set `SUPABASE_CONNECTION` to the test project's connection string, in the same Npgsql form as `WAACCOUNT_TEST_DB_CONNECTION` (`ops/reset-test-db`). Use the session pooler (Supabase: Connect → Session pooler). Never use the production project.
3. Check it: `./.agents/tools/supabase/query.ps1 'select current_database()'`. The `Target:` line must show the test project's ref.

## Cloud setup
Not available in a cloud session (`CLAUDE_CODE_REMOTE=true`). `SUPABASE_CONNECTION` holds the test project's password. The cloud environment holds no secret, because the repo will be public and environment variables are not masked ([ops/cloud-setup/](../../../ops/cloud-setup/README.md)). For `Category=Db` tests, the cloud has its own local Postgres (`WAACCOUNT_TEST_DB`). Anything that needs the Supabase test project runs in a local session.

## Use
```
./.agents/tools/supabase/query.ps1 'select * from mortgage.installments limit 5'
./.agents/tools/supabase/query.ps1 -File ./.local/query.sql
./.agents/tools/supabase/query.ps1 -File ./.local/fix.sql -Write   # only on the user's explicit request
./.agents/tools/supabase/query.ps1 '<sql>' -MaxRows 2000            # wider output, only on request
```

- **Target line:** every run prints the host, database, user, project ref and mode, with the password masked. Check the ref before you trust a result.
- **Read-only by default:** all of the input runs in one transaction, which is read-only unless you pass `-Write`. A refused write fails with `cannot execute … in a read-only transaction`. Nothing is committed when any statement fails, with or without `-Write`. Statements that can't run inside a transaction (`VACUUM`, `CREATE INDEX CONCURRENTLY`) are not supported.
- **Output:** tab-separated, with a header line and a `(N rows)` footer for each result set. Each result set shows at most 500 rows. When it is cut, a `[truncated] showed 500 of N rows` line comes before the footer.
- **Exit codes:** `0` = success. `2` = not configured, Docker missing or not running, or the connection failed. `3` = an SQL error. On any failure an `[x]` line goes to stderr.
- **Resetting the data:** the test DB holds only the synthetic seed. `ops/reset-test-db` restores it, and the owner runs that script, not agents. That is why no snapshot is taken before a `-Write` run, DDL included.

## Why
- **`psql` in Docker, not own code:** `psql` is maintained and agents know it well. The image is the one `ops/db-backup` already uses.
- **Read-only through `SET TRANSACTION READ ONLY` in a single transaction, not `PGOPTIONS`:** this works through Supabase's pooler, and a failed write leaves nothing behind. The guard prevents accidents. It is not a security boundary, because the connection user can write.
- **A localhost host is rewritten to `host.docker.internal`,** so the local stack's Postgres (port 5433) can stand in for tests of the tool itself.
