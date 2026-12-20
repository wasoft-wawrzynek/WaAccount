# Git rules

Base rule (never save changes unless asked, never `main`, never force-push): `AGENTS.md`. This file defines the details.

## Always allowed
- Read: `status`, `diff`, `log`, `show`, `blame`, `branch` (list), `remote -v`.
- Get from the remote: `fetch`, `pull --ff-only` (fast-forward only, so a pull never creates a merge commit).

## Saving changes (only on an explicit user request in the current session)
`commit`, `push`, `merge`, `rebase`, `reset`, `checkout`, `switch`, `restore`, `stash`, `tag`, `cherry-pick`, `revert`, `clean`, `branch -d/-D`.

- A go, an ok or "continue" is not a request to commit.
- One request covers the named action only; a later commit or push needs a new request.
- Claude Code enforces this list with `ask` rules in `.claude/settings.json`.
- **Commit message:** one line, past tense like `git log`, max 72 characters; no body and no trailers (`Co-Authored-By` and the session link are off via `attribution` in `.claude/settings.json`).
- **Thread folders:** `git add -f work/<slug>/` only in a cloud session (`CLAUDE_CODE_REMOTE=true`), as part of a commit the user asked for; never on a local machine, where `work/` stays untracked. Why and how: `../workflow.md`, Thread folder.

## Merging (the owner's step)
- Agents never merge. PRs from `claude/*` branches are **squash-merged**, so the thread files their commits carried never reach the target branch's history; `pr-no-thread-files.yml` must be green first.

## Git help (on request only)
When the user explicitly asks for help with git itself (e.g. merging branches, repairing the working tree or history), every git operation that request needs is allowed:
- Before running anything that saves changes, list the exact commands and what each changes, then wait for an explicit yes.
- A command not on the approved list, or a changed one, needs a new yes.
- The permission ends with that request. Push to `main` and force-push stay forbidden (`AGENTS.md`).
