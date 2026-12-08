# Workflow

## Thread folder `work/<yyyymmdd>-<slug>/`
| File | Kind | Written by |
|---|---|---|
| `state.md` | overwritten | every persona at session end |
| `decisions.md` | append-only, one line + half-sentence reason | anyone |
| `brief.md` | stage output | Analyst |
| `ux.md`, `mockups/*.html` | stage output | UX Designer |
| `plan.md` | stage output | Architect |
| `tasks/NN.md` | one per implement session | Developer |
| `review.md` | stage output | QA/Reviewer |

`state.md` front matter: `thread`, `track`, `stage`, `status`, `updated` (yyyy-mm-dd); optional `parent`, `kind: umbrella`.
Status: `in-progress` (work under way, or stopped mid-stage) → `ready` (last stage or task done; `Next step` comes next) … `closed`. Task rows: `pending | in-progress | done | invalidated`. Implement work starts only after a go on the opening leaflet; no stage waits for approval at its end.

## Stages
| # | Stage | Persona | Reads | Writes | Limit |
|---|---|---|---|---|---|
| 0 | start | Orchestrator | `work/*/state.md`, deferred index | `state.md` (track + reason) | ~15 lines |
| 1 | discovery | Analyst (runs grill) | state, related deferred item or issue, code (skim) | `brief.md` | 1 screen |
| 2 | ux | UX Designer | state, brief, `rules/ux.md`, current screenshots | `ux.md`, optional `mockups/` | 1 screen + mockups |
| 3 | plan | Architect | state, brief, ux, code, layer rules | `plan.md` | 1 screen |
| 4…n | implement | Developer | state, own task, code, layer rules + `rules/testing.md` | code + tests, `tasks/NN.md` | ~10 lines |
| n+1 | verify | QA/Reviewer | whole thread, diff, all rules | `review.md` | ~20 lines + shots |
| n+2 | close | Orchestrator | state, decisions, deferred candidates | `docs/deferred/*`, optional `docs/decisions/*`; deletes the folder | item 3–6 lines |

Persona files: `personas/<analyst|ux-designer|architect|developer|qa-reviewer>.md`. Each persona reads only state + its stage inputs + its rules.

## Tracks (proposed at start, approved by the user)
- **Full:** 0 → 1 → 2 → 3 → 4…n → n+1 → n+2. New features, anything with UI flow or unclear intent.
- **Lite:** 0 → 1+3 in one session (`brief.md` + `plan.md`) → 4…n → n+1 → n+2. Clear intent, no new UX.
- **Fix:** 0 → one Developer session (diagnosis, red, fix, verify; `tasks/01.md` 10–20 lines incl. root cause) → n+2, usually the same session.
- **Abandon:** Close without code: rescue deferred items and issues, delete the folder.

Skipped stages are logged in `decisions.md`.

## Sessions
Session hard rules: `AGENTS.md`. Stage end steps: `orchestrator.md`.
- **Overflow:** stop at green (or a documented red), record the stopping point in `tasks/NN.md`, propose a split.
- **Improvements:** every persona states its improvement assessment ("nothing found" is fine, but explicit). Small ones in the same area with no external contract change → do them. Larger → separate tidy-first task. Anything else → deferred candidate.
- **Rule growth:** after a user correction, propose a one-line rule at session end; it is added only on approval.
- **Cloud session end:** ask where to push (propose the branch the user named).

## Backlog
- Deferred item: `docs/deferred/<slug>.md` from `templates/deferred-item.md`, 3–6 lines. Dedupe against the index first; one problem = one item.
- Once an item becomes a GitHub issue, the file is deleted and the index line links the issue.
- A PR that resolves an item deletes its file in the same change; issues are closed with `Closes #N`.
- Optional **audit** thread (Lite) produces deferred items only.
