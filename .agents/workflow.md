# Workflow

## Thread folder `work/<yyyymmdd>-<slug>/`
One folder per active thread, local to the machine where the thread runs; the whole `work/` folder is git-ignored and absent from a fresh clone (`start` creates it). A thread folder is deleted at Close; lasting knowledge moves to `docs/deferred/`, the documents it concerns and, for app-wide decisions, `docs/adr/`.

- **Why not tracked:** tracked thread files cost a bookkeeping commit after every session, and moving a thread between devices mid-way was not used in practice. Accepted loss: a thread cannot move to another device or cloud session, its files have no history or backup, and a lost disk loses open threads. Re-tracking `work/` means bringing back those commits and a CI check for closed threads.
- **Git risks:** checking out a commit from before `work/` was untracked can overwrite or delete the local thread files, so branch only from that commit or later. `git clean -x` or `-X` deletes ignored files, thread folders included; it needs the user's explicit request (`rules/git.md`).

| File | Kind | Written by |
|---|---|---|
| `state.md` | overwritten | every persona at session end |
| `decisions.md` | append-only, one line + half-sentence reason | anyone |
| `01-brief.md` | stage output | Analyst |
| `02-ux.md`, `02-mockup-*.html` | stage output | UX Designer |
| `03-plan.md` | stage output | Architect |
| `04-task-NN.md` | one per implement session | Developer |
| `05-review.md` | stage output | QA/Reviewer |

Stage outputs start with their stage number (`#` in the table below), so the folder lists them in the order they were written; files are flat, no subfolders. `state.md` and `decisions.md` span the whole thread and carry no number.

`state.md` front matter: `thread`, `track`, `stage`, `status`, `updated` (yyyy-mm-dd); optional `parent`, `kind: umbrella`.
Status: `in-progress` (work under way, or stopped mid-stage) → `ready` (last stage or task done; `Next step` comes next) … `closed`. Task rows: `pending | in-progress | done | invalidated`. Implement work starts only after a go on the opening leaflet; no stage waits for approval at its end.

## Stages
| # | Stage | Persona | Reads | Writes | Limit |
|---|---|---|---|---|---|
| 0 | start | Orchestrator | `work/*/state.md`, deferred index | `state.md` (track + reason) | ~15 lines |
| 1 | discovery | Analyst (runs grill) | state, related deferred item or issue, code (skim) | `01-brief.md` | 1 screen |
| 2 | ux | UX Designer | state, brief, `rules/ux.md`, current screenshots | `02-ux.md`, optional `02-mockup-*.html` | 1 screen + mockups |
| 3 | plan | Architect | state, brief, ux, code, layer rules | `03-plan.md` | 1 screen |
| 4 | implement (one session per task) | Developer | state, own task, code, layer rules + `rules/testing.md` | code + tests, `04-task-NN.md` | ~10 lines |
| 5 | verify | QA/Reviewer | whole thread, diff, all rules | `05-review.md` | ~20 lines + shots |
| 6 | close | Orchestrator | state, decisions, deferred candidates | `docs/deferred/*`, docs touched by lasting decisions, rarely `docs/adr/*`; deletes the folder | item 3–6 lines |

Persona files: `personas/<analyst|ux-designer|architect|developer|qa-reviewer>.md`. Each persona reads only state + its stage inputs + its rules.

## Tracks (proposed at start, approved by the user)
- **Full:** 0 → 1 → 2 → 3 → 4 (× tasks) → 5 → 6. New features, anything with UI flow or unclear intent.
- **Lite:** 0 → 1+3 in one session (`01-brief.md` + `03-plan.md`) → 4 (× tasks) → 5 → 6. Clear intent, no new UX.
- **Fix:** 0 → one Developer session (diagnosis, red, fix, verify; `04-task-01.md` 10–20 lines incl. root cause) → 6, usually the same session.
- **Abandon:** Close without code: rescue deferred items and issues, delete the folder.

Skipped stages are logged in `decisions.md`.

## Sessions
Session hard rules: `AGENTS.md`. Stage end steps: `orchestrator.md`.
- **Overflow:** stop at green (or a documented red), record the stopping point in `04-task-NN.md`, propose a split.
- **Improvements:** every persona states its improvement assessment ("nothing found" is fine, but explicit). Small ones in the same area with no external contract change → do them. Larger → separate tidy-first task. Anything else → deferred candidate.
- **Rule growth:** after a user correction, propose a one-line rule at session end; it is added only on approval.
- **Cloud sessions** (claude.ai/code, also from the phone; `CLAUDE_CODE_REMOTE=true`): Fix track only, started and closed in one session. Why: the thread folder lives on the cloud VM and is lost with it (Thread folder above), so a thread that spans sessions stays on a local machine. The cloud runs `dotnet test` incl. `Category=Db`, `npm test`, `npm run lint` and `npm run build`; of the agent tools only `gh` works, through REST recipes (`tools/README.md`). Setup and its limits: `../ops/cloud-setup/README.md`.
- **Cloud session end:** commit only when the user asks (the cloud asks before `git commit`). The platform pushes to its own `claude/<name>` branch and opens the PR itself; name both in the closing leaflet. No `dev-up` in the cloud (`../ops/cloud-setup/README.md`, Limits).

## Backlog
- Deferred item: `docs/deferred/<slug>.md` from `templates/deferred-item.md`, 3–6 lines. Dedupe against the index first; one problem = one item.
- Once an item becomes a GitHub issue, the file is deleted and the index line links the issue.
- A PR that resolves an item deletes its file in the same change; issues are closed with `Closes #N`.
- Optional **audit** thread (Lite) produces deferred items only.
