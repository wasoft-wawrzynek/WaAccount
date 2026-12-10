---
thread: 20261209-folder-cleanup
parent: 20261201-agentic-workspace
track: Lite
stage: plan
status: ready
updated: 2026-12-10
---

# State

**Next step:** T1 Move folders and repair builds, workflows, scripts (`03-plan.md`).

| Task | Status |
|---|---|
| Brief + plan (`01-brief.md`, `03-plan.md`) | done |
| T1 Move folders and repair builds, workflows, scripts | pending |
| T2 Update docs and references; `git grep` shows no old paths | pending |

**Before T1:** close Visual Studio and stop the local stack (`dev-down.ps1`), so `.vs/`, `bin/` and `obj/` are not locked during the move.

**After merge:** owner watches the `deploy-swa.yml` and `deploy-schedules.yml` runs; a failure gets a Fix thread.
