# Spec: Agentic Workspace for WaAccount

## 1. Goal
A repeatable, AI-agnostic workflow in which an **Orchestrator** guides each piece of work from loosely stated intent ("feeling"), through deliberate requirements gathering and UX, to TDD implementation verified on a fully local stack. Every stage needs explicit human approval. Context carries over between sessions, personas and devices through concise files.

## 2. Scope
**In:** process (orchestrator, personas, tracks, templates, grill procedure), coding rules, thread and backlog storage, local dev stack with fakes and synthetic seeds, test infrastructure, per-integration CLI tools, CI hygiene and monthly prod backup, cloud environment setup, cleanup of obsolete tooling, GitHub labels.
**Out:** native slash commands and custom agents per AI tool, MCP servers, auto-commit/merge/push, any agent access to production data, Supabase features beyond Postgres.

## 3. Decisions
| # | Decision |
|---|---|
| D1 | Canonical content in `AGENTS.md` + `.agents/` (plain Markdown). `CLAUDE.md` and `.github/copilot-instructions.md` are one-line pointers. Targets: Claude Code and Copilot (VS Code); manual prompts are enough. |
| D2 | Orchestrator = in-session dispatcher: reads thread state, picks the next step, loads the persona file and acts as that persona. No dependency on subagents. Manual persona invocation is allowed: Orchestrator loads state, then hands over. |
| D3 | Personas: Orchestrator, Analyst, UX Designer, Architect, Developer, QA/Reviewer. |
| D4 | Tracks **Full / Lite / Fix**, proposed at thread start and approved by the user. Skipped stages are logged in `decisions.md`. |
| D5 | One task = one session. A session never ends without an updated `state.md`. |
| D6 | Every stage ends `awaiting-approval`. `continue` alone never approves: Orchestrator shows a 10–20 line summary and asks. |
| D7 | `continue` = the active thread with the newest `updated:`. The session opens with one line: thread, stage, status. |
| D8 | `work/` is tracked in git (multiple threads per branch, device hopping) and removed at Close. CI is the safety net. |
| D9 | Backlog in `docs/deferred/`. At Close the user picks which items become GitHub issues. Each item lives in exactly one place; once it is an issue, the file is replaced by a link in the index. |
| D10 | All files in English. Conversation in the user's language. |
| D11 | UX output: text + ASCII by default; static HTML mockup (Tailwind CDN) when appearance matters; 2–3 variants when intent is vague. Mobile-first. |
| D12 | TDD: red (fails on an assertion, not on compilation) → green → refactor. Default to fakes, mocks and stubs. Real Postgres only where it proves something (LINQ→SQL, constraints, migrations). |
| D13 | Test scope declared per task in `plan.md`, derived from the touched paths. Pure visual UI changes: no new test; lint, build and QA before/after screenshots. |
| D14 | Opportunistic improvements, readability and structure included, are allowed in the same area with no external contract change. Larger ones become a separate **tidy-first** task; anything else goes to deferred. |
| D15 | Git (local): read-only by default. State-changing commands only on an explicit user request in the session, enforced in Claude via `ask` in `.claude/settings.local.json`. Cloud: at session end the agent asks where to push (proposes the branch the user indicated); never `main`, never force-push. |
| D16 | Tools are independent TS CLIs in `tools/<name>/`, each with `README.md`, `.env.example` and a git-ignored `.env`. Config: **tool-prefixed env vars → own `.env`**. No shared config. |
| D17 | Synthetic data only, everywhere the agent can reach (local, cloud, Supabase test project). The Supabase test project is wiped and reseeded once, by the user. |
| D18 | `supabase` tool is **local only**: the cloud proxy blocks Postgres TCP (verified on ports 5432 and 6543). In the cloud the agent uses local Postgres with the same seeds. |
| D19 | `azure-app`: service principal with client secret (6-month expiry), **Reader scoped to the app's resource group** + Log Analytics Reader; app setting values masked by default. `azure-tenant`: **delegated login** (`az login` / device code), no stored secret, Graph read-only. |
| D20 | Scripts in **PowerShell 7 (`pwsh`)**. Local DB via **Docker Desktop** (`docker compose`). |
| D21 | **Grill** procedure (`.agents/skills/grill.md`): one question at a time, each with a recommendation; challenge doubtful requirements; check the code before asking; stop when the decision tree is closed. Mandatory for Analyst; used by UX when intent is vague and by Architect for real trade-offs; available on demand ("grill me on X"). |
| D22 | Labels: types `bug`, `enhancement`, `refactor`, `tech-debt`; `module:*` (app sections, existing); `layer:ui|api|db|infra`; `size:S|M|L`. GitHub default labels are deleted. |
| D23 | Prod backup stays: `ops/db-backup/` + monthly GitHub Actions `pg_dump` of the module schemas to a private Google Drive folder (unencrypted), newest 12 kept, never a GitHub artifact. Restore-to-test removed. |
| D24 | Postman deleted. `GoogleApiAuth` moved to `ops/google-oauth/` (it feeds the app's refresh token, not the agent). |

## 4. Process
**Thread folder:** `work/<yyyymmdd>-<slug>/`

| # | Step | Persona | Reads | Writes | Limit |
|---|---|---|---|---|---|
| 0 | Start | Orchestrator | `work/*/state.md`, deferred index | `state.md` (track + reason) | ~15 lines |
| 1 | Discovery | Analyst (**runs grill**) | state, related deferred item or issue, code (skim) | `brief.md`: goal, feeling, audience, non-goals, AI-proposed edge cases | 1 screen |
| 2 | UX | UX Designer | state, brief, `rules/ux.md`, current screenshots | `ux.md`: flow, states (empty/loading/error), ASCII, en/pl copy; optional `mockups/*.html` | 1 screen + mockups |
| 3 | Plan | Architect | state, brief, ux, code, layer rules | `plan.md`: decisions, contracts, tasks (goal, files, **test scope**), tidy-first tasks, module health | 1 screen |
| 4…n | Implement | Developer | state, own task, code, layer rules + `testing.md` | code + tests; `tasks/NN.md` (what was done, red/green evidence, deviations, deferred candidates) | ~10 lines |
| n+1 | Verify | QA/Reviewer | whole thread, diff, all rules | `review.md`: full runs of touched suites, click-through, before/after screenshots, findings, deferred candidates | ~20 lines + shots |
| n+2 | Close | Orchestrator | state, decisions, deferred candidates | `docs/deferred/*`, optional `docs/decisions/*` (3–5 lines), user-picked issues, **then deletes the thread folder** | item 3–6 lines |

- `state.md` (overwritten): track, stage, status `in-progress|awaiting-approval|approved|closed`, next step, `updated`.
- `decisions.md` (append-only): one line per decision + half-sentence reason.
- Chat summary for approval: 10–20 lines.
- **Lite:** 0 → 1+3 in one session (`brief.md` + `plan.md`) → 4…n → n+1 → n+2.
- **Fix:** 0 → one Developer session (diagnosis, red, fix, verify; `tasks/01.md` 10–20 lines incl. root cause) → Close (usually the same session).
- **Abandon:** Close without code (rescue deferred items and issues, delete the folder).
- **Session overflow:** stop at green (or a documented red), record the stopping point, propose a split.
- **Context economy:** each persona reads only state + its stage inputs + its rules.

## 5. Backlog and improvements
- Deferred item (3–6 lines): title, concrete **why**, where, size, suggested track, source thread. Dedupe against the index first; one problem = one item.
- Each persona must state its improvement assessment ("nothing found" is allowed, but explicit).
- Optional **audit** thread (Lite) produces deferred items only.
- A merged PR uses `Closes #N`; a deferred file is deleted in the same change that resolves it.

## 6. Quality rules
- `.agents/rules/{general,backend,frontend,testing,ux,git}.md`, seeded by merging both current `copilot-instructions.md` files (union). `ux.md` starts with mobile-first; the first UX stage extracts further conventions from the current UI for approval.
- Rules grow only with approval: after a correction, the agent proposes a one-line rule at session end.
- No editing or deleting existing tests to make them pass; a test believed wrong is reported with a reason.
- "Verify" = all suites of the touched areas (`dotnet test` per project, `npm test`, `npm run lint`, `npm run build`). Skipped DB tests are reported as **not verified**.

## 7. Local stack
- `docker-compose.yml`: Postgres 16. EF migrations + **synthetic seed scenarios** (`empty`, `default`, more as needed), generated by AI in Phase 2.
- `ExternalServices__Mode=Fake` switches DI to fakes behind existing seams: `IEmailService`, `IGoogleDriveService`, `IGoogleSheetService`, `INbpExchangeRateClient` (deterministic rates). Emails and PDFs go to `.local/outbox/`.
- **Tidy-first:** `Degiro/Commands/ExportYearSummaryCommand.cs` builds the Google client inline. Extract it behind `IGoogleDriveService` before the fakes can cover it.
- Auth: SWA CLI emulator + `DisableAuthentication`.
- `scripts/dev-up.ps1 [-Seed <scenario>]` / `scripts/dev-down.ps1`: DB → migrate → seed → Functions → Vite → SWA.
- FE: add `@testing-library/react`, `jsdom`; Playwright for QA click-through and screenshots.
- DB tests: `[Trait("Category","Db")]`, connection from env. The same suite runs locally (Docker), in the cloud (native Postgres) and in CI (service container).

## 8. Tools (`tools/<name>/`, registry in `tools/README.md`)
| Tool | Capabilities | Auth | Cloud |
|---|---|---|---|
| `github` | Actions runs and job logs, read issues, create issues with labels, manage labels | fine-grained PAT (actions:read, issues:rw) | network secret |
| `supabase` | SQL and schema on the **test** project | connection string | **local only** (D18) |
| `azure-app` | App Insights/Functions logs, status, app settings (masked) | SP + secret, RG-scoped Reader | env vars |
| `azure-tenant` | users and guests, directory roles, RBAC, CA policies, admin auth methods, `lockout-check` | delegated device code | per-session login |
| `google-sheets` | read the listed sheets | service account shared on those sheets only | env var |

If a tool is not configured or unreachable, it exits with a pointer to its README. The agent reports this and never substitutes invented data.

## 9. Cloud
- Environment setup script: `pwsh`, .NET 9, Node 22, Postgres 16 (native), Playwright deps.
- Only the tools you need there get configured: tokens as network secrets, the rest as tool-prefixed env vars.
- Session end: ask where to push; `main` is blocked.

## 10. Edge cases
- `continue` with no active thread → list in-progress threads and top deferred items; no guessing.
- Wrong thread picked → the user names the right one; `updated` changes only on real work.
- Stage rejected → stays `awaiting-approval`; revise and re-summarize.
- Requirements change mid-implementation → return to the earliest affected stage, log it, mark the affected tasks as invalidated.
- Same thread on two devices → normal git conflict; resolve `state.md` manually.
- Closed but undeleted thread → CI fails. Idle > 30 days → CI warning and an Orchestrator prompt at session start.
- Pure visual change → no red test; screenshots are the evidence.
- DB unavailable → DB tests skipped and reported as not verified.
- Tool unconfigured or unreachable → report and continue without that data.
- Secrets in tool output → masked; unmasking only on an explicit request.
- Persona invoked manually → allowed; the result still needs approval.
- Monthly backup fails → GitHub's standard failure email.

## 11. Rollout and files
Each phase is a **Lite** thread in the new process (Phase 1 is bootstrapped by hand).

**Phase 1: Foundation**
- add: `AGENTS.md`, `CLAUDE.md`, `.agents/orchestrator.md`, `.agents/workflow.md`, `.agents/personas/{analyst,ux-designer,architect,developer,qa-reviewer}.md`, `.agents/skills/grill.md`, `.agents/templates/{state,brief,ux,plan,task,review,decisions,deferred-item}.md`, `.agents/rules/{general,backend,frontend,testing,ux,git}.md`, `.claude/skills/grill/SKILL.md` (pointer), `.claude/settings.local.example.json` (`ask` list), `work/README.md`, `docs/deferred/README.md`, `docs/decisions/README.md`
- change: `.github/copilot-instructions.md` (→ pointer), `.gitignore` (`tools/*/.env`, `.local/`)
- delete: `api/.github/copilot-instructions.md` (merged), `tools/postman/`
- move: `tools/google/GoogleApiAuth` → `ops/google-oauth/`; `tools/supabase` → `ops/db-backup/` (restore-to-test removed)
- GitHub: create `refactor`, `tech-debt`, `layer:*`, `size:*`; delete the default labels (`documentation`, `duplicate`, `good first issue`, `help wanted`, `invalid`, `question`, `wontfix`)

**Phase 2: Local stack**
- tidy-first: extract the Google client from `ExportYearSummaryCommand`
- add: `docker-compose.yml`, `scripts/dev-up.ps1`, `scripts/dev-down.ps1`, seed scenarios, fakes + `ExternalServices:Mode` wiring in module `Extensions/`, Playwright config, `ops/reset-test-db.ps1`
- change: `ui/package.json`, `ui/vite.config.ts`, `api/WaAccount.Api/local.settings.example.json`, `api/WaAccount.Schedules/local.settings.example.json`
- **manual (user):** run `ops/reset-test-db.ps1` against the Supabase test project

**Phase 3: CI**
- add: `.github/workflows/work-hygiene.yml`, `.github/workflows/pr-frontend-tests.yml`, `.github/workflows/pr-e2e-tests.yml`, `.github/workflows/db-backup.yml`, `ops/db-backup/backup-db.ps1`, `ops/db-backup/upload-backup.ps1`
- change: `.github/workflows/pr-backend-tests.yml` (Postgres service, `Db` category)
- **manual (user):** add `DB_BACKUP_CONNECTION_STRING` and `DB_BACKUP_FOLDER_ID` to the PROD environment

**Phase 4: Tools** (`github` first, the rest by need)
- add: `tools/README.md`, `tools/{github,supabase,azure-app,azure-tenant,google-sheets}/{README.md,.env.example,package.json,src/}`
- **manual (user):** create the PAT, the RG-scoped SP for `azure-app`, the Google service account and share the sheets with it

**Phase 5: Cloud**
- environment setup script and variables (outside the repo); a "Cloud setup" section in each tool README
- acceptance: one full **Fix** thread run from the phone

**Phase 6: Test migration**
- deferred items for InMemory test classes worth moving to Postgres

## 12. To verify during rollout
- Copilot in VS Code picks up `AGENTS.md` (setting `chat.useAgentsMdFile`); otherwise the pointer in `copilot-instructions.md` covers it (Phase 1).
- `pwsh` + Postgres install inside the cloud setup script (Phase 5).
- Device-code login for `azure-tenant` works from a cloud session on the phone (Phase 4/5).
