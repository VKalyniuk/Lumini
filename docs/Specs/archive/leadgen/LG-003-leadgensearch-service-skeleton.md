# LG-003 - The LeadGenSearch service skeleton

- **Status:** Implemented
- **Tier:** 2
- **Services:** LeadGenSearch (new zone), Host (AppHost)
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/02-Service-Architecture.md, docs/Architecture/06-Orchestration.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: a new backend service zone with five production and two test projects, and a new
AppHost resource. It has no persistence, no endpoint and no auth, so it touches none of
those; its CI/CD is LG-004. It is one of the four init specs LG-001..LG-004 on one branch and
PR (the Owner's decision, recorded in LG-001, *Open questions*). It makes no `CLAUDE.md`
edit: LG-002 owns every one, including `LeadGenSearch/` in the backend zone list, and this
spec's tasks come after LG-002's `CLAUDE.md` commit.

## Problem

LeadGen's product docs (`docs/LeadGen/05_Search_Enrichment_Spec.md`) describe a search and
enrichment capability that needs a backend. No `src/LeadGenSearch/` zone exists, so the first
feature spec would have to create the service and design the feature in one change.
`CLAUDE.md`, *Conventions*, says a new backend service gets a zone of its own and
`docs/Architecture/01-Solution-Structure.md` names the layout; the zone does not exist yet.

The product is not ready to fix a persistence shape or an engine: the data source and its
terms are unapproved (`docs/LeadGen/05_Search_Enrichment_Spec.md`), so a schema or an
endpoint now would be an invented requirement.

## Outcome

- `src/LeadGenSearch/` holds `Kmg.Lumini.LeadGenSearch.{Api,Application,Domain,Infrastructure,Sdk}`
  and `test/LeadGenSearch/` holds `Kmg.Lumini.LeadGenSearch.{Domain,Application}.UnitTests`,
  all in `Lumini.slnx` under the mirrored `/src/LeadGenSearch/` and `/test/LeadGenSearch/`.
- Under the AppHost the service runs as resource `leadgensearchapi`; `GET /health` and
  `GET /alive` answer 200 and every other path 404.
- `dotnet build Lumini.slnx` and `dotnet test` pass; RepoLint `check` passes.
- `Application.UnitTests` pins `AddApplication` (rule 10); `Domain.UnitTests` holds no test.

## Out of scope

- **Any feature, entity, endpoint or SDK client**: search, results, enrichment, leads,
  sources (`docs/LeadGen/01_MVP_Scope.md` MVP-01..10). The first LeadGen feature spec adds them.
- **Persistence**: no `DbContext`, schema, migration, connection name or DEV Secret. The first
  spec that stores data follows spec 023: schema `leadgensearch`, `Initial` migration, the DEV
  Secret in `pipelines/bootstrap-dev.yml`.
- **Auth**: no caller token, audience, service name, gate or cache user. The first endpoint
  spec adds them (`AddCallerAuthentication`, an `[ServiceAudience]` on the SDK marker).
- **The data source and search engine** (Google Places or other): gated by
  `docs/LeadGen/05_Search_Enrichment_Spec.md`, decided by its own spec.
- **CI/CD, Terraform, Helm** (LG-004). **The frontend** (LG-002). **The LeadGen application in
  Access** (LG-001). **BFF proxy to this service**: nothing consumes it yet.

## Contracts

None. `Kmg.Lumini.LeadGenSearch.Sdk` holds only the `ILeadGenSearchApi` marker (no
`[ServiceAudience]`) and `ConfigureSdk` (rule 6); the public surface is `GET /health` and `GET /alive` from ServiceDefaults.

## Domain

Nothing: no aggregate, event or migration.

## Rules

Each rule is checked by the build gate, the startup smoke and the one composition test
named in *Acceptance* (rule 10).

1. **Zone and names.** Projects are `Kmg.Lumini.LeadGenSearch.<Layer>` in
   `src/LeadGenSearch/<project>/`, targeting `net10.0` with `Nullable` and `ImplicitUsings`
   on like `Kmg.Lumini.Notifications.*`. The name `LeadGenSearch` was approved by the
   Owner.
2. **References**, as Notifications': `Api` -> `Application`, `Infrastructure`,
   `BuildingBlocks.Api`, `ServiceDefaults`; `Infrastructure` -> `Application`,
   `BuildingBlocks.Infrastructure`; `Application` -> `Domain`, `Sdk`,
   `BuildingBlocks.Application`; `Domain` -> `BuildingBlocks.Domain`; `Sdk` ->
   `BuildingBlocks.Sdk`. `Api` is `Microsoft.NET.Sdk.Web`; `Application` declares `InternalsVisibleTo` for
   `Kmg.Lumini.LeadGenSearch.Application.UnitTests`; no other layer does, as none has a test
   project that needs it.
3. **Composition root.** `Program.cs` is `AddServiceDefaults`, `Services.AddApplication()`,
   `AddInfrastructure()`, `Services.AddApi()`, `Build`, `MapDefaultEndpoints`, `UseApi`,
   `Run`, as `Notifications.Api/Program.cs` without `MigrateDatabaseAsync`, and with
   `AddApplication()`/`AddApi()` taking no `IConfiguration`. `AddApi` has no
   `AddCallerAuthentication` and `UseApi` no `UseAuthentication`.
4. **`Configure*` per layer.** `ConfigureApi` (`AddApi`: `AddEndpoints` over the
   assembly; `UseApi`: `UseEndpoints`), `ConfigureApplication` (`AddApplication`:
   MediatR over the assembly, nothing else: the first handler that reads the clock adds
   `TimeProvider.System`, as Access and Notifications do), `ConfigureInfrastructure`
   (`AddInfrastructure(this IHostApplicationBuilder)`: registers nothing, returns the builder).
   Domain and Sdk have none except rule 6.
5. **Starts with nothing else running.** The service needs no database, cache, broker or
   other service. `AddEndpoints` with zero `IEndpoint` types is valid (the endpoint list
   resolves empty), and without `AddCallerAuthentication` no token configuration is read,
   so nothing makes startup fail (checked against `ConfigureEndpoints` and
   `ServiceDefaults.Extensions`). A later spec that adds auth or persistence also adds the
   AppHost environment and references it then needs.
6. **SDK.** `ILeadGenSearchApi : IKmgHttpClient` marker without `[ServiceAudience]` (auth
   comes later, out of scope), and `ConfigureSdk.AddLeadGenSearchSdk(baseUrl)` plus the
   `TDelegatingHandler` overload, in the shape of `Customer.Sdk/ConfigureSdk.cs`.
   `AddApiHttpClientsFor<ILeadGenSearchApi>` finds no client yet and registers none.
7. **AppHost.** `builder.AddProject<Projects.Kmg_Lumini_LeadGenSearch_Api>("leadgensearchapi", launchProfileName: null).WithHttpEndpoint()`
   in `AppHost.cs` after `notificationsApi`, no `WithReference`, no `WaitFor`, no
   environment. The AppHost csproj references the Api project.
8. **Launch profile.** `Api/Properties/launchSettings.json` with one profile and
   `applicationUrl` ports used by no other project (checked against every
   `launchSettings.json` at implementation), `ASPNETCORE_ENVIRONMENT=Development`,
   `appsettings.json` with the logging block and `AllowedHosts` of Notifications' and no
   `Frontend` key.
9. **Nothing beyond the skeleton.** No endpoint, DTO, entity, `DbContext`, migration, message,
   handler or setting beyond rules 3-8 is added; a later spec that needs one adds it.
10. **Tests**, following the Customer skeleton (`d15fbb10`).
    `Application.UnitTests` holds one test, `ConfigureApplicationTests.AddApplication_RegistersTheMediator`,
    a copy of `test/Customer/Kmg.Lumini.Customer.Application.UnitTests/ConfigureApplicationTests.cs:11-20`
    (`AddApplication` on a `ServiceCollection` registers `IMediator` and `ISender`); Customer's
    other two tests do not apply, as this skeleton has no gate. `Domain.UnitTests` holds no
    test, as `Customer.Domain.UnitTests` held none until its first aggregate. Both are thin
    csprojs like `test/Notifications/...Domain.UnitTests.csproj`: a `ProjectReference` to the
    project under test, nothing else (`test/Directory.Build.props` supplies the toolchain).
    `08-Testing-Strategy.md`, *A test project with no tests*, says an empty project passes
    under VSTest (exit 0) and `pipelines/steps/dotnet-test.yml` fails only on a non-zero exit;
    the implementer runs `dotnet test` on the empty Domain project once and confirms exit 0.
    The first feature spec that adds behaviour to a layer ships its tests in the same PR. No
    `Infrastructure.UnitTests` yet: it has no I/O-free logic (`08-Testing-Strategy.md`,
    exceptions list).

## Acceptance

One unit test (rule 10) and these gates, each run once at implementation and on the PR:

```
Kmg.Lumini.LeadGenSearch.Application.UnitTests
- ConfigureApplicationTests.AddApplication_RegistersTheMediator

Build and test gates
- dotnet build Lumini.slnx --no-restore -m:1 passes, with the seven new projects in it
- dotnet test on each new test project exits 0 (Domain.UnitTests has no test)
- RepoLint check passes (slnx mirroring of src/LeadGenSearch and test/LeadGenSearch)

Startup smoke (one manual run through the AppHost, noted in the PR, not automated)
- leadgensearchapi starts with every other resource stopped
- GET /health and GET /alive answer 200 on its HTTP endpoint
- GET /anything-else answers 404
```

## Architecture docs at merge

- `01-Solution-Structure.md`: the `LeadGenSearch/` zone in *Source zones* and the tree.
- `02-Service-Architecture.md`: the intro sentence (line 3), which names Access, Customer and
  Notifications, gains LeadGenSearch as a skeleton with no endpoint, schema or auth, and the
  rule that the first feature spec adds them.
- `06-Orchestration.md`: `leadgensearchapi` in *AppHost composition*, no references.
- `08-Testing-Strategy.md`: `Application.UnitTests` pins `AddApplication`; `Domain.UnitTests`
  has no test until the first feature.

## Plan

Runs after LG-001 and LG-002 have landed on the branch: LG-002's `CLAUDE.md` commit and its
`AppHost.cs` edit come first, so task 3 appends after them. Two slices, each green on its own:
the production zone first, then the tests and the AppHost resource, which touch different
files and run in parallel. The startup smoke and the exit-0 check on the empty Domain project
(rule 10) belong to the final review round, not to a task. No migration, no published SDK
contract, no deployment order.

## Tasks

- [x] 1. The `src/LeadGenSearch/` zone: the five projects with their csprojs and references
  (rules 1, 2), `Configure*` per layer and the `ILeadGenSearchApi` marker with `ConfigureSdk`
  (rules 4, 6), `Program.cs`, `appsettings.json` and `launchSettings.json` (rules 3, 8), the
  `InternalsVisibleTo` of `Application`, and the `/src/LeadGenSearch/` folder in `Lumini.slnx`
  - Depends on: none
- [x] 2. `test/LeadGenSearch/` with the thin `Domain.UnitTests` and `Application.UnitTests`
  csprojs, `ConfigureApplicationTests.AddApplication_RegistersTheMediator` (rule 10), and the
  `/test/LeadGenSearch/` folder in `Lumini.slnx` - Depends on: 1
- [x] 3. The `leadgensearchapi` resource in `AppHost.cs` and the Api project reference in the
  AppHost csproj (rule 7) - Depends on: 1 - Mechanical: yes

Wave 1: 1 - Wave 2: 2, 3

## Review

Round 1 (range 1ce3fac4..2bc34d8a): security-reviewer only (review=none; selected by a new Api project) - PASS, no findings; startup smoke through dotnet run: /health and /alive 200, other path 404; empty Domain.UnitTests project exits 0 under dotnet test (checked by the task 2 implementer); code reviewer did not run: review=none (owner default). Wave gates: build + 8123 tests + RepoLint green.

## Open questions

- **Zone name.** `LeadGenSearch`; `LeadGenDiscovery` rejected. Decided by the Owner
  (tech-lead proposed `LeadGenSearch`, as `QuantCompute`: product plus function).
- **Empty skeleton or placeholder content.** Empty: no schema, no endpoint, no SDK client,
  no auth. Decided by tech-lead: a schema now invents a persistence shape the unapproved
  source (`docs/LeadGen/05_Search_Enrichment_Spec.md`) does not yet fix; precedent
  spec 023 started with a real domain, which LeadGen does not have.
- **Test projects: all empty, or the Customer skeleton's one composition test.** The
  Customer precedent: `AddApplication_RegistersTheMediator` in `Application.UnitTests`,
  `Domain.UnitTests` empty, no `TimeProvider` in `AddApplication`. Decided by tech-lead
  (D3): `AddApplication` is production code and `CLAUDE.md` requires its test.
- **Four specs on one branch and PR.** Decided by the Owner, recorded once in LG-001; this
  spec closes out after LG-002 and before LG-004 (tech-lead, D4).
- **Who edits `CLAUDE.md`.** LG-002 owns every edit, `LeadGenSearch/` included. Decided by
  tech-lead (D6); the zone name is the Owner's.
- **AppHost resource without references.** None needed; it starts alone. Decided by
  tech-lead; the first feature adds its references when it needs a database or the cache.
