# 006 - Active Organization: memberships per application, a default, and where the user is now

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer (Domain, Application, Infrastructure, Sdk, Api), BuildingBlocks (Domain, Application, Infrastructure, Api), Platform.Bff, Platform.Bff.Infrastructure, Platform.Web
- **Architecture docs:** docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 2 because it changes the persistence shape of both the `customer` schema (two new tables
and a backfill, and a concurrency version on `users`) and the `bff` schema (a session column),
changes published `Customer.Sdk`
contracts (`VerifyCredentialCommand`, `VerifiedCallerDto`, `CurrentUserDto`), adds a claim to
the caller token, touches authentication (sign-in refuses a person with no membership in the
application) and crosses Customer, BuildingBlocks, the BFF and the Web client.

## Problem

The user's decision, stated before this spec was written: the Platform application, and every
later application that lets people build organization subtrees inside it, gets the notion of an
**Active Organization** - the organization the user is currently in. Almost every other entity
will eventually be filtered by it. A user can be **joined to many organizations**, separately
per application, and **exactly one** of their organizations in an application is their
**Default**; the Default is where they land the first time they enter the application.

Nothing of that exists today:

- **A user belongs to exactly one organization.** `User.OrganizationId`
  (`Customer.Domain/Users/User.cs`) is a single restricted foreign key to `organizations`
  (`UserConfiguration`). There is no other link between a user and an organization.
- **A user is not linked to any application.** `Application` (`Customer.Domain/Applications/Application.cs`)
  belongs to one organization and has no relation to users. Anyone with a local credential
  signs in to the one BFF there is: `Verify` (`Customer.Application/Credentials/Verify.cs`)
  checks an address and a password and nothing about which application is being entered, and
  `VerifyCredentialCommand` carries no application.
- **The service does not read which application a request is for.** The BFF mints the `app`
  claim from `BffOptions.ApplicationId` (`CallerTokenFactory.ApplicationClaim`), but
  `Caller` (`BuildingBlocks.Application/Identity/Caller.cs`) is `(Issuer, Subject)` only, and
  `HttpCallerIdentity` never reads `app`. `11-Authentication-and-Authorization.md` records it as
  minted from day one precisely so this change is an enforcement change and not also a token
  change.
- **Everything a caller reaches is the subtree of `User.OrganizationId`.**
  `CallerScope.RootAsync`, `CallerScope.VisibleOrganizationsAsync` and
  `EffectivePermissions.Scope` are all that one organization. `GetCurrent` returns it as
  `CurrentUserDto.OrganizationId`, documented as "the caller's scope".
- **Nothing records where a person is, or was.** A session in the BFF (`Session`,
  `Platform.Bff.Infrastructure/Sessions/Session.cs`, stored as `SessionRow`) records the user
  and the application and nothing about an organization, and nothing in `customer` does either.

## Outcome

Observable end state.

### The model

1. **A membership is (user, application, organization).** New owned entity `UserMembership`
   in `Customer.Domain/Users/`, owned by the `User` aggregate the way `UserRole` and
   `UserIdentity` are, exposed as `User.Memberships`. It carries `UserId`, `ApplicationId`
   (a concrete `Application` instance, not an `ApplicationType` - user decision 1),
   `OrganizationId`, `IsDefault` and `JoinedAt`. A user holds a given
   (application, organization) pair once or not at all.

2. **`User.AddMembership(Application application, OrganizationId organizationId,
   IReadOnlyCollection<OrganizationId> organizationAncestry, DateTimeOffset joinedAt)`** adds a
   membership and raises `UserJoinedOrganizationDomainEvent`. It is a no-op, with no event,
   when the pair is already held. It takes the application rather than its id, the way
   `AssignRole` takes the role, so the organization rule cannot be bypassed with a mismatched
   pair: an organization whose ancestry does not contain `application.OrganizationId` - not at
   or below the application's own organization - raises `BusinessRuleException` (open
   question 2). Both paths that add a membership, rules 16 and 17, go through it. **The first membership a user gets in an application is its
   Default**, and raises `DefaultOrganizationChangedDomainEvent` as well: a user with any
   membership in an application always has exactly one Default there.

3. **`User.SetDefaultOrganization(ApplicationId, OrganizationId)`** makes a held membership the
   Default and clears the flag on the previous one, raising
   `DefaultOrganizationChangedDomainEvent`. A no-op when it is already the Default. Naming a
   pair the user does not hold raises `BusinessRuleException`: a Default is a membership, not
   an arbitrary organization.

4. **`User.RemoveMembership(ApplicationId, OrganizationId)`** removes a membership and raises
   `UserLeftOrganizationDomainEvent`; a no-op when it is not held. **Removing the Default
   reassigns it automatically** (user decision 6) to the remaining membership in that
   application with the **earliest `JoinedAt`**, ties broken by `OrganizationId`, and raises
   `DefaultOrganizationChangedDomainEvent` for it (open question 3). Removing the last
   membership in an application leaves no Default there, which is legal: that user can no
   longer enter the application (rule 12).

5. **Reach.** An organization X is **within reach** of a user in application A when some
   membership of theirs in A has its organization on X's path to the root - X's ancestry as
   `OrganizationClosure` stores it, X itself at depth 0 included. The rule is one pure method,
   `User.Reaches(ApplicationId, IReadOnlyCollection<OrganizationId> targetAncestry)`, with a
   static counterpart over raw pairs for the read path (rule 7), the same split
   `EffectivePermissions.For`/`From` already uses so the two sides cannot disagree.

6. **The last Active Organization is remembered per user and application** (user decision 5),
   so the next sign-in can start there. New owned entity `UserActiveOrganization` (`UserId`,
   `ApplicationId`, `OrganizationId`), at most one per application, exposed as
   `User.LastActiveOrganizations`.
   `User.ActivateOrganization(ApplicationId, OrganizationId, IReadOnlyCollection<OrganizationId> targetAncestry)`
   records it and raises `ActiveOrganizationChangedDomainEvent`. It accepts **any
   organization within reach** (user decision 4), not only one the user is a direct member
   of, and raises `BusinessRuleException` for anything else. Activating the organization
   already remembered is a no-op. This row is where the next session *starts*; where a
   session *is* belongs to that session (rule 9).

7. **A requested organization is honoured only while it is within reach.** New pure
   `ActiveOrganization.Resolve(memberships, requested, requestedAncestry)` in
   `Customer.Domain/Users/ActiveOrganization.cs`, where `memberships` is the user's
   `(OrganizationId, IsDefault)` pairs in one application and `requested` is an organization
   somebody asked for, or `null`:
   - `requested`, when there is one and it is within reach;
   - otherwise the Default;
   - otherwise `null` - no membership in the application.

   It is used twice with two different `requested` values: at sign-in with the remembered
   organization (rule 10), and on every request with the one the session carries (rule 11).
   Either way, an organization that has fallen out of reach since - its membership removed,
   say - quietly falls back to the Default rather than being honoured.

### The application and organization a request is for

8. **`Caller` gains `Guid? ApplicationId` and `Guid? ActiveOrganizationId`**, read by
   `HttpCallerIdentity` from the `app` claim (new constant
   `HttpCallerIdentity.ApplicationClaimType = "app"`, the value
   `CallerTokenFactory.ApplicationClaim` already mints) and the new `org` claim (rule 9,
   `HttpCallerIdentity.ActiveOrganizationClaimType = "org"`). A missing, blank or non-GUID
   claim is `null`, and the caller is still a caller: both are the request's context, not part
   of who the person is, and the credential routes (`CallerCredential`) need neither. Anything
   that needs one refuses without it. Neither is trusted as a grant: the service still decides
   what the application and the organization permit. `Caller`'s remark that it "carries
   nothing else" is rewritten to say what it carries and that none of it is a permission.

