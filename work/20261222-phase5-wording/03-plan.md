# Plan: Two wording fixes from the phase 5 review

Brief: `01-brief.md`. UX: skipped.

## Decisions
- Name the acceptance run by its date – thread task ids stop resolving once the thread folder is deleted.
- Keep the `AGENTS.md` addition to one clause and leave the details in `.agents/workflow.md` – the repo map stays short, with one source for the rule.

## Contracts
- none

## Tasks
### T1 Fix both wordings
- **Goal:** Apply the two text changes below, nothing else.
- **Files:**
  - change `ops/cloud-setup/README.md`, "Branch and PR": "Seen in the T3 acceptance run" -> "Seen in the 2026-12-20 acceptance run"
  - change `AGENTS.md`, repo map, start of the `work/` line: "active threads, local and git-ignored; in a cloud session the thread folder is committed on the thread's branch (see `.agents/workflow.md`)"; the rest of the line stays
- **Test scope:** none, docs only; the diff shows exactly one changed line per file.

## Tidy-first
- none

## Module health / improvements
Nothing found.
