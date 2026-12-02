# 031 - Zone-scoped tests

- **Status:** Implemented
- **Tier:** 2
- **Services:** none (repository tooling: RepoLint, pipelines, Terraform `project` root, `/implement` scripts)
- **Architecture docs:** docs/Architecture/07-CICD-Pipelines.md, docs/Architecture/08-Testing-Strategy.md

## Problem

The test projects a zone's pipelines run are written out by hand in 15 YAML lists: the
`testPaths` of every `pipelines/<svc>-ci.yml` (and `pipelines/repo-lint.yml`), the same list
again in every CD `pipelines/<svc>.yml`, and a third copy as `path_filters` in `local.services`
of `terraform/azure-devops/project/main.tf`. `pipelines/steps/dotnet-test.yml` runs every
`*.UnitTests.csproj`/`*.IntegrationTests.csproj` under them.

1. A PR gate always runs the shared tests (`test/BuildingBlocks`, `test/Host`, and for LeadGen
   `test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests`) even when the PR changed only
   its own zone. A LeadGen-only PR runs 8 projects it cannot affect.
2. There is no local command for one zone's tests. `CLAUDE.md` *Commands* gives only
   `dotnet test Lumini.slnx`, which builds and tests every zone, Quant and Platform included.
3. `/implement`'s wave gate, `.claude/scripts/wave-gates.sh`, runs `dotnet test Lumini.slnx`
   after every wave (`.claude/commands/implement.md`, wave gates). The implementer runs only its
   zones' tests (`.claude/agents/implementer.md` step 5), but by a folder rule of its own that
   misses dependants: a change in `src/Access/Kmg.Lumini.Access.Sdk/` does not select LeadGen.
4. No path filter covers `pipelines/steps/dotnet-test.yml` or `dotnet-ci.yml`, so a change to
   the step every gate runs is gated by RepoLint only.
5. Stale docs: the LeadGen row of `pipelines/README.md` lacks `Access.Sdk` and
   `LeadGenSearch.Sdk`; `docs/Architecture/08-Testing-Strategy.md` *Layout* says the LeadGen
   Web client has no test project, but `Kmg.Lumini.LeadGen.Web.UnitTests` exists, and its test
   tree (*Naming and the test tree*) lacks `LeadGenSearch.Api.UnitTests` and
   `LeadGenSearch.Sdk.UnitTests`; the header of `pipelines/steps/dotnet-test.yml` names only
   `platform.yml` and `access.yml` as users.

## Outcome

- One file, `pipelines/test-zones.json`, says which test projects belong to each zone and which
  shared code each zone depends on. Every pipeline, the Terraform branch policies, the local
  command and the wave gate read it; no `testPaths` list remains in YAML.
- A PR touching only `src/LeadGen/` runs `LeadGen CI` with `test/LeadGen` only and logs why.
- `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests LeadGen --run` runs exactly
  the projects LeadGen's CD runs; `-- tests --changed-from origin/main --run` runs those of the
  zones a branch touched. Both work the same from PowerShell and Git Bash.
- A wave of `/implement` runs the tests of the zones it touched; the full solution runs once,
  before the final review.

## Out of scope

- Which tests a zone owns. Each zone keeps today's set exactly (e.g. Customer does not gain
  `Access.Sdk.Gate.UnitTests`); changing a set is a later spec.
- The CD `trigger.paths` stay hand-kept: they also list deploy files, and a drift there delays a
  deploy rather than opening an unguarded merge (decided by tech-lead).
- Running a shared test group once instead of in every gate that lists it, caching, more
  parallel jobs (`pipelines/README.md`, caveat).
- `ui-check`, `perf` and other non-project test folders: not test projects, not selected.
- The whole-solution build in the implementer and the wave gate stays.

## Contracts

No `*.Sdk` surface changes. The contracts here are a data file and a CLI.

### The zone map: `pipelines/test-zones.json`

