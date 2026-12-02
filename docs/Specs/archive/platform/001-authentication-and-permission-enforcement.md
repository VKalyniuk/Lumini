# 001 - Authentication and permission enforcement

- **Status:** Implemented
- **Tier:** 2 - crosses `Customer.Domain` through `Platform.Web`, changes persistence shape, and is authentication
- **Services:** Customer, Platform.Bff, Platform.Web
- **Architecture docs:** `docs/Architecture/05-BFF-Topology.md`, `docs/Architecture/10-Roles-and-Access.md`, `docs/Architecture/04-Api-Endpoints.md`, `docs/Architecture/09-Persistence-and-CQRS.md`

## Problem

Nothing in this repo authenticates anybody. `AddAuthentication`, `AddAuthorization`,
`RequireAuthorization` and `[Authorize]` appear nowhere in `src/`.

`Platform.Bff/Program.cs` is three mappings - `MapStaticAssets`, `MapReverseProxy`,
`MapFallbackToFile` - and its `appsettings.json` routes `/api/users`,
`/api/organizations`, `/api/applications` and `/api/roles` to the `customer` cluster.
Anything that reaches the BFF is proxied to the Customer API unchecked, and dev is already
deployed to k3s.

The permission model is half-built, and the missing half is the middle:

| Piece | State |
|---|---|
| `Role` aggregate, `RoleAccess` grants, `EntityTypeAccess` catalog, `AccessType` ladder | built |
| Seeded `Platform Admin` role with Write on all four entity types | built |
| `User` aggregate | `Customer.Domain/Users/User.cs` carries a `Name` and nothing else |
| User to identity | does not exist |
| User to organization | does not exist |
| User to role | does not exist - no type, no table, no command |
| Enforcement | does not exist |

So the four grants on the seeded `Platform Admin` role cannot be held by anyone, and no
code path consults a grant.

There is no enforcement seam in use either. `EndpointExtensions.MediateGet/Post/Put/Delete`
return `RouteHandlerBuilder`, so `.RequireAuthorization(...)` is chainable at the call
sites in `Customer.Api/Endpoints/*.cs`, but no call site does it. On the application side
the only registered `IPipelineBehavior` is
`BuildingBlocks.Infrastructure/Persistence/CommitUnitOfWorkBehavior.cs`.

Finally, the stated model and the built model disagree. `CLAUDE.md` says the primary
authorization unit is the tuple (`Application`, `EntityTypeAccess`, `EntitySubTypeAccess?`,
`AccessType`). `RoleAccess` persists `(RoleId, EntityTypeAccessId, Access)`. Two of the
four dimensions have no representation in the code at all. See question 3.

## Outcome

*At closeout: outcomes 3 to 8 are delivered. Outcomes 1 and 2 are **not**, and were never
going to be — they describe the BFF, and the BFF half moved to spec 002 when question 1 was
answered and the scope was split along the seam. They are left here as written rather than
quietly edited, because the honest record is that this spec's outcomes were set before its
scope was cut, and two of them ended up on the other side of the cut.*

1. ➡️ **Spec 002.** A request to `/api/*` through the BFF without a valid session is refused
   at the BFF and never reaches a service.
2. ➡️ **Spec 002.** A request with a valid session arrives at the Customer API carrying a
   caller identity the service can resolve to a `User`, and no service token is ever present
   in the browser. *(The service side — validating the token and resolving the identity to a
   user — is built; nothing mints the token yet.)*
3. Every mediated endpoint in `Customer.Api/Endpoints/` declares the
   (`EntityTypeAccess`, `AccessType`) it requires. A caller without it is refused and the
   handler does not run.
4. A `User` can be assigned roles and have them removed. Effective access is the union over
   the user's assigned roles, taking the highest `AccessType` per entity type, with `Write`
   implying `Read` per the ladder in `10-Roles-and-Access.md`.
5. Somebody can actually hold the seeded `Platform Admin` role - the bootstrap path exists
   and is documented.
6. An endpoint that requires no permission says so explicitly rather than by omission, so a
   new endpoint added without a decision fails closed.
7. A list query returns only what is inside the caller's subtree, and a by-id query for
   anything outside it answers not-found rather than revealing that it exists.
8. Adding a second identity provider later is a row in `user_identities` plus provider
   configuration - not a schema migration, not a change to the domain, and not a change to
   any endpoint or permission check.

## Out of scope

- **The `Application` and `EntitySubTypeAccess` tuple dimensions.** Adding them changes the
  `Role` aggregate, `role_access`, the SDK contracts and the Roles UI. Its own spec, gated
  on question 3.
- **BFF aggregation endpoints and the token-forwarding `DelegatingHandler` for SDK use.**
  `05-BFF-Topology.md` lists them as separately planned; pass-through YARP routing is what
  exists and what this spec secures.
- **Permission-driven UI** beyond login, logout and showing who is signed in. Hiding or
  disabling what a user may not do is a follow-up spec.
- **The local credential itself.** Question 1 settled on local credentials, which brings a
  password hash and its algorithm, verification, lockout, password change and a sign-in
  endpoint on the BFF. That is a coherent chunk of its own and it splits cleanly along the
  seam this spec already defines: everything *below* the seam - identities, roles,
  permissions, enforcement - is this spec and does not care how a person proved who they
  are; everything *above* it is **spec 002**. Splitting keeps both reviewable, which
  `docs/Specs/README.md` asks for, and the seam makes the cut free rather than arbitrary.
  This spec still defines `lumini:local` as the first issuer and requires the subject to be
  stable, because those are what the two halves agree on.
- **Additional identity providers, and the account-linking flow.** The model here is built
  so a second provider is additive, and the domain already supports a user holding several
  identities - but wiring a second provider into the BFF, and the flow by which a person
  attaches one to an existing account, are a later spec gated on question 9. This spec
  registers exactly one identity per user, at registration.
- **Service-to-service authentication.** Services are not publicly exposed; this spec covers
  the browser to BFF to service path only.
- **Integration tests.** `08-Testing-Strategy.md` defers that tier, so the BFF and Api wiring
  here is covered by build and manual smoke, not by automated tests. Called out because it is
  a real hole in the acceptance of a security change.
- **Replacing migrate-on-startup** (`Customer.Infrastructure/ConfigureInfrastructure.cs`,
  `MigrateDatabaseAsync`). Unrelated and still outstanding.

## Contracts

### The identity seam

Question 1 settled on local credentials, but the spec fixes the **seam** rather than leaning
on that answer, so revisiting it later costs nothing downstream:

> The BFF establishes a session and forwards to internal services a caller identity
> consisting of a **stable issuer-qualified subject key**, and nothing else that
> authorization depends on. The Customer service maps that key to a `User` and derives
> permissions from that user's roles. No permission decision is read from a token claim.

Whatever is chosen in question 1 plugs in behind that sentence. Keeping authorization data
out of the token also means a role change takes effect on the next request rather than at
the next token refresh.

The seam is what makes providers pluggable. The issuer half of the key is what distinguishes
one provider from another, and nothing below the seam ever inspects it: the Customer service
resolves the pair to a user and stops caring. So adding Google or Microsoft later changes
the BFF and the `user_identities` rows, and nothing else. Whichever provider question 1
picks is simply the first issuer, not a privileged one.

### The caller-identity port