9. **The session holds where the user is now** (user decision on open question 1).
   - `Session` gains `Guid? ActiveOrganizationId`, `SessionRow` the matching nullable column
     `active_organization_id`. `SessionPolicy.Start` takes it as a parameter.
   - `CallerTokenFactory.Mint` adds the claim `org` (new constant
     `CallerTokenFactory.ActiveOrganizationClaim`) carrying it, and adds no `org` claim when it
     is `null`.
   - `ISessionStore` gains `SetActiveOrganizationAsync(Guid sessionId, Guid organizationId,
     CancellationToken)`.

   Two sessions of the same person - two browsers, two devices - can stand in different
   organizations. Tabs of one browser share one, because they share the one session token in
   `localStorage` (spec 005).

10. **Signing in starts the session in the right place.** `VerifyCredentialCommand` gains
    `Guid ApplicationId`, which the BFF fills from `BffOptions.ApplicationId` in
    `AuthEndpoints.SignInAsync`. Once the password has verified, `Verify` resolves the user's
    starting organization with rule 7, `requested` being their `LastActiveOrganizations` row
    for that application. `VerifiedCallerDto` gains `Guid? ActiveOrganizationId`, `null`
    meaning no membership in the application (rule 12). `SignInAsync` passes it to
    `SessionPolicy.Start`. So a first sign-in lands on the Default, and later ones on the last
    organization switched to (user decision 5).

11. **`ICallerScope` answers where the caller is now, re-checked on every request.** It gains
    `Task<OrganizationId?> ActiveOrganizationAsync(CancellationToken)`, resolved once per
    request by rule 7 with `requested` = `Caller.ActiveOrganizationId`, and `null` when the
    caller has no application or no membership in it. The claim is a request, not a fact: the
    BFF put it there, but reach is decided here, from the memberships as they are now.
    `CallerRecord` gains the caller's memberships in that application. **Nothing in this spec
    consumes it besides rules 13 to 15**: which lists and entities filter by the Active
    Organization is decided page by page when the current pages are reworked (user decision 3).

### Entering an application

12. **A user with no membership in an application cannot sign in to it** (user decision 6).
    `Verify` checks membership **after** the password has verified, so a refusal on membership
    costs what a successful sign-in costs and says nothing about an address to somebody without
    its password. When `VerifiedCallerDto.ActiveOrganizationId` is `null`, `SignInAsync`
    answers **403 with no session and no token** (open question 4), and `AuthState.SignInAsync`
    shows "You have no access to this application." A correct password still clears the
    throttle counter and still re-hashes a stale hash, member or not.

13. **Losing the last membership ends entry, not only the next sign-in** (open question 5).
    `RequestAuthorizer`, after it has let `[NoPermissionRequired]` requests through and before
    it reads permissions, raises `ForbiddenException` when `ICallerScope.ActiveOrganizationAsync`
    is `null` - no application, or no membership in it. The refusal lives in the authorizer and
    not in `CallerScope`, because only the authorizer knows whether a request is gated, and
    `GetCurrentUserQuery` resolves through the scope too (rule 15). `[NoPermissionRequired]`
    requests - `GetCurrentUserQuery`, the credential commands - still answer, so the client can
    tell the person why.

### Switching

14. **The user switches their Active Organization through the BFF, which moves the session.**
    - Customer: new `SetActiveOrganizationCommand { OrganizationId }` on a new resource,
      `IActiveOrganizationApi` / `ActiveOrganizationEndpoints.Resource = "active-organization"`,
      `PUT /api/active-organization`. `[NoPermissionRequired]` in the same way
      `ChangePasswordCommand` is: there is no parameter naming a user, so it can only ever act
      on the caller. The handler loads the caller's `User`, reads the target's ancestry from
      `OrganizationClosure`, and calls `ActivateOrganization` - which is what makes this the
      organization the next sign-in starts in. **An organization outside the caller's reach,
      or one that does not exist, answers not-found**, the same rule as a by-id read outside
      the subtree: the handler checks `User.Reaches` itself and throws `NotFoundException`
      before calling `ActivateOrganization`, whose `BusinessRuleException` (a 409) is the
      domain's backstop and never the answer. A caller with an application and no membership
      in it reaches nothing, so every organization answers not-found. A caller with no
      application answers forbidden.
    - **The resource is not proxied.** Like `credentials`, it is absent from the BFF's route
      table (`appsettings.json`, `ReverseProxy:Routes`), because a browser that reached it
      directly would move the remembered organization and leave its session where it was.
    - BFF: new route `POST /auth/active-organization` with body `{ organizationId }` in
      `AuthEndpoints`. It answers 401 without a session; otherwise sends
      `SetActiveOrganizationCommand` through `IActiveOrganizationApi` with the caller token,
      and **only on success** calls `ISessionStore.SetActiveOrganizationAsync`, answering 204.
      A refusal travels back as its status through the existing `Failure` helper, and the
      session stays where it was. The next request mints `org` from the new value.

    The component that calls this is a separate spec (open question 7).

15. **The client can learn where it is, and where it can go.**
    - `CurrentUserDto` gains `Guid? ActiveOrganizationId` (rule 11, `null` with no membership)
      and `IReadOnlyList<UserMembershipDto> Memberships` for the caller's application.
      `OrganizationId` keeps its meaning, the user's own organization (see *Out of scope*),
      and its XML comment stops calling it "the caller's scope".
    - `GetCurrent` takes `ICallerScope` and asks it for `ActiveOrganizationAsync` and the
      memberships, so the client is told what the gate uses rather than a second calculation.
      It keeps its own user lookup and its `NotFoundException` for an identity with no user,
      and asks the scope only after that lookup has found the user, so the scope's
      `ForbiddenException` for the same case is never the one raised.
    - New `GetReachableOrganizationsQuery`, `GET /api/users/me/organizations`,
      `[NoPermissionRequired]`, paginated like `GetOrganizationsQuery` and returning
      `OrganizationDto`: every organization within the caller's reach in their application,
      which is exactly the set `SetActiveOrganizationCommand` accepts. It is read-only and
      stays on the proxied `users` resource.
    - **Reach is what a user may see of the tree** (open question 10): every organization in
      every subtree rooted at one of their memberships, with its id, name and level, whatever
      the user's grants, and independently of `VisibleOrganizationsAsync` - a membership
      outside the user's own subtree is reached all the same. It is not a grant: nothing else
      about those organizations, and nothing in them, becomes readable through it.
      `ParentId` is `null` for an organization whose parent is outside reach, so the answer
      names no organization outside reach.
    - `AuthState.RefreshAsync` sets `AuthStatus.NoAccess` when `ActiveOrganizationId` is
      `null`, the same screen an empty grant set gets today. `Platform.Web` changes nothing
      else in this spec.

### Managing memberships

16. **Administrators manage memberships through the user.** New contracts on `IUserApi`, all
    `IScopedRequest` targeting the user, so the gate checks the caller reaches the user:

    | Contract | Route | Permission |
    |---|---|---|
    | `GetUserMembershipsQuery` | `GET /api/users/{userId}/memberships` | `User` `Read` |
    | `AddUserMembershipCommand` | `POST /api/users/{userId}/memberships` | `User` `Write` |
    | `RemoveUserMembershipCommand` | `DELETE /api/users/{userId}/memberships/{applicationId}/{organizationId}` | `User` `Write` |
    | `SetDefaultUserMembershipCommand` | `PUT /api/users/{userId}/memberships/{applicationId}/default` | `User` `Write` |

    The gate checks one target; the rest are the handler's, answered in this order:
    - an unknown application answers not-found. The application need not be visible to the
      caller - existence only (open question 2);
    - an organization outside the caller's `VisibleOrganizationsAsync` answers not-found, so
      nobody can hand a user reach into a branch they cannot see themselves;
    - `AddUserMembershipCommand` for an organization **not at or below the application's own
      organization** raises `BusinessRuleException` from `User.AddMembership` (rule 2, open
      question 2). For the Platform application, installed in the root, every organization
      qualifies;
    - then the aggregate decides: `AddUserMembershipCommand` for a pair already held and
      `RemoveUserMembershipCommand` for a pair not held are no-ops answering 204, and
      `SetDefaultUserMembershipCommand` for a pair not held raises `BusinessRuleException`
      (rule 3).

    The first two checks apply to all three commands. `GetUserMembershipsQuery` returns only
    the memberships in organizations the caller can see, so an administrator is never shown a
    membership that `RemoveUserMembershipCommand` would then answer as not-found.

    Removing a membership does not touch any session. A session standing in an organization
    that has left reach falls back to the Default on its next request (rule 11), and one with
    no membership left is refused (rule 13).

