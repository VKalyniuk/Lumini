# 018 - Rights from the active organization

- **Status:** Implemented
- **Tier:** 2
- **Services:** Platform.Access, Customer (BuildingBlocks.Domain/Application shared by both)
- **Architecture docs:** docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: it changes how authorization decides, in a BuildingBlocks piece every service composes,
and it changes the service-to-service `authorization` contract and the shape of a cache entry.

## Problem

A caller's rights ignore where they stand. `UserContextSource`
(`Platform.Access.Application/Authorization/UserContextSource.cs`) loads the grants of **every**
role on the caller's membership in the application, and `UserContext.Permissions()`
(`BuildingBlocks.Application/Authorization/UserContext.cs`) unions all of them into
`EffectivePermissions`, scoped at the membership's organization. `CallerContext.PermissionsAsync`
asks for nothing else, so switching the active organization changes what a caller sees on a
list page but never what they may do.

A role goes on a membership from anywhere on its line - an ancestor of the membership
organization, the membership organization itself, or a descendant
(`10-Roles-and-Access.md`, *Assignment*, rule 2). A role defined in a descendant therefore
applies at the member's level today, over the member's whole subtree, including while the
member stands above the organization that defined it. Rule 1 in that section and the ⏳
*What a user may do in the organization they stand in* in `11-Authentication-and-Authorization.md`
both name this as a later spec. This is that spec.

The facts needed to decide differently are not in the context. `Grant` carries an entity type and
a level, not the organization of the role it came from, and neither does `GrantDto` in
`Platform.Access.Sdk/Authorization/`, which is how Customer's `AccessUserContextSource` gets the
context on a cache miss.

## Outcome

- **A role counts only while the caller stands at or below the organization it was defined in.**
  Given the caller's active organization A, a role on their membership counts exactly when the
  role's organization is A or an ancestor of A, up to the Platform root. A role defined in a
  descendant of A counts for nothing while the caller stands at A.
- The rule holds identically wherever `CallerContext.PermissionsAsync` is asked: the gate
  (`RequestAuthorizer`) in Access and in Customer, `GrantGuard`, `MoveMembership`'s check for
  `Role` `Write` over the target, and the `EffectiveAccesses` that `GetCurrentUserQuery` returns
  to the Web.
- Switching the active organization changes the result on the next request. Nothing is cached
  per active organization: the context keeps every role's grants, and the filtering happens per
  request against the active organization's (cached) ancestry.
- `CurrentUserDto.Roles` is unchanged: it lists every role on the membership, matching
  `GetUserRolesQuery` (`11-Authentication-and-Authorization.md`, *Refusals that say something*).
  Only `EffectiveAccesses` follows the active organization.
- A grant whose role organization is unknown (`RoleOrganizationId` is `null`) counts wherever
  the caller stands, exactly as every grant counts today. Only a context written before this
  change - by an older Access, or in an older cache entry - carries one; see *Contracts* and
  *Domain*.
- With no active organization the caller holds `EffectivePermissions.None`, as today.

An observer can check it: a member at P holding role R1 defined at P and role R2 defined at
P's child C sees R1's grants in `EffectiveAccesses` while standing at P, and R1's and R2's
while standing at C (or below C).

**Where the counted rights apply does not change** (Open question 1): `EffectivePermissions.Scope`
stays the membership's organization, so whatever counts reaches the whole membership subtree,
wherever the caller stands in it. A member at P with children C and D, holding a role defined
at P that grants `User` `Write`, still edits users in P, C, D and below while standing at C.
This spec changes only *which* roles count.

The consequence, accepted with that answer: a role defined at C, counted while the caller stands
at C or below, grants over the whole of P's subtree - P and C's sibling D included - which is
wider than the organization that defined it.

## Out of scope

- **Moving where rights apply** (`EffectivePermissions.Scope`) away from the membership's
  organization. Decided against in Open question 1; nowhere.
- **Reach and visibility.** `ICallerScope.ReachableOrganizationsAsync` stays the subtree of the
  membership; the switcher, by-id reads and list pages are unchanged by this spec.
