#Requires -Version 7.0
<#
.SYNOPSIS
    Runs SQL on the Supabase test project with psql in Docker; read-only unless -Write is passed.
.DESCRIPTION
    Agent tool, see README.md next to this script. The connection string (Npgsql form, like WAACCOUNT_TEST_DB_CONNECTION)
    comes from SUPABASE_CONNECTION in the tool's .env. Every run prints the target with a masked password to the host, then
    the result as tab-separated text to the output. The whole input runs in one transaction, read-only unless -Write.
    Each result set is capped at -MaxRows rows; a truncated result says so.
.EXAMPLE
    ./.agents/tools/supabase/query.ps1 -Sql 'select count(*) from mortgage.installments'
.EXAMPLE
    ./.agents/tools/supabase/query.ps1 -File ./.local/fix.sql -Write
#>
[CmdletBinding(DefaultParameterSetName = 'Sql')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Sql', Position = 0)]
    [string]$Sql,
    [Parameter(Mandatory, ParameterSetName = 'File')]
    [string]$File,
    [switch]$Write,
    [ValidateRange(1, [int]::MaxValue)]
    [int]$MaxRows = 500,
    [string]$EnvFile = (Join-Path $PSScriptRoot '.env')
)

$ErrorActionPreference = 'Stop'
$Image = 'postgres:17-alpine'
$Readme = '.agents/tools/supabase/README.md'
$VariableName = 'SUPABASE_CONNECTION'

function Stop-Query([string]$Message, [int]$Code = 2) {
    [Console]::Error.WriteLine("[x] $Message")
    exit $Code
}

function Read-EnvFile([string]$Path) {
    $values = @{}
    foreach ($line in Get-Content -LiteralPath $Path) {
        if ($line -match '^\s*(#|$)') { continue }
        $name, $value = $line -split '=', 2
        if ($null -eq $value) { continue }
        $values[$name.Trim()] = $value.Trim() -replace '^(["''])(.*)\1$', '$2'
    }
    return $values
}

function Get-ConnectionPart([string]$ConnectionString, [string[]]$Names) {
    $pattern = "(?i)(?:^|;)\s*(?:$($Names -join '|'))\s*=\s*([^;]*)"
    $match = [regex]::Match($ConnectionString, $pattern)
    return $match.Success ? $match.Groups[1].Value.Trim() : ''
}

function ConvertTo-PgSslMode([string]$Value) {
    switch -Regex ($Value) {
        '^$' { return 'prefer' }
        '^(?i)verify-?ca$' { return 'verify-ca' }
        '^(?i)verify-?full$' { return 'verify-full' }
        '^(?i)(disable|allow|prefer|require)$' { return $Value.ToLowerInvariant() }
        default { Stop-Query "Unknown SSL Mode '$Value' in $VariableName." }
    }
}

if (-not (Test-Path -LiteralPath $EnvFile)) { Stop-Query "Not configured: $EnvFile is missing. Setup: $Readme." }
$connection = (Read-EnvFile $EnvFile)[$VariableName]
if ([string]::IsNullOrWhiteSpace($connection)) { Stop-Query "Not configured: $VariableName is empty in $EnvFile. Setup: $Readme." }

$pg = [ordered]@{
    PGHOST     = Get-ConnectionPart $connection @('host', 'server')
    PGPORT     = Get-ConnectionPart $connection @('port')
    PGDATABASE = Get-ConnectionPart $connection @('database')
    PGUSER     = Get-ConnectionPart $connection @('username', 'user id', 'user')
    PGPASSWORD = Get-ConnectionPart $connection @('password')
    PGSSLMODE  = ConvertTo-PgSslMode (Get-ConnectionPart $connection @('ssl ?mode', 'sslmode'))
}
if (-not $pg.PGPORT) { $pg.PGPORT = '5432' }
foreach ($name in 'PGHOST', 'PGDATABASE', 'PGUSER', 'PGPASSWORD') {
    if (-not $pg[$name]) { Stop-Query "$VariableName has no $($name.Substring(2).ToLowerInvariant()). Setup: $Readme." }
}

$ref = if ($pg.PGUSER -match '^postgres\.([a-z0-9]+)$') { $Matches[1] }
       elseif ($pg.PGHOST -match '^db\.([a-z0-9]+)\.supabase\.co$') { $Matches[1] }
       else { '-' }
$mode = $Write ? 'READ-WRITE' : 'read-only'
Write-Host "Target: $($pg.PGHOST):$($pg.PGPORT)/$($pg.PGDATABASE) user=$($pg.PGUSER) password=*** ref=$ref mode=$mode"

if ($PSCmdlet.ParameterSetName -eq 'File') {
    if (-not (Test-Path -LiteralPath $File)) { Stop-Query "SQL file not found: $File" }
    $Sql = Get-Content -LiteralPath $File -Raw
}
if ([string]::IsNullOrWhiteSpace($Sql)) { Stop-Query 'No SQL given.' }

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { Stop-Query "Docker is not installed or not on PATH; psql runs in a container. Setup: $Readme." }
$null = docker version --format '{{.Server.Version}}' 2>&1
if ($LASTEXITCODE -ne 0) { Stop-Query "Docker is not running: start Docker Desktop and retry. Setup: $Readme." }

$guard = $Write ? @() : @('-c', '\set QUIET on', '-c', 'SET TRANSACTION READ ONLY', '-c', '\set QUIET off')
$pg.PGHOST = $pg.PGHOST -replace '^(localhost|127\.0\.0\.1|::1)$', 'host.docker.internal'

$previous = @{}
$previousEncoding = [Console]::OutputEncoding
$footer = '^\((\d+) rows?\)$'
$shown = 0
$skipped = 0
try {
    foreach ($name in $pg.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $pg[$name])
    }
    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    $envArgs = $pg.Keys | ForEach-Object { '-e', $_ }
    $Sql | docker run --rm -i --quiet --add-host=host.docker.internal:host-gateway @envArgs $Image `
        psql -X -1 -v ON_ERROR_STOP=1 -A -F "`t" @guard -f - | ForEach-Object {
            if ($_ -match $footer) {
                if ($skipped -gt 0) { "[truncated] showed $MaxRows of $($Matches[1]) rows; pass -MaxRows for more." }
                $_
                $shown = 0
                $skipped = 0
            }
            elseif ($shown -le $MaxRows) { $shown++; $_ }
            else { $skipped++ }
        }
    $exitCode = $LASTEXITCODE
}
finally {
    [Console]::OutputEncoding = $previousEncoding
    foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name]) }
}

if ($skipped -gt 0) { "[truncated] $skipped more lines not shown; pass -MaxRows for more." }
if ($exitCode -ne 0) {
    $hint = ($exitCode -eq 3 -and -not $Write) ? ' A "read-only transaction" error means the SQL writes: -Write is passed only on the user''s explicit request.' : ''
    Stop-Query "psql (in Docker) failed with exit code $exitCode; nothing was committed.$hint" $exitCode
}
