# work/

Active threads, one folder each: `work/<yyyymmdd>-<slug>/`. Thread folders are local to the machine where the thread runs and git-ignored; only this README is tracked.

- Start or resume through the Orchestrator: `.agents/orchestrator.md`.
- Folder contents and stages: `.agents/workflow.md`. Stage outputs carry their stage number (`01-brief.md` … `05-review.md`), so they list in order.
- A thread folder is deleted at Close; lasting knowledge moves to `docs/deferred/`, the documents it concerns and, for app-wide decisions, `docs/adr/`.

## Why not tracked
Tracked thread files cost a bookkeeping commit after every session, and moving a thread between devices mid-way was not used in practice. Accepted loss: a thread cannot move to another device or cloud session, its files have no history or backup, and a lost disk loses open threads. Lasting knowledge still reaches git at Close. Re-tracking `work/` means bringing back those commits and a CI check for closed threads.

## Git risks
- Checking out a commit from before `work/` was untracked can overwrite or delete the local thread files: branch only from that commit or later.
- `git clean -x` or `-X` deletes ignored files, thread folders included; it needs the user's explicit request (`.agents/rules/git.md`).
