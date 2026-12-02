<#
.SYNOPSIS
    Starts one isolated LeadGen pilot verification run (spec LG-020, Contracts).

.DESCRIPTION
    Validates the run, writes its manifest under the ignored runs/<RunId> directory, publishes the
    real Platform and LeadGen BFFs there, builds the test AppHost and runs it in the foreground with
    only the run's own settings. The AppHost starts fresh PostgreSQL, RabbitMQ and Valkey containers,
    the real Access service, the pilot host of LeadGenSearch and both published BFFs, then creates the
    run's disposable organizations, roles and users through the Platform's ordinary routes.

    Stop the run with Ctrl+C. The script waits for the AppHost to dispose its resources, then runs
    cleanup.ps1 with the same RunId; run that again by hand whenever it reports outstanding work.

    With -CheckSuite (spec LG-036, R4) the run is an opt-in regression check instead: the script also
    publishes the check runner, the AppHost runs it once the fixture is up and stops the run when it
    ends, and after cleanup the script writes the run's ignored report.json from the runner's
    checks.json and what cleanup left outstanding. The suite fixes the scenario; -Scenario may then be
    left out. An unknown suite is refused before anything starts. No report is a pilot authorization.

    A multi-phase suite (spec LG-038, Contracts) runs one complete run per phase, in order, each a
    child run with a RunId of its own, recorded in this run's manifest before the child's directory or
    containers exist. The BFFs and the runner are published once into this run; each child gets a copy.
    The first phase whose AppHost exits nonzero or whose cleanup is outstanding stops the sequence, and
    later phases are Not run. cleanup.ps1 with this RunId cleans every child; report.json merges the
    phases' reports, with each phase's evidence under 'phases'.

    Exit codes: 0 after a run that stopped and cleaned up (and, with -CheckSuite, whose every case
    passed), 1 on a setup, startup, check or cleanup failure, 2 on an invalid argument or an already
    used RunId.

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -Scenario baseline

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite retention

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite authorization

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite quota

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite cleanup

.EXAMPLE
    pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite budgets
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RunId,

    [string] $Scenario,

    [string] $CheckSuite
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$environmentName = 'PilotVerification'
$runLabel = 'lumini.pilot.run'
$resourceLabel = 'lumini.pilot.resource'
$containerResources = @('postgres', 'messaging', 'cache')

# The check suites the runner knows (spec LG-036, R4), each with the scenario its fixture runs in.
$checkSuites = @{
    'retention' = 'synthetic-enabled'; 'authorization' = 'synthetic-enabled'; 'quota' = 'synthetic-enabled'
    'cleanup' = 'synthetic-enabled'; 'budgets' = 'synthetic-enabled'
}

# The phases of each multi-phase suite (spec LG-038, Contracts), in run order, each with the cases it
# declares in report order, as the runner's CheckSuites lists them; a phase whose checks.json lists
# other cases fails. A suite not listed here is single-phase.
$suitePhases = @{
    'quota' = [ordered] @{
        'quota-daily'   = @(
            'Quota_ConcurrentDailyAdmissions_NeverExceedThree',
            'Quota_FailedSourceAttempt_RemainsReserved',
            'Quota_AllowanceReads_DoNotReserve')
        'quota-monthly' = @('Quota_ConcurrentOrganizations_ShareMonthlyCeiling')
        'quota-boundary-1' = @('Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys')
        'quota-boundary-2' = @('Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys')
        'quota-boundary-3' = @('Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys')
    }
    # Spec LG-040: the caps scenarios, the one-second deadline and the workload, each a fresh fixture.
    'budgets' = [ordered] @{
        'budgets-caps'     = @(
            'Budgets_ThreeSyntheticPages_RespectResultAndRequestCaps',
            'Budgets_DuplicatePagesAndFailure_KeepOwningSpecOutcomes',
            'Budgets_DeadlineAndDisconnect_StopWithoutReplay',
            'Budgets_RealProviderEvidence_IsNotClaimed')
        'budgets-deadline' = @(
            'Budgets_DeadlineAndDisconnect_StopWithoutReplay',
            'Budgets_RealProviderEvidence_IsNotClaimed')
        'budgets-workload' = @(
            'Budgets_BoundedSequentialAndConcurrentRuns_CompleteWithinHarnessLimits',
            'Budgets_RealProviderEvidence_IsNotClaimed')
    }
}

