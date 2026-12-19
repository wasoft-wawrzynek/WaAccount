#Requires -Version 7.0
<#
.SYNOPSIS
    Connects az and Microsoft Graph PowerShell as the owner, delegated and read-only, for tenant and RBAC recipes.
.DESCRIPTION
    Agent tool, see README.md next to this script. Reads AZURE_TENANT_* from the tool's .env, sets AZURE_CONFIG_DIR for
    the current PowerShell process to <repo>/.local/az-tenant and connects Graph with read scopes only. It also defines
    two global functions for the recipes: Get-TenantGraph (GET only, follows paging, caps rows) and Test-TenantLockout.
    Without -Login it only reuses cached sign-ins and never waits for a device code, so an agent can't hang on it.
    -Login (the owner, in their own terminal) signs in by device code with MFA.
    Exit 2 = not configured, not signed in, a tool missing or consent incomplete.
.EXAMPLE
    ./.agents/tools/azure-tenant/connect.ps1 -Login
.EXAMPLE
    ./.agents/tools/azure-tenant/connect.ps1 && Get-TenantGraph 'users?$select=displayName,userType' | Format-Table
#>
[CmdletBinding()]
param(
    [switch]$Login,
    [string]$EnvFile = (Join-Path $PSScriptRoot '.env')
)

$ErrorActionPreference = 'Stop'
$Readme = '.agents/tools/azure-tenant/README.md'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$ConfigDir = Join-Path $RepoRoot '.local/az-tenant'
$Scopes = 'User.Read.All', 'Directory.Read.All', 'Policy.Read.All', 'RoleManagement.Read.Directory',
    'UserAuthenticationMethod.Read.All', 'AuditLog.Read.All'
$LoginHint = "The owner runs ./$($Readme -replace 'README.md', 'connect.ps1') -Login in their own terminal (device code, MFA)."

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
foreach ($name in 'AZURE_TENANT_ID', 'AZURE_TENANT_SUBSCRIPTION_ID') {
    if (-not ($config[$name] -as [guid])) { Stop-Connect "Not configured: $name in $EnvFile must be a GUID. Setup: $Readme." }
}
$tenantId = $config.AZURE_TENANT_ID

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Stop-Connect "az is not installed (winget install -e --id Microsoft.AzureCLI, then open a new shell). Setup: $Readme."
}
if (-not (Get-Module -ListAvailable Microsoft.Graph.Authentication)) {
    Stop-Connect "Microsoft Graph PowerShell is not installed (Install-Module Microsoft.Graph.Authentication -Scope CurrentUser). Setup: $Readme."
}

# az: the owner's delegated sign-in, in its own config dir so azure-app never sees it.
New-Item -ItemType Directory -Force -Path $ConfigDir | Out-Null
$env:AZURE_CONFIG_DIR = $ConfigDir
$env:AZURE_CORE_COLLECT_TELEMETRY = 'false'
$env:AZURE_CORE_ONLY_SHOW_ERRORS = 'true'

$account = az account show --query '{user:user.name, tenant:tenantId}' -o json 2>$null | ConvertFrom-Json -ErrorAction SilentlyContinue
if (-not $account -or $account.tenant -ne $tenantId) {
    if (-not $Login) { Stop-Connect "az is not signed in for azure-tenant. $LoginHint" }
    az login --use-device-code --tenant $tenantId --allow-no-subscriptions -o none
    if ($LASTEXITCODE -ne 0) { Stop-Connect "az sign-in failed. Setup: $Readme." }
}
az account set --subscription $config.AZURE_TENANT_SUBSCRIPTION_ID 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Stop-Connect "Subscription $($config.AZURE_TENANT_SUBSCRIPTION_ID) is not visible to the signed-in account. Setup: $Readme." }
$azUser = az account show --query user.name -o tsv

# Graph: read scopes only, so a write fails with 403 even if a prompt is approved.
Import-Module Microsoft.Graph.Authentication
$graphArgs = @{ TenantId = $tenantId; Scopes = $Scopes; UseDeviceCode = $true; NoWelcome = $true; ContextScope = 'CurrentUser' }
if ($Login) {
    Connect-MgGraph @graphArgs
} else {
    # A cached token connects at once; without one, Graph would print a device code and wait. The short timeout
    # turns that wait into a clear message instead.
    try { Connect-MgGraph @graphArgs -ClientTimeout 15 *> $null } catch { Stop-Connect "Graph is not signed in for azure-tenant. $LoginHint" }
}
$context = Get-MgContext
if (-not $context -or $context.TenantId -ne $tenantId) { Stop-Connect "Graph is not signed in for azure-tenant. $LoginHint" }
$missing = $Scopes | Where-Object { $_ -notin $context.Scopes }
if ($missing) { Stop-Connect "Graph consent lacks: $($missing -join ', '). $LoginHint Grant consent for the organisation when asked." }

