#Requires -Version 7.0
<#
.SYNOPSIS
    Uploads a backup file to a Google Drive folder, then moves all but the newest backups in that folder to the trash.
.DESCRIPTION
    Used by .github/workflows/db-backup.yml after backup-db.ps1. The Google OAuth client and refresh token (full drive
    scope, see ops/google-oauth) come from parameters or the GOOGLE_OAUTH_CLIENT_ID, GOOGLE_OAUTH_CLIENT_SECRET and
    GOOGLE_OAUTH_REFRESH_TOKEN environment variables; the folder from -FolderId or DB_BACKUP_FOLDER_ID.
    Cleanup runs only after a successful upload and only touches files named waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump.
    Trashed files can be restored from the Drive trash for 30 days.
    Dot-sourcing the script only defines Select-BackupsToTrash, so the retention rule can be tried without Drive.
.EXAMPLE
    ./ops/db-backup/upload-backup.ps1 -FilePath ./.local/snapshots/waaccount-backup-2026-12-01T0200Z.dump
#>
[CmdletBinding()]
param(
    [string]$FilePath,
    [string]$FolderId = $env:DB_BACKUP_FOLDER_ID,
    [string]$ClientId = $env:GOOGLE_OAUTH_CLIENT_ID,
    [string]$ClientSecret = $env:GOOGLE_OAUTH_CLIENT_SECRET,
    [string]$RefreshToken = $env:GOOGLE_OAUTH_REFRESH_TOKEN,
    [ValidateRange(1, 1000)][int]$Keep = 12
)

$ErrorActionPreference = 'Stop'
$BackupNamePattern = '^waaccount-backup-\d{4}-\d{2}-\d{2}T\d{4}Z\.dump$'

function Select-BackupsToTrash {
    param(
        [AllowEmptyCollection()][object[]]$Files,
        [int]$Keep
    )
    $backups = @($Files | Where-Object { $_.name -cmatch $BackupNamePattern } | Sort-Object name, createdTime)
    if ($backups.Count -le $Keep) { return @() }
    $backups[0..($backups.Count - $Keep - 1)]
}

if ($MyInvocation.InvocationName -eq '.') { return }

foreach ($setting in @{
        FilePath = $FilePath; FolderId = $FolderId; ClientId = $ClientId
        ClientSecret = $ClientSecret; RefreshToken = $RefreshToken
    }.GetEnumerator()) {
    if (-not $setting.Value) { throw "Missing $($setting.Key): pass it as a parameter or set its environment variable." }
}
$file = Get-Item -LiteralPath $FilePath
if ($file.Name -cnotmatch $BackupNamePattern) {
    throw "$($file.Name) does not match waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump, so cleanup would never see it."
}

$token = (Invoke-RestMethod -Method Post -Uri 'https://oauth2.googleapis.com/token' -Body @{
        client_id     = $ClientId
        client_secret = $ClientSecret
        refresh_token = $RefreshToken
        grant_type    = 'refresh_token'
    }).access_token
if ($env:GITHUB_ACTIONS) { Write-Host "::add-mask::$token" }
$headers = @{ Authorization = "Bearer $token" }

Write-Host ("Uploading {0} ({1:N0} KB)" -f $file.Name, ($file.Length / 1KB))
$metadata = @{ name = $file.Name; parents = @($FolderId) } | ConvertTo-Json -Compress
$session = Invoke-WebRequest -Method Post -Headers $headers `
    -Uri 'https://www.googleapis.com/upload/drive/v3/files?uploadType=resumable' `
    -ContentType 'application/json; charset=UTF-8' -Body $metadata
$uploaded = Invoke-RestMethod -Method Put -Uri $session.Headers.Location[0] `
    -ContentType 'application/octet-stream' -InFile $file.FullName
Write-Host "Uploaded as Drive file $($uploaded.id)"

$query = "'$FolderId' in parents and trashed = false"
$files = [System.Collections.Generic.List[object]]::new()
$pageToken = $null
do {
    $uri = 'https://www.googleapis.com/drive/v3/files?pageSize=1000&fields=nextPageToken,files(id,name,createdTime)' +
        "&q=$([uri]::EscapeDataString($query))"
    if ($pageToken) { $uri += "&pageToken=$([uri]::EscapeDataString($pageToken))" }
    $page = Invoke-RestMethod -Headers $headers -Uri $uri
    if ($page.files) { $files.AddRange([object[]]$page.files) }
    $pageToken = $page.nextPageToken
} while ($pageToken)

$toTrash = @(Select-BackupsToTrash -Files $files -Keep $Keep)
Write-Host "Folder holds $($files.Count) file(s); keeping the newest $Keep backups, moving $($toTrash.Count) to the trash"
foreach ($old in $toTrash) {
    Invoke-RestMethod -Method Patch -Headers $headers -Uri "https://www.googleapis.com/drive/v3/files/$($old.id)" `
        -ContentType 'application/json' -Body '{"trashed":true}' | Out-Null
    Write-Host "Trashed $($old.name)"
}