- **A caller who holds nothing where they stand.** A user whose roles all lie below the
  organization they stand in holds no grant there, and the Web sends them to `/no-access`, whose
  `EmptyLayout` has no organization switcher, so they cannot switch to where their roles apply.
  They get there two ways: by landing there after sign-in (the membership's organization, or
  the remembered last one), and by switching there themselves - a member at P whose only role
  is defined at C switches to P or to C's sibling D. `SetActiveOrganizationCommand` remembers
  the switch, so the next sign-in lands there again and the user stays shut out until an
  administrator assigns a role higher up or moves the membership. Both decided on 2026-10-11
  as an accepted risk. Recorded as a ⚠️ in `11-Authentication-and-Authorization.md` at merge.
- **Removing the `null` path** of `RoleOrganizationId` once no older Access or cache entry can
  be left. A Tier 0 change, whenever somebody wants it; nothing depends on it.
- **Assignment rules.** Which roles may be put on a membership (`AssignRole`,
  `GetAssignableRolesQuery`, `User.RolesKeptOnMove`) is unchanged. A role below the membership
  can still be assigned; it now counts only while the caller stands at its organization or
  below it.
- The `Application` and `EntitySubTypeAccess` dimensions of the permission tuple - still ⏳.

## Contracts

**`Platform.Access.Sdk/Authorization/GrantDto`** gains the organization of the role the grant
came from:

```csharp
public record GrantDto(int EntityTypeId, AccessType Access, Guid? RoleOrganizationId = null);
```

Nullable, and defaulted, on purpose: Access always fills it, but a reader must be able to tell
"not sent" from an organization. See *Deployment order*.

It travels in `CallerContextDto.Grants`, answered by `GetCallerContextQuery`
(`GET /api/authorization/me/context`), which is service to service only and absent from the
BFF's route table. The route and the query are unchanged. `Grants` stays unmerged: the same
entity type may appear once per role.

No browser-facing contract changes. `CurrentUserDto` keeps its shape; what changes is which
grants `EffectiveAccesses` is computed from.

**Deployment order: there is none, so neither order may break.** One merge triggers
`pipelines/access.yml` and `pipelines/customer.yml` together - both include
`src/BuildingBlocks/**`, and Customer's also `Platform.Access.Sdk/**` - and they run
independently (Open question 3).

- *New Customer, old Access:* the `GrantDto` arrives without the field, reads as `null`, and
  counts wherever the caller stands - Customer decides exactly as it does today until Access
  catches up. Nothing is refused, and nothing is allowed that is not allowed today.
- *Old Customer, new Access:* Access's answer carries a field the old `GrantDto` does not
  have, which Refit's deserializer skips. A cache entry the new Access wrote has a property the
  old `Grant` does not know, which `CacheValueSerializer` refuses
  (`UnmappedMemberHandling.Disallow`), so the old Customer reads it as a miss and asks Access.
  It decides as today, only slower, until it is deployed.

The `null` reading is a compatibility path, not a policy: the new Access never produces it.

## Domain

No aggregate changes, no domain events, **no migration**. `roles.organization_id` already holds
the fact, and a role never changes organization (`Role.OrganizationId` is set only by
`Role.Create`) and organizations never move, so no new invalidation is needed: the events that
make a context stale today (`11-Authentication-and-Authorization.md`, *The cached caller*) still
cover it.

Changes, by layer:

- **`BuildingBlocks.Application/Authorization/Grant`** becomes
  `Grant(int EntityTypeId, AccessType Access, Guid? RoleOrganizationId = null)`.
- **`UserContext.Permissions()`** becomes `Permissions(IReadOnlyCollection<Guid> activeAncestry)`:
  it keeps the grants whose `RoleOrganizationId` is `null` or in `activeAncestry` and builds
  `EffectivePermissions` from those, scoped as today at `MembershipOrganizationId`. An empty
  ancestry keeps only the `null` ones. Still a method, so nothing derived is serialized into
  the cache.
- **`CallerContext.ResolvePermissionsAsync`** resolves the active organization first
  (`ActiveOrganizationAsync`, already memoized per request), returns
  `EffectivePermissions.None` when there is none, and otherwise passes the active
  organization's ancestry from `IOrganizationAncestry` to `UserContext.Permissions`.
  `ICallerContext`'s and `ICallerScope`'s doc comments are corrected to say so.