The seam above says what the BFF forwards. This says how a handler reads it, which the
layering rule makes a design decision rather than a detail: `Api → Application → Domain`,
so `Customer.Application` cannot touch `HttpContext` or `ClaimsPrincipal` to find out who
is calling. Today nothing in `src/` does - `ClaimsPrincipal` appears nowhere, and the only
`IHttpContextAccessor` in the repo is `BuildingBlocks.Api/DataBinder/HttpDataBinder.cs`.

- **`ICallerIdentity` in `BuildingBlocks.Application`** - exposes the current caller's
  issuer and subject, and nothing else. In BuildingBlocks rather than `Customer.Application`
  because every service that enforces permissions needs it.
- **Its HTTP implementation in `BuildingBlocks.Api`**, over `IHttpContextAccessor`,
  registered by that layer's `Configure*` extension. This mirrors `IDataBinder` /
  `HttpDataBinder` exactly - same layers, same reason.
- A handler that has no caller (an unauthenticated request that got through) sees an absent
  identity and must refuse, never a default or empty one. That refusal is
  `NotAuthenticatedException` → **401** inside the envelope, distinct from the **403** an
  identified caller gets for lacking a grant: one says *say who you are*, the other says
  *you may not*, and a client that cannot tell them apart cannot know whether signing in
  again would help.

**Which claims carry it.** The token's own `iss` is the **BFF**, because the BFF is what
mints it, and the bearer handler validates it as such. The **identity** issuer is the
provider - `lumini:local` today - and it is a different value that therefore needs a
different claim. Confusing the two would make every user look as though they came from the
BFF.

| Claim | Carries |
|---|---|
| `sub` | the identity subject, opaque and stable, per `UserIdentity` rule 5 |
| `idp` | the identity issuer, the provider the subject came from |
| `iss`, `aud` | the BFF-to-service trust boundary; never read as an identity |

An identity is present only when both `sub` and `idp` are present and non-blank on an
authenticated principal. Anything less is absent, which denies.

The port's shape does not depend on which provider issues the identity, which is why it
survives question 1 being revisited. Per question 8 the key arrives as a bearer JWT the BFF
mints, so the implementation reads the `ClaimsPrincipal` that `AddJwtBearer` populates.

### Customer.Sdk

New contracts under `Customer.Sdk/Users/`:

Ids are plain `Guid`, as in every existing contract (`DeleteRoleCommand.Id`,
`GetRoleByIdQuery.Id`) - `*.Sdk` does not reference `*.Domain`, so the strongly-typed
`UserId` / `RoleId` stay inside the domain.

| Contract | Interface | Members |
|---|---|---|
| `AssignRoleToUserCommand` | `ICommand` | `UserId`, `RoleId` (both `Guid`) |
| `RemoveRoleFromUserCommand` | `ICommand` | `UserId`, `RoleId` (both `Guid`) |
| `GetUserRolesQuery` | `IQuery<List<RoleDto>>` | `UserId` (`Guid`) |
| `GetCurrentUserQuery` | `IQuery<CurrentUserDto>` | none |

`GetUserRolesQuery` is deliberately **not** paginated, unlike `GetRolesQuery`: a user's
roles are a small bounded set that the UI always renders whole.

`CurrentUserDto` is what the Blazor client calls to render signed-in state:

| Member | Why |
|---|---|
| `Id`, `Name` | who is signed in |
| `OrganizationId` | the caller's scope - the root of the subtree everything they hold reaches |
| `Roles` | the assigned roles, as `RoleDto`, for an administrative view |
| `EffectiveAccesses` | the union of those roles' grants, flattened to one level per entity type |

`EffectiveAccesses` reuses `RoleAccessDto`, whose triple - entity-type id, its catalog name,
and the level - is exactly the shape an effective grant has. A separate near-identical type
would make a client parse two things that differ only in where they came from. It is the
*union* though, not a role's own grants: the UI reads one flat answer instead of
recomputing the ladder across roles and getting it subtly wrong.

`GetCurrentUserQuery` returns a **non-nullable** `CurrentUserDto` and throws
`NotFoundException` when the identity resolves to no user. Returning null would reach the
same 404 through `ResponseDecorator`, but with its generic message. An authenticated caller
with no user record is not a missing resource, it is a broken registration, and the one
person who can act on it deserves to be told which.

Declaring the interface here is not decoration: `CLAUDE.md` warns that a handler's
response type must match the `IQuery<T>` on its request exactly, and that a mismatch fails
handler resolution at runtime rather than at compile time.

The identity key is not a client-facing field and is not added to `UserDto`.

`IUserApi` (`Customer.Sdk/IUserApi.cs`) gains the matching Refit members and `UserEndpoints`
the route constants, following the existing shape of that file:

| Method | Route | Contract |
|---|---|---|
| GET | `/api/users/me` | `GetCurrentUserQuery` |
| GET | `/api/users/{userId}/roles` | `GetUserRolesQuery` |
| POST | `/api/users/{userId}/roles` | `AssignRoleToUserCommand` |
| DELETE | `/api/users/{userId}/roles/{roleId}` | `RemoveRoleFromUserCommand` |

The routes are shown whole for readability. The constants in `UserEndpoints` are
**relative** to `MapGroup($"/api/{Resource}")`, as `RoleEndpoints` already stores them
(`"/{id}"`, `"/entity-type-accesses"`) - so the first row's constant is `"/me"`, not
`"/api/users/me"`.

`CreateUserCommand` changes: registering a user now also needs the identity key and the
owning organization. That is a **breaking SDK contract change**, but a contained one:
repo-wide the only callers are `Customer.Api/Endpoints/Users.cs`,
`Customer.Application/Users/Create.cs` and `IUserApi` itself. Nothing in `Platform.Web`
creates a user - `Pages/Users.razor` only calls `GetListAsync`. That sharpens question 2:
if nothing creates users today, the bootstrap path is not one more caller, it is the only
one.

### Required-permission declaration

Question 6 settled on a MediatR pipeline behaviour, which moves the declaration from the
route to **the request type**: an attribute on each command and query in `*.Sdk`, naming the
`EntityTypeAccess` it touches and the `AccessType` it needs.

**The attribute is `Customer.Sdk`'s, not BuildingBlocks'.** A requirement is a pair of
values that both belong to the Customer service, and BuildingBlocks cannot reference it. So
the split is:

| Piece | Where | Why |
|---|---|---|
| `AuthorizationBehavior` | `BuildingBlocks.Application` | the pipeline plumbing is the same for every service |
| `IRequestAuthorizer` | `BuildingBlocks.Application` | the port the behaviour asks; one line, no policy |
| `RequiresPermissionAttribute`, `NoPermissionRequiredAttribute` | `Customer.Sdk` | typed in the service's own `EntityType` and `AccessType`, so a call site reads as a rule rather than as two integers |
| `RequestAuthorizer` | `Customer.Application` | the policy: resolve the caller, build `EffectivePermissions`, decide |

`Customer.Sdk` gains an `EntityType` enum mirroring the hardcoded catalog, because `*.Sdk`
cannot see `EntityTypeAccess` in `*.Domain` either. A test pins the two together, so the
mirror cannot drift from the catalog it mirrors.

