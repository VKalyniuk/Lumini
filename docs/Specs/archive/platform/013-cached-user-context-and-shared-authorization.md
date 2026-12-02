# 013 - Cached user context and shared authorization

- **Status:** Implemented
- **Tier:** 2
- **Services:** BuildingBlocks (Domain, Application, Infrastructure, Sdk), Customer, Platform.Web
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it moves the permission gate and its contracts from Customer into BuildingBlocks,
changes the namespace of published `Customer.Sdk` types, adds a new schema, and changes
how authorization reads its data.

## Problem

**Every request reads the caller from the database again.** `CallerScope`
(`Customer.Application/Authorization/CallerScope.cs`) runs these queries once per request:

- `UserIdentities` + `Users` to map `(Issuer, Subject)` to a user id;
- `UserMemberships` for the caller's application;
- `UserRoles` + `RoleAccesses` for the grants;
- `OrganizationClosures` for the ancestry of the organization the `org` claim requests.

`RequestAuthorizer` (`Customer.Application/Authorization/RequestAuthorizer.cs`) then adds
one to three more queries for the target: its owner, and then the owner's ancestry. None of
the answers is kept between requests, although they change only when an administrator
changes roles, memberships or the tree.

**Only Customer can authorize.** The gate is split across three places:

- **BuildingBlocks** has only the shell: `AuthorizationBehavior` and `IRequestAuthorizer`
  (`BuildingBlocks.Application/Authorization/`).
- **Customer.Sdk** has the policy's contracts: `RequiresPermissionAttribute`,
  `NoPermissionRequiredAttribute`, `IScopedRequest` and `IOrganizationScopedRequest`
  (`Customer.Sdk/Authorization/`), plus `EntityType` and `AccessType` (`Customer.Sdk/Roles/`).
- **Customer.Domain and Customer.Application** have the policy itself: `EffectivePermissions`
  and `AccessType` (`Customer.Domain/Roles/`), `ActiveOrganization` (`Customer.Domain/Users/`),
  and `RequestAuthorizer` with `CallerScope`.

A second service would have to copy all of that. It would also have to read Customer's
tables, which it does not own.

**The cache cannot hold what this needs.** `ICacheService` (`BuildingBlocks.Application/Caching/`)
stores strings of up to 1000 characters (`CacheEntryConfiguration.ValueMaxLength`). Its only
implementation, `Customer.Infrastructure/Caching/CacheService.cs`, is a table in the
`customer` schema written through `CustomerWriteDbContext`, so no other service can reach
it. `CacheKey.For` lower-cases its parts. Identity subjects are compared ordinally
(`11-Authentication-and-Authorization.md`, *Identity on the user*, rule 1), so a key built
that way would merge two distinct identities.

**Nothing runs after a commit.** `DispatchDomainEventsInterceptor` publishes domain events
in `SavingChangesAsync`, which is before the transaction commits. Nothing can safely act on
a change that has actually been stored.

## Outcome

1. **A user context is read from the cache, not rebuilt per request.** A `UserContext`
   (user id, application, membership organization, grants) is read through
   `IUserContextProvider` (BuildingBlocks).
   - The provider checks the cache first.
   - On a miss it asks the service's `IUserContextSource`, stores the answer, and returns it.
   - It answers at most once per request.
   - When the context is cached, resolving the caller runs no query against
     `user_identities`, `user_memberships`, `user_roles` or `role_accesses`. A handler
     that reads those tables for its own answer still does, and so does
     `ITargetOrganizations` when the *target* is a user (*Out of scope*).
2. **Organization ancestry is cached the same way.** `IOrganizationAncestry` (BuildingBlocks)
   answers an organization's ancestry: from the cache, or on a miss from the service's
   `IOrganizationAncestrySource`, then stored. Both the gate and the active-organization
   resolution use it.
3. **Reach stays SQL.** `ICallerScope.ReachableOrganizationsAsync` remains an
   `IQueryable<Guid>` over `OrganizationClosures`, composed into the scoped queries. It now
   takes its membership organization from the cached context instead of querying
   `user_memberships`.
4. **The gate lives in BuildingBlocks.** `RequestAuthorizer` and `AccessTypeMap` move to
   `BuildingBlocks.Application/Authorization/`; `EffectivePermissions`, `ActiveOrganization`
   and the domain `AccessType` move to `BuildingBlocks.Domain/Authorization/`; the request
   contracts move to `BuildingBlocks.Sdk/Authorization/`.
   - A service supplies three things: its `IUserContextSource`, its
     `IOrganizationAncestrySource`, and an `ITargetOrganizations` that maps a target
     (entity type id + target id) to the organization ids it belongs to.
   - Customer's decisions are unchanged: every existing `RequestAuthorizerTests` case keeps
     its verdict.
5. **The cache is a shared Postgres schema behind a typed interface.**
   - `ICacheService` takes and returns typed values.
   - Its implementation, `PostgresCacheService` in `BuildingBlocks.Infrastructure/Caching/`,
     stores them in the table `cache.entries`.
   - Every service that registers it reaches the same entries, because the database is the
     same physical one.
   - Moving to Redis means replacing that one registration. Nothing in Domain or Application
     changes.
6. **The cache is invalidated per entry, after the commit.**
   - Customer's domain-event handlers enqueue the keys a change makes stale into
     `ICacheInvalidation`.
   - `CommitUnitOfWorkBehavior` removes them only after `SaveChangesAsync` has succeeded.
   - A command that fails to commit removes nothing.
   - Only `CommitUnitOfWorkBehavior` flushes the queue. A `SaveChangesAsync` outside a
     command - `SeedAdministratorAsync` today - enqueues into a queue nobody flushes. That
     is acceptable while no such write changes what the authorization entries hold; one
     that does relies on the deployment-time flush (Open question 2).
7. **The sign-in throttle moves to the shared store** under the new interface, and the
   `customer.cache_entries` table is dropped.
8. **Only the owner of the authorization data writes authorization entries.** The
   `Identity`, `UserContext` and `OrganizationAncestry` entries are written and removed by
   the service that owns users, memberships, roles and the organization tree - Customer
   today - and by no other. A service that later reads them reads them, and on a miss asks
   the owner, which fills the entry. See Open question 3.

## Out of scope

- **Rights computed from the active organization.** Rights still apply at the membership's
  organization. That is the next spec (`11-...md`, *What is not here*).
- **The BFF's session lookup** (`ISessionStore.FindByTokenHashAsync` in `UseBffSession`). It
  stays a database read per request. Sessions are not cache-shaped
  (`09-Persistence-and-CQRS.md`, *Cache*).
- **Caching reach (descendants).** It stays a subquery (Outcome 3).
- **Caching target owners**: which organization a role or an application belongs to, and a
  user's memberships when the user is the *target*. These stay one query each in Customer's
  `ITargetOrganizations`. Only their ancestry is cached.
- **A second service, and everything only a second service needs.** No consumer outside
  Customer exists yet, so this spec ships no SDK-backed sources and no endpoint for one.
  These belong to the spec that adds the first consumer:
  - the resource through which another service fills the cache on a miss, and the
    `IUserContextSource` / `IOrganizationAncestrySource` adapters over it;
  - the token that service presents (the caller token's audience is `lumini:customer`, set
    in the AppHost);
  - read-only access for that service to the authorization entries (a `SELECT`-only grant
    on `cache`, or a Redis ACL), which is what enforces Outcome 8 rather than merely
    stating it.

  See Open questions 3, 4 and 6.
