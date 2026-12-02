# 014 - The Access service owns the authorization data

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer (becomes Platform.Access, then an empty skeleton), Platform.Bff,
  Platform.Web, Host (AppHost), deploy, pipelines, terraform
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md,
  docs/Architecture/02-Service-Architecture.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/06-Orchestration.md, docs/Architecture/07-CICD-Pipelines.md,
  docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/11-Authentication-and-Authorization.md; also updated:
  docs/Selfhosted/01-K3s-Deployment.md, pipelines/README.md, terraform/azure-devops/README.md

Tier 2: it moves a whole service across zones, changes the namespace of every published
`Customer.Sdk` type, renames a database schema holding data, and changes the deployment
(images, Secrets, pipelines, the caller token's audience).

**Depends on spec 013 being merged first.** 013 moves the gate into BuildingBlocks and
decides that the owner of the authorization data is the only writer of the authorization
cache entries (013, Outcome 8 and Open question 3). This spec gives that owner its own
name and place. It renames whatever 013 left under `Customer`; it does not repeat 013's
work.

## Problem

**The Customer zone holds nothing but access management.** `CLAUDE.md` describes
`src/Customer/` as the zone for domain services, but `Kmg.Lumini.Customer.*` contains only:

- users, their identities and local credentials (`Customer.Domain/Users/`);
- memberships and the active organization (`Customer.Domain/Users/`,
  `Customer.Application/ActiveOrganizations/`);
- roles and their grants (`Customer.Domain/Roles/`);
- applications (`Customer.Domain/Applications/`);
- the organization tree (`Customer.Domain/Organizations/`);
- the sources the shared gate reads, the caller scope and the cache invalidation handlers
  (`Customer.Application/Authorization/`), and the shared cache's migrations, which it
  applies at startup (013).

That is platform-level data: every other service authorizes against it. Spec 013 made its
owner the only writer of the authorization cache, and that owner sits in the zone meant
for the services that will consume it.

**The name leaks into every runtime identifier.** The caller token's audience is
`lumini:customer` (`AppHost.cs`, `pipelines/bootstrap-dev.yml`), the schema is `customer`
(`CustomerSchema.Name`), the AppHost resource is `customerapi`, the connection name is
`customer`, the BFF's YARP cluster is `customer` (`Platform.Bff/appsettings.json`), and the
Kubernetes Secrets are `customer-db` and `customer-admin`. A real Customer domain service
added later would find each of these names taken.

**There is no place for a domain service to start from.** Moving the code out leaves the
zone empty. It was decided on 2026-10-06 that the zone keeps an empty skeleton rather than
disappearing; how much of a skeleton is Open questions 2 and 3.

## Outcome

1. **The service is `Platform.Access`.** Its projects are
   `Kmg.Lumini.Platform.Access.{Api,Application,Domain,Infrastructure,Sdk}` under
   `src/Platform/`, and its tests are
   `Kmg.Lumini.Platform.Access.{Domain,Application,Infrastructure}.UnitTests` under
   `test/Platform/`. `Lumini.slnx` mirrors both.
2. **Nothing it does changes.** Every type moves with only its namespace changed
   (`Kmg.Lumini.Customer.*` -> `Kmg.Lumini.Platform.Access.*`), apart from the renames in
   *Contracts* and *Domain*. Every existing test in `test/Customer/` moves with its name and
   verdict unchanged.
3. **Every runtime name says `access`:**

   | What | Was | Becomes |
   |---|---|---|
   | AppHost project resource | `customerapi` | `accessapi` |
   | Connection name | `customer` | `access` |
   | Caller token audience | `lumini:customer` | `lumini:access` |
   | AppHost dev-DB switch | `Lumini:UseDevCustomerDb` | `Lumini:UseDevDb` |
   | BFF YARP cluster / destination | `customer` / `http://customerapi` | `access` / `http://accessapi` |
   | BFF's SDK base address (`Platform.Bff/Auth/ConfigureAuth.cs`) | `AddCustomerSdk<CallerTokenHandler>("http://customerapi")` | `AddAccessSdk<CallerTokenHandler>("http://accessapi")` |
   | k3s service-discovery mapping (`deploy/values/platform-dev.yaml`) | `Services__customerapi__http__0: "customer:80"` | `Services__accessapi__http__0: "access:80"` |
   | BFF YARP route keys | `customer-users`, `customer-organizations`, `customer-applications`, `customer-roles` | `access-users`, `access-organizations`, `access-applications`, `access-roles` |
   | Schema | `customer` | `access` (Open question 1) |
   | Helm release / image repository | `customer` / `lumini/customer` | `access` / `lumini/access` |
   | Values overlay | `deploy/values/customer-dev.yaml` | `deploy/values/access-dev.yaml` |
   | Secrets | `customer-db` (`ConnectionStrings__Customer`), `customer-admin` | `access-db` (`ConnectionStrings__Access`), `access-admin` |
   | Pipelines | `pipelines/customer.yml`, `pipelines/customer-ci.yml` | `pipelines/access.yml`, `pipelines/access-ci.yml` |
   | ADO pipeline definition (terraform) | `customer` / `"Customer"` | `access` / `"Access"`. The CD is re-keyed with `moved`, so deploy history is kept; "Customer CI" stays as the skeleton's gate (Open question 4) |

   The proxied routes the browser calls (`/api/users`, `/api/organizations`,
   `/api/applications`, `/api/roles`) do not change, and neither do the unproxied
   resources (`credentials`, `active-organization`).
4. **The Platform pipelines stop covering Access, and the Access pipelines cover only
   Access.** Today Platform's scope is `src/Platform/**` and `test/Platform`, which would now
   include Access. Three places carry that scope, and all three change:
   - **The PR gate's path filter** (`terraform/azure-devops/project/main.tf`):
     - Platform's narrows to the BFF and Web projects plus `Kmg.Lumini.Platform.Access.Sdk`.
     - Access's filters on the Access projects, `test/Platform/Kmg.Lumini.Platform.Access.*`,
       BuildingBlocks and ServiceDefaults.
   - **The CD triggers** (`trigger.paths`):
     - `platform.yml` replaces `src/Platform/**` with the BFF and Web project folders and
       `Kmg.Lumini.Platform.Access.Sdk`.
     - `access.yml` takes the Access project folders, BuildingBlocks, ServiceDefaults, its
       own YAML and `deploy/values/access-dev.yaml`.
   - **The test sets** (`testPaths` in `platform.yml`, `platform-ci.yml`, `access.yml` and
     `access-ci.yml`) name test project folders, not `test/Platform`:
     - Platform runs `test/Platform/Kmg.Lumini.Platform.Bff.UnitTests` and
       `test/Platform/Kmg.Lumini.Platform.Web.UnitTests`.
     - Access runs the three `test/Platform/Kmg.Lumini.Platform.Access.*.UnitTests`.
     - Both also run `test/BuildingBlocks` and `test/Host`.

     `steps/dotnet-test.yml` discovers test projects recursively, so `test/Platform` in an
     Access pipeline would build `Platform.Web.UnitTests`, whose MSBuild targets need npm,
     which a backend agent job does not have.

   A change to Access's internals then gates and deploys only Access, as a change to
   Customer's internals does today.
5. **The data survives.** A deployed database keeps its users, organizations, roles,
   memberships and credentials across the deployment that applies this spec (Open
   question 1 decides how).
6. **`src/Customer/` is an empty skeleton** (Open questions 2 and 3):
   `Kmg.Lumini.Customer.{Api,Application,Domain,Infrastructure,Sdk}` with the per-layer
   `Configure*` extensions and a `Program.cs` composition root, no endpoints of its own, no
   database and no schema.
   - **It builds and tests in CI and nowhere else.** It has a PR gate (`pipelines/customer-ci.yml`,
     with path filters on `src/Customer/*`, `test/Customer/*`, BuildingBlocks and ServiceDefaults).
     It is not an AppHost resource and it is not deployed: `pipelines/customer.yml` and
     `deploy/values/customer-dev.yaml` are deleted.
   - **Terraform allows a service with CI and no CD.** In `local.services`, `cd_yaml` becomes
     optional, and `module.service_cd` is created only for entries that set it.
   - **Its test projects are `Kmg.Lumini.Customer.Domain.UnitTests` and
     `Kmg.Lumini.Customer.Application.UnitTests`,** as `CLAUDE.md` requires. The Domain one
     holds no test until the first aggregate lands; a test project with no tests passes the
     gate (Open question 3). The Application one pins the composition.

## Out of scope

- **Any behaviour change.** No rule in `11-Authentication-and-Authorization.md` or
  `10-Roles-and-Access.md` changes. A diff that changes a verdict is a defect in this
  spec's implementation.
- **A consumer of the authorization cache outside Access**, its resource, its adapters and
  its token: still with the spec that adds the first one (013, Open questions 3, 4 and 6).
- **Separate database users per service.** `bootstrap-dev.yml` connects every service as
  one `dbUser` with one password (`customer-postgres-password`). Only the Secret and
  variable names change here; the credentials themselves stay one.
- **A domain model in the new Customer skeleton.** What the Customer domain is, is decided
  by the spec that gives it its first aggregate.

## Contracts

No route, verb, request shape or JSON shape changes. Every `Customer.Sdk` type moves to the
same relative folder in `Platform.Access.Sdk`, with its namespace changed accordingly:

| Was | Becomes |
|---|---|
| `Kmg.Lumini.Customer.Sdk` | `Kmg.Lumini.Platform.Access.Sdk` |
| `Kmg.Lumini.Customer.Sdk.{ActiveOrganizations,Applications,Credentials,Organizations,Roles,Users}.*` | `Kmg.Lumini.Platform.Access.Sdk.{...}.*` |
| `ICustomerApi` | `IAccessApi` |
| `AddCustomerSdk(...)`, `AddCustomerSdk<THandler>(...)` | `AddAccessSdk(...)`, `AddAccessSdk<THandler>(...)` |

Consumers that change their references: `Platform.Bff` (`Auth/ConfigureAuth.cs`,
`Auth/RegisterUser.cs`, `Auth/AuthEndpoints.cs`) and `Platform.Web`
(`Program.cs`, its csproj reference, and the pages and forms that read the SDK types).

The new `Customer.Sdk` keeps the name `ICustomerApi` as an empty marker with an empty
`AddCustomerSdk`, so the skeleton matches every other service's shape (Open question 3).

## Domain

No aggregate, invariant or domain event changes.

Infrastructure renames: `CustomerWriteDbContext` -> `AccessWriteDbContext`,
`CustomerReadDbContext` -> `AccessReadDbContext`, `CustomerWriteDbContextFactory` ->
`AccessWriteDbContextFactory`, `CustomerSchema` -> `AccessSchema` (`Name = "access"`),
`CustomerSchemaTests` -> `AccessSchemaTests`.

The four doc-comment examples in `BuildingBlocks.Infrastructure/Persistence/` that name a
Customer type are left alone:

- `ModelConfigurationMarkers.cs`: `CustomerConfiguration`;
- `Repository.cs`: `CustomerRepository`;
- `WriteDbContext.cs`: `HasDefaultSchema("customer")`;
- `DesignTimeDbContextFactoryBase.cs`: `CustomerWriteDbContextFactory`, connection
  `"customerdb"`.

They illustrate a domain service, which is what the Customer zone is again, and none of them
names a real type after this change.

**Migration, assuming Open question 1 is answered as recommended (rename in place):**

- The existing migrations under `Customer.Infrastructure/Database/Migrations/` move to
  `Platform.Access.Infrastructure/Database/Migrations/`, and their schema string literal
  `"customer"` (in `Up`, `Down`, the `*.Designer.cs` files and the model snapshot) becomes
  `"access"`. A fresh database then builds directly in `access`. Editing applied migrations
  is safe here only because no existing database ever replays them: on one, every id is
  already in the history table.
- **Before** EF's migrate step, `AccessSchemaMove` runs once at startup, from
  `MigrateDatabaseAsync`, ahead of `AccessSchema.CreateIfNotExistsSql`:
  - `customer` exists and `access` does not: `ALTER SCHEMA customer RENAME TO access`. The
    history table `__EFMigrationsHistory` moves with the schema, so EF finds every applied
    id and applies nothing again.
  - `access` exists: nothing; already moved, or a fresh database.
  - Neither exists: nothing; a fresh database, which the migrations build.
  - **Both exist: startup fails** with an error naming both schemas. Something created
    `access` alongside unmoved data, and picking one would lose the other.
- The decision is a pure function over two booleans, unit-tested; the SQL is not (it needs a
  real database, `08-Testing-Strategy.md`, integration tier).
- It is reversible by hand (`ALTER SCHEMA access RENAME TO customer` with the previous
  image), not by an EF `Down`, because it is not an EF migration.
- The connection string's `Search Path` changes to `access` in the same deployment
  (`bootstrap-dev.yml`, `customerSchema` -> `accessSchema`). The rename runs with explicit
  schema names, so it does not depend on the search path.

**The shared cache (013) moves with its owner, untouched.** Access's `AddInfrastructure`
calls `AddPostgresCache("access")`, and Access's `MigrateDatabaseAsync` keeps
`MigrateCacheAsync` first. The `cache` schema has no `customer` in it, so the rename leaves it
alone. Entries keyed before the deployment stay valid: no key names the service.

## Cut-over in dev

A one-off, manual runbook (Open question 6). It is in the PR description and is ticked there
as it runs. It exists because the old `customer` Helm release outlives this change: a new
`access` release does not remove it. While its pod runs, `Search Path=customer`:

- every query it makes fails once Access renames the schema;
- worse, the next restart of that pod runs `CREATE SCHEMA IF NOT EXISTS customer` and its
  migrations, building an empty `customer` schema with a seeded administrator. The next start
  of Access then finds both schemas and refuses to start, as designed.

So the old release goes **before** the merge. Once it is gone, the order in which the
pipelines run after the merge stops mattering.

1. **Before merging:**
   - run `bootstrap-dev` from the PR branch, which creates `access-db`, `access-admin` and the
     caller-token Secret with the audience `lumini:access`;
   - then `helm uninstall customer -n lumini-dev`;
   - then `kubectl -n lumini-dev delete secret customer-db customer-admin`.

   Dev is down from here until step 4.
2. **Check the PR's `terraform plan`** against *Acceptance*: updated in place, nothing
   destroyed.
3. **Merge.** The Azure DevOps pipeline applies the terraform:
   - the Customer CD definition becomes Access's;
   - "Customer CI" stays as the skeleton's gate;
   - Access's CI is added.

   Platform CD runs on the merge commit by itself.
4. **Run Access CD by hand.** Its definition only points at `access.yml` once terraform has
   applied, so the merge commit may not have triggered it. Its first start renames `customer`
   to `access`.
5. **Check:**
   - sign in through the BFF;
   - open the Users page;
   - confirm that `\dn` shows `access` and `cache` and no `customer`.

**Rollback:**

- before step 4 runs, redeploy the previous `customer` image and Secrets;
- after it, also run `ALTER SCHEMA access RENAME TO customer`.

The window - dev down from step 1 to step 4 - is accepted: it is one environment, used by
developers.

## Acceptance

```
Kmg.Lumini.Platform.Access.Domain.UnitTests
- every case of Kmg.Lumini.Customer.Domain.UnitTests, unchanged in name and verdict

Kmg.Lumini.Platform.Access.Application.UnitTests
- every case of Kmg.Lumini.Customer.Application.UnitTests, unchanged in name and verdict
- ContractDeclaration_EveryAccessResource_DerivesFromIAccessApi

Kmg.Lumini.Platform.Access.Infrastructure.UnitTests
- every case of Kmg.Lumini.Customer.Infrastructure.UnitTests, unchanged in verdict
  (CustomerSchemaTests renamed to AccessSchemaTests)
- AccessSchema_Name_IsAccess
- Decide_WhenOnlyTheOldSchemaExists_RenamesIt
- Decide_WhenOnlyTheNewSchemaExists_DoesNothing
- Decide_WhenNeitherSchemaExists_DoesNothing
- Decide_WhenBothSchemasExist_ThrowsNamingBothSchemas

Kmg.Lumini.Platform.Bff.UnitTests
- every existing case, unchanged in verdict, against the Access SDK
- ProxyRoutes_EveryRoute_TargetsTheAccessCluster
- AddBffAuth_RegistersTheAccessSdkAgainstAccessApi

Kmg.Lumini.Platform.Web.UnitTests
- every existing case, unchanged in verdict, against the Access SDK

Kmg.Lumini.Customer.Application.UnitTests (the skeleton)
- AddApplication_RegistersTheMediator

Kmg.Lumini.Customer.Domain.UnitTests (the skeleton)
- no test until the first aggregate (Open question 3)
```

Deliberately not in a unit test: the schema rename's SQL against a real database, the
AppHost wiring, the Helm values, the pipelines and the terraform. They are checked by
running the AppHost locally against a database created before this change, and by the
first dev deployment (the task list records which of these ran). The terraform change is
checked by `terraform plan` before it is applied:

- the Customer CD definition moves to `service_cd["access"]` and is updated in place as
  "Access";
- the "Customer CI" definition and its policy are updated in place: path filters only;
- Access's CI definition and its policy are the only additions;
- nothing is destroyed.

## Plan

Seven tasks in four slices. Each one builds and passes the whole solution's tests on its own.

1. **The move (task 1).** One mechanical commit:
   - `src/Customer/*` becomes `src/Platform/Kmg.Lumini.Platform.Access.*`, and the three test
     projects become `test/Platform/Kmg.Lumini.Platform.Access.*.UnitTests`;
   - the namespaces, `IAccessApi`, `AddAccessSdk` and the `Access*` infrastructure types are
     renamed;
   - every consumer is updated: AppHost, BFF, Web, and `Lumini.slnx`.

   **Every runtime name stays as it was** (connection `customer`, schema value `customer`,
   resource `customerapi`, audience `lumini:customer`), so the commit changes no behaviour
   and the tests prove it. It is one commit and not one per layer, because a half-moved
   service would reference across zones (`Customer.Application` -> `Platform.Access.Domain`)
   for no gain.
2. **The skeleton (task 2).** A new, empty `Kmg.Lumini.Customer.*` and its two test projects.
   Nothing references them.
3. **Runtime names (tasks 3-4).**
   - Task 3 renames what the processes call each other and themselves: the resource, the
     connection, the audience, the YARP cluster and routes, the SDK base address, and the
     dev-DB switch. Both ends of each name change in one commit, so a local AppHost run works
     after it.
   - Task 4 moves the data: the schema literal in the migrations, `AccessSchema.Name`, and
     `AccessSchemaMove` at startup.
4. **Delivery (tasks 5-6).**
   - Task 5: Helm values, Secrets, the YAML pipelines and their scopes.
   - Task 6: terraform, with `moved`.

   They come after the code because a deployment of them only makes sense against it, and
   they are kept apart because terraform is applied by its own pipeline.

Task 7 is the close-out, which `/implement` does. It includes the PR description, which
carries the *Cut-over in dev* runbook.

**Flags**

- **Migration:** task 4.
  - It edits the schema literal in every applied Customer migration, the designers and the
    snapshot, from `customer` to `access`.
  - It adds `AccessSchemaMove`, a startup step outside EF, not an EF migration.
  - No new EF migration is added.
  - Reversible by hand only (*Domain*).
- **Published SDK contract, breaking (source only):** task 1.
  - Every `Kmg.Lumini.Customer.Sdk` type moves to `Kmg.Lumini.Platform.Access.Sdk`.
  - `ICustomerApi` becomes `IAccessApi`, and `AddCustomerSdk` becomes `AddAccessSdk`.
  - Wire-compatible: no route, verb or JSON shape changes.
  - BFF and Web are updated in the same commit.
- **Deployment order:**
  - Tasks 3, 4 and 5 must reach dev together, by the *Cut-over in dev* runbook. Task 3 alone
    against today's deployment would look for a connection named `access` and a cluster
    `accessapi` that dev does not have yet.
  - Within the PR this is automatic, because nothing deploys before the merge.
  - Task 6 is applied by the Azure DevOps pipeline after the merge. Its `terraform plan` is
    checked in the PR first (runbook step 2).
- **Authorization:** no verdict changes. Every existing test runs unchanged.

## Tasks

- [x] 1. Customer moves to `Platform.Access`: projects, namespaces and the SDK marker, with every runtime name unchanged
  - `git mv`:
    - `src/Customer/Kmg.Lumini.Customer.{Api,Application,Domain,Infrastructure,Sdk}` ->
      `src/Platform/Kmg.Lumini.Platform.Access.{...}`;
    - `test/Customer/Kmg.Lumini.Customer.{Domain,Application,Infrastructure}.UnitTests` ->
      `test/Platform/Kmg.Lumini.Platform.Access.{...}.UnitTests`.
  - Namespaces become `Kmg.Lumini.Platform.Access.*`, including the migrations' namespace.
    EF keys applied migrations by id, so the history table is unaffected.
  - Renames:
    - `ICustomerApi` -> `IAccessApi`, `AddCustomerSdk` -> `AddAccessSdk`;
    - `CustomerWriteDbContext`, `CustomerReadDbContext`, `CustomerWriteDbContextFactory` and
      `CustomerSchema` -> `Access*`. `AccessSchema.Name` stays `"customer"` until task 4;
    - `CustomerSchemaTests` -> `AccessSchemaTests`;
    - `InternalsVisibleTo` follows the test assembly names.
  - Consumers: the AppHost's project reference (`Projects.Kmg_Lumini_Platform_Access_Api`),
    BFF (`ConfigureAuth.cs`, `RegisterUser.cs`, `AuthEndpoints.cs`) and Web (`Program.cs`,
    the csproj, pages and forms), and their tests.
  - `Lumini.slnx`: `/src/Customer/` and `/test/Customer/` empty out. The projects go under
    `/src/Platform/` and `/test/Platform/`.
  - **Published SDK contract, breaking (source only).**
  - Tests:
    - every case of the three moved projects, and every BFF and Web case, unchanged in name
      and verdict;
    - `Kmg.Lumini.Platform.Access.Application.UnitTests`:
      `ContractDeclaration_EveryAccessResource_DerivesFromIAccessApi`.
- [x] 2. An empty `Kmg.Lumini.Customer` skeleton, with its two test projects
  - `src/Customer/Kmg.Lumini.Customer.{Api,Application,Domain,Infrastructure,Sdk}`:
    - the layering of every other service;
    - the `Configure*` extensions (`AddApi`, `AddApplication`, `AddInfrastructure`, and
      `AddCustomerSdk` over an empty `ICustomerApi` marker);
    - a `Program.cs` composition root with no endpoints, no database and no schema.
  - `test/Customer/Kmg.Lumini.Customer.{Domain,Application}.UnitTests`, and `Lumini.slnx`.
  - Not referenced by the AppHost, the BFF or Web.
  - Tests:
    - `Kmg.Lumini.Customer.Application.UnitTests`: `AddApplication_RegistersTheMediator`;
    - `Kmg.Lumini.Customer.Domain.UnitTests`: no test (Open question 3).
- [x] 3. Every runtime name says `access`: resource, connection, audience, YARP and the SDK address
  - AppHost:
    - `accessapi`;
    - the connection `access`;
    - `CallerToken__Audience` `lumini:access`;
    - `Lumini:UseDevDb`, with the old key no longer read.
  - Access: `AddWriteDbContext`, `AddReadDbContext` and `AddPostgresCache` read `"access"`, and
    `AccessWriteDbContextFactory.ConnectionName` is `"access"`.
  - BFF:
    - `appsettings.json`: the cluster `access` -> `http://accessapi`, and the route keys
      `access-*`;
    - `ConfigureAuth.cs`: `AddAccessSdk<CallerTokenHandler>("http://accessapi")`.
  - **Deployment order:** with tasks 4 and 5, by the runbook.
  - Tests:
    - `Kmg.Lumini.Platform.Bff.UnitTests`: `ProxyRoutes_EveryRoute_TargetsTheAccessCluster`
      and `AddBffAuth_RegistersTheAccessSdkAgainstAccessApi`;
    - `Kmg.Lumini.Platform.Access.Infrastructure.UnitTests`: the existing
      `ConfigureInfrastructure` cases, with the connection `access`, unchanged in verdict.
- [x] 4. The data moves to the `access` schema: migrations, `AccessSchema` and a startup rename
  - The literal `"customer"` becomes `"access"` in every migration's `Up` and `Down`, every
    `*.Designer.cs` and `AccessWriteDbContextModelSnapshot`.
  - `AccessSchema.Name` and `CreateIfNotExistsSql` become `access`.
  - `AccessSchemaMove`:
    - `Decide(bool oldExists, bool newExists)` is a pure function;
    - the SQL around it: `pg_catalog.pg_namespace` (not `information_schema.schemata`, which
      lists only the schemas the current user holds a privilege on), then
      `ALTER SCHEMA customer RENAME TO access`;
    - `MigrateDatabaseAsync` calls it after `MigrateCacheAsync` and before
      `AccessSchema.CreateIfNotExistsSql`.
  - **Migration** (see *Flags*). **Deployment order:** with tasks 3 and 5, by the runbook.
  - Tests (`Kmg.Lumini.Platform.Access.Infrastructure.UnitTests`):
    - `AccessSchema_Name_IsAccess`
    - `Decide_WhenOnlyTheOldSchemaExists_RenamesIt`
    - `Decide_WhenOnlyTheNewSchemaExists_DoesNothing`
    - `Decide_WhenNeitherSchemaExists_DoesNothing`
    - `Decide_WhenBothSchemasExist_ThrowsNamingBothSchemas`
    - `AccessSchemaTests`' existing case, now expecting `access`.
  - Not in a unit test: the SQL. It is checked against a throwaway Postgres holding a
    `customer` schema built by today's migrations, and the task records the result.
  - **Checked 2026-10-07** on a throwaway `postgres:18.3`, running the service's own
    `MigrateDatabaseAsync`:
    - **Old state.** The startup from task 3's commit built `customer`, with 14 applied
      migrations and the seeded administrator, and a marker was written into `users`.
    - **First start of this code.** Only `access` and `cache` remain. The history holds the
      same 14 ids and nothing was applied again; the marker survived.
    - **Second start.** No-op.
    - **Both schemas.** With `customer` recreated beside `access`, the start fails, naming
      both.
    - **Fresh database.** It builds `access` directly, with all 14 migrations.
  - The migrations' raw SQL (`customer.users`, `customer.user_memberships`,
    `customer.user_roles`) also names the schema. It becomes `access.` with the literal, or a
    fresh database would fail on it.
