# Builds the installer and the portable zip in .\dist. The overlays in it are always a release.
# Usage:  .\build-release.ps1 -Version 2026.52.1
param([Parameter(Mandatory = $true)][string]$Version)

$ErrorActionPreference = 'Stop'
$overlays = Join-Path $PSScriptRoot 'external\vibeRacingOverlays'
$overlaysVersion = & (Join-Path $overlays 'tools\release-of.ps1') $overlays
& (Join-Path $overlays 'tools\build-app.ps1') -Name vibeRacingDashboards -Version $Version -Root $PSScriptRoot `
    -Project (Join-Path $PSScriptRoot 'src\vibeRacingDashboards') -Icon (Join-Path $PSScriptRoot 'src\vibeRacingDashboards\app.ico') `
    -Readme (Join-Path $PSScriptRoot 'dist-readme.txt') -About 'iRacing dashboards for a second screen' -Keeps 'dashboard settings' `
    -Properties "DashboardsVersion=$Version", "OverlaysVersion=$overlaysVersion"