- **Moving the authorization data out of Customer.** Customer holds today only users,
  identities, credentials, memberships, roles, applications and the organization tree. Its
  extraction into a Platform service that owns that data - and with it the authorization
  entries - is a spec of its own, after this one. No read model of Customer's tables is
  built for another service, here or there: a copy fed by projection would turn "a role
  change takes effect on the next request" into "after the projection catches up".
- **Redis.** Only the interface is made ready for it.
- **The `Application` and `EntitySubTypeAccess` dimensions** of the permission tuple. They
  are unchanged and stay listed in `11-...md`.

## Contracts

### Moved to `BuildingBlocks.Sdk/Authorization/` (namespace `Kmg.Lumini.BuildingBlocks.Sdk.Authorization`)

These types are unchanged apart from their namespace. Every reference updates, including
the Customer contracts and the `Platform.Web` files that read `EntityType` and `AccessType`
(`Auth/AuthState.cs`, and the pages `Users.razor`, `UserDetail.razor`, `Roles.razor`,
`RoleDetail.razor`, `Applications.razor`, `ApplicationDetail.razor`, `Organizations.razor`,
`OrganizationDetail.razor`).

| Type | From |
|---|---|
| `RequiresPermissionAttribute` | `Customer.Sdk/Authorization/` |
| `NoPermissionRequiredAttribute` | `Customer.Sdk/Authorization/` |
| `IScopedRequest` | `Customer.Sdk/Authorization/` |
| `IOrganizationScopedRequest` | `Customer.Sdk/Authorization/` |
| `EntityType` | `Customer.Sdk/Roles/` |
| `AccessType` | `Customer.Sdk/Roles/` |

`EntityType` becomes the platform-wide mirror of the catalog: one role grants over every
service's entity types. `Customer.Domain`'s `EntityTypeAccess` stays the authority, and
`EntityTypeMirrorTests` keeps pinning the two together (see Open question 5). The JSON shape
does not change, because enum values and names are unchanged.

### No new resource

No endpoint is added. The resource another service would fill the cache through arrives
with that service (see *Out of scope* and Open questions 3 and 6).

## Domain

No aggregate changes and no new domain events.

### Moved to `BuildingBlocks.Domain/Authorization/`

- **`AccessType`**, from `Customer.Domain/Roles/`, with the same values (`Read = 1`,
  `Write = 2`). `Role`, `RoleAccess` and `RoleAccessGrantedDomainEvent` reference the new
  namespace. The stored integers are unchanged, so no migration is needed.
- **`EffectivePermissions`**, from `Customer.Domain/Roles/`. It now works on primitive ids:
  - The scope is `Guid?`.
  - Grants are keyed by entity-type id (`int`).
  - Its members keep their semantics: `None`, `Scope`, `OwnScope`, `Grants`,
    `From(Guid scope, IEnumerable<(int, AccessType)>)`, `Covers`, and `Allows(int entityTypeId,
    AccessType required, IReadOnlyCollection<Guid> targetAncestry)`.
  - It no longer filters unknown entity types, because BuildingBlocks has no catalog. The
    source filters them before it builds the grants: Customer's `UserContextSource` drops
    every id `EntityTypeAccess.FromId` does not know.
  - `Covers` still refuses an unknown id. An id that was filtered out is never held, so
    `Covers` returns false for it, as it does today.
  - `EffectivePermissions.For(OrganizationId, IEnumerable<Role>)` stays in Customer as a
    helper over the moved type, because it needs `Role`.
- **`ActiveOrganization.Resolve(Guid? membership, Guid? requested, IReadOnlyCollection<Guid> requestedAncestry)`**,
  from `Customer.Domain/Users/`. The requested organization is taken only when both of
  today's conditions hold: `requestedAncestry.Contains(requested)` (the ancestry is the
  requested organization's, so an empty one - an organization that no longer exists -
  never passes) and `requestedAncestry.Contains(membership)` (reach, which is what
  `User.Reaches([memberOf], ancestry)` answers for one membership). `Verify` (sign-in) and
  the BuildingBlocks `ICallerContext` both call it.

### New in `BuildingBlocks.Application`

**`Authorization/`:**

- `UserContext`: a record of `UserId`, `ApplicationId?`, `MembershipOrganizationId?` and
  `Grants`, an `IReadOnlyList<Grant>`. `Grant` is a record `Grant(int EntityTypeId,
  AccessType Access)`, **not a value tuple**: `System.Text.Json` serializes properties and
  ignores fields, and a `ValueTuple`'s `Item1`/`Item2` are fields, so a tuple would be
  stored as `{}` and read back as `(0, 0)` - every grant lost, every gated request refused
  from the first cache hit on. `Permissions()` is a **method**, not a property, so the
  derived `EffectivePermissions` is never serialized into the entry. It returns
  `EffectivePermissions.None` when there is no membership.
- `IUserContextSource.LoadAsync(Guid? applicationId, string issuer, string subject)` returns
  `UserContext?`, which is `null` when the identity maps to no user.
- `IUserContextProvider` / `UserContextProvider`:
  - Scoped, and memoizes one answer per request.
  - Throws `NotAuthenticatedException` with no caller, and `ForbiddenException` when the
    source finds no user.
  - It uses **two cache entries**, so that each can be invalidated from what an event knows:
    - `identity -> user id`;
    - `(user id, application) -> UserContext`, with the application written as `none` when
      the request names none.
  - **An absent answer is never cached.**
  - Both entries are stored with a **backstop lifetime of 1 hour**, as a constant in
    `AuthorizationCacheKeys`. Invalidation by event stays the mechanism; the lifetime only
    bounds how long an entry a missed invalidation left stale can live.
- `IOrganizationAncestrySource.LoadAsync(Guid organizationId)` and `IOrganizationAncestry`.
  An empty ancestry (unknown organization) is not cached. A known one is stored with no
  expiry, because organizations do not move.
- `ITargetOrganizations.ResolveAsync(int entityTypeId, Guid targetId)` returns the
  organization ids the target belongs to: one for most types, every membership's
  organization for a user. For an organization it is the id itself, unchecked, as today:
  an organization that does not exist is refused because its ancestry is empty, not
  because it resolves to nothing. For a role, an application or a user that does not
  exist, it is empty.
- `ICallerContext`: `ActiveOrganizationAsync` and `PermissionsAsync`, over the provider and
  the ancestry. Customer's `ICallerScope` keeps the same three members and delegates the
  first two to it. Their types change with the move, and every caller follows:
  - `PermissionsAsync` returns the BuildingBlocks `EffectivePermissions`, whose `Scope` is
    `Guid?` and whose `Covers` and `Allows` take entity-type ids (`int`);
  - `ActiveOrganizationAsync` keeps returning `OrganizationId?`: `ICallerScope` wraps the
    `Guid?` from `ICallerContext`, so its callers do not change;
  - the callers of `PermissionsAsync`, `Scope` or `Covers` that change are
    `Applications/Create`, `Applications/Get`, `Organizations/Create`, `Organizations/Get`,
    `Roles/Create`, `Roles/Get`, `Roles/GrantGuard`, `Users/Get`, `Users/GetCurrent`,
    `Users/MoveMembership` and `Users/Registration`. Their tests keep their verdicts.
