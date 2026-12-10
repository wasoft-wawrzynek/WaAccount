# Full local stack in Docker (optional profile)

- **Why:** the local stack runs Api, Vite and the SWA emulator on the host (`dev-up.ps1`), so a machine without .NET, Node and Functions Core Tools cannot run the app; a compose profile (e.g. `full`) with Api, UI and emulator containers would cover that. Not needed yet; host-based `dev-up` stays the default and the cloud box (no Docker) keeps working the same way.
- **Where:** `app/local-stack/docker-compose.yml`, `app/api/WaAccount.Api/Dockerfile` (exists, unused), `app/ui/`, `app/local-stack/dev-up.ps1`, `docs/local-development.md`
- **Size:** M · **Track:** Lite
- **Source:** 20261203-phase2-local-stack