```json
{
  "alwaysFull": ["pipelines/test-zones.json", "pipelines/steps/dotnet-ci.yml",
                 "pipelines/steps/dotnet-test.yml", "test/Directory.Build.props",
                 "tools/Kmg.Lumini.Tools.RepoLint/TestZones.cs",
                 "tools/Kmg.Lumini.Tools.RepoLint/TestZonesCommand.cs",
                 "tools/Kmg.Lumini.Tools.RepoLint/Kmg.Lumini.Tools.RepoLint.csproj"],
  "shared": {
    "BuildingBlocks":   { "sources": ["src/BuildingBlocks/"], "tests": ["test/BuildingBlocks/"] },
    "ServiceDefaults":  { "sources": ["src/Host/Kmg.Lumini.ServiceDefaults/"], "tests": ["test/Host/"] },
    "LeadGenSearchSdk": { "sources": ["src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/"],
                          "tests": ["test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/"] }
  },
  "zones": {
    "LeadGen": { "sources": ["src/LeadGen/", "src/Access/Kmg.Lumini.Access.Sdk/"],
                 "tests": ["test/LeadGen/"],
                 "shared": ["BuildingBlocks", "ServiceDefaults", "LeadGenSearchSdk"] }
  }
}
```

M1. `zones` holds Platform, Access, Customer, Notifications, Quant, LeadGen, LeadGenSearch and
    Tools. A zone's `sources` are exactly today's `src/` path filters of its `local.services`
    entry minus the shared groups it lists; its `tests` and `shared` give exactly today's
    `testPaths`. LeadGenSearch lists `BuildingBlocks` and `ServiceDefaults` only: its own
    `src/LeadGenSearch/` and `test/LeadGenSearch/` already cover its SDK. Tools is
    `{ "sources": ["tools/"], "tests": ["test/Tools/"], "shared": [] }`.
M2. A path is repo-root-relative with `/` separators. A directory path ends in `/`; a path
    without it is one file. A file matches a path by ordinal prefix (directory) or equality
    (file), so `src/LeadGen/` does not match `src/LeadGenSearch/`.
M3. Zone names are matched case-insensitively. A Terraform `local.services` key is the zone
    name lower-cased.

### The `tests` command

```
dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests <Zone> [--pr] [--run [--no-build]]
dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests --changed-from <ref> [--run [--no-build]]
```

Its I/O lives in a new `tools/Kmg.Lumini.Tools.RepoLint/TestZonesCommand.cs`; `Program.cs` only
dispatches to it.

C1. Output: one test `.csproj` path per line on stdout, sorted, no duplicates - every
    `*.UnitTests.csproj` or `*.IntegrationTests.csproj` under a selected test path among the
    files `RepoFiles` lists (`git ls-files --cached --others --exclude-standard`), so a new,
    uncommitted test project is found. One line on stderr starting `selection:` names the
    zone(s), the groups and why. Nothing else goes to stdout.
C2. `tests <Zone>` without `--pr` selects the zone's **full set**: its `tests` plus the `tests`
    of every shared group it lists.
C3. `tests <Zone> --pr` reads the changed files as
    `git diff --name-only --no-renames -z HEAD^1 HEAD` when `HEAD` has two parents (the
    build-validation merge commit) and applies rule S1. `--no-renames` lists both sides of a
    move.
C4. `tests --changed-from <ref>` reads the union of `git diff --name-only --no-renames -z
    <ref>...HEAD`, `git diff --name-only --no-renames -z HEAD` (uncommitted) and
    `git ls-files -z --others --exclude-standard` (untracked), and applies rule S3.
C5. `--run` runs `dotnet test <project> --no-restore` (and `--no-build` when given) for each
    selected project in order, its stdout and stderr inherited unchanged, all of them even after
    a failure, and exits 1 if any failed. Zero selected projects prints `tests: none selected`
    on stdout and exits 0.
C6. An unknown zone, a missing argument or a map that does not parse exits 2 with one message
    on stderr. A gate must fail, not guess, when it cannot read the map.

## Domain

No aggregate, no migration. The selection rules are pure functions in a new
`tools/Kmg.Lumini.Tools.RepoLint/TestZones.cs`; the changed-file list reaches them as a value,
or as "unavailable" when it could not be read:

S1. **PR selection** for one zone (`--pr`): the zone's own `tests` always; a shared group it
    lists when a changed file is under that group's `sources` or `tests`.
S2. **PR fail-safe**: S1 returns the full set (C2), with the reason on stderr, when the changes
    are unavailable (no `--pr`, `HEAD` not a two-parent commit, a git command failed), the list
    is empty, or any changed file matches `alwaysFull`. A failure costs time, never coverage.
S3. **Touched zones** for `--changed-from`: a zone is touched when a changed file is under its
    `sources` or `tests`, or under the `sources` or `tests` of a shared group it lists. The
    result is the union, over touched zones, of S1 for that zone; a file matching `alwaysFull`
    makes it the union of every zone's full set. A file no zone covers (`docs/`,
    `src/Host/Kmg.Lumini.AppHost/`) selects nothing; an empty change list selects nothing.