- `RequestAuthorizer`: the current Customer logic, written against the ports above.
  `MembershipAncestriesOf`, `AncestryOf` and `OwnerOf` move into Customer's
  `ITargetOrganizations`.
- `AccessTypeMap`, from `Customer.Application/Roles/`: the gate maps the contract's
  `AccessType` (`BuildingBlocks.Sdk`) to the domain's (`BuildingBlocks.Domain`) through it,
  so it moves with the gate. Customer's handlers use the moved one.
- `AuthorizationCacheKeys`: `Identity(issuer, subject)`, `UserContext(userId, applicationId?)`
  and `OrganizationAncestry(organizationId)`. These keys **do not fold case**.

**`Caching/`:**

- `ICacheService` changes to:
  - `GetAsync<T>(string key, CancellationToken)` returns `T?`;
  - `SetAsync<T>(string key, T value, TimeSpan? lifetime, CancellationToken)`, where `null`
    means no expiry;
  - `RemoveAsync(string key, CancellationToken)`.

  **A value that does not deserialize is a miss.** `GetAsync` returns `default` and logs
  the key at `Warning`; the caller then asks its source and overwrites the entry. **Any
  other failure to read propagates** and fails the request: the cache is in the same
  database as the sources, so a cache that cannot be read means a source that cannot be
  read either, and falling back would only hide the outage. A `Redis` implementation may
  revisit this, because there the two fail independently.

  Nothing else is added: each of these maps to one Redis command (`GET`, `SET [EX]`, `DEL`).
  No prefix, tag or scan operation is added, because those are what would tie the interface
  to one store.
- `CacheKey.For` keeps its case folding, for the throttle. `CacheKey.ForExact(scope, parts)`
  digests the parts as given.
- `ICacheInvalidation.Remove(string key)` enqueues a key, removed after the commit.

### New in `BuildingBlocks.Infrastructure/Caching/`

- `CacheDbContext`: schema `cache`, table `entries`, with these columns:
  - `key` (varchar 200, PK);
  - `value` (`jsonb`);
  - `expires_at` (`timestamptz`, nullable, indexed).

  It is not a `WriteDbContext`: no aggregates, no events, and it writes immediately. Its
  migrations live in `BuildingBlocks.Infrastructure`, and their history table is
  `cache.__EFMigrationsHistory` (`MigrationsHistoryTable("__EFMigrationsHistory", "cache")`),
  as Customer's is `customer.__EFMigrationsHistory` and the BFF's `bff.__EFMigrationsHistory`.
- `CacheSchema.CreateIfNotExistsSql`, as `CustomerSchema` has: the schema has to exist
  before EF creates the history table in it, so it is created before the migrations run.
- `CacheValueSerializer`: the one place values are turned into `jsonb` and back, with the
  `System.Text.Json` options the cache uses. `TryDeserialize<T>` answers "no value" for a
  payload of the wrong shape instead of throwing. Extracted so that the round trip is unit
  tested, which `PostgresCacheService`'s SQL is not.
- `PostgresCacheService`: SQL as `CacheService` does today, over `CacheValueSerializer`.
  Expired rows are ignored on read and swept on write.
- `CacheInvalidationQueue`: scoped, implements `ICacheInvalidation`. `CommitUnitOfWorkBehavior`
  flushes it after `SaveChangesAsync` returns and clears it when the commit throws.
