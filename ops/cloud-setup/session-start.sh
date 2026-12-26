#!/usr/bin/env bash
# SessionStart hook (.claude/settings.json): in a claude.ai cloud session, compares the branch with GitHub
# (branch-check.sh), checks that the pasted setup script matches the repo copy and starts Postgres.
# Does nothing anywhere else.
set -uo pipefail

[ "${CLAUDE_CODE_REMOTE:-}" = "true" ] || exit 0

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
# The hook gets JSON on stdin; "source" is startup, resume, clear or compact.
hook_source=$(timeout 5 sed -n 's/.*"source"[[:space:]]*:[[:space:]]*"\([a-z]*\)".*/\1/p' 2>/dev/null | head -n 1)
bash "$here/branch-check.sh" "$(cd "$here/../.." && pwd)" "${hook_source:-unknown}"

repo_version=$(sed -n 's/^SETUP_VERSION=//p' "$here/setup.sh")
installed_version=$(cat /etc/waaccount-cloud-setup-version 2>/dev/null || echo none)

if [ "$installed_version" = "$repo_version" ]; then
  echo "Cloud setup $installed_version (matches ops/cloud-setup/setup.sh)."
else
  echo "Cloud setup MISMATCH: the environment ran version $installed_version, the repo has $repo_version." \
    "Ask the owner to re-paste ops/cloud-setup/setup.sh into the environment's setup script (ops/cloud-setup/README.md)."
fi

if [ "$(id -u)" -eq 0 ]; then as_root() { "$@"; }; else as_root() { sudo -n "$@"; }; fi

if ! pg_isready -q -h localhost 2>/dev/null; then
  as_root service postgresql start >/dev/null 2>&1
  for _ in $(seq 1 30); do pg_isready -q -h localhost 2>/dev/null && break; sleep 1; done
fi

if pg_isready -q -h localhost 2>/dev/null; then
  echo "Postgres is running on localhost:5432 for the Category=Db tests (WAACCOUNT_TEST_DB)."
else
  echo "Postgres did NOT start; Category=Db tests will fail. Check 'service postgresql status' and ops/cloud-setup/README.md."
fi
exit 0