**Targets.** A request that acts on one *existing* thing declares it with `IScopedRequest`,
exposing the target's id. A request that *creates* something has no such target — it names
the organization the new thing will belong to — so it declares
`IOrganizationScopedRequest` instead, and the authorizer takes that organization directly.
Without the second interface a create would be looked up as though its organization id were
an entity of the declared type, find nothing, and be refused: fail-closed, but for the wrong
reason and unfixably. The authorizer resolves that id to its organization — using the entity type
the attribute already names — and asks `EffectivePermissions` whether the caller's subtree
reaches it. A request that names no target is gated on level alone; confining *which rows*
such a request returns is task 12's filtering, not the gate's job.

- A request type carrying no attribute **denies**. Forgetting one fails closed, not open.
- A request that genuinely needs no permission says so with an explicit marker attribute.
  Silence is never permission.
- Because the attributes sit on the contracts, `Platform.Web` can read the same metadata to
  hide or disable what the signed-in user may not do, instead of maintaining a second copy
  of the rules in the UI.

The behaviour resolves the caller through `ICallerIdentity`, loads their effective
permissions, and compares. It runs before `CommitUnitOfWorkBehavior`, so a refused command
never opens a transaction.

## Domain

### `User` (`Customer.Domain/Users/User.cs`)

- Gains an **identities collection**, not a single key - see *Why a collection* below.
  Owned by the aggregate and mutated only through `AddIdentity` / `RemoveIdentity`, in the
  same style as `Role`'s `_accesses`.
- Gains an `OrganizationId`. Per question 4 a user belongs to exactly one organization,
  mirroring `Role`.
- Gains an assigned-roles collection, likewise owned and mutated only through
  `AssignRole` / `RemoveRole`.
- `User.Register` changes signature to take the organization id, the name, and the issuer
  and subject of the user's **first** identity.
- Rules: assigning a role the user already holds is a no-op with no event; removing a role
  the user does not hold is a no-op; a user may not hold a role belonging to another
  organization, per question 4.

### `UserIdentity`: one way a person proves who they are

An owned child entity of `User`, shaped like `RoleAccess` is on `Role`: `UserId`, `Issuer`,
`Subject`. Rules:

1. **Issuer and subject are required, bounded and compared ordinally.** Case matters; two
   identities differing only in case are two identities.
2. **The pair is globally unique.** One `(issuer, subject)` never points at two users. The
   aggregate cannot enforce this across aggregates, so the application layer checks first
   and throws `BusinessRuleException`, with a unique index as the safety net behind it -
   the same shape as the role-delete guard above.
3. **Adding an identity the user already holds is a no-op** with no event.
4. **A user always has at least one identity.** Removing the last one throws: an account
   nobody can sign in to is not a state worth being able to reach.
5. **The subject is opaque and stable, never a mutable handle.** For an OIDC provider it is
   the `sub` claim, which survives the person changing their email. Anything issued locally
   must hold to the same contract, so a username or email address is not a subject - it is a
   sign-in handle that belongs with the credential. Breaking this rule works fine until the
   first handle change, and then silently detaches a person from their account.

New events: `UserIdentityAddedDomainEvent`, `UserIdentityRemovedDomainEvent`.

### Why a collection, when there is only one provider today

Because the alternative is a migration later and this is a sentence now.

Modelled as `issuer` and `subject` columns on `users`, a user has exactly one identity, and
adding a second provider means a schema migration, an aggregate rewrite and rework
everywhere a caller is resolved to a user. Modelled as a collection, adding a provider is a
new row - the domain, the permission model and every endpoint are untouched.

The issuer is a **free, opaque string**, deliberately not a hardcoded catalog like
`EntityTypeAccess`. That catalog is hardcoded because the code must know every entity type
in order to guard it; nothing here ever branches on which provider a person used. The
domain needs the pair to be stable and unique, and nothing else. That is what keeps adding
a provider a configuration change rather than a code change - the same principle
`05-BFF-Topology.md` already applies to adding a downstream service to YARP.

`lumini:local` is simply the first issuer. Linking a second identity to an existing user is a
flow, not a model change, and question 9 keeps it out of scope here.

New domain events, following the naming in `Customer.Domain/Users/Events/`:
`RoleAssignedToUserDomainEvent`, `RoleRemovedFromUserDomainEvent`.

### `Role`: deleting one that somebody holds

`Customer.Application/Roles/Delete.cs` loads the role and calls `Remove(role)` with no check
for dependents. Once `user_roles` holds a restricted foreign key to `roles`, deleting an
assigned role throws `DbUpdateException` when the unit of work commits — and
`ResponseDecorator.StatusFor` matches only `NotFoundException`, `BusinessRuleException` and
`ArgumentException`, so it would surface as an opaque 500.

That is the exact defect PR 66 fixed for organizations that still own applications. So
`DeleteRoleCommand` gains the same guard it did: the handler checks for assignments first
and throws `BusinessRuleException` (→ 409) with a message naming the problem. The database
constraint stays as the safety net behind the handler, not as the mechanism.

The same applies to `users.organization_id`, which this spec adds as a restricted foreign
key: registering a user into an organization that does not exist would reach the constraint
and surface as an opaque 500. `CreateUserCommand` checks the organization first and throws
`NotFoundException`, exactly as `CreateApplicationCommand` already does for the same
relationship. A restricted foreign key introduced anywhere in this spec comes with the
handler check that keeps callers from ever meeting it.

### Effective permissions

A pure domain service computing, from a set of roles and their grants, the effective
`AccessType` per `EntityTypeAccess`: union over roles, maximum level per entity type,
`Write` satisfying a `Read` requirement. No I/O, so it is unit-testable under the rules in
`CLAUDE.md`.

Question 4 adds a second axis. A grant is not global - it reaches the role's organization
and everything below it - so an effective permission is a pair: *what* (entity type and
level) and *where* (a subtree root). Answering "may this caller write an organization?"
therefore needs a target, and the check becomes: does the caller hold the required level for
that entity type in a role whose organization is an ancestor-or-self of the target's
organization? `OrganizationClosure` answers the ancestor half in one flat query.

The domain service stays pure: it takes the caller's grants and the target's organization
and returns a verdict. Loading either is the application layer's job.

### Persistence

One migration in `Customer.Infrastructure/Database/Migrations/`, following the shape of
`20260705171923_AddRoles`:

- `users` gains `organization_id` - a restricted FK to `organizations`, matching how
  `roles.organization_id` behaves.
- New `user_identities` table: `user_id`, `issuer`, `subject`, with a **unique index on
  (`issuer`, `subject`)** and a cascade FK to `users`, so deleting a user takes its
  identities with it. This is the table that makes a second provider a row rather than a
  migration.
- New `user_roles` table: composite primary key (`user_id`, `role_id`), cascade FK to
  `users`, restricted FK to `roles` so a role in use is not silently orphaned.

### Read scoping

Question 10 puts the read side in scope, and question 4 makes it simpler than it first looks.
A user belongs to one organization and holds roles only from that organization, so **every
role they hold shares one organization** - and the caller's scope is therefore a single
subtree: the descendants-or-self of the user's organization. One closure query answers it.

So a permission has two independent parts that do not interact: *what* (a map of
`EntityTypeAccess` to `AccessType`, unioned over the user's roles) and *where* (one subtree,
the same for every entity type).

Seven query handlers take the caller's scope and filter through `IReadDb`, joining
`OrganizationClosure` on the entity's organization:

| Handler | Filtered on |
|---|---|
| `Organizations/Get`, `Organizations/GetById` | the organization's own id |
| `Applications/Get`, `Applications/GetById` | `ApplicationReadModel.OrganizationId` |
| `Roles/Get`, `Roles/GetById` | `RoleReadModel.OrganizationId` |
| `Users/Get` | the `organization_id` this spec adds |