- `builder.AddPostgresCache(string connectionName)` registers the context and the service.
  It binds to the service's own connection, so `"customer"` for Customer, and needs no new
  AppHost resource. It migrates nothing: **Customer alone applies the cache migrations**,
  from its `MigrateDatabaseAsync` (`CacheSchema.CreateIfNotExistsSql`, then the cache
  context's `MigrateAsync`), and any other service only reads and writes entries
  (Open question 7).
- **A write model requires the cache** (Open question 10). `AddWriteDbContext` registers
  `CacheInvalidationQueue` (`TryAdd`, scoped) next to `CommitUnitOfWorkBehavior`, and a
  startup check that resolves `ICacheService` once. A service that registers a write model
  without `AddPostgresCache` fails to start, with a message naming `AddPostgresCache`,
  instead of failing every command at runtime. `ValidateOnBuild` is not enough on its own:
  it skips open-generic registrations, which is what the behavior is.
- `CommitUnitOfWorkBehavior` **never fails a request over a removal.** When a removal throws
  after a successful commit, it logs the key at `Error`, goes on with the other queued keys,
  and the command still answers with its result: the change is already stored, and an error
  would invite a retry of a command that succeeded. The entry then stays stale until its
  backstop lifetime ends (Open question 1).
- **Removals run with `CancellationToken.None`**, not the request's token. A client that
  disconnects after the commit would otherwise cancel the removal and leave a stale entry
  for up to the backstop lifetime, although nothing failed.

### Customer

- `customer.cache_entries` is dropped by a Customer migration. The migration is reversible
  (the `Down` recreates the table), but throttle counters are lost both ways, which is
  correct to lose. `CacheEntry`, `CacheEntryConfiguration` and `CacheService` are deleted.
- The `cache` schema is created by `CacheSchema` and the cache migrations, not by
  `CustomerSchema`.
- `Customer.Application/Authorization/` gains `UserContextSource`,
  `OrganizationAncestrySource` and `TargetOrganizations`. These are today's queries, moved.
  They are `internal`, so `AddApplication` registers them, together with the BuildingBlocks
  `UserContextProvider`, `OrganizationAncestry`, `CallerContext` and `RequestAuthorizer`.
- **Invalidation handlers** (`Customer.Application/Authorization/Invalidation/`). Each is
  `INotificationHandler<DomainEventNotification<T>>`. Each enqueues and removes nothing
  itself.

  | Event | Keys made stale |
  |---|---|
  | `RoleAccessGrantedDomainEvent`, `RoleAccessRevokedDomainEvent` | `UserContext(user, app)` for every `(UserId, ApplicationId)` in `UserRoles` holding the role |
  | `RoleAssignedToUserDomainEvent`, `RoleRemovedFromUserDomainEvent` | `UserContext(event.UserId, event.ApplicationId)` |
  | `UserJoinedOrganizationDomainEvent`, `UserLeftOrganizationDomainEvent`, `UserMembershipMovedDomainEvent` | `UserContext(event.UserId, event.ApplicationId)` |
  | `UserIdentityAddedDomainEvent`, `UserIdentityRemovedDomainEvent` | `Identity(event.Issuer, event.Subject)` |
  | `OrganizationDeletedDomainEvent` | `OrganizationAncestry(event.OrganizationId)` |

  The following need no invalidation, and the reasons are stated rather than assumed:
  - `RoleDeletedDomainEvent` and `ApplicationDeletedDomainEvent`: a role still held, or an
    application somebody is a member of, cannot be deleted (`Roles/Delete.cs`;
    `11-...md` rule 11).
  - `OrganizationCreatedDomainEvent`: a new organization has no cached ancestry yet.
  - Organizations never move: `Organization` has no re-parenting operation. So a cached
    ancestry stays true until the organization is deleted.
  - `ActiveOrganizationChangedDomainEvent`: the active organization is not part of the
    cached context. It is resolved per request from the `org` claim.
  - Rename events: names are not in the context.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Domain.UnitTests
- Allows_WithWriteAndReadRequired_IsTrue
- Allows_WithReadAndWriteRequired_IsFalse
- Allows_WhenScopeIsOnTheTargetsAncestry_IsTrue
- Allows_WhenScopeIsNotOnTheTargetsAncestry_IsFalse
- Allows_WithNoScope_IsFalse
- Allows_WithEmptyAncestry_IsFalse
- From_WithTwoGrantsForOneEntityType_KeepsTheHigher
- Covers_WithAGrantNotHeld_IsFalse
- Covers_WithALowerGrantThanHeld_IsTrue
- Covers_WithNoScope_IsFalseEvenForNoGrants
- Covers_WithScopeAndNoGrants_IsTrue
- OwnScope_WithNoScope_IsEmpty
- Resolve_WhenRequestedIsWithinReach_IsTheRequested
- Resolve_WhenRequestedIsOutOfReach_IsTheMembership
- Resolve_WithNoRequest_IsTheMembership
- Resolve_WithNoMembership_IsNull
- Resolve_WhenTheRequestedNoLongerExists_IsTheMembership
- Resolve_WhenTheAncestryDoesNotContainTheRequested_IsTheMembership

Kmg.Lumini.BuildingBlocks.Application.UnitTests
- GetAsync_WhenTheContextIsCached_DoesNotAskTheSource
- GetAsync_OnACacheMiss_AsksTheSourceAndStoresBothEntries
- GetAsync_OnACacheMiss_StoresBothEntriesWithTheBackstopLifetime
- GetAsync_WhenTheIdentityIsCachedButTheContextIsNot_AsksTheSourceOnce
- GetAsync_CalledTwiceInOneRequest_ReadsTheCacheOnce
- GetAsync_WithNoCaller_ThrowsNotAuthenticated
- GetAsync_WhenTheSourceFindsNoUser_ThrowsForbiddenAndCachesNothing
- GetAsync_WithNoApplication_KeysTheContextOnNone
- GetAsync_WhenTheCacheThrows_PropagatesWithoutAskingTheSource
- AncestryOf_WhenCached_DoesNotAskTheSource
- AncestryOf_OnACacheMiss_StoresTheAnswerWithNoExpiry
- AncestryOf_WhenTheSourceAnswersEmpty_CachesNothing
- ActiveOrganizationAsync_WhenTheClaimIsWithinReach_IsTheClaim
- ActiveOrganizationAsync_WhenTheClaimIsOutOfReach_IsTheMembershipOrganization
- ActiveOrganizationAsync_WithNoMembership_IsNull
- PermissionsAsync_WithNoMembership_IsNone
- PermissionsAsync_WithAMembership_IsScopedAtItWithTheContextsGrants
- Permissions_WithTwoGrantsForOneEntityType_KeepsTheHigher
- ToDomain_MapsEveryContractAccessType
- AuthorizeAsync_WithNoPermissionRequired_DoesNotReadTheContext
- AuthorizeAsync_WithNoDeclaredRequirement_Refuses
- AuthorizeAsync_WithNoActiveOrganization_Refuses
- AuthorizeAsync_ScopedRequest_AsksTargetOrganizationsWithTheEntityTypeId
- AuthorizeAsync_ScopedRequestWithAnUnknownTarget_RefusesNamingThePermission
- AuthorizeAsync_ScopedRequestWithSeveralTargetOrganizations_AllowsWhenAnyOneIsInScope
- AuthorizeAsync_OrganizationScopedRequestNamingNone_IsGatedOnTheActiveOrganization
- AuthorizeAsync_UntargetedRequest_IsGatedOnTheOwnScope
- AuthorizeAsync_WithAnEntityTypeNotHeld_Refuses
- ForExact_WithPartsDifferingOnlyInCase_GivesDifferentKeys
- For_WithPartsDifferingOnlyInCase_GivesTheSameKey
- Identity_WithSubjectsDifferingOnlyInCase_GivesDifferentKeys
- UserContext_WithNoApplication_DiffersFromEveryApplication

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- Handle_WhenTheCommitSucceeds_RemovesTheQueuedKeysAfterSaving
- Handle_WhenTheCommitThrows_RemovesNothing
- Handle_WithNothingQueued_RemovesNothing
- Handle_WhenARemovalThrowsAfterTheCommit_LogsAndReturnsTheResponse
- Handle_WhenOneRemovalThrows_StillRemovesTheOtherQueuedKeys
- Handle_WhenTheRequestIsCancelledAfterTheCommit_StillRemovesTheQueuedKeys
- AddPostgresCache_RegistersNoMigrationStep
- Remove_SameKeyTwice_IsRemovedOnce
- CacheDbContext_UsesTheCacheSchema
- CacheDbContext_KeepsItsMigrationHistoryInTheCacheSchema
- AddPostgresCache_RegistersOneCacheServicePerScope
- AddWriteDbContext_RegistersOneInvalidationQueuePerScope
- AddWriteDbContext_WithoutACacheService_FailsAtStartupNamingAddPostgresCache
- RoundTrip_UserContext_KeepsEveryGrant
- RoundTrip_UserContext_KeepsTheMembershipAndTheApplication
- RoundTrip_Ancestry_KeepsEveryOrganizationInOrder
- TryDeserialize_WithAPayloadOfAnotherShape_IsNoValue
- Serialize_UserContext_DoesNotWriteThePermissions

Kmg.Lumini.Customer.Domain.UnitTests
- EffectivePermissionsTests and ActiveOrganizationTests move to
  BuildingBlocks.Domain.UnitTests (named above); For_WithTwoRolesGrantingOneEntityType_KeepsTheHigher
  stays here for the Role-based helper

Kmg.Lumini.Customer.Application.UnitTests
- LoadAsync_WithAKnownIdentityAndMembership_ReturnsTheMembershipAndTheApplicationsGrants
- LoadAsync_WithRolesOnTwoApplications_ReturnsOnlyTheRequestsApplication
- LoadAsync_WithAGrantForAnUnknownEntityType_DropsIt
- LoadAsync_WithNoMembershipInTheApplication_ReturnsNoMembershipAndNoGrants
- LoadAsync_WithAnUnknownIdentity_ReturnsNull
- ResolveAsync_ForAnOrganization_IsTheOrganizationItself
- ResolveAsync_ForARole_IsTheRolesOrganization
- ResolveAsync_ForAnApplication_IsTheApplicationsOrganization
- ResolveAsync_ForAUser_IsEveryMembershipsOrganizationInEveryApplication
- ResolveAsync_ForAnUnknownRoleApplicationOrUser_IsEmpty
- ResolveAsync_ForAnUnknownOrganization_IsTheIdUnchecked
- Handle_RoleAccessGranted_QueuesTheContextOfEveryHolderInTheirApplication
- Handle_RoleAccessRevoked_QueuesTheContextOfEveryHolderInTheirApplication
- Handle_RoleAssignedToUser_QueuesThatUsersContextInThatApplication
- Handle_RoleRemovedFromUser_QueuesThatUsersContextInThatApplication
- Handle_UserJoinedOrganization_QueuesThatUsersContextInThatApplication
- Handle_UserLeftOrganization_QueuesThatUsersContextInThatApplication
- Handle_UserMembershipMoved_QueuesThatUsersContextInThatApplication
- Handle_UserIdentityRemoved_QueuesTheIdentity
- Handle_UserIdentityAdded_QueuesTheIdentity
- Handle_OrganizationDeleted_QueuesItsAncestry
- ReachableOrganizationsAsync_UsesTheMembershipOrganizationFromTheContext
- Verify_AfterTooManyFailures_IsThrottledThroughTheTypedCache
- every existing case in RequestAuthorizerTests, unchanged in name and verdict, run against
  the BuildingBlocks RequestAuthorizer composed with Customer's sources
- every existing case in CallerScopeTests, unchanged in verdict

Kmg.Lumini.Customer.Application.UnitTests (Authorization/)
- AddApplication_RegistersCustomersUserContextAncestryAndTargetSources
- EntityType_InBuildingBlocksSdk_MatchesTheDomainCatalogByIdAndName (EntityTypeMirrorTests)

Kmg.Lumini.Customer.Infrastructure.UnitTests
- AddInfrastructure_RegistersThePostgresCacheService
```

Behaviour that is deliberately not in a unit test: the SQL of `PostgresCacheService`, the
cache migration and Customer applying it at startup, and the race between a filler and a
removal. All of these need a real
database (`08-Testing-Strategy.md`, integration tier).

## Plan

The work is four slices. Each task builds and passes its tests on its own. Customer keeps
authorizing through its own `RequestAuthorizer` and `CallerScope` until task 8, so every
commit before it changes where types live, not what the gate decides.

1. **Moves (tasks 1-2).** The pure policy types go to `BuildingBlocks.Domain`, then the
   request contracts go to `BuildingBlocks.Sdk`. The contracts come before the
   BuildingBlocks gate even though *Sdk* sorts after *Application*, because the gate reads
   the attributes and cannot compile without them.
   - In task 1, `EffectivePermissions.From` stops filtering unknown entity types, so
     Customer's `CallerScope` takes over that filtering. Task 8 moves it into
     `UserContextSource`.
   - Customer's `RequestAuthorizer` keeps its `EntityTypeAccess.FromId` check until task 8.
2. **The cache (tasks 3-5).**
   - Task 3: the authorization cache model, with no store yet.
   - Task 4: the typed, shared store. The throttle switches to it in the same commit,
     because changing `ICacheService` breaks the old `CacheService`, and the two cannot
     coexist.
   - Task 5: invalidation after the commit.
3. **The shared gate (tasks 6-7).** The provider and the context, then the gate itself, in
   BuildingBlocks. Nothing composes them yet, except that Customer's handlers switch to the
   moved `AccessTypeMap` in task 7.
4. **The switch (tasks 8-9).**
   - Task 8: Customer starts authorizing through BuildingBlocks. The verdicts are pinned by
     the existing `RequestAuthorizerTests` and `CallerScopeTests`, which run unchanged.
   - Task 9: the handlers that invalidate entries when Customer's data changes. It comes
     last, because before task 8 nothing is cached, so nothing can go stale.

Task 10 is the close-out, which `/implement` does.

**Flags**

- **Migration:** task 4 adds two.
  - The cache's `InitialCreate` (`BuildingBlocks.Infrastructure`) creates `cache.entries`
    and `cache.__EFMigrationsHistory`.
  - Customer's `DropCacheEntries` drops `customer.cache_entries`.
  - Both are applied by Customer at startup: `CacheSchema`, then the cache migrations, then
    Customer's.
  - Throttle counters reset once. That is accepted (Outcome 7).
  - The `Down` of `DropCacheEntries` recreates the table empty.
- **Published SDK contract, breaking:** task 2 moves six types into
  `Kmg.Lumini.BuildingBlocks.Sdk.Authorization`.
  - It breaks source, not the wire: enum values, names and the JSON stay the same.
  - `Platform.Web` is updated in the same commit.
- **Deployment order:**
  - Task 4: Customer must start before anything that relies on the cache. Today that holds
    trivially, because Customer is the only service (Open question 7).
  - Task 5 makes `AddPostgresCache` mandatory for every service that registers a write
    model. Today only Customer does. The BFF uses its own `BffDbContext` and is not
    affected.
  - No manual cache flush is needed on the first deployment, because the store starts
    empty.
- **Authorization:** task 8 changes the path every gated request takes. Its verdicts are
  pinned by the existing tests, unchanged.

## Tasks

- [x] 1. BuildingBlocks.Domain: `AccessType`, `EffectivePermissions` and `ActiveOrganization` move out of Customer
  - `AccessType` goes to `BuildingBlocks.Domain/Authorization/` with the same values.
    `Role`, `RoleAccess`, `RoleAccessGrantedDomainEvent` and every other user switch to it.
    Stored integers are unchanged, so there is no migration.
  - `EffectivePermissions` moves and works on primitive ids: the scope is `Guid?`, grants
    are keyed by `int`, and `From(Guid, IEnumerable<(int, AccessType)>)` no longer filters
    unknown ids.
    - `Covers` refuses an id it does not hold.
    - The Role-based `For` stays in Customer as a helper over the moved type.
  - `ActiveOrganization.Resolve(Guid?, Guid?, IReadOnlyCollection<Guid>)` moves and keeps
    both of today's conditions. `Verify` and `CallerScope` call it.
  - Customer adapts:
    - `CallerScope` drops every grant `EntityTypeAccess.FromId` does not know before
      `From`.
    - `ICallerScope.PermissionsAsync` returns the moved type.
    - `ActiveOrganizationAsync` keeps `OrganizationId?`.
    - The eleven handlers listed under *ICallerContext* follow `Scope` as `Guid?` and
      `int` ids.
    - `RequestAuthorizer` passes `entityType.Id`.
  - Tests (`Kmg.Lumini.BuildingBlocks.Domain.UnitTests`, `Authorization/`):
    - `EffectivePermissionsTests` and `ActiveOrganizationTests` move from
      `Customer.Domain.UnitTests` under these names:
      - `Allows_WithWriteAndReadRequired_IsTrue`
      - `Allows_WithReadAndWriteRequired_IsFalse`
      - `Allows_WhenScopeIsOnTheTargetsAncestry_IsTrue`
      - `Allows_WhenScopeIsNotOnTheTargetsAncestry_IsFalse`
      - `Allows_WithNoScope_IsFalse`
      - `Allows_WithEmptyAncestry_IsFalse`
      - `From_WithTwoGrantsForOneEntityType_KeepsTheHigher`
      - `Covers_WithAGrantNotHeld_IsFalse`
      - `Covers_WithALowerGrantThanHeld_IsTrue`
      - `Covers_WithNoScope_IsFalseEvenForNoGrants`
      - `Covers_WithScopeAndNoGrants_IsTrue`
      - `OwnScope_WithNoScope_IsEmpty`
      - `Resolve_WhenRequestedIsWithinReach_IsTheRequested`
      - `Resolve_WhenRequestedIsOutOfReach_IsTheMembership`
      - `Resolve_WithNoRequest_IsTheMembership`
      - `Resolve_WithNoMembership_IsNull`
      - `Resolve_WhenTheRequestedNoLongerExists_IsTheMembership`
      - `Resolve_WhenTheAncestryDoesNotContainTheRequested_IsTheMembership`
    - Existing cases with no counterpart above move under their own names.
    - `Kmg.Lumini.Customer.Domain.UnitTests`: `For_WithTwoRolesGrantingOneEntityType_KeepsTheHigher`.
    - Kept and still green: every Customer.Application test touching permissions.
- [x] 2. BuildingBlocks.Sdk: the authorization contracts, `EntityType` and `AccessType` move out of `Customer.Sdk`
  - `RequiresPermissionAttribute`, `NoPermissionRequiredAttribute`, `IScopedRequest`,
    `IOrganizationScopedRequest`, `EntityType` and `AccessType` move to
    `BuildingBlocks.Sdk/Authorization/`. They are unchanged apart from the namespace.
  - Every Customer contract, handler and test updates its usings, and so do
    `Platform.Web/Auth/AuthState.cs` and the eight pages listed under *Contracts*.
  - **Published SDK contract, breaking (source only).**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Authorization/EntityTypeMirrorTests`):
    - `EntityType_InBuildingBlocksSdk_MatchesTheDomainCatalogByIdAndName`, which replaces
      today's mirror test.
