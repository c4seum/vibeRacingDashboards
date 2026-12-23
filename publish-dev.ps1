# Builds the local test version (DEV build) into .\publish, with the working copy of the overlays next to this repository.
$ErrorActionPreference = 'Stop'
$tools = @('..\vibeRacingOverlays\app\tools', 'external\vibeRacingOverlays\tools') | ForEach-Object { Join-Path $PSScriptRoot $_ } | Where-Object { Test-Path (Join-Path $_ 'publish-app-dev.ps1') } | Select-Object -First 1
& (Join-Path $tools 'publish-app-dev.ps1') -Name vibeRacingDashboards -Root $PSScriptRoot -Project (Join-Path $PSScriptRoot 'src\vibeRacingDashboards')
