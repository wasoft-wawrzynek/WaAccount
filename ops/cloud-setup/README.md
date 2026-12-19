# Cloud setup

Prepares a Claude Code cloud environment (claude.ai/code, also from the phone) so an agent can run a Fix thread on this repo: code, `dotnet test` incl. `Category=Db`, `npm test`, `npm run lint`, `npm run build`, push to a branch, PR. It is an operator tool for you: you create the environment and paste the script by hand.

The repo will be public. Nothing here or in the environment settings is a secret: the cloud runs on synthetic data only, and the tools that need credentials (`supabase`, `azure-app`, `azure-tenant`, `google-sheets`) are not available there. `gh` works through the platform's GitHub proxy without a token.

## What is installed and why
| Part | Source | Why |
|---|---|---|
| .NET 9 SDK | `setup.sh`, Microsoft's `dotnet-install.sh` into `/usr/share/dotnet` | the image has no .NET; the backend and its tests need it |
| PowerShell 7.5 | `setup.sh`, `dotnet tool install PowerShell` (NuGet) | repo scripts (`dev-up`, agent tools) are `pwsh`; pinned to 7.5 because 7.6 needs .NET 10 |
| `postgres` password `postgres` | `setup.sh` | `Category=Db` tests log in over TCP, as in CI; a throwaway VM with synthetic data, so not a secret |
| Postgres running | `session-start.sh`, a `SessionStart` hook in `.claude/settings.json` | the environment snapshot keeps files, not running processes |
| Node 22, Postgres 16, `gh`, Docker | the cloud image | `setup.sh` only checks Node and Postgres are there |

`session-start.sh` does nothing unless `CLAUDE_CODE_REMOTE=true`, so local sessions are unaffected.

## Create the environment
1. claude.ai/code → environments → new environment for this repo.
2. **Network access:** Limited (the default). If `setup.sh` fails at the .NET step, add the domains the error points to (`dot.net`, `builds.dotnet.microsoft.com`) and run it again.
3. **Environment variables** (none is a secret; they are not masked):
   ```
   WAACCOUNT_TEST_DB=Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres
   WAACCOUNT_TEST_DB_REQUIRED=true
   ```
   The second one makes `Category=Db` tests fail, not skip, when Postgres is down, as in CI.
4. **Setup script:** paste the whole of `setup.sh`. Never add a secret to it or to the variables.

## Re-paste after a change
`setup.sh` carries `SETUP_VERSION=<date>`; bump it with every change. The script writes it to `/etc/waaccount-cloud-setup-version`, and at session start the hook compares it with the repo copy. On a mismatch the agent sees a "Cloud setup MISMATCH" line and asks you to paste the current file again.

## When it fails
- Setup fails and names the part (`[waaccount-setup] FAILED: ...`); nothing half-built is cached. Fix the cause (usually a domain in the network allowlist) and run it again.
- "Postgres did NOT start" at session start: the `Category=Db` tests will fail; ask the agent to run `service postgresql status`.
