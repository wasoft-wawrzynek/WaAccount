# Decisions (append-only)

- 2026-12-01 Spec D1–D24 approved by the user (`spec.md`).
- 2026-12-02 Phase 1 bootstrapped by hand: Orchestrator/Analyst stages skipped, `spec.md` serves as the brief — the process does not exist yet.
- 2026-12-02 Umbrella thread tracks phases only; each phase gets its own Lite thread folder.
- 2026-12-02 Phase 1 task order changed: rules (merge of both `copilot-instructions.md`) before the root file becomes a pointer — otherwise the content is lost mid-phase.
- 2026-12-02 C1 (proposed): `CLAUDE.md` = `@AGENTS.md` import, not a "go read" sentence — Claude Code then loads it automatically.
- 2026-12-02 C2 (proposed): Claude `ask` rules in committed `.claude/settings.json`, not `settings.local.json` — local files never reach the cloud or other devices, so D15 would not be enforced there.
- 2026-12-02 C3 (for Phase 2): `IGoogleDriveService`/`IGoogleSheetService` live in `WaAccount.Invoices`; `WaAccount.Degiro` references only Common + Degiro.Database and uses both Drive and Sheets. The seams must move to `WaAccount.Common` (or Degiro gets its own) — not a cross-module reference.
- 2026-12-02 C4: `gh` CLI is not installed on this machine; label changes in Phase 1 need it installed (or the web UI).
- 2026-12-02 C1, C2 accepted by the user.
- 2026-12-02 C3 decided: move the Google (Drive, Sheets) seam interfaces to `WaAccount.Common`; Invoices and Degiro both use them (Phase 2 tidy-first replaces spec §7 wording).
- 2026-12-02 C4 resolved: `gh` 2.106.0 installed via winget; `gh auth login` is a one-off user step before T4 labels.
- 2026-12-02 Phase 1 plan approved by the user (order T1 → T2 rules → T3 personas → T4).
- 2026-12-02 Stale Copilot rules are deleted, not rewritten — recreated later through the normal rule-growth process (spec §6).
- 2026-12-02 T1: umbrella threads are never resolved by `continue` (Orchestrator follows their next step); a tie on `updated` → ask, not guess — both threads here share a date, so D7 alone was ambiguous.
- 2026-12-02 T1 approved by the user, incl. umbrella-skip and tie-ask rules.
