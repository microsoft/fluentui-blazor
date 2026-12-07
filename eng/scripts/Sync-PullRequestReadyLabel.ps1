#Requires -Version 7.0
<#
.SYNOPSIS
    Report or synchronize the READY label on open GitHub pull requests.
.DESCRIPTION
    Read-only unless -Apply is specified. Applying changes requires an existing
    repository label. Requires GitHub CLI authentication. Only review threads
    have a resolved state; general discussion comments and review approvals
    are not evaluated.
.EXAMPLE
    .\eng\scripts\Sync-PullRequestReadyLabel.ps1
.EXAMPLE
    .\eng\scripts\Sync-PullRequestReadyLabel.ps1 -Apply -WhatIf
.EXAMPLE
    .\eng\scripts\Sync-PullRequestReadyLabel.ps1 -Apply
#>
[CmdletBinding(SupportsShouldProcess)]
param (
    [ValidateNotNullOrEmpty()]
    [string]$Label = 'READY',

    [switch]$Apply,

    [switch]$PassThru
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
Set-Variable -Name Repository -Value 'microsoft/fluentui-blazor' -Option Constant -Scope Script -WhatIf:$false -Confirm:$false

function Invoke-GitHubJson {
    param ([string[]]$Arguments)

    $output = @(& gh api --hostname github.com @Arguments 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "GitHub CLI failed (exit $LASTEXITCODE): $($output -join [Environment]::NewLine)"
    }

    $jsonOutput = @(
        foreach ($entry in $output) {
            if ($entry -is [System.Management.Automation.ErrorRecord]) {
                Write-Verbose "GitHub CLI: $entry"
            }
            else {
                $entry
            }
        }
    )
    $result = ConvertFrom-Json -InputObject ($jsonOutput -join [Environment]::NewLine) -AsHashtable -Depth 100 -NoEnumerate
    if ($result -is [System.Collections.IDictionary] -and $result.Contains('errors') -and $result.errors.Count -gt 0) {
        throw "GitHub GraphQL failed: $($result.errors.message -join '; ')"
    }

    return ,$result
}

function Get-PullRequestReadiness {
    param ([int]$Number)

    $query = @'
query($owner: String!, $name: String!, $number: Int!, $cursor: String) {
  repository(owner: $owner, name: $name) {
    pullRequest(number: $number) {
      state
      isDraft
      headRefOid
      updatedAt
      commits(last: 1) {
        nodes {
          commit {
            oid
            statusCheckRollup {
              state
              contexts(first: 1) { totalCount }
            }
          }
        }
      }
      reviewThreads(first: 100, after: $cursor) {
        nodes { isResolved }
        pageInfo { hasNextPage endCursor }
      }
    }
  }
}
'@

    $cursor = $null
    $cursors = [System.Collections.Generic.HashSet[string]]::new()
    $snapshot = $null
    $unresolvedThreads = 0

    do {
        $arguments = @(
            'graphql', '-f', "query=$query",
            '-f', "owner=$owner", '-f', "name=$name", '-F', "number=$Number"
        )
        if ($null -ne $cursor) {
            $arguments += @('-f', "cursor=$cursor")
        }

        $response = Invoke-GitHubJson -Arguments $arguments
        $pullRequest = $response.data.repository.pullRequest
        if ($null -eq $pullRequest -or $pullRequest.isDraft -isnot [bool] -or
            $pullRequest.reviewThreads.nodes -isnot [array]) {
            throw 'GitHub did not return a complete pull request.'
        }

        if ($null -ne $snapshot -and (
            $snapshot.headRefOid -ne $pullRequest.headRefOid -or
            $snapshot.updatedAt -ne $pullRequest.updatedAt -or
            $snapshot.state -ne $pullRequest.state -or
            $snapshot.isDraft -ne $pullRequest.isDraft
        )) {
            throw 'The pull request changed while reading review threads. Run the script again.'
        }
        $snapshot = $pullRequest

        foreach ($thread in $pullRequest.reviewThreads.nodes) {
            if ($thread.isResolved -isnot [bool]) {
                throw 'GitHub returned an incomplete review thread.'
            }
            if (-not $thread.isResolved) {
                $unresolvedThreads++
            }
        }

        $pageInfo = $pullRequest.reviewThreads.pageInfo
        if ($pageInfo.hasNextPage -isnot [bool]) {
            throw 'GitHub returned incomplete review thread pagination.'
        }
        if ($pageInfo.hasNextPage) {
            $cursor = $pageInfo.endCursor
            if ([string]::IsNullOrWhiteSpace($cursor) -or -not $cursors.Add($cursor)) {
                throw 'GitHub returned an invalid review thread cursor.'
            }
        }
    } while ($pageInfo.hasNextPage)

    $commits = @($snapshot.commits.nodes)
    if ($commits.Count -ne 1 -or $commits[0].commit.oid -ne $snapshot.headRefOid) {
        throw 'GitHub did not return checks for the current head commit.'
    }

    $rollup = $commits[0].commit.statusCheckRollup
    $checkState = 'NONE'
    $checkCount = 0
    if ($null -ne $rollup) {
        $checkState = $rollup.state
        $checkCount = $rollup.contexts.totalCount
        if ($checkState -notin @('SUCCESS', 'FAILURE', 'ERROR', 'PENDING', 'EXPECTED') -or
            ($checkCount -isnot [int] -and $checkCount -isnot [long]) -or $checkCount -lt 0) {
            throw 'GitHub returned an unknown or incomplete check rollup.'
        }
    }

    $reasons = [System.Collections.Generic.List[string]]::new()
    if ($snapshot.state -ne 'OPEN') { $reasons.Add('PR is no longer open') }
    if ($snapshot.isDraft) { $reasons.Add('Draft PR') }
    if ($unresolvedThreads -gt 0) { $reasons.Add("$unresolvedThreads unresolved review thread(s)") }
    if ($checkCount -eq 0) {
        $reasons.Add('No checks available')
    }
    elseif ($checkState -ne 'SUCCESS') {
        $reasons.Add("Checks: $checkState")
    }

    return [pscustomobject]@{
        Snapshot = $snapshot
        Ready = $reasons.Count -eq 0
        UnresolvedThreads = $unresolvedThreads
        Checks = "$checkState ($checkCount)"
        Reason = $(if ($reasons.Count -eq 0) { 'No unresolved review threads; checks passed' } else { $reasons -join '; ' })
    }
}

function Write-PullRequestResult {
    param ([psobject]$Result)

    if ($PassThru) {
        return $Result
    }

    if ($Result.Ready -eq $true) {
        Write-Host 'Ready' -ForegroundColor Green -NoNewline
    }
    else {
        Write-Host '     ' -NoNewline
    }
    Write-Host " - PR $($Result.Number): $($Result.Title)"
}

Get-Command gh -ErrorAction Stop | Out-Null
$owner, $name = $Repository.Split('/')
$encodedLabel = [Uri]::EscapeDataString($Label)
$labelPages = Invoke-GitHubJson -Arguments @(
    '--method', 'GET', "repos/$Repository/labels?per_page=100", '--paginate', '--slurp'
)
if ($labelPages -isnot [array]) {
    throw 'GitHub did not return a paginated label list.'
}
$labelExists = @($labelPages | ForEach-Object { $_ } | Where-Object { $_.name -ieq $Label }).Count -gt 0
if (-not $labelExists) {
    $message = "The repository label '$Label' does not exist in '$Repository'. Create it separately before applying changes."
    if ($Apply -and -not $WhatIfPreference) {
        throw $message
    }
    Write-Warning "$message Continuing in report-only mode."
}

$pages = Invoke-GitHubJson -Arguments @(
    '--method', 'GET', "repos/$Repository/pulls?state=open&per_page=100", '--paginate', '--slurp'
)
if ($pages -isnot [array]) {
    throw 'GitHub did not return a paginated pull request list.'
}
$failures = 0
$processed = 0

foreach ($page in $pages) {
    foreach ($pullRequest in $page) {
        $number = [int]$pullRequest.number
        $title = [string]$pullRequest.title
        $processed++

        try {
            $readiness = Get-PullRequestReadiness -Number $number
            $current = Invoke-GitHubJson -Arguments @('--method', 'GET', "repos/$Repository/pulls/$number")
            $snapshot = $readiness.Snapshot
            if ($current.labels -isnot [array] -or $current.draft -isnot [bool]) {
                throw 'GitHub did not return complete pull request metadata.'
            }
            if ($current.state -ne 'open' -or $snapshot.state -ne 'OPEN' -or
                $current.head.sha -ne $snapshot.headRefOid -or
                $current.draft -ne $snapshot.isDraft -or
                [DateTimeOffset]$current.updated_at -ne [DateTimeOffset]$snapshot.updatedAt) {
                throw 'The pull request changed during evaluation. No label was changed; run the script again.'
            }

            $hasLabel = @($current.labels | Where-Object { $_.name -ieq $Label }).Count -gt 0
            $action = 'Unchanged'
            if ($readiness.Ready -ne $hasLabel) {
                $verb = if ($readiness.Ready) { 'Add' } else { 'Remove' }
                $action = "Would$verb"
                if ($Apply -and -not $WhatIfPreference -and $PSCmdlet.ShouldProcess("$Repository#$number", "$verb label '$Label'")) {
                    if ($readiness.Ready) {
                        Invoke-GitHubJson -Arguments @(
                            '--method', 'POST', "repos/$Repository/issues/$number/labels", '-f', "labels[]=$Label"
                        ) | Out-Null
                    }
                    else {
                        Invoke-GitHubJson -Arguments @(
                            '--method', 'DELETE', "repos/$Repository/issues/$number/labels/$encodedLabel"
                        ) | Out-Null
                    }
                    $action = if ($readiness.Ready) { 'Added' } else { 'Removed' }
                }
            }

            $result = [pscustomobject]@{
                Number = $number
                Title = $title
                Ready = $readiness.Ready
                UnresolvedThreads = $readiness.UnresolvedThreads
                Checks = $readiness.Checks
                Action = $action
                Reason = $readiness.Reason
            }
        }
        catch {
            $failures++
            Write-Error -Message "PR #${number}: $($_.Exception.Message)" -ErrorAction Continue
            $result = [pscustomobject]@{
                Number = $number
                Title = $title
                Ready = $null
                UnresolvedThreads = $null
                Checks = 'UNKNOWN'
                Action = 'Error'
                Reason = $_.Exception.Message
            }
        }

        Write-PullRequestResult -Result $result
    }
}

if ($processed -eq 0) {
    Write-Verbose 'No open pull requests.'
}
if ($failures -gt 0) {
    throw "Failed to evaluate or update $failures pull request(s). See the errors above."
}
