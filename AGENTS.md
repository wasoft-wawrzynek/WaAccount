# WaAccount – Agent Guide

Personal accounting app: Azure Functions API (.NET 9) + React/Vite UI, Postgres (Supabase) with one schema per module.

## Repo map
What the app does per module, its runtime and CI/CD: `docs/architecture.md`. Running it locally: `docs/local-development.md`. The development process on one screen: `docs/sdlc.md`.

- `api/WaAccount.Api.sln` – backend solution
  - Modules: `WaAccount.{Invoices,Degiro,Investments,Mortgage}`, self-contained incl. their HTTP functions, each with `.Database` (EF Core, not Invoices) and `.Tests`
  - Hosts: `WaAccount.Api` (HTTP, composes the modules) and `WaAccount.Schedules` (timer functions)
  - `WaAccount.Common` – shared auth, middleware, currency, DI extensions
- `ui/` – React + TypeScript; feature code in `ui/src/modules/{invoices,degiro,investments,mortgage}`
- `templates/` – source copies of the Resend invoice email templates (pasted into Resend by hand)
- `ops/` – manual operator tools, each with its own README (not used by agents)
- `.github/workflows/` – CI and deploy
- `work/` – active threads (see `work/README.md`); `docs/deferred/` – backlog; `docs/decisions/` – lasting decisions

## How we work
Every piece of work is a **thread** driven by the Orchestrator. To start or resume, read `.agents/orchestrator.md` and follow it.
- "continue" → resume the active thread; "start <intent>" → new thread; "grill me on X" → `.agents/skills/grill.md`.
- Process, tracks and stages: `.agents/workflow.md`. Templates: `.agents/templates/`.
- Personas: `.agents/personas/`. Coding rules: `.agents/rules/` (load only the layers you touch).

## Hard rules
1. Implement sessions start only after an explicit go on the opening leaflet; "continue" is not a go. No stage waits for approval at its end: the session leaves `state.md` final (`status: ready`), the user asks for changes or commits. Never record an approval afterwards.
2. One task = one session; never end a session without updating the thread's `state.md`.
3. Git: read and pull freely, but never save changes (commit, push, history or branch changes) unless the user explicitly asks in this session (`.agents/rules/git.md`). Never push to `main`, never force-push.
4. Synthetic data only. Never read or write production data.
5. Files in English; conversation in the user's language.
6. Do not edit or delete existing tests to make them pass; report a test you believe is wrong, with the reason.
7. Tool unconfigured or unreachable → say so; never invent its output.

## Verify commands
- Backend: `dotnet test` per touched test project (`api/WaAccount.*.Tests`)
- Frontend (in `ui/`): `npm test`, `npm run lint`, `npm run build`
