---
thread: 20261211-untrack-work
parent: 20261201-agentic-workspace
track: Lite
stage: start
status: ready
updated: 2026-12-11
---

# State

**Next step:** Analyst + Architect session (discovery + plan): write `01-brief.md` and `03-plan.md`; the open points were already settled in chat (see `decisions.md`), so the grill only confirms them.

Intent: stop tracking `work/` in git (`.gitignore`), so sessions stop producing bookkeeping-only commits; lasting knowledge still reaches git at Close (deferred items, docs, ADRs). Touches `.gitignore`, `.github/workflows/work-hygiene.yml` (delete), `.agents/scripts/check-work.ps1` (local only), `.agents/orchestrator.md`, `.agents/workflow.md`, `AGENTS.md`, `docs/sdlc.md`, `docs/architecture.md`, `work/README.md`. Runs before Phase 4 T1. Manual (user): `git rm -r --cached work/` after the change.

| Task | Status |
|---|---|
| – (set by `03-plan.md`) | – |