`Applications/GetTypes` and `Roles/GetEntityTypeAccesses` are untouched: both return
hardcoded catalogs that belong to no organization.

**A `GetById` for an entity outside the caller's scope returns not-found, not forbidden.**
Telling somebody that a thing exists but is none of their business leaks the thing's
existence, and the handlers already return null-as-not-found for an id that matches nothing -
so out-of-scope simply takes the path that already exists.

### Read side

Per `09-Persistence-and-CQRS.md` the read path never goes through repositories, so the new
table needs its own projection alongside the write mapping:

- `UserRoleReadModel` and `UserIdentityReadModel` in `Customer.Application/Users/ReadModels/`
- `IReadDb.UserRoles` and `IReadDb.UserIdentities`, next to the existing `Users`, `Roles`
  and `RoleAccesses`
- A read-model configuration for each in `Customer.Infrastructure/Database/Configurations/`

`GetUserRolesQuery` and `GetCurrentUserQuery` read through these. Resolving a caller to a
user is a join from `UserIdentityReadModel` on (`Issuer`, `Subject`) - not a column lookup
on `UserReadModel`, which is exactly the difference that lets a person hold identities from
several providers. Neither issuer nor subject is projected into a client-facing DTO.

**The migration is not cleanly reversible against existing data.** Existing `users` rows
have no organization, which is required, and no row in `user_identities`, which leaves them
unreachable by any sign-in. Per question 2 the migration **deletes** them, explicitly and
with the reason in a comment, rather than failing on a NOT NULL constraint. It also seeds
the administrator - user, `lumini:local` identity and `Platform Admin` assignment - through
the same `HasData` that already seeds the role.

## Acceptance

```
Kmg.Lumini.Customer.Domain.UnitTests
- Register_WithOrganizationAndFirstIdentity_SetsBothAndRaisesEvent
- Register_WithEmptyIssuerOrSubject_Throws
- Register_WithSubjectExceedingMaxLength_Throws
- AddIdentity_WhenNotHeld_AddsIdentityAndRaisesEvent
- AddIdentity_WhenAlreadyHeld_IsNoOpAndRaisesNoEvent
- AddIdentity_FromASecondProvider_LeavesTheFirstIntact
- RemoveIdentity_WhenHeld_RemovesIdentityAndRaisesEvent
- RemoveIdentity_WhenItIsTheOnlyOne_Throws
- AssignRole_WhenNotHeld_AddsRoleAndRaisesEvent
- AssignRole_WhenAlreadyHeld_IsNoOpAndRaisesNoEvent
- AssignRole_WithRoleFromAnotherOrganization_Throws
- RemoveRole_WhenHeld_RemovesRoleAndRaisesEvent
- RemoveRole_WhenNotHeld_IsNoOpAndRaisesNoEvent
- Identity_ComparedOrdinally_DiffersByCase
- EffectivePermissions_WithNoRoles_GrantsNothing
- EffectivePermissions_WithReadAndWriteOnSameEntityType_TakesWrite
- EffectivePermissions_WithWriteGrant_SatisfiesReadRequirement
- EffectivePermissions_AcrossSeveralRoles_UnionsEntityTypes
- EffectivePermissions_ForTargetInTheGrantedSubtree_Allows
- EffectivePermissions_ForTargetOutsideTheGrantedSubtree_Denies
- EffectivePermissions_ForTargetInTheGrantedOrganizationItself_Allows

Kmg.Lumini.Customer.Application.UnitTests
- AssignRoleToUser_WhenUserDoesNotExist_ThrowsNotFound
- AssignRoleToUser_WhenRoleDoesNotExist_ThrowsNotFound
- AssignRoleToUser_WhenValid_StagesAssignment
- RemoveRoleFromUser_WhenUserDoesNotExist_ThrowsNotFound
- RemoveRoleFromUser_WhenValid_StagesRemoval
- GetCurrentUser_WhenIdentityMapsToNoUser_ThrowsNotFound
- GetCurrentUser_WhenIdentityMapsToUser_ReturnsRolesAndEffectiveGrants
- GetUserRoles_WhenUserHasNoRoles_ReturnsEmpty
- GetOrganizations_WhenCallerIsInAChildOrganization_ReturnsOnlyItsSubtree
- GetOrganizations_WhenCallerIsInTheRootOrganization_ReturnsEveryOrganization
- GetRoles_WhenCallerIsInAChildOrganization_ExcludesAncestorOrganizationsRoles
- GetApplicationById_WhenOutsideTheCallersSubtree_ReturnsNotFound
- GetApplicationTypes_ForAnyCaller_IsNotScoped
- CreateUser_WithIdentityAlreadyRegistered_ThrowsBusinessRule
- CreateUser_WithUnknownOrganization_ThrowsNotFound
- AddIdentityToUser_WhenPairBelongsToAnotherUser_ThrowsBusinessRule
- GetCurrentUser_WhenCallerUsesASecondProvider_ResolvesTheSameUser
- DeleteRole_WhenAssignedToAUser_ThrowsBusinessRule
- DeleteRole_WhenHeldByNobody_StagesRemoval
- GetCurrentUser_WhenCallerHasNoIdentity_Refuses
- Authorization_WhenCallerHasNoIdentity_Denies
- Authorization_WhenCallerLacksRequiredGrant_RejectsBeforeHandlerRuns
- Authorization_WhenCallerHasWriteAndReadIsRequired_Allows
- Authorization_WhenRequestTypeDeclaresNoRequirement_DeniesByDefault
- Authorization_WhenTargetIsOutsideTheCallersSubtree_Denies
- Authorization_WhenTargetIsInADescendantOrganization_Allows
- Covers_WhenEveryGrantIsHeldAtOrBelowTheCallersLevel_IsTrue
- Covers_WhenAGrantExceedsTheCallersLevel_IsFalse
- Covers_WhenAGrantNamesAnUnknownEntityType_IsFalse
- CreateRole_WithAGrantTheCallerDoesNotHold_ThrowsForbidden
- CreateRole_WithGrantsTheCallerHolds_Succeeds
- UpdateRole_RaisingAGrantAboveTheCallersOwn_ThrowsForbidden
- AssignRoleToUser_WhenTheRoleGrantsMoreThanTheCallerHolds_ThrowsForbidden

Kmg.Lumini.BuildingBlocks.Api.UnitTests
- CallerIdentity_WhenPrincipalCarriesIssuerAndSubject_ReadsBoth
- CallerIdentity_WhenRequestIsUnauthenticated_IsAbsent
- CallerIdentity_WhenSubjectClaimIsMissing_IsAbsent

Kmg.Lumini.Customer.Infrastructure.UnitTests
- Seeded_PlatformAdministrator_HoldsThePlatformAdminRole
- Seeded_PlatformAdministrator_HasALocalIdentityInTheRootOrganization
```

The four `Authorization_*` names land wherever question 6 puts the check, and the two cases
are not symmetrical:

- **A MediatR pipeline behaviour** lands in `BuildingBlocks.Application`, which already has
  a unit-test project. Nothing extra to set up.
- **Endpoint metadata** lands in `Customer.Api`, which has **no** test project. That means
  creating `Kmg.Lumini.Customer.Api.UnitTests`, registering it in `Lumini.slnx` under
  `/test/`, and adding it to the exceptions list in `08-Testing-Strategy.md` — the same
  treatment `Kmg.Lumini.BuildingBlocks.Api.UnitTests` has.

