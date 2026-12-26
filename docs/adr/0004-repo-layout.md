# ADR-0004: Repo layout: app code under app/, agent tooling under .agents/

- **Date:** 2026-12-10
- **Status:** Accepted

## Context
The root mixed app code (`api/`, `ui/`, `templates/`, `docker-compose.yml`, `scripts/`) with agent tooling and shared folders. Phase 4 was about to add a root `tools/`.

## Decision
App code lives under `app/` (`api/`, `ui/`, `email-templates/`, `local-stack/`). Agent tooling lives under `.agents/` (`scripts/`, Phase 4 `tools/`). Only shared folders stay at the root: `docs/`, `ops/`, `work/`, `.claude/`, `.github/`, and the git-ignored `.local/` (local snapshots in `.local/snapshots/`).

## Consequences
New app code, scripts or tools go into `app/` or `.agents/`, not the root. `.local/` stays at the root because `LocalDirectory` (finds `.git`), Playwright, the e2e artifact upload and `dev-common.ps1` all expect it there. `dev-down -Reset` deletes only the stack's own `.local/` folders, by name.
