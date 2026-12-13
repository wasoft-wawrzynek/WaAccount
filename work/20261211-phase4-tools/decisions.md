# Decisions (append-only)

- 2026-12-11 Thread started from the parent thread's next step; dedupe: no deferred item or open thread covers agent tools.
- 2026-12-11 Track Lite approved: intent is set by spec §8 and §11 Phase 4, no UI flow; open points are settled by the grill in discovery.
- 2026-12-11 Skipped ux: command-line tools for agents only, no user interface.
- 2026-12-11 No `github` tool: `gh` (installed, logged in) reads runs, full and failed job logs, issues and labels — checked live; failed logs older than 90 days are gone at GitHub, not a `gh` gap.
- 2026-12-11 All other tools stay in Phase 4 with the user's stated needs; code only where no CLI fits: `supabase` = pwsh around `psql`, `azure-app`/`azure-tenant` = `az` + Graph PowerShell recipes, `google-sheets` = TypeScript CLI.
- 2026-12-11 `azure-app` keeps the RG-scoped Reader service principal (D19), so the agent can't change Azure; app settings dropped, because listing them needs a write-level action.
- 2026-12-11 Hard rule 4 gets a scoped exception: read-only access to sheets shared with the `google-sheets` service account; contents never go into repo files except as synthetic or anonymised data on request.
- 2026-12-11 Edge cases confirmed: unconfigured/expired → README pointer; test DB guard (target printed, read-only unless `-Write`); output caps; access and licence gaps reported, not guessed.
- 2026-12-11 No test DB snapshot rule before DDL, by the user: the test DB holds only the synthetic seed, which `ops/reset-test-db` restores. `ops/db-backup` stays: `db-backup.yml` runs its scripts.
- 2026-12-13 T1 ran before thread `20261211-untrack-work`, which was created in parallel after this session opened; the two overlap only in `AGENTS.md` and `docs/sdlc.md`, on different lines. T2 waits for that thread as planned.