- **`EffectivePermissions`** is unchanged: it still takes one scope and already-filtered grants.
  Its remark that "every grant shares one Scope" stays true.
- **`Platform.Access.Application/Authorization/UserContextSource`** projects each grant with its
  role's `OrganizationId` (a join of `RoleAccesses` to `Roles`).
- **`GetCallerContext`** maps `Grant.RoleOrganizationId` to `GrantDto.RoleOrganizationId`.
- **`Customer.Infrastructure/Authorization/AccessUserContextSource`** maps it back.
- **`GetCurrent`** is unchanged in code: it already reads `ICallerScope.PermissionsAsync`.

**The cache entry changes shape, and needs no flush.** `CacheValueSerializer` is strict on
reading (`RespectRequiredConstructorParameters`, `RespectNullableAnnotations`,
`UnmappedMemberHandling.Disallow`), so a payload of another shape is a miss. A `Grant` written
before this change lacks only `RoleOrganizationId`, an *optional* constructor parameter
(`= null`), which is not required and so reads as `null` rather than failing. The default is what
makes this work; without it the old entry would be a miss, which is also safe, only slower. So
an old entry is not a miss: its grants
count as they do today, until an invalidation removes the entry or the hour's backstop expires
it, and the entry Access writes next carries the role organizations. For up to that hour after
the deploy a cached caller keeps today's rights rather than the narrower ones - nothing is
widened. Nobody runs `TRUNCATE cache.entries` for this change, and `CacheValueSerializer` is not
touched (Open question 2).

**Existing tests change with the signatures.** `new Grant(id, access)` still compiles, the new
parameter being defaulted, so only what calls `UserContext.Permissions()` or stubs its
inputs moves: `UserContextTests` and `CallerContextTests`
(`PermissionsAsync_WithAMembership_IsScopedAtItWithTheContextsGrants` among them) in
BuildingBlocks, `CacheValueSerializerTests` in BuildingBlocks.Infrastructure, and
`UserContextSourceTests` in Access, which call `Permissions()` directly. In Access, the `IReadDb` fixtures of every test that
composes the real gate through `TestDoubles.SharedGate` - `CallerScopeTests`, `RequestAuthorizerTests`,
`GetCurrentTests`, `GetReachableOrganizationsTests` and `ReachFixture` - gain the `Roles` set
`UserContextSource` now joins. Each is updated in the task that changes what it depends on.

**`docs/Architecture/` at merge.** These rules are rewritten, not appended to:

- `10-Roles-and-Access.md`, *Assignment*, rule 1 - "applies from the membership's organization
  down, wherever the role itself was defined ... a later spec" becomes: a role counts while
  the caller stands at its organization or below it, and applies from the membership's
  organization down.
- `11-Authentication-and-Authorization.md`, *Deciding* - "What" unions the roles counted at the
  active organization; "Where" loses "wherever the role itself was defined".
- `11`, *The cached caller* - a `UserContext`'s grants carry their role's organization; the
  active organization is still not in it.
- `11`, *What is not here* - the ⏳ *What a user may do in the organization they stand in* is
  removed, and the ⚠️ for the shut-out caller (*Out of scope*) is added.
- `EffectivePermissions`'s, `ICallerContext`'s and `ICallerScope`'s doc comments - code, not
  docs, but the same rule.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Application.UnitTests
- UserContextTests
  - Permissions_RoleAtTheActiveOrganization_CountsItsGrants
  - Permissions_RoleAboveTheActiveOrganization_CountsItsGrants
  - Permissions_RoleAtThePlatformRoot_CountsItsGrants
  - Permissions_RoleBelowTheActiveOrganization_IgnoresItsGrants
  - Permissions_RoleInAnotherBranch_IgnoresItsGrants
  - Permissions_SameEntityTypeFromCountedAndIgnoredRoles_TakesOnlyTheCountedLevel
  - Permissions_WithAnEmptyActiveAncestry_HoldsNoGrants
  - Permissions_GrantWithNoRoleOrganization_CountsWhereverTheCallerStands
  - Permissions_WithNoMembership_IsNone
  - Permissions_WithCountedGrants_IsScopedAtTheMembershipOrganization
