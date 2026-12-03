# Review: Phase 1 – Foundation

## Runs
| Suite | Command | Result |
|---|---|---|
| Degiro / Investments / Invoices / Mortgage | `dotnet test api/WaAccount.<Module>.Tests` | passed: 29 / 74 / 105 / 150, 0 skipped (T2 touched code in all four + Common) |
| UI | `npm test`, `lint`, `build` | not run: `ui/` not touched in `main...HEAD` |
| Doc checks | node script over `AGENTS.md`, `.agents/**`, `.claude/**`, `docs/`, `ops/*/README.md` | every referenced path exists (remaining hits are thread-relative names, routes, git-ignored runtime folders); limits kept; identifiers in `architecture.md` and `domain.md` found in code |
| Hygiene | `git grep` for moved/deleted paths; `git check-ignore` | no stale refs; `.env.local`, `secret/`, `output/`, `snapshots/` ignored; no redundant `_field = param` left; modules reference only Common + own `.Database` |

## Click-through
- No UI change → n/a. Manual user checks from T3 still open: `/grill` listed in a new session; `git commit --dry-run` and a bare `git stash` prompt; `git status` does not; Copilot Chat answers "what are the backend rules?" from `.agents/rules/` (spec §12).

## Findings
- ~~major~~ resolved (T6) `.agents/rules/git.md:9` state-changing list missed `pull`, `add`, `rm`, `mv`, `apply`, `am`, `worktree`. The user redefined the rule: saving changes needs a request, `pull --ff-only` is always allowed, plus a consent-gated "git help" mode.
- minor `.agents/orchestrator.md:46` "a closed but undeleted folder fails CI" is not true yet; `work-hygiene.yml` arrives in Phase 3.
- minor `work/20261201-phase1-foundation/tasks/05.md` is 42 lines against the ~10-line task limit (already approved by the user; noted for future tasks).

## Deferred candidates
- The 13 from `tasks/05.md`, except #12 (UI CI): Phase 3 `pr-frontend-tests.yml` covers it, so drop it.
- From `tasks/02.md`: ~34 method signatures split across lines that fit in 200 chars.
- From `tasks/04.md`: `backup-db.js` drops keys/indexes and overwrites snapshots → attach to Phase 3 `weekly-db-backup.yml`.
- From `tasks/03.md`: `git -C <path> …` bypasses the `ask` rules.
