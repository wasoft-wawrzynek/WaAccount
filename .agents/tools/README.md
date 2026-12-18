# Agent tools

Tools agents use on request to look at things outside the repo: deploy runs, the test database, Azure, the tenant, Google Sheets. Existing CLIs come first (`gh`, `az`, Graph PowerShell, `psql`): they are maintained, documented and known to agents. Own code exists only where nothing fits.

## Rules for every tool
- **Read-only by default.** No tool writes to Azure, the tenant or Google. `supabase` writes only with `-Write`, which an agent passes only on the user's explicit request.
- **No production data.** The exception is Google Sheets: agents may read sheets that have been shared with the `google-sheets` service account. Their contents go into repo files only as synthetic or anonymised data, and only on request (`AGENTS.md` hard rule 4).
- **Config:** each tool keeps its config in its own git-ignored `.env`, with variables prefixed by the tool's name. A committed `.env.example` lists them. Credential files (for example the Google key JSON) live outside the repo, and `.env` holds their path.
- **Unconfigured or expired** (a missing `.env`, or a service principal secret past its 6 months) → the tool exits with a pointer to its README. The agent reports this and never invents output (hard rule 7).
- **Output is capped:** 100 rows over the last 24 h for App Insights, 500 rows for SQL and sheets. A truncated result says so. Wider ranges only on request.

## Registry
| Tool | Use it for | Form | Auth | Status |
|---|---|---|---|---|
| `gh` | workflow runs, deploy and test logs, issues, labels | existing CLI, recipes below | `gh auth login` (the owner's) | ready |
| [`supabase`](supabase/README.md) | SQL on the Supabase **test** project | pwsh around `psql` in Docker | connection string in `.env` | ready |
| [`azure-app`](azure-app/README.md) | SWA and Function App status, App Insights logs in `rg-waaccount` | `az` recipes + login script | service principal: Reader on `rg-waaccount` + Log Analytics Reader | ready |
| [`azure-tenant`](azure-tenant/README.md) | users, guests, RBAC, directory roles, CA policies, admin auth methods, lockout check, SWA users with roles | `az` + Microsoft Graph PowerShell recipes + login script | the owner's delegated device code, Graph read scopes, no stored secret | ready |
| [`google-sheets`](google-sheets/README.md) | list shared sheets, their tabs, values or formulas of a range | TypeScript CLI (Node 22, `tsx`) | service account with read-only scopes, shared only on chosen sheets | ready |

Why each choice was made:
- **`gh`, not an own `github` tool:** `gh` already reads runs, full and failed job logs, issues and labels.
- **The two Azure tools never share a login:** each login script sets its own `AZURE_CONFIG_DIR` under `.local/`. This keeps the owner's delegated login out of `azure-app`.
- **`azure-tenant` signs in as the owner, by device code:** reading the directory needs rights a stored secret would keep forever. Graph gets read scopes only. `az` keeps the owner's rights, so Claude Code asks before any `az` verb that changes things (`.claude/settings.json`).
- **`azure-app` uses a Reader service principal:** it can't change anything. App settings are out of reach, because listing them needs a write-level action.
- **`google-sheets` is own code:** no CLI fits, and the app's OAuth token is far too broad. A service account sees only the sheets that are shared with it.

## gh recipes
Run from the repo root; `gh` picks the repo from the git remote. All are read-only.

| Need | Command |
|---|---|
| Latest runs | `gh run list --limit 10` |
| Runs of one workflow | `gh run list --workflow deploy-swa.yml --limit 5` |
| Failed runs | `gh run list --status failure --limit 10` |
| Run summary: jobs, annotations, warnings | `gh run view <run-id>` |
| Logs of failed steps only | `gh run view <run-id> --log-failed` |
| Full log of a run or one job | `gh run view <run-id> --log` / `gh run view --job <job-id> --log` |
| Open issues, optionally by label | `gh issue list --limit 20 [--label <label>] [--state all]` |
| One issue with labels | `gh issue view <n> --json number,title,state,labels,body` |
| Labels | `gh label list --limit 100` |

Job ids of a run, for `--job`:
```
gh run view <run-id> --json jobs --jq '.jobs[] | "\(.databaseId) \(.name) \(.conclusion)"'
```

- **Log retention:** GitHub keeps run logs for 90 days. For an older run, `--log` and `--log-failed` fail with `log not found`. That is a gap at GitHub, not in `gh`: say so, and don't guess what the log contained.
- **Full logs are long:** a deploy run is about 1,500 lines. Filter them (`grep -i error`, `tail`) rather than reading the whole log into context.
- **Annotations:** `gh run view` lists deprecation warnings that never fail a run, such as outdated actions. Check them when you analyse a deploy.
