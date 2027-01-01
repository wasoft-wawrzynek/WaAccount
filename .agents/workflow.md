# Workflow

## Thread folder `work/<yyyymmdd>-<slug>/`
One folder per active thread, named `work/<yyyymmdd>-<N>-<slug>/` when it works on GitHub issue #N (Backlog, Issue status), local to the machine where the thread runs (a cloud thread travels on its branch, below); the whole `work/` folder is git-ignored and absent from a fresh clone (`start` creates it). A thread folder is deleted at Close; lasting knowledge moves to the documents it concerns, for app-wide decisions to `docs/adr/`, and work worth doing later to GitHub issues (Backlog, below).

- **Why not tracked:** tracked thread files cost a bookkeeping commit after every session, and moving a thread between devices mid-way was not used in practice. Accepted loss: a thread cannot move to another device, its files have no history or backup, and a lost disk loses open threads. Re-tracking `work/` means bringing back those commits and a CI check for closed threads.
- **Cloud exception:** in a cloud session (`CLAUDE_CODE_REMOTE=true`) the VM is gone after the session, so the thread folder travels on the thread's branch (`branch:` in `state.md`, chosen at Start): it is staged with `git add -f work/<slug>/` and committed with the session's work, and Close deletes it in a commit. Not a separate state branch, PR comments or a gist: the platform may push only the session's branch, and the others need more tooling over REST only. `.gitignore` stays as it is. The thread still lives on one device: a cloud thread continues only in the cloud, on its branch. A Fix that starts and closes in one session never commits `work/`, so it may go on any branch. Every PR whose commits touched `work/` is squash-merged, so thread files never reach the target branch's history (the repo goes public); `pr-no-thread-files.yml` flags such PRs and fails every PR whose head still has `work/`.
- **Git risks:** checking out a commit from before `work/` was untracked can overwrite or delete the local thread files, so branch only from that commit or later. A branch with a committed thread folder, checked out locally, puts tracked files in `work/`; switching away removes them again, so don't run local threads on such a branch. `git clean -x` or `-X` deletes ignored files, thread folders included; it needs the user's explicit request (`rules/git.md`).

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