17. **A new user is a member where they were created** (open question 6). `Users/Create`
    adds a membership in the caller's application (`Caller.ApplicationId`) at the new user's
    `OrganizationId`, which as the first one is the Default. It goes through `User.AddMembership`
    like rule 16, so an organization outside the application's own organization is refused
    here too, with the same `BusinessRuleException`. `CreateUserCommand` is unchanged.
    A caller with no application answers forbidden, because there is nowhere to make the new
    user a member of. This keeps what is true today: a user created from the Platform can sign
    in to the Platform.

18. **Nothing is orphaned and nothing is deleted from under a user.**
    - `Organizations/Delete` refuses an organization that is somebody's membership with
      `BusinessRuleException` ("An organization with members cannot be deleted."), the same
      guard it has for applications, in front of a restricted foreign key.
    - `Applications/Delete` refuses an application anybody is a member of the same way
      ("An application with members cannot be deleted.").
    - A remembered last organization is not a membership and holds nothing up: its row
      cascades away with its organization or its application, and rule 7 falls back to the
      Default at the next sign-in. `sessions.active_organization_id` has no foreign key - the
      `bff` schema references nothing in `customer` - and a session pointing at a deleted
      organization falls back the same way on its next request.

### Creating

19. **Creates default to the Active Organization** (user decision 7) - **not in this spec**
    (open question 8). `ICallerScope.ActiveOrganizationAsync` is the primitive that decision
    needs; which create contracts drop their explicit `OrganizationId`, and the per-entity
    exceptions the user said will be named explicitly, arrive with the page rework.

## Out of scope

- **Filtering any list or entity by the Active Organization.** User decision 3: decided per
  page when the current pages are reworked. Every scoped query keeps filtering by
  `VisibleOrganizationsAsync` exactly as today.
- **What a user may do in the Active Organization.** User decision 2: roles stay attached to
  the user, `User.AssignRole` keeps requiring a role from the user's own organization, and
  `EffectivePermissions.Scope` stays `User.OrganizationId`. How rights are determined in the
  active organization is a later spec. This spec therefore changes **no authorization
  decision** except rule 13.
- **Replacing or removing `User.OrganizationId`.** It stays the organization that owns the user
  - where the user is administered, what `RequestAuthorizer.AncestryOf` resolves a user target
  to, what the role rule and the scope are anchored to. Whether it should eventually become
  just the first membership is for the rights spec above.
- **The organization switcher component.** A separate spec, because the component has to be
  designed (open question 7). This spec ships the contracts and the BFF route it will call.
- **Creates defaulting to the Active Organization.** Rule 19, open question 8.
- **A page that administers memberships.** Listing and editing a user's memberships in
  `Platform.Web` is part of the page rework; this spec ships the contracts (rule 16) and no
  page for them.
- **The existing unguarded delete of an organization that owns users.** `Organizations/Delete`
  does not check for users today and reaches the restricted foreign key as an opaque 500. It is
  a separate Tier 0 fix; rule 18 adds only the membership guard.

## Contracts

`Customer.Sdk`, new types under `Users/` unless named otherwise:

```
UserMembershipDto(Guid ApplicationId, Guid OrganizationId, string OrganizationName, bool IsDefault)

ActiveOrganizations/Commands/
[NoPermissionRequired]
SetActiveOrganizationCommand : ICommand                      { Guid OrganizationId }

[NoPermissionRequired]
GetReachableOrganizationsQuery : IPaginatedQuery<OrganizationDto>   { int Skip; int Take = 50 }

[RequiresPermission(User, Read)]
GetUserMembershipsQuery : IQuery<List<UserMembershipDto>>, IScopedRequest   { Guid UserId }
[RequiresPermission(User, Write)]
AddUserMembershipCommand : ICommand, IScopedRequest         { Guid UserId; Guid ApplicationId; Guid OrganizationId }
[RequiresPermission(User, Write)]
RemoveUserMembershipCommand : ICommand, IScopedRequest      { Guid UserId; Guid ApplicationId; Guid OrganizationId }
[RequiresPermission(User, Write)]
SetDefaultUserMembershipCommand : ICommand, IScopedRequest  { Guid UserId; Guid ApplicationId; Guid OrganizationId }
```

`GetUserMembershipsQuery` is not paginated for the reason `GetUserRolesQuery` gives: a small,
bounded set a caller always wants whole. It returns every application's memberships in
organizations the caller can see (rule 16); `CurrentUserDto.Memberships` returns only the
caller's application's.

New SDK client `IActiveOrganizationApi : ICustomerApi`, `[RestResource("active-organization")]`,
with `SetAsync(SetActiveOrganizationCommand)` on `PUT ""`, registered by `AddCustomerSdk` like
the others and mapped in a new `Customer.Api/Endpoints/ActiveOrganization.cs`.

Changed:

| Type | Change |
|---|---|
| `VerifyCredentialCommand` (`Credentials/Commands/`) | gains `Guid ApplicationId` |
| `VerifiedCallerDto` (`Credentials/`) | gains `Guid? ActiveOrganizationId` |
| `CurrentUserDto` (`Users/`) | gains `Guid? ActiveOrganizationId`, `IReadOnlyList<UserMembershipDto> Memberships` |
| `IUserApi` / `UserEndpoints` | the five routes in rules 15 and 16 |
| `Caller` (`BuildingBlocks.Application/Identity/`) | gains `Guid? ApplicationId`, `Guid? ActiveOrganizationId` |
| caller token (`CallerTokenFactory`) | gains the optional `org` claim |

`UserEndpoints` gains `ReachableOrganizations = "/me/organizations"`,
`Memberships = "/{userId}/memberships"`,
`Membership = "/{userId}/memberships/{applicationId}/{organizationId}"` and
`DefaultMembership = "/{userId}/memberships/{applicationId}/default"`. `/me/organizations` sits
next to `/me` in `Endpoints/Users.cs`; the literal outranks `{userId}` in either order.

The BFF's browser-facing surface:

| Route | Change |
|---|---|
| `POST /auth/sign-in` | gains one answer, **403** for a correct password and no membership (rule 12) |
| `POST /auth/active-organization` | new: `{ organizationId }` -> 204, 401 without a session, the service's status on refusal (rule 14) |

Every other status and body is unchanged.

Compatibility: `Platform.Bff` and `Platform.Web` ship in one image and are the only consumers
of `Customer.Sdk`, but Customer ships in another, and the two cannot roll at the same instant.
**Either order refuses sign-in between the two rollouts.** An old BFF against a new Customer
sends no `ApplicationId` (`Guid.Empty`), which is a member of nothing, so every sign-in answers
403. A new BFF against an old Customer gets a `VerifiedCallerDto` with no
`ActiveOrganizationId`, reads it as `null`, and answers 403 too. The window is accepted rather
than bridged, because a bridge is a compatibility path somebody has to remember to remove:
Customer rolls first and the BFF straight after (see *Plan* when it exists). Sessions already
open keep working in either order: an old BFF already mints `app`, the backfill gives every
user a Platform membership, and a session with no `org` is placed on the Default by rule 11
until the person switches.

