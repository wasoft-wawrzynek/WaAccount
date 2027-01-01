---
thread: 20270101-89-cloud-dev-up
track: Lite
branch: feature/cloud-dev-up
issue: 89
stage: plan
status: in-progress
updated: 2027-01-01
---

# State

**Next step:** finish the grill (open: is the Playwright smoke test in scope; then confirm the edge cases), then write `01-brief.md` and `03-plan.md`.

Spike in the cloud VM (2027-01-01, "Default" environment, nothing changed in the repo):
- `setsid nohup dockerd > log 2>&1 < /dev/null &` starts the daemon and it survives the command that started it. Both images pull. Not tried yet: starting it from the SessionStart hook.
- `setup.sh` passes (43 s), `npm ci` takes 18 s.
- `func`: `npm install -g azure-functions-core-tools@4` fails, its shrinkwrap points at `pkgs.dev.azure.com` (blocked). Works: the zip from `cdn.functions.azure.com` (link and sha2 in `public/cli-feed-v4.json`), 4.17.0, 571 MB, 1.3 GB unpacked.
- `dev-up.ps1 -Seed default -WithSchedules` passes unchanged in 1 min 49 s; `dev-down.ps1` stops it.
- `npm run e2e` fails as is, for two reasons: Playwright 1.65.2 wants browser build 1255 and the image has 1243 (`/opt/pw-browsers/chromium`); the emulator login page loads jQuery 3.2.1 from `ajax.aspnetcdn.com` (blocked), so nobody can log in. With temporary workarounds for both (`executablePath`, jQuery served from the npm package) the smoke test passes in 10 s.
- Environments: the spike ran in "Default" (no setup script; the owner allowed `builds.dotnet.microsoft.com` and `cdn.functions.azure.com` there). "WaAccount" (setup script, test DB variables) allows `dot.net` and `builds.dotnet.microsoft.com`, so it still lacks `cdn.functions.azure.com`.
- Issue Status not set: GraphQL is blocked in the cloud; the owner sets In progress by hand.

| Task | Status |
|---|---|
