# 020 - Access in a zone of its own

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access (today Platform.Access), Platform.Bff, Platform.Web, Customer, Host
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, and every document that
  names an Access path or namespace (02, 06, 07, 08, 09, 10, 11)

Tier 2: it moves a service across zones, renames a published SDK's assembly and namespaces for
every consumer (BFF, Web, Customer), and touches deployment (pipelines, the Terraform that gates
PRs) - three of the Tier 2 triggers in `docs/Specs/README.md`.

## Problem

`src/` zones are supposed to group services by role (`01-Solution-Structure.md`, *Source zones*):
`Platform/` for platform-level services, `Customer/` for domain services. In practice the zone
has become two different things:

- `Customer/` holds exactly one service, so the zone *is* the service:
  `Kmg.Lumini.Customer.{Api,Application,Domain,Infrastructure,Sdk}`, one pipeline pair, one
  schema, one release.
- `Platform/` holds the frontend (`Kmg.Lumini.Platform.Bff`, `Kmg.Lumini.Platform.Bff.Infrastructure`,
  `Kmg.Lumini.Platform.Web`) **and** the Access service
  (`Kmg.Lumini.Platform.Access.{Api,Application,Domain,Infrastructure,Sdk}`), which has its own
  pipelines, schema and release. That is why the naming rule needs a second form,
  `Kmg.Lumini.<Zone>.<Service>.<Layer>`, and why every path filter has to pick Access's projects
  out of `src/Platform` one by one: `pipelines/access.yml` ("share src/Platform"),
  `pipelines/access-ci.yml`, and the `platform` entry in `terraform/azure-devops/project/main.tf`
  ("The BFF and Web, not Access, though Access lives under src/Platform too").

The coming Notifications service would face the same choice. Deciding it for Access first sets
the pattern: **a backend service is a zone of its own.**

## Outcome

- Access lives in `src/Access/` as `Kmg.Lumini.Access.Api`, `.Application`, `.Domain`,
  `.Infrastructure` and `.Sdk`; its tests in `test/Access/` as `Kmg.Lumini.Access.Domain.UnitTests`,
  `.Application.UnitTests` and `.Infrastructure.UnitTests`. Namespaces follow the project names
  (`Kmg.Lumini.Platform.Access.*` becomes `Kmg.Lumini.Access.*`), and no `Kmg.Lumini.Platform.Access`
  identifier, path or string remains in `src/`, `test/`, `pipelines/`, `terraform/`, `deploy/`,
  `Lumini.slnx`, `CLAUDE.md` or `docs/Architecture/`.
- `src/Platform/` holds the frontend only: the BFF, its infrastructure and the Web client. Their
  names do not change.
- `Lumini.slnx` mirrors the new folders (`/src/Access/`, `/test/Access/`).
- **Behaviour does not change.** Every runtime identity stays as it is:
  - the AppHost resource name `accessapi` (service discovery, `Services__accessapi__http__0`);
  - the database schema `access` and its migrations history table, so existing databases need
    nothing; migration ids are untouched;
  - the caller-token audience `lumini:access`, the container repository `lumini/access`, the Helm
    release and values file `deploy/values/access-dev.yaml`, the k8s Service `access`;
  - the Azure DevOps pipeline names `Access` / `Access CI` and their YAML file names.
- The EF model snapshot (`AccessWriteDbContextModelSnapshot.cs`) and the migration designer files
  name entity types by their CLR names as strings (`"Kmg.Lumini.Platform.Access.Domain.Roles.Role"`).
  They are rewritten to the new names, so that `dotnet ef migrations add` against the renamed
  model produces an empty migration.
- The string logger category in `ConfigureInfrastructure`
  (`"Kmg.Lumini.Platform.Access.AdministratorSeed"`) follows the namespace.