function global:Get-TenantGraph {
    <#
    .SYNOPSIS
        GET a Microsoft Graph path, follow @odata.nextLink, stop at -MaxRows (default 500) with a truncation warning.
        A collection comes back as rows, a single object as itself. P1-only endpoints fail with a clear message.
    #>
    param(
        [Parameter(Mandatory, Position = 0)][string]$Path,
        [int]$MaxRows = 500,
        [switch]$Beta,
        [switch]$Count
    )
    $uri = "https://graph.microsoft.com/$($Beta ? 'beta' : 'v1.0')/$($Path.TrimStart('/'))"
    # Advanced queries ($count, $search, some $filter) need this header; it's harmless for the rest.
    $headers = @{ ConsistencyLevel = 'eventual' }
    $rows = 0
    while ($uri) {
        try {
            $page = Invoke-MgGraphRequest -Method GET -Uri $uri -Headers $headers -OutputType PSObject
        } catch {
            $detail = "$($_.ErrorDetails.Message) $($_.Exception.Message)"
            if ($detail -match 'NonPremiumTenant|premium license|AADPremium') {
                throw "Graph $Path needs Microsoft Entra ID P1 (or P2), which this tenant lacks: unavailable, don't guess. ($($_.Exception.Message))"
            }
            throw
        }
        if ($null -eq $page.PSObject.Properties['value']) { return $page }
        if ($Count -and $null -ne $page.'@odata.count') { Write-Host "count: $($page.'@odata.count')" }
        foreach ($item in $page.value) {
            if ($rows -ge $MaxRows) { Write-Warning "Truncated at $MaxRows rows; pass -MaxRows for more."; return }
            $rows++
            $item
        }
        $uri = $page.'@odata.nextLink'
    }
}

function global:Test-TenantLockout {
    <#
    .SYNOPSIS
        Can the owner get locked out? Lists every Global Administrator with their sign-in methods, the security
        defaults state, and warnings: fewer than two enabled admins, an admin with no MFA method, or only phone methods.
    #>
    $gaRole = '62e90394-69f5-4237-9190-012177145e10'
    $admins = @(Get-TenantGraph "directoryRoles(roleTemplateId='$gaRole')/members?`$select=id,displayName,userPrincipalName,accountEnabled")
    $warnings = [System.Collections.Generic.List[string]]::new()
    $report = foreach ($admin in $admins) {
        $methods = @(Get-TenantGraph "users/$($admin.id)/authentication/methods" |
            ForEach-Object { ($_.'@odata.type' -replace '^#microsoft\.graph\.', '') -replace 'AuthenticationMethod$', '' })
        $mfa = @($methods | Where-Object { $_ -ne 'password' })
        if (-not $mfa) { $warnings.Add("$($admin.userPrincipalName): no MFA method registered") }
        elseif (-not ($mfa | Where-Object { $_ -ne 'phone' })) { $warnings.Add("$($admin.userPrincipalName): phone is the only MFA method") }
        elseif ($mfa.Count -lt 2) { $warnings.Add("$($admin.userPrincipalName): one MFA method only ($($mfa -join ', ')); losing that device locks this admin out") }
        [pscustomobject]@{ admin = $admin.userPrincipalName; enabled = $admin.accountEnabled; methods = $methods -join ', ' }
    }
    $enabled = @($admins | Where-Object accountEnabled).Count
    if ($enabled -lt 2) { $warnings.Add("$enabled enabled Global Administrator(s): no second admin (break-glass) to recover with") }
    $defaults = Get-TenantGraph 'policies/identitySecurityDefaultsEnforcementPolicy'
    $report | Format-Table -AutoSize | Out-Host
    Write-Host "security defaults: $(if ($defaults.isEnabled) { 'on' } else { 'off' })"
    if ($warnings) { $warnings | ForEach-Object { Write-Host "[!] $_" } } else { Write-Host 'no lockout risk found' }
}

Write-Host "Azure (azure-tenant): az=$azUser graph=$($context.Account) config=.local/az-tenant delegated, read scopes; recipes: $Readme"
