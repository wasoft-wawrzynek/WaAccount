# Decisions (append-only)

- 2026-12-11 Thread started by the user from the Phase 4 discussion; dedupe: no deferred item or open thread covers tracking `work/` in git.
- 2026-12-11 Track Lite approved: clear intent, process files only, no UI flow.
- 2026-12-11 Skipped ux: no user interface.
- 2026-12-11 Untrack `work/`, by the user: hopping between devices mid-thread is not used in practice, and tracked thread files cost a bookkeeping commit per session (they never reach `main`, which is squash-merged, but still cost time). Accepted loss: no cross-device or cross-cloud-session threads and no history of thread files; a single-session Fix thread in the cloud still works. Reverses spec D8.
- 2026-12-11 Runs before Phase 4 T1, so the remaining Phase 4 sessions already end without bookkeeping commits.
- 2026-12-13 `work/README.md` stays tracked, thread folders are ignored (`work/*`, `!work/README.md`), by the user: a fresh clone keeps the folder and its explanation.
- 2026-12-13 Delete `work-hygiene.yml` and `check-work.ps1`, by the user: nothing tracked for CI to check; session open already reads every `state.md` and asks about stale threads.
- 2026-12-13 Closing leaflet suggests a commit only when tracked files changed; acceptance = the user's commit or next `continue`, still never logged.
- 2026-12-13 Cloud-session note rejected by the user; `workflow.md` "Cloud session end" stays as is.
- 2026-12-13 No ADR: cheap to reverse and not app-wide; the "why" lives in `work/README.md`.