- Files are moved with `git mv`, so `git log --follow` keeps their history. The untracked `bin/`
  and `obj/` left behind in the old folders are deleted locally, so the disk mirrors
  `Lumini.slnx` again (`01-Solution-Structure.md`) and no stale assembly is picked up.
- **Path filters become zone folders.** The reason for the move is that Access's paths no longer
  have to be picked out of `src/Platform` project by project, so they are not: Access's
  triggers, test lists and PR-gate filters name `src/Access` and `test/Access`, and Platform's
  name `test/Platform` whole, since nothing but the frontend's tests is left in it. The
  Access SDK path stays a single project path where Platform and Customer depend on it.
- The rule is written down: `CLAUDE.md` (*Conventions*, the `src/` zones line) and
  `01-Solution-Structure.md` (*Source zones*, *Project naming*) say that a backend service is a
  zone of its own, named `Kmg.Lumini.<Zone>.<Layer>`, and that `Platform/` holds the frontend.

## Out of scope

- **Renaming runtime identities** - resource names, schema, audience, image, release, pipeline
  names. They are deployment state, not code layout; renaming any of them is a migration of its
  own. Nowhere.
- **Rewriting archived specs.** `docs/Specs/archive/` records what was decided at the time, with
  the paths of the time (014, 015, 018 name `Platform.Access`). Left as they are.
- **The Notifications service.** A later spec; it follows the rule this one writes.
- **Moving Customer or BuildingBlocks**, or splitting Platform's BFF and Web into zones of their
  own (Open question 2).

## Contracts

No contract changes shape: every command, query, DTO and route stays as it is. What changes is
where they live:

- the SDK assembly `Kmg.Lumini.Platform.Access.Sdk` becomes `Kmg.Lumini.Access.Sdk`;
- its namespaces `Kmg.Lumini.Platform.Access.Sdk.*` become `Kmg.Lumini.Access.Sdk.*` - `IAccessApi`,
  `IUserApi`, `IAuthorizationApi`, `IActiveOrganizationApi`, `ICredentialApi`, their commands,
  queries and DTOs.

The consumers that reference it by project and namespace, all in this repository and all changed
in this spec: `Kmg.Lumini.Platform.Bff`, `Kmg.Lumini.Platform.Web`,
`Kmg.Lumini.Customer.Infrastructure`, `Kmg.Lumini.AppHost` (the project reference behind
`Projects.Kmg_Lumini_Platform_Access_Api`, which becomes `Projects.Kmg_Lumini_Access_Api`), and
their tests. Nothing outside the repository consumes the SDK (it is referenced as a project,
not published as a package).

## Domain

No aggregate, invariant or domain event changes. **No migration**: the schema, tables and the
migrations history are untouched; only C# namespaces and the CLR type names inside the EF
snapshot and designer files change.

What moves, by area:

- **Code:** `src/Platform/Kmg.Lumini.Platform.Access.*` to `src/Access/Kmg.Lumini.Access.*`;
  `test/Platform/Kmg.Lumini.Platform.Access.*.UnitTests` to `test/Access/Kmg.Lumini.Access.*.UnitTests`.
  Project files, `RootNamespace`/assembly names (derived from the file names), project
  references and `using` directives follow, and so do the two `InternalsVisibleTo` items that
  open internal types to the tests by assembly name - without them the test projects stop
  compiling: `Kmg.Lumini.Platform.Access.Application.csproj` (line 18,
  `Kmg.Lumini.Platform.Access.Application.UnitTests`) and
  `Kmg.Lumini.Platform.Access.Infrastructure.csproj` (line 18,
  `Kmg.Lumini.Platform.Access.Infrastructure.UnitTests`).
- **Solution:** `Lumini.slnx` - new `/src/Access/` and `/test/Access/` folders.
- **Host:** `src/Host/Kmg.Lumini.AppHost/Kmg.Lumini.AppHost.csproj` (project reference) and
  `AppHost.cs` (`Projects.Kmg_Lumini_Access_Api`; resource name unchanged).
