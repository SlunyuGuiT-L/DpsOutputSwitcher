param(
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$DownloadUrl,
    [string]$RepoUrl = "",
    [string]$ManifestPath = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $ManifestPath) {
    $ManifestPath = Join-Path $root "bin\Release\DpsOutputSwitcher.json"
}

if (-not (Test-Path $ManifestPath)) {
    throw "Manifest not found: $ManifestPath"
}

$manifestText = [System.IO.File]::ReadAllText($ManifestPath, [System.Text.Encoding]::UTF8)
$manifest = $manifestText | ConvertFrom-Json

if (-not $RepoUrl) {
    $RepoUrl = $manifest.RepoUrl
}

$lastUpdate = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$repoPath = Join-Path $root "repo.json"

$newEntry = [pscustomobject][ordered]@{
    Author            = $manifest.Author
    Name              = $manifest.Name
    InternalName      = "DpsOutputSwitcher"
    AssemblyVersion   = $Version
    Description       = $manifest.Description
    ApplicableVersion = "any"
    RepoUrl           = $RepoUrl
    Tags              = @($manifest.Tags)
    CategoryTags      = @("utility")
    LoadPriority      = 0
    IsHide            = $false
    IsTestingExclusive = $false
    DownloadLink      = $DownloadUrl
    DownloadLinkInstall = $DownloadUrl
    DownloadLinkTesting = $DownloadUrl
    LastUpdate        = $lastUpdate
    DalamudApiLevel   = 15
    LoadRequiredState = 0
    LoadSync          = $false
    CanUnloadAsync    = $false
    Punchline         = $manifest.Punchline
    AcceptsFeedback   = $true
}

$existing = @()
if (Test-Path $repoPath) {
    try {
        $parsed = [System.IO.File]::ReadAllText($repoPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        if ($parsed) { $existing = @($parsed) }
    }
    catch {
        Write-Host "existing repo.json could not be parsed, rebuilding it"
    }
}

$replaced = $false
$entries = foreach ($entry in $existing) {
    if ($entry.InternalName -eq "DpsOutputSwitcher") {
        $replaced = $true
        $newEntry
    }
    else {
        $entry
    }
}
if (-not $replaced) {
    $entries = @($entries) + $newEntry
}

$repoJson = ConvertTo-Json -InputObject @($entries) -Depth 6
[System.IO.File]::WriteAllText($repoPath, $repoJson, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "repo.json updated: $repoPath"
