# Brief: Phase 2 – Local stack

- **Goal:** One command brings up the whole app locally (Postgres, seeded synthetic data, fake external services, Api, Vite, SWA auth emulator; optionally Schedules), so agents and the user can develop, test and QA without any real service or production data.
- **Feeling:** "If I just don't test [Schedules] at all, it's possible that some fundamental problems will only be revealed in production." / Google seams: "extract just module-agnostic methods … and then inject them in some more domain-level ones in individual modules. Separation of concerns."
- **Audience:** the user and agents on Windows (Docker Desktop, `pwsh` 7); later the Linux cloud box (Phase 5) and CI (Phase 3) reuse the same pieces.
- **Non-goals:** CI wiring (Phase 3); migrating InMemory tests to Postgres (Phase 6); real UI test suites (#58 stays open); testing Invoices timer execution by script; changing production config or behaviour.
- **Source:** `../20261201-agentic-workspace/spec.md` §7, §11 Phase 2; C3 in its `decisions.md`; issue #61; grill 2026-12-03/05 (`decisions.md`).

## Decisions from the grill
- `pwsh` 7 required (D20 kept).
- Google: module-agnostic Drive/Sheets services + plumbing + fakes in `WaAccount.Common`; Invoices and Degiro build domain-level services on them. Existing Invoices test mocks may change setup, never assertions.
- One switch per service: `ExternalServices__{Google,Email,Nbp}__UseFake` (bool); missing = false = real; examples set `true`.
- Seeds: .NET console `WaAccount.LocalSeed`, scenarios `empty` and `default` (`test-user-id`, all four modules; Degiro via a synthetic CSV through the real import).
- Auth: SWA CLI emulator only, real middleware path; Playwright logs in as `test-user-id`.
- Schedules: Azurite compose profile, `dev-up -WithSchedules`, script checks only that the host starts and lists all timers.
- DB tests: shared Postgres fixture (skip = not verified) + one proof test per DB module.
- FE: RTL + jsdom with one component test; Playwright config + one smoke spec over four modules.
- `ops/reset-test-db.ps1`: env-only connection, typed project-ref confirmation, `-WhatIf`, drops only module schemas.

## Edge cases (AI-proposed, user-confirmed)
- Docker daemon off → stop with "Start Docker Desktop".
- Port 5432 busy → Postgres on host port 5433 by default (`WAACCOUNT_DB_PORT`).
- Port 5000/5173/4280/Schedules busy → stop, name port and process.
- `dev-up -Seed X` → reset module schemas and reseed; no `-Seed` → keep data, apply pending migrations; empty volume → seed `default`.
- Any `*__ConnectionString` host not `localhost` → `dev-up` and LocalSeed refuse to run.
- `local.settings.json` missing → created from the example, never overwritten.
- `.local/` outbox kept between runs; `dev-down -Reset` clears it with the DB volume.
- Invoices time log anchored to today (previous month complete, current month incomplete); other modules use fixed dates.

## Improvement assessment
- Google SDK versions differ (Invoices 1.68, Degiro 1.70) → unify in the seam move.
- `ExportYearSummaryCommand` is 840 lines mixing orchestration, Drive and Sheets formatting → split by the seam move.
- #61 (Schedules example lacks connection strings, bad indentation) → folded into this phase.