- CallerContextTests
  - PermissionsAsync_WhenStandingAtTheMembership_IgnoresRolesDefinedBelowIt
  - PermissionsAsync_WhenSwitchedBelowARolesOrganization_CountsThatRole
  - PermissionsAsync_WithNoActiveOrganization_IsNone
  - PermissionsAsync_UsesTheActiveOrganizationsAncestry
  - PermissionsAsync_WhenSwitchedBelowTheMembership_StillReachesTheWholeMembershipSubtree
- RequestAuthorizerTests
  - AuthorizeAsync_GrantOnlyFromARoleBelowTheActiveOrganization_IsForbidden
  - AuthorizeAsync_StandingAtAChild_AllowsTheParentAndASiblingThroughARoleAtTheMembership

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- CacheValueSerializerTests
  - TryDeserialize_GrantWrittenWithoutRoleOrganization_ReadsItAsNull

Kmg.Lumini.Platform.Access.Application.UnitTests
- UserContextSourceTests
  - LoadAsync_WithRoles_CarriesEachGrantsRoleOrganization
- AuthorizationFactsTests
  - GetCallerContext_CarriesEachGrantsRoleOrganization
- CallerScopeTests
  - PermissionsAsync_StandingAboveARolesOrganization_IgnoresItsGrants
  - PermissionsAsync_SwitchedToARolesOrganization_CountsItsGrants
- GetCurrentTests
  - GetCurrentUser_WhenStandingAboveARolesOrganization_LeavesItsGrantsOutOfEffectiveAccesses
  - GetCurrentUser_WhenStandingAboveARolesOrganization_StillListsTheRole

Kmg.Lumini.Customer.Infrastructure.UnitTests
- AccessSourcesTests
  - AccessUserContextSource_CarriesEachGrantsRoleOrganization
  - AccessUserContextSource_GrantWithoutRoleOrganization_KeepsItWithNoRoleOrganization
