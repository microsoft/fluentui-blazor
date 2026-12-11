<#
.SYNOPSIS
Collects TypeScript coverage from the existing Playwright integration tests.
.DESCRIPTION
Requires .NET SDK 10+, Node.js 22.18+ and the Playwright Chromium/WebKit browsers.
Builds in Debug with source maps, then generates local HTML, Cobertura and LCOV
reports for Core.Scripts, Core, Charts.Scripts and Charts. Normal builds and the
existing .NET coverage workflow are unchanged.
.EXAMPLE
.\tests\_StartTypeScriptCodeCoverage.ps1 -NoOpen
.EXAMPLE
.\tests\_StartTypeScriptCodeCoverage.ps1 -FilterClass '*FluentListboxTests','*FluentDonutChartTests'
#>
param(
    [switch]$NoOpen,
    [string[]]$FilterClass = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryDirectory = Split-Path -Parent $PSScriptRoot
$toolsDirectory = Join-Path $PSScriptRoot 'Integration\TypeScriptCoverage'
$project = Join-Path $PSScriptRoot 'Integration\Components.IntegrationTests.csproj'
$runName = '{0}-{1}' -f (Get-Date -Format 'yyyyMMdd-HHmmss'), [Guid]::NewGuid().ToString('N')
$resultsDirectory = Join-Path $PSScriptRoot "TestResults\TypeScript\$runName"
$rawDirectory = Join-Path $resultsDirectory 'raw'
$previousCoverageDirectory = [Environment]::GetEnvironmentVariable('FLUENTUI_TS_COVERAGE_DIRECTORY', 'Process')

Push-Location $repositoryDirectory
try {
    if (-not (Test-Path (Join-Path $toolsDirectory 'node_modules\monocart-coverage-reports')) -or
        -not (Test-Path (Join-Path $toolsDirectory 'node_modules\esbuild'))) {
        Write-Host '=== Installing local coverage report tools ==='
        Push-Location $toolsDirectory
        try {
            & npm ci --no-audit --no-fund
            if ($LASTEXITCODE -ne 0) { throw 'Installing TypeScript coverage tools failed.' }
        }
        finally {
            Pop-Location
        }
    }

    Write-Host '=== Building integration tests with TypeScript source maps ==='
    & dotnet build $project --configuration Debug -p:TypeScriptSourceMap=true -p:TypeScriptInlineSources=true
    if ($LASTEXITCODE -ne 0) { throw 'Building integration tests failed.' }

    New-Item -ItemType Directory -Path $rawDirectory -Force | Out-Null
    [Environment]::SetEnvironmentVariable('FLUENTUI_TS_COVERAGE_DIRECTORY', $rawDirectory, 'Process')

    $testArguments = @(
        'test', '--project', $project,
        '--no-build', '--no-launch-profile',
        '--configuration', 'Debug',
        '--report-trx', '--results-directory', $resultsDirectory
    )
    foreach ($filter in $FilterClass) {
        $testArguments += @('--filter-class', $filter)
    }

    Write-Host '=== Running integration tests with Chromium coverage ==='
    & dotnet @testArguments
    $testExitCode = $LASTEXITCODE

    Write-Host '=== Generating TypeScript coverage reports ==='
    & node (Join-Path $toolsDirectory 'report.mjs') $resultsDirectory
    if ($LASTEXITCODE -ne 0) { throw "Generating TypeScript coverage reports failed. Results: $resultsDirectory" }

    $reportPath = Join-Path $resultsDirectory 'Report\index.html'
    Write-Host "TypeScript coverage report: $reportPath"
    if (-not $NoOpen) {
        Start-Process $reportPath
    }
    if ($testExitCode -ne 0) {
        throw "Integration tests failed (exit code $testExitCode). The report contains partial coverage."
    }
}
finally {
    [Environment]::SetEnvironmentVariable('FLUENTUI_TS_COVERAGE_DIRECTORY', $previousCoverageDirectory, 'Process')
    Pop-Location
}
