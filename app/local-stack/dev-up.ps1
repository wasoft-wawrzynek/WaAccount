#Requires -Version 7.0
<#
.SYNOPSIS
    Starts the local stack: Docker Postgres, the Api, Vite and the SWA login emulator (optionally Azurite and the Schedules host).
.DESCRIPTION
    Synthetic data and fake external services only, the same for everyone who runs it. The settings are defined below, not in
    a file: each host is built into .local/dev/build/<host>, gets a generated local.settings.json there and the same values as
    environment variables, so neither the IDE's local.settings.json nor variables from the caller change them.
    Without -Seed the data is kept and pending migrations are applied by the Api; an empty database gets the 'default' scenario.
    Processes run in the background and log to .local/dev/logs; stop them with app/local-stack/dev-down.ps1.
.EXAMPLE
    ./app/local-stack/dev-up.ps1 -Seed default -WithSchedules
#>
[CmdletBinding()]
param(
    [ValidateSet('empty', 'default')]
    [string]$Seed,
    [switch]$WithSchedules
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'dev-common.ps1')

$ApiPort = 5000
$VitePort = 5173
$SwaPort = 4280
$SchedulesPort = 7071
$ModuleSchemas = @('degiro', 'investments', 'mortgage')
$DbPort = [int]($env:WAACCOUNT_DB_PORT ?? 5433)
$StackConnection = "Host=localhost;Port=$DbPort;Database=waaccount;Username=postgres;Password=postgres"
$LogDir = Join-Path $DevDir 'logs'
$BuildDir = Join-Path $DevDir 'build'
$started = [System.Collections.Generic.List[object]]::new()

function Get-StackSettings([string]$HostName) {
    $values = [ordered]@{
        'FUNCTIONS_WORKER_RUNTIME'                  = 'dotnet-isolated'
        'AdminIds__0'                               = 'test-user-id'
        'ExternalServices__Google__UseFake'         = 'true'
        'ExternalServices__Email__UseFake'          = 'true'
        'ExternalServices__Nbp__UseFake'            = 'true'
        'Invoices__PurchaseNumber'                  = 'PO-0000-0001'
        'Invoices__ContractDate'                    = '01.01.2026'
        'Invoices__Seller__Name'                    = 'Test Seller'
        'Invoices__Seller__AddressLine1'            = 'ul. Testowa 1/2'
        'Invoices__Seller__AddressLine2'            = '00-001 Warszawa'
        'Invoices__Seller__TaxId'                   = '0000000000'
        'Invoices__Seller__BankAccount'             = '00 0000 0000 0000 0000 0000 0000 (Test Bank)'
        'Invoices__Seller__Signatory'               = 'Test Signatory'
        'Invoices__Buyer__Name'                     = 'Test Buyer sp. z o.o.'
        'Invoices__Buyer__AddressLine1'             = 'ul. Przykładowa 3'
        'Invoices__Buyer__AddressLine2'             = '00-002 Warszawa'
        'Invoices__Buyer__TaxId'                    = '0000000000'
        'Invoices__Buyer__CompanyNumber'            = '0000000000'
        'Invoices__RecipientEmail'                  = 'recipient@example.com'
        'Invoices__RecipientName'                   = 'Test Recipient'
        'Invoices__BaseFolderId'                    = 'local-invoices'
        'Invoices__SpreadsheetId'                   = 'local-time-log'
        'Invoices__Resend__FromEmail'               = 'invoices@example.com'
        'Invoices__Resend__FromName'                = 'Test Sender'
        'Invoices__Resend__InvoiceTemplateId'       = '00000000-0000-0000-0000-000000000001'
        'Invoices__Resend__ReminderTemplateId'      = '00000000-0000-0000-0000-000000000002'
        'Degiro__ConnectionString'                  = $StackConnection
        'Degiro__BaseFolderId'                      = 'local-degiro'
        'Degiro__PitExportPathFormat'               = '/{year}/Degiro/Degiro_rozliczenie_{year}'
        'Mortgage__ConnectionString'                = $StackConnection
        'Investments__ConnectionString'             = $StackConnection
        'Investments__SelfLoanInterestRate'         = '2'
        'GoogleApi__ApplicationName'                = 'WaAccount'
    }
    if ($HostName -eq 'api') {
        $values['AzureWebJobsStorage'] = ''
        $values['RunMigrations'] = 'true'
        $values['DisableAuthentication'] = 'false'
    }
    else {
        $values['AzureWebJobsStorage'] = 'UseDevelopmentStorage=true'
    }
    return $values
}

function Build-Host([string]$HostName, [string]$Project) {
    # A separate output folder: the IDE's bin/ and its local.settings.json are never used by the stack.
    $output = Join-Path $BuildDir $HostName
    Write-Step "Building $Project"
    $buildOutput = dotnet build (Join-Path $RepoRoot "app/api/$Project") --output $output --nologo --verbosity quiet 2>&1
    if ($LASTEXITCODE -ne 0) {
        $buildOutput | Write-Host
        Stop-DevStack "Building $Project failed (see the output above)."
    }

    # The build copies the IDE's local.settings.json along; replace it with the stack settings.
    $settings = @{ IsEncrypted = $false; Values = Get-StackSettings $HostName; Host = @{ CORS = '*' } }
    ConvertTo-Json $settings -Depth 5 | Set-Content (Join-Path $output 'local.settings.json')
    return $output
}

