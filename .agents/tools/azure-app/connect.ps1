#Requires -Version 7.0
<#
.SYNOPSIS
    Signs az in as the read-only azure-app service principal, in its own config dir (.local/az-app).
.DESCRIPTION
    Agent tool, see README.md next to this script. Reads AZURE_APP_* from the tool's .env, sets AZURE_CONFIG_DIR for the
    current PowerShell process to <repo>/.local/az-app, signs in (or reuses the cached sign-in), selects the subscription
    and makes sure the application-insights extension is there. Run it in the same shell call as the az recipes, joined
    by &&, so a failed connect skips the recipe.
    Exit 2 = not configured, secret expired, az missing or sign-in failed.
.EXAMPLE
    ./.agents/tools/azure-app/connect.ps1 && az staticwebapp show -n waaccount-ui -g rg-waaccount -o table
#>
[CmdletBinding()]
param(
    [string]$EnvFile = (Join-Path $PSScriptRoot '.env')
)

$ErrorActionPreference = 'Stop'
$Readme = '.agents/tools/azure-app/README.md'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$ConfigDir = Join-Path $RepoRoot '.local/az-app'
$WarnDays = 14

function Stop-Connect([string]$Message) {
    [Console]::Error.WriteLine("[x] $Message")
    exit 2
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

if (-not (Test-Path -LiteralPath $EnvFile)) { Stop-Connect "Not configured: $EnvFile is missing. Setup: $Readme." }
$config = Read-EnvFile $EnvFile
foreach ($name in 'TENANT_ID', 'SUBSCRIPTION_ID', 'CLIENT_ID', 'CLIENT_SECRET', 'SECRET_EXPIRES') {
    $value = $config["AZURE_APP_$name"]
    if ([string]::IsNullOrWhiteSpace($value) -or $value -match '^<.*>$') {
        Stop-Connect "Not configured: AZURE_APP_$name is empty or a placeholder in $EnvFile. Setup: $Readme."
    }
}

$expires = [datetime]::MinValue
if (-not [datetime]::TryParseExact($config.AZURE_APP_SECRET_EXPIRES, 'yyyy-MM-dd', [cultureinfo]::InvariantCulture,
        [Globalization.DateTimeStyles]::None, [ref]$expires)) {
    Stop-Connect "AZURE_APP_SECRET_EXPIRES must be yyyy-MM-dd, got '$($config.AZURE_APP_SECRET_EXPIRES)'."
}
$daysLeft = ($expires.Date - (Get-Date).Date).Days
if ($daysLeft -lt 0) { Stop-Connect "The service principal secret expired on $($expires.ToString('yyyy-MM-dd')). Renew it: $Readme, Renew the secret." }
if ($daysLeft -le $WarnDays) { Write-Warning "The service principal secret expires in $daysLeft days ($($expires.ToString('yyyy-MM-dd'))). Renew it: $Readme." }

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Stop-Connect "az is not installed (winget install -e --id Microsoft.AzureCLI, then open a new shell). Setup: $Readme."
}

New-Item -ItemType Directory -Force -Path $ConfigDir | Out-Null
$env:AZURE_CONFIG_DIR = $ConfigDir
$env:AZURE_CORE_COLLECT_TELEMETRY = 'false'
$env:AZURE_CORE_ONLY_SHOW_ERRORS = 'true'

$account = az account show --query '{user:user.name, tenant:tenantId}' -o json 2>$null | ConvertFrom-Json -ErrorAction SilentlyContinue
if (-not $account -or $account.user -ne $config.AZURE_APP_CLIENT_ID -or $account.tenant -ne $config.AZURE_APP_TENANT_ID) {
    $null = az login --service-principal --username $config.AZURE_APP_CLIENT_ID --password $config.AZURE_APP_CLIENT_SECRET `
        --tenant $config.AZURE_APP_TENANT_ID --allow-no-subscriptions -o none 2>&1 | Tee-Object -Variable loginOutput
    if ($LASTEXITCODE -ne 0) {
        $reason = ($loginOutput | Out-String).Trim()
        $hint = $reason -match 'AADSTS7000222|AADSTS7000215' ? ' The secret is expired or wrong: renew it (README).' : ''
        Stop-Connect "Sign-in as the service principal failed.$hint Setup: $Readme. az said: $reason"
    }
}

az account set --subscription $config.AZURE_APP_SUBSCRIPTION_ID 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Stop-Connect "Subscription $($config.AZURE_APP_SUBSCRIPTION_ID) is not visible to the service principal: check its Reader role on rg-waaccount. Setup: $Readme."
}

if (-not (az extension show --name application-insights --query name -o tsv 2>$null)) {
    az extension add --name application-insights -o none 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Stop-Connect 'Could not install the az application-insights extension.' }
}

$subscription = az account show --query name -o tsv
Write-Host "Azure (azure-app): sp=$($config.AZURE_APP_CLIENT_ID) subscription=$subscription config=.local/az-app read-only; secret expires $($expires.ToString('yyyy-MM-dd')) ($daysLeft days)"