```

Where each rule is pinned, and where it deliberately is not:

- **`GrantGuard` and `MoveMembership`'s `Role` `Write` check** consume
  `ICallerScope.PermissionsAsync` and decide nothing new. Their tests (`GrantGuardTests`,
  `MembershipAdministrationTests`) stub `ICallerScope` with `CallerScopes.Holding`, so a test
  there would assert the stub. The rule is pinned where the real gate is composed:
  `CallerScopeTests` over `TestDoubles.SharedGate`, and the BuildingBlocks tests above.
- **Customer's gate** is the BuildingBlocks `RequestAuthorizer` and `CallerContext`, pinned in
  `Kmg.Lumini.BuildingBlocks.Application.UnitTests`; Customer adds only the mapping in
  `AccessSourcesTests`.
- **"Nothing is cached per active organization"** has no test of its own:
  `AuthorizationCacheKeys.UserContext` keeps its signature, and `AuthorizationCacheKeysTests`
  already pins it.
- **The shut-out caller** is an accepted risk, not a behaviour; nothing tests it.

Test names follow the existing classes; `/plan` checks each against the method names actually
under test and corrects them there.

## Plan

Inside out, each slice green on its own. The order also keeps every intermediate `main`
deployable: until Access fills `RoleOrganizationId`, every grant reads as `null` and counts as
today, so no slice changes what anybody may do except slice 2, and slices 3 and 4 only carry
the fact across the service boundary.

1. **BuildingBlocks: the rule.** `Grant` gains the nullable role organization;
   `UserContext.Permissions` filters by the active organization's ancestry; `CallerContext`
   resolves that ancestry. Nothing yet sets the field, so behaviour in both services is
   unchanged - the rule is in place and inert.
2. **Access: the facts.** `UserContextSource` joins `Roles` and fills the field. This is the
   slice that changes behaviour, in Access and - through the shared cache, which Customer reads -
   in Customer for every cached caller.
3. **Access SDK: the contract.** `GrantDto` gains the field and `GetCallerContext` sends it.
4. **Customer: the read.** `AccessUserContextSource` maps it back, so a Customer cache miss
   decides like a hit.

No migration in any slice. No deployment order between any two (see *Deployment order*); the
rules in `docs/Architecture/` are folded in by `/implement` at close-out, not by a task.

## Tasks

- [x] 1. feat(authorization): count only the roles at or above the active organization
  - `BuildingBlocks.Application/Authorization/Grant.cs`: `Guid? RoleOrganizationId = null`.
  - `UserContext.Permissions(IReadOnlyCollection<Guid> activeAncestry)`: keep `null` or
    in-ancestry grants; scope unchanged.
  - `CallerContext.ResolvePermissionsAsync`: `None` without an active organization, else the
    active organization's ancestry from `IOrganizationAncestry`. Doc comments of
    `ICallerContext` and `EffectivePermissions` updated.
  - Existing callers of `Permissions()` in tests move to the new signature:
    `UserContextTests`, `CacheValueSerializerTests`, and `UserContextSourceTests` (Access,
    passing the membership's own ancestry).
  - Tests:
    - `UserContextTests`:
      `Permissions_RoleAtTheActiveOrganization_CountsItsGrants`,
      `Permissions_RoleAboveTheActiveOrganization_CountsItsGrants`,
      `Permissions_RoleAtThePlatformRoot_CountsItsGrants`,
      `Permissions_RoleBelowTheActiveOrganization_IgnoresItsGrants`,
      `Permissions_RoleInAnotherBranch_IgnoresItsGrants`,
      `Permissions_SameEntityTypeFromCountedAndIgnoredRoles_TakesOnlyTheCountedLevel`,
      `Permissions_WithAnEmptyActiveAncestry_HoldsNoGrants`,
      `Permissions_GrantWithNoRoleOrganization_CountsWhereverTheCallerStands`,
      `Permissions_WithNoMembership_IsNone`,
      `Permissions_WithCountedGrants_IsScopedAtTheMembershipOrganization`,
    - `CallerContextTests`:
      `PermissionsAsync_WhenStandingAtTheMembership_IgnoresRolesDefinedBelowIt`,
      `PermissionsAsync_WhenSwitchedBelowARolesOrganization_CountsThatRole`,
      `PermissionsAsync_WithNoActiveOrganization_IsNone`,
      `PermissionsAsync_UsesTheActiveOrganizationsAncestry`,
      `PermissionsAsync_WhenSwitchedBelowTheMembership_StillReachesTheWholeMembershipSubtree`,
    - `RequestAuthorizerTests` (BuildingBlocks):
      `AuthorizeAsync_GrantOnlyFromARoleBelowTheActiveOrganization_IsForbidden`,
      `AuthorizeAsync_StandingAtAChild_AllowsTheParentAndASiblingThroughARoleAtTheMembership`,
    - `CacheValueSerializerTests`:
      `TryDeserialize_GrantWrittenWithoutRoleOrganization_ReadsItAsNull`.
- [x] 2. feat(access): carry each grant's role organization in the user context
  - `Platform.Access.Application/Authorization/UserContextSource.cs`: project
    `RoleAccesses` joined to `Roles` with `role.OrganizationId`.
  - `ICallerScope.PermissionsAsync` doc comment: counted at the active organization, scoped
    at the membership's.
  - `IReadDb` fixtures composing `TestDoubles.SharedGate` gain matching `Roles` rows where they
    lack them (`CallerScopeTests`, `GetReachableOrganizationsTests`, `ReachFixture`; check
    `RequestAuthorizerTests` and `GetCurrentTests`, which already stub `Roles`), so a grant
    is not dropped by the join.
  - Tests: `UserContextSourceTests.LoadAsync_WithRoles_CarriesEachGrantsRoleOrganization`;
    `CallerScopeTests.PermissionsAsync_StandingAboveARolesOrganization_IgnoresItsGrants`,
    `CallerScopeTests.PermissionsAsync_SwitchedToARolesOrganization_CountsItsGrants`;
    `GetCurrentTests.GetCurrentUser_WhenStandingAboveARolesOrganization_LeavesItsGrantsOutOfEffectiveAccesses`,
    `GetCurrentTests.GetCurrentUser_WhenStandingAboveARolesOrganization_StillListsTheRole`.
  - **Behaviour change** for both services through the shared cache. No migration, no order.
- [x] 3. feat(access-sdk): send each grant's role organization to other services
  - `Platform.Access.Sdk/Authorization/GrantDto.cs`: `Guid? RoleOrganizationId = null`.
  - `GetCallerContext`: maps `Grant.RoleOrganizationId`.
  - Tests: `AuthorizationFactsTests.GetCallerContext_CarriesEachGrantsRoleOrganization`.
  - **Changes a published SDK contract** - additive and nullable, so an older Customer ignores
    it and a newer one reads its absence as `null`. No deployment order.
- [x] 4. feat(customer): read each grant's role organization from Access
  - `Customer.Infrastructure/Authorization/AccessUserContextSource.cs`: maps
    `GrantDto.RoleOrganizationId` to `Grant.RoleOrganizationId`.
  - Tests: `AccessSourcesTests.AccessUserContextSource_CarriesEachGrantsRoleOrganization`,
    `AccessSourcesTests.AccessUserContextSource_GrantWithoutRoleOrganization_KeepsItWithNoRoleOrganization`.

## Open questions

1. **Where do the counted rights apply?** Today `EffectivePermissions.Scope` is the membership's
   organization, and this spec keeps it. Asked on 2026-10-11 with the example "membership at P,
   switched to its child C"; the answer restated the filter ("take the roles from the active
   organization up to the Platform") and did not decide the scope. The choices:
   - **a. The active organization** - rights reach A and below. Standing at C, the caller can do
     nothing over P or C's siblings until they switch back. Changes `EffectivePermissions.From`'s
     scope argument, `OwnScope` for target-less requests, and makes the gate refuse by-id reads
     of organizations above A that `Organizations/GetById` answers today (403 instead of a
     result); `11`'s *Scoping what is read* would need rewording.
   - **b. The membership's organization** - only which roles count changes. A role
     defined at C, counted while standing at C, then grants over all of P's subtree, P and C's
     siblings included - wider than the organization that defined it.
   - **c. Per grant** - each counted role from the deeper of its own organization and the
     membership's. `EffectivePermissions` would carry a scope per grant.

   **Answer (2026-10-11): b.** The first reply chose b and added that the user has no access to
   entities of organizations above the active one until they switch up. That did not match b,
   so it was asked again with a concrete case: membership at P, children C and D, a role
   defined at P granting `User` `Write`, the caller standing at C - where may they edit users?
   The answer was "the whole subtree of P". The concrete case decides: the scope stays the
   membership's organization, and standing lower narrows which roles count, never where they
   apply. Pinned by `PermissionsAsync_WhenSwitchedBelowTheMembership_StillReachesTheWholeMembershipSubtree`
   and `AuthorizeAsync_StandingAtAChild_AllowsTheParentAndASiblingThroughARoleAtTheMembership`.
2. **What happens to a cache entry written before the change?** The first draft read the
   missing field as `Guid.Empty`, which no ancestry contains, so every old entry refused its
   holder for up to an hour unless somebody ran `TRUNCATE cache.entries` - and nothing in
   `pipelines/` or `deploy/` runs it, and it would have to run after *both* services were up.
   It asked whether to make the field required on deserialization instead.

   The premise was wrong: `CacheValueSerializer` already sets
   `RespectRequiredConstructorParameters`, so a missing non-nullable `Guid` would have been a
   miss, not `Guid.Empty`. Found while implementing task 1.

   **Answer (2026-10-11, from review): neither.** `RoleOrganizationId` is nullable and `null`
   counts as today, so an old entry keeps today's rights until it is invalidated or expires.
   No flush, no serializer change. Pinned by
   `TryDeserialize_GrantWrittenWithoutRoleOrganization_ReadsItAsNull` and
   `Permissions_GrantWithNoRoleOrganization_CountsWhereverTheCallerStands`.
3. **Do Access and Customer deploy in a fixed order?**

   **Answer (2026-10-11, from review): no.** One merge to `main` triggers `pipelines/access.yml`
   and `pipelines/customer.yml` independently - both include `src/BuildingBlocks/**`. The first
   draft assumed Access first, and a new Customer reading an old Access would have refused every
   gated request. The nullable field (question 2) makes both orders safe; see *Deployment order*.
   Pinned by `AccessUserContextSource_GrantWithoutRoleOrganization_KeepsItWithNoRoleOrganization`.
4. **Does the accepted risk of a shut-out caller cover switching, not only landing after
   sign-in?** Raised by review: a member can switch into an organization where they hold
   nothing, and the switch is remembered for the next sign-in.

   **Answer (2026-10-11): yes, accepted.** Recorded under *Out of scope*.