- [x] 3. BuildingBlocks.Application: `UserContext`, `Grant`, `AuthorizationCacheKeys` and `CacheKey.ForExact`
  - `UserContext` with `IReadOnlyList<Grant>` and the `Permissions()` method.
  - `AuthorizationCacheKeys` holds the three keys and the 1-hour backstop constant, over
    `CacheKey.ForExact`.
  - `CacheKey.For` is unchanged.
  - Tests (`Kmg.Lumini.BuildingBlocks.Application.UnitTests`):
    - `Caching/CacheKeyTests`:
      - `ForExact_WithPartsDifferingOnlyInCase_GivesDifferentKeys`
      - `For_WithPartsDifferingOnlyInCase_GivesTheSameKey`
    - `Authorization/AuthorizationCacheKeysTests`:
      - `Identity_WithSubjectsDifferingOnlyInCase_GivesDifferentKeys`
      - `UserContext_WithNoApplication_DiffersFromEveryApplication`
    - `Authorization/UserContextTests`:
      - `Permissions_WithTwoGrantsForOneEntityType_KeepsTheHigher`
- [x] 4. The cache becomes a typed, shared `cache.entries` store, and the sign-in throttle moves onto it
  - `ICacheService` becomes typed (`GetAsync<T>`, `SetAsync<T>` with `TimeSpan?`,
    `RemoveAsync`, each taking a `CancellationToken`).
  - In `BuildingBlocks.Infrastructure/Caching/`:
    - `CacheDbContext`, with its history table in `cache`;
    - `CacheSchema`;
    - `CacheValueSerializer`;
    - `PostgresCacheService`: an undeserializable value is a miss logged at `Warning`, and
      any other failure propagates;
    - the cache's `InitialCreate` migration and its design-time factory;
    - `AddPostgresCache(connectionName)`.
  - Customer:
    - `AddInfrastructure` calls `AddPostgresCache("customer")`.
    - `MigrateDatabaseAsync` creates the `cache` schema and applies the cache migrations
      before its own.
    - `CacheEntry`, `CacheEntryConfiguration` and `CacheService` are deleted.
    - `DropCacheEntries` migration.
    - The throttle in `Verify` reads and writes a typed counter.
  - **Migration: two** (see *Flags*).
  - Tests:
    - `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`, `Caching/`:
      - `RoundTrip_UserContext_KeepsEveryGrant`
      - `RoundTrip_UserContext_KeepsTheMembershipAndTheApplication`
      - `RoundTrip_Ancestry_KeepsEveryOrganizationInOrder`
      - `TryDeserialize_WithAPayloadOfAnotherShape_IsNoValue`
      - `Serialize_UserContext_DoesNotWriteThePermissions`
      - `CacheDbContext_UsesTheCacheSchema`
      - `CacheDbContext_KeepsItsMigrationHistoryInTheCacheSchema`
      - `AddPostgresCache_RegistersNoMigrationStep`
      - `AddPostgresCache_RegistersOneCacheServicePerScope`
    - `Kmg.Lumini.Customer.Application.UnitTests`, `Credentials/`:
      - `Verify_AfterTooManyFailures_IsThrottledThroughTheTypedCache`
      - Kept and still green: the existing throttle cases, against the typed substitute.
    - `Kmg.Lumini.Customer.Infrastructure.UnitTests`:
      - `AddInfrastructure_RegistersThePostgresCacheService`