Outcome 5 is covered by `Seeded_PlatformAdministrator_HoldsThePlatformAdminRole` in the
Infrastructure test project, which already exists as a documented exception for schema and
seeding decisions.

## Closeout

Implemented across thirteen task commits on one branch. The durable rules moved into
[`../../../Architecture/11-Authentication-and-Authorization.md`](../../../Architecture/11-Authentication-and-Authorization.md),
which is now the home for the identity seam, the caller port, effective permissions, the
request gate and read scoping. `05-BFF-Topology.md`, `09-Persistence-and-CQRS.md` and
`10-Roles-and-Access.md` were updated to match what exists.

Three things are recorded there as still open rather than left in this archived spec:
sign-in and the BFF session (spec 002), linking a second provider to an existing account,
and that `Role` / `Write` is effectively full administration inside a subtree.

## Plan

### Ordering

The spec's earlier note had the layer order wrong. `Customer.Application.csproj` references
`Customer.Sdk`, so a handler cannot compile before the contract it handles: the order is
**Domain -> Sdk contracts -> Application -> Api -> Infrastructure -> BFF**, not Domain ->
Application -> Sdk.

Two consequences shape the cut:

- **A signature change breaks its callers in the same commit.** `User.Register` gaining
  parameters breaks `Users/Create.cs` immediately, so the aggregate change carries the
  contract and the handler with it. Commits are cut at the smallest thing that still
  compiles, not at the smallest thing that is conceptually one idea.
- **A task carries the EF mapping for whatever it adds to an aggregate.** Not for tidiness:
  `Customer.Infrastructure.UnitTests` instantiates `CustomerWriteDbContext`, which builds
  the whole model, so an unmapped navigation or a strongly-typed id with no conversion
  fails the test run rather than waiting for a database. The mapping is part of the task
  that introduces the property, not of a later one.
- **One migration, so one commit is schema-incoherent.** The spec calls for a single
  migration. Task 4 carries it, immediately after the write-side mapping in task 3, so the
  window where the EF model and the database disagree is exactly one commit wide. The build
  and the unit tests are unaffected either way; the app would not start in between.

### Deployment

- **Task 4 contains the migration**, and it is destructive: it deletes existing `users` rows
  per question 2. Dev is the only deployed environment and the rows are test data, but this
  is the one task that reverting a commit does not undo.
- **Task 2 is a breaking SDK contract change** (`CreateUserCommand`). Its three callers move
  in the same commit; no consumer outside this repo exists yet.
- **This spec must not be deployed alone.** Task 12 makes the Customer API validate a bearer
  token, and nothing mints one until spec 002 delivers sign-in at the BFF. Merged by itself,
  001 locks every caller out. 001 and 002 deploy together, or 001 stays on its branch.

### Two things to settle before task 9

- `Acceptance` names `AddIdentityToUser_WhenPairBelongsToAnotherUser_ThrowsBusinessRule`,
  but question 9 puts the account-linking flow out of scope, so there is no handler for it to
  test. The uniqueness rule it reaches for is already covered by
  `CreateUser_WithIdentityAlreadyRegistered_ThrowsBusinessRule` at the application layer and
  by rule 2 of `UserIdentity` in the domain. It should be dropped, but dropping an acceptance
  criterion is the author's call rather than the planner's, so it is parked on task 5 and
  flagged here.
- `CurrentUserDto` is specified as carrying "effective grants" without saying in what shape.
  Task 9 needs that decided. The map of entity type to access level, plus the caller's
  organization subtree, is the obvious reading - but it is not written down, and task 9 is
  where guessing it would quietly become the contract.

## Tasks

- [x] 1. `ICallerIdentity` in `BuildingBlocks.Application`, with its `ClaimsPrincipal`-backed
      implementation and DI registration in `BuildingBlocks.Api`. Depends on nothing. An
      absent identity stays absent, never an empty default.
      *Tests:* `CallerIdentity_WhenPrincipalCarriesIssuerAndSubject_ReadsBoth`,
      `CallerIdentity_WhenRequestIsUnauthenticated_IsAbsent`,
      `CallerIdentity_WhenSubjectClaimIsMissing_IsAbsent`.

- [x] 2. `User` gains identities and an organization: the `UserIdentity` child entity,
      `AddIdentity` / `RemoveIdentity`, their two events, and the `Register` signature.
      **Carries its callers:** `CreateUserCommand` gains issuer, subject and organization
      (breaking SDK change), and `Users/Create.cs` passes them through. **Carries its
      mapping:** `UserConfiguration` maps the identities collection and `organization_id`,
      because the model has to keep building.
      *Tests:* `Register_WithOrganizationAndFirstIdentity_SetsBothAndRaisesEvent`,
      `Register_WithEmptyIssuerOrSubject_Throws`,
      `Register_WithSubjectExceedingMaxLength_Throws`,
      `AddIdentity_WhenNotHeld_AddsIdentityAndRaisesEvent`,
      `AddIdentity_WhenAlreadyHeld_IsNoOpAndRaisesNoEvent`,
      `AddIdentity_FromASecondProvider_LeavesTheFirstIntact`,
      `RemoveIdentity_WhenHeld_RemovesIdentityAndRaisesEvent`,
      `RemoveIdentity_WhenItIsTheOnlyOne_Throws`,
      `Identity_ComparedOrdinally_DiffersByCase`.

- [x] 3. `User` gains assigned roles: `AssignRole` / `RemoveRole` with their events, and the
      `UserConfiguration` mapping for that collection.
      *Tests:* `AssignRole_WhenNotHeld_AddsRoleAndRaisesEvent`,
      `AssignRole_WhenAlreadyHeld_IsNoOpAndRaisesNoEvent`,
      `AssignRole_WithRoleFromAnotherOrganization_Throws`,
      `RemoveRole_WhenHeld_RemovesRoleAndRaisesEvent`,
      `RemoveRole_WhenNotHeld_IsNoOpAndRaisesNoEvent`.

- [x] 4. **The migration.** `user_identities` and `user_roles`, `users.organization_id`, the
      unique index on (`issuer`, `subject`), the deletion of existing `users` rows, and the
      seeded administrator. **Destructive, and reverting the commit does not undo it.**
      *Tests:* `Seeded_PlatformAdministrator_HoldsThePlatformAdminRole`,
      `Seeded_PlatformAdministrator_HasALocalIdentityInTheRootOrganization`.

- [x] 5. Read projections: `UserIdentityReadModel`, `UserRoleReadModel`, their `IReadDb`
      members and read-model configurations, plus `OrganizationId` on `UserReadModel` for
      the scoping task 12 does. Registration starts rejecting an identity already in use,
      checked through `IReadDb.UserIdentities`, and an organization that does not exist.
      *Tests:* `CreateUser_WithIdentityAlreadyRegistered_ThrowsBusinessRule`,
      `CreateUser_WithUnknownOrganization_ThrowsNotFound`.
      *Parked here:* `AddIdentityToUser_WhenPairBelongsToAnotherUser_ThrowsBusinessRule`,
      which has no handler in this scope - see the note above.

