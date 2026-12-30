#!/usr/bin/env bash
# WaAccount cloud environment setup. Source copy: ops/cloud-setup/setup.sh.
# Paste it whole into the claude.ai environment's setup script field; see ops/cloud-setup/README.md.
set -euo pipefail

SETUP_VERSION=2026-12-30.1
DOTNET_CHANNEL=10.0
PWSH_VERSION='7.6.*'
DOTNET_DIR=/usr/share/dotnet
TOOLS_DIR=/usr/local/share/dotnet-tools
PG_PASSWORD=postgres

step() { echo "[waaccount-setup] $*"; }
fail() { echo "[waaccount-setup] FAILED: $*" >&2; exit 1; }

if [ "$(id -u)" -eq 0 ]; then
  as_root() { "$@"; }
  as_postgres() { runuser -u postgres -- "$@"; }
else
  as_root() { sudo "$@"; }
  as_postgres() { sudo -u postgres "$@"; }
fi

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
step "version $SETUP_VERSION"

step "checking the image: Node 22+, Postgres"
command -v node >/dev/null || fail "Node.js is missing from the image"
node_major=$(node -p 'process.versions.node.split(".")[0]')
[ "$node_major" -ge 22 ] || fail "Node.js 22+ needed, the image has $(node --version)"
command -v pg_lsclusters >/dev/null || fail "Postgres (pg_lsclusters) is missing from the image"

step "installing .NET SDK $DOTNET_CHANNEL into $DOTNET_DIR"
installer=$(mktemp)
curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$installer" || fail ".NET: cannot download dotnet-install.sh (network allowlist?)"
as_root bash "$installer" --channel "$DOTNET_CHANNEL" --install-dir "$DOTNET_DIR" --no-path || fail ".NET: dotnet-install.sh failed (network allowlist?)"
rm -f "$installer"
as_root ln -sf "$DOTNET_DIR/dotnet" /usr/local/bin/dotnet
as_root mkdir -p /etc/dotnet
echo "$DOTNET_DIR" | as_root tee /etc/dotnet/install_location >/dev/null
grep -q "^${DOTNET_CHANNEL%.0}\." <<<"$(dotnet --list-sdks)" || fail ".NET: SDK $DOTNET_CHANNEL not found after install"

step "installing PowerShell $PWSH_VERSION as a .NET tool"
tool_verb=install
[ -x "$TOOLS_DIR/pwsh" ] && tool_verb=update
as_root env DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 \
  dotnet tool "$tool_verb" --tool-path "$TOOLS_DIR" PowerShell --version "$PWSH_VERSION" \
  || fail "PowerShell: dotnet tool $tool_verb failed (NuGet reachable?)"
as_root ln -sf "$TOOLS_DIR/pwsh" /usr/local/bin/pwsh
pwsh --version >/dev/null || fail "PowerShell: pwsh does not start"

step "setting the postgres password for TCP logins"
as_root service postgresql start || fail "Postgres: cannot start the service"
for _ in $(seq 1 30); do pg_isready -q -h localhost && break; sleep 1; done
pg_isready -q -h localhost || fail "Postgres: not accepting connections on localhost"
as_postgres psql -q -c "ALTER USER postgres PASSWORD '$PG_PASSWORD';" || fail "Postgres: cannot set the password"
PGPASSWORD=$PG_PASSWORD psql -h localhost -U postgres -d postgres -tAc 'select 1' >/dev/null || fail "Postgres: TCP login as postgres failed"

echo "$SETUP_VERSION" | as_root tee /etc/waaccount-cloud-setup-version >/dev/null
step "done: dotnet $(dotnet --version), $(pwsh --version), node $(node --version), $(psql --version)"