- [x] 5. BuildingBlocks: queued cache invalidation is flushed after the commit, and a write model requires the cache
  - `ICacheInvalidation` (`BuildingBlocks.Application/Caching/`).
  - `CacheInvalidationQueue` (`BuildingBlocks.Infrastructure/Caching/`): scoped, and
    de-duplicating.
  - `CommitUnitOfWorkBehavior` takes the queue and `ICacheService`:
    - after `SaveChangesAsync` it removes each key with `CancellationToken.None`;
    - a key whose removal fails is logged at `Error`, and the behavior moves on to the
      next;
    - the queue is cleared when the commit throws.
  - `AddWriteDbContext` registers the queue (`TryAdd`) and a startup check that resolves
    `ICacheService` and fails the start with a message naming `AddPostgresCache`.
  - Tests (`Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`):
    - `Persistence/CommitUnitOfWorkBehaviorTests`:
      - `Handle_WhenTheCommitSucceeds_RemovesTheQueuedKeysAfterSaving`
      - `Handle_WhenTheCommitThrows_RemovesNothing`
      - `Handle_WithNothingQueued_RemovesNothing`
      - `Handle_WhenARemovalThrowsAfterTheCommit_LogsAndReturnsTheResponse`
      - `Handle_WhenOneRemovalThrows_StillRemovesTheOtherQueuedKeys`
      - `Handle_WhenTheRequestIsCancelledAfterTheCommit_StillRemovesTheQueuedKeys`
      - Kept and still green: the existing concurrency-translation cases.
    - `Caching/CacheInvalidationQueueTests`:
      - `Remove_SameKeyTwice_IsRemovedOnce`
    - `Persistence/DbContextRegistrationExtensionsTests`:
      - `AddWriteDbContext_RegistersOneInvalidationQueuePerScope`
      - `AddWriteDbContext_WithoutACacheService_FailsAtStartupNamingAddPostgresCache`
- [x] 6. BuildingBlocks.Application: the cached user context, the cached ancestry, and `ICallerContext`
  - `IUserContextSource`, `IUserContextProvider` and `UserContextProvider`:
    - two entries, each with the backstop lifetime;
    - an absent answer is never cached;
    - one answer per request.
  - `IOrganizationAncestrySource`, `IOrganizationAncestry` and `OrganizationAncestry`: a
    known ancestry is stored with no expiry, and an empty one is not cached.
  - `ICallerContext` and `CallerContext`: `ActiveOrganizationAsync` from the `org` claim
    through `ActiveOrganization.Resolve`, and `PermissionsAsync` from the context.
  - Nothing composes these yet.
  - Tests (`Kmg.Lumini.BuildingBlocks.Application.UnitTests`, `Authorization/`):
    - `UserContextProviderTests`:
      - `GetAsync_WhenTheContextIsCached_DoesNotAskTheSource`
      - `GetAsync_OnACacheMiss_AsksTheSourceAndStoresBothEntries`
      - `GetAsync_OnACacheMiss_StoresBothEntriesWithTheBackstopLifetime`
      - `GetAsync_WhenTheIdentityIsCachedButTheContextIsNot_AsksTheSourceOnce`
      - `GetAsync_CalledTwiceInOneRequest_ReadsTheCacheOnce`
      - `GetAsync_WithNoCaller_ThrowsNotAuthenticated`
      - `GetAsync_WhenTheSourceFindsNoUser_ThrowsForbiddenAndCachesNothing`
      - `GetAsync_WithNoApplication_KeysTheContextOnNone`
      - `GetAsync_WhenTheCacheThrows_PropagatesWithoutAskingTheSource`
    - `OrganizationAncestryTests`:
      - `AncestryOf_WhenCached_DoesNotAskTheSource`
      - `AncestryOf_OnACacheMiss_StoresTheAnswerWithNoExpiry`
      - `AncestryOf_WhenTheSourceAnswersEmpty_CachesNothing`
    - `CallerContextTests`:
      - `ActiveOrganizationAsync_WhenTheClaimIsWithinReach_IsTheClaim`
      - `ActiveOrganizationAsync_WhenTheClaimIsOutOfReach_IsTheMembershipOrganization`
      - `ActiveOrganizationAsync_WithNoMembership_IsNull`
      - `PermissionsAsync_WithNoMembership_IsNone`
      - `PermissionsAsync_WithAMembership_IsScopedAtItWithTheContextsGrants`