- [x] 6. The effective-permissions domain service: *what* (entity type to level, unioned over
      the caller's roles) and *where* (the caller's subtree), pure and free of I/O.
      *Tests:* `EffectivePermissions_WithNoRoles_GrantsNothing`,
      `EffectivePermissions_WithReadAndWriteOnSameEntityType_TakesWrite`,
      `EffectivePermissions_WithWriteGrant_SatisfiesReadRequirement`,
      `EffectivePermissions_AcrossSeveralRoles_UnionsEntityTypes`,
      `EffectivePermissions_ForTargetInTheGrantedSubtree_Allows`,
      `EffectivePermissions_ForTargetOutsideTheGrantedSubtree_Denies`,
      `EffectivePermissions_ForTargetInTheGrantedOrganizationItself_Allows`.

- [x] 7. Role assignment end to end: `AssignRoleToUserCommand`, `RemoveRoleFromUserCommand`
      and `GetUserRolesQuery` in `Customer.Sdk`, their handlers, the `IUserApi` members and
      `UserEndpoints` constants, and the routes in `Customer.Api/Endpoints/Users.cs`.
      *Tests:* `AssignRoleToUser_WhenUserDoesNotExist_ThrowsNotFound`,
      `AssignRoleToUser_WhenRoleDoesNotExist_ThrowsNotFound`,
      `AssignRoleToUser_WhenValid_StagesAssignment`,
      `RemoveRoleFromUser_WhenUserDoesNotExist_ThrowsNotFound`,
      `RemoveRoleFromUser_WhenValid_StagesRemoval`,
      `GetUserRoles_WhenUserHasNoRoles_ReturnsEmpty`.

- [x] 8. `DeleteRoleCommand` refuses to delete a role somebody holds, throwing
      `BusinessRuleException` before the restricted foreign key can turn it into an opaque
      500 - the guard PR 66 gave `DeleteOrganizationCommand`.
      *Tests:* `DeleteRole_WhenAssignedToAUser_ThrowsBusinessRule`,
      `DeleteRole_WhenHeldByNobody_StagesRemoval`.

- [x] 9. `GetCurrentUserQuery` and `CurrentUserDto`: resolve the caller through
      `ICallerIdentity`, join `UserIdentityReadModel` on (issuer, subject), and project roles
      and effective grants. **Decide the `CurrentUserDto` shape first** - see above.
      *Tests:* `GetCurrentUser_WhenIdentityMapsToNoUser_ThrowsNotFound`,
      `GetCurrentUser_WhenIdentityMapsToUser_ReturnsRolesAndEffectiveGrants`,
      `GetCurrentUser_WhenCallerHasNoIdentity_Refuses`,
      `GetCurrentUser_WhenCallerUsesASecondProvider_ResolvesTheSameUser`.

- [x] 10. The authorization `IPipelineBehavior` and its `IRequestAuthorizer` port in
      `BuildingBlocks.Application`, registered ahead of `CommitUnitOfWorkBehavior` so a
      refused command never opens a transaction; the requirement attributes and `EntityType`
      in `Customer.Sdk`; the policy in `Customer.Application`. Refusal is
      `ForbiddenException` → 403.
      *Tests:* `Authorization_WhenCallerHasNoIdentity_Denies`,
      `Authorization_WhenCallerLacksRequiredGrant_RejectsBeforeHandlerRuns`,
      `Authorization_WhenCallerHasWriteAndReadIsRequired_Allows`,
      `Authorization_WhenRequestTypeDeclaresNoRequirement_DeniesByDefault`,
      `Authorization_WhenTargetIsOutsideTheCallersSubtree_Denies`,
      `Authorization_WhenTargetIsInADescendantOrganization_Allows`.

- [x] 11. Declare the requirement on every existing contract in `Customer.Sdk` -
      organizations, applications, roles, users - marking the genuinely public ones
      explicitly. This is the commit where the system starts refusing: until it lands,
      task 10's behaviour denies everything, because silence is denial by design.

- [x] 12. Read scoping in the seven query handlers, filtering through `IReadDb` on
      `OrganizationClosure`, with by-id outside the subtree answering not-found. Plus JWT
      bearer authentication on `Customer.Api` - **authentication only, no
      `RequireAuthorization()`** - so a refusal stays inside the `Result<T>` envelope.
      The handler must be configured with `MapInboundClaims = false`, or ASP.NET renames
      `sub` to `ClaimTypes.NameIdentifier` and every caller reads as absent, which denies
      everything.
      *Tests:* `GetOrganizations_WhenCallerIsInAChildOrganization_ReturnsOnlyItsSubtree`,
      `GetOrganizations_WhenCallerIsInTheRootOrganization_ReturnsEveryOrganization`,
      `GetRoles_WhenCallerIsInAChildOrganization_ExcludesAncestorOrganizationsRoles`,
      `GetApplicationById_WhenOutsideTheCallersSubtree_ReturnsNotFound`,
      `GetApplicationTypes_ForAnyCaller_IsNotScoped`.

- [x] 13. Update `docs/Architecture/` to describe what now exists: the two `(planned)` token
      bullets in `05-BFF-Topology.md`, the subset note in `10-Roles-and-Access.md`, and the
      pending cache section in `09-Persistence-and-CQRS.md`. Then close the spec out as
      `/implement` describes.

- [x] 14. A caller cannot grant what they do not hold — question 11's answer, applied to
      creating a role, updating one, and assigning one.
      *Tests:* `Covers_WhenEveryGrantIsHeldAtOrBelowTheCallersLevel_IsTrue`,
      `Covers_WhenAGrantExceedsTheCallersLevel_IsFalse`,
      `Covers_WhenAGrantNamesAnUnknownEntityType_IsFalse`,
      `CreateRole_WithAGrantTheCallerDoesNotHold_ThrowsForbidden`,
      `CreateRole_WithGrantsTheCallerHolds_Succeeds`,
      `UpdateRole_RaisingAGrantAboveTheCallersOwn_ThrowsForbidden`,
      `AssignRoleToUser_WhenTheRoleGrantsMoreThanTheCallerHolds_ThrowsForbidden`.

## Open questions