- **Pipelines:**
  - `pipelines/access.yml` - triggers become `src/Access/**`; `apiProject`; the test list becomes
    `test/Access`; the comment about sharing `src/Platform` goes.
  - `pipelines/access-ci.yml` - `apiProject`; the test list becomes `test/Access`; the comment
    about naming tests project by project goes.
  - `pipelines/platform-ci.yml` and `pipelines/platform.yml` - the Access SDK path in the
    triggers; the test list becomes `test/Platform` whole, and the comments explaining why it was
    named project by project ("test/Platform also holds Access's tests", lines 35-36 of
    `platform-ci.yml`) go.
  - `pipelines/customer.yml` - the Access SDK path in its triggers.
  - `pipelines/README.md` - lines 58-68: the paragraph on Access and Platform sharing
    `src/Platform` and `test/Platform` goes, and the table names the zone folders.
- **Terraform:** `terraform/azure-devops/project/main.tf`, the PR gate's build-validation
  filters, in all three entries that name Access:
  - `access` - becomes `/src/Access/*` and `/test/Access/*` (plus the shared BuildingBlocks,
    ServiceDefaults and Host paths it has today);
  - `platform` - the SDK path, and `/test/Platform/*` whole in place of its two test projects;
    the comment "The BFF and Web, not Access, though Access lives under src/Platform too" goes;
  - `customer` - the SDK path (line 83).
  They take effect when the `Azure DevOps` pipeline applies the change after merge (Open
  question 3).
