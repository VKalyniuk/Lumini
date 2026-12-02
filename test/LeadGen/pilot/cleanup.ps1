<#
.SYNOPSIS
    Removes what one LeadGen pilot verification run left behind, and only that (spec LG-020, R10).

.DESCRIPTION
    Reads the run's manifest under the ignored runs/<RunId> directory and removes:
      - each container the manifest names, only when the runtime reports exactly that name, the
        run's label with this RunId, the resource label the manifest gives it and, when the AppHost
        recorded one in containers.json, the same id; with its anonymous volumes;
      - the paths the manifest lists as removable (the published BFFs, credentials.json and a cleanup
        run's control files), only after each resolves inside the run directory and is no link.
    A container that carries the run's label but is not in the manifest, or one whose checks fail,
    is reported and left alone. There is no prune, no truncation and no deletion by pattern.

    The parent run of a multi-phase check suite (spec LG-038) owns no container: it records one child
    run per phase, and is cleaned by cleaning each child that exists the same way - only a child whose
    own manifest names this run as its parent and the same phase - and then its own removable paths.
    What a child leaves outstanding is outstanding for the parent too.

    The manifest, fixture.json and containers.json stay as the run's record; the outcome is written
    to cleanup.json. Safe to run again: what is already gone counts as removed.

    Exit codes: 0 when nothing is outstanding, 1 when something is (see cleanup.json), 2 on an
    invalid RunId or a run directory that is missing or not this run's.

.EXAMPLE
    pwsh -File test/LeadGen/pilot/cleanup.ps1 -RunId <same-guid>
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RunId
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$runLabel = 'lumini.pilot.run'
$resourceLabel = 'lumini.pilot.resource'

# Runs a native command with its stderr discarded. Windows PowerShell turns redirected native stderr
# into a terminating error under 'Stop', so the preference is relaxed inside this function only.
function Invoke-Quietly([scriptblock] $command) {
    $ErrorActionPreference = 'Continue'
    & $command 2> $null
}

function Fail([int] $code, [string] $message) {
    Write-Host "cleanup.ps1: $message" -ForegroundColor Red
    exit $code
}

function Get-Property($object, [string] $name) {
    if ($null -ne $object -and $object.PSObject.Properties.Name -contains $name) { return $object.$name }
    return $null
}

# --- The run: its directory must exist under the runs directory and its manifest must name it. ---

$parsed = [guid]::Empty
if (-not [guid]::TryParseExact($RunId, 'D', [ref] $parsed) -or $parsed -eq [guid]::Empty) {
    Fail 2 '-RunId must be the non-empty GUID the run was started with.'
}
$runGuid = $parsed.ToString('D')

$runsRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'runs'))
$runDirectory = [System.IO.Path]::GetFullPath((Join-Path $runsRoot $runGuid))
$separator = [System.IO.Path]::DirectorySeparatorChar
if (-not $runDirectory.StartsWith($runsRoot + $separator, [StringComparison]::OrdinalIgnoreCase)) {
    Fail 2 "the run directory $runDirectory is not under $runsRoot."
}

