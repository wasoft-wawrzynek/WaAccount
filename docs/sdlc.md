# Development process

How a change to WaAccount is planned, built, checked, shipped and recovered. Each line names one element and links to where it is defined. Humans and AI agents follow the same process.

## Work items
- **Thread:** every piece of work is a folder `work/<yyyymmdd>-<slug>/` that the Orchestrator moves from stage to stage: [orchestrator.md](../.agents/orchestrator.md).
- **Tracks:** Full (discovery, UX, plan, implement, verify, close) for new features, Lite (no UX) for clear intent, Fix for one bug; the owner picks one at start: [workflow.md](../.agents/workflow.md).
- **Stages:** one session per stage or task, run by one persona (Analyst, UX Designer, Architect, Developer, QA/Reviewer) with a fixed output file: [personas](../.agents/personas/).
- **Go gate:** code changes start only after the owner's explicit go on the session's opening summary; the owner's commit or next `continue`, not a status in the files, accepts the result: [AGENTS.md](../AGENTS.md).

## Records
- **Open work:** `state.md`, `decisions.md`, `01-brief.md`, `03-plan.md`, `04-task-NN.md` and `05-review.md` in the thread folder, local and git-ignored, deleted at close; in a cloud session committed on the thread's branch instead: [.agents/workflow.md](../.agents/workflow.md).
- **Lasting decisions:** kept in the document they concern (rules, docs, READMEs) as a short "why"; only fundamental, app-wide ones become numbered ADRs: [docs/adr/](adr/README.md).
- **Backlog:** GitHub issues only, created for the findings the owner picks and closed by the PR that fixes them; what gets no issue is not recorded: [Backlog](../.agents/workflow.md#backlog). A thread on an issue moves its Status on GitHub by itself: In progress at start, In review when the work is ready, Done at merge ([Issue status](../.agents/workflow.md#backlog)).

## Branches and pull requests
- **Flow:** feature branch → pull request to `main` → merge by the owner → deploy. No direct push to `main`, no force-push: [git.md](../.agents/rules/git.md).
- **Enforcement:** a ruleset on `main` with no bypass blocks deletion and force-push, requires a pull request (0 approvals, squash merge only) and the `check` status check from `pr-no-thread-files.yml`; Copilot reviews every push. The backend, frontend and E2E checks are not required, because they run only when their files change and a docs-only PR would wait for them forever: look at them before merging. On the owner's machine Claude Code also asks before every git command that saves changes (`commit`, `push` and `switch` through the git-ignored `.claude/settings.local.json`, so cloud sessions run them without a prompt) and everywhere refuses a push to `main` or a force-push (`.claude/settings.json`).
- **PR checks** ([architecture.md](architecture.md#cicd-githubworkflows)):

| Check | Workflow | Runs on PRs touching |
|---|---|---|
| Backend build, unit tests, `Category=Db` tests on a Postgres service | `pr-backend-tests.yml` | `app/api/**`, the workflow |
| Frontend lint, tests, build on Node 22 | `pr-frontend-tests.yml` | `app/ui/**`, the workflow |
| Playwright smoke test on the local stack | `pr-e2e-tests.yml` | `app/ui/**`, `app/api/**`, `app/local-stack/**`, the workflow |
| No thread folder (`work/`) left in the PR head; a notice when its commits touched `work/` (squash merge) | `pr-no-thread-files.yml` | every PR, any base branch |

## Tests
- **TDD:** red on an assertion, then green, then refactor; each task declares its test scope in `03-plan.md`: [testing.md](../.agents/rules/testing.md).
- **Layout:** one test project per module (`app/api/WaAccount.*.Tests`); Vitest unit and component tests in `app/ui/`; a Playwright smoke test over all four modules.
- **Real Postgres only where it proves something** (SQL translation, constraints, migrations): skipped locally without a database and reported as not verified, required in CI: [local-development.md](local-development.md#a3-using-it-for-tests).
- **Verify stage:** QA/Reviewer reruns the touched suites and clicks through the UI before close; existing tests are never edited to make them pass: [qa-reviewer.md](../.agents/personas/qa-reviewer.md).

## Deploy
- **Production:** a merge to `main` deploys. `deploy-swa.yml` migrates the three databases and deploys the UI and Api; `deploy-schedules.yml` deploys the timer host: [architecture.md](architecture.md#runtime).

## Data, secrets and backup
- **Synthetic data only:** development, tests, CI and agents use the local stack (Docker Postgres with seed scenarios, fake Google, email and NBP); agents never read or write production data: [local-development.md](local-development.md). One exception: agents may read Google Sheets shared with the `google-sheets` service account, read-only, and never copy their contents into the repo except as synthetic or anonymised data: [.agents/tools/README.md](../.agents/tools/README.md).
- **Real services:** the IDE run against real integrations is for the owner only: [local-development.md](local-development.md#option-b-regular-ide-run-real-services).
- **Secrets:** production keys, connection strings and personal or client data (invoice seller, buyer and recipient) are secrets in the GitHub `PROD` environment, because run logs print variables in plain text; ids and other harmless values are variables. The deploy workflows pass them to Azure. The local stack needs none, and `local.settings.json` is git-ignored.
- **Backup and restore:** `db-backup.yml` dumps the production module schemas monthly to a private Google Drive folder and keeps the newest 12; restore is a manual, documented step: [ops/db-backup/README.md](../ops/db-backup/README.md).

## AI agents and human gates
- **Agents** (Claude Code, GitHub Copilot) read [AGENTS.md](../AGENTS.md) and `.agents/`; each session acts as one persona and loads only its stage's files. `CLAUDE.md` is the import line `@AGENTS.md`, not a sentence pointing at it, so Claude Code loads it into every session; Copilot gets a pointer in `.github/copilot-instructions.md`.
- **The owner decides:** the track, the go before implementation, every commit and push on a local machine (a cloud session commits and pushes to its thread's branch on its own), every merge, which findings become issues, and operator tasks such as secrets and checking backups ([ops/](../ops/)).
- **Agents never:** merge, push to `main`, touch production data (except reading shared Google Sheets, above), or invent the output of a tool they cannot reach.
- **Cloud sessions:** a Claude Code cloud session (also from the phone) runs threads of any track, over several sessions on one branch, chosen with the owner at start, that carries the thread folder until close; it runs the tests, pushes the branch and opens a PR that the owner squash-merges, with no secret in the repo or the environment: [ops/cloud-setup/](../ops/cloud-setup/README.md).
- **Agent tools:** agents reach GitHub runs, the test database, Azure, the tenant and Google Sheets only through the tools in [.agents/tools/](../.agents/tools/README.md), read-only unless the user asks for a test-database write.