- **Comments that name the old project:** e.g. `Kmg.Lumini.Customer.Domain.csproj` ("is
  Platform.Access's (spec 014)") - reworded to the new name, as the search in *Acceptance*
  requires.
- **Docs:** `CLAUDE.md`; `docs/Architecture/01`, `02`, `06`, `07`, `08`, `09`, `10`, `11` wherever
  they name an Access path or namespace.

## Acceptance

No behaviour rule changes, so this spec adds no unit test. What it must keep is every existing
test, moved and renamed:

```
Kmg.Lumini.Access.Domain.UnitTests          (was Kmg.Lumini.Platform.Access.Domain.UnitTests)
- every existing test, unchanged in name and assertion, green

Kmg.Lumini.Access.Application.UnitTests     (was Kmg.Lumini.Platform.Access.Application.UnitTests)
- every existing test, unchanged in name and assertion, green
  (ContractDeclarationTests and EntityTypeMirrorTests among them: they read IAccessApi's
  assembly by type, so they follow the rename and keep pinning every contract)

Kmg.Lumini.Access.Infrastructure.UnitTests  (was Kmg.Lumini.Platform.Access.Infrastructure.UnitTests)
- every existing test, unchanged in name and assertion, green

Kmg.Lumini.Platform.Bff.UnitTests, Kmg.Lumini.Platform.Web.UnitTests,
Kmg.Lumini.Customer.Infrastructure.UnitTests
- every existing test green against the renamed SDK
```

The total test count before and after is the same.

Checks that are not unit tests, and that the closing task records in the PR:

- `dotnet build Lumini.slnx --no-restore -m:1` with no new warnings;
- `dotnet ef migrations add Spec020Check` for `AccessWriteDbContext` produces an empty `Up` and
  `Down` - then discarded, not committed;
- a search for `Platform.Access`, `Platform_Access` and `Platform/Kmg.Lumini.Platform.Access`
  outside `docs/Specs/archive/`, `bin/` and `obj/` finds nothing;
- the AppHost starts and the BFF answers `GET /auth/session`, with Access reached as `accessapi`.

## Plan

Inside out, one project family per commit, each moved with `git mv` together with its test
project, so every commit builds, keeps the test count, and reads in `git log` as one move. For
the commits in between, Access's projects carry two namespace roots at once; the last code task
ends that.

1. **Domain**, then **Application**, then **Sdk**, then **Infrastructure**, then **Api** - the
   layering order, each with its references, `using` directives and the strings that name it.
   The Sdk commit is the one that reaches the other services (BFF, Web, Customer).
2. **Pipelines and Terraform** - path filters become the zone folders.
3. **`CLAUDE.md`** - the zone rule.

`docs/Architecture/` is folded in by `/implement` at close-out, which also runs the final search
for the old name (it covers `docs/Architecture/`, so it can only pass there).

**No migration** in any task: the schema and the migrations history are untouched.
**Deployment order:** none between services. The Terraform change (task 7) takes effect when the
`Azure DevOps` pipeline applies it on merge, and no PR touching only `src/Access/**` lands before
that (Open question 3).

## Tasks

Every task: `dotnet build` and `dotnet test` green, and the total test count equal to the one
before the task (record it in the first task): 1120.

- [x] 1. refactor(access): move Access's Domain into src/Access as Kmg.Lumini.Access.Domain
  - `git mv` `src/Platform/Kmg.Lumini.Platform.Access.Domain` to `src/Access/Kmg.Lumini.Access.Domain`
    and `test/Platform/Kmg.Lumini.Platform.Access.Domain.UnitTests` to
    `test/Access/Kmg.Lumini.Access.Domain.UnitTests`; project files renamed.
  - Namespace `Kmg.Lumini.Platform.Access.Domain` becomes `Kmg.Lumini.Access.Domain` in the moved
    code and in every `using`, project reference and `<Using Include>` that names it (the
    Application, Infrastructure and Api project files alias `ApplicationId` through it).
  - The CLR type names of Domain types inside the EF snapshot and migration designer files
    (`AccessWriteDbContextModelSnapshot.cs` and the `*.Designer.cs` files under
    `Access.Infrastructure/Database/Migrations`).
  - `Lumini.slnx`: `/src/Access/` and `/test/Access/` folders, holding the moved projects.
  - Tests: every existing test in `Kmg.Lumini.Access.Domain.UnitTests`, renamed, green.
- [x] 2. refactor(access): move Access's Application into src/Access as Kmg.Lumini.Access.Application
  - `git mv` the project and `Kmg.Lumini.Platform.Access.Application.UnitTests` into `src/Access` /
    `test/Access`; namespace and references follow.
  - `InternalsVisibleTo` in the moved project file names `Kmg.Lumini.Access.Application.UnitTests`.
  - Tests: every existing test in `Kmg.Lumini.Access.Application.UnitTests`, renamed, green.
- [x] 3. refactor(access): move the Access SDK into src/Access as Kmg.Lumini.Access.Sdk
  - `git mv` the project; namespace `Kmg.Lumini.Access.Sdk.*` follows in Access and in every
    consumer: `Kmg.Lumini.Platform.Bff`, `Kmg.Lumini.Platform.Web`,
    `Kmg.Lumini.Customer.Infrastructure` and their tests.
  - **Renames a published SDK's assembly and namespaces** - every consumer is in this commit; no
    contract changes shape.
  - Tests: every existing test in `Kmg.Lumini.Platform.Bff.UnitTests`,
    `Kmg.Lumini.Platform.Web.UnitTests` and `Kmg.Lumini.Customer.Infrastructure.UnitTests` green.
- [x] 4. refactor(access): move Access's Infrastructure into src/Access as Kmg.Lumini.Access.Infrastructure
  - `git mv` the project and `Kmg.Lumini.Platform.Access.Infrastructure.UnitTests`; namespace and
    references follow, migrations included (their ids untouched).
  - `InternalsVisibleTo` names `Kmg.Lumini.Access.Infrastructure.UnitTests`; the logger category
    `"Kmg.Lumini.Platform.Access.AdministratorSeed"` in `ConfigureInfrastructure` follows.
  - Tests: every existing test in `Kmg.Lumini.Access.Infrastructure.UnitTests`, renamed, green.
- [x] 5. refactor(access): move Access's Api into src/Access as Kmg.Lumini.Access.Api
  - `git mv` the project; namespace follows.
  - `src/Host/Kmg.Lumini.AppHost`: the project reference and `Projects.Kmg_Lumini_Access_Api`;
    the resource stays `accessapi`.
  - Comments naming the old project reworded (`Kmg.Lumini.Customer.Domain.csproj`, and any the
    search finds in `src/` and `test/`).
  - Old folders' leftover `bin/`/`obj/` deleted locally (nothing tracked).
  - Checks: `dotnet ef migrations add Spec020Check` for `AccessWriteDbContext` is empty, then
    discarded; the search for the old name finds nothing in `src/`, `test/`, `Lumini.slnx`; the
    AppHost starts and the BFF answers `GET /auth/session`.
- [x] 6. ci(pipelines): name Access's and Platform's paths by zone
  - `pipelines/access.yml`, `access-ci.yml`, `platform.yml`, `platform-ci.yml`, `customer.yml`
    and `pipelines/README.md`, as listed in *Domain → Pipelines*.
  - Nothing to unit-test; checked by the PR's own build validation.
- [x] 7. ci(terraform): gate PRs on Access's and Platform's zone folders
  - `terraform/azure-devops/project/main.tf`: the `access`, `platform` and `customer`
    `path_filters`, as listed in *Domain → Terraform*.
  - **Deployment:** takes effect when the `Azure DevOps` pipeline applies it on merge; the PR's
    `Terraform CI` plan shows three policy updates and nothing replaced or destroyed.
- [x] 8. docs(claude): a backend service is a zone of its own
  - `CLAUDE.md`, *Conventions*: the `src/` zones line and the project naming line, as answered
    in Open question 2.

## Open questions

1. **Is the zone called `Access`?** This draft uses `src/Access` and `Kmg.Lumini.Access.*`,
   matching the service's name everywhere else (`accessapi`, schema `access`, `lumini:access`,
   pipeline `Access`). If it is to become something else - `Identity`, say - the runtime names
   above would disagree with the code's.

   **Answer (2026-10-11): yes, `Access`.**