- [x] 5. Delivery: Helm values, Secrets and the YAML pipelines say `access`, and each pipeline is scoped to its own service
  - `deploy/values/customer-dev.yaml` -> `access-dev.yaml`, with `envFromSecrets`
    `access-db`, `caller-token` and `access-admin`.
  - `platform-dev.yaml`: `Services__accessapi__http__0: "access:80"`.
  - `bootstrap-dev.yml`:
    - `accessSchema`;
    - the Secrets `access-db` (`ConnectionStrings__Access`) and `access-admin`;
    - `callerTokenAudience` `lumini:access`.
  - `pipelines/customer.yml` -> `access.yml` (release `access`, image `lumini/access`, the
    Access Api project) and `customer-ci.yml` -> `access-ci.yml`.
  - A new `customer-ci.yml` builds and tests the skeleton, with no CD file.
  - The `trigger.paths` and `testPaths` of `platform.yml`, `platform-ci.yml`, `access.yml`,
    `access-ci.yml` and `customer-ci.yml` are set as Outcome 4 says.
  - **Deployment order:** with tasks 3 and 4, by the runbook.
  - No unit test: a pipeline, a chart value and a Secret are not unit-testable
    (*Acceptance*).
- [x] 6. Terraform: an `access` service whose CD is moved from Customer's, a CI-only `customer`, and narrowed path filters
  - In `local.services`:
    - a new `access` entry has `pipeline_name = "Access"`, `access.yml`, `access-ci.yml` and
      Outcome 4's path filters;
    - `customer` keeps `ci_yaml = "pipelines/customer-ci.yml"`, has no `cd_yaml`, and has the
      skeleton's path filters.
  - `cd_yaml` becomes optional: `module.service_cd` iterates only over the entries that set
    it.
  - One `moved` block: `module.service_cd["customer"]` -> `module.service_cd["access"]`
    (Open question 4).
  - Platform's path filters narrow as Outcome 4 says.
  - **Checked by `terraform plan`** in the PR (*Acceptance*), before anything is applied.
