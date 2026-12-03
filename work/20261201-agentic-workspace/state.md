---
thread: 20261201-agentic-workspace
kind: umbrella (Phases 1–6 of spec.md)
track: n/a (each phase is its own Lite thread)
stage: rollout
status: in-progress
updated: 2026-12-03
---

# State

**Next step:** Phase 1 Verify approval, then Close (see `work/20261201-phase1-foundation/state.md`).

| Phase | Thread | Status |
|---|---|---|
| 1 Foundation | `work/20261201-phase1-foundation/` | Verify done, awaiting approval |
| 2 Local stack | – | not started |
| 3 CI | – | not started |
| 4 Tools | – | not started |
| 5 Cloud | – | not started |
| 6 Test migration | – | not started |

**Open challenges for later phases** (see `decisions.md`, 2026-12-02):
- Phase 2: tidy-first = move Google Drive/Sheets interfaces to `WaAccount.Common`, unify use in Invoices and Degiro (C3, decided).

**Close:** after Phase 6. Distil lasting decisions into `docs/decisions/`, then delete this folder.
