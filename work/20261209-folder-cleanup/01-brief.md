# Brief: Folder clean-up before Phase 4

- **Goal:** the repo root holds only app code under `app/`, agent tooling under `.agents/`, and the shared folders (`docs/`, `ops/`, `work/`, `.claude/`, `.github/`); everything builds, tests and deploys from the new paths.
- **Feeling:** the user's chat proposal (2026-12-09): `api/`, `ui/` → `app/api/`, `app/ui/`; `templates/` → `app/email-templates/`; `docker-compose.yml` + `scripts/dev-*.ps1` → `app/local-stack/`; `scripts/check-work.ps1` → `.agents/scripts/`; Phase 4 tools go to `.agents/tools/`; `snapshots/` → `.local/snapshots/`. On the left-over local files: "it's the only machine, where it's going to be done".
- **Audience:** the owner and agents, on this Windows machine; CI and deploy on GitHub runners.
- **Non-goals:** no behaviour change except the `-Reset` scope below; no edits to GitHub issue or PR texts; no "after pulling" instructions for other devices; Phase 4 tools themselves are not created here.
- **Source:** conversation (`decisions.md`, 2026-12-09 scope line); grill on 2026-12-10.

## Edge cases (AI-proposed, user-confirmed)
- `dev-down.ps1 -Reset` used to delete all of `.local/`, which would now include `.local/snapshots/` → `-Reset` deletes only what the stack creates (`.local/dev`, `fixtures`, `outbox`, `playwright`); local backups survive.
- Git-ignored files in `api/` and `ui/` (`local.settings.json`, `*.user`, `.vs/`, `TestResults/`, `bin`/`obj`, `node_modules`, `dist`) → the folders are moved whole on this machine, files travel unread; no instructions for other devices.
- `deploy-swa.yml` and `deploy-schedules.yml` run only after the merge to `main` → their build commands are replayed locally with the new paths before the merge; the owner watches both deploy runs after the merge; a failure gets a Fix thread.
- Old paths in `docs/decisions/` and `docs/deferred/` → updated like live docs (the decisions themselves stay unchanged); `git grep` for old paths is empty, with no exceptions.

## Improvement assessment
The `-Reset` scope is fixed in this thread (edge case 1). Nothing else found: path handling is already centralised (`dev-common.ps1` `RepoRoot`, `LocalDirectory` finds `.git`).
