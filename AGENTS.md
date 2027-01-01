# WaAccount – Agent Guide

Personal accounting app: Azure Functions API (.NET 10) + React/Vite UI, Postgres (Supabase) with one schema per module.

## Repo map
What the app does per module, its runtime and CI/CD: `docs/architecture.md`. Running it locally: `docs/local-development.md`. The development process on one screen: `docs/sdlc.md`.

- `app/` – the application
  - `app/api/WaAccount.Api.sln` – backend solution
    - Modules: `WaAccount.{Invoices,Degiro,Investments,Mortgage}`, self-contained incl. their HTTP functions, each with `.Database` (EF Core, not Invoices) and `.Tests`
    - Hosts: `WaAccount.Api` (HTTP, composes the modules) and `WaAccount.Schedules` (timer functions)
    - `WaAccount.Common` – shared auth, middleware, currency, DI extensions
  - `app/ui/` – React + TypeScript; feature code in `app/ui/src/modules/{invoices,degiro,investments,mortgage}`
  - `app/email-templates/` – source copies of the Resend invoice email templates (pasted into Resend by hand)
  - `app/local-stack/` – Docker Compose file and `dev-up`/`dev-down` scripts (`docs/local-development.md`)
- `.agents/` – the agent workflow: orchestrator, personas, rules, templates; `.agents/tools/` – tools agents use on request (GitHub runs, test DB, Azure, tenant, Google Sheets), registry in its README
- `ops/` – manual operator tools, each with its own README (not used by agents)
- `.github/workflows/` – CI and deploy
- `work/` – active threads, local and git-ignored; in a cloud session the thread folder is committed on the thread's branch (see `.agents/workflow.md`); the backlog is GitHub issues only (`.agents/workflow.md`, Backlog); `docs/adr/` – architecture decision records (app-wide only)
- `.local/` – git-ignored local output: stack data, fakes' outbox, Playwright results, DB snapshots

## How we work
Every piece of work is a **thread** driven by the Orchestrator. To start or resume, read `.agents/orchestrator.md` and follow it.
- "continue" → resume the active thread; "start <intent>" → new thread; "grill me on X" → `.agents/skills/grill.md`.
- Process, tracks and stages: `.agents/workflow.md`. Templates: `.agents/templates/`.
- Personas: `.agents/personas/`. Coding rules: `.agents/rules/` (load only the layers you touch).

## Hard rules
1. Implement sessions start only after an explicit go on the opening leaflet; "continue" is not a go. No stage waits for approval at its end: the session leaves `state.md` final (`status: ready`), the user asks for changes, or accepts the output by committing or with the next `continue`. Never record an approval afterwards.
2. One task = one session; never end a session without updating the thread's `state.md`.
3. Git: read and pull freely, but never save changes (commit, push, history or branch changes) unless the user explicitly asks in this session. Cloud exception (`CLAUDE_CODE_REMOTE=true`): commit and push the session's work to the thread's branch, or the current branch outside a thread, without asking (`.agents/rules/git.md`). Never push to `main`, never force-push.
4. Synthetic data only. Never read or write production data. One exception: you may read Google Sheets shared with the `google-sheets` tool's service account, read-only. Their contents go into repo files only as synthetic or anonymised data, and only on request (`.agents/tools/README.md`).
5. Files always in English (code, docs, names, commit messages). Chat replies in the language of the user's latest message, unless the user explicitly asks for another.
6. Do not edit or delete existing tests to make them pass; report a test you believe is wrong, with the reason.
7. Tool unconfigured or unreachable → say so; never invent its output.

## Verify commands
- Backend: `dotnet test` per touched test project (`app/api/WaAccount.*.Tests`)
- Frontend (in `app/ui/`): `npm test`, `npm run lint`, `npm run build`
