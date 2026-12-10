# Shared helpers for dev-up.ps1 and dev-down.ps1 (dot-sourced). Synthetic local stack only.

$script:RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$script:LocalDir = Join-Path $RepoRoot '.local'
$script:DevDir = Join-Path $LocalDir 'dev'
$script:StateFile = Join-Path $DevDir 'processes.json'

function Write-Step([string]$Message) { Write-Host "==> $Message" -ForegroundColor Cyan }
function Write-Done([string]$Message) { Write-Host "[ok] $Message" -ForegroundColor Green }
function Write-Warn([string]$Message) { Write-Host "[!] $Message" -ForegroundColor Yellow }

function Stop-DevStack([string]$Message) {
    Write-Host "[x] $Message" -ForegroundColor Red
    exit 1
}

function Test-DockerRunning {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { return $false }
    docker info --format '{{.ServerVersion}}' *> $null
    return $LASTEXITCODE -eq 0
}

function Invoke-Compose {
    param([Parameter(ValueFromRemainingArguments)] [string[]]$Arguments)
    docker compose --project-directory $RepoRoot -f (Join-Path $PSScriptRoot 'docker-compose.yml') @Arguments
}

function Get-RecordedProcesses {
    if (-not (Test-Path $StateFile)) { return @() }
    return @(Get-Content $StateFile -Raw | ConvertFrom-Json)
}

function Get-LiveProcess($Record) {
    $process = Get-Process -Id $Record.Pid -ErrorAction SilentlyContinue
    if (-not $process) { return $null }
    # A reused PID belongs to another process: compare start times.
    if ([Math]::Abs($process.StartTime.ToUniversalTime().Ticks - [long]$Record.StartedUtcTicks) -gt [TimeSpan]::TicksPerSecond) { return $null }
    return $process
}

function Get-ProcessTree([int]$RootId) {
    # Snapshot the whole tree first: npm and the SWA CLI spawn detached children that a plain tree kill misses.
    $children = @{}
    foreach ($process in Get-Process) {
        $parentId = $process.Parent.Id
        if ($parentId) { $children[$parentId] = @($children[$parentId]) + $process.Id }
    }
    $tree = [System.Collections.Generic.List[int]]::new()
    $queue = [System.Collections.Generic.Queue[int]]::new()
    $queue.Enqueue($RootId)
    while ($queue.Count) {
        $id = $queue.Dequeue()
        $tree.Add($id)
        foreach ($child in @($children[$id]) | Where-Object { $_ -and -not $tree.Contains($_) }) { $queue.Enqueue($child) }
    }
    return $tree
}

function Stop-RecordedProcesses {
    foreach ($record in Get-RecordedProcesses) {
        if (-not (Get-LiveProcess $record)) { continue }
        $tree = Get-ProcessTree $record.Pid
        [array]::Reverse($tree)
        foreach ($id in $tree) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue }
        Write-Done "Stopped $($record.Name) ($($tree.Count) processes)"
        $owner = Get-PortOwner $record.Port
        if ($owner) { Write-Warn "Port $($record.Port) is still in use by $owner; stop it by hand." }
    }
    Remove-Item $StateFile -ErrorAction SilentlyContinue
}

function Get-PortOwner([int]$Port) {
    if (Get-Command Get-NetTCPConnection -ErrorAction SilentlyContinue) {
        $listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $listener) { return $null }
        $owner = Get-Process -Id $listener.OwningProcess -ErrorAction SilentlyContinue
        return "$($owner.ProcessName ?? 'unknown') (PID $($listener.OwningProcess))"
    }

    foreach ($address in @('127.0.0.1', '::1')) {
        $client = [System.Net.Sockets.TcpClient]::new()
        try { if ($client.ConnectAsync($address, $Port).Wait(500)) { return 'an unknown process' } } catch { } finally { $client.Dispose() }
    }
    return $null
}
