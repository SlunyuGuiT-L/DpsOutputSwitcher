param(
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'AE3AutoLoader.csproj'

# Prefer XIVLauncherCN; fall back to E:\dshku\.dalamud-dev.
if (-not $env:DALAMUD_HOME) {
    $candidates = @(
        (Join-Path $env:APPDATA 'XIVLauncherCN\addon\Hooks\dev'),
        (Join-Path $env:APPDATA 'XIVLauncher\addon\Hooks\dev'),
        (Join-Path (Split-Path $root -Parent) '.dalamud-dev')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path (Join-Path $candidate 'Dalamud.dll')) {
            $env:DALAMUD_HOME = $candidate
            break
        }
    }
}

if (-not $env:DALAMUD_HOME -or -not (Test-Path (Join-Path $env:DALAMUD_HOME 'Dalamud.dll'))) {
    throw 'Set DALAMUD_HOME to a directory that contains Dalamud.dll.'
}

if ($Clean) {
    Remove-Item (Join-Path $root 'bin') -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $root 'obj') -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "[1/2] build (Dalamud: $env:DALAMUD_HOME)"
& dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

Write-Host '[2/2] assemble dist'
$out = Join-Path $root 'bin\Release'
$dist = Join-Path $root 'dist\AEAssistLoader'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

Copy-Item (Join-Path $out 'AEAssistLoader.dll') $dist -Force
Copy-Item (Join-Path $out 'AEAssistLoader.deps.json') $dist -Force
Copy-Item (Join-Path $root 'AEAssistLoader.json') $dist -Force
if (Test-Path (Join-Path $out 'AEAssistLoader.pdb')) {
    Copy-Item (Join-Path $out 'AEAssistLoader.pdb') $dist -Force
}

Write-Host "built: $dist\AEAssistLoader.dll"
Write-Host 'install: close the game, then run install.ps1 (or copy the 4 files over the AEAssistLoader7.5 folder).'
