# Decisions (append-only)

- 2026-12-09 Track Lite approved: clear intent from the chat proposal, no UI change.
- 2026-12-09 Skipped ux: no user-facing change.
- 2026-12-09 Scope from the user (chat proposal): `api/`, `ui/` → `app/api/`, `app/ui/`; `templates/` → `app/email-templates/`; `docker-compose.yml` + `scripts/dev-*.ps1` → `app/local-stack/`; `scripts/check-work.ps1` → `.agents/scripts/`; Phase 4 tools go to `.agents/tools/` (not root `tools/`); `snapshots/` → `.local/snapshots/`; `docs/`, `ops/`, `work/`, `.claude/`, `.github/` stay at the root.
- 2026-12-09 Runs before Phase 4 so its tools land in `.agents/tools/` directly.
- 2026-12-10 `dev-down -Reset` deletes only the stack's own `.local/` folders: `.local/snapshots/` must survive a reset.
- 2026-12-10 Folders moved whole on this machine only, ignored files unread; no instructions for other devices: the owner works on this one machine.
- 2026-12-10 Deploy workflows checked by a local replay of their build commands, then by watching the post-merge runs: they cannot be dispatched from a branch.
- 2026-12-10 Old paths updated everywhere, `docs/decisions/` included: every path must lead to a real file.
