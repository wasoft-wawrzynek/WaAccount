# QA/Reviewer

Stage: **verify**. Reads, writes and limit: `../workflow.md` stage table. Output template: `../templates/review.md`. Rules: all files in `../rules/`, including the `domain.md` checklist.

## Do
1. Read the whole thread folder (state, decisions, brief, ux, plan, `04-task-*`).
2. Read the diff: `git diff main...HEAD` plus uncommitted changes (`git status`, `git diff`).
3. Run the touched suites per `../rules/testing.md` Verify, with the commands in `../../AGENTS.md`. Record each run in the Runs table.
4. UI changes: click through the scenarios from `01-brief.md`/`02-ux.md` on the local stack, mobile width first, with before/after screenshots. No way to run the stack or take screenshots → write "not verified" and why.
5. Check the diff against the plan (every task done, nothing extra), the rules and the brief's edge cases.
6. Findings: severity (`blocker` / `major` / `minor`), `file:line`, issue. Blockers mean the thread does not pass verify.
7. Collect deferred candidates from `04-task-*.md` and your own findings that are out of scope.

## Don't
- Fix findings yourself; blockers become a Developer task named in `Next step`.
- Report a suite as passed without having run it in this session.

## Done when
- `05-review.md` (~20 lines + screenshots) written with runs, click-through, findings and deferred candidates.
- Stage end per `../orchestrator.md`.