`state.md` front matter: `thread`, `track`, `branch` (where the thread's work goes, chosen at Start), `stage`, `status`, `updated` (yyyy-mm-dd); optional `issue` (the GitHub issue number; it wins if the folder name differs), `parent`, `kind: umbrella` (an umbrella has no `branch`).
Status: `in-progress` (work under way, or stopped mid-stage) → `ready` (last stage or task done; `Next step` comes next) … `closed`. Task rows: `pending | in-progress | done | invalidated`. Implement work starts only after a go on the opening leaflet; no stage waits for approval at its end.

## Stages
| # | Stage | Persona | Reads | Writes | Limit |
|---|---|---|---|---|---|
| 0 | start | Orchestrator | `work/*/state.md`, GitHub issues | `state.md` (track + reason) | ~15 lines |
| 1 | discovery | Analyst (runs grill) | state, related issue, code (skim) | `01-brief.md` | 1 screen |
| 2 | ux | UX Designer | state, brief, `rules/ux.md`, current screenshots | `02-ux.md`, optional `02-mockup-*.html` | 1 screen + mockups |
| 3 | plan | Architect | state, brief, ux, code, layer rules | `03-plan.md` | 1 screen |
| 4 | implement (one session per task) | Developer | state, own task, code, layer rules + `rules/testing.md` | code + tests, `04-task-NN.md` | ~10 lines |
| 5 | verify | QA/Reviewer | whole thread, diff, all rules | `05-review.md` | ~20 lines + shots |
| 6 | close | Orchestrator | state, decisions, issue candidates | GitHub issues the owner picks, docs touched by lasting decisions, rarely `docs/adr/*`; deletes the folder | issue 3–6 lines |

Persona files: `personas/<analyst|ux-designer|architect|developer|qa-reviewer>.md`. Each persona reads only state + its stage inputs + its rules.

## Tracks (proposed at start, approved by the user)
- **Full:** 0 → 1 → 2 → 3 → 4 (× tasks) → 5 → 6. New features, anything with UI flow or unclear intent.
- **Lite:** 0 → 1+3 in one session (`01-brief.md` + `03-plan.md`) → 4 (× tasks) → 5 → 6. Clear intent, no new UX.
- **Fix:** 0 → one Developer session (diagnosis, red, fix, verify; `04-task-01.md` 10–20 lines incl. root cause) → 6, usually the same session.
- **Abandon:** Close without code: offer its issue candidates as at Close, delete the folder.

Skipped stages are logged in `decisions.md`.

## Sessions
Session hard rules: `AGENTS.md`. Stage end steps: `orchestrator.md`.
- **Overflow:** stop at green (or a documented red), record the stopping point in `04-task-NN.md`, propose a split.
- **Improvements:** every persona states its improvement assessment ("nothing found" is fine, but explicit). Small ones in the same area with no external contract change → do them. Larger → separate tidy-first task. Anything else → issue candidate.
- **Rule growth:** after a user correction, propose a one-line rule at session end; it is added only on approval.
- **Cloud sessions** (claude.ai/code, also from the phone; `CLAUDE_CODE_REMOTE=true`): every track, over as many sessions as it needs; the thread folder is committed on the thread's branch (Thread folder, cloud exception). A thread started locally stays local and one started in the cloud stays in the cloud. The cloud runs `dotnet test` incl. `Category=Db`, `npm test`, `npm run lint` and `npm run build`; of the agent tools only `gh` works, through REST recipes (`tools/README.md`). Setup and its limits: `../ops/cloud-setup/README.md`.
- **Cloud session end:** the agent commits and pushes on its own (`rules/git.md`, Cloud sessions): every turn that ends with changed files ends with a commit, `work/<slug>/` included (not in a Fix), and a push to the thread's branch, so the thread is never lost with the VM and the platform's Stop hook finds nothing to commit. If the platform refuses a push to a branch other than its own session branch, say so and suggest a new session started on the thread's branch. The closing leaflet names the commit, the branch and the PR, if any. The next session must start on that branch (`../ops/cloud-setup/README.md`, Continue a thread). The PR stays red on `pr-no-thread-files.yml` until Close; the owner squash-merges it after that. No `dev-up` in the cloud (`../ops/cloud-setup/README.md`, Limits).

## Backlog
- **GitHub issues are the only backlog.** Work worth doing later gets an issue (`templates/issue.md`, 3–6 lines); anything else is dropped and written down nowhere. Never keep a to-do in a repo file: no backlog folder, index, TODO list or "later" note in a README or a code comment. A doc may describe a known limit and link its issue. Why: a second list in files was invisible on GitHub, had no labels or Status, and had to be kept in sync by hand.
- **Issue candidates** are findings noted in the thread folder (`04-task-*.md`, `05-review.md`) while the thread runs. At Close, or at the end of a session outside a thread, the owner picks which become issues, and the rest are dropped. Dedupe against open and closed issues first; one problem = one issue.
- **Session:** every issue has exactly one label, `session:cloud` or `session:local`, which says where the work can be developed, not where the code runs. `local` = a step needs the owner's computer: `dev-up`/Docker, or an agent tool marked "no" under Cloud in `tools/README.md`; otherwise `cloud`. Update it when that changes.
- A PR that resolves an issue closes it with `Closes #N`.
- **Issue status:** a thread with `issue: <N>` moves that issue's native Status (the Issues sidebar): Start → In progress; work ready → In review, at the end of a verify with no blockers (a Fix: at Close); merge of the PR with `Closes #N` → Done, set by GitHub; Abandon → Backlog, the issue stays open with no comment, and only the owner closes it as Not planned. In review does not mean "PR opened": in the cloud the platform opens the PR at the first push, long before the work is ready. Why the native Status, not labels or a Projects v2 board: the owner already sets it by hand, and it needs no extra labels and no `project` token scope. A failed write (the Preview API changed, GraphQL blocked in the cloud) → the leaflet names the status for the owner to set by hand; the thread never waits on it. Steps: `orchestrator.md`; recipes: `tools/README.md`, Issue status.
- Optional **audit** thread (Lite) produces issue candidates only.
