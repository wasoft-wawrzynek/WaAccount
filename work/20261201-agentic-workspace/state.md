---
thread: 20261201-agentic-workspace
kind: umbrella (Phases 1–6 of spec.md)
track: n/a (each phase is its own Lite thread)
stage: rollout
status: in-progress
updated: 2026-12-13
---

# State

**Next step:** continue thread `20261211-untrack-work`, then the Phase 4 thread `20261211-phase4-tools` (T2).

| Phase | Thread | Status |
|---|---|---|
| 1 Foundation | – (folder deleted) | closed 2026-12-03; issues #60–#64 |
| 2 Local stack | – (folder deleted) | closed 2026-12-08; issues #68–#71; its PR must say `Closes #61` |
| 3 CI | – (folder deleted) | closed 2026-12-09; no issues |
| – Folder clean-up | – (folder deleted) | closed 2026-12-10; no issues; after merge the owner watches the `deploy-swa.yml` and `deploy-schedules.yml` runs (a failure gets a Fix thread) |
| – Untrack `work/` | `20261211-untrack-work` | in progress (Lite); T1 done, verify next; runs before Phase 4 T2 |
| 4 Tools | `20261211-phase4-tools` | in progress (Lite); brief, plan and T1 done; T2 after the untrack thread |
| 5 Cloud | – | not started |
| 6 Test migration | – | not started |

**Open user checks from Phase 1** (new Claude Code session): `/grill` is listed; `git commit --dry-run` and a bare `git stash` prompt, `git status` and `git pull --ff-only` do not; Copilot Chat in VS Code answers "what are the backend rules?" from `.agents/rules/` (spec §12).

**Open owner check from Phase 3** (after this branch is merged, before 1 January 2027): run `db-backup.yml` once by hand (`workflow_dispatch`) and check that the dump lands in the Drive folder and that cleanup keeps the newest 12. It cannot run before the file is on `main`. The PROD secret and variable are already set.

**Open challenges for later phases** (see `decisions.md`):
- Phase 5: `LocalSeed` `DefaultScenario.cs` anchors the time log to `DateTime.Today` in the machine's zone, not `Europe/Warsaw` (`domain.md`); on a UTC box it's a day off around midnight and at month end.

**Close:** after Phase 6. Lasting decisions go to the documents they concern, app-wide ones to `docs/adr/`; then delete this folder.