## Domain

`User` (`Customer.Domain/Users/User.cs`) - the aggregate stays the consistency boundary; both
new collections are owned and mutated only through it:

- `_memberships` / `Memberships` of `UserMembership`, and `_lastActiveOrganizations` /
  `LastActiveOrganizations` of `UserActiveOrganization`.
- `AddMembership`, `RemoveMembership`, `SetDefaultOrganization`, `Reaches`,
  `ActivateOrganization` (rules 2 to 6).
- Invariant: **per application, a user with any membership has exactly one Default, and a user
  with none has none.** Every method above preserves it; nothing else can touch the flag.
- **Optimistic concurrency** (open question 9). `User` gains `int Version`, incremented by
  `AddMembership`, `RemoveMembership`, `SetDefaultOrganization` and `ActivateOrganization`
  whenever they change something, and by nothing else. It is mapped as a concurrency token, so
  a commit that changed memberships also updates the `users` row `WHERE version = <read>`,
  and a second writer that read the same version updates no row and fails. PostgreSQL's
  `xmin` is not enough on its own: it moves only when the `users` row is written, and adding
  or removing a membership writes only `user_memberships`. Without it two administrators
  removing two memberships at once can leave a user with memberships and no Default - which
  the partial unique index does not catch, because it forbids two Defaults, not none - and
  that user is refused at sign-in (rule 12) while still a member.
- A lost race surfaces at commit as EF Core's `DbUpdateConcurrencyException`.
  `CommitUnitOfWorkBehavior` (`BuildingBlocks.Infrastructure/Persistence/`) translates it into
  a new `ConcurrencyConflictException` (`BuildingBlocks.Domain/Exceptions/`), and
  `ResponseDecorator.StatusFor` answers it **409** with "It was changed by somebody else at the
  same time; reload and try again." Untranslated, the decorator reports it as an opaque 500.
  Both halves are in BuildingBlocks because neither knows anything about users. For
  `POST /auth/active-organization` a 409 travels back through `Failure` and the session stays
  where it was (rule 14).
- The class summary and `AssignRole`'s exception text stop saying a user "belongs to exactly
  one organization" and say instead that a user is *owned by* one organization and may be a
  member of many.

`ActiveOrganization` (`Customer.Domain/Users/ActiveOrganization.cs`) - static, pure (rule 7).

New domain events in `Customer.Domain/Users/Events/`:

- `UserJoinedOrganizationDomainEvent(UserId, ApplicationId, OrganizationId)`
- `UserLeftOrganizationDomainEvent(UserId, ApplicationId, OrganizationId)`
- `DefaultOrganizationChangedDomainEvent(UserId, ApplicationId, OrganizationId)`
- `ActiveOrganizationChangedDomainEvent(UserId, ApplicationId, OrganizationId)`

No handler logs them in this spec; `LogUserRegistered` is the only precedent and nothing asks
for more.

`JoinedAt` needs a clock. The Customer service has none registered today; `Users/Create` and
`AddUserMembership` take `TimeProvider`, registered as `TimeProvider.System` in
`AddApplication` (open question 3). The domain takes the instant as a parameter and never
reads a clock.

Persistence, `Customer.Infrastructure`:

- `user_memberships`: `user_id`, `application_id`, `organization_id`, `is_default`,
  `joined_at`. Primary key (`user_id`, `application_id`, `organization_id`). `user_id` cascades
  with the user; `application_id` and `organization_id` are **restricted** (rule 18). A
  **partial unique index** on (`user_id`, `application_id`) `WHERE is_default` is the net under
  the one-Default invariant. Index on `organization_id` and on `application_id` for the delete
  guards. `UserMembershipConfiguration`, plus `UserMembershipReadModel` and its read-side
  configuration, exposed on `IReadDb` as `UserMemberships`.
- `user_last_active_organizations`: `user_id`, `application_id`, `organization_id`. Primary key
  (`user_id`, `application_id`). All three foreign keys cascade.
  `UserActiveOrganizationConfiguration`, `UserActiveOrganizationReadModel`,
  `IReadDb.UserLastActiveOrganizations`.
- `UserConfiguration` maps both navigations by field, like `_roles`, and `Version` as a
  concurrency token, column `version integer not null default 0`.
