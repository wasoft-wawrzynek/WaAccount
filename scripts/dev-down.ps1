#Requires -Version 7.0
<#
.SYNOPSIS
    Stops the local stack started by dev-up.ps1.
.DESCRIPTION
    Stops the Api, UI and Schedules processes and the Docker containers. Data is kept unless -Reset is given:
    -Reset also deletes the database volume and the .local/ folder (fake outbox, fixtures, logs).
#>
[CmdletBinding()]
param(
    [switch]$Reset
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'dev-common.ps1')

if (Get-RecordedProcesses) { Stop-RecordedProcesses }
else { Write-Done 'No running Api/UI/Schedules processes recorded' }

if (-not (Test-DockerRunning)) {
    if ($Reset) { Stop-DevStack 'Docker is not running, so the database volume cannot be removed. Start Docker Desktop and run dev-down -Reset again.' }
    Write-Warn 'Docker is not running; no containers to stop.'
    exit 0
}

$volumeFlag = $Reset ? @('--volumes') : @()
Invoke-Compose --profile schedules down @volumeFlag
if ($LASTEXITCODE -ne 0) { Stop-DevStack 'docker compose down failed (see the output above).' }

if ($Reset) {
    Remove-Item $LocalDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Done 'Database volume and .local/ removed; the next dev-up seeds the default scenario'
}
else {
    Write-Done 'Containers stopped; data and .local/ kept'
}
