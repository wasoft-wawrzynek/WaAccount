# Decisions (append-only)

- 2026-12-08 Thread started from the parent thread's next step; dedupe: no deferred item or open thread covers CI.
- 2026-12-08 Track Lite approved: intent is set by spec §11 Phase 3, no UI flow; open points are settled by the grill in discovery.
- 2026-12-08 Skipped ux: CI workflows only, no user interface.
- 2026-12-08 Backup = pg_dump of the three module schemas, age-encrypted, to a Google Drive folder from config, monthly, newest 12 kept; `backup-db.js` retired; replaces spec D23's weekly GitHub artifact with 90-day retention — the user wants backups out of GitHub's reach (#65 plans a public repo); `docs/decisions/` candidate.
- 2026-12-08 `weekly-db-backup.yml` renamed `db-backup.yml` — the schedule is now monthly.
- 2026-12-08 Separate `pr-e2e-tests.yml` (Playwright on the dev-up stack, PRs touching `ui/**` or `api/**`) added to Phase 3 scope by the user; #66 gets automatic Playwright runs against TEST.
- 2026-12-08 Node 22 everywhere (CI, deploy, `engines`, docs) — Vitest 5 and jsdom need ≥ 22.12.
- 2026-12-08 Db tests fail in CI via an explicit `WAACCOUNT_TEST_DB_REQUIRED` flag, not the implicit `CI` variable — local behaviour stays unchanged.
- 2026-12-08 pg_dump runs in a `postgres:17-alpine` container locally and in CI — no client install, and it can dump older servers.
- 2026-12-08 Backup encryption dropped by the user: the Drive folder is private and the data is not that sensitive; no `age`, no `backup.age.pub` (spec §11 Phase 3 file list and D23 change accordingly).
- 2026-12-08 T7 SDLC overview (`docs/sdlc.md`) added to the end of the phase by the user: the repo goes public (#65), and reviewers, auditors and new joiners need the process on one screen without reading `.agents/`. It comes last so it describes the finished CI and backup setup.
- 2026-12-09 T8 added after verify by the user: fix review findings 2–3 (PR path filters, sdlc wording) before Close, not deferred.
- 2026-12-09 Close inputs from the user: no deferred items (outdated deploy actions dropped, path filters fixed in T8), so no issues; only the backup decision (monthly to Drive, newest 12, replaces spec D23) goes to `docs/decisions/`.