- [x] 7. Close-out
  - The architecture docs and the other docs in the header, as the code now stands.
  - The PR description carries the *Cut-over in dev* runbook as a checklist.
  - The AppHost runs locally against a database created before this change: the schema is
    renamed, and sign-in and the Users page work. The result is recorded here.
  - **Checked 2026-10-07** on a copy of a developer's local Aspire database, in a throwaway
    container. The original was left untouched.
    - **The copy's state.** It was older than spec 013: `customer` with 13 migrations, 5
      users, `bff`, and no `cache`.
    - **First start.** The AppHost ran with `Lumini:UseDevDb` and the connections `access` and
      `bff`. Only `access`, `bff` and `cache` remain:
      - 14 migrations, 013's pending `DropCacheEntries` applied;
      - 5 users kept;
      - the cache migrated.
    - **Through the BFF over HTTP**, with the seeded administrator's configured password,
      applied to the copy:
      - sign-in -> must change password;
      - `/auth/change-password` -> 204;
      - `/api/users` -> 200, the active organization's users;
      - `/api/users/me` and `/api/organizations` -> 200;
      - `cache.entries` holds the authorization entries.
    - **Second start, on the moved copy.** A no-op, and the same calls answer the same way.
    - **Not checked:** the pages in a browser, the dev deployment and the terraform plan. The
      last two are runbook steps 2-5, after this PR.
  - The spec is archived and `Lumini.slnx` follows.