**1. What authenticates the user? (blocking - most of this spec's shape hangs off it)**

Nothing in the repo decides this. `05-BFF-Topology.md` says "cookie auth backed by a
server-side session holding service tokens", which implies an upstream token issuer but
does not name one.

- *External IdP over OIDC (e.g. Entra ID).* No credential handling, password reset or MFA to
  build; organization accounts work on day one. Costs a tenant dependency, and local
  development then needs either a dev tenant or a stub.
- *Self-hosted IdP over OIDC (Keycloak, Duende).* Same protocol shape, one more deployable in
  k3s and Aspire, full control of the login experience.
- *Local credentials in the Customer service.* No external dependency, and `05`'s
  token-security rationale is untouched: the browser still holds only an httpOnly cookie and
  never anything token-shaped. What it does touch is narrower - the two `(planned)` bullets
  in `05` that assume an issuer, a session holding *service tokens* and a token-forwarding
  `DelegatingHandler`. Those either get reworded, or survive unchanged if the BFF mints a
  short-lived token of its own once credentials check out. The real cost is permanent and
  elsewhere: password hashing and its migration as algorithms age, reset flows and their
  token expiry, lockout and resistance to account enumeration, and MFA once somebody asks
  for it. Security-critical code whose mistakes stay quiet rather than failing loudly.

All three keep the seam above intact; what differs is what sits behind it and how much of it
is ours to maintain.

**Answered: local credentials in the Customer service.**

Chosen for no external dependency and a local development story that works offline, and
because the identities collection makes the usual reason to avoid this - being stuck on one
provider - no longer apply: Google or Microsoft can be added later as a second issuer
without touching the domain, the permission model or any endpoint.

The cost is accepted with eyes open and does not go away: password hashing and its migration
as algorithms age, lockout and resistance to account enumeration, password change, and
later reset and MFA. This is security-critical code whose mistakes are quiet, so it gets
specified rather than improvised - see the consequences below.

*Consequences, settled by this answer:*

- The first issuer is the reserved constant `lumini:local`. It is an issuer like any other;
  nothing in the domain treats it specially.
- **The subject is a stable opaque value, not the login handle.** For an OIDC provider the
  subject is the `sub` claim, which survives the user changing their email. Local
  credentials must behave the same way, so the sign-in handle (username or email) lives on
  the credential and never in `UserIdentity.Subject` - otherwise changing a handle silently
  breaks the identity, or forces a cascading update that a second provider would not need.
- Question 8 narrows: there is no external issuer, so forwarding a provider's access token
  is off the table.
- Question 2 narrows: seeding the administrator with a configured initial password becomes
  the obvious candidate, since nothing external has to exist first.
- The two `(planned)` bullets in `05-BFF-Topology.md` that assume an issuer - a session
  holding *service tokens*, and a token-forwarding `DelegatingHandler` - get reworded when
  this is implemented, per whatever question 8 settles on. Noted so it is not forgotten;
  `docs/Architecture/` describes what is built, so it is updated at that point, not now.

**2. Who is the first administrator?**

The `Platform Admin` role is seeded (`b1000000-0000-0000-0000-000000000001`) but no user
holds it, and assigning it requires an already-authorized caller. Options: seed a user row
plus its assignment, promote a configured identity key on first sign-in, or a one-shot
bootstrap command. The answer also decides what the migration does with existing `users`
rows.

*Narrowed by question 1.* With local credentials nothing external has to exist first.

**Answered: the migration seeds the administrator, and existing `users` rows are deleted.**

The migration seeds a user in the root organization, its `lumini:local` identity with a
fixed subject, and its `Platform Admin` assignment - through the same EF `HasData` that
already seeds the role itself in `RoleConfiguration`. Chosen over a one-shot operator
command because a deployment step that must be remembered is a deployment step that is
eventually forgotten, and forgetting this one leaves an environment with no administrator.

The password is not seeded here. It arrives from configuration at first start, supplied the
way the Azure DevOps PAT already is rather than committed, with a forced change on first
sign-in - both in spec 002, which owns credentials.

Existing `users` rows are **deleted** by the migration rather than backfilled. They are test
data in the only deployed environment, they have no identity or organization to backfill
from, and a backfilled user with no credential is an account nobody can ever sign in to. The
migration does this explicitly, with the reason in a comment, instead of failing on a NOT
NULL constraint and leaving somebody to guess.

**3. Enforce on the reduced tuple, or grow `Role` first?**

`CLAUDE.md` states a four-part tuple; `RoleAccess` implements two parts. Either this spec
enforces on (`EntityTypeAccess`, `AccessType`) and `CLAUDE.md` is corrected to describe the
intended end state rather than the current unit, or `Role` grows the `Application` and
`EntitySubTypeAccess` dimensions first and this spec waits. Enforcing on the reduced tuple is
cheaper and closes the hole sooner, but every endpoint declaration written against it gets
revisited when the other dimensions land.

**Answered: enforce on (`EntityTypeAccess`, `AccessType`) now.**

The deciding fact is that the two missing dimensions discriminate nothing today.
`EntitySubTypeAccess` exists only as prose in `CLAUDE.md` - no catalog, no semantics, no
requirement anywhere in `src/` - so growing `Role` first means designing a dimension with
nothing behind it. And `ApplicationType.All` has exactly one entry, `Platform`, so an
`Application` dimension would today have one possible value and separate nothing.

Waiting would keep a deployed environment open in order to build something that has no
requirements yet. The rework when the dimensions land is adding fields to a declaration, not
a redesign.

*Answered in part.* `CLAUDE.md` is prescriptive - see its **Authority** table - so the
four-part tuple is the rule and the code simply has not reached it. Correcting `CLAUDE.md`
down to two dimensions is off the table, and `10-Roles-and-Access.md` now records the built
subset as a gap rather than as the model. What stays open is sequencing: whether this spec
enforces on the two implemented dimensions as an interim step toward the rule, or waits for
`Role` to grow the other two.

**4. Can a user hold roles outside their own organization?**

`Role.Create` requires an `OrganizationId`, and organizations form a tree with a closure
table (`OrganizationClosure`). Does a role granted in a parent organization apply to the
whole subtree, or only to that node? Does a user belong to exactly one organization? The
answer changes both the `AssignRole` invariant and the effective-permission computation.

**Answered: a grant applies to its organization and the whole subtree below it. A user
belongs to exactly one organization and holds roles only from that organization.**

The code already leans this way. `OrganizationClosure` stores every ancestor-to-descendant
path precisely so a subtree reads in one flat query, and the seeded `Platform Admin` role
sits in the root organization - which is useful only if a grant there reaches the whole
tree. Under node-only scoping that seeded role would administer exactly one organization,
and platform-wide administration would need a role duplicated into every node.

Keeping assignment restricted to the user's own organization keeps the invariant a single
comparison, while subtree scoping supplies the reach that is actually needed: put a user in
the root organization to give them the tree, in a child to give them that branch.

This answer has a consequence neither option mentioned - see question 10.

**5. What shape does a refusal take on the wire?**

`ResponseDecorator` puts every outcome in the `Result<T>` envelope on HTTP 200, and the Refit
SDK is built on that. A stock `RequireAuthorization()` short-circuits *before* the endpoint
filter and produces a real 401/403 with no envelope - making auth failures the one failure
shape the SDK cannot read like the others. Either the enforcement mechanism is chosen so it
runs inside the envelope, or the SDK learns to handle two shapes. Worth deciding
deliberately; this is the kind of thing otherwise discovered by a client at runtime.

**Answered: split by layer. The BFF returns a real 401 or a redirect to sign-in; the
Customer API returns the envelope carrying `Forbidden`.**

These are different failures at different boundaries. *Not signed in* is settled at the BFF,
which faces a browser and no SDK - a real 401 is the standard answer there and lets the
client act on status alone. *Signed in but not permitted* is settled in the service, which
faces Refit, and there the envelope is the existing contract.

The decisive detail is what Refit does: a member declared `Task<Result<T>>` throws
`ApiException` on a 401 rather than returning a `Result`. Making the service answer with
real status codes would turn every existing call site's error handling from a returned
envelope into a thrown exception. The split avoids that, and each boundary keeps the
convention that suits it.

**6. Where does the check run - endpoint or pipeline?**

`MediateGet/Post/Put/Delete` return `RouteHandlerBuilder`, so endpoint metadata is available
with no change to BuildingBlocks. A MediatR `IPipelineBehavior` instead covers every caller
of a handler rather than only the HTTP route, and composes with the existing
`CommitUnitOfWorkBehavior`. This interacts with question 5: a pipeline behaviour lands inside
the envelope, endpoint metadata does not.

**Answered: a MediatR `IPipelineBehavior` in `BuildingBlocks.Application`.**

It follows from question 5. The refusal has to arrive inside the `Result<T>` envelope, and
`RequireAuthorization()` short-circuits before the endpoint filter that builds it. A
behaviour runs inside it, composes with `CommitUnitOfWorkBehavior`, covers every caller of a
handler rather than only the HTTP route, and is unit-testable in a project that already
exists.

It also moves where the requirement is declared, from the route to the request type - see
*Required-permission declaration*. That is a genuine trade: the declaration is no longer
beside the route, but it is beside the contract the route exposes, and `Platform.Web` can
read the same attribute to hide what a user may not do.

**7. Where does the BFF session live?**

The BFF holds no state today. `CLAUDE.md` describes a cache abstracted behind a service
interface, initially a PostgreSQL schema. In-memory sessions survive neither a second replica
nor a pod restart, and dev runs in k3s.

**Answered: a server-side session, stored in PostgreSQL behind the cache service interface.**

The cookie carries a session id and nothing else. Two reasons over a self-contained
encrypted cookie: revocation, so changing a password or removing a role can end a session
instead of waiting for it to expire; and the fact that a cookie-only design does not
actually avoid shared storage, since Data Protection keys have to be shared across replicas
in k3s or a cookie issued by one pod is unreadable by another.

Redis was rejected for now: `CLAUDE.md` calls for a PostgreSQL schema first with a possible
move to Redis later behind the same interface, and that rule is prescriptive. The cache
interface does not exist yet - building it is part of spec 002, which is where the session
lives.

**8. How does the identity key travel from BFF to service?**

The caller-identity port fixes how a handler *reads* the caller; this is how it *arrives*.
A signed header or a token the service validates are both consistent with the seam. Services
are not publicly exposed, which widens the options but does not remove the decision: a
request reaching the Customer API without a verifiable identity must be refused by the
service itself, not merely by the BFF.

mTLS was listed here earlier and does not belong: it authenticates the *BFF* to the service,
since the certificate subject is a service identity, not a person. The user's identity would
still have to travel separately. It is orthogonal channel hardening, available later, not an
answer to this question.

*Narrowed by question 1.* With local credentials there is no external issuer, so forwarding
a provider's access token is out.

**Answered: the BFF mints a short-lived JWT of its own and sends it as a bearer token.**

It carries the issuer and subject and nothing authorization depends on, per the seam. The
service validates it with `AddJwtBearer`, and the `ICallerIdentity` implementation reads the
resulting `ClaimsPrincipal`.

Chosen over a signed header for two reasons. Expiry is built in, so a leaked credential
stops working on its own rather than never. And it is the mechanism that survives question 1
being revisited: when Google or Entra is added, the BFF validates whatever that provider
issues and still mints the same internal token, so the Customer service never learns that
anything changed. The seam holds all the way down.

Key material is symmetric to begin with, supplied through configuration the way the Azure
DevOps PAT already is, never committed. Asymmetric signing becomes worth it only once
something other than the BFF issues these tokens.

**One subtlety this creates.** Adding JWT bearer *authentication* to the Customer API must
not bring `RequireAuthorization()` with it - that would short-circuit before the endpoint
filter and produce a bare 401, which question 5 ruled out. So the service authenticates
(populating the principal) and does **not** add authorization middleware; a missing or
invalid token leaves an absent identity, and the pipeline behaviour refuses inside the
envelope like any other failure.

**9. When a second provider meets an existing account, what links them?**

Out of scope to build, but the policy shapes what this spec must store, so it is recorded
now. Somebody registers with the provider question 1 picks; a year later they sign in with
Google. Three options:

- *Link automatically on a matching verified email.* Convenient, and a known account-takeover
  route when the provider has not actually verified the address.
- *Require them to be signed in already, then attach explicitly.* Safe, and one more step.
- *Treat them as separate accounts.* Honest, and widely hated.

Note what the first option needs and this spec does not have: `User` carries a `Name` and no
email at all, and `UserIdentity` carries no claims. If linking by email is ever wanted,
something has to store a verified address, which is a model change - cheaper to know now
than to discover then.

**Answered: explicit linking while signed in. No email is stored.**

The takeover route is closed by construction rather than by getting verification right, and
the model stays as small as it is today.

The cost is recorded rather than hidden: **password reset cannot be built either**, because
there is nowhere to send it. Spec 002 therefore ships sign-in, password change for someone
who knows their current password, and lockout - but not reset. An administrator resetting a
password for somebody stays the recovery path until an email address exists, and adding one
later is the same model change this answer defers, not a harder one.

**10. Does this spec scope what a caller can *see*, or only what they can *do*?**

Opened by the answer to question 4, and the one place where these answers leave a hole worth
naming rather than discovering.

Subtree scoping makes a permission check need a target. Requests that name one - update this
organization, delete that role - are fine: the behaviour resolves the target's organization
and compares. **List queries have no single target.** For them the correct behaviour is not
allow-or-deny but *filter*: return only the rows inside the caller's subtree. That is a query
concern, not a gate, and a pipeline behaviour cannot do it without rewriting the query.

So as things stand, a user in a child organization would be refused every write outside their
branch and still be able to `GET /api/organizations` and read the whole tree. The gate
closes; the window does not.

Two ways out: extend this spec to scope the read side as well, which means every list query
handler taking the caller's scope and filtering through `IReadDb`; or ship the gate now and
treat read scoping as the immediate next spec, accepting a known read-only leak between the
two. The second is defensible only if it is written down with an owner, which is what this
question is for.

**Answered: read scoping is in this spec. See *Read scoping* under Domain.**

Shipping a gate that closes writes and leaves reads open would mean announcing the hole is
fixed while a child organization can still read the whole tree - and "the next spec" is how
that becomes permanent. The work turns out to be mechanical: every entity that needs scoping
already carries an organization (`Application` and `Role` have `OrganizationId` today, `User`
gains one here, `Organization` is scoped by its own id), so it is one join pattern applied to
seven handlers.

**11. What stops somebody granting themselves more than they hold?**

Found while declaring the requirements. `Role` / `Write` lets a caller create a role with
any grants and assign it to themselves. Within their own subtree that makes role
administration equivalent to full administration, and nothing in this spec said so.

That is a defensible model - administering roles *is* powerful - but it has to be a decision
rather than a discovery. The alternative is a domain rule that a caller cannot grant what
they do not themselves hold, which is more machinery and would have to answer what happens
when somebody's own grant is later revoked.

**Answered: a caller cannot grant what they do not themselves hold.**

The alternative — leaving `Role` / `Write` equivalent to full administration inside a
subtree — makes the permission model decorative for anybody holding it, and "we wrote it
down" is not a control.

The rule is one sentence and has to be applied in three places, because leaving any of them
out leaks the whole thing: creating a role with grants beyond the caller's own, raising an
existing role's grants beyond them, and assigning a role that grants more than the caller
holds. Guard only assignment and somebody creates the role instead; guard only creation and
they update one.

Comparison is per entity type against the caller's effective level, so holding `Write`
covers granting `Read`. A grant naming an entity type this build does not know is **not**
covered: an unknown grant cannot be compared, and what cannot be compared cannot be
approved.

*Consequences:* the seeded administrator holds `Write` on every entity type, so bootstrapping
is unaffected. Revoking somebody's own grant does not retroactively invalidate roles they
handed out earlier — the rule governs the act of granting, not the grants already made. That
is a deliberate limit rather than an oversight: unwinding history would mean deciding whose
access to remove on somebody else's revocation.
