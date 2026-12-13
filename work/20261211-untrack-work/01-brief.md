# Brief: Stop tracking work/ in git

- **Goal:** Thread folders in `work/` are local and git-ignored, so sessions that only move a thread forward leave nothing to commit, and lasting knowledge still reaches git at Close.
- **Feeling:** "Hopping between devices mid-thread is not used in practice, and tracked thread files cost a bookkeeping commit per session."
- **Audience:** the owner and the agents, on the one machine where a thread runs.
- **Non-goals:** no backup or sync of thread files; no cloud-session rules; no change to stages, tracks, personas or the go gate; no ADR (cheap to reverse, not app-wide); ADR-0004 stays as it is.
- **Source:** conversation (Phase 4 discussion); reverses spec D8 of `20261201-agentic-workspace`.

## Scope (settled in the grill)
- `work/README.md` stays tracked; every thread folder is git-ignored.
- The CI check `work-hygiene.yml` and its script `check-work.ps1` are deleted: without tracked threads there is nothing for CI to check, and session open already reads every `state.md` and asks about stale threads.
- A session suggests a commit only when it changed tracked files; otherwise the closing leaflet says "nothing to commit". The user's commit or next `continue` accepts the output; acceptance is still never written into files.
- Every statement that thread files are tracked, move between devices, or that their commit is the record is rewritten.

## Edge cases (AI-proposed, user-confirmed)
- Checking out a commit from before the untrack commit (on this branch) → git may overwrite or delete the ignored thread files; `work/README.md` warns: branch only from the untrack commit or later.
- `git clean -x` / `-X` → deletes thread folders; it already needs the user's approval (`rules/git.md`), and `work/README.md` names the risk.
- Lost disk → thread files are gone, no history or backup; accepted loss.

## Improvement assessment
The "commit accepts the output" rule is stated in four places (`AGENTS.md`, `orchestrator.md`, `docs/sdlc.md`, the leaflet template); this thread touches all four anyway. Nothing else found.
