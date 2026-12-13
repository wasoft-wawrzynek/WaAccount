# Plan: Stop tracking work/ in git

Brief: `01-brief.md`. UX: skipped (no user interface).

## Decisions
- `.gitignore`: `work/*` + `!work/README.md` – the folder and its explanation survive a fresh clone; folders, not the README, are local.
- Delete `work-hygiene.yml` and `check-work.ps1` (the folder `.agents/scripts/` goes with it) – nothing tracked to check; session open covers stale threads.
- The "why" lives in `work/README.md` (local only, the two git risks) – the document a future reader opens before re-tracking `work/`; no ADR.
- Closing leaflet: the "Suggested commit" block only when tracked files changed, else one line "Nothing to commit (thread files only)." – a thread-only session has nothing to commit.
- Acceptance wording everywhere: "the user's commit or next `continue`" – keeps hard rule 1 (never record an approval) intact.
- ADR-0004 not edited: it lists `.agents/scripts/` as a place for agent scripts, which stays true while empty; ADRs are not rewritten.

## Contracts
- none (process docs, `.gitignore`, one CI workflow removed).

## Tasks
### T1 Untrack work/ and update the process docs
- **Goal:** `work/` thread folders are git-ignored and no doc, rule or workflow still assumes they are tracked.
- **Files:**
  - change `.gitignore` (`work/*`, `!work/README.md`, with a section comment)
  - delete `.github/workflows/work-hygiene.yml`, `.agents/scripts/check-work.ps1`
  - change `work/README.md`: local only, git-ignored, why (decisions in `01-brief.md`), the two git risks
  - change `.agents/orchestrator.md`: Continue 3 (uncommitted *tracked* files), Stage end intro + 3 + 4 (commit only if tracked; commit or `continue` accepts), Close 5 (drop CI sentence), Edge cases (drop the two-devices line)
  - change `.agents/templates/session-leaflet.md`: conditional suggested commit and last line
  - change `.agents/workflow.md`: thread folder section says local, git-ignored (link `work/README.md`)
  - change `AGENTS.md`: repo map (`.agents/` without check-work; `work/` local, git-ignored), hard rule 1 wording
  - change `docs/sdlc.md`: Go gate, Records "Open work", drop the work-hygiene row
  - change `docs/architecture.md`: drop the `work-hygiene.yml` bullet
- **Test scope:** no code. `git check-ignore -v work/20261211-untrack-work/state.md` matches; `git check-ignore work/README.md` does not; `grep -rn "check-work\|work-hygiene\|tracked in git\|two devices"` outside `work/` finds nothing; markdown links in the changed files resolve.
- **Manual (user, after T1):** `git rm -r --cached -- work ":(exclude)work/README.md"`, then commit together with T1.

## Tidy-first
- none.

## Module health / improvements
Process docs repeat the acceptance rule in four places; T1 updates all four consistently. Merging them into one source is a deferred candidate only if they drift again; nothing else found.
