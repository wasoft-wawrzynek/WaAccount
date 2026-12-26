#Requires -Version 7.0
<#
.SYNOPSIS
    Dumps the degiro, investments and mortgage schemas into one restorable pg_dump file (custom format).
.DESCRIPTION
    pg_dump runs in a postgres:17-alpine container, so only Docker is needed. Version 17 can dump any older server.
    The connection string (URI form, postgresql://user:password@host:port/database) comes from -ConnectionString or
    the DB_BACKUP_CONNECTION_STRING environment variable. It reaches the container as an environment variable and is
    never printed. A localhost or 127.0.0.1 host is rewritten to host.docker.internal, so the local Docker Postgres
    works too.
    The file is named waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump (UTC). The script writes its full path to the output
    and removes a partial file when pg_dump fails. Restore steps: README.md next to this script.
.EXAMPLE
    ./ops/db-backup/backup-db.ps1
.EXAMPLE
    ./ops/db-backup/backup-db.ps1 -ConnectionString 'postgresql://postgres:postgres@localhost:5433/waaccount' -OutputDirectory ./.local/snapshots
#>
[CmdletBinding()]
param(
    [string]$ConnectionString = $env:DB_BACKUP_CONNECTION_STRING,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../../.local/snapshots')
)

$ErrorActionPreference = 'Stop'
$Image = 'postgres:17-alpine'
$Schemas = @('degiro', 'investments', 'mortgage')

if (-not $ConnectionString) {
    throw 'No connection string: pass -ConnectionString or set DB_BACKUP_CONNECTION_STRING.'
}
if ($ConnectionString -notmatch '^postgres(ql)?://') {
    throw 'The connection string must be a URI: postgresql://user:password@host:port/database.'
}
$containerUri = $ConnectionString -replace '(?<=@)(localhost|127\.0\.0\.1)(?=[:/]|$)', 'host.docker.internal'

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$directory = (Resolve-Path $OutputDirectory).Path
$fileName = 'waaccount-backup-{0:yyyy-MM-ddTHHmm}Z.dump' -f [DateTime]::UtcNow
$filePath = Join-Path $directory $fileName

$schemaArgs = $Schemas | ForEach-Object { "--schema=$_" }
Write-Host "Dumping schemas $($Schemas -join ', ') to $fileName"

$env:WAACCOUNT_BACKUP_URI = $containerUri
try {
    docker run --rm --quiet `
        --add-host=host.docker.internal:host-gateway `
        -e WAACCOUNT_BACKUP_URI `
        -v "${directory}:/backup" `
        $Image `
        sh -c 'pg_dump --dbname="$WAACCOUNT_BACKUP_URI" --format=custom --file="/backup/$0" "$@"' $fileName @schemaArgs
    $exitCode = $LASTEXITCODE
}
finally {
    Remove-Item Env:WAACCOUNT_BACKUP_URI -ErrorAction SilentlyContinue
}

if ($exitCode -ne 0) {
    Remove-Item $filePath -ErrorAction SilentlyContinue
    throw "pg_dump failed with exit code $exitCode."
}

$size = (Get-Item $filePath).Length
Write-Host ("Saved {0} ({1:N0} KB)" -f $filePath, ($size / 1KB))
$filePath
