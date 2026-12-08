---
thread: 20261201-agentic-workspace
kind: umbrella (Phases 1–6 of spec.md)
track: n/a (each phase is its own Lite thread)
stage: rollout
status: in-progress
updated: 2026-12-08
---

# State

**Next step:** continue the Phase 3 thread `20261208-phase3-ci`.

| Phase | Thread | Status |
|---|---|---|
| 1 Foundation | – (folder deleted) | closed 2026-12-03; issues #60–#64 |
| 2 Local stack | – (folder deleted) | closed 2026-12-08; issues #68–#71; its PR must say `Closes #61` |
| 3 CI | `20261208-phase3-ci` | in progress (Lite) |
| 4 Tools | – | not started |
| 5 Cloud | – | not started |
| 6 Test migration | – | not started |

**Open user checks from Phase 1** (new Claude Code session): `/grill` is listed; `git commit --dry-run` and a bare `git stash` prompt, `git status` and `git pull --ff-only` do not; Copilot Chat in VS Code answers "what are the backend rules?" from `.agents/rules/` (spec §12).

**Open challenges for later phases** (see `decisions.md`):
- Phase 3: `ops/db-backup/backup-db.js` recreates tables without keys/indexes/constraints and overwrites snapshots; settle this with `weekly-db-backup.yml`.
- Phase 3: run `Category=Db` tests against a Postgres service and fail, not skip, when it's unreachable there (local runs skip by design).
- Phase 3: CI needs Node 22 (Vitest 5 and jsdom need ≥ 22.12); `deploy-swa.yml` uses Node 20 and `ui/package.json` says `engines >=20`.
- Phase 3, optional: reuse `scripts/dev-up.ps1` in CI, and check that the Schedules host starts and lists its timers.
- Phase 5: `LocalSeed` `DefaultScenario.cs` anchors the time log to `DateTime.Today` in the machine's zone, not `Europe/Warsaw` (`domain.md`); on a UTC box it's a day off around midnight and at month end.

**Close:** after Phase 6. Distil lasting decisions into `docs/decisions/`, then delete this folder.
