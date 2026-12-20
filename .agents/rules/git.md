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

## Git help (on request only)
When the user explicitly asks for help with git itself (e.g. merging branches, repairing the working tree or history), every git operation that request needs is allowed:
- Before running anything that saves changes, list the exact commands and what each changes, then wait for an explicit yes.
- A command not on the approved list, or a changed one, needs a new yes.
- The permission ends with that request. Push to `main` and force-push stay forbidden (`AGENTS.md`).
