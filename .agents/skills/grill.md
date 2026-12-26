# Grill

A structured interview that turns a loose intent into closed decisions. Mandatory for the Analyst; used by the UX Designer when intent is vague and by the Architect for real trade-offs; on demand with "grill me on X".

## Procedure
1. **Map the tree.** List the open decisions the intent implies (what, who, when, edge cases, limits). Keep the list; it is the decision tree.
2. **Check before asking.** Look up anything the code, docs, deferred items or issues can answer. Ask only what they cannot, and say what you found.
3. **One question at a time.** Each question comes with your recommendation and a one-line reason. Offer 2–4 concrete options when the answer space is closed.
4. **Challenge doubtful requirements.** If an answer conflicts with the code, an earlier answer or a rule, or looks like a solution instead of a need, say so and propose an alternative.
5. **Follow the branches.** An answer may open new decisions; add them to the tree. An answer of "don't know" or "later" closes the branch as an open point or a deferred candidate.
6. **Stop** when every branch is closed or parked. Do not ask questions whose answer would not change the outcome.
7. **Summarise** the decisions in a short list and ask the user to confirm it.

## Where results go
- In a thread: the stage output (`01-brief.md`, `02-ux.md` or `03-plan.md`); decisions with lasting effect also go to `decisions.md`.
- On demand outside a thread: chat only, unless the user asks for a file.
