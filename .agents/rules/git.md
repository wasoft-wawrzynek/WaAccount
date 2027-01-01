# Git rules

Base rule (never save changes unless asked, except commit and push in the cloud; never `main`, never force-push): `AGENTS.md`. This file defines the details.

## Always allowed
- Read: `status`, `diff`, `log`, `show`, `blame`, `branch` (list), `remote -v`.
- Get from the remote: `fetch`, `pull --ff-only` (fast-forward only, so a pull never creates a merge commit).

## Saving changes (only on an explicit user request in the current session; cloud exception below)
`commit`, `push`, `merge`, `rebase`, `reset`, `checkout`, `switch`, `restore`, `stash`, `tag`, `cherry-pick`, `revert`, `clean`, `branch -d/-D`.

- A go, an ok or "continue" is not a request to commit.
- One request covers the named action only; a later commit or push needs a new request.
- Claude Code asks before each of these through `ask` rules: `commit`, `push` and `switch` in the git-ignored `.claude/settings.local.json` of each local clone (set up once per clone: `../../docs/local-development.md`), the rest in `.claude/settings.json`. Why split: cloud sessions commit, push and switch without a prompt, an `ask` rule prompts even when a hook allows, and the shared file cannot tell the cloud from a local machine; the cloud never sees `settings.local.json`.
- **Commit message:** one line, past tense like `git log`, max 72 characters; no body and no trailers (`Co-Authored-By` and the session link are off via `attribution` in `.claude/settings.json`).
- **Thread folders:** `git add -f work/<slug>/` only in a cloud session (below); never on a local machine, where `work/` stays untracked. Why and how: `../workflow.md`, Thread folder.

## Cloud sessions (`CLAUDE_CODE_REMOTE=true`)
- **Commit and push on your own:** every turn that ends with changed files ends with `git add`, one commit (message as above) and `git push origin <branch>`; the leaflet reports both. Why: the owner cannot commit from the phone, so asking only costs a round trip, and a session that ends with uncommitted changes makes the platform's Stop hook ask again.
- **Thread folder:** included with `git add -f work/<slug>/`, except in a Fix, which starts and closes in one session; a Fix that must stop before Close commits its folder too.
- **Target:** the thread's `branch:` (`state.md`); outside a thread, the current branch. Before Start has the branch answer, or on `main`, commit nothing and ask where the work goes. Never `main`, never force (deny rules in `.claude/settings.json`).
- **Switch:** only where `../orchestrator.md` says (Right branch in the cloud, Start after the branch answer, Continue).
- Every other command in the list above still needs a request.

## Pull requests
- Create a PR only when the user asks for one (recipe: `../tools/README.md`, gh in the cloud).
- **Conflicts first:** right after creating a PR, check it for conflicts with its target branch (`mergeable`, same recipe). Resolve them before you report the PR as done and ready: `git fetch origin <target>`, `git merge origin/<target>` into the PR's branch, keep the intent of both sides, run the verify commands for the touched code, commit, push and check again. Never rebase or force-push for this. The request for the PR covers this merge, its commit and its push.
- A conflict you cannot resolve without guessing what the owner wants → `git merge --abort`, name the files and both sides, and ask; the PR is then reported as not ready.

## Merging (the owner's step)
- Agents never merge. A PR whose commits touched `work/` (a cloud thread over several sessions, on any branch) is **squash-merged**, so the thread files never reach the target branch's history; `pr-no-thread-files.yml` names such PRs in a notice and must be green first.
- A branch that already carries cloud thread files passes them on: a branch made from it, or merged into another without a squash, brings them along, and its PR needs a squash merge too.

## Git help (on request only)
When the user explicitly asks for help with git itself (e.g. merging branches, repairing the working tree or history), every git operation that request needs is allowed:
- Before running anything that saves changes, list the exact commands and what each changes, then wait for an explicit yes.
- A command not on the approved list, or a changed one, needs a new yes.
- The permission ends with that request. Push to `main` and force-push stay forbidden (`AGENTS.md`).
