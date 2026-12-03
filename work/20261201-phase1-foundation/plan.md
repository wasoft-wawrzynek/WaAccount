# Plan: Phase 1 – Foundation

Brief: `../20261201-agentic-workspace/spec.md` §11 Phase 1. One task = one session. No git state changes, no commits.

## Decisions
- Order T1 → T2 → T3 → T4; T2 before T3 because personas link rules and the root `copilot-instructions.md` may become a pointer only after its content is merged.
- No code changes, so no unit tests. Test scope per task = **doc checks**: every path referenced exists, each file within its length limit (spec §4), English only, no duplicate content between files (one fact, one place).
- Approved deviations from spec: C1 `CLAUDE.md` = `@AGENTS.md`; C2 committed `.claude/settings.json` instead of `settings.local.example.json`.
- Stale or code-contradicting rules are **deleted**, not rewritten (user decision); they return later via approved one-line rules.

## Tasks

### T1 Core process
- **Goal:** an agent that opens the repo knows the process, thread layout and how to start/continue.
- **Files (add):** `AGENTS.md` (entry: repo map, links, hard rules – max ~40 lines), `.agents/orchestrator.md` (start/continue/close, approval gate D6/D7, edge cases §10), `.agents/workflow.md` (tracks Full/Lite/Fix/Abandon, stage table, limits, session overflow), `.agents/templates/{state,brief,ux,plan,task,review,decisions,deferred-item}.md`, `work/README.md`, `docs/deferred/README.md` (index), `docs/decisions/README.md`.
- **Test scope:** doc checks; dry run: Orchestrator `continue` resolves to this thread and prints the one-line status.

### T2 Rules + Copilot pointer
- **Goal:** one source of coding rules; Copilot reads it.
- **Files:** add `.agents/rules/{general,backend,frontend,testing,ux,git}.md`; change `.github/copilot-instructions.md` → pointer to `AGENTS.md`; delete `api/.github/copilot-instructions.md`.
- **Merge = union minus stale rules.** Delete any rule that is outdated or contradicted by the code; list deletions in `tasks/02.md`. Known so far:
  - "Project Structure" (lists non-existent `WaBookkeep`, "Contract projects") → delete; `AGENTS.md` repo map (T1) is generated from the `.sln`.
  - "Use default constructors" (contradicts 118 files with primary constructors) → delete.
  - `testing.md` from spec D12/D13/§6; `git.md` from D15; `ux.md` = mobile-first only (more after the first UX stage).
- **Test scope:** doc checks; diff of both old files vs new rules shows no lost rule; Copilot Chat in VS Code answers "what are the backend rules?" from the new files (also verifies `chat.useAgentsMdFile`, spec §12).

### T3 Personas + grill + Claude adapter
- **Goal:** each persona is loadable in one file; works in Claude Code and Copilot.
- **Files (add):** `.agents/personas/{analyst,ux-designer,architect,developer,qa-reviewer}.md` (reads/writes/limits from spec §4, improvement assessment §5), `.agents/skills/grill.md` (D21), `CLAUDE.md` (`@AGENTS.md`), `.claude/skills/grill/SKILL.md` (pointer), `.claude/settings.json` (`ask` for state-changing git: commit, push, merge, rebase, reset, checkout, switch, stash, tag, branch -d/-D; `deny` push to `main` and `--force`).
- **Test scope:** doc checks; in Claude Code: `/grill` is listed, `git commit` triggers a prompt, `git status` does not.

### T4 Cleanup, moves, .gitignore, labels
- **Goal:** no obsolete tooling; `tools/` free for the agent CLIs of Phase 4.
- **Files:**
  - delete `tools/postman/` (7 files, no references found).
  - move `tools/google/GoogleApiAuth` → `ops/google-oauth/` with its `readme.md`; delete the placeholder `secret/client_secret.json`, git-ignore `secret/`, adjust the readme line that says "replace the existing placeholder file".
  - move `tools/supabase` → `ops/db-backup/`: keep `backup-db.js` (snapshot path `../../snapshots` still valid at same depth), delete `restore-db.js` and the `restore`/`restore:test`/`backup:test` scripts; remove the restore sections from README/QUICK_START, merge `USAGE.txt` into README.
  - merge `api/WaAccount.Invoices/GoogleApiAuth.md` into `ops/google-oauth/README.md` (one guide; drop its service-account method — the code supports OAuth only, `GoogleCredentialFactory.cs`) and delete it; the readme names the config keys of both Invoices and Degiro.
  - `.gitignore`: `tools/*/.env`, `.local/`, `.claude/settings.local.json`.
- **GitHub labels** (outward-facing; `gh` installed, user runs `gh auth login` once): list first, report which default labels are on issues, then create `refactor`, `tech-debt`, `layer:ui|api|db|infra`, `size:S|M|L` and delete defaults **only after user confirms the list**.
- **Test scope:** `dotnet build api/WaAccount.Api.sln` (sanity, moved tools are outside the sln); `node ops/db-backup/backup-db.js` without env exits with usage; `grep` finds no `tools/postman|tools/supabase|tools/google` references.

### T5 App overview + domain checklist
- **Goal:** agents know what the app does, why each module exists and how it ships, and Architect and QA/Reviewer check the domain risks an agent misses without being told (added 2026-12-03, after T3 review). Pre-existing app/module docs were deleted on 2026-12-03 (user decision: start from scratch); only the setup guides of the ops tools remain, so this is the only app-level doc.
- **Files:**
  - add `docs/architecture.md` (~1 screen): purpose and audience; one paragraph per module (goal, inputs/outputs, DB schema); shared parts (auth, currency/NBP, Schedules); runtime (SWA, Functions, Supabase, Google, Resend); CI/CD per workflow; ops tools (`ops/google-oauth`, `ops/db-backup`) in one line each. Structure, data flow and CI from the code; module goals from a short grill with the user — never invented.
  - change `AGENTS.md` repo map: link `docs/architecture.md` (link, not import); `.agents/personas/{analyst,architect}.md` read it, `developer.md` reads its module section.
  - add `.agents/rules/domain.md` (5–8 one-line rules: money precision/rounding, currency conversion and rate date, dates/tax year/timezone, per-user data isolation, idempotent schedules, migration safety); change `.agents/personas/{architect,qa-reviewer}.md` to load it.
- **Order:** overview first, the checklist builds on it.
- **Rules:** each checklist point verified against the code before it is proposed; added only on user approval (spec §6).
- **Test scope:** doc checks (paths exist, one screen, no fact repeated from `AGENTS.md`); every checklist rule cites the code pattern it is based on in `tasks/05.md`.

## Module health / improvements
- Found: stale rule content (T2), stale and oversized docs (deleted 2026-12-03, replaced by T5), Phase 2 seam problem (umbrella C3). Nothing else in Phase 1 scope.
