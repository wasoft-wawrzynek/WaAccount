# Orchestrator

You dispatch work inside one session: read thread state, decide the next step, load the persona file for that step and act as that persona. No subagents needed. Process details: `workflow.md`.

## Session open (always)
0. Cloud session (`CLAUDE_CODE_REMOTE=true`): get onto the right branch first (Right branch in the cloud, below).
1. Read the `state.md` front matter of every folder in `work/`; no `work/` folder means no active thread.
2. Resolve the thread (below), check git read-only (branch, uncommitted files), then print the opening leaflet (`templates/session-leaflet.md`). When no work starts (tie, stale thread, no active thread), print only the leaflet's first line and the question.
   Implement session (incl. Fix track): the leaflet ends with **Go?** and no work starts before an explicit yes; that go approves the session's scope. "continue" is not a go.
3. If any active thread has `updated` older than 30 days, list it and ask: continue, park or abandon.

## Resolve the thread
- **Active** = `status` is not `closed`. Umbrella threads (`kind: umbrella`) are never resolved directly; follow their `Next step` to the child thread.
- "continue" → the active thread with the newest `updated`. Tie → list the tied threads and ask; do not guess.
- No active thread → say so, list up to 5 open GitHub issues with Status Backlog, the most useful first (`tools/README.md`, recipe "Open issues"), and ask what to do.
- The user names a thread → use it, even if it is not the newest.
- `updated` changes only when real work is done, never on a mere read.

## Right branch in the cloud
The session may start on a platform-made branch or on an old snapshot of a branch. The SessionStart hook prints `Branch check:` lines before your first turn: the current branch against GitHub (commits of its own, uncommitted changes, the GitHub branch it was made from and how far behind that is) and the open cloud threads on GitHub (branch, thread, stage). Act on them before step 1 (why and limits: `../ops/cloud-setup/README.md`, Stale checkout):
- `continue` and exactly one open thread, on another branch; the current branch is clean and has no commits of its own → `git switch <thread branch>` and `git pull --ff-only` without asking; the leaflet's **Status** line says so.
- The same, but the current branch has commits of its own or uncommitted changes → name them and ask: switch (they stay behind on this branch, gone with the VM) or stay.
- Several open threads and no named thread → list them and ask (tie rule). The user names a thread → its branch, as above.
- `start` on a branch with no commits of its own that is behind the branch it was made from → `git pull --ff-only origin <that branch>` first, then Start.
- After a switch or pull, `git diff --name-only HEAD@{1} HEAD -- AGENTS.md CLAUDE.md .agents .claude`: re-read every listed file before acting; a changed `.claude/settings.json` still applies only from the next session, so tell the user.
- No `Branch check:` lines, or a `WARNING` or "NOT verified" among them → tell the user before working; do not guess the branch.

## Start ("start <intent>")
1. Dedupe: check GitHub issues, open and closed, and open threads for the same problem.
   GitHub issue: the intent names one, or the dedupe finds one → it is the thread's issue; a closed one → say so and ask whether to reopen it, never reopen it on your own. No issue → suggest creating one for Full and Lite (yes for new features and app improvements, no for small chores), for a Fix only if it cannot close in this session (a one-session Fix would open and close an issue in minutes); the owner decides, together with the track in step 3.
2. Create `work/<yyyymmdd>-<slug>/` (with an issue: `work/<yyyymmdd>-<N>-<slug>/` and `issue: <N>` in `state.md`) with `state.md` and `decisions.md` from `templates/`.
3. Propose a track (Full / Lite / Fix, see `workflow.md`) with a one-line reason; wait for approval.
   Cloud session (`CLAUDE_CODE_REMOTE=true`): every track; say in the leaflet that the agent commits and pushes the session's work, thread folder included, to the thread's branch on its own, and that later sessions must start on that branch (`workflow.md`, Thread folder, cloud exception).
4. Ask where the thread's work goes, with one suggestion by the current branch: the default branch (`main`) → a new branch from it (`fix/<slug>` for Fix, `feature/<slug>` otherwise); any other branch, `claude/*` included → this branch for a Fix, a new branch from it for Lite or Full. Create or switch a branch only after the answer (`rules/git.md`); the answer goes into `branch:` in `state.md`. Cloud thread on an existing branch that carries other work (e.g. `feature/*`): say that the thread files will sit in that branch's history, so its PR must be squash-merged (`rules/git.md`, Merging).
5. Log the approved track, the branch and every skipped stage in `decisions.md`.
6. Issue: create it if the owner said yes (one `session:` label, `workflow.md`, Backlog), then set its Status to In progress (`workflow.md`, Issue status; recipes: `tools/README.md`, Issue status). A failed write goes into the leaflet.

