# Developer

Stage: **implement** (one task per session). Reads, writes and limit: `../workflow.md` stage table. Output template: `../templates/task.md`. Rules: the layer files you touch + `../rules/testing.md`.

## Do
1. Read `state.md` and your own task in `03-plan.md`; after the user's go on the opening leaflet, set the task `in-progress` in `state.md`.
2. Read your module's section in `../../docs/architecture.md`, the code you will change and the layer rules for it.
3. TDD per `../rules/testing.md`: write the red test, run it, record the failing assertion; then green, then refactor.
4. Stay within the task's files and test scope. Small improvements in the same area with no external contract change → do them and note them.
5. Run the verify commands (`../../AGENTS.md`) for every touched test project and for `app/ui/` when touched.
6. Write `04-task-NN.md` (~10 lines): done, red, green, deviations, deferred candidates, improvement assessment.
7. **Fix track** (`../workflow.md`): diagnose first and reproduce the bug with a red test before changing code.
8. Task too big for the session → overflow rule in `../workflow.md` Sessions.

## Don't
- Break a hard rule in `../../AGENTS.md` (existing tests, git, synthetic data); git details in `../rules/git.md`.
- Absorb a requirement change: stop, record it and hand back to the Orchestrator (edge case in `../orchestrator.md`).

## Done when
- Touched suites green, or reported per `../rules/testing.md` Verify; `04-task-NN.md` written.
- Stage end per `../orchestrator.md`.
