# Brief: Agent tools (Phase 4)

- **Goal:** agents can, on request, analyse deployment and runtime errors, query the test database, analyse login problems in Azure and read selected Google Sheets, with existing CLIs wherever they fit and code only where none does.
- **Feeling:** "I want to be able to analyse errors on deployments." Supabase: "run queries on test DB, as part of development, on request." Azure tenant: "help me identify the login issues (analyse current users in resource group or tenant, etc.)." Google Sheets: "read files (not used by the app yet), to help me extract data or plan new features based on layout of sheets which are not currently used by the app."
- **Audience:** the owner, through agents (Claude Code, Copilot) on this PC; cloud setup is Phase 5.
- **Non-goals:** a `github` tool (`gh` already reads runs, job logs, issues and labels; checked live on this repo); app settings in `azure-app` (a Reader can't list them); any write to Azure, the tenant or Google; prod database access; cloud configuration (Phase 5); MCP servers (spec §2).
- **Source:** parent thread `20261201-agentic-workspace`, spec §8 and §11 Phase 4, revised by the grill in this session.

## Scope
| Tool | Need | Form | Auth |
|---|---|---|---|
| `gh` (registry entry only) | runs, deploy logs, issues, labels | existing CLI | existing `gh auth login` |
| `supabase` | SQL on the Supabase test project | pwsh script around `psql` in Docker | connection string in the tool's `.env` |
| `azure-app` | SWA / Function App status, App Insights logs in `rg-waaccount` | `az` recipes + login script | service principal: Reader on `rg-waaccount` + Log Analytics Reader |
| `azure-tenant` | users, guests, RBAC, directory roles, CA policies, admin auth methods, SWA role invitations | `az` + Microsoft Graph PowerShell recipes + login script | delegated device code, read scopes, no stored secret |
| `google-sheets` | list, tabs, read values or formulas of sheets shared with it | TypeScript CLI (Node 22) | service account, shared only on the chosen sheets |

Hard rule 4 gets a scoped exception: agents may read sheets shared with the `google-sheets` service account, read-only; their contents never go into repo files except as synthetic or anonymised data on request.

## Edge cases (AI-proposed, user-confirmed)
- Tool not configured, credential missing or expired (SP secret after 6 months) → exits with a pointer to its README; the agent reports it and never invents output.
- `supabase` prints host and project ref on every run and masks the password; queries run in a read-only transaction unless `-Write` is passed, which the agent uses only on the user's explicit request.
- Large output is capped by default (App Insights: last 24 h, 100 rows; SQL and sheets: 500 rows) and says it was truncated; wider ranges only on request.
- Sheet not shared with the service account → the tool names the email to share with. Tenant data that needs Entra ID P1 (CA policies, sign-in logs) → reported as unavailable, not guessed.

## Improvement assessment
- Spec §8 is outdated (`tools/` path, TypeScript for every tool, a `github` tool); this brief replaces it for Phase 4.
- Deploy runs warn about outdated actions (`actions/checkout@v3`, `azure/login@v1`, Node 20 deprecation) → deferred candidate.
