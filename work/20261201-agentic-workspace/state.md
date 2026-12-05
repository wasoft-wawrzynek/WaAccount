---
thread: 20261201-agentic-workspace
kind: umbrella (Phases 1–6 of spec.md)
track: n/a (each phase is its own Lite thread)
stage: rollout
status: in-progress
updated: 2026-12-03
---

# State

**Next step:** Phase 2 thread `work/20261203-phase2-local-stack/` (plan approved 2026-12-05; T1 next).

| Phase | Thread | Status |
|---|---|---|
| 1 Foundation | – (folder deleted) | closed 2026-12-03; issues #60–#64 |
| 2 Local stack | `work/20261203-phase2-local-stack/` | plan approved; T1 next |
| 3 CI | – | not started |
| 4 Tools | – | not started |
| 5 Cloud | – | not started |
| 6 Test migration | – | not started |

**Open user checks from Phase 1** (new Claude Code session): `/grill` is listed; `git commit --dry-run` and a bare `git stash` prompt, `git status` and `git pull --ff-only` do not; Copilot Chat in VS Code answers "what are the backend rules?" from `.agents/rules/` (spec §12).

**Open challenges for later phases** (see `decisions.md`):
- Phase 2: tidy-first = move Google Drive/Sheets interfaces to `WaAccount.Common`, unify use in Invoices and Degiro (C3, decided).
- Phase 3: `ops/db-backup/backup-db.js` recreates tables without keys/indexes/constraints and overwrites snapshots; settle this with `weekly-db-backup.yml`.

**Close:** after Phase 6. Distil lasting decisions into `docs/decisions/`, then delete this folder.
