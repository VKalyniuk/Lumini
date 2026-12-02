# 015 - Subscriptions in the Customer service

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer (first aggregate, persistence, the gate, deployment), Platform.Access
  (catalog, seeded grant, the facts another service asks for, owning the cache writes),
  BuildingBlocks (Sdk catalog, cache reader port, Api caller authentication), Platform.Bff
  (proxy route, per-service token audience), Platform.Web (Subscriptions pages), Host
  (AppHost), deploy, pipelines, terraform
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md,
  docs/Architecture/02-Service-Architecture.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/06-Orchestration.md, docs/Architecture/07-CICD-Pipelines.md,
  docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/11-Authentication-and-Authorization.md; also updated:
  docs/Selfhosted/01-K3s-Deployment.md, pipelines/README.md, terraform/azure-devops/README.md

Tier 2: it crosses services (Customer, Access, the BFF, the web client), adds published SDK
surface on two services and changes a BuildingBlocks port, touches authorization (a catalog
entry, a seeded grant, the token's audience, the first service other than Access that runs the
gate), persistence shape (a new schema, a seeded-data migration) and deployment (a new
deployed service).

## Problem

**The Customer service holds nothing.** `src/Customer/` is the skeleton spec 014 left:
`ConfigureApplication.AddApplication` registers only MediatR,
`ConfigureInfrastructure.AddInfrastructure` returns the builder unchanged, `ICustomerApi` has
no resource deriving from it, and `Customer.Api/Program.cs` maps no endpoint. It is not an
AppHost resource (`06-Orchestration.md`) and is not deployed (`07-CICD-Pipelines.md`; only
`pipelines/customer-ci.yml` exists, and terraform's `customer` entry has no `cd_yaml`). There
is nowhere to record a subscription and no page to see one.

**No permission names a subscription.** The platform's one catalog is `EntityTypeAccess.All`
(`Platform.Access.Domain/Roles/EntityTypeAccess.cs`, ids 1-4), mirrored by `EntityType`
(`BuildingBlocks.Sdk/Authorization/EntityType.cs`). A subscription request has nothing to put
in `[RequiresPermission]`, and the seeded Platform Admin role (`Role.PlatformAdminId`, grants
seeded from `EntityTypeAccess.All` by `RoleAccessConfiguration`) holds nothing over it.

**No service other than Access can authorize.** `11-Authentication-and-Authorization.md`
(*What is not here*, first item) records what the first second service must bring:

- **The facts on a cache miss.** No resource answers a caller's context or an organization's
  ancestry to another service, and no `IUserContextSource` / `IOrganizationAncestrySource`
  adapter exists over one.
- **A token.** The BFF mints one audience for everything: `CallerTokenFactory.Mint` takes the
  audience from `CallerTokenOptions.Audience`, which is `lumini:access` in the AppHost
  (`callerTokenAudience`) and in the `caller-token` Secret (`pipelines/bootstrap-dev.yml`).
  The bearer validation is private to Access (`Platform.Access.Api/ConfigureApi.cs`,
  `AddCallerAuthentication`).
- **One writer.** "Only the owner of the authorization data writes these entries" is stated,
  not enforced: `UserContextProvider` and `OrganizationAncestry`
  (`BuildingBlocks.Application/Authorization/`) take `ICacheService` and call `SetAsync` on
  every miss. Any service composing the gate as it is becomes a writer.

**The schema name `customer` is held hostage.** Access runs `AccessSchemaMove.RunAsync`
(`Platform.Access.Infrastructure/AccessSchemaMove.cs`) on every start, and
`AccessSchemaMove.Decide(true, true)` throws when the schemas `customer` and `access` both
exist (`09-Persistence-and-CQRS.md`, *Moving a schema at startup*). A Customer service that
creates its own schema `customer` stops Access from starting on its next restart.

**The organization lives in another service.** Organizations are Access's
(`Platform.Access.Domain/Organizations/`). Customer has no table to put a foreign key on, and
`Platform.Access.Application/Organizations/Delete.cs` checks only Access's own dependents
(children, applications, memberships). There is no bus over which Customer could hear of a
deletion.

## Outcome

1. **A subscription exists.** `Subscription` is the Customer service's first aggregate: an id,
   the organization it belongs to (an Access organization id, held by value), and a name.
2. **It has a CRUD API.** `GET/POST /api/subscriptions` and `GET/PUT/DELETE
   /api/subscriptions/{id}` on `Customer.Api`, mediated, typed in `Customer.Sdk`
   (`ISubscriptionApi`), reachable through the BFF at the same paths.
3. **`Subscription` is a permission.** `EntityTypeAccess.Subscription` (id 5) and
   `EntityType.Subscription = 5`; `EntityTypeMirrorTests` still passes. The two queries need
   `Subscription` / `Read`, the three commands `Subscription` / `Write`.
4. **Platform Admin holds `Subscription` / `Write`.** A migrated database has the `role_access`
   row (`b1000000-0000-0000-0000-000000000001`, 5, `Write`). No other role changes. The role
   detail page shows the new type with no change of its own, because
   `GetEntityTypeAccessesQuery` reads `EntityTypeAccess.All`.
5. **Customer authorizes with the shared gate**, as Access does. Its `ITargetOrganizations`
   answers a subscription's organization; the caller's context and organization ancestries
   come from the shared cache and, on a miss, from Access.
6. **Only Access writes the authorization cache entries, and the types say so.** The gate's
   cache-reading classes depend on a read-only port, `ICacheReader`. Writing on a miss is a
   decorator around Access's own sources, so Customer composes no code that can write those
   entries (Open question 3).
7. **Each service accepts only tokens minted for it.** The BFF mints a proxied request's
   token with the audience of the cluster it is proxied to, `lumini:<cluster id>`
   (`lumini:access`, `lumini:customer`). Customer validates `lumini:customer`. Access validates
   `lumini:access` everywhere, and `lumini:customer` **only on the `authorization` resource**,
   because Customer forwards the token it received when it asks for facts (Open questions 1
   and 12). A `lumini:customer` token on any other Access route has no caller and answers 401.
   A failure to reach Access, or a token Access does not accept, answers 500 in Customer
   (Open question 11).
8. **The organization reference is checked through the gate.** A create naming an
   organization that does not exist or lies outside the caller's reach is refused (403, "Write
   access over Subscription is required"), because its ancestry is empty or not reached. No
   other existence check is made.
9. **The list follows the active organization.** `GetSubscriptionsQuery` returns the
   subscriptions whose organization is the caller's active organization itself, ordered by
   name then id, `TotalCount` counting the same set, an empty page with no active organization.
10. **Creates default to the active organization.** `CreateSubscriptionCommand.OrganizationId`
    is optional; null lands the subscription in the active organization; with no active
    organization the handler refuses with 403.
11. **Platform.Web has a Subscriptions list page and a detail page** under the entity-page
    rule in `CLAUDE.md` (*Pages*, below), and a "Subscriptions" entry in the navigation.
12. **It runs locally and in dev.** The AppHost runs `customerapi` against the `lumini`
    database under the connection name `customer`, schema `customer`, after `accessapi`; the
    BFF proxies `/api/subscriptions/**` to it. In dev, a `customer` Helm release is deployed by
    a `Customer` CD pipeline, and the BFF reaches it as `customer:80`.
13. **`AccessSchemaMove` is gone** (Open question 10). Access no longer looks at the schema
    `customer` at startup; `MigrateDatabaseAsync` goes from the cache migrations straight to
    `CREATE SCHEMA IF NOT EXISTS "access"` and the EF migrate.

## Out of scope

- **Anything a subscription holds beyond its name**: plan, period, status, users, limits. Each
  is a later spec.
- **Moving a subscription to another organization** (Open question 6: no).
- **Name uniqueness** (Open question 7: no).
- **Reacting to an organization's deletion.** Waits for the bus (Open question 4); until then
  its subscriptions are orphaned, as described under *Domain*, and recorded as a planned item
  in `11-...md`.
- **A database role of Customer's own**, and with it a `SELECT`-only grant on `cache`. Customer
  connects as the same database user as Access and the BFF, as every service does today. Once
  Customer composes only the reader for authorization entries (Outcome 6), the grant is
  defence in depth rather than the only guard, and it belongs with the spec that splits
  database users per service. Recorded as a planned item in `11-...md` (Open question 13).
- **An organization picker on the create page.** No create form in Platform.Web has one; the
  page states where the subscription is created, as the Applications page does.
- **Reach-scoped lists in Customer** (an `ICallerScope`). Nothing here lists across reach.
- **Asymmetric token signing.** The key stays symmetric and shared, so the audiences in
  Outcome 7 separate services by configuration, not by cryptography: any holder of the key
  can mint any audience.
- **The `Application` and `EntitySubTypeAccess` dimensions** of the permission tuple.

## Contracts

### Customer.Sdk (namespace `Kmg.Lumini.Customer.Sdk.Subscriptions`, client in `Kmg.Lumini.Customer.Sdk`)

```csharp
public record SubscriptionDto(Guid Id, Guid OrganizationId, string Name);

[RequiresPermission(EntityType.Subscription, AccessType.Read)]
public class GetSubscriptionsQuery : IPaginatedQuery<SubscriptionDto>
{ int Skip; int Take = 50; }                     // active organization only; no organization parameter

[RequiresPermission(EntityType.Subscription, AccessType.Read)]
public class GetSubscriptionByIdQuery : IQuery<SubscriptionDto?>, IScopedRequest
{ Guid Id; }

[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class CreateSubscriptionCommand : ICreateCommand, IOrganizationScopedRequest
{ Guid? OrganizationId; string Name; }           // returns the new id

[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class UpdateSubscriptionCommand : IUpdateCommand, IScopedRequest
{ Guid Id; string Name; }                        // rename only

[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class DeleteSubscriptionCommand : ICommand, IScopedRequest
{ Guid Id; }
```

`ISubscriptionApi : ICustomerApi`, `[RestResource(SubscriptionEndpoints.Resource)]`, shaped
like `IApplicationApi`, mapped in `Customer.Api/Endpoints/Subscriptions.cs` with
`MediateGet/Post/Put/Delete`:

| Method | Route | Contract | Refit result |
|---|---|---|---|
| GET | `/api/subscriptions` | `GetSubscriptionsQuery` | `Result<PaginatedList<SubscriptionDto>>` |
| GET | `/api/subscriptions/{id}` | `GetSubscriptionByIdQuery` | `Result<SubscriptionDto?>` |
| POST | `/api/subscriptions` | `CreateSubscriptionCommand` | `Result<Guid>` |
| PUT | `/api/subscriptions/{id}` | `UpdateSubscriptionCommand` | `Result` |
| DELETE | `/api/subscriptions/{id}` | `DeleteSubscriptionCommand` | `Result` |

### BuildingBlocks.Sdk

`EntityType.Subscription = 5`.

### BuildingBlocks.Application - the cache split (Open question 3)

```csharp
public interface ICacheReader                        // Caching/ICacheReader.cs
{ Task<T?> GetAsync<T>(string key, CancellationToken ct = default); }

public interface ICacheService : ICacheReader        // GetAsync moves up; SetAsync, RemoveAsync stay
{ ... }
```

- `UserContextProvider(ICallerIdentity, IUserContextSource, ICacheReader)` and
  `OrganizationAncestry(IOrganizationAncestrySource, ICacheReader)`: read, and on a miss ask the
  source; they write nothing. Their per-request memo and every other behaviour is unchanged.
- `AddPostgresCache` keeps `AddScoped<ICacheService, PostgresCacheService>()` and adds
  `ICacheReader` resolving the same scoped `ICacheService`.
- Every other `ICacheService` consumer is unchanged: the throttle in
  `Platform.Access.Application/Credentials/Verify.cs` and `CommitUnitOfWorkBehavior` keep the
  read-write port.

### Platform.Access.Application - the owner writes

Decorators in `Authorization/`, registered by `AddApplication` around the existing sources:

- `CachingUserContextSource(UserContextSource, ICacheService) : IUserContextSource` - loads, then
  writes `AuthorizationCacheKeys.Identity(issuer, subject)` and
  `AuthorizationCacheKeys.UserContext(userId, applicationId)` with
  `AuthorizationCacheKeys.BackstopLifetime`; writes nothing when the identity maps to no user.
- `CachingOrganizationAncestrySource(OrganizationAncestrySource, ICacheService) :
  IOrganizationAncestrySource` - loads, then writes a non-empty ancestry with no expiry; an
  empty one is not written.

The keys, the lifetimes and "an absent answer is never cached" are exactly today's; only the
class that writes them moves.

### Platform.Access.Sdk - the facts another service asks for

A new resource, `authorization`, **not** added to the BFF's route table, so a browser cannot
reach it - the same guarantee `credentials` and `active-organization` have, with the same
warning beside the route table that adding a route removes it:

| Method | Route | Contract | Answers |
|---|---|---|---|
| GET | `/api/authorization/me/context` | `GetCallerContextQuery` | `CallerContextDto` |
| GET | `/api/authorization/organizations/{id}/ancestry` | `GetOrganizationAncestryQuery` | `List<Guid>`, the organization first; empty when unknown |

```csharp
public record CallerContextDto(Guid UserId, Guid? ApplicationId, Guid? MembershipOrganizationId,
    IReadOnlyList<GrantDto> Grants);
public record GrantDto(int EntityTypeId, AccessType Access);    // BuildingBlocks.Sdk AccessType
```

- Both are `[NoPermissionRequired]` (Open question 2).
- `GetCallerContextQuery` answers only about the identity the token carries. Its handler reads
  through Access's `IUserContextProvider`, so a miss there fills the cache through
  `CachingUserContextSource`. An identity that maps to no user answers 403, as the provider
  does today.
- `GetOrganizationAncestryQuery` reads through Access's `IOrganizationAncestry`.
- `IAuthorizationApi : IAccessApi`, so `AddAccessSdk` registers it with the others.

### BuildingBlocks.Api - caller authentication

`AddCallerAuthentication(IConfiguration)` moves from `Platform.Access.Api/ConfigureApi.cs`
(private) to BuildingBlocks.Api (public), behaviour unchanged (`MapInboundClaims = false`, no
`AddAuthorization`), plus one setting: `CallerToken:AdditionalAudiences`, a list the bearer
handler accepts beside `CallerToken:Audience`. Access sets it to `lumini:customer`; Customer
sets none.

**An additional audience counts only where an endpoint accepts it** (Open question 12):

- `AcceptsAudienceAttribute(string audience)` - endpoint metadata, added with
  `.WithMetadata(...)` on a route group. Access puts `lumini:customer` on the `authorization`
  group and nowhere else.
- `HttpCallerIdentity.Current` returns `null` - no caller - when the token's `aud` is not
  `CallerToken:Audience` and the endpoint carries no `AcceptsAudienceAttribute` naming it. The
  gate then answers 401 inside the `Result` envelope, as for any request with no caller. It is
  decided in the caller-identity port rather than in a middleware, because a middleware
  refusal would be the bare 401 the SDK cannot read (`11-...md`, *Which claims carry it*).

### Platform.Bff

- **Route**: `customer-subscriptions` (`/api/subscriptions/{**catch-all}`) to a new cluster
  `customer` (`http://customerapi`), with the caller token transform like every route.
- **Audience per cluster**: `CallerTokenFactory.Mint(Session, string audience)`;
  `CallerTokenAudience.For(string clusterId)` returns `lumini:<cluster id>`;
  `CallerTokenAudience.ForRoute(RouteConfig)` is the audience of the route's cluster, and
  `CallerTokenAudience.ForSdk` is `For("access")`. `AddCallerToken` mints `ForRoute` of the
  proxied route; `CallerTokenHandler` (the BFF's own SDK calls to Access) mints `ForSdk`. `CallerTokenOptions.Audience` and the
  BFF's `CallerToken__Audience` go away.

### Platform.Web

References `Customer.Sdk`; `Program.cs` adds `AddCustomerSdk<SessionTokenHandler>(BaseAddress)`.
Pages are under *Pages* below.

## Domain

### `Subscription` (`Customer.Domain/Subscriptions/`)

`Subscription : AggregateRoot<SubscriptionId>`; `SubscriptionId` is a `readonly record struct`
over `Guid` with `New()`, as `ApplicationId` is.

1. **Created within an organization.** `Subscription.Create(Guid organizationId, string name)`.
   The organization is a plain `Guid` - Access's, and Customer owns no organization type.
   `Guid.Empty` is refused (`ArgumentException`).
2. **Name is required and bounded.** Trimmed, non-empty, at most `Subscription.NameMaxLength`
   (200). `Rename` to the same trimmed value is a no-op and raises nothing.
3. **The organization never changes** after creation.
4. **Deleting** calls `MarkDeleted()`, which raises the event; the handler removes the
   aggregate. Hard delete.
5. **Concurrent renames: the last write wins.** No concurrency token, as `Application` has none.

Events (`Customer.Domain/Subscriptions/Events/`): `SubscriptionCreatedDomainEvent` (id,
organization id, name), `SubscriptionRenamedDomainEvent` (id, old name, new name),
`SubscriptionDeletedDomainEvent` (id, organization id). Nothing handles them yet.

### The cross-service reference

- `customer.subscriptions.organization_id` is a `uuid` with an index and **no foreign key**: the
  referenced table is in another service's schema.
- **Existence is checked when the reference is made**, by the gate (Outcome 8). Nothing
  re-checks it afterwards.
- **An organization deleted in Access orphans its subscriptions** (Open question 4, accepted
  until the bus). `InvalidateOrganizationAncestry` removes the deleted organization's ancestry,
  which then resolves empty, so every scoped request on such a subscription is refused for want
  of permission, and no list shows it, because no active organization can be a deleted one. The
  rows stay until removed by hand or by the reaction the bus will carry.

### Customer application layer

- `ISubscriptionRepository : IRepository<Subscription, SubscriptionId>` and an `IReadDb`
  exposing `IQueryable<SubscriptionReadModel> Subscriptions`, declared in `Customer.Application`.
- `Subscriptions/Create.cs`: `OrganizationId ?? await callerContext.ActiveOrganizationAsync()`,
  null -> `ForbiddenException`; stages `Subscription.Create`; returns the id.
- `Subscriptions/Update.cs`, `Subscriptions/Delete.cs`: load by id; unknown ->
  `NotFoundException` (the gate refuses an unknown target first, so this answers only a race).
- `Subscriptions/Get.cs`: `OrganizationId == active`, ordered by `Name` then `Id` (names are not
  unique, so the id makes paging stable),
  `ToPaginatedListAsync`; no active organization -> empty page.
- `Subscriptions/GetById.cs`: the row or `null`.
- `Authorization/TargetOrganizations.cs`: `EntityType.Subscription` -> the subscription's
  organization, or none when it does not exist; any other entity type -> none.
- `ConfigureApplication.AddApplication` registers `AuthorizationBehavior`, `RequestAuthorizer`,
  `CallerContext`, `UserContextProvider`, `OrganizationAncestry` and `TargetOrganizations`, with
  the same comment as Access's about running ahead of `CommitUnitOfWorkBehavior`.

### Customer infrastructure

- `CustomerWriteDbContext` / `CustomerReadDbContext`, schema `customer` (`CustomerSchema.Name`,
  as `AccessSchema`), connection name `customer`; `AddPostgresCache("customer")`, which the
  write model requires.
- `SubscriptionConfiguration` (write), `SubscriptionReadModelConfiguration` (read): table
  `subscriptions` - `id`, `organization_id` (indexed), `name` (varchar 200).
- `CustomerWriteDbContextFactory : DesignTimeDbContextFactoryBase<CustomerWriteDbContext>`
  (`ConnectionStrings__customer`).
- `MigrateDatabaseAsync`: creates the schema `customer` if absent and runs Customer's own
  migrations. It does **not** apply the cache migrations - Access does, and Customer starts
  after Access.
- `SubscriptionRepository`.
- `AccessUserContextSource : IUserContextSource` and
  `AccessOrganizationAncestrySource : IOrganizationAncestrySource` over `IAuthorizationApi`.
  The context source maps `CallerContextDto` to `UserContext`, **drops grants whose id is not a
  defined `EntityType`** (as `IUserContextSource` requires), and returns `null` when Access
  answers 403 for an identity that maps to no user. **Any other answer - 401 for a token Access
  does not accept, a 5xx, no connection - throws `AuthorizationSourceUnavailableException`**
  (BuildingBlocks.Application). `ResponseDecorator` maps no status for it, so it answers 500
  with its generic message, like any unmapped exception; the exception's own message, naming
  Access's status, goes to the log. Never a 401 or 403 to the caller: a
  misconfigured audience must not read as "you may not" (Open question 11).
  `AccessOrganizationAncestrySource` does the same for every non-success answer.
- `ForwardCallerTokenHandler`: the `DelegatingHandler` on `AddAccessSdk`, which copies the
  inbound request's `Authorization` header onto the call to Access (Outcome 7). It reads
  `IHttpContextAccessor`, so `Customer.Infrastructure.csproj` gains
  `<FrameworkReference Include="Microsoft.AspNetCore.App" />`, as `Access.Infrastructure.csproj`
  has.
- **Cache entries of another shape.** Customer reads the `UserContext` Access wrote. If a
  deployment changes its shape and the two services run different versions, Customer reads a
  miss every time and asks Access until Access has written the new shape. Correct, only
  slower; the flush in the runbook ends it.

### Migrations

- **`AccessSchemaMove` is deleted** with its call in `MigrateDatabaseAsync` and
  `AccessSchemaMoveTests`. Precondition: every database Access runs against has already moved.
  Dev did when spec 014 was deployed. A local database still on a pre-014 schema `customer` is
  moved by starting Access once from the commit before this change - written into the PR. The
  migration files keep the schema `access` that spec 014 gave them.

- **Customer `AddSubscriptions`** - the first migration of `CustomerWriteDbContext`: creates
  `customer.subscriptions`. Reversible.
- **Access `AddSubscriptionEntityType`** - adding the catalog entry makes the `HasData` in
  `RoleAccessConfiguration` emit one `InsertData` into `access.role_access`. Reversible (`Down`
  deletes the row).
- **Cache flush.** A seeded grant changes, so the dev deployment truncates `cache.entries`
  (spec 013, Open question 2); otherwise the administrator's cached context lacks the grant for
  up to the 1-hour backstop. It is a step in the PR's deployment notes, not code.

## Pages

In `Platform.Web`, following `Pages/Applications.razor` and `Pages/ApplicationDetail.razor`,
under the list page, detail page and creates rules in `CLAUDE.md`:

- **`Pages/Subscriptions.razor`, `/subscriptions`** - the list page. It only lists: the
  subscriptions of the active organization (`GetSubscriptionsQuery`, `Take = 200` as the other
  list pages), one column, Name, ordered as the server answers. The subtitle names the active
  organization. A row opens `/subscriptions/{id}`. "New subscription" above the list opens
  `/subscriptions/new` and is shown only with `Subscription` / `Write`. No create form, no edit
  controls.
- **`Pages/SubscriptionDetail.razor`, `/subscriptions/new`, `/subscriptions/{id}`,
  `/subscriptions/{id}/edit`** - one page in three modes on `EntityPage` / `EntityPageModel`:
  - **View** shows the name read-only. "Edit" (from `EntityPage`) is shown only with
    `Subscription` / `Write`.
  - **Edit** has one field, Name. Save returns to the detail page and shows what was stored;
    Cancel discards without asking.
  - **Create** is the same form, empty, with "Created in <active organization>". It sends
    `OrganizationId = null`. Save goes to the new subscription's detail page; Cancel goes to
    the list.
  - **Delete** is a button in `Actions` outside edit mode, shown only with `Subscription` /
    `Write`, confirmed in a `Dialog` as `OrganizationDetail.razor` does; it returns to the list.
  - `/new` or `/{id}/edit` opened without `Subscription` / `Write` goes to the list or the
    detail page (`EntityPageModel.RedirectWithoutWrite`).
- **`Subscriptions/SubscriptionForm.cs`** - the name as typed; `FromSubscription`, `CanSave`
  (a non-blank name), `ToCreateCommand` (trimmed, no organization), `ToUpdateCommand`
  (trimmed).
- **`Subscriptions/SubscriptionMessages.cs`** - `ForList`, `ForRead` (403 and 404 read the same:
  "does not exist, or is not yours to see"), `ForSave`, `ForDelete` (the service's message when
  it sent one).
- **`Layout/NavMenu.razor`** - a "Subscriptions" link after "Roles".

Hiding is a convenience; the gate in Customer decides.

## Deployment

- **AppHost** (`AppHost.cs`): `customerDb` beside `accessDb` (`AddDatabase("customer",
  databaseName: "lumini")`, or `AddConnectionString("customer")` under `Lumini:UseDevDb`);
  `customerapi` with `WithReference(customerDb)`, `WithReference(accessApi)`,
  `WaitFor(accessApi)`, the caller token's issuer and key, `CallerToken__Audience =
  lumini:customer`. `accessapi` gains `CallerToken__AdditionalAudiences__0 = lumini:customer`.
  `platformbff` gains `WithReference(customerApi)` and loses `CallerToken__Audience`.
- **dev values**: new `deploy/values/customer-dev.yaml` (ingress off, `ASPNETCORE_ENVIRONMENT:
  Dev`, `CallerToken__Audience: lumini:customer`, `Services__accessapi__http__0: "access:80"`,
  `envFromSecrets: [customer-db, caller-token]`). `access-dev.yaml` gains
  `CallerToken__Audience: lumini:access` and the additional audience. `platform-dev.yaml` gains
  `Services__customerapi__http__0: "customer:80"`.
- **Secrets** (`pipelines/bootstrap-dev.yml`): a `customer-db` Secret
  (`ConnectionStrings__Customer`, `Search Path=customer`, the same password as `access-db`).
  `caller-token` keeps issuer and signing key and drops `CallerToken__Audience`, which moves
  into each service's overlay.
- **Pipelines**: new `pipelines/customer.yml`, the CD for the Customer image (`lumini/customer`,
  release `customer`), modelled on `access.yml`, testing `test/Customer`, `test/BuildingBlocks`
  and `test/Host`.
- **Path filters**, because two new project references cross service lines:
  - `Platform.Web -> Customer.Sdk`: Platform's PR filter (terraform) and `platform.yml`'s
    trigger add `src/Customer/Kmg.Lumini.Customer.Sdk/`.
  - `Customer.Infrastructure -> Platform.Access.Sdk`: Customer's PR filter and `customer.yml`'s
    trigger add `src/Platform/Kmg.Lumini.Platform.Access.Sdk/`.
- **Terraform** (`terraform/azure-devops/project/main.tf`): the `customer` entry gains
  `cd_yaml = "pipelines/customer.yml"` and the comment that called it undeployed goes.
- **Order on dev**, as the pipelines give it (corrected when the PR was opened; dev has no
  approval checks):
  1. The merge triggers `Azure DevOps` (terraform creates the `Customer` CD), `Access` and
     `Platform`. Their relative order does not matter.
  2. Once Access and Platform have deployed, queue `Bootstrap DEV`: `customer-db`, and the
     audience leaving `caller-token`. A pod of the old images that restarted in between
     would read no audience.
  3. Queue `Customer` by hand. A pipeline created after the push does not trigger on that
     push, so it cannot run before Access - which matters, because Access before this change
     refuses to start beside a `customer` schema.
  4. `TRUNCATE cache.entries`, or the administrator sees Subscriptions up to an hour late.

  Written into the PR as a runbook, as spec 014 did. `AuthState` reads the
  grants when the page loads, so a signed-in administrator sees Subscriptions after a reload.
- **Solution and docs.** `Kmg.Lumini.Customer.Infrastructure.UnitTests` is registered in
  `Lumini.slnx` under `/test/Customer/` and added to the exceptions list in
  `08-Testing-Strategy.md`. The texts that call Customer an empty, undeployed skeleton are
  rewritten: `01-Solution-Structure.md`, `06-Orchestration.md`, `07-CICD-Pipelines.md`,
  `08-Testing-Strategy.md`, the comments in `Customer.Api/Program.cs`,
  `ConfigureApplication.cs`, `ConfigureInfrastructure.cs`, `ICustomerApi.cs`,
  `Kmg.Lumini.Customer.Domain.csproj`, `Kmg.Lumini.Customer.Domain.UnitTests.csproj`,
  `pipelines/customer-ci.yml` and the `customer` entry in `terraform/azure-devops/project/main.tf`.
  The schema-move section of `09-Persistence-and-CQRS.md` is removed.

## Acceptance

```
Kmg.Lumini.Customer.Domain.UnitTests
- Create_WithOrganizationAndName_SetsBothAndRaisesSubscriptionCreated
- Create_TrimsTheName
- Create_WithEmptyOrWhitespaceName_Throws
- Create_WithNameLongerThanMax_Throws
- Create_WithEmptyOrganizationId_Throws
- Create_AssignsANewId
- Rename_WithANewName_ChangesItAndRaisesSubscriptionRenamed
- Rename_ToTheSameTrimmedName_IsANoOpAndRaisesNothing
- Rename_WithEmptyName_Throws
- Rename_WithNameLongerThanMax_Throws
- Rename_TrimsTheName
- MarkDeleted_RaisesSubscriptionDeleted

Kmg.Lumini.Customer.Application.UnitTests
- AddApplication_RegistersTheMediator                                   (exists)
- AddApplication_RegistersTheAuthorizationBehavior
- AddApplication_RegistersTheGateAndItsPorts
- Create_WithAnOrganization_StagesTheSubscriptionThere
- Create_WithNoOrganization_StagesItInTheActiveOrganization
- Create_WithNoOrganizationAndNoActiveOrganization_IsForbiddenAndStagesNothing
- Create_ReturnsTheNewId
- Update_RenamesTheSubscription
- Update_WithUnknownId_ThrowsNotFound
- Delete_RemovesTheSubscription
- Delete_WithUnknownId_ThrowsNotFound
- Get_ReturnsOnlyTheActiveOrganizationsSubscriptions
- Get_ExcludesSubscriptionsOfDescendantOrganizations
- Get_OrdersByNameThenId
- Get_PagesBySkipAndTakeAndCountsTheSameSet
- Get_WithNoActiveOrganization_ReturnsAnEmptyPage
- GetById_ReturnsTheSubscription
- GetById_WithUnknownId_ReturnsNull
- TargetOrganizations_ForASubscription_ResolvesItsOrganization
- TargetOrganizations_ForAnUnknownSubscription_ResolvesNone
- TargetOrganizations_ForAnotherEntityType_ResolvesNone
- SubscriptionContracts_DeclareReadForQueriesAndWriteForCommands
- Authorize_CreateInAnOrganizationWithNoAncestry_IsForbidden
- Authorize_CreateInAnOrganizationOutsideReach_IsForbidden
- Authorize_UpdateOfASubscriptionWhoseOrganizationWasDeleted_IsForbidden

Kmg.Lumini.Customer.Infrastructure.UnitTests                            (new project)
- CustomerSchema_Name_IsCustomer
- AddInfrastructure_WhenRegisteringWriteDbContext_StoresMigrationsHistoryInCustomerSchema
- AddInfrastructure_RegistersThePostgresCacheService
- AccessUserContextSource_MapsTheContextAndItsGrants
- AccessUserContextSource_DropsGrantsOfUnknownEntityTypes
- AccessUserContextSource_WhenAccessAnswersForbidden_ReturnsNull
- AccessUserContextSource_WhenAccessAnswersUnauthorized_ThrowsSourceUnavailable
- AccessUserContextSource_WhenAccessFailsOtherwise_ThrowsSourceUnavailable
- AccessOrganizationAncestrySource_ReturnsTheAncestryAsAnswered
- AccessOrganizationAncestrySource_ForAnUnknownOrganization_ReturnsEmpty
- AccessOrganizationAncestrySource_WhenAccessFails_ThrowsSourceUnavailable
- ForwardCallerTokenHandler_CopiesTheInboundAuthorizationHeader
- ForwardCallerTokenHandler_WithNoInboundHeader_SendsNone

Kmg.Lumini.BuildingBlocks.Application.UnitTests
- GetAsync_OnACacheMiss_ReturnsTheSourcesContext                         (replaces ..._AsksTheSourceAndStoresBothEntries)
- GetAsync_WhenTheSourceFindsNoUser_ThrowsForbidden                     (replaces ..._ThrowsForbiddenAndCachesNothing)
- AncestryOf_OnACacheMiss_ReturnsTheSourcesAnswer                       (replaces ..._StoresTheAnswerWithNoExpiry)
  GetAsync_OnACacheMiss_StoresBothEntriesWithTheBackstopLifetime and
  AncestryOf_WhenTheSourceAnswersEmpty_CachesNothing move to Access's decorator tests below;
  every other UserContextProviderTests / OrganizationAncestryTests test keeps its name and verdict.

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- AddPostgresCache_ResolvesTheReaderAsTheScopedService

Kmg.Lumini.BuildingBlocks.Api.UnitTests
- AddCallerAuthentication_ValidatesTheConfiguredAudience
- AddCallerAuthentication_AlsoAcceptsTheAdditionalAudiences
- AddCallerAuthentication_WithNoAdditionalAudiences_AcceptsOnlyItsOwn
- AddCallerAuthentication_DoesNotMapInboundClaims
- Current_WithTheOwnAudience_ReturnsTheCaller
- Current_WithAnAdditionalAudienceOnAnEndpointAcceptingIt_ReturnsTheCaller
- Current_WithAnAdditionalAudienceOnAnEndpointNotAcceptingIt_ReturnsNull
- ResponseDecorator_AuthorizationSourceUnavailable_Answers500

Kmg.Lumini.Platform.Access.Domain.UnitTests
- All_ContainsTheFiveHardcodedTypesWithStableIds                        (renamed from ...TheFour...)
- FromId_WithKnownId_ReturnsTheType                                     (gains (5, "Subscription"))

Kmg.Lumini.Platform.Access.Application.UnitTests
- EntityType_InBuildingBlocksSdk_MatchesTheDomainCatalogByIdAndName     (exists, must still pass)
- Handle_ReturnsTheHardcodedCatalog                                      (exists, gains Subscription)
- CachingUserContextSource_OnALoad_StoresBothEntriesWithTheBackstopLifetime
- CachingUserContextSource_WhenTheIdentityMapsToNoUser_StoresNothing
- CachingOrganizationAncestrySource_WithAKnownOrganization_StoresTheAncestryWithNoExpiry
- CachingOrganizationAncestrySource_WithAnUnknownOrganization_StoresNothing
- AddApplication_DecoratesBothSourcesWithTheCache
- GetCallerContext_ReturnsTheCallersContext
- GetCallerContext_WhenTheIdentityMapsToNoUser_IsForbidden
- GetOrganizationAncestry_ReturnsTheAncestryOrganizationFirst
- GetOrganizationAncestry_ForAnUnknownOrganization_ReturnsEmpty
- AuthorizationContracts_RequireNoPermission

Kmg.Lumini.Platform.Access.Infrastructure.UnitTests (removed)
- Decide_* in AccessSchemaMoveTests                                    (deleted with AccessSchemaMove)

Kmg.Lumini.Platform.Access.Infrastructure.UnitTests
- Seed_PlatformAdmin_HoldsWriteOnEveryCatalogType

Kmg.Lumini.Platform.Bff.UnitTests
- CallerTokenAudience_For_IsLuminiColonTheClusterId
- CallerTokenAudience_ForAProxiedRoute_IsThatRoutesCluster
- CallerTokenAudience_ForTheBffsOwnSdkCalls_IsAccess
- MintedToken_CarriesTheAudienceItWasMintedFor
  (the existing CallerTokenFactoryTests keep their names and verdicts, minting for "access")
- ProxyRoutes_EveryRoute_TargetsTheClusterItsKeyNames             (replaces ..._TargetsTheAccessCluster)
- ProxyRoutes_Subscriptions_GoToTheCustomerCluster
- ProxyRoutes_NoRoute_ReachesAnUnproxiedResource

Kmg.Lumini.Platform.Web.UnitTests
- FromSubscription_Always_CopiesTheName
- ToCreateCommand_Always_NamesNoOrganization
- ToCreateCommand_Always_TrimsTheName
- ToUpdateCommand_Always_TrimsTheName
- CanSave_WithABlankName_IsFalse
- CanSave_WithAName_IsTrue
- ForList_Forbidden_SaysTheCallerMayNotSeeSubscriptions
- ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded
- ForRead_ForbiddenOrNotFound_DoesNotSayWhich
- ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded
- ForSave_WithAServiceMessage_ShowsIt
- ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved
- ForDelete_WithAServiceMessage_ShowsIt
- ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted
```

No unit test covers, by the testing strategy:

- `Customer.Api` and the `authorization` endpoints: declarative endpoint classes, as in Access.
- The Razor pages themselves: Platform.Web tests its plain-C# form and message classes, not
  rendered markup (`08-Testing-Strategy.md`).
- The AppHost, the Helm values, the pipelines and terraform: configuration. The BFF's route
  table is the exception: `ProxyRoutesTests` already reads it from the `appsettings.json` the
  project reference copies, so the new route and `authorization` staying out of it are pinned
  there (corrected while implementing task 14; the review had missed that test).
- The SQL: the migrations, the repository, the HTTP call to Access - the integration tier.

They are checked by hand before the PR, under the AppHost and then on dev, as the seeded
administrator: the Subscriptions page lists the active organization's subscriptions; create,
view, rename and delete one; a create through the API naming an unknown organization answers
403; a second organization's subscriptions are not listed after switching away from it; a
user without `Subscription` grants sees no "New", "Edit" or "Delete". `terraform plan` shows
only the new CD definition and the changed path filters.

## Plan

Six slices, inside out. Every task builds and is green on its own; the system keeps working
between any two of them, because nothing runs Customer until slice 5 wires it in.

1. **Access and BuildingBlocks first (tasks 1-6).** The catalog and its seeded grant, the cache
   split with Access as the only writer, the schema-move removal, caller authentication in
   BuildingBlocks.Api, the `authorization` resource, and the BFF's per-cluster audience. Each
   leaves Access and the BFF behaving as today for every existing caller.
2. **Customer domain and contracts (tasks 7-8).**
3. **Customer application (tasks 9-10)**: the handlers, then the gate and its ports.
4. **Customer infrastructure and API (tasks 11-13)**: persistence, the remote sources, the
   endpoints. Customer becomes runnable at the end of task 13.
5. **Wiring and UI (tasks 14-15)**: AppHost and BFF route, then the Platform.Web pages.
6. **Deployment (task 16).**

The architecture documents are folded in by `/implement`'s close-out, not by a task; the
deployment READMEs travel with task 16, and code comments that call Customer a skeleton are
rewritten by the task that touches their file.

**Flags**

| Task | Migration | Published SDK contract | Deployment order |
|---|---|---|---|
| 1 | Access `AddSubscriptionEntityType` | `EntityType` gains a member (additive) | flush `cache.entries` after Access deploys |
| 2 | - | `ICacheService` loses `GetAsync` to its new base `ICacheReader` (source-compatible) | - |
| 3 | - (removes a startup step) | - | dev must already be on `access` - it is since spec 014 |
| 5 | - | `Platform.Access.Sdk` gains `IAuthorizationApi` (additive) | - |
| 6 | - | - | none alone: the BFF still mints `lumini:access` for the only cluster |
| 8 | - | `Customer.Sdk` gains `ISubscriptionApi` (new) | - |
| 11 | Customer `AddSubscriptions` | - | - |
| 16 | - | - | Access, then `bootstrap-dev`, then Customer, then the BFF, then the flush (*Deployment*) |

## Tasks

- [x] 1. **Subscription is a catalog entry and Platform Admin holds Write on it.**
  `EntityType.Subscription = 5`, `EntityTypeAccess.Subscription`, and the Access migration
  `AddSubscriptionEntityType` in the same commit - EF refuses to migrate a model with pending
  changes, so the `HasData` change cannot land without it. *Migration; SDK addition; cache
  flush on deploy.* Tests: `All_ContainsTheFiveHardcodedTypesWithStableIds` (renamed),
  `FromId_WithKnownId_ReturnsTheType` (gains 5), `Handle_ReturnsTheHardcodedCatalog` (gains
  Subscription), `EntityType_InBuildingBlocksSdk_MatchesTheDomainCatalogByIdAndName` (still
  passes), `Seed_PlatformAdmin_HoldsWriteOnEveryCatalogType`.
- [x] 2. **Only Access writes authorization cache entries.** `ICacheReader` /
  `ICacheService : ICacheReader`; `UserContextProvider` and `OrganizationAncestry` take the
  reader; `AddPostgresCache` resolves the reader as the scoped service;
  `CachingUserContextSource` and `CachingOrganizationAncestrySource` decorate Access's sources
  in its `AddApplication`. One commit, so Access never runs without writing. Tests:
  `GetAsync_OnACacheMiss_ReturnsTheSourcesContext`, `GetAsync_WhenTheSourceFindsNoUser_ThrowsForbidden`,
  `AncestryOf_OnACacheMiss_ReturnsTheSourcesAnswer` (the three replacements);
  `GetAsync_OnACacheMiss_StoresBothEntriesWithTheBackstopLifetime` and
  `AncestryOf_WhenTheSourceAnswersEmpty_CachesNothing` are deleted from BuildingBlocks, their
  assertions carried by the decorator tests below;
  `AddPostgresCache_ResolvesTheReaderAsTheScopedService`,
  `CachingUserContextSource_OnALoad_StoresBothEntriesWithTheBackstopLifetime`,
  `CachingUserContextSource_WhenTheIdentityMapsToNoUser_StoresNothing`,
  `CachingOrganizationAncestrySource_WithAKnownOrganization_StoresTheAncestryWithNoExpiry`,
  `CachingOrganizationAncestrySource_WithAnUnknownOrganization_StoresNothing`,
  `AddApplication_DecoratesBothSourcesWithTheCache`.
- [x] 3. **Delete `AccessSchemaMove`**, its call in `MigrateDatabaseAsync` and
  `AccessSchemaMoveTests` (the `Decide_*` tests go with it). *Deploy precondition: every
  database already on `access`.*
- [x] 4. **Caller authentication lives in BuildingBlocks.Api.** `AddCallerAuthentication` with
  `CallerToken:AdditionalAudiences`, `AcceptsAudienceAttribute`, and `HttpCallerIdentity`
  returning no caller for an additional audience on an endpoint that does not accept it;
  Access's `ConfigureApi` calls the moved extension and configures no additional audience yet.
  Tests: `AddCallerAuthentication_ValidatesTheConfiguredAudience`,
  `AddCallerAuthentication_AlsoAcceptsTheAdditionalAudiences`,
  `AddCallerAuthentication_WithNoAdditionalAudiences_AcceptsOnlyItsOwn`,
  `AddCallerAuthentication_DoesNotMapInboundClaims`, `Current_WithTheOwnAudience_ReturnsTheCaller`,
  `Current_WithAnAdditionalAudienceOnAnEndpointAcceptingIt_ReturnsTheCaller`,
  `Current_WithAnAdditionalAudienceOnAnEndpointNotAcceptingIt_ReturnsNull`.
- [x] 5. **Access answers the facts another service asks for.** `IAuthorizationApi`,
  `GetCallerContextQuery`, `GetOrganizationAncestryQuery`, `CallerContextDto`, `GrantDto`, their
  handlers, and `Endpoints/Authorization.cs` with `AcceptsAudienceAttribute("lumini:customer")`
  on the group; a comment beside the BFF's route table that `authorization` must stay out of
  it. *SDK addition.* Tests: `GetCallerContext_ReturnsTheCallersContext`,
  `GetCallerContext_WhenTheIdentityMapsToNoUser_IsForbidden`,
  `GetOrganizationAncestry_ReturnsTheAncestryOrganizationFirst`,
  `GetOrganizationAncestry_ForAnUnknownOrganization_ReturnsEmpty`,
  `AuthorizationContracts_RequireNoPermission`.
- [x] 6. **The BFF mints the audience of the cluster a request goes to.** `CallerTokenAudience`
  (`For`, `ForRoute`, `ForSdk`), `CallerTokenFactory.Mint(Session, string audience)`,
  `AddCallerToken` and `CallerTokenHandler` using them; `CallerTokenOptions.Audience` and the
  AppHost's BFF `CallerToken__Audience` removed. Tests:
  `CallerTokenAudience_For_IsLuminiColonTheClusterId`,
  `CallerTokenAudience_ForAProxiedRoute_IsThatRoutesCluster`,
  `CallerTokenAudience_ForTheBffsOwnSdkCalls_IsAccess`,
  `MintedToken_CarriesTheAudienceItWasMintedFor`; the existing `CallerTokenFactoryTests` mint
  for `access` and keep their verdicts.
- [x] 7. **The `Subscription` aggregate.** `SubscriptionId`, `Subscription` (`Create`, `Rename`,
  `MarkDeleted`), the three events; the domain csproj comment stops calling it empty. Tests:
  `Create_WithOrganizationAndName_SetsBothAndRaisesSubscriptionCreated`, `Create_TrimsTheName`,
  `Create_WithEmptyOrWhitespaceName_Throws`, `Create_WithNameLongerThanMax_Throws`,
  `Create_WithEmptyOrganizationId_Throws`, `Create_AssignsANewId`,
  `Rename_WithANewName_ChangesItAndRaisesSubscriptionRenamed`,
  `Rename_ToTheSameTrimmedName_IsANoOpAndRaisesNothing`, `Rename_WithEmptyName_Throws`,
  `Rename_WithNameLongerThanMax_Throws`, `Rename_TrimsTheName`,
  `MarkDeleted_RaisesSubscriptionDeleted`.
- [x] 8. **The subscription contracts.** `SubscriptionDto`, the two queries, the three
  commands, `ISubscriptionApi`, `SubscriptionEndpoints`; `ICustomerApi`'s comment updated.
  *New published SDK.* Test: `SubscriptionContracts_DeclareReadForQueriesAndWriteForCommands`.
- [x] 9. **The subscription handlers.** `IReadDb`, `SubscriptionReadModel`,
  `ISubscriptionRepository`, `Subscriptions/{Create,Update,Delete,Get,GetById}.cs`. Tests:
  `Create_WithAnOrganization_StagesTheSubscriptionThere`,
  `Create_WithNoOrganization_StagesItInTheActiveOrganization`,
  `Create_WithNoOrganizationAndNoActiveOrganization_IsForbiddenAndStagesNothing`,
  `Create_ReturnsTheNewId`, `Update_RenamesTheSubscription`, `Update_WithUnknownId_ThrowsNotFound`,
  `Delete_RemovesTheSubscription`, `Delete_WithUnknownId_ThrowsNotFound`,
  `Get_ReturnsOnlyTheActiveOrganizationsSubscriptions`,
  `Get_ExcludesSubscriptionsOfDescendantOrganizations`, `Get_OrdersByNameThenId`,
  `Get_PagesBySkipAndTakeAndCountsTheSameSet`, `Get_WithNoActiveOrganization_ReturnsAnEmptyPage`,
  `GetById_ReturnsTheSubscription`, `GetById_WithUnknownId_ReturnsNull`.
- [x] 10. **Customer runs the gate.** `Authorization/TargetOrganizations.cs`, and
  `AddApplication` registering `AuthorizationBehavior`, `RequestAuthorizer`, `CallerContext`,
  `UserContextProvider`, `OrganizationAncestry` and `TargetOrganizations`; its comment updated.
  The two sources are registered by task 12, so Customer is composable but not runnable until
  then - nothing runs it before task 14. Tests: `AddApplication_RegistersTheMediator` (still
  passes), `AddApplication_RegistersTheAuthorizationBehavior`,
  `AddApplication_RegistersTheGateAndItsPorts`,
  `TargetOrganizations_ForASubscription_ResolvesItsOrganization`,
  `TargetOrganizations_ForAnUnknownSubscription_ResolvesNone`,
  `TargetOrganizations_ForAnotherEntityType_ResolvesNone`,
  `Authorize_CreateInAnOrganizationWithNoAncestry_IsForbidden`,
  `Authorize_CreateInAnOrganizationOutsideReach_IsForbidden`,
  `Authorize_UpdateOfASubscriptionWhoseOrganizationWasDeleted_IsForbidden`.
- [x] 11. **Customer persists subscriptions.** `CustomerSchema`, the write and read contexts,
  both configurations, `SubscriptionRepository`, `CustomerWriteDbContextFactory`,
  `AddInfrastructure` (contexts, `AddPostgresCache("customer")`), `MigrateDatabaseAsync`, the
  migration `AddSubscriptions`; the new project `Kmg.Lumini.Customer.Infrastructure.UnitTests`,
  registered in `Lumini.slnx` under `/test/Customer/`. *Migration.* Tests:
  `CustomerSchema_Name_IsCustomer`,
  `AddInfrastructure_WhenRegisteringWriteDbContext_StoresMigrationsHistoryInCustomerSchema`,
  `AddInfrastructure_RegistersThePostgresCacheService`.
- [x] 12. **Customer asks Access on a cache miss.** `AuthorizationSourceUnavailableException`
  (BuildingBlocks.Application), `AccessUserContextSource`, `AccessOrganizationAncestrySource`,
  `ForwardCallerTokenHandler`, `AddAccessSdk<ForwardCallerTokenHandler>("http://accessapi")`, the
  project reference to `Platform.Access.Sdk` and the ASP.NET framework reference. Tests:
  `AccessUserContextSource_MapsTheContextAndItsGrants`,
  `AccessUserContextSource_DropsGrantsOfUnknownEntityTypes`,
  `AccessUserContextSource_WhenAccessAnswersForbidden_ReturnsNull`,
  `AccessUserContextSource_WhenAccessAnswersUnauthorized_ThrowsSourceUnavailable`,
  `AccessUserContextSource_WhenAccessFailsOtherwise_ThrowsSourceUnavailable`,
  `AccessOrganizationAncestrySource_ReturnsTheAncestryAsAnswered`,
  `AccessOrganizationAncestrySource_ForAnUnknownOrganization_ReturnsEmpty`,
  `AccessOrganizationAncestrySource_WhenAccessFails_ThrowsSourceUnavailable`,
  `ForwardCallerTokenHandler_CopiesTheInboundAuthorizationHeader`,
  `ForwardCallerTokenHandler_WithNoInboundHeader_SendsNone`,
  `ResponseDecorator_AuthorizationSourceUnavailable_Answers500`.
- [x] 13. **Customer's API.** `Endpoints/Subscriptions.cs`, `AddCallerAuthentication` in
  `ConfigureApi`, `MigrateDatabaseAsync` in `Program.cs`, whose skeleton comment goes. No unit
  test: declarative endpoint wiring (*Acceptance*).
- [x] 14. **Customer runs under the AppHost behind the BFF.** `customerDb` and `customerapi`
  (after `accessapi`, audience `lumini:customer`), `accessapi`'s additional audience, the BFF's
  reference, route `customer-subscriptions` and cluster `customer`. Tests:
  `ProxyRoutes_EveryRoute_TargetsTheClusterItsKeyNames` (replaces
  `ProxyRoutes_EveryRoute_TargetsTheAccessCluster`, whose rule this change ends),
  `ProxyRoutes_Subscriptions_GoToTheCustomerCluster`, `ProxyRoutes_NoRoute_ReachesAnUnproxiedResource`.
  Checked by hand: the API steps listed under *Acceptance*.
- [x] 15. **Subscriptions pages in Platform.Web.** The `Customer.Sdk` reference and
  `AddCustomerSdk`, `SubscriptionForm`, `SubscriptionMessages`, `Pages/Subscriptions.razor`,
  `Pages/SubscriptionDetail.razor`, the nav link. Tests: `FromSubscription_Always_CopiesTheName`,
  `ToCreateCommand_Always_NamesNoOrganization`, `ToCreateCommand_Always_TrimsTheName`,
  `ToUpdateCommand_Always_TrimsTheName`, `CanSave_WithABlankName_IsFalse`,
  `CanSave_WithAName_IsTrue`, `ForList_Forbidden_SaysTheCallerMayNotSeeSubscriptions`,
  `ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded`, `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`,
  `ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded`, `ForSave_WithAServiceMessage_ShowsIt`,
  `ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved`, `ForDelete_WithAServiceMessage_ShowsIt`,
  `ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted`. Checked by hand: the page steps
  under *Acceptance*.
- [x] 16. **Customer deploys to dev.** `pipelines/customer.yml`, `deploy/values/customer-dev.yaml`,
  the audience in `access-dev.yaml` (with the additional one) and the discovery mapping in
  `platform-dev.yaml`, the `customer-db` Secret and the audience leaving `caller-token` in
  `bootstrap-dev.yml`, terraform's `cd_yaml` and both path-filter additions, `platform.yml`'s
  trigger, `customer-ci.yml`'s comment, and `docs/Selfhosted/01-K3s-Deployment.md`,
  `pipelines/README.md`, `terraform/azure-devops/README.md`. *Deployment order as under
  Deployment; `terraform plan` checked before apply.* No unit test: configuration.

## Open questions

1. **Which token Customer accepts, and which it presents to Access on a miss.** - *Answered
   2026-10-07: an audience per service, minted per destination by the BFF.*
   - The BFF mints `lumini:<cluster id>` for a proxied request; Customer validates
     `lumini:customer`; Access validates `lumini:access` and also `lumini:customer`, because
     Customer forwards the token it received (Outcome 7).
   - **Rejected:** one audience for every service, under which a token minted for one is
     accepted by all; and a service identity, which does not exist and is a spec of its own.
   - The key stays symmetric, so the separation is by configuration (*Out of scope*).
2. **Guarding the `authorization` resource.** - *Answered 2026-10-07: `[NoPermissionRequired]`,
   reachable service-to-service only.* Requiring reach for the ancestry would break the gate's
   use of it for targets outside reach, which must resolve so that they can be refused. The
   resource stays out of the BFF's route table, and that guarantee is written beside the table.
3. **How Customer avoids writing the cache.** - *Answered 2026-10-07: split the cache port into
   a reader and a read-write service.*
   - `ICacheReader` holds `GetAsync`; `ICacheService : ICacheReader` adds `SetAsync` and
     `RemoveAsync`. The gate's `UserContextProvider` and `OrganizationAncestry` take only the
     reader, and the write on a miss moves into Access as `CachingUserContextSource` and
     `CachingOrganizationAncestrySource`. "Only the owner writes" is then a property of what each
     service composes, not a sentence in a document.
   - Customer still has `ICacheService` registered, because `CommitUnitOfWorkBehavior` removes
     queued keys after a commit; Customer queues none.
   - **Rejected:** a write-on-miss flag on the two classes - it would keep the writing code in
     every service and leave the rule to a boolean; and Customer as a second writer of
     identical values, which a later `SELECT`-only grant would break.
4. **Subscriptions of a deleted organization.** - *Answered 2026-10-07: accepted until the bus,
   which is coming.* They are orphaned as described under *Domain*. When the bus exists,
   Customer reacts to the organization's deletion; that reaction is that spec's, and the gap is
   recorded as a planned item in `11-...md`.
5. **Is Customer deployed to dev in this spec?** - *Answered 2026-10-07: yes* (*Deployment*).
   Spec 014's "CI only" was for an empty skeleton; an API the BFF proxies would answer 502
   without it.
6. **Can a subscription move to another organization?** - *Answered 2026-10-07: no.* The
   organization is fixed at creation.
7. **Is a subscription's name unique within its organization?** - *Answered 2026-10-07: no*, as
   for roles and applications.
8. **Is the new permission a single `Subscription` entity type?** - *Answered 2026-10-07: yes.*
   One catalog entry, `Read` and `Write` from the existing ladder, no sub-type. Only Platform
   Admin is seeded with it.
9. **Pages in Platform.Web.** - *Decided 2026-10-07: in this spec.* A list page and a detail
   page under every rule `CLAUDE.md` sets for them (*Pages*). Earlier drafts left the UI out.

10. **The schema-name collision with `AccessSchemaMove`.** - *Answered 2026-10-07 (review):
    delete `AccessSchemaMove`.* Spec 014 is deployed and dev has moved, so the step is dead
    code that now stands in the way.
    - **Rejected:** another schema name for Customer, which breaks "the schema is named after
      its service"; and a `Decide` that looks inside `customer` for Access's migration
      history, which makes Access's startup depend on the contents of another service's schema.
11. **What the caller sees when Customer cannot get the facts from Access.** - *Answered
    2026-10-07 (review): 500.* It is a platform failure, not a refusal. Answering 403 would make
    a misconfigured audience look like a working fail-closed system - the trap
    `MapInboundClaims = false` exists to avoid.
12. **Where Access accepts `lumini:customer`.** - *Answered 2026-10-07 (review): on the
    `authorization` resource only.* A token minted for Customer opens nothing else in Access.
    **Rejected:** one list of valid audiences for every route, under which Customer - or
    whoever took it over - could call any Access route as the user.
13. **A database role of Customer's own.** - *Answered 2026-10-07 (review): no.* Only the
    `Subscription` permission and Platform Admin's `Write` on it. Customer connects as the
    same user as Access and the BFF.

Every question is answered.