# What cleanup.ps1 may delete inside the run directory; the manifest and the AppHost's records stay.
# 'control' holds the cleanup suite's restart requests and replies (spec LG-039), and nothing else.
# The parent run of a multi-phase suite holds the published output alone.
$removablePaths = @('publish', 'credentials.json', 'control')
$parentRemovablePaths = @('publish')

# Application settings no process of the run may inherit: the AppHost supplies each of them itself,
# or none at all. Matched on the configuration key, so 'A__B' and 'A:B' are both caught.
$inheritedPrefixes = @(
    'ConnectionStrings:', 'Services:', 'CallerToken:', 'Places:', 'PlatformAdministrator:',
    'PilotHost:', 'SourceUsage:', 'SocialDiscovery:', 'PasswordPolicy:', 'Bff:', 'ReverseProxy:',
    'Lumini:', 'LuminiPilot:', 'PilotChecks:'
)

# Host settings the script sets itself for the AppHost, so an inherited value never applies.
$hostSettings = @(
    'DOTNET_ENVIRONMENT', 'ASPNETCORE_ENVIRONMENT', 'ASPNETCORE_URLS', 'ASPNETCORE_HTTP_PORTS',
    'ASPNETCORE_HTTPS_PORTS', 'DOTNET_URLS', 'ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL',
    'ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL', 'ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL',
    'ASPIRE_ALLOW_UNSECURED_TRANSPORT', 'DOTNET_DASHBOARD_OTLP_ENDPOINT_URL',
    'DOTNET_RESOURCE_SERVICE_ENDPOINT_URL'
)

# Runs a native command with its stderr discarded. Windows PowerShell turns redirected native stderr
# into a terminating error under 'Stop', so the preference is relaxed inside this function only.
function Invoke-Quietly([scriptblock] $command) {
    $ErrorActionPreference = 'Continue'
    & $command 2> $null
}

function Fail([int] $code, [string] $message) {
    Write-Host "start.ps1: $message" -ForegroundColor Red
    exit $code
}

function Require-Command([string] $name) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        Fail 1 "setup failure: '$name' is not on the PATH."
    }
}

function Get-FreeLoopbackPort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return ([System.Net.IPEndPoint] $listener.LocalEndpoint).Port }
    finally { $listener.Stop() }
}

function Get-Property($object, [string] $name) {
    if ($null -ne $object -and $object.PSObject.Properties.Name -contains $name) { return $object.$name }
    return $null
}

function Invoke-Step([string] $description, [scriptblock] $command) {
    Write-Host "start.ps1: $description"
    & $command
    if ($LASTEXITCODE -ne 0) {
        # The manifest exists by now, so what the step left behind goes the way of any other run.
        $code = $LASTEXITCODE
        & (Join-Path $PSScriptRoot 'cleanup.ps1') -RunId $runGuid
        if ($phased) {
            Write-PhasedReport "setup failure: $description exited with $code." | Out-Null
        }
        elseif ($checkRun) {
            Write-CheckReport $runDirectory $runGuid $null "setup failure: $description exited with $code." | Out-Null
        }
        Fail 1 "setup failure: $description exited with $code."
    }
}

# What cleanup.ps1 left outstanding for the run in $directory, by its cleanup.json; no result counts
# as outstanding.
function Get-CleanupOutstanding([string] $directory, [string] $id) {
    $outstanding = @('cleanup.ps1 recorded no result for this run.')
    $cleanupPath = Join-Path $directory 'cleanup.json'
    if (Test-Path -LiteralPath $cleanupPath) {
        try {
            $cleanup = [System.IO.File]::ReadAllText($cleanupPath) | ConvertFrom-Json
            if ((Get-Property $cleanup 'runId') -eq $id) {
                $outstanding = @(Get-Property $cleanup 'outstanding' | Where-Object { $null -ne $_ } | ForEach-Object { [string] $_ })
            }
        }
        catch {
            # An unreadable cleanup.json leaves the cleanup outstanding.
        }
    }
    return , $outstanding
}

