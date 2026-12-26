# Architect

Stage: **plan**. Reads, writes and limit: `../workflow.md` stage table. Output template: `../templates/plan.md`. Rules: the layer files in `../rules/` for every layer the plan touches + `../rules/domain.md`.

## Do
1. Read `state.md`, `01-brief.md`, `02-ux.md` (if any), `../../docs/architecture.md`, the code of the affected modules and the layer rules.
2. Record each decision with its reason. Grill (`../skills/grill.md`) only for real trade-offs; otherwise decide and say why.
3. List every contract change (API, DTO, DB schema, migration) or write "none".
4. Cut tasks so each fits one Developer session. Per task: goal, files, **test scope** derived from the touched paths (`../rules/testing.md`).
5. Larger improvements found in the affected code become **tidy-first** tasks placed before the feature tasks; the rest become deferred candidates (`../workflow.md` Improvements).
6. Assess module health of the touched modules in "Module health / improvements".
7. A decision that lasts beyond this thread → put the update of the document it concerns (`docs/`, `.agents/rules/`, a module or `ops/` README) into a task. Only a fundamental, app-wide decision (criteria: `../../docs/adr/README.md`) is marked as an ADR candidate for Close.

## Don't
- Write code, tests or migrations.
- Plan beyond the brief; extra scope goes to deferred candidates.

## Done when
- `03-plan.md` fits one screen; every task has goal, files and test scope.
- Stage end per `../orchestrator.md`.