S3a. **Changed-from fail-safe**: changes unavailable (a git command failed, e.g. an unknown
    ref) select the union of every zone's full set, with the reason on stderr.
S4. **Rule `zone-map`**, a new RepoLint `check` rule added to `Rules.All`. Violations: a
    `*.UnitTests.csproj`/`*.IntegrationTests.csproj` under `test/` no zone or shared `tests`
    path covers; a mapped path that does not exist in the repository files; a zone naming an
    unknown shared group; a directory path that exists but lacks its trailing `/`. RepoLint CI
    runs it on the committed map on every PR.

### Pipelines

P1. `steps/dotnet-ci.yml` starts with `- checkout: self` and `fetchDepth: 2`, so `HEAD^1`
    exists on the merge commit whatever the definition's shallow-fetch setting.
P2. `steps/dotnet-ci.yml` and `steps/dotnet-test.yml` replace the parameter `testPaths` with
    `zone: string`. `dotnet-test.yml` first builds the tool in its own step
    (`dotnet build tools/Kmg.Lumini.Tools.RepoLint/Kmg.Lumini.Tools.RepoLint.csproj -c Release`),
    then writes the list with `dotnet run --project ... -c Release --no-build -- tests <zone>
    [--pr] > "$(Agent.TempDirectory)/test-projects.txt" || exit 1` and reads it with `mapfile`.
    `--pr` is added at run time when `$(Build.Reason)` is `PullRequest`. The per-project
    `dotnet test` loop, trx, coverage and the publish tasks stay as they are.
P3. Every `<svc>-ci.yml` passes its zone; `repo-lint.yml` passes `Tools`. Every CD
    `<svc>.yml` passes its zone and so runs the full set (C2) on the commit it ships, a superset
    of any PR selection that catches a break between two PRs each passing a narrower selection.
P4. `path_filters` in `local.services` is derived from the map, not written out. `main.tf` reads
    `{ for k, v in jsondecode(file("${path.module}/../../../pipelines/test-zones.json")).zones :
    lower(k) => v }` and indexes it by the service key with no default, so a service without a
    zone fails the plan. Per zone, `distinct()` of `"/" + path + "*"` for each directory and
    `"/" + path` for each file, over the zone's `sources` and `tests`, the `sources` and `tests`
    of the shared groups it lists, and `alwaysFull`. The result equals today's filters plus the
    `alwaysFull` entries, which makes S2's fail-safe reachable (Problem 4).
P5. `pipelines/test-zones.json` is added to `var.terraform_path_filters` (a map change plans the
    `project` root in `Terraform CI`) and to `trigger.paths.include` of
    `pipelines/azure-devops.yml` (a merged map change applies the branch policies).
P6. The comments that described `testPaths` (each `-ci.yml`, CD test step, both step templates,
    the `main.tf` registry header "Keep in sync", the `terraform_path_filters` description) say
    the map is the source and the CD runs the full set.

### Local command and `/implement`

L1. `CLAUDE.md` *Commands* adds the per-zone test command (C2 with `--run`) and the
    changed-zones command (C4 with `--run`) beside the whole-solution one.
L2. `.claude/scripts/wave-gates.sh` takes `[--base <sha>] [log file]`. With `--base` its test
    step is `tests --changed-from <sha> --run --no-build` after the whole-solution build; without
    it, `dotnet test Lumini.slnx` as today. When the output holds `tests: none selected` the
    script prints that line instead of the awk summary; otherwise the summary format stays.
L3. `.claude/commands/implement.md` records each wave's base sha (the head the wave starts from)
    and passes it as `--base`. `.claude/process/implement-finish.md` *Review* gains, before
    Round 1, a call of `wave-gates.sh` without `--base`: the one whole-solution test run of a spec.
L4. `.claude/agents/implementer.md` step 5 replaces its folder rule with
    `tests --changed-from <task base> --run --no-build`.
L5. The doc fixes of Problem 5.

## Acceptance