function Assert-Prerequisites {
    if (-not (Test-DockerRunning)) { Stop-DevStack 'Docker is not running. Start Docker Desktop and try again.' }
    foreach ($tool in 'dotnet', 'func', 'npm') {
        if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { Stop-DevStack "'$tool' was not found on PATH (see docs/local-development.md, prerequisites)." }
    }
    if (-not (Test-Path (Join-Path $RepoRoot 'app/ui/node_modules'))) { Stop-DevStack "UI dependencies are missing: run 'npm ci' in app/ui/ first." }
}

function Assert-NotRunning {
    $live = Get-RecordedProcesses | Where-Object { Get-LiveProcess $_ }
    if ($live) { Stop-DevStack "The local stack is already running ($(($live.Name) -join ', ')). Run app/local-stack/dev-down.ps1 first." }
    Remove-Item $StateFile -ErrorAction SilentlyContinue
}

function Assert-PortsFree([int[]]$Ports) {
    foreach ($port in $Ports) {
        $owner = Get-PortOwner $port
        if ($owner) { Stop-DevStack "Port $port is in use by $owner. Stop it and try again." }
    }
}

function Start-Postgres {
    $running = Invoke-Compose ps --status running --quiet postgres
    if (-not $running) { Assert-PortsFree @($DbPort) }

    $services = @('postgres')
    if ($WithSchedules -and -not (Invoke-Compose --profile schedules ps --status running --quiet azurite)) {
        $owners = @(10000, 10001, 10002 | ForEach-Object { Get-PortOwner $_ } | Where-Object { $_ })
        if (-not $owners) { $services += 'azurite' }
        elseif ($owners | Where-Object { $_ -notlike 'azurite*' -and $_ -notlike 'node*' }) { Stop-DevStack "Azurite ports 10000-10002 are in use by $($owners[0]). Stop it and try again." }
        else { Write-Done "Using the Azurite already running on 10000-10002 ($($owners[0]))" }
    }
    $profiles = $services -contains 'azurite' ? @('--profile', 'schedules') : @()
    Write-Step "Starting $($services -join ' + ') in Docker"
    $output = Invoke-Compose @profiles up -d --wait @services 2>&1
    if ($LASTEXITCODE -ne 0) {
        $output | Write-Host
        Stop-DevStack 'docker compose up failed (see the output above).'
    }
    Write-Done "Postgres ready on localhost:$DbPort"
}

function Get-SchemaCount {
    $list = ($ModuleSchemas | ForEach-Object { "'$_'" }) -join ','
    $count = Invoke-Compose exec -T postgres psql -U postgres -d waaccount -tAc "select count(*) from information_schema.schemata where schema_name in ($list)"
    if ($LASTEXITCODE -ne 0) { Stop-DevStack 'Could not query the local database.' }
    return [int]"$count".Trim()
}

function Invoke-WithEnvironment([System.Collections.IDictionary]$Variables, [scriptblock]$Action) {
    $previous = @{}
    foreach ($name in $Variables.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $Variables[$name])
    }
    try { & $Action }
    finally { foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name]) } }
}

function Invoke-Seed([string]$Scenario) {
    $connections = @{}
    foreach ($module in 'Degiro', 'Investments', 'Mortgage') { $connections["${module}__ConnectionString"] = $StackConnection }

    Write-Step "Seeding scenario '$Scenario' (module schemas are dropped and recreated)"
    $project = Join-Path $RepoRoot 'app/api/WaAccount.LocalSeed'
    $buildOutput = dotnet build $project --nologo --verbosity quiet 2>&1
    if ($LASTEXITCODE -ne 0) {
        $buildOutput | Write-Host
        Stop-DevStack 'Building WaAccount.LocalSeed failed (see the output above).'
    }
    Invoke-WithEnvironment $connections {
        dotnet run --project $project --no-build -- --scenario $Scenario
    }
    if ($LASTEXITCODE -ne 0) { Stop-DevStack "Seeding '$Scenario' failed (see the output above)." }
}

