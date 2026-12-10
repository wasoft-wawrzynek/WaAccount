# Checks every thread folder in work/: fails on a broken or closed thread, warns on a stale one.
# Prints GitHub annotations (::error:: / ::warning::), so CI shows them on the PR. Exit code 1 on any error.

param(
    [string]$WorkDir = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'work'),
    [int]$StaleDays = 30
)

$requiredFields = 'thread', 'track', 'stage', 'status', 'updated'
$knownStatuses = 'in-progress', 'ready', 'closed'
$today = [DateTime]::UtcNow.Date

function Get-FrontMatter([string]$Path) {
    $lines = @(Get-Content $Path)
    $fields = @{}
    if ($lines.Count -eq 0 -or $lines[0].Trim() -ne '---') { return $fields }
    foreach ($line in $lines | Select-Object -Skip 1) {
        if ($line.Trim() -eq '---') { break }
        if ($line -match '^\s*([A-Za-z_-]+)\s*:\s*(.*?)\s*$') { $fields[$Matches[1]] = $Matches[2] }
    }
    return $fields
}

function Test-Thread([System.IO.DirectoryInfo]$Folder) {
    $errors = [System.Collections.Generic.List[string]]::new()
    $warnings = [System.Collections.Generic.List[string]]::new()
    $statePath = Join-Path $Folder.FullName 'state.md'

    if (-not (Test-Path $statePath -PathType Leaf)) {
        $errors.Add('state.md is missing')
        return $errors, $warnings
    }

    $fields = Get-FrontMatter $statePath
    foreach ($name in $requiredFields) {
        if ([string]::IsNullOrWhiteSpace($fields[$name])) { $errors.Add("field '$name' is missing") }
    }

    if ($fields.thread -and $fields.thread -ne $Folder.Name) {
        $errors.Add("thread '$($fields.thread)' does not match the folder name")
    }

    if ($fields.status -eq 'closed') {
        $errors.Add('status is closed: finish Close and delete the folder')
    } elseif ($fields.status -and $fields.status -notin $knownStatuses) {
        $errors.Add("status '$($fields.status)' is unknown (expected: $($knownStatuses -join ', '))")
    }

    if ($fields.updated) {
        $updated = [DateTime]::MinValue
        $valid = [DateTime]::TryParseExact($fields.updated, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::None, [ref]$updated)
        if (-not $valid) {
            $errors.Add("updated '$($fields.updated)' is not a yyyy-mm-dd date")
        } elseif ($updated -gt $today.AddDays(1)) {
            $errors.Add("updated '$($fields.updated)' is in the future")
        } elseif (($today - $updated).Days -gt $StaleDays) {
            $warnings.Add("updated $($fields.updated) is more than $StaleDays days old: continue, park or abandon the thread")
        }
    }

    return $errors, $warnings
}

if (-not (Test-Path $WorkDir -PathType Container)) {
    Write-Host "::error::work folder not found: $WorkDir"
    exit 1
}

$errorCount = 0
$folders = @(Get-ChildItem $WorkDir -Directory | Sort-Object Name)
foreach ($folder in $folders) {
    $errors, $warnings = Test-Thread $folder
    foreach ($message in $errors) { Write-Host "::error::work/$($folder.Name): $message" }
    foreach ($message in $warnings) { Write-Host "::warning::work/$($folder.Name): $message" }
    $errorCount += $errors.Count
}

if ($errorCount -gt 0) {
    Write-Host "work/ check failed: $errorCount error(s) in $($folders.Count) thread(s)."
    exit 1
}
Write-Host "work/ check passed: $($folders.Count) thread(s)."