## Open questions

1. **How the data reaches the `access` schema.** - *Answered 2026-10-07: rename in place.*
   - As described under *Domain*. The data and the migration history are kept. The cost: the
     schema literal is edited in applied migrations, and there is a startup step outside EF.
   - **The precondition holds.** `ALTER SCHEMA ... RENAME` needs the schema's owner or a
     superuser. On dev, `bootstrap-dev.yml`'s `dbUser` (`lumini`) is the `POSTGRES_USER` of the
     StatefulSet in `deploy/postgres/postgres.dev.yaml`, so it is the superuser.
   - **Rejected:**
     - keeping the name `customer`, because the confusion this spec removes would stay in the
       database;
     - recreating, because every user, organization and role created by hand on dev would be
       lost.
2. **Does the Customer skeleton run and deploy?** - *Answered 2026-10-07: CI only.*
   - It is built and tested by its own PR gate (`customer-ci.yml`). It is not an AppHost
     resource, and it is not deployed.
   - `customer.yml` and `deploy/values/customer-dev.yaml` are deleted.
   - Terraform's `cd_yaml` becomes optional, so a service can have a CI pipeline without a CD
     one (Outcome 6).
   - **Rejected:**
     - no pipeline at all, because a broken skeleton would then go unnoticed until somebody
       builds the whole solution;
     - a deployed pod, which costs a pod and a Secret for nothing.
