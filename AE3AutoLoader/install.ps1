param(
    [string]$TargetDirectory = 'D:\D01\03\AEAssistLoader7.5',
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$dist = Join-Path $root 'dist\AEAssistLoader'

if (-not (Test-Path (Join-Path $dist 'AEAssistLoader.dll'))) {
    throw 'dist\AEAssistLoader\AEAssistLoader.dll not found. Run build.ps1 first.'
}

if (Get-Process -Name ffxiv_dx11 -ErrorAction SilentlyContinue) {
    if (-not $Force) {
        throw 'ffxiv_dx11 is still running. Close the game, then run install.ps1 again (or pass -Force).'
    }
}

$resolvedTarget = [System.IO.Path]::GetFullPath($TargetDirectory)
if (-not (Test-Path (Join-Path $resolvedTarget 'AEAssistLoader.dll'))) {
    # Allow a new empty directory, but keep the target under D:\D01\03\.
    if (-not $resolvedTarget.StartsWith('D:\D01\03\', [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to install outside D:\D01\03\: $resolvedTarget"
    }
}

New-Item -ItemType Directory -Force -Path $resolvedTarget | Out-Null

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupDirectory = Join-Path $root "backup\$stamp"
New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null

foreach ($name in 'AEAssistLoader.dll', 'AEAssistLoader.pdb', 'AEAssistLoader.deps.json', 'AEAssistLoader.json') {
    $source = Join-Path $dist $name
    if (-not (Test-Path $source)) {
        continue
    }
    $destination = Join-Path $resolvedTarget $name
    if (Test-Path $destination) {
        Copy-Item $destination (Join-Path $backupDirectory $name) -Force
    }
    Copy-Item $source $destination -Force
}

Write-Host "installed to: $resolvedTarget"
Write-Host "backup: $backupDirectory"
Write-Host 'Next: start the game. Dalamud dev plugin AEAssistV3 (StartOnBoot=true) loads AEAssist.dll immediately.'