```
Kmg.Lumini.Tools.RepoLint.UnitTests (TestZonesTests)
- Parse_ValidMap_ReadsZonesSharedGroupsAndAlwaysFull
- Parse_MalformedJson_ReportsError
- Select_UnknownZone_ReportsError
- Select_ZoneNameDifferentCase_MatchesZone
- Select_NotPullRequest_ReturnsFullZoneSet
- Select_ChangedFilesUnavailable_ReturnsFullZoneSet
- Select_NoChangedFiles_ReturnsFullZoneSet
- Select_ChangeOnlyInOwnZone_ReturnsOwnTestsOnly
- Select_ChangeInSharedSources_AddsThatSharedGroupOnly
- Select_ChangeInSharedTests_AddsThatSharedGroup
- Select_ChangeInSharedGroupZoneDoesNotList_ReturnsOwnTestsOnly
- Select_ChangeInOtherZoneOnly_ReturnsOwnTestsOnly
- Select_AlwaysFullFileChanged_ReturnsFullZoneSet
- Select_PrefixOfLongerFolder_DoesNotMatch
- Select_FilePathEntry_MatchesExactFileOnly
- Select_Result_ReportsReason
- Touched_ChangeInZoneSources_SelectsThatZone
- Touched_UntrackedFileInZone_SelectsThatZone
- Touched_ChangeInSdkListedByOtherZones_SelectsEveryDependantZone
- Touched_ChangeInBuildingBlocks_SelectsEveryZoneWithBuildingBlocksTests
- Touched_AlwaysFullFileChanged_SelectsEveryZoneFullSet
- Touched_DocsOnlyChange_SelectsNothing
- Touched_NoChangedFiles_SelectsNothing
- Touched_ChangedFilesUnavailable_SelectsEveryZoneFullSet
- Touched_TwoZones_ReturnsUnionWithoutDuplicates
- Projects_TestPaths_ReturnsUnitAndIntegrationProjectsSorted
- Projects_NonProjectFolder_IsIgnored
- CheckZoneMap_EveryTestProjectCovered_ReportsNothing
- CheckZoneMap_UnmappedTestProject_ReportsViolation
- CheckZoneMap_MissingPath_ReportsViolation
- CheckZoneMap_UnknownSharedGroup_ReportsViolation
- CheckZoneMap_DirectoryWithoutTrailingSlash_ReportsViolation
```

`Touched_UntrackedFileInZone_SelectsThatZone` passes an untracked path in the change list C4
builds. The committed map is checked by `zone-map` in RepoLint CI, not by a unit test.

Not unit-testable, verified by hand on the PR and recorded in `Review`:

- V1 (C3, P1, P2): `LeadGen CI` on a PR touching only `src/LeadGen/` logs a `selection:` line
  with own tests only and runs no BuildingBlocks project; a PR also touching
  `src/BuildingBlocks/` adds BuildingBlocks.
- V2 (P4, P5): `Terraform CI`'s plan shows, per build-validation policy, `filename_patterns`
  equal as a set to today's plus the `alwaysFull` paths, nothing removed.
- V3 (P3): one CD run logs the full set.
- V4 (L2): `wave-gates.sh --base <sha>` on a docs-only range prints `tests: none selected`;
  without `--base` it runs `Lumini.slnx`.
- V5: the added cost of building the tool in each CI job, measured and recorded.
- V6 (M1): for each zone, `tests <Zone>` lists the same projects as today's discovery over its
  old `testPaths`.
- V7 (C5, C6): `--run` with one failing project runs the rest and exits 1; a missing argument
  and an unknown zone exit 2.

## Architecture docs at merge

- `07-CICD-Pipelines.md` *Path-scoped triggers* and *Merge gating*: the map as the one source,
  the PR selection rule and fail-safe, the CD full set, `path_filters` derived from the map,
  `azure-devops.yml` triggered by the map, the `zone-map` rule in the RepoLint rule list.
- `08-Testing-Strategy.md` *CI integration*: zone and PR selection, the local commands; *Layout*
  and the test tree: the fixes of Problem 5.
- `pipelines/README.md`: the gate table's LeadGen row and the per-zone selection.

## Plan

Inside out: the map and the selector first, then its three consumers, which touch disjoint
files and run in parallel.

1. **Selector** - `pipelines/test-zones.json` (M1, every zone), `TestZones.cs` (Parse, Select,
   Touched, Projects, CheckZoneMap: S1-S4), `TestZonesCommand.cs` (git and process I/O: C1-C6),
   `Program.cs` dispatch, usage text and the `zone-map` case, `Rules.ZoneMap` in `Rules.All`,
   the csproj comment, `TestZonesTests`. Nothing reads the map yet, so the gates are unchanged.