$manifestPath = Join-Path $runDirectory 'manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    Fail 2 "run $runGuid has no manifest at $manifestPath; nothing is removed without one."
}
if ((Get-Item -LiteralPath $runDirectory -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
    Fail 2 "the run directory $runDirectory is a link; nothing is removed through it."
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ([string] (Get-Property $manifest 'runId') -ne $runGuid) {
    Fail 2 "the manifest at $manifestPath does not belong to run $runGuid."
}

$removed = New-Object System.Collections.Generic.List[string]
$outstanding = New-Object System.Collections.Generic.List[string]

# --- Child runs: one per phase a parent run records; a child never started has nothing to clean. ---

foreach ($phase in @(Get-Property $manifest 'phases')) {
    if ($null -eq $phase) { continue }
    $phaseName = [string] (Get-Property $phase 'name')
    $childParsed = [guid]::Empty
    if (-not [guid]::TryParseExact([string] (Get-Property $phase 'runId'), 'D', [ref] $childParsed) -or $childParsed -eq [guid]::Empty -or $childParsed -eq $parsed) {
        $outstanding.Add("phase ${phaseName}: its recorded run id is not a child run's GUID; not cleaned.")
        continue
    }
    $childId = $childParsed.ToString('D')
    $childDirectory = [System.IO.Path]::GetFullPath((Join-Path $runsRoot $childId))
    if (-not (Test-Path -LiteralPath $childDirectory)) {
        $removed.Add("run $childId of phase $phaseName (not started)")
        continue
    }

    $childManifest = $null
    try {
        $childManifest = Get-Content -LiteralPath (Join-Path $childDirectory 'manifest.json') -Raw | ConvertFrom-Json
    }
    catch {
        # A missing or unreadable manifest leaves the child alone.
    }
    if ([string] (Get-Property $childManifest 'parentRunId') -ne $runGuid -or [string] (Get-Property $childManifest 'phase') -cne $phaseName) {
        $outstanding.Add("run $childId of phase ${phaseName}: its manifest does not name this run as its parent; not cleaned.")
        continue
    }

    & $PSCommandPath -RunId $childId
    $childCode = $LASTEXITCODE
    $childOutstanding = @("cleanup.ps1 exited with $childCode and recorded no result.")
    try {
        $childResult = Get-Content -LiteralPath (Join-Path $childDirectory 'cleanup.json') -Raw | ConvertFrom-Json
        if ([string] (Get-Property $childResult 'runId') -eq $childId) {
            $childOutstanding = @(Get-Property $childResult 'outstanding' | Where-Object { $null -ne $_ } | ForEach-Object { [string] $_ })
        }
    }
    catch {
        # No readable result leaves the child outstanding.
    }
    if ($childCode -ne 0 -and $childOutstanding.Count -eq 0) {
        $childOutstanding = @("cleanup.ps1 exited with $childCode.")
    }

    if ($childOutstanding.Count -eq 0) {
        $removed.Add("run $childId of phase $phaseName")
    }
    foreach ($item in $childOutstanding) {
        $outstanding.Add("run $childId of phase ${phaseName}: $item")
    }
}

# --- Containers: by exact name, then checked by label and recorded id before removal. ---

$recordedIds = @{}
$containersPath = Join-Path $runDirectory 'containers.json'
if (Test-Path -LiteralPath $containersPath -PathType Leaf) {
    $record = Get-Content -LiteralPath $containersPath -Raw | ConvertFrom-Json
    if ([string] (Get-Property $record 'runId') -eq $runGuid) {
        foreach ($container in @(Get-Property $record 'containers')) {
            $recordedIds[[string] $container.resource] = [string] $container.id
        }
    }
    else {
        $outstanding.Add("containers.json does not belong to run $runGuid; recorded ids were not used.")
    }
}

$runtime = [string] (Get-Property $manifest 'containerRuntime')
$expected = @(Get-Property $manifest 'containers')
$runtimeAvailable = -not [string]::IsNullOrWhiteSpace($runtime) -and [bool] (Get-Command $runtime -ErrorAction SilentlyContinue)
if ($runtimeAvailable) {
    Invoke-Quietly { & $runtime info } | Out-Null
    $runtimeAvailable = $LASTEXITCODE -eq 0
}

if (-not $runtimeAvailable) {
    foreach ($container in $expected) {
        $outstanding.Add("container $($container.name): the container runtime '$runtime' is not available to check it.")
    }
}
else {
    $expectedNames = @($expected | ForEach-Object { [string] $_.name })

    foreach ($container in $expected) {
        $name = [string] $container.name
        $resource = [string] $container.resource

        $inspected = Invoke-Quietly { & $runtime container inspect $name }
        if ($LASTEXITCODE -ne 0) {
            # Already gone - removed by the AppHost with its session, or never created - only when the
            # runtime lists no container of that exact name; any other failure stays outstanding.
            $listed = Invoke-Quietly { & $runtime container ls --all --filter "name=^/?$name`$" --format '{{.Names}}' }
            if ($LASTEXITCODE -eq 0 -and -not ($listed | Where-Object { $_ })) {
                $removed.Add("container $name (not present)")
            }
            else {
                $outstanding.Add("container ${name}: the runtime could not inspect it.")
            }
            continue
        }

        # The runtime answers a JSON array; Windows PowerShell hands it over unenumerated.
        $details = ($inspected | Out-String | ConvertFrom-Json) | ForEach-Object { $_ } | Select-Object -First 1
        $id = [string] $details.Id
        $actualName = ([string] $details.Name).TrimStart('/')
        $labels = Get-Property (Get-Property $details 'Config') 'Labels'
        $recordedId = $recordedIds[$resource]

        $problems = @()
        if ($actualName -ne $name) { $problems += "its name is '$actualName'" }
        if ([string] (Get-Property $labels $runLabel) -ne $runGuid) { $problems += "its $runLabel label is not this run" }
        if ([string] (Get-Property $labels $resourceLabel) -ne $resource) { $problems += "its $resourceLabel label is not '$resource'" }
        if ($recordedId -and -not $id.StartsWith($recordedId, [StringComparison]::OrdinalIgnoreCase) -and -not $recordedId.StartsWith($id, [StringComparison]::OrdinalIgnoreCase)) {
            $problems += "its id is not the one the AppHost recorded"
        }

        if ($problems.Count -gt 0) {
            $outstanding.Add("container ${name}: not removed, $($problems -join ', ').")
            continue
        }

        Invoke-Quietly { & $runtime container rm --force --volumes $id } | Out-Null
        Invoke-Quietly { & $runtime container inspect $id } | Out-Null
        if ($LASTEXITCODE -eq 0) {
            $outstanding.Add("container ${name}: removal failed.")
        }
        else {
            $removed.Add("container $name ($id)")
        }
    }

    # Anything else carrying this run's label is reported, never removed: the manifest does not own it.
    $labelled = Invoke-Quietly { & $runtime container ls --all --filter "label=$runLabel=$runGuid" --format '{{.Names}}' }
    if ($LASTEXITCODE -ne 0) {
        $outstanding.Add("containers labelled with run ${runGuid}: the runtime could not list them.")
    }
    else {
        foreach ($other in @($labelled | Where-Object { $_ -and ($expectedNames -notcontains $_.Trim().TrimStart('/')) })) {
            $outstanding.Add("container $($other.Trim()): carries this run's label but is not in the manifest; left alone.")
        }
    }
}

# --- Files: only the removable paths the manifest lists, resolved inside the run directory. ---

foreach ($relative in @(Get-Property (Get-Property $manifest 'paths') 'removable')) {
    $path = [System.IO.Path]::GetFullPath((Join-Path $runDirectory ([string] $relative)))
    if (-not $path.StartsWith($runDirectory + $separator, [StringComparison]::OrdinalIgnoreCase)) {
        $outstanding.Add("path ${relative}: resolves outside the run directory; not removed.")
        continue
    }
    if (-not (Test-Path -LiteralPath $path)) {
        $removed.Add("path $relative (not present)")
        continue
    }

    $links = @(Get-Item -LiteralPath $path -Force) + @(Get-ChildItem -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue) |
        Where-Object { $_.Attributes -band [System.IO.FileAttributes]::ReparsePoint }
    if (@($links).Count -gt 0) {
        $outstanding.Add("path ${relative}: holds a link; not removed.")
        continue
    }

    try {
        Remove-Item -LiteralPath $path -Recurse -Force
        $removed.Add("path $relative")
    }
    catch {
        $outstanding.Add("path ${relative}: removal failed: $($_.Exception.Message)")
    }
}

# --- The outcome, kept beside the manifest. ---

$result = [ordered] @{
    runId       = $runGuid
    completedAt = [DateTime]::UtcNow.ToString('o')
    removed     = @($removed)
    outstanding = @($outstanding)
}
[System.IO.File]::WriteAllText((Join-Path $runDirectory 'cleanup.json'), ($result | ConvertTo-Json -Depth 4))

foreach ($item in $removed) { Write-Host "cleanup.ps1: removed $item" }
if ($outstanding.Count -gt 0) {
    foreach ($item in $outstanding) { Write-Host "cleanup.ps1: OUTSTANDING $item" -ForegroundColor Red }
    exit 1
}

Write-Host "cleanup.ps1: run $runGuid is clean."
exit 0