- `UserRepository.GetByIdAsync` loads `Memberships` and `LastActiveOrganizations` with the
  user. It is a bare `FindAsync` today, which loads no collection, and the aggregate decides
  the Default and the reach from the whole set: loaded without it, every membership would look
  like the first. (The same bare load leaves `Roles` and `Identities` unloaded; that is a
  separate fix, not this spec's.)
- Seed: `UserMembershipConfiguration.HasData` gives the seeded administrator
  (`User.PlatformAdministratorId`) a Default membership in the Platform application
  (`Application.PlatformApplicationId`) at the root, with a fixed `JoinedAt` literal.
- **Backfill:** migration `AddUserMemberships`. `Up` adds `users.version`, creates
  `user_memberships`, seeds the administrator's membership and inserts, for
  every existing user other than the seeded administrator, a Default membership in the
  Platform application at their `organization_id`, `joined_at` = the migration's own
  `now()`. Today every user can sign in to the Platform, and rule 12 would otherwise lock all
  of them out on deploy. `Down` drops the table and the column; reversible in shape, the
  memberships are lost. `user_last_active_organizations` arrives in its own migration,
  `AddUserLastActiveOrganizations`, whose `Down` drops it and loses only where the next
  sign-in would have started.

Persistence, `Platform.Bff.Infrastructure`:

- `SessionRow.ActiveOrganizationId` (`Guid?`), column `active_organization_id uuid null`, no
  index and no foreign key. `ToSession` and `From` carry it.
- `SessionStore.SetActiveOrganizationAsync` updates the one row.
- One migration, `SessionActiveOrganization`, adds the column. Existing rows keep `null`,
  which rule 11 reads as "the Default". `Down` drops it. Reversible, and no session is lost.

Architecture docs amended at merge, beyond the rules above moving there:
`11-Authentication-and-Authorization.md` - the seam forwards `sub`, `idp`, `app` and `org`
rather than "nothing else", `app` is read, and a user is *owned by* one organization and may
be a member of many; `08-Testing-Strategy.md` - `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`
and what it covers.

## Acceptance

Tests that change because a signature does: `VerifyTests` (the command gains
`ApplicationId`), `GetCurrentTests` (the DTO gains two members), `HttpCallerIdentityTests`
(`Caller` gains two members), `SessionPolicyTests` (`Start` gains a parameter),
`CallerScopes` test double (gains `ActiveOrganizationAsync`), `AuthStateTests` (a sign-in can
now answer 403), the Domain tests that call `AddMembership` (it takes the application and the
ancestry). They keep their names and assertions.

New test project: `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`, under
`/test/BuildingBlocks/` in `Lumini.slnx`, for the translation in `CommitUnitOfWorkBehavior`.
Logic with no I/O: a test `WriteDbContext` whose `SaveChangesAsync` throws.

New, by project. None needs I/O: read-side handlers run over the in-memory `IReadDb` fixtures
the existing Application tests use, and `TimeProvider` is a substitute returning a fixed
instant.

```
Kmg.Lumini.BuildingBlocks.Api.UnitTests
- CallerIdentity_WhenPrincipalCarriesAnApplication_ReadsIt
- CallerIdentity_WhenApplicationClaimIsMissing_IsPresentWithNoApplication
- CallerIdentity_WhenApplicationClaimIsNotAGuid_IsPresentWithNoApplication
- CallerIdentity_WhenPrincipalCarriesAnActiveOrganization_ReadsIt
- CallerIdentity_WhenActiveOrganizationClaimIsMissing_IsPresentWithNoActiveOrganization
- CallerIdentity_WhenActiveOrganizationClaimIsNotAGuid_IsPresentWithNoActiveOrganization
- CallerIdentity_WhenActiveOrganizationClaimIsBlank_IsPresentWithNoActiveOrganization
- InvokeAsync_WhenConcurrencyConflictExceptionThrown_ReportsConflictWithItsMessage

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- CommitUnitOfWorkBehavior_WhenTheCommitLosesARace_ThrowsConcurrencyConflict
- CommitUnitOfWorkBehavior_WhenTheCommitFailsOtherwise_LetsTheExceptionThrough

Kmg.Lumini.Customer.Domain.UnitTests
- AddMembership_FirstInAnApplication_BecomesTheDefaultAndRaisesDefaultOrganizationChanged
- AddMembership_AtTheApplicationsOrganization_IsAccepted
- AddMembership_BelowTheApplicationsOrganization_IsAccepted
- AddMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule
- AddMembership_WhenItAddsOne_BumpsTheVersion
- AddMembership_WhenAlreadyHeld_LeavesTheVersion
- AddMembership_SecondInTheSameApplication_IsNotTheDefault
- AddMembership_FirstInAnotherApplication_BecomesThatApplicationsDefault
- AddMembership_WhenAlreadyHeld_IsANoOpWithNoEvent
- AddMembership_Always_RaisesUserJoinedOrganization
- SetDefaultOrganization_ForAHeldMembership_MovesTheDefault
- SetDefaultOrganization_WhenAlreadyTheDefault_IsANoOpWithNoEvent
- SetDefaultOrganization_ForAMembershipNotHeld_ThrowsBusinessRule
- SetDefaultOrganization_WhenItMovesTheDefault_BumpsTheVersion
- RemoveMembership_WhenNotHeld_IsANoOpWithNoEvent
- RemoveMembership_WhenHeld_RaisesUserLeftOrganizationAndBumpsTheVersion
- RemoveMembership_OfANonDefault_LeavesTheDefault
- RemoveMembership_OfTheDefault_ReassignsItToTheEarliestJoined
- RemoveMembership_OfTheDefaultWithEqualJoinTimes_ReassignsByOrganizationId
- RemoveMembership_OfTheLastInAnApplication_LeavesNoDefaultThere
- RemoveMembership_InOneApplication_LeavesAnotherApplicationUntouched
- Reaches_WhenAMembershipIsTheTarget_IsTrue
- Reaches_WhenAMembershipIsAnAncestorOfTheTarget_IsTrue
- Reaches_WhenTheMembershipIsInAnotherApplication_IsFalse
- Reaches_WhenNoMembershipIsOnTheTargetsPath_IsFalse
- ActivateOrganization_WithinReach_RemembersItAndRaisesTheEvent
- ActivateOrganization_ADescendantThatIsNotAMembership_IsAccepted
- ActivateOrganization_OutsideReach_ThrowsBusinessRule
- ActivateOrganization_WhenAlreadyRemembered_IsANoOpWithNoEvent
- ActivateOrganization_WhenItRemembersANewOne_BumpsTheVersion
- AssignRole_LeavesTheVersion
- ActivateOrganization_InOneApplication_LeavesAnotherApplicationsUntouched
- Resolve_WhenRequestedIsWithinReach_ReturnsRequested
- Resolve_WhenNothingIsRequested_ReturnsTheDefault
- Resolve_WhenRequestedIsOutOfReach_ReturnsTheDefault
- Resolve_WithNoMembership_ReturnsNull

Kmg.Lumini.Customer.Application.UnitTests
- CallerScope_ActiveOrganization_WhenTheClaimIsWithinReach_IsTheClaim
- CallerScope_ActiveOrganization_WhenTheClaimIsOutOfReach_IsTheDefault
- CallerScope_ActiveOrganization_WhenThereIsNoClaim_IsTheDefault
- CallerScope_ActiveOrganization_WhenCallerHasNoApplication_IsNull
- CallerScope_ActiveOrganization_OnlyReadsTheCallersApplication
- RequestAuthorizer_WhenCallerHasNoMembershipInTheApplication_Refuses
- RequestAuthorizer_WhenCallerHasNoApplication_Refuses
- RequestAuthorizer_NoPermissionRequired_WithNoMembership_Allows
- VerifyCredential_WhenValidAndNothingIsRemembered_StartsAtTheDefault
- VerifyCredential_WhenValidAndARememberedOrganizationIsWithinReach_StartsThere
- VerifyCredential_WhenValidAndTheRememberedOrganizationIsOutOfReach_StartsAtTheDefault
- VerifyCredential_WhenValidAndNotAMember_ReturnsNoActiveOrganization
- VerifyCredential_WhenValidAndMemberOnlyOfAnotherApplication_ReturnsNoActiveOrganization
- VerifyCredential_WhenValidAndNotAMember_StillClearsTheThrottleCounter
- VerifyCredential_WhenValidAndNotAMember_StillRehashesAStaleHash
- GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationAndMemberships
- GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganization
- GetCurrentUser_WhenTheClaimIsOutOfReach_ReturnsTheDefault
- SetActiveOrganization_WithinReach_RemembersIt
- SetActiveOrganization_OutsideReach_ThrowsNotFound
- SetActiveOrganization_ForAnUnknownOrganization_ThrowsNotFound
- SetActiveOrganization_WhenCallerHasNoApplication_ThrowsForbidden
- SetActiveOrganization_WhenCallerHasNoMembership_ThrowsNotFound
- GetReachableOrganizations_ReturnsEveryMembershipsSubtree
- GetReachableOrganizations_ExcludesOrganizationsReachedOnlyInAnotherApplication
- GetReachableOrganizations_IncludesAMembershipOutsideTheCallersOwnSubtree
- GetReachableOrganizations_WhenTheParentIsOutOfReach_ReturnsNoParent
- GetReachableOrganizations_WithNoGrants_StillAnswers
- GetReachableOrganizations_WithNoMembership_ReturnsEmpty
- AddUserMembership_ForAnUnknownApplication_ThrowsNotFound
- AddUserMembership_ForAnApplicationTheCallerCannotSee_Succeeds
- AddUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound
- AddUserMembership_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule
- AddUserMembership_ForAnUnknownUser_ThrowsNotFound
- AddUserMembership_WhenValid_StampsJoinedAtFromTheClock
- RemoveUserMembership_OfTheDefault_LeavesAnotherDefault
- RemoveUserMembership_ForAnUnknownApplication_ThrowsNotFound
- RemoveUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound
- RemoveUserMembership_WhenNotHeld_Succeeds
- SetDefaultUserMembership_ForAnUnknownApplication_ThrowsNotFound
- SetDefaultUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound
- SetDefaultUserMembership_ForAMembershipNotHeld_ThrowsBusinessRule
- GetUserMemberships_ReturnsEveryApplicationsMemberships
- GetUserMemberships_OmitsMembershipsInOrganizationsTheCallerCannotSee
- CreateUser_MakesTheUserADefaultMemberInTheCallersApplication
- CreateUser_WhenCallerHasNoApplication_ThrowsForbidden
- CreateUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule
- DeleteOrganization_WhenItHasMembers_ThrowsBusinessRule
- DeleteApplication_WhenItHasMembers_ThrowsBusinessRule

Kmg.Lumini.Customer.Infrastructure.UnitTests
- SeededPlatformAdministrator_IsTheDefaultMemberOfThePlatformAtTheRoot
- UserVersion_IsMappedAsAConcurrencyToken

Kmg.Lumini.Platform.Bff.UnitTests
- CallerTokenFactory_Mint_WhenTheSessionHasAnActiveOrganization_CarriesIt
- CallerTokenFactory_Mint_WhenTheSessionHasNoActiveOrganization_CarriesNoOrganizationClaim
- SessionPolicy_Start_CarriesTheActiveOrganization

Kmg.Lumini.Platform.Web.UnitTests
- AuthState_SignInAsync_WhenNotAMember_StoresNothingAndSaysSo
- AuthState_RefreshAsync_WithNoActiveOrganization_IsNoAccess
```

`EveryContract_DeclaresExactlyOnePermissionDecision` and `EveryContract_IsActuallyChecked`
(`ContractDeclarationTests`) cover the six new contracts without new names, and must stay
green.

Rules with no unit test, stated so they are not mistaken for covered. All are wiring or I/O
and wait for the integration tier (`08-Testing-Strategy.md`):

- that `AuthEndpoints.SignInAsync` passes `BffOptions.ApplicationId`, starts the session at
  `VerifiedCallerDto.ActiveOrganizationId`, and answers 403 without creating a session when it
  is `null` (rules 10 and 12) - the endpoints are inline minimal-API code the Bff test project
  does not exercise today;
- that `POST /auth/active-organization` updates the session only after the service accepted,
  and that `SessionStore.SetActiveOrganizationAsync` writes the row (rule 14);
- that `SessionRow.ToSession` and `SessionRow.From` carry `ActiveOrganizationId` (rule 9) -
  `Platform.Bff.Infrastructure` has no test project, and the mapping is proven by the first
  round trip;
- that a second concurrent writer's commit actually fails on `version` (*Domain*) - the
  mapping is unit-tested, the race needs a database;
- that the `active-organization` resource is absent from the BFF's route table (rule 14);
- the partial unique index, the restricted and cascading foreign keys, and the backfill in
  `AddUserMemberships`, and the `SessionActiveOrganization` migration (*Domain*).

## Plan

Vertical slices, inside out, ordered so that every commit leaves a system a person can sign in
to. The shared pieces come first (the 409 for a lost race, the two claims on `Caller`), then
the aggregate and its tables, then the read side, and only then the rules that depend on a
membership existing. Every user already has one when enforcement arrives: the backfill lands
in task 3, and `Users/Create` makes new users members (task 7) before the authorizer starts
refusing non-members (task 8). The sign-in 403 (task 11) comes only after the session can
carry an organization (task 10).

A slice that adds a contract carries its `*.Sdk` type, its handler and its `*.Api` mapping in
one commit, because the handler cannot compile without the contract and an unmapped contract
is dead code. A slice that adds a domain collection carries its write mapping and migration,
because the seed tests in `Customer.Infrastructure.UnitTests` build the EF model and fail on
an unmapped navigation. That is why the two new tables arrive in two migrations
(`AddUserMemberships`, `AddUserLastActiveOrganizations`) rather than the one *Domain* first
named.

1. **Shared:** a lost race answers 409; `Caller` carries the application and the active
   organization.
2. **The aggregate:** memberships, the version, the remembered organization, each with its
   table.
3. **The read side and the guards:** read models, the delete guards, creating a user makes a
   member.
4. **Enforcement:** the scope resolves the active organization and the authorizer refuses
   non-members.
5. **Entering:** sign-in resolves where to start, the session carries it, a non-member gets 403.
6. **Where am I, where can I go, go there:** `GetCurrent`, the reachable organizations, the
   switch in the service and in the BFF.
7. **Administration:** the membership contracts.
8. **The architecture** describes what was built.

Flags:

- **Migrations:** task 3 (`AddUserMemberships`: `users.version`, `user_memberships`, the
  administrator's seed row, the backfill), task 4 (`AddUserLastActiveOrganizations`), both in
  `customer`, run at Customer startup through `MigrateDatabaseAsync`; task 10
  (`SessionActiveOrganization`, a nullable column in `bff`), run at BFF startup. All three
  are additive and reversible; none deletes a session.
- **Published SDK contracts changed:** task 9 (`VerifyCredentialCommand` gains
  `ApplicationId`, `VerifiedCallerDto` gains `ActiveOrganizationId`) and task 12
  (`CurrentUserDto` gains `ActiveOrganizationId` and `Memberships`). Added: tasks 14, 15, 17
  and 18. The BFF and the WASM client, the only consumers, move in the same PR.
- **Deployment order:** **Customer first, the BFF straight after**, for the release as a
  whole (*Contracts*, compatibility). It is forced by tasks 9 and 11: between the two
  rollouts every sign-in answers 403 in either order, and sessions already open keep
  working. Task 16 needs task 15's resource in the running Customer.

## Tasks

- [x] 1. A commit that loses an optimistic-concurrency race answers 409, not 500. `ConcurrencyConflictException` in `BuildingBlocks.Domain/Exceptions/`; `CommitUnitOfWorkBehavior` translates `DbUpdateConcurrencyException` into it; `ResponseDecorator.StatusFor` maps it to 409. Creates `test/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`, registers it in `Lumini.slnx` under `/test/BuildingBlocks/`, and records it in `08-Testing-Strategy.md`. Tests: `InvokeAsync_WhenConcurrencyConflictExceptionThrown_ReportsConflictWithItsMessage`, `CommitUnitOfWorkBehavior_WhenTheCommitLosesARace_ThrowsConcurrencyConflict`, `CommitUnitOfWorkBehavior_WhenTheCommitFailsOtherwise_LetsTheExceptionThrough`.
- [x] 2. `Caller` carries the application and the active organization, read from the `app` and `org` claims. `Caller` gains `Guid? ApplicationId` and `Guid? ActiveOrganizationId` (optional, so existing constructions stay valid) and its remark is rewritten (rule 8); `HttpCallerIdentity.ApplicationClaimType` and `ActiveOrganizationClaimType`. Nothing reads them yet. Tests: `CallerIdentity_WhenPrincipalCarriesAnApplication_ReadsIt`, `CallerIdentity_WhenApplicationClaimIsMissing_IsPresentWithNoApplication`, `CallerIdentity_WhenApplicationClaimIsNotAGuid_IsPresentWithNoApplication`, `CallerIdentity_WhenPrincipalCarriesAnActiveOrganization_ReadsIt`, `CallerIdentity_WhenActiveOrganizationClaimIsMissing_IsPresentWithNoActiveOrganization`, `CallerIdentity_WhenActiveOrganizationClaimIsNotAGuid_IsPresentWithNoActiveOrganization`, `CallerIdentity_WhenActiveOrganizationClaimIsBlank_IsPresentWithNoActiveOrganization`.
- [x] 3. **Migration.** A user holds memberships per application with exactly one Default, guarded by a version, and every existing user is a Platform member. `UserMembership`, `User.Memberships`, `AddMembership`/`RemoveMembership`/`SetDefaultOrganization`/`Reaches` (rules 1 to 5), `User.Version`, the three membership events, the class summary and `AssignRole`'s text; `UserMembershipConfiguration` (keys, restricted and cascading foreign keys, the partial unique index, the two indexes, the administrator's seed row), `UserConfiguration` maps the navigation and the concurrency token; migration `AddUserMemberships` with the backfill. Tests: `AddMembership_FirstInAnApplication_BecomesTheDefaultAndRaisesDefaultOrganizationChanged`, `AddMembership_AtTheApplicationsOrganization_IsAccepted`, `AddMembership_BelowTheApplicationsOrganization_IsAccepted`, `AddMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule`, `AddMembership_WhenItAddsOne_BumpsTheVersion`, `AddMembership_WhenAlreadyHeld_LeavesTheVersion`, `AddMembership_SecondInTheSameApplication_IsNotTheDefault`, `AddMembership_FirstInAnotherApplication_BecomesThatApplicationsDefault`, `AddMembership_WhenAlreadyHeld_IsANoOpWithNoEvent`, `AddMembership_Always_RaisesUserJoinedOrganization`, `SetDefaultOrganization_ForAHeldMembership_MovesTheDefault`, `SetDefaultOrganization_WhenAlreadyTheDefault_IsANoOpWithNoEvent`, `SetDefaultOrganization_ForAMembershipNotHeld_ThrowsBusinessRule`, `SetDefaultOrganization_WhenItMovesTheDefault_BumpsTheVersion`, `RemoveMembership_WhenNotHeld_IsANoOpWithNoEvent`, `RemoveMembership_WhenHeld_RaisesUserLeftOrganizationAndBumpsTheVersion`, `RemoveMembership_OfANonDefault_LeavesTheDefault`, `RemoveMembership_OfTheDefault_ReassignsItToTheEarliestJoined`, `RemoveMembership_OfTheDefaultWithEqualJoinTimes_ReassignsByOrganizationId`, `RemoveMembership_OfTheLastInAnApplication_LeavesNoDefaultThere`, `RemoveMembership_InOneApplication_LeavesAnotherApplicationUntouched`, `Reaches_WhenAMembershipIsTheTarget_IsTrue`, `Reaches_WhenAMembershipIsAnAncestorOfTheTarget_IsTrue`, `Reaches_WhenTheMembershipIsInAnotherApplication_IsFalse`, `Reaches_WhenNoMembershipIsOnTheTargetsPath_IsFalse`, `AssignRole_LeavesTheVersion`, `SeededPlatformAdministrator_IsTheDefaultMemberOfThePlatformAtTheRoot`, `UserVersion_IsMappedAsAConcurrencyToken`.
- [x] 4. **Migration.** A user remembers their last active organization per application, and a requested organization is honoured only within reach. `UserActiveOrganization`, `User.LastActiveOrganizations`, `ActivateOrganization` (rule 6, bumps the version), `ActiveOrganizationChangedDomainEvent`, `ActiveOrganization.Resolve` (rule 7); `UserActiveOrganizationConfiguration` (three cascading foreign keys), `UserConfiguration` maps the navigation; migration `AddUserLastActiveOrganizations`. Tests: `ActivateOrganization_WithinReach_RemembersItAndRaisesTheEvent`, `ActivateOrganization_ADescendantThatIsNotAMembership_IsAccepted`, `ActivateOrganization_OutsideReach_ThrowsBusinessRule`, `ActivateOrganization_WhenAlreadyRemembered_IsANoOpWithNoEvent`, `ActivateOrganization_InOneApplication_LeavesAnotherApplicationsUntouched`, `ActivateOrganization_WhenItRemembersANewOne_BumpsTheVersion`, `Resolve_WhenRequestedIsWithinReach_ReturnsRequested`, `Resolve_WhenNothingIsRequested_ReturnsTheDefault`, `Resolve_WhenRequestedIsOutOfReach_ReturnsTheDefault`, `Resolve_WithNoMembership_ReturnsNull`.
- [x] 5. The read side exposes memberships and remembered organizations. `UserMembershipReadModel`, `UserActiveOrganizationReadModel`, `IReadDb.UserMemberships` and `IReadDb.UserLastActiveOrganizations`, their read-side configurations and `CustomerReadDbContext` sets. No behaviour. Tests: none, read-model mapping.
- [x] 6. An organization or an application somebody is a member of cannot be deleted. `Organizations/Delete` and `Applications/Delete` check `IReadDb.UserMemberships` first (rule 18). Tests: `DeleteOrganization_WhenItHasMembers_ThrowsBusinessRule`, `DeleteApplication_WhenItHasMembers_ThrowsBusinessRule`.
- [x] 7. A new user is the Default member of the caller's application at their own organization. `Users/Create` loads the application from `Caller.ApplicationId`, reads the organization's ancestry and calls `AddMembership` with `JoinedAt` from `TimeProvider`, registered as `TimeProvider.System` in `AddApplication` (rule 17). Tests: `CreateUser_MakesTheUserADefaultMemberInTheCallersApplication`, `CreateUser_WhenCallerHasNoApplication_ThrowsForbidden`, `CreateUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule`.
- [x] 8. The caller scope resolves the active organization on every request, and a caller with no membership in the application is refused every gated request. `ICallerScope.ActiveOrganizationAsync`, `CallerRecord` gains the memberships in `Caller.ApplicationId` (rule 11); `RequestAuthorizer` refuses after the `[NoPermissionRequired]` exit (rule 13); the `CallerScopes` double gains the member. Tests: `CallerScope_ActiveOrganization_WhenTheClaimIsWithinReach_IsTheClaim`, `CallerScope_ActiveOrganization_WhenTheClaimIsOutOfReach_IsTheDefault`, `CallerScope_ActiveOrganization_WhenThereIsNoClaim_IsTheDefault`, `CallerScope_ActiveOrganization_WhenCallerHasNoApplication_IsNull`, `CallerScope_ActiveOrganization_OnlyReadsTheCallersApplication`, `RequestAuthorizer_WhenCallerHasNoMembershipInTheApplication_Refuses`, `RequestAuthorizer_WhenCallerHasNoApplication_Refuses`, `RequestAuthorizer_NoPermissionRequired_WithNoMembership_Allows`.
- [x] 9. **Contract, deploy order.** Verifying a credential names the application and answers where the session starts. `VerifyCredentialCommand.ApplicationId`, `VerifiedCallerDto.ActiveOrganizationId`; `Verify` resolves it with `ActiveOrganization.Resolve` over the remembered organization after the password has verified (rule 10). The BFF compiles unchanged and ignores the new member until task 10. Tests: `VerifyCredential_WhenValidAndNothingIsRemembered_StartsAtTheDefault`, `VerifyCredential_WhenValidAndARememberedOrganizationIsWithinReach_StartsThere`, `VerifyCredential_WhenValidAndTheRememberedOrganizationIsOutOfReach_StartsAtTheDefault`, `VerifyCredential_WhenValidAndNotAMember_ReturnsNoActiveOrganization`, `VerifyCredential_WhenValidAndMemberOnlyOfAnotherApplication_ReturnsNoActiveOrganization`, `VerifyCredential_WhenValidAndNotAMember_StillClearsTheThrottleCounter`, `VerifyCredential_WhenValidAndNotAMember_StillRehashesAStaleHash`.
- [x] 10. **Migration, deploy order.** The session carries the active organization and the caller token carries it as `org`. `Session.ActiveOrganizationId`, `SessionRow` column, `SessionPolicy.Start` parameter, `ISessionStore.SetActiveOrganizationAsync`, `CallerTokenFactory.ActiveOrganizationClaim`; `SignInAsync` sends `BffOptions.ApplicationId` and starts the session at `VerifiedCallerDto.ActiveOrganizationId`; migration `SessionActiveOrganization` (rule 9). Tests: `CallerTokenFactory_Mint_WhenTheSessionHasAnActiveOrganization_CarriesIt`, `CallerTokenFactory_Mint_WhenTheSessionHasNoActiveOrganization_CarriesNoOrganizationClaim`, `SessionPolicy_Start_CarriesTheActiveOrganization`.
- [x] 11. **Deploy order.** A correct password with no membership in the application answers 403 with no session, and the client says so. `SignInAsync` answers 403 when `ActiveOrganizationId` is `null`; `AuthState.SignInAsync` shows "You have no access to this application." (rule 12). Tests: `AuthState_SignInAsync_WhenNotAMember_StoresNothingAndSaysSo`.
- [x] 12. **Contract.** The current user answers where they are and what they are a member of. `UserMembershipDto`, `CurrentUserDto.ActiveOrganizationId` and `Memberships` and its `OrganizationId` comment; `GetCurrent` takes `ICallerScope` after its own lookup (rule 15). Tests: `GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationAndMemberships`, `GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganization`, `GetCurrentUser_WhenTheClaimIsOutOfReach_ReturnsTheDefault`.
- [x] 13. The client shows no access when the user has no active organization. `AuthState.RefreshAsync` sets `AuthStatus.NoAccess` when `ActiveOrganizationId` is `null` (rule 15). Tests: `AuthState_RefreshAsync_WithNoActiveOrganization_IsNoAccess`.
- [x] 14. **Contract.** A user can list every organization within their reach. `GetReachableOrganizationsQuery`, `UserEndpoints.ReachableOrganizations`, `IUserApi` method, handler with `ParentId` cut at the edge of reach, mapping next to `/me` (rule 15, open question 10). Tests: `GetReachableOrganizations_ReturnsEveryMembershipsSubtree`, `GetReachableOrganizations_ExcludesOrganizationsReachedOnlyInAnotherApplication`, `GetReachableOrganizations_IncludesAMembershipOutsideTheCallersOwnSubtree`, `GetReachableOrganizations_WhenTheParentIsOutOfReach_ReturnsNoParent`, `GetReachableOrganizations_WithNoGrants_StillAnswers`, `GetReachableOrganizations_WithNoMembership_ReturnsEmpty`.
- [x] 15. **Contract.** The service remembers an organization the caller switches to, within reach. `SetActiveOrganizationCommand`, `IActiveOrganizationApi` registered by `AddCustomerSdk`, `Customer.Api/Endpoints/ActiveOrganization.cs` on `PUT /api/active-organization`, handler checking `User.Reaches` before `ActivateOrganization`; absent from the BFF's route table (rule 14). Tests: `SetActiveOrganization_WithinReach_RemembersIt`, `SetActiveOrganization_OutsideReach_ThrowsNotFound`, `SetActiveOrganization_ForAnUnknownOrganization_ThrowsNotFound`, `SetActiveOrganization_WhenCallerHasNoApplication_ThrowsForbidden`, `SetActiveOrganization_WhenCallerHasNoMembership_ThrowsNotFound`.
- [x] 16. **Deploy order.** The BFF moves the session to another organization once the service has accepted it. `POST /auth/active-organization` in `AuthEndpoints`: 401 without a session, the service's status through `Failure` on refusal, `SetActiveOrganizationAsync` and 204 on success (rule 14). Tests: none, inline endpoint code waiting for the integration tier (*Acceptance*).
- [x] 17. **Contract.** An administrator can list a user's memberships and add one. `GetUserMembershipsQuery` (only organizations the caller can see) and `AddUserMembershipCommand` with their `UserEndpoints`, `IUserApi` methods and mappings; `AddUserMembership` stamps `JoinedAt` from `TimeProvider` (rule 16). Tests: `AddUserMembership_ForAnUnknownApplication_ThrowsNotFound`, `AddUserMembership_ForAnApplicationTheCallerCannotSee_Succeeds`, `AddUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound`, `AddUserMembership_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule`, `AddUserMembership_ForAnUnknownUser_ThrowsNotFound`, `AddUserMembership_WhenValid_StampsJoinedAtFromTheClock`, `GetUserMemberships_ReturnsEveryApplicationsMemberships`, `GetUserMemberships_OmitsMembershipsInOrganizationsTheCallerCannotSee`.
- [x] 18. **Contract.** An administrator can remove a user's membership and move their Default. `RemoveUserMembershipCommand` and `SetDefaultUserMembershipCommand` with their `UserEndpoints`, `IUserApi` methods and mappings (rule 16). Tests: `RemoveUserMembership_OfTheDefault_LeavesAnotherDefault`, `RemoveUserMembership_ForAnUnknownApplication_ThrowsNotFound`, `RemoveUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound`, `RemoveUserMembership_WhenNotHeld_Succeeds`, `SetDefaultUserMembership_ForAnUnknownApplication_ThrowsNotFound`, `SetDefaultUserMembership_ForAnOrganizationTheCallerCannotSee_ThrowsNotFound`, `SetDefaultUserMembership_ForAMembershipNotHeld_ThrowsBusinessRule`.
- [x] 19. The architecture describes memberships, the active organization and the version. `10-Roles-and-Access.md` and `11-Authentication-and-Authorization.md` (the seam's four claims, `app` read, owned by one organization and member of many, reach, the no-membership refusal), `05-BFF-Topology.md` (the session's organization, `POST /auth/active-organization`, the 403 at sign-in), `09-Persistence-and-CQRS.md` (the new tables, `sessions.active_organization_id`, the version token). Tests: none, documentation.


## Open questions

**1. Where is the Active Organization held: on the user, or on the BFF session?**

User decision 5 says the last active organization is remembered per user and application, and
the Default applies only when nothing is remembered. Two shapes satisfy it: Customer holds the
one active organization per user and application and resolves it on every request, or the BFF
session holds it, carried to the service in the caller token, with Customer keeping the last
one only to start the next sign-in.

**Answered: the session.** Two devices of the same person can stand in different
organizations. The cost is taken on purpose: a new `org` claim the service re-validates
against reach on every request (rule 11), a session column (rule 9), and a BFF route that moves
the session only after the service accepted the move (rule 14), with the service's resource
kept out of the proxy so the two cannot drift apart.

**2. What constrains the organization of a membership, and who may add one?**

Rule 16 requires the organization to be visible to the caller. Two further constraints were
undecided: must the organization lie at or below the application's own organization, and must
the application be visible to the caller? `Applications/Get` is scoped to the caller's
subtree, and the Platform application lives in the root, so requiring visibility would mean
only root-organization administrators could add Platform memberships at all.

**Answered: under the application's organization, yes; the application visible, no -
existence only.** Rule 16 carries both.

**3. Which membership becomes the Default when the Default is removed?**

User decision 6 says it is reassigned automatically, not which one.

**Answered: the remaining membership joined earliest, ties by `OrganizationId`.** That is why
`UserMembership` carries `JoinedAt` and the service gains its first `TimeProvider` (rule 4,
*Domain*).

**4. How does sign-in refuse a correct password with no membership?**

The alternative to a distinct answer was the same 401 as any failure, which keeps the edge
uniform but tells a person with a working password that it is wrong.

**Answered: 403, distinct from the 401 of a wrong password,** and the client says "You have no
access to this application." It reveals only that the password was right, to somebody who
typed it (rule 12).

**5. Does losing the last membership also stop a session already in progress?**

Without it a removed person works on until their session expires, up to 12 hours.

**Answered: yes, from the next request,** the way a role change already takes effect (rule 13).

**6. Does creating a user make them a member anywhere?**

The alternative was no membership until an administrator adds one, which makes every new user
unable to sign in until a second step nobody is prompted to take.

**Answered: a Default membership in the caller's application at the new user's own
organization** (rule 17).

**7. Does this spec ship the organization switcher in `Platform.Web`?**

**Answered: no - a separate spec,** because the component needs designing. This spec ships
everything it will call: `GetReachableOrganizationsQuery`, `CurrentUserDto.ActiveOrganizationId`
and `POST /auth/active-organization` (rules 14 and 15).

**8. Do creates default to the Active Organization in this spec?**

Doing it now changes every create contract's `OrganizationId` to optional and moves the
authorizer's `IOrganizationScopedRequest` target to a value it has to resolve, for pages that
are about to be reworked and whose exceptions are not named yet.

**Answered: not here** (rule 19).

**9. What stops two concurrent changes from breaking the one-Default invariant?**

Customer has no concurrency control: two administrators removing two memberships at once can
leave a user with memberships and no Default, which the partial unique index does not catch,
and two concurrent first memberships collide at that index as an opaque 500.

**Answered: optimistic concurrency on the `User` aggregate.** An explicit `Version` rather than
`xmin`, because a membership change does not write the `users` row; a lost race answers 409
(*Domain*).

**10. What may a user see of the organizations they reach?**

`GetReachableOrganizationsQuery` is `[NoPermissionRequired]`, while reading organizations
otherwise needs `Organization` `Read`, and a membership may lie outside the user's own subtree.

**Answered: every organization of every subtree rooted at a membership, names included, with
no permission.** Reach is navigation, not a grant; nothing else about those organizations
becomes readable (rule 15).