- [x] 7. BuildingBlocks.Application: `RequestAuthorizer`, `ITargetOrganizations` and `AccessTypeMap`
  - `ITargetOrganizations` is the port.
  - `RequestAuthorizer` is today's logic over `ICallerContext`, `IOrganizationAncestry` and
    `ITargetOrganizations`.
  - `AccessTypeMap` moves from `Customer.Application/Roles/`, and Customer's handlers use
    the moved one.
  - Customer's own gate stays registered.
  - Tests (`Kmg.Lumini.BuildingBlocks.Application.UnitTests`, `Authorization/`):
    - `AccessTypeMapTests`:
      - `ToDomain_MapsEveryContractAccessType`
    - `RequestAuthorizerTests`:
      - `AuthorizeAsync_WithNoPermissionRequired_DoesNotReadTheContext`
      - `AuthorizeAsync_WithNoDeclaredRequirement_Refuses`
      - `AuthorizeAsync_WithNoActiveOrganization_Refuses`
      - `AuthorizeAsync_ScopedRequest_AsksTargetOrganizationsWithTheEntityTypeId`
      - `AuthorizeAsync_ScopedRequestWithAnUnknownTarget_RefusesNamingThePermission`
      - `AuthorizeAsync_ScopedRequestWithSeveralTargetOrganizations_AllowsWhenAnyOneIsInScope`
      - `AuthorizeAsync_OrganizationScopedRequestNamingNone_IsGatedOnTheActiveOrganization`
      - `AuthorizeAsync_UntargetedRequest_IsGatedOnTheOwnScope`
      - `AuthorizeAsync_WithAnEntityTypeNotHeld_Refuses`
- [x] 8. Customer authorizes through the BuildingBlocks gate over its own sources
  - New in `Customer.Application/Authorization/`:
    - `UserContextSource`, which drops unknown entity types, moved here from
      `CallerScope`;
    - `OrganizationAncestrySource`;
    - `TargetOrganizations`.
  - `CallerScope` delegates `PermissionsAsync` and `ActiveOrganizationAsync` to
    `ICallerContext`, and builds reach from the context's membership organization.
  - Customer's `RequestAuthorizer` is deleted.
  - `AddApplication` registers the three sources and the BuildingBlocks provider,
    ancestry, context and gate.
  - **Authorization:** the gate's path changes; its verdicts do not.
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Authorization/`):
    - `UserContextSourceTests`:
      - `LoadAsync_WithAKnownIdentityAndMembership_ReturnsTheMembershipAndTheApplicationsGrants`
      - `LoadAsync_WithRolesOnTwoApplications_ReturnsOnlyTheRequestsApplication`
      - `LoadAsync_WithAGrantForAnUnknownEntityType_DropsIt`
      - `LoadAsync_WithNoMembershipInTheApplication_ReturnsNoMembershipAndNoGrants`
      - `LoadAsync_WithAnUnknownIdentity_ReturnsNull`
    - `TargetOrganizationsTests`:
      - `ResolveAsync_ForAnOrganization_IsTheOrganizationItself`
      - `ResolveAsync_ForARole_IsTheRolesOrganization`
      - `ResolveAsync_ForAnApplication_IsTheApplicationsOrganization`
      - `ResolveAsync_ForAUser_IsEveryMembershipsOrganizationInEveryApplication`
      - `ResolveAsync_ForAnUnknownRoleApplicationOrUser_IsEmpty`
      - `ResolveAsync_ForAnUnknownOrganization_IsTheIdUnchecked`
    - `CallerScopeTests`:
      - `ReachableOrganizationsAsync_UsesTheMembershipOrganizationFromTheContext`
      - Every existing case, unchanged in verdict.
    - `RequestAuthorizerTests`: every existing case, unchanged in name and verdict, run
      against the BuildingBlocks `RequestAuthorizer` composed with Customer's sources over
      a substituted `ICacheService`.
    - `ConfigureApplicationTests` (the existing file at the project root, beside the password-policy cases):
      - `AddApplication_RegistersCustomersUserContextAncestryAndTargetSources`
- [x] 9. Customer: domain-event handlers queue the authorization entries a change makes stale
  - `Customer.Application/Authorization/Invalidation/` holds one
    `INotificationHandler<DomainEventNotification<T>>` per row of the table under
    *Customer*.
  - Each handler only enqueues into `ICacheInvalidation`.
  - The `RoleAccess*` handlers read the role's holders through `IReadDb`.
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Authorization/Invalidation/`):
    - `Handle_RoleAccessGranted_QueuesTheContextOfEveryHolderInTheirApplication`
    - `Handle_RoleAccessRevoked_QueuesTheContextOfEveryHolderInTheirApplication`
    - `Handle_RoleAssignedToUser_QueuesThatUsersContextInThatApplication`
    - `Handle_RoleRemovedFromUser_QueuesThatUsersContextInThatApplication`
    - `Handle_UserJoinedOrganization_QueuesThatUsersContextInThatApplication`
    - `Handle_UserLeftOrganization_QueuesThatUsersContextInThatApplication`
    - `Handle_UserMembershipMoved_QueuesThatUsersContextInThatApplication`
    - `Handle_UserIdentityRemoved_QueuesTheIdentity`
    - `Handle_UserIdentityAdded_QueuesTheIdentity`
    - `Handle_OrganizationDeleted_QueuesItsAncestry`
- [x] 10. Close-out
  - The durable rules move into `docs/Architecture/`:
    - `11-...md`: the gate in BuildingBlocks, the cached context, and invalidation;
    - `09-...md`: the shared `cache` schema, the typed `ICacheService`, flushing after the
      commit, and the read-failure policy;
    - `03-...md`: the contracts in `BuildingBlocks.Sdk`;
    - `10-...md`: `EntityType` as the platform-wide catalog;
    - `08-...md`: the new test locations.
  - The spec is archived and `Lumini.slnx` follows.

## Open questions

