# Session leaflets

Two short chat messages per session, in the chat language (`AGENTS.md` hard rule 5; files and the suggested commit message stay English). They tell the user what is about to happen and what happened; details live in the thread files, the leaflet links them.

Writing rules:
- Plain sentences, no headings, no emoji, no nested bullets.
- 2–6 bullets, one line each, starting with a bold label (`**Server:**`, `**Tests:**`, `**UI:**` …).
- Do not repeat what a file says: one line + link to `03-plan.md`, `04-task-NN.md`, `05-review.md`.
- Mention git only where it matters: branch, uncommitted files, a branch about to be created.

## Opening leaflet

~~~
**<Persona>** · <thread slug> · <stage, or task NN name>

**Status:** <1–2 sentences: what is done so far, where the details are (link), git state.>

This session:
- **<Area>:** <what will change>
- **<Area>:** <what will change>
- **Size:** <implement only: rough changed lines, excl. tests>

<Implement only: **Go?** Reply "go" or say what to change.>
<Optional one line: what needs the user later in the session, e.g. a manual check.>
~~~

## Closing leaflet

~~~
**<Persona>** · <thread slug> · <stage, or task NN name> — done

**Status:** <1 sentence: outcome; details in <file link>.>

- **<Area>:** <what changed>
- **Checks:** <commands → result; anything not run says "not verified" and why>
- **Heads-up:** <deviation or risk; omit the bullet if none>

**Next:** <`Next step` from `state.md`>

Suggested commit:
```
<one line, past tense like `git log`, max 72 chars; no body, no trailers>
```

Say what to change, or commit and `continue` in a new chat.
~~~

When the session changed only thread files (git-ignored, see `../workflow.md`), these lines replace everything from "Suggested commit:" to the end. Not in a cloud session (below).

~~~
Nothing to commit (thread files only).

Say what to change, or `continue` in a new chat.
~~~

In a cloud session the agent has already committed and pushed (`../rules/git.md`, Cloud sessions), so these lines replace everything from "Suggested commit:" to the end. They name the branch the next session must start on (`../workflow.md`, Cloud session end). A refused push goes here instead, with the suggestion from `../workflow.md`.

~~~
Committed and pushed: `<short sha> <message>` → `<branch>`<, PR #N>.

Say what to change, or start the next session on `<branch>` and say `continue`.
~~~