# Writes a check run's ignored report.json (spec LG-036, R5) into $directory once its fixture is
# disposed and cleaned up: the runner's checks.json when it wrote one for run $id, this suite and
# $phase (none for a single-phase suite), what cleanup left outstanding, and Fail whenever a case, the
# setup, the AppHost or the cleanup did not succeed. The runner's file holds only safe case ids,
# booleans and counts; nothing here adds a credential, address or body. Returns the report.
function Write-CheckReport([string] $directory, [string] $id, [string] $phase, [string] $failure) {
    $report = $null
    $checksPath = Join-Path $directory 'checks.json'
    if (Test-Path -LiteralPath $checksPath) {
        try {
            $candidate = [System.IO.File]::ReadAllText($checksPath) | ConvertFrom-Json
            $candidatePhase = [string] (Get-Property $candidate 'phase')
            if ((Get-Property $candidate 'schemaVersion') -eq 1 -and (Get-Property $candidate 'runId') -eq $id `
                    -and (Get-Property $candidate 'suite') -ceq $CheckSuite -and $candidatePhase -ceq [string] $phase) {
                $report = $candidate
            }
        }
        catch {
            # An unreadable or foreign checks.json counts as none.
        }
    }
    if ($null -eq $report) {
        $report = [pscustomobject] [ordered] @{
            schemaVersion      = 1
            suite              = $CheckSuite
            runId              = $id
            commit             = $commit
            workingTreeDirty   = $dirty
            environment        = [ordered] @{ label = $environmentName; scenario = $Scenario; containerRuntime = $runtime }
            capturedAt         = [DateTime]::UtcNow.ToString('o')
            outcome            = 'Fail'
            cases              = @()
            cleanupOutstanding = @()
        }
        if (-not [string]::IsNullOrEmpty($phase)) {
            $report | Add-Member -NotePropertyName 'phase' -NotePropertyValue $phase
        }
        if ([string]::IsNullOrEmpty($failure)) {
            $failure = 'the check runner wrote no checks.json for this run.'
        }
    }

    $outstanding = Get-CleanupOutstanding $directory $id
    $report.cleanupOutstanding = $outstanding

    if ($outstanding.Count -gt 0 -and [string]::IsNullOrEmpty($failure)) {
        $failure = 'cleanup is outstanding.'
    }
    if (-not [string]::IsNullOrEmpty($failure)) {
        $report.outcome = 'Fail'
        $report | Add-Member -NotePropertyName 'reason' -NotePropertyValue $failure -Force
    }

    [System.IO.File]::WriteAllText((Join-Path $directory 'report.json'), ($report | ConvertTo-Json -Depth 8))
    return $report
}

# Writes the parent run's report.json of a multi-phase suite (spec LG-038, Contracts) from each
# phase's report: the cases in suite order, each Pass only when every phase declaring it passed, Fail
# when it failed in any, Not run otherwise; each phase's report under 'phases' with its evidence; and
# Fail whenever a phase, the setup or the parent's cleanup did not succeed. Returns whether it is Pass.
function Write-PhasedReport([string] $failure) {
    $phases = $suitePhases[$CheckSuite]
    $entries = New-Object System.Collections.Generic.List[object]
    foreach ($name in @($phases.Keys)) {
        $declared = @($phases[$name])
        $result = $phaseResults[$name]
        $childReport = if ($null -ne $result) { $result.Report } else { $null }

        if ($null -eq $childReport) {
            $reason = if ($null -ne $result -and $result.Reason) { $result.Reason } else { 'The phase did not start.' }
            $entries.Add([pscustomobject] [ordered] @{
                name    = $name
                runId   = $childIds[$name]
                outcome = 'Not run'
                reason  = $reason
                cases   = @($declared | ForEach-Object {
                    [pscustomobject] [ordered] @{ id = $_; outcome = 'Not run'; evidence = [ordered] @{}; reason = $reason }
                })
            })
            continue
        }

        # A phase must report exactly the cases it declares, in order; anything else fails the phase.
        $listed = @(@(Get-Property $childReport 'cases') | Where-Object { $null -ne $_ } | ForEach-Object { [string] (Get-Property $_ 'id') })
        if (($listed -join "`n") -cne ($declared -join "`n")) {
            $childReport.outcome = 'Fail'
            $childReport | Add-Member -NotePropertyName 'reason' -NotePropertyValue 'the phase report does not list the cases the phase declares.' -Force
        }
        $entries.Add([pscustomobject] [ordered] @{
            name               = $name
            runId              = $childIds[$name]
            outcome            = [string] $childReport.outcome
            reason             = [string] (Get-Property $childReport 'reason')
            cases              = @(Get-Property $childReport 'cases')
            cleanupOutstanding = @(Get-Property $childReport 'cleanupOutstanding')
        })
    }

    $cases = New-Object System.Collections.Generic.List[object]
    $suiteCases = @($phases.Values | ForEach-Object { $_ }) | Select-Object -Unique
    foreach ($case in $suiteCases) {
        $declaring = @($entries | Where-Object { @($phases[$_.name]) -ccontains $case })
        $outcomes = @($declaring | ForEach-Object {
            $phaseCase = @($_.cases | Where-Object { $null -ne $_ -and [string] (Get-Property $_ 'id') -ceq $case }) | Select-Object -First 1
            if ($null -ne $phaseCase) { [string] (Get-Property $phaseCase 'outcome') } else { 'Not run' }
        })
        $names = ($declaring | ForEach-Object { $_.name }) -join ', '
        if ($outcomes -ccontains 'Fail') {
            $cases.Add([ordered] @{ id = $case; outcome = 'Fail'; evidence = [ordered] @{}; reason = "Failed in phase $names; see phases." })
        }
        elseif (@($declaring | Where-Object { $_.outcome -cne 'Pass' }).Count -eq 0) {
            $cases.Add([ordered] @{ id = $case; outcome = 'Pass'; evidence = [ordered] @{}; reason = '' })
        }
        else {
            $cases.Add([ordered] @{ id = $case; outcome = 'Not run'; evidence = [ordered] @{}; reason = "Not passed in phase $names; see phases." })
        }
    }

    $outstanding = Get-CleanupOutstanding $runDirectory $runGuid
    if ([string]::IsNullOrEmpty($failure)) {
        $failed = @($entries | Where-Object { $_.outcome -cne 'Pass' } | Select-Object -First 1)
        if ($failed.Count -gt 0) {
            $failure = "phase $($failed[0].name) did not pass."
        }
        elseif ($outstanding.Count -gt 0) {
            $failure = 'cleanup is outstanding.'
        }
    }

    $report = [ordered] @{
        schemaVersion      = 1
        suite              = $CheckSuite
        runId              = $runGuid
        commit             = $commit
        workingTreeDirty   = $dirty
        environment        = [ordered] @{ label = $environmentName; scenario = $Scenario; containerRuntime = $runtime }
        capturedAt         = [DateTime]::UtcNow.ToString('o')
        outcome            = $(if ([string]::IsNullOrEmpty($failure) -and @($cases | Where-Object { $_.outcome -cne 'Pass' }).Count -eq 0) { 'Pass' } else { 'Fail' })
        cases              = $cases.ToArray()
        cleanupOutstanding = $outstanding
        phases             = $entries.ToArray()
    }
    if (-not [string]::IsNullOrEmpty($failure)) {
        $report['reason'] = $failure
    }

    [System.IO.File]::WriteAllText((Join-Path $runDirectory 'report.json'), ($report | ConvertTo-Json -Depth 10))
    return ($report.outcome -ceq 'Pass')
}

# Writes the manifest of run $id into $directory: identity, owned resources and paths; never a
# credential. A parent run of a multi-phase suite owns no container; $extra adds its phases, or a
# child run's parent and phase.
function Write-Manifest([string] $directory, [string] $id, [bool] $ownsContainers, [string[]] $removable, $extra) {
    $manifest = [ordered] @{
        runId            = $id
        scenario         = $Scenario
        checkSuite       = $(if ($checkRun) { $CheckSuite } else { $null })
        environment      = $environmentName
        createdAt        = [DateTime]::UtcNow.ToString('o')
        commit           = $commit
        workingTreeDirty = $dirty
        containerRuntime = $runtime
        labels           = [ordered] @{ run = $runLabel; resource = $resourceLabel }
        containers       = @($(if ($ownsContainers) { $containerResources } else { @() }) | ForEach-Object {
            [ordered] @{ resource = $_; name = "lumini-pilot-$id-$_" }
        })
        paths            = [ordered] @{
            runDirectory = "test/LeadGen/pilot/runs/$id"
            removable    = $removable
        }
        sanitized        = @($removed | Sort-Object)
    }
    if ($null -ne $extra) {
        foreach ($entry in $extra.GetEnumerator()) { $manifest[$entry.Key] = $entry.Value }
    }
    [System.IO.File]::WriteAllText((Join-Path $directory 'manifest.json'), ($manifest | ConvertTo-Json -Depth 6))
}

# Runs the built AppHost in the foreground for run $id in $directory, of $phase when it is a child
# run, waits until it has disposed its resources, then runs cleanup.ps1 for that run. Returns the
# AppHost's and the cleanup's exit codes.
function Invoke-AppHost([string] $id, [string] $directory, [string] $phase) {
    $dashboard = Get-FreeLoopbackPort
    $otlp = Get-FreeLoopbackPort
    $resourceService = Get-FreeLoopbackPort

    $settings = [ordered] @{
        DOTNET_ENVIRONMENT                    = $environmentName
        ASPNETCORE_ENVIRONMENT                = $environmentName
        ASPNETCORE_URLS                       = "http://127.0.0.1:$dashboard"
        ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL    = "http://127.0.0.1:$otlp"
        ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL  = "http://127.0.0.1:$resourceService"
        ASPIRE_ALLOW_UNSECURED_TRANSPORT      = 'true'
        LuminiPilot__RunId                    = $id
        LuminiPilot__Scenario                 = $Scenario
        LuminiPilot__RunDirectory             = $directory
        LuminiPilot__CheckSuite               = $(if ($checkRun) { $CheckSuite } else { $null })
        LuminiPilot__Phase                    = $(if ([string]::IsNullOrEmpty($phase)) { $null } else { $phase })
    }
    foreach ($entry in $settings.GetEnumerator()) {
        [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process')
    }

    $ofPhase = if ([string]::IsNullOrEmpty($phase)) { '' } else { ", phase $phase" }
    Write-Host "start.ps1: run $id ($Scenario$ofPhase) starting; dashboard on http://127.0.0.1:$dashboard. Stop it with Ctrl+C."

    $startInfo = New-Object System.Diagnostics.ProcessStartInfo
    $startInfo.FileName = (Get-Command 'dotnet').Source
    $startInfo.Arguments = "run --project `"$appHost`" --no-build --no-launch-profile"
    $startInfo.WorkingDirectory = $repositoryRoot
    $startInfo.UseShellExecute = $false

    $exitCode = 1
    $process = $null
    try {
        $process = [System.Diagnostics.Process]::Start($startInfo)
        $process.WaitForExit()
        $exitCode = $process.ExitCode
    }
    finally {
        # Ctrl+C reaches the AppHost too; wait until it has disposed its resources before cleaning up.
        if ($null -ne $process) {
            $process.WaitForExit()
            $exitCode = $process.ExitCode
        }

        Write-Host "start.ps1: the AppHost exited with $exitCode; cleaning up run $id."
        & (Join-Path $PSScriptRoot 'cleanup.ps1') -RunId $id
        $cleanupCode = $LASTEXITCODE
    }

    return [pscustomobject] @{ ExitCode = $exitCode; CleanupCode = $cleanupCode }
}

# --- The run: a unique GUID and a directory of its own, under the ignored runs directory. ---

$parsed = [guid]::Empty
if (-not [guid]::TryParseExact($RunId, 'D', [ref] $parsed) -or $parsed -eq [guid]::Empty) {
    Fail 2 "-RunId must be a non-empty GUID such as $([guid]::NewGuid().ToString('D'))."
}
$checkRun = $PSBoundParameters.ContainsKey('CheckSuite')
if ($checkRun) {
    # Ordinal and exact, as the runner selects it: an unknown suite never starts a resource.
    if ($CheckSuite -cnotin @($checkSuites.Keys)) {
        Fail 2 "-CheckSuite must be one of: $((@($checkSuites.Keys) | Sort-Object) -join ', ')."
    }
    $suiteScenario = $checkSuites[$CheckSuite]
    if ([string]::IsNullOrEmpty($Scenario)) {
        $Scenario = $suiteScenario
    }
    elseif ($Scenario -cne $suiteScenario) {
        Fail 2 "-CheckSuite $CheckSuite runs in scenario '$suiteScenario'; leave -Scenario out or pass that."
    }
}
$phased = $checkRun -and $suitePhases.ContainsKey($CheckSuite)
if ($Scenario -cnotin @('baseline', 'synthetic-enabled')) {
    Fail 2 "-Scenario must be 'baseline' or 'synthetic-enabled'."
}

$runGuid = $parsed.ToString('D')

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$runsRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'runs'))
$runDirectory = [System.IO.Path]::GetFullPath((Join-Path $runsRoot $runGuid))
$relativeRunDirectory = "test/LeadGen/pilot/runs/$runGuid"
if (-not $runDirectory.StartsWith($runsRoot + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    Fail 2 "the run directory $runDirectory is not under $runsRoot."
}
if (Test-Path -LiteralPath $runDirectory) {
    Fail 2 "run $runGuid already exists at $relativeRunDirectory; every run needs a new RunId."
}

# --- Prerequisites: a missing one is a setup failure, never a run with less. ---

Require-Command 'dotnet'
Require-Command 'node'
Require-Command 'npm'
Require-Command 'git'

# The runtime Aspire uses: its own setting when there is one, Docker otherwise.
$runtime = @($env:ASPIRE_CONTAINER_RUNTIME, $env:DOTNET_ASPIRE_CONTAINER_RUNTIME, 'docker') |
    Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1
Require-Command $runtime
Invoke-Quietly { & $runtime info } | Out-Null
if ($LASTEXITCODE -ne 0) {
    Fail 1 "setup failure: the container runtime '$runtime' is not running."
}

# --- Sanitize what the AppHost and its children would inherit. ---

$removed = New-Object System.Collections.Generic.List[string]
foreach ($name in @([Environment]::GetEnvironmentVariables('Process').Keys)) {
    $key = ([string] $name).Replace('__', ':')
    $inherited = @($inheritedPrefixes | Where-Object { $key.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
    $hostSetting = $hostSettings -contains ([string] $name)
    if ($inherited -or $hostSetting) {
        [Environment]::SetEnvironmentVariable([string] $name, $null, 'Process')
        $removed.Add([string] $name)
    }
}

# --- The manifest: identity, owned resources and paths of the run; never a credential. ---

New-Item -ItemType Directory -Path $runDirectory | Out-Null

$commit = (& git -C $repositoryRoot rev-parse HEAD).Trim()
$dirty = [bool] (& git -C $repositoryRoot status --porcelain --untracked-files=no)

# A multi-phase suite's run is the parent of one child run per phase (spec LG-038): each child's RunId
# is recorded here before its directory or containers exist, and the parent owns no container.
$childIds = [ordered] @{}
$phaseResults = @{}
if ($phased) {
    foreach ($name in @($suitePhases[$CheckSuite].Keys)) {
        $childIds[$name] = [guid]::NewGuid().ToString('D')
    }
    Write-Manifest $runDirectory $runGuid $false $parentRemovablePaths ([ordered] @{
        phases = @($childIds.GetEnumerator() | ForEach-Object { [ordered] @{ name = $_.Key; runId = $_.Value } })
    })
}
else {
    Write-Manifest $runDirectory $runGuid $true $removablePaths $null
}

# --- Build: the real BFFs published into the run, the test AppHost built. ---

$publish = Join-Path $runDirectory 'publish'
$platformBff = Join-Path $repositoryRoot 'src/Platform/Kmg.Lumini.Platform.Bff/Kmg.Lumini.Platform.Bff.csproj'
$leadGenBff = Join-Path $repositoryRoot 'src/LeadGen/Kmg.Lumini.LeadGen.Bff/Kmg.Lumini.LeadGen.Bff.csproj'
$appHost = Join-Path $PSScriptRoot 'Kmg.Lumini.LeadGen.Pilot.AppHost/Kmg.Lumini.LeadGen.Pilot.AppHost.csproj'

Invoke-Step 'publishing the Platform BFF' { dotnet publish $platformBff -c Release -o (Join-Path $publish 'platformbff') -nologo -v q }
Invoke-Step 'publishing the LeadGen BFF' { dotnet publish $leadGenBff -c Release -o (Join-Path $publish 'leadgenbff') -nologo -v q }
if ($checkRun) {
    $checks = Join-Path $PSScriptRoot 'Kmg.Lumini.LeadGen.Pilot.Checks/Kmg.Lumini.LeadGen.Pilot.Checks.csproj'
    Invoke-Step 'publishing the pilot checks' { dotnet publish $checks -c Release -o (Join-Path $publish 'pilotchecks') -nologo -v q }
}
Invoke-Step 'building the pilot AppHost' { dotnet build $appHost -nologo -v q }

# --- Run: the AppHost in the foreground, its dashboard on loopback only. ---

if (-not $phased) {
    $outcome = @(Invoke-AppHost $runGuid $runDirectory $null)[-1]
    $exitCode = $outcome.ExitCode
    $cleanupCode = $outcome.CleanupCode

    $checksPassed = $false
    if ($checkRun) {
        $failure = if ($exitCode -ne 0) { "the AppHost exited with $exitCode." } else { '' }
        $checksPassed = (@(Write-CheckReport $runDirectory $runGuid $null $failure)[-1]).outcome -ceq 'Pass'
        Write-Host "start.ps1: check suite $CheckSuite report in $($relativeRunDirectory)/report.json."
    }

    if ($exitCode -ne 0) {
        Fail 1 "the run did not start or its fixture failed (AppHost exit $exitCode); cleanup exited with $cleanupCode."
    }
    if ($cleanupCode -ne 0) {
        Fail 1 "cleanup of run $runGuid is incomplete; see $($relativeRunDirectory)/cleanup.json."
    }
    if ($checkRun -and -not $checksPassed) {
        Fail 1 "check suite $CheckSuite did not pass; see $($relativeRunDirectory)/report.json."
    }
    exit 0
}

# A multi-phase suite: one child run per phase, in order, until one fails (spec LG-038, Contracts).
$stopReason = ''
$cleanupCode = 1
try {
    foreach ($name in @($suitePhases[$CheckSuite].Keys)) {
        $childId = $childIds[$name]
        if ($stopReason) {
            $phaseResults[$name] = @{ Report = $null; Reason = "Not run: $stopReason" }
            continue
        }

        # The child's directory, manifest and copy of the published output, before any of its containers.
        $childDirectory = [System.IO.Path]::GetFullPath((Join-Path $runsRoot $childId))
        try {
            New-Item -ItemType Directory -Path $childDirectory | Out-Null
            Write-Manifest $childDirectory $childId $true $removablePaths ([ordered] @{ parentRunId = $runGuid; phase = $name })
            Copy-Item -LiteralPath $publish -Destination (Join-Path $childDirectory 'publish') -Recurse
        }
        catch {
            $phaseResults[$name] = @{ Report = $null; Reason = "Setup failure: the phase's run could not be prepared ($($_.Exception.GetType().Name))." }
            $stopReason = "phase $name could not be prepared."
            continue
        }

        $outcome = @(Invoke-AppHost $childId $childDirectory $name)[-1]
        $failure = if ($outcome.ExitCode -ne 0) { "the AppHost exited with $($outcome.ExitCode)." } else { '' }
        $phaseResults[$name] = @{ Report = @(Write-CheckReport $childDirectory $childId $name $failure)[-1]; Reason = '' }
        if ($outcome.ExitCode -ne 0) {
            $stopReason = "phase $name did not pass (AppHost exit $($outcome.ExitCode))."
        }
        elseif ($outcome.CleanupCode -ne 0) {
            $stopReason = "cleanup of phase $name is outstanding."
        }
    }
}
finally {
    # Every child the manifest records, and the parent's published output.
    Write-Host "start.ps1: cleaning up run $runGuid and its phases."
    & (Join-Path $PSScriptRoot 'cleanup.ps1') -RunId $runGuid
    $cleanupCode = $LASTEXITCODE
}

$checksPassed = Write-PhasedReport ''
Write-Host "start.ps1: check suite $CheckSuite report in $($relativeRunDirectory)/report.json."

if ($stopReason) {
    Fail 1 "the suite stopped: $stopReason Later phases were not run; see $($relativeRunDirectory)/report.json."
}
if ($cleanupCode -ne 0) {
    Fail 1 "cleanup of run $runGuid is incomplete; see $($relativeRunDirectory)/cleanup.json."
}
if (-not $checksPassed) {
    Fail 1 "check suite $CheckSuite did not pass; see $($relativeRunDirectory)/report.json."
}
exit 0