2. **Pipelines** - P1-P3 and the YAML comments of P6: both step templates, the 7 `-ci.yml`,
   `repo-lint.yml`, the 7 CD `<svc>.yml`; `pipelines/README.md` (gate table, LeadGen row,
   selection). No deploy order: CI and CD read the map from the commit they build.
3. **Terraform** - P4, P5 and the Terraform comments of P6: `main.tf` derivation,
   `variables.tf` filter and description, `pipelines/azure-devops.yml` trigger. Applies the
   branch policies after merge (`Azure DevOps` pipeline); the plan on the PR is V2.
4. **Local and `/implement`** - L1-L5: `CLAUDE.md` *Commands*, `wave-gates.sh`,
   `implement.md`, `implement-finish.md`, `implementer.md`, the stale `08-Testing-Strategy.md`
   facts of Problem 5.

No migration, no SDK contract change. Verification V1-V7 belongs to the review round.

## Tasks

Wave 1: 1 - Wave 2: 2, 3, 4

- [x] 1. Zone map, `TestZones`/`TestZonesCommand`, the `tests` command and the `zone-map` rule,
  registered in `Lumini.slnx` (`pipelines/test-zones.json` under `/pipelines/`); ships every
  test in `Acceptance` (`TestZonesTests`) - Depends on: none
- [x] 2. Pipelines read the map: `zone` replaces `testPaths` in both step templates, checkout
  `fetchDepth: 2`, tool built then `--no-build` selection with run-time `--pr`, every `-ci.yml`,
  `repo-lint.yml` and CD `<svc>.yml`, comments and `pipelines/README.md`; LG-006
  `BuildConfigurationTests` re-based on the map (Open question 9) - Depends on: 1
- [x] 3. Terraform `path_filters` derived from the map, the map in `terraform_path_filters` and
  in `azure-devops.yml`'s trigger, comments - Depends on: 1
- [x] 4. `wave-gates.sh --base`, wave base and full run in `implement.md`/`implement-finish.md`,
  implementer step 5, `CLAUDE.md` *Commands*, `08-Testing-Strategy.md` stale facts
  - Depends on: 1

## Review

Not reviewed: review=none (owner's default); the range changes nothing under `src/`.

Gates: wave 1 and wave 2 green (build, 31 projects / 10 376 tests, RepoLint 8 rules). Wave 2's
`wave-gates.sh --base` selected every zone's full set (the step templates are `alwaysFull`),
the same 31 projects as `Lumini.slnx`, on the head the PR carries; it stands as the
whole-solution run. A first wave 2 run was killed for low memory and its orphaned build nodes
locked `obj/`; `dotnet build-server shutdown`, then the green run.

V1-V3 and V5 are checked on the PR's own runs; V4 was run by task 4 (docs-only range prints
`tests: none selected`); V6 by task 1 (`tests LeadGen` lists today's 10 projects) and V7 by
task 1 (exit codes). Task 3 evaluated `local.path_filters` with `terraform console`: every
service equals its old filters as a set plus the 7 `alwaysFull` entries.

## Open questions

1. Map and selection: `pipelines/test-zones.json` read by a RepoLint `tests` command - decided by tech-lead.
2. PR changes: `git diff HEAD^1 HEAD` on the merge commit, `fetchDepth: 2`, full set otherwise - decided by tech-lead.
3. CD: the zone's full set on the shipped commit - decided by tech-lead.
4. Wave gate: `--changed-from` over the map, one full run before the final review - decided by tech-lead.
5. Drift: the `zone-map` rule (decided by tech-lead); `path_filters` derived from the map (default proposed by tech-lead).
6. `alwaysFull` covers the selector's files only (`TestZones.cs`, `TestZonesCommand.cs`, the csproj) - decided by tech-lead in review.
7. Tier 2 - decided by tech-lead (every PR gate, every CD pipeline, the branch policies).
8. `--changed-from` with git failing: every zone's full set (S3a) - decided by tech-lead in review.
9. LG-006 rule 15's `BuildConfigurationTests` reads the map, not `main.tf`: the new dependencies covered by the LeadGen and Platform zones with their shared groups, `zone:` in both pipelines, CD `src/` trigger = zone plus shared sources, LeadGen excluding `LeadGenSearch.Api` and `Access.Api`; `RepositoryFile.PathFilters` and the `main.tf` embed removed - task 2, decided by tech-lead.
