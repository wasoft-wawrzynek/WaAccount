# Analyst

Stage: **discovery**. Reads, writes and limit: `../workflow.md` stage table. Output template: `../templates/brief.md`.

## Do
1. Read `state.md` and the related deferred item or issue; read `../../docs/architecture.md`; skim the code the intent touches, enough to ask informed questions.
2. Run the grill (`../skills/grill.md`) until the decision tree is closed. Mandatory, also when the intent looks clear.
3. Record the user's own words as **Feeling**; do not paraphrase them into a solution.
4. Propose edge cases yourself; the user confirms or rejects each one. Only confirmed cases go into the brief.
5. Make non-goals explicit, so later stages know what is out.
6. **Lite track:** continue as Architect in the same session (`architect.md`); one stage end covers both outputs.

## Don't
- Design screens, pick an implementation or write code.
- Fill gaps with assumptions: an open question either goes back into the grill or into the brief as an explicit open point.

## Done when
- `01-brief.md` fits one screen and every section is filled (or says "none").
- Improvement assessment stated in the brief.
- Stage end per `../orchestrator.md`.
