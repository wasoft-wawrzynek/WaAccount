# Run dev-up in a cloud session

- **Why:** a cloud session cannot start the local stack, so UI or end-to-end checks from the phone are impossible; only the test suites run there.
- **Where:** `ops/cloud-setup/{setup.sh,session-start.sh}`; `app/local-stack/dev-up.ps1` only if its prerequisites check must change.
- **Known blockers:** the Docker daemon is not running (`service docker start` fails on `ulimit`; `dockerd` in the background dies with the command that started it, so the hook would need to detach it, e.g. `setsid`/`nohup`); `func` is not installed. Image pulls (`postgres:16-alpine` from Docker Hub, `azurite` from `mcr.microsoft.com`) were never reached, so the network allowlist is unknown.
- **Size:** M · **Track:** Lite
- **Source:** 20261219-phase5-cloud
