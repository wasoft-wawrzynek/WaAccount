# Git rules

Base rule (read-only unless asked, never `main`, never force-push): `AGENTS.md`. This file defines the details.

## Read-only (always allowed)
`status`, `diff`, `log`, `show`, `blame`, `branch` (list), `remote -v`, `fetch`.

## State-changing (only on an explicit user request in the current session)
`commit`, `push`, `merge`, `rebase`, `reset`, `checkout`, `switch`, `restore`, `stash`, `tag`, `cherry-pick`, `revert`, `clean`, `branch -d/-D`.

- Approving a stage is not a request to commit.
- One request covers the named action only; a later commit or push needs a new request.
- Claude Code enforces this with `ask` rules in `.claude/settings.json`.
