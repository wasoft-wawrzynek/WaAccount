# Run the PR test workflows on PRs into feature branches

- **Why:** `pr-backend-tests.yml`, `pr-frontend-tests.yml` and `pr-e2e-tests.yml` trigger only on PRs into `main`, so a PR into a `feature/*` branch (e.g. a Fix from a cloud session on the phone) shows only `pr-no-thread-files.yml` and is merged on the cloud session's own test results alone.
- **Where:** `.github/workflows/pr-{backend,frontend,e2e}-tests.yml` (`on.pull_request.branches`); `ops/cloud-setup/README.md` (In a session, Branch and PR), which says that such PRs get no tests.
- **Size:** S · **Track:** Fix
- **Source:** 20261219-phase5-cloud