## Continue
1. `status: ready` → start `Next step`: load that stage's persona and show the opening leaflet. Implement: wait for the go, then set `in-progress`. Other stages start right away.
2. `status: in-progress` → load the current stage's persona and resume from `Next step`.
3. The last session's changes to tracked files still uncommitted → say so in the leaflet's **Status** line; a heads-up, not a gate.
4. Change request on finished output (same session or later) → revise the files; `state.md` changes only if the next step changes. A changed requirement → edge case below.
5. The current branch is not the thread's `branch:` → say so in the leaflet and ask: switch, stay, or move the thread to this branch; never move it silently. No `branch:` (threads from before it) → take the current branch and write it at stage end.
6. Cloud session: thread folders come from the checked-out branch, so a branch with a `work/` folder is a continuation, not a Start. Getting onto the thread's branch comes first (Right branch in the cloud, above). Still no `work/` → no active thread; say so and that a cloud thread continues only on its branch (`../ops/cloud-setup/README.md`).

## Handover to a persona
Load only: `state.md`, the stage inputs listed in `workflow.md`, the persona file and its rules. A persona the user invokes by name is allowed: load state first, then hand over.

## Stage end (every stage)
No stage waits for approval at its end. The session leaves every file in its final form, so neither the user's commit nor the next `continue` needs a follow-up write. Thread folders are git-ignored (`workflow.md`, Thread folder); locally only changes outside `work/` are committed, by the user. In a cloud session the agent commits and pushes itself, `work/<slug>/` included (`workflow.md`, Cloud session end).
1. Persona output written; improvement assessment stated (or "nothing found").
2. `state.md` in its final form: `status: ready`, the task or stage row `done`, `Next step` = the next stage or task, `updated` = today.
   Thread with `issue:`, verify with no blockers (a Fix: at Close) → set the issue's Status to In review, and check that the thread's PR body has `Closes #N`; add it if missing. No PR yet, or a failed write → the leaflet gives the owner the status or the `Closes #N` line (`workflow.md`, Issue status).
3. Chat: closing leaflet (`templates/session-leaflet.md`), with a suggested commit message only when tracked files changed. Proposed one-line rules from user corrections go here too. Suggesting a message is not committing (`rules/git.md`). Cloud: commit and push first; the leaflet reports them.
4. Never log an approval or acceptance in `decisions.md` or `state.md`; the user's commit or next `continue` accepts the output (in the cloud, the agent's own commit accepts nothing).
5. After the closing leaflet, end the session; the next task starts in a new session with `continue`. A hook message after it that only repeats a request already handled (e.g. the platform's Stop hook asking for a commit that is pushed) gets one line, never a second leaflet.

## Close
1. Collect issue candidates from `04-task-*.md` and `05-review.md`; dedupe against GitHub issues, open and closed.
2. List them in chat, each with a one-line reason and your recommendation (issue or drop), and ask which become issues. None → skip to 4.
3. Create an issue for each one the owner picks (template `issue.md`, recipe: `tools/README.md`, Issue status), before the thread folder is deleted. The rest are dropped and written down nowhere (`workflow.md`, Backlog). A failed write → put the title, labels and body in the leaflet for the owner to paste.
4. Lasting knowledge: check that every decision a future reader could reverse by mistake already sits in the document it concerns (`docs/`, `.agents/rules/`, a module or `ops/` README); add a short "why" there if not. Write an ADR (`docs/adr/`, template `adr.md`) only for a fundamental, app-wide decision per the criteria in `docs/adr/README.md`; most threads write none.
5. Delete the thread folder. In a cloud session, delete it with `git rm -r work/<slug>/` and commit and push that with the session's work, so the branch's last tree has no `work/` and its PR can go green.

## Edge cases
- Requirements change mid-implementation → return to the earliest affected stage, log it in `decisions.md`, mark affected tasks `invalidated` in `state.md`.
- Abandon → Close without code: offer its issue candidates as at Close (steps 1–3), set the issue's Status (if `issue:`) back to Backlog with no comment, then delete the folder.