function Start-Background([string]$Name, [string]$FilePath, [string[]]$Arguments, [string]$WorkingDirectory, [System.Collections.IDictionary]$Environment, [int]$Port) {
    $out = Join-Path $LogDir "$Name.log"
    $options = @{ WorkingDirectory = $WorkingDirectory; PassThru = $true }
    if ($IsWindows) {
        # Redirecting through cmd keeps the shell-executed child from inheriting this script's stdout,
        # so callers that read dev-up's output (agents, pipes) are not held open by the servers.
        $commandLine = "`"$FilePath`" $($Arguments -join ' ') > `"$out`" 2>&1"
        $options += @{ FilePath = 'cmd.exe'; ArgumentList = "/d /s /c `"$commandLine`""; WindowStyle = 'Hidden' }
    }
    else {
        # Start-Process -RedirectStandardOutput pumps the output through this script: once it exits, the pipe is broken
        # and a server dies on its next log line. The shell gives the server the log file itself.
        $commandLine = "exec '$FilePath' $($Arguments -join ' ') > '$out' 2>&1 < /dev/null"
        $options += @{ FilePath = '/bin/sh'; ArgumentList = "-c `"$commandLine`"" }
    }
    $process = Invoke-WithEnvironment $Environment { Start-Process @options }
    $record = [pscustomobject]@{ Name = $Name; Pid = $process.Id; StartedUtcTicks = $process.StartTime.ToUniversalTime().Ticks; Port = $Port; Log = $out }
    $started.Add($record)
    ConvertTo-Json @($started) | Set-Content $StateFile
    return $record
}

function Wait-Until([object]$Record, [int]$TimeoutSeconds, [scriptblock]$Ready, [string]$What) {
    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        if (-not (Get-LiveProcess $Record)) { Stop-WithLog $Record "$($Record.Name) exited before $What." }
        try { if (& $Ready) { return } } catch { }
        Start-Sleep -Milliseconds 1000
    }
    Stop-WithLog $Record "$($Record.Name): no $What within $TimeoutSeconds s."
}

function Stop-WithLog([object]$Record, [string]$Message) {
    Write-Host "--- last lines of $($Record.Log) ---" -ForegroundColor DarkGray
    Get-Content $Record.Log -Tail 25 -ErrorAction SilentlyContinue | Write-Host
    Stop-RecordedProcesses
    Stop-DevStack "$Message Full log: $($Record.Log)"
}

function Get-HostFunctions([int]$Port) {
    $response = Invoke-WebRequest "http://localhost:$Port/admin/functions" -SkipHttpErrorCheck -TimeoutSec 5
    if ($response.StatusCode -ne 200) { return @() }
    return @($response.Content | ConvertFrom-Json)
}

function Test-HttpOk([int]$Port) {
    (Invoke-WebRequest "http://localhost:$Port/" -SkipHttpErrorCheck -TimeoutSec 5).StatusCode -eq 200
}

# --- Checks before anything starts ---
Assert-Prerequisites
Assert-NotRunning
$appPorts = @($ApiPort, $VitePort, $SwaPort) + ($WithSchedules ? @($SchedulesPort) : @())
Assert-PortsFree $appPorts

# --- Database and data ---
Start-Postgres
if ($Seed) {
    Invoke-Seed $Seed
}
elseif ((Get-SchemaCount) -eq 0) {
    Write-Step 'Empty database'
    Invoke-Seed 'default'
}
else {
    Write-Done 'Keeping existing data; the Api applies pending migrations on start'
}

# --- Hosts ---
New-Item -ItemType Directory -Force $LogDir | Out-Null
$func = (Get-Command func -CommandType Application | Select-Object -First 1).Source
$npm = (Get-Command npm -CommandType Application | Select-Object -First 1).Source
$apiFolder = Build-Host 'api' 'WaAccount.Api'
if ($WithSchedules) { $schedulesFolder = Build-Host 'schedules' 'WaAccount.Schedules' }

Write-Step "Starting the Api on :$ApiPort (log: .local/dev/logs/api.log)"
$api = Start-Background 'api' $func @('start', '--port', $ApiPort, '--no-build') $apiFolder (Get-StackSettings 'api') $ApiPort
Wait-Until $api 60 { (Get-HostFunctions $ApiPort).Count -gt 0 } 'HTTP functions listed'
Write-Done "Api ready on http://localhost:$ApiPort"

Write-Step "Starting Vite (:$VitePort) and the SWA login emulator (:$SwaPort)"
$ui = Start-Background 'ui' $npm @('run', 'swa:dev') (Join-Path $RepoRoot 'app/ui') @{} $SwaPort
Wait-Until $ui 120 { Test-HttpOk $SwaPort } 'answer on the emulator port'
Write-Done "UI ready on http://localhost:$SwaPort"

if ($WithSchedules) {
    $expected = (Select-String -Path (Join-Path $RepoRoot 'app/api/WaAccount.Schedules/Functions/*.cs') -Pattern '\[TimerTrigger\(').Count
    Write-Step "Starting the Schedules host on :$SchedulesPort (expects $expected timer functions)"
    $schedules = Start-Background 'schedules' $func @('start', '--port', $SchedulesPort, '--no-build') $schedulesFolder (Get-StackSettings 'schedules') $SchedulesPort
    Wait-Until $schedules 60 {
        @(Get-HostFunctions $SchedulesPort | Where-Object { $_.config.bindings.type -contains 'timerTrigger' }).Count -ge $expected
    } "listing of $expected timer functions"
    Write-Done "Schedules host lists $expected timer functions"
}

Write-Host ''
Write-Done "Local stack is up. Open http://localhost:$SwaPort and log in with User ID 'test-user-id'."
Write-Host "  Fake output: .local/outbox/   Logs: .local/dev/logs/   Stop: app/local-stack/dev-down.ps1 [-Reset]"
