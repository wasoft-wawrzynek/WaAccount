#Requires -Version 7.0
<#
.SYNOPSIS
    Drops and recreates the module schemas of a remote test database (the Supabase test project) and seeds a synthetic scenario.
.DESCRIPTION
    Operator tool, not for agents. The connection comes only from WAACCOUNT_TEST_DB_CONNECTION. The script prints the target and
    asks you to type its Supabase project ref (or the host name for other servers) before anything changes. Only the schemas
    degiro, investments and mortgage are dropped; other schemas (auth, storage, public) are not touched.
    Never point it at production: the seed replaces all module data.
.EXAMPLE
    $env:WAACCOUNT_TEST_DB_CONNECTION = 'Host=...;Port=5432;Database=postgres;Username=postgres.<ref>;Password=...'
    ./ops/reset-test-db/reset-test-db.ps1 -WhatIf
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('empty', 'default')]
    [string]$Scenario = 'default'
)

$ErrorActionPreference = 'Stop'
$VariableName = 'WAACCOUNT_TEST_DB_CONNECTION'
$Schemas = @('degiro', 'investments', 'mortgage')
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot '../..')

function Stop-Reset([string]$Message) {
    Write-Host "[x] $Message" -ForegroundColor Red
    exit 1
}

function Get-ConnectionPart([string]$ConnectionString, [string[]]$Names) {
    $pattern = "(?i)(?:^|;)\s*(?:$($Names -join '|'))\s*=\s*([^;]*)"
    $match = [regex]::Match($ConnectionString, $pattern)
    return $match.Success ? $match.Groups[1].Value.Trim() : ''
}

$connection = [Environment]::GetEnvironmentVariable($VariableName)
if ([string]::IsNullOrWhiteSpace($connection)) { Stop-Reset "$VariableName is not set. Put the test project's connection string there (never production)." }

$targetHost = Get-ConnectionPart $connection @('host', 'server')
$database = Get-ConnectionPart $connection @('database')
$user = Get-ConnectionPart $connection @('username', 'user id', 'user')
if (-not $targetHost) { Stop-Reset "$VariableName has no Host." }
if ($targetHost -in @('localhost', '127.0.0.1', '::1')) { Stop-Reset 'This is a local database: use app/local-stack/dev-up.ps1 -Seed <scenario> instead.' }

# Supabase: the project ref is in the pooler user name (postgres.<ref>) or the direct host (db.<ref>.supabase.co).
$token = if ($user -match '^postgres\.([a-z0-9]+)$') { $Matches[1] }
         elseif ($targetHost -match '^db\.([a-z0-9]+)\.supabase\.co$') { $Matches[1] }
         else { $targetHost }
$tokenLabel = $token -eq $targetHost ? 'host name' : 'Supabase project ref'

Write-Host 'Target'
Write-Host "  Host:      $targetHost"
Write-Host "  Database:  $database"
Write-Host "  User:      $user"
Write-Host "  Drops:     $($Schemas -join ', ') (CASCADE), then migrates them and seeds '$Scenario'"

if (-not $PSCmdlet.ShouldProcess("$targetHost/$database", "Drop schemas $($Schemas -join ', ') and seed '$Scenario'")) {
    exit 0
}

$typed = Read-Host "Type the $tokenLabel ($token) to confirm"
if ($typed -cne $token) { Stop-Reset 'Confirmation did not match. Nothing was changed.' }

$project = Join-Path $RepoRoot 'app/api/WaAccount.LocalSeed'
$buildOutput = dotnet build $project --nologo --verbosity quiet 2>&1
if ($LASTEXITCODE -ne 0) {
    $buildOutput | Write-Host
    Stop-Reset 'Building WaAccount.LocalSeed failed. Nothing was changed.'
}

$variables = @('Degiro', 'Investments', 'Mortgage') | ForEach-Object { "${_}__ConnectionString" }
$previous = @{}
try {
    foreach ($name in $variables) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $connection)
    }
    dotnet run --project $project --no-build -- --scenario $Scenario --allow-remote
    if ($LASTEXITCODE -ne 0) { Stop-Reset "Seeding failed (exit code $LASTEXITCODE); the schemas may be half reset. Run the script again." }
}
finally {
    foreach ($name in $variables) { [Environment]::SetEnvironmentVariable($name, $previous[$name]) }
}

Write-Host "[ok] $targetHost/$database reset and seeded with '$Scenario'." -ForegroundColor Green
