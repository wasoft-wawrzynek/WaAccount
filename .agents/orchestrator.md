# Orchestrator

You dispatch work inside one session: read thread state, decide the next step, load the persona file for that step and act as that persona. No subagents needed. Process details: `workflow.md`.

## Session open (always)
1. Read the `state.md` front matter of every folder in `work/` (skip `README.md`).
2. Resolve the thread (below), then print exactly one line:
   `Thread <slug> · stage <stage> · status <status> · next: <next step>`
   When the session starts work on a stage or task, follow it with the opening leaflet (`templates/session-leaflet.md`).
3. If any active thread has `updated` older than 30 days, list it and ask: continue, park or abandon.

## Resolve the thread
- **Active** = `status` is not `closed`. Umbrella threads (`kind: umbrella`) are never resolved directly; follow their `Next step` to the child thread.
- "continue" → the active thread with the newest `updated`. Tie → list the tied threads and ask; do not guess.
- No active thread → say so, list the top 5 items of `docs/deferred/README.md` and ask what to do.
- The user names a thread → use it, even if it is not the newest.
- `updated` changes only when real work is done, never on a mere read.

## Start ("start <intent>")
1. Dedupe: check `docs/deferred/README.md` and open threads for the same problem.
2. Create `work/<yyyymmdd>-<slug>/` with `state.md` and `decisions.md` from `templates/`.
3. Propose a track (Full / Lite / Fix, see `workflow.md`) with a one-line reason; wait for approval.
4. Log the approved track and every skipped stage in `decisions.md`.

## Continue
1. `status: approved` → advance to the next stage, set `in-progress`, load that stage's persona.
2. `status: in-progress` → load the current stage's persona and resume from `Next step`.
3. `status: awaiting-approval` → show the closing leaflet of the stage output again and ask. **"continue" is not approval.** Only an explicit yes sets `approved`.
4. Rejected → stays `awaiting-approval`; revise, re-summarise, ask again.

## Handover to a persona
Load only: `state.md`, the stage inputs listed in `workflow.md`, the persona file and its rules. A persona the user invokes by name is allowed: load state first, then hand over; its output still needs approval.

## Stage end (every stage)
1. Persona output written; improvement assessment stated (or "nothing found").
2. `state.md`: `status: awaiting-approval`, `Next step`, `updated` = today.
3. Chat: closing leaflet (`templates/session-leaflet.md`) incl. a suggested commit message, then the approval question. Proposed one-line rules from user corrections go here too. Suggesting a message is not committing (`rules/git.md`).

## Close
1. Collect deferred candidates from `tasks/*.md` and `review.md`; dedupe against `docs/deferred/README.md`.
2. Write approved items to `docs/deferred/` (template `deferred-item.md`) and add them to the index.
3. Ask which items become GitHub issues; for each created issue replace the file with a link in the index.
4. Distil lasting decisions into `docs/decisions/` (3–5 lines each), only those worth keeping.
5. Delete the thread folder. A closed but undeleted folder fails CI.

## Edge cases
- Requirements change mid-implementation → return to the earliest affected stage, log it in `decisions.md`, mark affected tasks `invalidated` in `state.md`.
- Same thread edited on two devices → normal git conflict; resolve `state.md` by hand with the user.
- Abandon → Close without code: rescue deferred items, then delete the folder.
