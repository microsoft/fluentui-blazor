#Requires -Version 7.0

[CmdletBinding(SupportsShouldProcess)]
param(
    [string] $SourceRoot = 'D:\Source\FluentUI\fluentui\packages\charts\chart-web-components\src',
    [string] $DestinationRoot = (Join-Path $PSScriptRoot 'src')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $SourceRoot -PathType Container)) {
    throw "Chart Web Components source folder does not exist: $SourceRoot"
}

if (-not (Test-Path -LiteralPath $DestinationRoot -PathType Container)) {
    throw "Charts.Scripts destination folder does not exist: $DestinationRoot"
}

$resolvedSourceRoot = (Resolve-Path -LiteralPath $SourceRoot).Path
$resolvedDestinationRoot = (Resolve-Path -LiteralPath $DestinationRoot).Path
$excludedTypeScriptPattern = '\.(bench|spec|stories)\.ts$'
$excludedChartDirectories = @(
    'stacked-bar-chart'
    'tree-chart'
)
$copiedFileCount = 0
$skippedFileCount = 0

function Get-MappedRelativePath([string] $RelativePath) {
    $parts = $RelativePath -split '[\\/]', 2
    $directory = if ($parts[0] -eq 'utils') {
        'Utilities'
    } else {
        [regex]::Replace($parts[0], '(^|-)([a-z])', {
            param($match)
            $match.Groups[2].Value.ToUpperInvariant()
        })
    }

    return Join-Path (Join-Path 'Charts' $directory) $parts[1]
}

foreach ($sourceFile in Get-ChildItem -LiteralPath $resolvedSourceRoot -File -Recurse) {
    $relativePath = [System.IO.Path]::GetRelativePath($resolvedSourceRoot, $sourceFile.FullName)
    $relativeDirectory = Split-Path -Parent $relativePath
    $chartDirectory = ($relativeDirectory -split '[\\/]')[0]

    if (-not $relativePath.Contains([System.IO.Path]::DirectorySeparatorChar) -or
        $sourceFile.Name -match $excludedTypeScriptPattern -or
        $excludedChartDirectories -contains $chartDirectory) {
        $skippedFileCount++
        continue
    }

    $destinationPath = Join-Path $resolvedDestinationRoot (Get-MappedRelativePath $relativePath)
    $destinationDirectory = Split-Path -Parent $destinationPath

    if ($PSCmdlet.ShouldProcess($destinationPath, "Copy $($sourceFile.FullName)")) {
        if (-not (Test-Path -LiteralPath $destinationDirectory -PathType Container)) {
            New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
        }

        Copy-Item -LiteralPath $sourceFile.FullName -Destination $destinationPath -Force
        if ($sourceFile.Extension -eq '.ts') {
            $content = [System.IO.File]::ReadAllText($destinationPath)
            $rewrittenContent = [regex]::Replace($content, '(?<skip>//[^\r\n]*|/\*[\s\S]*?\*/|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''|`(?:\\.|[^`\\])*`)|(?<prefix>\bfrom\s*|\bimport\s*(?:\(\s*)?|\brequire\s*\(\s*)(?<quote>[''"])(?<path>\.{1,2}/[^''"\r\n]+)\k<quote>', {
                param($match)
                if ($match.Groups['skip'].Success) {
                    return $match.Value
                }
                $importPath = $match.Groups['path'].Value
                $sourceTarget = [System.IO.Path]::GetFullPath((Join-Path $sourceFile.DirectoryName $importPath))
                $relativeTarget = [System.IO.Path]::GetRelativePath($resolvedSourceRoot, $sourceTarget)
                $targetParts = $relativeTarget -split '[\\/]', 2
                if ($targetParts.Count -lt 2 -or $targetParts[0] -eq '..' -or $targetParts[0] -eq $chartDirectory) {
                    return $match.Value
                }

                $destinationTarget = Join-Path $resolvedDestinationRoot (Get-MappedRelativePath $relativeTarget)
                $mappedImport = [System.IO.Path]::GetRelativePath($destinationDirectory, $destinationTarget).Replace('\', '/')
                if (-not $mappedImport.StartsWith('.')) {
                    $mappedImport = "./$mappedImport"
                }
                return $match.Groups['prefix'].Value + $match.Groups['quote'].Value + $mappedImport + $match.Groups['quote'].Value
            })
            if ($rewrittenContent -cne $content) {
                [System.IO.File]::WriteAllText($destinationPath, $rewrittenContent)
            }
        }
        $copiedFileCount++
    }
}

Write-Host "Copied $copiedFileCount chart files to $resolvedDestinationRoot."
Write-Host "Skipped $skippedFileCount root, benchmark, story, test, stacked-bar-chart, and tree-chart files."