1. **A backstop expiry on cached authorization entries.** - *Answered 2026-10-04: 1 hour,
   and a failed removal never fails the request.*

   Targeted invalidation is the mechanism. Two cases still leave an entry stale:
   - **A filler racing a removal.** A request reads the old rows just before a commit and
     writes them to the cache just after the commit's removal ran.
   - **A removal that fails after the commit succeeded.** For example, the cache connection
     drops.

   `UserContext` and `Identity` entries therefore carry a 1-hour lifetime. Ancestry entries
   carry none, because organizations do not move.

   Failing the request was rejected. The change is already committed when the removal runs,
   so an error would report a failure that did not happen and invite a retry of a command
   that succeeded. The behaviour logs the key at `Error` and answers normally.

   The risk accepted, said out loud:
   - **For up to 1 hour after a missed invalidation**, the user it concerns keeps the access
     they had before the change. A revoked grant still works. A role removed, or a membership
     left or moved, still counts. A removed identity still maps to its user.
   - **The reverse case is only an inconvenience.** A newly granted right appears up to an
     hour late.
   - The hour runs from when the stale entry was *written*, so it is an upper bound and not
     a typical delay.
   - **Likelihood is low but not zero.** The cache is in the same Postgres database the
     commit just wrote to, so a removal failing right after a successful commit takes a
     connection dropping in between. The filler race needs a read and a commit to interleave
     on the same user within milliseconds.
   - **Recovery is manual.** The `Error` log names the key, and an operator who sees it can
     remove that entry or flush the cache. Nothing alerts on that log yet.
   - **It is not silent at the source.** The change itself is committed and audited by its
     domain event. Only its effect on authorization lags.
2. **Entries that outlive a deployment.** - *Answered 2026-10-04: they survive.* No version
   segment goes into the keys.
   - When a deployment changes seeded grants or the shape of `UserContext`, the cache is
     flushed by hand as a deployment step: `TRUNCATE cache.entries` today, `FLUSHDB` on Redis
     later.
   - This is an operational step, deliberately not an operation on `ICacheService`.
   - A flush also clears the sign-in throttle counters, which is correct to lose.
   - Until somebody does it, a stale context is bounded by the 1-hour backstop. A cached
     `UserContext` whose shape no longer deserializes must be treated as a miss, not as an
     error. Deserialization lives in `CacheValueSerializer`, and
     `TryDeserialize_WithAPayloadOfAnotherShape_IsNoValue` pins it.
3. **Where the SDK-backed sources live.** - *Answered 2026-10-06: out of scope, with the
   first consumer; and the owner of the authorization data is the only writer.*
   - A separate service holding a read model of Customer's tables and writing the cache
     for everybody was considered and rejected. There is no bus, so the read model would
     either read Customer's tables directly, against data ownership, or trail them through
     a projection, so that a change takes effect when the projection catches up rather
     than on the next request. It would also be a second copy of who may do what.
   - What that design wanted to keep is kept: **one writer**. The service that owns the
     authorization data writes and removes the entries (Outcome 8); another service reads
     them and, on a miss, asks the owner for facts - the context and the ancestry - not
     for a verdict. The verdict stays in the reading service's `RequestAuthorizer`,
     because only that service knows which organization its targets belong to
     (`ITargetOrganizations`).
   - Customer holds nothing but that data today, so it is the owner. Moving it into a
     Platform service of its own is a later spec (*Out of scope*).
   - The adapters and the resource they call are not built here: with no consumer, nothing
     would compose them, and the resource would stand open for no reason (question 6).
4. **The caller token across services.** - *Answered 2026-10-06: out of scope, with the
   first consumer.* A service calling the owner on a miss needs a token the owner accepts,
   and its audience is `lumini:customer` (`AppHost`, `CallerToken__Audience`). The
   candidates stay recorded for that spec:
   - forwarding the inbound token;
   - per-audience tokens minted by the BFF;
   - a service identity, which is absent today (`11-...md`).
5. **`EntityType` as a platform-wide catalog in `BuildingBlocks.Sdk`.** - *Answered
   2026-10-04: yes, one catalog for the whole platform.* Roles grant across every service, so
   there is one truth.
   - Adding a service's entity type edits `BuildingBlocks.Sdk`'s `EntityType`.
   - The authority, `EntityTypeAccess`, stays in Customer.Domain.
   - `EntityTypeMirrorTests` pins the two together by id and name.
6. **An ancestry query open to any authenticated caller.** - *Answered 2026-10-06: not
   built here, so nothing is open.* An earlier draft added
   `GetOrganizationAncestryQuery` for other services' cache misses. It would reveal the
   ancestry of any organization id, safe only while its resource stays out of the BFF's
   route table, and requiring reach instead would break the gate's use of it for targets
   outside reach, which must resolve so that they can be refused. With question 3 the
   query leaves this spec; the spec that adds the first consumer decides how it is
   guarded, together with question 4.
7. **Who migrates the `cache` schema.** - *Answered 2026-10-04: Customer.* Customer's
   `MigrateDatabaseAsync` applies the cache migrations. `AddPostgresCache` registers no
   migration step, so another service reads and writes entries and never touches the
   schema's shape. Because of this, Customer must be running before any other service relies
   on the cache. That holds today, since Customer is the only service.
8. **Moving the throttle into the shared store.** - *Answered 2026-10-04: yes.*
   `customer.cache_entries` is dropped, and the throttle uses the one shared
   `ICacheService`.

9. **A cache that cannot be read.** - *Answered 2026-10-07 (review): the request fails.*
   A value of the wrong shape is a miss (question 2). Any other read failure propagates.
   The cache sits in the same database as the sources, so falling back to them would not
   rescue the request; it would only hide the outage. Revisit when the store moves to
   Redis, where the two fail independently.
10. **A write model without a cache.** - *Answered 2026-10-07 (review): the cache is
    required.* `CommitUnitOfWorkBehavior` now needs the invalidation queue and the cache.
    A silent no-op queue was rejected: a missed invalidation would then be a configuration
    error nobody sees. Instead `AddWriteDbContext` registers the queue, and a service
    without `AddPostgresCache` fails at startup with a message naming it.

11. **Reach from more than one membership in one application.** - *Answered 2026-10-07
    (implementation, task 8): it cannot happen, so the context carries one.*
    - `user_memberships` is keyed by `(UserId, ApplicationId)`, and `User.AddMembership`
      refuses a second membership in the same application.
    - The old `CallerScope` still built reach from a list. Five handler tests relied on that
      with fixtures holding two memberships in one application:
      - in `GetReachableOrganizationsTests`: `GetReachableOrganizations_ReturnsEveryMembershipsSubtree`;
      - in `GetReachableOrganizationChildrenTests`:
        `GetReachableOrganizationChildren_WithNoParent_ReturnsTheRootsOfReach`,
        `GetReachableOrganizationChildren_WithNoParent_OrdersByLevelThenName`,
        `GetReachableOrganizationChildren_PagesBySkipAndTake` and
        `GetReachableOrganizationChildren_WithAnIncludedRootBeyondThePage_ExtendsThePageToIt`;
      - and two that still passed, but only by coincidence, since with one membership they no
        longer tested what their names say:
        `GetReachableOrganizationChildren_WithNoParent_CollapsesAMembershipNestedInAnother` and
        `GetReachableOrganizationChildren_WithNoParent_AnswersTheRootsWithNoParent`.
    - `UserContext` keeps the single `MembershipOrganizationId` this spec gave it.
    - Those tests are about the handlers (order, paging, several roots), not about scoping.
      They take an `ICallerScope` double that reaches the organizations they name, and keep
      their verdicts.

Every question is answered. Questions 3, 4 and 6 moved to *Out of scope* with their
reasoning, as this spec required of them.