3. **Test projects for an empty skeleton.** - *Answered 2026-10-07: Domain and Application,
   now.*
   - **The risk the draft named does not exist.** The repo's tests run under VSTest
     (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`), not the Microsoft Testing
     Platform. A test project with no tests was run locally: it prints "No test is
     available" and exits 0.
   - In CI, `steps/dotnet-test.yml` fails only on a non-zero exit, and `PublishTestResults`
     has `failTaskOnMissingResultsFile: false`. An empty test project therefore passes the
     gate.
   - So `CLAUDE.md`'s rule is kept without an exception:
     - `Kmg.Lumini.Customer.Domain.UnitTests` exists with no test until the first aggregate;
     - `Kmg.Lumini.Customer.Application.UnitTests` pins the composition
       (`AddApplication_RegistersTheMediator`).
   - **Rejected:** no test projects. `CLAUDE.md` allows no exception for Domain and
     Application; the list in `08-Testing-Strategy.md` covers Api, Sdk and Infrastructure only.
4. **Pipeline history.** - *Answered 2026-10-07: kept, with `moved` blocks.*
   - **The draft was wrong that renaming the key must destroy the definitions.**
     `terraform/azure-devops/project/main.tf` already re-keys pipelines with `moved` blocks
     (`module.platform_pipeline`, `module.infra_pipeline`), and the name and YAML path update
     in place.
   - **Corrected while planning:** `moved` applies to the CD definition only.
     - Terraform refuses a `moved` whose `from` address is still declared ("Moved object
       still exists").
     - The key `customer` stays declared for the skeleton's CI, so
       `module.service_ci["customer"]` and its policy cannot be moved away.
   - So:
     - `moved` takes `module.service_cd["customer"]` to `["access"]`, since the skeleton has
       no CD. The deploy history goes with Access.
     - `module.service_ci["customer"]` ("Customer CI", `customer-ci.yml`) and its policy stay
       in place as the skeleton's gate, with new path filters. The runs of the old Customer CI
       stay listed under it.
     - Access's CI and its policy are new definitions. A PR gate's history is of little use
       to anyone, so nothing of value is lost.
   - `terraform plan` is checked before apply (*Acceptance*).
5. **The AppHost's dev-DB switch.** - *Answered 2026-10-07: renamed, the old key not read.*
   - The key is `Lumini:UseDevCustomerDb` today. An earlier draft of this question called it
     `Lumini:UseDevDb`.
   - It governs both connection strings, so it becomes `Lumini:UseDevDb`, and the AppHost
     reads only the new key.
   - Whoever set the old key in their local user-secrets sets the new one once. The PR says
     so.
   - **Rejected:** reading both keys for one release, which would be temporary code to remove
     later, for a switch that is only ever set by hand.

6. **Who cuts dev over.** - *Answered 2026-10-07 (review): a manual runbook* (*Cut-over in
   dev*).
   - **Rejected:** a step in the Access CD pipeline that uninstalls `customer`. It would not
     order Access before Platform, which run as separate pipelines, and after its first run
     it would be dead code.
   - **Also rejected:** pausing the CD pipelines around the merge. Terraform does not manage a
     pipeline's queue status, so a pause set by hand could be undone by the apply in the same
     merge. Removing the old release before the merge needs no pause.

Every question is answered.