2. **What exactly does the rule say about `Platform/`?** After the move it holds the BFF, its
   infrastructure and the Web client - one deployable (`pipelines/platform.yml`) but two project
   families, still named `Kmg.Lumini.Platform.<Service>.<Layer>`-style
   (`Platform.Bff.Infrastructure`). The draft rule: "a backend service is a zone of its own;
   `Platform/` holds the frontend - the BFF and its Web client". Is that the rule, or should
   `Platform/` also become one service by the same standard?

   **Answer (2026-10-11): that is the rule.** `CLAUDE.md` and `01-Solution-Structure.md` say: a
   backend service is a zone of its own, named `Kmg.Lumini.<Zone>.<Layer>`; `Platform/` holds the
   frontend - the BFF, its infrastructure and the Web client - named
   `Kmg.Lumini.Platform.<Part>[.<Layer>]` as today. Nothing in `Platform/` is renamed.
3. **Who applies the Terraform change, and when?** The new path filters reach Azure DevOps only
   when the `Azure DevOps` pipeline applies `terraform/azure-devops/project` after merge. Until
   then a PR that touches only `src/Access/**` triggers no Access build validation. What is known:
   - the `Azure DevOps` pipeline has run on merge before (build 291, `individualCI`,
     `refs/heads/main`, after PR 99);
   - this spec's own PR is gated by the old filters, since deleting files under
     `src/Platform/Kmg.Lumini.Platform.Access.*` counts as a change there, so `Access CI` runs.

   Still open: whether the apply waits on an environment approval, and whether a PR touching only
   `src/Access/**` may land between merge and apply. Confirm, or the order needs a step.

   **Answer (2026-10-11): confirmed.** The apply runs on merge without a step of its own, and no
   PR touching only `src/Access/**` lands before it has run. No deployment step is added.
