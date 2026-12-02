# 008 - Membership is the only link between a user and the tree

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer (Domain, Application, Infrastructure, Sdk, Api); BuildingBlocks
  (Infrastructure: `CommitUnitOfWorkBehavior`, item 19); Platform.Web (its unit tests only)
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/10-Roles-and-Access.md, docs/Architecture/09-Persistence-and-CQRS.md

This is Tier 2 on every count: it changes the persistence shape (`users`, `user_memberships`,
`user_roles`), breaks published SDK contracts, and changes authorization.

## Problem

A user is tied to the organization tree in two independent ways.

**A home organization.** `User.OrganizationId`
(`src/Customer/Kmg.Lumini.Customer.Domain/Users/User.cs`) is a column on `users` with a
restricted foreign key and an index (`UserConfiguration`). It decides five things:
- where the user is for the gate: `RequestAuthorizer.AncestryOf` for `EntityType.User`;
- what the user may see: `CallerScope.VisibleOrganizationsAsync`;
- where their rights apply: the scope of `EffectivePermissions`, set in
  `CallerScope.ResolvePermissions`;
- which roles they may hold: `User.AssignRole` accepts only a role of the home organization;
- which users a list shows: `Users/Get`.

**Memberships.** `UserMembership` (table `user_memberships`, key
`(user_id, application_id, organization_id)`) can hold any number of rows per application,
and exactly one of them is `IsDefault`. Memberships decide whether a user may enter an
application, where they stand in it (`ActiveOrganization.Resolve`), and what they reach
(`ReachableOrganizationsAsync`).

So rights and belonging come from one place, and navigation from another. The two drift
apart as soon as a membership is added or removed, and visibility and reach are two different
sets.

**Role assignment.** `UserRole` is just a user and a role, with no application. A role
assigned in one application therefore counts in every application. Only roles of the user's
own organization can be assigned, so a role defined higher up cannot be reused lower down.

**The Users list page.** `/users` is backed by `Users/Get`. It filters by the visible subtree
and ignores the active organization, which the rule in `CLAUDE.md` now requires the page to
follow.

## Outcome

### The model

1. **A user has no home organization.** Removed: `User.OrganizationId`,
   `UserReadModel.OrganizationId`, and the `users.organization_id` column with its foreign key
   and index. Only memberships place a user in the tree.
2. **A user has at most one membership per application.** The primary key of
   `user_memberships` becomes `(user_id, application_id)`, both in the write model
   (`UserMembershipConfiguration`) and in the read model
   (`UserMembershipReadModelConfiguration`). `organization_id` becomes an ordinary column,
   so a membership can move. A user may be in different organizations in different
   applications.
3. **There is no Default.** Removed: `UserMembership.IsDefault`,
   `UserMembershipReadModel.IsDefault`, the partial unique index
   `ix_user_memberships_user_id_application_id_default`, `User.SetDefaultOrganization`,
   `DefaultOrganizationChangedDomainEvent`, `SetDefaultUserMembershipCommand` with its
   handler `Application/Users/SetDefaultMembership.cs`, and the endpoint mapping in
   `Api/Endpoints/Users.cs`.
4. **A user always has at least one membership across all applications.** `User.Register`
   creates the first one. `User.RemoveMembership` refuses to remove the last one with a
   `BusinessRuleException` (409). The aggregate's `Version` stops two concurrent removals
   from emptying the user.

### Where a caller stands, and what they reach and see

5. **The caller's membership in the request's application is the root of everything.** It
   decides three things, which are now all the same subtree:
   - reach: the membership's subtree;
   - visibility: now the same set as reach;
   - the scope of `EffectivePermissions`.

   `ICallerScope.VisibleOrganizationsAsync` and `RootAsync` are removed (`RootAsync` has no
   production caller today). Every user of `VisibleOrganizationsAsync` switches to
   `ReachableOrganizationsAsync`:
   - `Organizations/Get`, `Organizations/GetById`;
   - `Applications/Get`, `Applications/GetById`;
   - `Roles/Get`, `Roles/GetById`;
   - `Users/Get` (intersected with the active-organization filter of item 14),
     `Users/GetMemberships`;
   - `MemberOrganization`.

   A request with no application, or from a caller with no membership in it, reaches
   nothing, sees nothing and holds no permissions. That empty set is
   `EffectivePermissions.None`:
   - `Scope` becomes `OrganizationId?`, and `None` has a `null` scope and no grants;
   - `Allows` answers `false` when `Scope` is `null`, before it looks at the ancestry;
   - `Covers` answers `false` when `Scope` is `null`, even for no grants. The check keys on
     the null scope, not on an empty list: a caller with a scope still covers an empty role,
     so creating a role with no grants keeps working;
   - `RequestAuthorizer`'s untargeted branch (`_ => [permissions.Scope]`) uses an empty
     ancestry when `Scope` is `null`, which no scope passes.

   `CallerScope.ResolvePermissions` and `GetCurrent` return `None` in that case. Gated
   requests never get that far, because `RequestAuthorizer` already refuses a caller with no
   active organization. The `[NoPermissionRequired]` contracts (`GetCurrent`, `Verify`,
   `ChangePassword`, `ChangeEmail`) still answer.
6. **The active organization** (`ActiveOrganization.Resolve`) is:
   - the requested organization, while it lies in the membership's subtree;
   - otherwise the membership's organization;
   - with no membership, `null`.

   `user_last_active_organizations` stays. Sign-in lands on the remembered organization
   while it is still reached, and on the membership's organization otherwise.
7. **The reach queries from spec 007 keep their contracts and their code.** A caller's reach
   now has exactly one root, the membership's organization, and the existing root filter in
   `GetReachableOrganizationChildren` already returns it. Only the SDK doc comments on
   `GetReachableOrganizationChildrenQuery` and `GetReachableOrganizationPathQuery` that
   speak of several memberships are corrected.

### Rights

8. **Roles are assigned to a membership.**
   - `UserRole` and `UserRoleReadModel` gain `ApplicationId`. The key becomes
     `(user_id, application_id, role_id)`, with a cascading foreign key to
     `user_memberships (user_id, application_id)`.
   - A caller's permissions in a request are the union of the roles on their membership in
     the request's application, scoped at that membership's organization.
   - A role on a membership in another application counts for nothing here.
9. **The scope comes from the membership, not from the role.** A role assigned on a
   membership in `Branch A` grants its rights over `Branch A` and below, wherever the role
   itself was defined. So a role defined in a descendant, once assigned, applies at the
   level of the member. This is intended for now; see *Out of scope* on recomputing access
   from the active organization.
10. **Which roles can be assigned.** When caller A assigns a role on B's membership in an
    application:
    - B's membership organization must be within A's reach. Otherwise 404 from the handler.
    - The role's organization must lie in one of three places:
      - B's membership organization;
      - one of its descendants;
      - one of its ancestors, but not above A's membership organization.
    - The gate over the role, `Role` `Write` as today, keeps the role within A's reach.
      That is what enforces "not above A".
    - `User.AssignRole` refuses a role that is neither an ancestor, nor the same
      organization, nor a descendant of B's membership organization, with a
      `BusinessRuleException` (409).
    - **`GrantGuard` no longer applies to assignment.** A may assign a role that grants more
      than A holds. This was decided on 2026-09-29, knowing that it lets an assigner hand out
      rights they do not hold. `GrantGuard` still applies when a role is created and when it
      is updated, where `Roles/Update` checks the whole resulting set of grants.
11. **Changing a role changes everyone who holds it.** A change to a role applies at once to
    every membership that holds it. This is intended.
12. **A role that is assigned cannot be deleted.** `Roles/Delete` keeps its 409.
    `AnyHoldingRoleAsync` is already unconditional, so nothing changes here.

### Where a user is for the gate

13. **A user is wherever any of their memberships is.** The gate lets caller A act on user B
    when at least one of B's memberships, in any application, lies within A's scope.
    `RequestAuthorizer.AncestryOf` for `EntityType.User` returns the ancestries of all of B's
    memberships, and the request is allowed if any one of them passes. This is what lets an
    administrator in the Platform manage a user who is a member only of another application.
    Each command or query that works on one of B's memberships must also find that
    membership's organization within A's reach (items 10, 17, 18 and *Contracts*). Passing
    the gate through one membership must not open another.

    **13a. An operation on the whole account needs every membership.** An operation that
    changes the account itself, rather than one membership, is allowed only when **every**
    membership of B, in every application, lies within A's reach. Otherwise the handler
    answers 404, so the refusal does not say where else B is. Today that is
    `SetInitialPasswordCommand` (`Application/Credentials/SetInitialPassword.cs`). Without
    this rule, an administrator low in one application could set the password of somebody
    who is a root administrator in another, and sign in as them. Every future operation on
    the whole account (email, name, blocking, deleting) falls under 13a. The SDK doc comment
    on `SetInitialPasswordCommand` ("a caller can only reach people inside their own
    subtree") is corrected to say this.

### Users

14. **The list page follows the active organization.** `GET /api/users` returns the users who
    hold a membership, in any application, whose organization is the caller's active
    organization itself:
    - users of its descendants are not included;
    - a user who matches through two memberships is listed once;
    - `TotalCount` counts the same set;
    - with no active organization, the page is empty. This is a defensive guard: the gate
      refuses such a caller first.

    The active organization always lies within the new scope (item 5), so this narrows the
    scope and never widens it.
15. **Create keeps `OrganizationId` required.** The new user becomes a member of the
    caller's application at that organization, and is given no roles.
    - The organization must be within the caller's reach. The gate checks this, because the
      permission scope is now the membership (items 5 and 8). An organization outside
      reach, or an unknown one, gets 403 from the gate.
    - A request with no application gets 403 from the gate, because the caller has no
      active organization. The handler's own 403 stays as a defensive guard.
    - The handler's 409 for an organization outside the application's own also stays as a
      defensive guard. It cannot be reached through the gate, because the caller's reach
      lies inside the application's subtree.

### Memberships

For every membership command, an unknown user gets 403 from the gate (an empty ancestry),
not 404 from the handler. The handler's 404 for an unknown user stays as a defensive guard.

16. **Add refuses a second membership.** The handler answers in this order:
    1. unknown application: 404;
    2. the organization not within the caller's reach: 404 (`MemberOrganization`);
    3. the user already has a membership in the application, wherever it is: 409, with the
       message "The user is already a member of this application." and no organization
       named. Previously that was a no-op;
    4. the organization not at or below the application's own organization: 409.

    Steps 3 and 4 are both `User.AddMembership`, which checks for a duplicate **first**. That
    reverses today's order, where the application-organization check comes first.

    Step 3 reveals only that B is a member of the application, not where. B is already
    visible to the caller through the gate, and one membership per application cannot be
    enforced otherwise. This exception to the not-found rule is accepted.
17. **Move.** `MoveUserMembershipCommand` moves a user's membership in an application to
    another organization. The handler answers in this order:
    1. unknown application: 404;
    2. no membership in the application: 404;
    3. current membership organization not within the caller's reach: 404;
    4. target not within the caller's reach: 404;
    5. target is the organization the membership already has: a no-op, with no further
       checks;
    6. target not at or below the application's own organization: 409;
    7. at least one role would stay, and the caller does not hold `Role` `Write` over the
       target (`EffectivePermissions.Allows(Role, Write, targetAncestry)`): 403;
    8. the target is not at or below the current organization (a Move up or sideways), and a
       role that would stay belongs to an organization outside the caller's reach: 403.

    Which roles stay is decided by one pure domain rule,
    `User.RolesKeptOnMove(targetAncestry, heldRoleAncestries)`. The handler calls it for
    steps 7 and 8, and `MoveMembership` calls it again to apply the Move, so the rule exists
    once. Step 6 is checked by the handler before steps 7 and 8, with the same ancestry the
    domain uses, and again by `MoveMembership` as a guard.

    Why steps 7 and 8:
    - A Move that keeps roles changes where those roles apply (item 9). Moving B up widens
      every kept role to the new level. That is the power to hand out roles, so it needs
      `Role` `Write`, the same right assignment needs (step 7).
    - Step 7 alone is not enough. A role from above the caller would stay, and moving B up
      would widen it past anything the caller could assign or create (the gate refuses such
      a role on assignment, and `GrantGuard` still guards role creation). A Move sideways
      does the same harm: it carries such a role onto a subtree it never covered. So any Move
      whose target is not at or below the current organization, and that would keep such a
      role, is refused (step 8). Only a Move down is allowed with such a role, because the
      role already applied over the target's whole subtree, so where it applies only
      narrows.
    - A Move that keeps no roles needs only `User` `Write`, even though it removes roles
      that `RemoveRoleFromUserCommand` would need `Role` `Write` over. That asymmetry is
      accepted, because it only narrows rights: a role off the new line cannot stay valid
      there.

    What happens to the roles on the membership:
    - roles whose organization is an ancestor of the target, the target itself, or a
      descendant of it, stay;
    - a role from above the caller stays on a Move down. The "not above A" limit
      applies to choosing a role, not to keeping one that somebody higher assigned;
    - the other roles are removed, each raising `RoleRemovedFromUserDomainEvent`.

    The handler passes the held roles' organization ancestries to the aggregate, because
    `UserRole` records only role ids. A held role missing from that map is a programming
    error: `MoveMembership` throws `ArgumentException` and changes nothing. The aggregate
    raises `UserMembershipMovedDomainEvent(UserId, ApplicationId, From, To)` and bumps
    `Version`. A remembered active organization that is no longer reached falls back as in
    item 6.
18. **Remove** is addressed by user and application only. The handler answers in this order:
    1. unknown application: 404;
    2. no membership in the application: 404, as for Move. Previously that was a no-op;
       now the answer cannot tell "no membership" from "a membership you cannot see";
    3. membership organization not within the caller's reach: 404;
    4. the last membership: 409.

    Removing a membership removes its roles, each raising `RoleRemovedFromUserDomainEvent`.

    Step 4 reveals that B has no membership anywhere else, and a success reveals that B
    has one. The rule of item 4 cannot be kept without saying so. This is accepted, and
    recorded next to the Add exception.

### Concurrency

19. **Every change to memberships or to role assignments bumps `User.Version`.** That
    includes `AssignRole` and `RemoveRole`, which do not bump it today.
    - An assignment racing a Move: the second to commit fails on `Version` and gets 409.
    - An assignment racing a Remove: depending on how EF orders the statements, the second
      to commit fails either on `Version` or on the new foreign key from `user_roles` to
      `user_memberships` (PostgreSQL 23503). So `CommitUnitOfWorkBehavior`
      (`BuildingBlocks.Infrastructure/Persistence`) also translates a `DbUpdateException`
      whose inner `PostgresException` has SQL state 23503 into `ConcurrencyConflictException`
      (409), next to its existing `DbUpdateConcurrencyException` mapping. This is generic,
      not tied to one constraint: every handler already pre-checks the references it knows
      about, so a foreign-key violation at commit always means another writer changed the
      referenced row after the check. That is a concurrency conflict, and today it answers
      an opaque 500. Neither race now answers 500.
    - Accepted: two concurrent Adds in the same application, or two concurrent assignments
      of the same role, can fail on a primary key (PostgreSQL 23505) before the `Version`
      check, depending on statement order, and answer 500. The data stays consistent.
      23505 is not mapped, because a duplicate key more often means a bug than a race.

### Architecture docs at merge

- `11-Authentication-and-Authorization.md`:
  - Rewrite *Deciding / Where* (a user is placed by memberships, not "owned by one
    organization").
  - Rewrite *Memberships and the active organization* for one membership per application
    with no Default, including items 8 and 9 ("visible", "at their own organization").
  - *Scoping what is read* describes one scope instead of two.
  - The ⏳ entry on service identity: correct the "seven scoped handlers" wording.
  - The ⏳ filtering line records that only the Users list page is done.
  - The ⏳ "What a user may do in the organization they stand in" is reworded, not closed.
    Rights now come from the roles on the membership, scoped at the membership's
    organization. Recomputing a user's access from the active organization is a later spec.
  - A new ⏳: a user cannot be switched off, and an application whose members have no other
    membership cannot be deleted, until a user can be blocked or deleted.
  - The `GrantGuard` table (it lists `AssignRoleToUserCommand` as one of three places, and
    says "leaving any one out leaks the whole rule") is rewritten: two places now.
  - "There is no ⚠️ left here: the escalation route through Role / Write is closed" becomes a
    ⚠️ recording the accepted escalation through assignment, dated 2026-09-29.
  - The seeded administrator table: the "Organization" row becomes the (Platform, root)
    membership.
  - Item 13a, the whole-account rule, is added next to the gate's rules.
  - The deliberate exceptions to "a refusal must not leak existence" and to "visibility =
    reach": Add's 409 (item 16) and `GetUserRolesQuery` showing roles above the caller's
    reach (*Contracts*).
- `10-Roles-and-Access.md`:
  - Rewrite the assignment rules: a role goes on a membership; which roles can be assigned
    (item 10); the scope comes from the membership (item 9); Move with kept roles needs
    `Role` `Write` (item 17).
  - Record that assignment is not guarded by `GrantGuard`, and why.
- `09-Persistence-and-CQRS.md`:
  - The optimistic-concurrency paragraph ("memberships and no Default") says what `Version`
    now guards: one membership per application, the last membership, and role assignments.
  - The Default mentioned elsewhere in the document is removed.
- `05-BFF-Topology.md`: the passage on sign-in that mentions the Default.
- `10-Roles-and-Access.md` lines 16-19 ("no grant is scoped by it yet"): grants are now
  scoped per application through the membership they are assigned on.
- `09-Persistence-and-CQRS.md` (the commit behaviour, around lines 133-135): a foreign-key
  violation at commit answers 409, and a duplicate key still answers 500 (item 19).
- `11-...`: the two further accepted disclosures, Remove's "last membership" 409 (item 18)
  and 13a's 404, next to Add's.
- Code comments:
  - the remarks on `GrantGuard` ("Applied in three places");
  - the comments that say a foreign-key violation at commit is a 500 or an "opaque server
    error": `CommitUnitOfWorkBehavior` (its remarks and the catch comment), `Users/Create`,
    `UserRoleConfiguration`, `Organizations/Delete` and `Roles/Delete`;
  - `EffectivePermissions` (the scope is "the organization the caller's roles are anchored
    to");
  - `ICallerScope`'s remarks, and the class and property docs on `User`;
  - the SDK doc comments on `AddUserMembershipCommand` ("the first becomes Default",
    "no-op"), `RemoveUserMembershipCommand` ("hands it to the membership joined
    earliest"), `AssignRoleToUserCommand` ("the user's own organization"),
    `GetUserMembershipsQuery` ("can see"), `CurrentUserDto` and `UserMembershipDto`.

## Out of scope

- **Recomputing access from the active organization.** A user context that depends on the
  active organization, with access worked out from the active organization itself, is a
  later spec. It will revisit item 9, where a role applies at the membership's level. The
  user asked for this on 2026-09-29, and it is recorded in the reworded ⏳ at merge.
- **The `Application` dimension of a role** (a role owned by an application as well as an
  organization, as in the permission tuple in `CLAUDE.md`). Assigning roles on a membership
  is compatible with it. That is a later spec.
- **Blocking or deleting a user**, and therefore **deleting an application whose members have
  no other membership**. `Applications/Delete` keeps its 409. Recorded as a gap (see above).
- **The other list pages** (Organizations, Applications, Roles) following the active
  organization, and **forms that default to it**. Each page's own spec does that. This spec
  only moves those handlers from the old visible set to reach (item 5). That is a change of
  scope root, not the active-organization filter.
- **Lists that are not list pages** (a user's roles, memberships and assignable roles; the
  switcher's reach queries; catalogs). The `CLAUDE.md` rule does not cover them, so they
  need no exception.
- **`Platform.Web` pages.** There is no membership page and no role-assignment page yet. The
  switcher and `Pages/Users.razor` need no change. Only its unit tests change (see
  *Acceptance*).
- **An identity for a service** is unchanged.

## Contracts

All are in `Kmg.Lumini.Customer.Sdk`, and all routes are on the `users` resource
(`UserEndpoints`).

| Contract | Route | Change |
|---|---|---|
| `GetUsersQuery` | `GET /api/users` | Behaviour: only users with a membership in the active organization (item 14). |
| `CreateUserCommand` | `POST /api/users` | Shape unchanged. The doc comment says it is the organization of the user's membership in the caller's application, within the caller's reach. |
| `CurrentUserDto` | `GET /api/users/me` | **Breaking:** `OrganizationId` removed. `Roles` and `EffectiveAccesses` come from the membership in the entered application. `Memberships` stays a list, of at most one. |
| `UserMembershipDto` | - | **Breaking:** `IsDefault` removed. |
| `GetUserMembershipsQuery` | `GET /{userId}/memberships` | Shape unchanged. Still lists only memberships within the caller's reach. |
| `AddUserMembershipCommand` | `POST /{userId}/memberships` | Shape unchanged. An existing membership in the application now gives 409. |
| `RemoveUserMembershipCommand` | `DELETE /{userId}/memberships/{applicationId}` | **Breaking:** `OrganizationId` removed; `UserEndpoints.Membership` loses `/{organizationId}`; `IUserApi.RemoveMembershipAsync` loses its `organizationId` parameter. No membership in the application now answers 404 instead of a no-op (item 18). |
| `MoveUserMembershipCommand` (new) | `PUT /{userId}/memberships/{applicationId}` | `UserId`, `ApplicationId`, `OrganizationId`. `[RequiresPermission(User, Write)]`, `IScopedRequest` on `UserId`. `IUserApi.MoveMembershipAsync`. |
| `SetDefaultUserMembershipCommand` | `PUT /{userId}/memberships/{applicationId}/default` | **Removed**, with its handler, its endpoint mapping, `UserEndpoints.DefaultMembership` and `IUserApi.SetDefaultMembershipAsync`. |
| `SetInitialPasswordCommand` | unchanged (`credentials` resource) | Behaviour: 404 unless every membership of the user lies within the caller's reach (item 13a). |
| `GetUserRolesQuery` | `GET /{userId}/memberships/{applicationId}/roles` | **Breaking:** gains `ApplicationId`; route moves from `/{userId}/roles`. Returns every role on that membership with its grants, **including roles of organizations above the caller's reach** - a deliberate exception to "visibility = reach" (item 5): a user's roles are facts about the user, and an administrator who sees only part of them misjudges what the user can do. 404 when the user has no membership there, or when it is outside the caller's reach. |
| `AssignRoleToUserCommand` | `POST /{userId}/memberships/{applicationId}/roles` | **Breaking:** gains `ApplicationId`; route moves. Still gated as `Role` `Write` over the role. 404 when there is no membership or it is outside the caller's reach; 409 for a role off the allowed organizations (item 10). No `GrantGuard`. |
| `RemoveRoleFromUserCommand` | `DELETE /{userId}/memberships/{applicationId}/roles/{roleId}` | **Breaking:** gains `ApplicationId`; route moves. 404 when there is no membership or it is outside the caller's reach. Removing a role not held stays a no-op. |
| `GetAssignableRolesQuery` (new) | `GET /{userId}/memberships/{applicationId}/assignable-roles` | `UserId`, `ApplicationId`. `[RequiresPermission(User, Read)]`, `IScopedRequest` on `UserId`. Returns `List<RoleDto>`: every role of the organizations allowed by item 10, where "A's membership" is the caller's membership in the request's application, **excluding roles the membership already holds** (assigning one again is a no-op). Ordered by the role's organization's `Organization.Level`, then by name, then by id, so pages are stable. 404 when the user has no membership in that application, or it is outside the caller's reach. No permission comparison: exactly the set `AssignRole` accepts by organization. |

`GetUserRolesQuery` and `GetAssignableRolesQuery` are gated `User` `Read`, so a caller without
`Role` `Read` sees the grants of the roles they list. That is how `GetUserRolesQuery` works
today, and it is accepted: the grants are part of the answer to "what can this user do".

`IUserApi` changes to match. Apart from tests, the only SDK consumer is `Platform.Web`. It
calls none of the changed membership or role methods, and it does not read
`CurrentUserDto.OrganizationId`. `Platform.Bff` uses only `ICredentialApi` and
`IActiveOrganizationApi`.

## Domain

**`User`:**
- `OrganizationId` is removed.
- `Register(Application, OrganizationId, organizationAncestry, name, email, issuer, subject,
  joinedAt)` creates the first membership, so a user never exists without one (items 4 and
  15).
- `AddMembership` refuses a second membership in the same application, and checks that
  before the application's organization (item 16).
- New static `RolesKeptOnMove(targetAncestry, heldRoleAncestries)`: the one rule for which
  roles stay on a Move, used by the handler and by `MoveMembership` (item 17).
- `RemoveMembership(ApplicationId)` refuses the last membership and removes the roles on it
  (items 4 and 18).
- New `MoveMembership(Application, OrganizationId, targetAncestry,
  IReadOnlyDictionary<RoleId, IReadOnlyCollection<OrganizationId>> heldRoleAncestries)`
  (item 17). It throws `BusinessRuleException` without a membership in the application; the
  handler answers 404 before that.
- `AssignRole(ApplicationId, Role, roleAncestry, membershipAncestry)` checks the placement
  rule of item 10. It throws `BusinessRuleException` without a membership; the handler
  answers 404 before that.
- `RemoveRole(ApplicationId, RoleId)`: removing a role not held is a no-op.
- Every membership and role-assignment change bumps `Version` (item 19).
- `SetDefaultOrganization` is removed.
- The static `Reaches` stays and takes a single organization.

**`UserMembership`:** loses `IsDefault`, `MakeDefault` and `ClearDefault`. `OrganizationId`
becomes settable through the aggregate, for Move.

**`UserRole`:** gains `ApplicationId`.

**`ActiveOrganization.Resolve`:** takes the single membership organization, or none, instead
of a list with flags.

**Events:**
- Removed: `DefaultOrganizationChangedDomainEvent`.
- New: `UserMembershipMovedDomainEvent(UserId, ApplicationId, From, To)`.
- `UserRegisteredDomainEvent` loses `OrganizationId`. The membership created at registration
  raises `UserJoinedOrganizationDomainEvent` as any other membership does.
- `RoleAssignedToUserDomainEvent` and `RoleRemovedFromUserDomainEvent` gain `ApplicationId`.
  `RoleRemovedFromUserDomainEvent` is raised for every role that Move or Remove takes away.

**Read models:**
- `UserReadModel` loses `OrganizationId`.
- `UserMembershipReadModel` loses `IsDefault` and changes key as in item 2.
- `UserRoleReadModel` gains `ApplicationId` and the key of item 8.
- Their `*ReadModelConfiguration`s change to match. A mapped column that no longer exists
  fails only at runtime, as SQL, so the model tests in *Acceptance* cover these mappings.

**Migration** (one, on `CustomerWriteDbContext`). The generated operations are reordered and
supplemented by hand. **Every seed operation EF generates is placed explicitly**, as listed
below; none is left where the generator put it.

1. **Fold memberships.** For each user and application, keep the `is_default` membership, or
   else the earliest-joined one, ties broken by organization id as `User.RemoveMembership`
   does today. Delete the rest. **For the seeded administrator in the Platform, always keep
   the (root, Platform) row**, whatever is marked Default.
2. **Guard.** Fail with a message naming the user ids if any user now has no membership at
   all. Such users are cleaned up by hand in Dev, not given an invented organization.
3. **Drop the Default.** Drop `is_default` and the partial unique index.
4. **Re-key `user_memberships`** to `(user_id, application_id)`. Place here the seed
   operations for the administrator's membership row (the `DeleteData` and `InsertData` EF
   generates because its key changed, or an `UpdateData`, whichever it emits), after the
   re-key and before step 6. A delete placed later would cascade away the assignments
   copied in step 6.
5. **Prepare `user_roles`.** Place here the generated `DeleteData` of the old seeded
   (administrator, `Platform Admin`) assignment, keyed on `(user_id, role_id)`. Placed any
   later, it would match the new row on those two columns and delete it. Then drop the
   primary key and add a nullable `application_id`.
6. **Copy assignments.** Insert a copy of each old assignment for every membership of that
   user whose organization is an ancestor of the role's organization, the same
   organization, or a descendant of it. The seeded assignment is already gone (step 5), so
   it is not copied. Then delete the rows whose `application_id` is null.
7. **Finish `user_roles`.** Set `application_id` NOT NULL, add the key
   `(user_id, application_id, role_id)`, and add the cascading foreign key to
   `user_memberships`. Place here the generated `InsertData` of the new seeded
   (administrator, Platform, `Platform Admin`) assignment.
8. **Drop the home organization.** Drop `users.organization_id`, its foreign key and its
   index. Place here the generated seed operation for the administrator's `users` row,
   which loses `OrganizationId`, if EF generates one.

**`Down`** restores the schema, not the data, in reverse order:
1. Place first the generated `DeleteData` of the new seeded assignment.
2. Drop the foreign key from `user_roles` to `user_memberships`, because re-keying
   `user_memberships` back is impossible while it stands.
3. De-duplicate `user_roles` on `(user_id, role_id)`, drop `application_id`, and restore the
   old key.
4. Place here the generated `InsertData` of the old seeded assignment, with
   `ON CONFLICT DO NOTHING` semantics: de-duplication may already have kept that row. If
   the generator cannot express that, replace it with SQL.
5. Restore `users.organization_id` from the Platform membership, or else the earliest
   membership. Place the administrator's `users` seed operation after it.
6. Restore `is_default` and the partial index, set every remaining membership to
   `is_default = true`, and re-key `user_memberships` back, placing the membership seed
   operations after the re-key.
7. Deleted memberships and assignments are not restored.

The migration is recorded as **irreversible for data**. Only Dev exists (`deploy/values`),
so no customer data is at stake.

## Acceptance

```
Kmg.Lumini.Customer.Domain.UnitTests
  Users/UserMembershipTests
- Register_WithAnApplicationAndOrganization_CreatesTheFirstMembership
- Register_Always_RaisesRegisteredWithoutAnOrganization
- Register_Always_RaisesJoinedOrganizationForTheFirstMembership
- AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRule
- AddMembership_InAnotherApplication_AddsASecondMembership
- RemoveMembership_WhenItIsTheLastOne_ThrowsBusinessRule
- RemoveMembership_WhenAnotherApplicationRemains_RemovesItAndItsRoles
- RemoveMembership_WithRoles_RaisesRoleRemovedForEach
- MoveMembership_ToADifferentOrganization_ChangesTheOrganizationAndRaisesMoved
- MoveMembership_ToTheSameOrganization_IsANoOp
- MoveMembership_WithRolesOfAncestorsSelfAndDescendantsOfTheTarget_KeepsThem
- MoveMembership_WithRolesOffTheTargetsLine_RemovesThemAndRaisesRoleRemovedForEach
- MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule
- MoveMembership_WithoutAMembershipInTheApplication_ThrowsBusinessRule
- MoveMembership_WithAHeldRoleMissingFromTheAncestries_ThrowsArgumentAndChangesNothing
- RolesKeptOnMove_WithRolesOnAndOffTheTargetsLine_ReturnsOnlyThoseOnIt
- AddMembership_WhenDuplicateAndOutsideTheApplicationsOrganization_ThrowsForTheDuplicate
- MoveMembership_ToADifferentOrganization_IncrementsVersion
- AssignRole_FromTheMembershipOrganization_Assigns
- AssignRole_FromAnAncestorOfTheMembershipOrganization_Assigns
- AssignRole_FromADescendantOfTheMembershipOrganization_Assigns
- AssignRole_FromASibling_ThrowsBusinessRule
- AssignRole_WithoutAMembershipInTheApplication_ThrowsBusinessRule
- AssignRole_TheSameRoleOnTwoMemberships_HoldsItOnEach
- AssignRole_Always_RaisesAssignedWithTheApplication
- RemoveRole_WithTheRoleOnTwoMemberships_RemovesItFromThatMembershipOnly
- RemoveRole_WhenHeld_RaisesRemovedWithTheApplication
- RemoveRole_WhenNotHeld_IsANoOp
- AssignRole_WhenNotYetHeld_IncrementsVersion
- RemoveRole_WhenHeld_IncrementsVersion
  Users/ActiveOrganizationTests
- Resolve_WhenTheRequestedOrganizationIsInTheMembershipSubtree_ReturnsIt
- Resolve_WhenTheRequestedOrganizationIsOutside_ReturnsTheMembershipOrganization
- Resolve_WithNothingRequested_ReturnsTheMembershipOrganization
- Resolve_WithNoMembership_ReturnsNull
  Roles/EffectivePermissionsTests
- None_ForAnyTarget_AllowsNothing
- None_WithNoGrantsAsked_CoversNothing
- Covers_WithNoGrantsAskedAndAScope_IsTrue

Kmg.Lumini.Customer.Application.UnitTests
  Authorization/CallerScopeTests
- PermissionsAsync_WithRolesOnTwoApplications_CountsOnlyTheRequestsApplication
- PermissionsAsync_WithARoleFromAnAncestor_ScopesAtTheMembershipOrganization
- PermissionsAsync_WithNoMembershipInTheApplication_HoldsNothing
- PermissionsAsync_WithNoApplication_HoldsNothing
- ReachableOrganizationsAsync_WithOneMembership_IsItsSubtree
- ReachableOrganizationsAsync_WithNoApplication_IsEmpty
  Authorization/RequestAuthorizerTests
- Authorization_OverAUserWithAMembershipInScopeInAnotherApplication_Allows
- Authorization_OverAUserWithNoMembershipInScope_Denies
- Authorization_CreateUserOutsideTheCallersReach_Denies
- Authorization_CreateUserInADescendantOfTheCallersMembership_Allows
- Authorization_AssignRoleFromAboveTheCallersMembership_Denies
- Authorization_CreateUserForAnUnknownOrganization_Denies
- Authorization_MembershipCommandForAnUnknownUser_Denies
- Authorization_UntargetedRequestWithNoScope_Denies
  Authorization/ReadScopingTests
- GetOrganizations_WithAMembershipInAChild_ReturnsOnlyItsSubtree
- GetOrganizationById_OutsideTheMembershipSubtree_ReturnsNotFound
- GetApplications_WithAMembershipInAChild_ExcludesApplicationsAbove
- GetApplicationById_OutsideTheMembershipSubtree_ReturnsNotFound
- GetRoles_WithAMembershipInAChild_ExcludesAncestorOrganizationsRoles
- GetRoleById_OutsideTheMembershipSubtree_ReturnsNotFound
  Users/GetTests
- Handle_WithMembersOfTheActiveOrganization_ReturnsOnlyThem
- Handle_WithAMembershipThereInAnotherApplication_IncludesTheUser
- Handle_WithMembersOfDescendants_ExcludesThem
- Handle_WithMembersElsewhere_CountsOnlyTheActiveOrganizations
- Handle_WithTwoMatchingMemberships_ListsTheUserOnce
- Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage
  Users/CreateTests
- CreateUser_Always_MakesTheUserAMemberOfTheCallersApplicationAtTheOrganization
- CreateUser_Always_AssignsNoRoles
- CreateUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule
- CreateUser_WhenCallerHasNoApplication_ThrowsForbidden
  Users/GetCurrentTests
- Handle_WithRolesOnTwoApplications_ReturnsOnlyTheEnteredApplications
- Handle_WithAMembership_ReturnsAtMostOneMembership
- Handle_WithNoApplication_ReturnsNoRolesAccessesOrMemberships
  Users/MembershipAdministrationTests
- GetMemberships_WithAMembershipOutsideTheCallersReach_OmitsIt
- AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRuleAndStagesNothing
- AddMembership_ForAnOrganizationOutsideTheCallersReach_ThrowsNotFound
- AddMembership_WhenTheExistingMembershipIsOutsideTheCallersReach_ThrowsBusinessRuleWithoutNamingIt
- AddMembership_OutsideTheCallersReachForAnExistingMember_ThrowsNotFoundNotBusinessRule
- MoveMembership_WithinTheCallersReach_Moves
- MoveMembership_WithAHeldRoleOffTheNewLine_RemovesIt
- MoveMembership_ToAnOrganizationOutsideTheCallersReach_ThrowsNotFound
- MoveMembership_WhenTheCurrentMembershipIsOutsideTheCallersReach_ThrowsNotFound
- MoveMembership_WithoutAMembershipInTheApplication_ThrowsNotFound
- MoveMembership_ForAnUnknownApplication_ThrowsNotFound
- MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule
- MoveMembership_KeepingRolesWithoutRoleWrite_ThrowsForbidden
- MoveMembership_KeepingNoRolesWithOnlyUserWrite_Moves
- MoveMembership_ToTheSameOrganizationWithoutRoleWrite_IsANoOp
- MoveMembership_UpKeepingARoleAboveTheMover_ThrowsForbidden
- MoveMembership_DownKeepingARoleAboveTheMover_KeepsIt
- MoveMembership_SidewaysKeepingARoleAboveTheMover_ThrowsForbidden
- MoveMembership_UpKeepingOnlyRolesWithinReach_Moves
- MoveMembership_OutsideTheApplicationsOrganizationWithoutRoleWrite_ThrowsBusinessRuleNotForbidden
- MoveMembership_WhenBothCurrentAndTargetAreOutsideReach_ThrowsNotFoundForTheCurrent
- RemoveMembership_ByUserAndApplication_RemovesItAndItsRoles
- RemoveMembership_TheLastOne_ThrowsBusinessRule
- RemoveMembership_WhenTheMembershipIsOutsideTheCallersReach_ThrowsNotFound
- RemoveMembership_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound
- RemoveMembership_ForAnUnknownApplication_ThrowsNotFound
  Users/RoleAssignmentTests
- AssignRole_FromAnAncestorWithinTheCallersReach_Assigns
- AssignRole_FromADescendantOfTheUsersMembership_Assigns
- AssignRole_GrantingMoreThanTheCallerHolds_Assigns
- AssignRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound
- AssignRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound
- RemoveRole_ForOneApplication_LeavesTheOtherMembershipsRole
- RemoveRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound
- RemoveRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound
- GetRoles_ForOneApplication_ReturnsOnlyThatMembershipsRoles
- GetRoles_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound
- GetRoles_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound
- GetRoles_WithARoleAboveTheCallersReach_IncludesIt
  Users/GetAssignableRolesTests (new)
- Handle_WithRolesOnTheLineFromTheCallerToTheUser_ReturnsThem
- Handle_WithRolesOfDescendantsOfTheUser_ReturnsThem
- Handle_WithRolesAboveTheCallersMembership_ExcludesThem
- Handle_WithRolesOfSiblings_ExcludesThem
- Handle_WithRolesGrantingMoreThanTheCallerHolds_StillReturnsThem
- Handle_WithRolesAlreadyHeld_ExcludesThem
- Handle_WithSeveralLevels_OrdersByLevelThenNameThenId
- Handle_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound
- Handle_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound
  Users/GetReachableOrganizationChildrenTests
- Handle_WithNoParent_ReturnsTheMembershipOrganizationAsTheOnlyRoot
  Credentials/VerifyTests
- Verify_WithARememberedOrganizationStillReached_StandsThere
- Verify_WithARememberedOrganizationNoLongerReached_StandsInTheMembershipOrganization
- Verify_WithNoRememberedOrganization_StandsInTheMembershipOrganization
  Credentials/SetInitialPasswordTests
- SetInitialPassword_WhenEveryMembershipIsWithinTheCallersReach_Sets
- SetInitialPassword_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
  Persistence/CommitUnitOfWorkBehaviorTests
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesAForeignKey_ThrowsConcurrencyConflict
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LetsTheExceptionThrough

Kmg.Lumini.Customer.Infrastructure.UnitTests
  Domain/Users/SeededPlatformAdministratorTests
- Model_UserMemberships_IsKeyedByUserAndApplication
- Model_UserRoles_IsKeyedByUserApplicationAndRole
- Model_UserRoles_CascadesFromItsMembership
- Model_Users_HasNoOrganizationColumn
- Seed_PlatformAdminAssignment_CarriesThePlatformApplication
  Database/ReadModelMappingTests (new)
- ReadModel_UserMemberships_IsKeyedByUserAndApplication
- ReadModel_UserRoles_CarriesTheApplication
- ReadModel_Users_HasNoOrganizationColumn
```

Tests to rewrite to the new model, not delete without a replacement:
- in Customer.Application: `CallerScopes`, `ReachFixture`, `MembershipAdministrationFixture`,
  the `Users/*Tests`, `LogUserRegisteredTests`, `Applications/DeleteTests`,
  `Organizations/DeleteTests`, `CallerScopeTests`, `RequestAuthorizerTests`, `VerifyTests`
  and `GetReachableOrganizationsTests` (they set `IsDefault` or `OrganizationId`);
  `GrantGuardTests.AssignRoleToUser_WhenTheRoleGrantsMoreThanTheCallerHolds_ThrowsForbidden`
  is **replaced** by `RoleAssignmentTests.AssignRole_GrantingMoreThanTheCallerHolds_Assigns`,
  because item 10 reverses it;
  `MembershipAdministrationTests.RemoveUserMembership_WhenNotHeld_Succeeds` is **replaced**
  by `RemoveMembership_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`, because
  item 18 reverses it;
- in Customer.Domain: `UserMembershipTests`, where three tests are **replaced**:
  `AssignRole_LeavesTheVersion` by `AssignRole_WhenNotYetHeld_IncrementsVersion` (item 19),
  and `AddMembership_WhenAlreadyHeld_LeavesTheVersion` and
  `AddMembership_WhenAlreadyHeld_IsANoOpWithNoEvent` by
  `AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRule` (item 16).
  The existing `RemoveMembership_WhenNotHeld_IsANoOpWithNoEvent` stays as the domain no-op
  test;
  `ActiveOrganizationTests`, `UserTests`;
- in Customer.Infrastructure: `SeededPlatformAdministratorTests` (it asserts the user's
  `OrganizationId` and the membership's `IsDefault`), `UserRepositoryTests`,
  `OrganizationDeleteTests`, and `CustomerSchemaTests` if it touches these tables;
- in BuildingBlocks.Infrastructure: `CommitUnitOfWorkBehaviorTests`, whose
  `CommitUnitOfWorkBehavior_WhenTheCommitFailsOtherwise_LetsTheExceptionThrough` is
  labelled "A foreign key refused the write" and is reworked into the unique-key case above,
  not duplicated;
- in Platform: `test/Platform/Kmg.Lumini.Platform.Web.UnitTests/Auth/AuthStateTests.cs`, which
  builds `CurrentUserDto` positionally with `OrganizationId`.

`Applications/Delete` keeps its 409 unchanged, so the existing
`DeleteApplication_WhenItHasMembers_ThrowsBusinessRule` is its regression test; no new test.

The migration's SQL has no unit test, because unit tests run without a database. It is
checked by applying it to the Dev database. That is task-level evidence for `/plan`, not an
acceptance test.

## Plan

The model change cannot be done in the usual strict layer order. Removing `User.OrganizationId`
or `IsDefault` breaks every layer that reads it in the same build, so each slice below
carries one rule **through every layer it touches**: Domain, Application, Sdk, Api and the EF
configuration. That way each commit builds and is green. The slices are ordered so that
nothing reads a member after the slice that removes it:

1. **Groundwork that changes no model** (tasks 1-2): the commit behaviour in BuildingBlocks,
   and `EffectivePermissions.None`.
2. **One membership per application, no Default** (task 3). This comes first because every
   later rule speaks of "the membership".
3. **The caller's scope moves from the home organization to the membership** (task 4), while
   `User.OrganizationId` still exists. Visibility becomes reach.
4. **Where a target user is** (task 5): the gate places a user by any membership, and
   whole-account operations need every membership.
5. **Roles on the membership** (task 6), then the two new contracts built on it: assignable
   roles (task 7) and Move (task 8).
6. **The Users list page** (task 9), which must stop reading the home organization before
   task 10 removes it.
7. **Removing the home organization** (task 10).
8. **The migration** (task 11), generated once from the final model, as the spec requires a
   single migration.

**The branch is not runnable against a database between task 3 and task 11.** From task 3
the EF model differs from the last migration, so the Customer service would refuse to
migrate or fail at the first query. Unit tests do not touch a database, so every commit is
still green. This is acceptable only because spec 008 merges as one PR (`CLAUDE.md`: one
spec, one branch, one PR). No task may be merged or deployed on its own.

**Code comments and SDK doc comments** that the spec lists as wrong are corrected in the
task that changes the code they describe, not in a separate sweep. **The documents in
`docs/Architecture/`** are updated at close-out by `/implement`, from the spec's
*Architecture docs at merge* list.

**Deployment:** one deployment of the Customer service, running the task 11 migration.
Platform.Bff and Platform.Web call none of the changed SDK methods and read none of the
removed fields, so they need no coordinated release. Before the migration runs on Dev, any
user without a membership must be cleaned up by hand, or the guard (Migration step 2)
fails the migration on purpose.

## Tasks

- [x] 1. **BuildingBlocks: a foreign-key violation at commit answers 409** (item 19).
  `CommitUnitOfWorkBehavior` maps a `DbUpdateException` whose inner `PostgresException` has
  SQL state 23503 to `ConcurrencyConflictException`. Rework the existing
  `CommitUnitOfWorkBehavior_WhenTheCommitFailsOtherwise_LetsTheExceptionThrough` into the
  unique-key case. Correct the "opaque 500" comments in `CommitUnitOfWorkBehavior`,
  `Organizations/Delete` and `Roles/Delete`.
  Tests:
  `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAForeignKey_ThrowsConcurrencyConflict`,
  `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LetsTheExceptionThrough`.
- [x] 2. **Domain: `EffectivePermissions.None` with a nullable scope** (item 5). `Scope`
  becomes `OrganizationId?`. `Allows` and `Covers` answer `false` for a null scope.
  `RequestAuthorizer`'s untargeted branch uses an empty ancestry when the scope is null.
  Nothing constructs `None` yet.
  Tests: `None_ForAnyTarget_AllowsNothing`, `None_WithNoGrantsAsked_CoversNothing`,
  `Covers_WithNoGrantsAskedAndAScope_IsTrue`,
  `Authorization_UntargetedRequestWithNoScope_Denies`.
- [x] 3. **At most one membership per application, and no Default** (items 2, 3, 6, 16, 18).
  **Changes a published SDK contract.**
  - Domain:
    - `UserMembership` loses `IsDefault`;
    - `AddMembership` refuses a duplicate first;
    - `RemoveMembership(ApplicationId)`;
    - `SetDefaultOrganization` and `DefaultOrganizationChangedDomainEvent` are removed;
    - `ActiveOrganization.Resolve` takes the single membership.
  - Application:
    - `AddMembership` gets its new order;
    - `RemoveMembership` works by application: 404 without a membership, and the existing
      membership's organization is checked through `MemberOrganization`;
    - `SetDefaultMembership` is removed;
    - `CallerScope`, `Verify`, `GetCurrent` and `GetMemberships` stop reading `IsDefault`.
  - Sdk and Api:
    - `UserMembershipDto.IsDefault` is removed;
    - `RemoveUserMembershipCommand` loses `OrganizationId`, and `UserEndpoints.Membership`
      changes;
    - `SetDefaultUserMembershipCommand`, `UserEndpoints.DefaultMembership`,
      `IUserApi.SetDefaultMembershipAsync` and its endpoint mapping are removed;
    - the doc comments on Add and Remove are corrected.
  - Infrastructure:
    - `user_memberships` is keyed on `(user_id, application_id)` in the write and read
      configurations;
    - the partial index and the `IsDefault` seed value are removed.

  The replaced tests: `AddMembership_WhenAlreadyHeld_LeavesTheVersion`,
  `AddMembership_WhenAlreadyHeld_IsANoOpWithNoEvent` and
  `RemoveUserMembership_WhenNotHeld_Succeeds`.

  Tests:
  - Domain: `AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRule`,
    `AddMembership_InAnotherApplication_AddsASecondMembership`,
    `AddMembership_WhenDuplicateAndOutsideTheApplicationsOrganization_ThrowsForTheDuplicate`,
    `Resolve_WhenTheRequestedOrganizationIsInTheMembershipSubtree_ReturnsIt`,
    `Resolve_WhenTheRequestedOrganizationIsOutside_ReturnsTheMembershipOrganization`,
    `Resolve_WithNothingRequested_ReturnsTheMembershipOrganization`,
    `Resolve_WithNoMembership_ReturnsNull`.
  - Application:
    `AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRuleAndStagesNothing`,
    `RemoveMembership_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`,
    `RemoveMembership_ForAnUnknownApplication_ThrowsNotFound`,
    `Handle_WithAMembership_ReturnsAtMostOneMembership`,
    `Verify_WithARememberedOrganizationStillReached_StandsThere`,
    `Verify_WithARememberedOrganizationNoLongerReached_StandsInTheMembershipOrganization`,
    `Verify_WithNoRememberedOrganization_StandsInTheMembershipOrganization`.
  - Infrastructure: `Model_UserMemberships_IsKeyedByUserAndApplication`,
    `ReadModel_UserMemberships_IsKeyedByUserAndApplication` (this creates
    `ReadModelMappingTests`).
- [x] 4. **The caller's scope is their membership in the request's application** (items 5, 7,
  15).
  - `CallerScope`:
    - permissions are scoped at the membership's organization, and are `None` without
      one;
    - `RootAsync` and `VisibleOrganizationsAsync` are removed.
  - Every handler that read them uses `ReachableOrganizationsAsync`, and so does
    `MemberOrganization`.
  - `GetCurrent` returns `None` without an application.
  - The doc comments on `ICallerScope`, `EffectivePermissions` and `GetUserMembershipsQuery`
    are corrected, and so are those of the reach queries.
  - Add's steps 2 and 3 now run against reach.

  Tests:
  - `CallerScopeTests`:
    `PermissionsAsync_WithARoleFromAnAncestor_ScopesAtTheMembershipOrganization`,
    `PermissionsAsync_WithNoMembershipInTheApplication_HoldsNothing`,
    `PermissionsAsync_WithNoApplication_HoldsNothing`,
    `ReachableOrganizationsAsync_WithOneMembership_IsItsSubtree`,
    `ReachableOrganizationsAsync_WithNoApplication_IsEmpty`.
  - `RequestAuthorizerTests`: `Authorization_CreateUserOutsideTheCallersReach_Denies`,
    `Authorization_CreateUserInADescendantOfTheCallersMembership_Allows`,
    `Authorization_CreateUserForAnUnknownOrganization_Denies`.
  - `ReadScopingTests`: `GetOrganizations_WithAMembershipInAChild_ReturnsOnlyItsSubtree`,
    `GetOrganizationById_OutsideTheMembershipSubtree_ReturnsNotFound`,
    `GetApplications_WithAMembershipInAChild_ExcludesApplicationsAbove`,
    `GetApplicationById_OutsideTheMembershipSubtree_ReturnsNotFound`,
    `GetRoles_WithAMembershipInAChild_ExcludesAncestorOrganizationsRoles`,
    `GetRoleById_OutsideTheMembershipSubtree_ReturnsNotFound`.
  - `MembershipAdministrationTests`:
    `GetMemberships_WithAMembershipOutsideTheCallersReach_OmitsIt`,
    `AddMembership_ForAnOrganizationOutsideTheCallersReach_ThrowsNotFound`,
    `AddMembership_WhenTheExistingMembershipIsOutsideTheCallersReach_ThrowsBusinessRuleWithoutNamingIt`,
    `AddMembership_OutsideTheCallersReachForAnExistingMember_ThrowsNotFoundNotBusinessRule`,
    `RemoveMembership_WhenTheMembershipIsOutsideTheCallersReach_ThrowsNotFound`.
  - Others: `Handle_WithNoApplication_ReturnsNoRolesAccessesOrMemberships`,
    `Handle_WithNoParent_ReturnsTheMembershipOrganizationAsTheOnlyRoot`.
- [x] 5. **The gate places a user by any membership, and whole-account operations need every
  membership** (items 13, 13a).
  - `RequestAuthorizer.AncestryOf` for `EntityType.User` answers every membership's
    ancestry.
  - `SetInitialPassword` answers 404 unless every membership of the user lies in the
    caller's reach.
  - The `SetInitialPasswordCommand` doc comment is corrected.

  Tests: `Authorization_OverAUserWithAMembershipInScopeInAnotherApplication_Allows`,
  `Authorization_OverAUserWithNoMembershipInScope_Denies`,
  `Authorization_MembershipCommandForAnUnknownUser_Denies`,
  `SetInitialPassword_WhenEveryMembershipIsWithinTheCallersReach_Sets`,
  `SetInitialPassword_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound`.
- [x] 6. **Role assignments live on the membership** (items 8-12, 18, 19).
  **Changes a published SDK contract.**
  - Domain:
    - `UserRole.ApplicationId`;
    - `AssignRole(ApplicationId, Role, roleAncestry, membershipAncestry)` applies the
      placement rule;
    - `RemoveRole(ApplicationId, RoleId)`;
    - both bump `Version`;
    - removing a membership removes its roles, raising `RoleRemovedFromUserDomainEvent`;
    - both role events carry `ApplicationId`.
  - Application:
    - permissions are the roles on the membership of the request's application;
    - `AssignRole`, `RemoveRole` and `GetRoles` work per membership, answer 404 when there is
      no membership or it is outside reach, and do not use `GrantGuard`;
    - `GetCurrent` returns only the entered application's roles.
  - Sdk and Api: `ApplicationId` on `AssignRoleToUserCommand`, `RemoveRoleFromUserCommand`
    and `GetUserRolesQuery`, with routes under `/{userId}/memberships/{applicationId}/roles`.
  - Infrastructure:
    - `user_roles` is keyed on `(user_id, application_id, role_id)`, with a cascading foreign
      key to `user_memberships`, in the write and read configurations;
    - the seeded `Platform Admin` assignment carries the Platform's application id.
  - Comments corrected: `GrantGuard` remarks, `UserRoleConfiguration`, and the
    `AssignRoleToUserCommand` doc comment.

  The replaced tests:
  `GrantGuardTests.AssignRoleToUser_WhenTheRoleGrantsMoreThanTheCallerHolds_ThrowsForbidden`
  and `UserMembershipTests.AssignRole_LeavesTheVersion`.

  Tests:
  - Domain: `AssignRole_FromTheMembershipOrganization_Assigns`,
    `AssignRole_FromAnAncestorOfTheMembershipOrganization_Assigns`,
    `AssignRole_FromADescendantOfTheMembershipOrganization_Assigns`,
    `AssignRole_FromASibling_ThrowsBusinessRule`,
    `AssignRole_WithoutAMembershipInTheApplication_ThrowsBusinessRule`,
    `AssignRole_TheSameRoleOnTwoMemberships_HoldsItOnEach`,
    `AssignRole_Always_RaisesAssignedWithTheApplication`,
    `AssignRole_WhenNotYetHeld_IncrementsVersion`,
    `RemoveRole_WithTheRoleOnTwoMemberships_RemovesItFromThatMembershipOnly`,
    `RemoveRole_WhenHeld_RaisesRemovedWithTheApplication`,
    `RemoveRole_WhenNotHeld_IsANoOp`, `RemoveRole_WhenHeld_IncrementsVersion`,
    `RemoveMembership_WithRoles_RaisesRoleRemovedForEach`.
  - Application: `AssignRole_FromAnAncestorWithinTheCallersReach_Assigns`,
    `AssignRole_FromADescendantOfTheUsersMembership_Assigns`,
    `AssignRole_GrantingMoreThanTheCallerHolds_Assigns`,
    `AssignRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`,
    `AssignRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound`,
    `RemoveRole_ForOneApplication_LeavesTheOtherMembershipsRole`,
    `RemoveRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound`,
    `RemoveRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`,
    `GetRoles_ForOneApplication_ReturnsOnlyThatMembershipsRoles`,
    `GetRoles_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound`,
    `GetRoles_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`,
    `GetRoles_WithARoleAboveTheCallersReach_IncludesIt`,
    `Authorization_AssignRoleFromAboveTheCallersMembership_Denies`,
    `PermissionsAsync_WithRolesOnTwoApplications_CountsOnlyTheRequestsApplication`,
    `Handle_WithRolesOnTwoApplications_ReturnsOnlyTheEnteredApplications`,
    `RemoveMembership_ByUserAndApplication_RemovesItAndItsRoles`.
  - Infrastructure: `Model_UserRoles_IsKeyedByUserApplicationAndRole`,
    `Model_UserRoles_CascadesFromItsMembership`,
    `Seed_PlatformAdminAssignment_CarriesThePlatformApplication`,
    `ReadModel_UserRoles_CarriesTheApplication`.
- [x] 7. **`GetAssignableRolesQuery`** (item 10, *Contracts*).
  **Adds a published SDK contract.**
  - The new query, its handler, its endpoint and `IUserApi.GetAssignableRolesAsync`.
  - It returns the roles whose organizations are allowed by item 10, leaving out roles
    already held, ordered by level, then name, then id.

  Tests: `Handle_WithRolesOnTheLineFromTheCallerToTheUser_ReturnsThem`,
  `Handle_WithRolesOfDescendantsOfTheUser_ReturnsThem`,
  `Handle_WithRolesAboveTheCallersMembership_ExcludesThem`,
  `Handle_WithRolesOfSiblings_ExcludesThem`,
  `Handle_WithRolesGrantingMoreThanTheCallerHolds_StillReturnsThem`,
  `Handle_WithRolesAlreadyHeld_ExcludesThem`,
  `Handle_WithSeveralLevels_OrdersByLevelThenNameThenId`,
  `Handle_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound`,
  `Handle_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound`.
- [x] 8. **`MoveUserMembershipCommand`** (item 17). **Adds a published SDK contract.**
  - Domain: `User.RolesKeptOnMove`, `MoveMembership`, and
    `UserMembershipMovedDomainEvent`.
  - Application: the handler with its eight steps.
  - Sdk and Api: the command, its endpoint, and `IUserApi.MoveMembershipAsync`.

  Tests:
  - Domain: `MoveMembership_ToADifferentOrganization_ChangesTheOrganizationAndRaisesMoved`,
    `MoveMembership_ToTheSameOrganization_IsANoOp`,
    `MoveMembership_WithRolesOfAncestorsSelfAndDescendantsOfTheTarget_KeepsThem`,
    `MoveMembership_WithRolesOffTheTargetsLine_RemovesThemAndRaisesRoleRemovedForEach`,
    `MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule`,
    `MoveMembership_WithoutAMembershipInTheApplication_ThrowsBusinessRule`,
    `MoveMembership_WithAHeldRoleMissingFromTheAncestries_ThrowsArgumentAndChangesNothing`,
    `MoveMembership_ToADifferentOrganization_IncrementsVersion`,
    `RolesKeptOnMove_WithRolesOnAndOffTheTargetsLine_ReturnsOnlyThoseOnIt`.
  - Application: `MoveMembership_WithinTheCallersReach_Moves`,
    `MoveMembership_WithAHeldRoleOffTheNewLine_RemovesIt`,
    `MoveMembership_ToAnOrganizationOutsideTheCallersReach_ThrowsNotFound`,
    `MoveMembership_WhenTheCurrentMembershipIsOutsideTheCallersReach_ThrowsNotFound`,
    `MoveMembership_WithoutAMembershipInTheApplication_ThrowsNotFound`,
    `MoveMembership_ForAnUnknownApplication_ThrowsNotFound`,
    `MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule`,
    `MoveMembership_KeepingRolesWithoutRoleWrite_ThrowsForbidden`,
    `MoveMembership_KeepingNoRolesWithOnlyUserWrite_Moves`,
    `MoveMembership_ToTheSameOrganizationWithoutRoleWrite_IsANoOp`,
    `MoveMembership_UpKeepingARoleAboveTheMover_ThrowsForbidden`,
    `MoveMembership_DownKeepingARoleAboveTheMover_KeepsIt`,
    `MoveMembership_SidewaysKeepingARoleAboveTheMover_ThrowsForbidden`,
    `MoveMembership_UpKeepingOnlyRolesWithinReach_Moves`,
    `MoveMembership_OutsideTheApplicationsOrganizationWithoutRoleWrite_ThrowsBusinessRuleNotForbidden`,
    `MoveMembership_WhenBothCurrentAndTargetAreOutsideReach_ThrowsNotFoundForTheCurrent`.
- [x] 9. **The Users list page follows the active organization** (item 14). `Users/Get`
  filters by memberships in the active organization, in any application, lists each user
  once and counts the same set.
  Tests: `Handle_WithMembersOfTheActiveOrganization_ReturnsOnlyThem`,
  `Handle_WithAMembershipThereInAnotherApplication_IncludesTheUser`,
  `Handle_WithMembersOfDescendants_ExcludesThem`,
  `Handle_WithMembersElsewhere_CountsOnlyTheActiveOrganizations`,
  `Handle_WithTwoMatchingMemberships_ListsTheUserOnce`,
  `Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage`.
- [x] 10. **A user has no home organization, and always at least one membership** (items 1,
  4, 15). **Changes a published SDK contract.**
  - Domain:
    - `User.OrganizationId` is removed;
    - `Register` creates the first membership;
    - `RemoveMembership` refuses the last one;
    - `UserRegisteredDomainEvent` loses `OrganizationId`.
  - Application: `Users/Create` registers the user with the membership, and `GetCurrent`
    stops reading the home organization.
  - Sdk: `CurrentUserDto.OrganizationId` is removed.
  - Infrastructure:
    - `UserReadModel.OrganizationId` is removed;
    - the `users` configuration drops the column, its foreign key and its index;
    - the seeded administrator row drops the column.
  - Tests rewritten: `LogUserRegisteredTests`, `SeededPlatformAdministratorTests`, and
    Platform.Web's `AuthStateTests`.
  - Comments corrected: the `User` class and property docs, `Users/Create`, and the
    `CurrentUserDto` doc.

  Tests:
  - Domain: `Register_WithAnApplicationAndOrganization_CreatesTheFirstMembership`,
    `Register_Always_RaisesRegisteredWithoutAnOrganization`,
    `Register_Always_RaisesJoinedOrganizationForTheFirstMembership`,
    `RemoveMembership_WhenItIsTheLastOne_ThrowsBusinessRule`,
    `RemoveMembership_WhenAnotherApplicationRemains_RemovesItAndItsRoles`.
  - Application:
    `CreateUser_Always_MakesTheUserAMemberOfTheCallersApplicationAtTheOrganization`,
    `CreateUser_Always_AssignsNoRoles`,
    `CreateUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule`,
    `CreateUser_WhenCallerHasNoApplication_ThrowsForbidden`,
    `RemoveMembership_TheLastOne_ThrowsBusinessRule`.
  - Infrastructure: `Model_Users_HasNoOrganizationColumn`,
    `ReadModel_Users_HasNoOrganizationColumn`.
- [x] 11. **The migration** (*Migration*). **Needs a migration, and must be deployed with
  the Customer service.**
  - Generate one migration from the final model, then hand-order it as the spec's steps
    Up 1-8 and Down 1-7, placing every seed operation explicitly.
  - Evidence (not a unit test):
    - apply it to a copy of the Dev database, and check the guard and the folded data;
    - run `Down` and then `Up` again;
    - start the system through the AppHost and sign in as the seeded administrator.

## Open questions

Answered in discussion on 2026-09-29, before the spec was written:

1. **Which users does the list show?** At first: users of the home organization, because
   authorization was keyed to it. The answer: no home organization at all. Membership is the
   only link, and the list shows users with a membership in the active organization, in any
   application (items 1 and 14).
2. **Outside reach on create: 403 or 404?** 403 from the gate, as for any target outside the
   caller's scope (item 15).
3. **Reach in addition to the gate, or instead?** No longer a question: reach and the
   permission scope are the same set (items 5 and 8).
4. **Should the Users page say which organization it lists?** No, the switcher shows it.
5. **Where do role assignments live?** On the membership (item 8), with the scope from the
   membership (item 9).
6. **The switcher.** The active organization is anything in the membership's subtree, the
   last one is remembered, and the reach contracts are unchanged. This spec builds on spec
   007 merged (items 6 and 7).
7. **Where is a user for the gate?** Anywhere any of their memberships is, in any application
   (item 13).
8. **Changing a user's organization.** A Move command. Add refuses a second membership
   (items 16 and 17).
9. **A user with no membership.** Forbidden: the last membership cannot be removed (item 4).
10. **Existing data.** Keep the Default, copy assignments onto matching memberships, fail on
    users with no membership, and a `Down` that restores only the schema (*Migration*).

Answered on 2026-09-29, after the spec was written:

11. **Add to the organization already held: 409 or no-op?** 409 for any existing membership
    in the application, so that "add" never means "move" (item 16).
12. **`CurrentUserDto.Memberships`: list or single?** A list of at most one, so the DTO
    breaks once, not twice.
13. **`GetAssignableRolesQuery`: gated as `User` `Read`?** Yes. It is a question about that
    user's membership, so it is gated over the user.

Answered on 2026-09-29, after `/spec-review`:

14. **An application whose members have no other membership cannot be deleted.** Keep the
    409 and record it as a gap next to blocking and deleting a user (*Out of scope*).
15. **Do the lists about one user need to be exceptions to the active-organization rule?**
    No. The rule covers list pages, routed pages listing one entity type, and `CLAUDE.md`
    was corrected to say so. A user's roles, memberships and assignable roles are not list
    pages.
16. **Which roles are assignable, and how is that decided?** By where the role's
    organization lies, not by comparing grants. The allowed organizations are B's
    membership organization, its descendants, and its ancestors up to A's membership
    organization (item 10). A role from a descendant applies at the member's level for now
    (item 9); recomputing access from the active organization is a later spec.
17. **Does `GrantGuard` still apply to assignment?** No. An assigner may hand out a role
    granting more than they hold. This was accepted knowingly. `GrantGuard` stays on
    creating a role and on raising its grants (item 10).
18. **Does Move keep a role above the mover?** Yes. Move keeps every role on the target's
    line, up to the root and down to the leaves. The "not above A" limit applies to choosing
    a role, not to keeping one that somebody higher assigned (item 17). Confirmed after the
    second review: a role from above A is an ancestor of everything A reaches, so no Move
    within reach could take it off the line.

Answered on 2026-09-29, after the second `/spec-review`:

19. **An operation on the whole account.** Needs every membership of the user within the
    caller's reach, else 404. Otherwise a low administrator in one application could set the
    password of a root administrator in another (item 13a).
20. **Move up widens the kept roles.** A Move that keeps any role needs `Role` `Write` over
    the target, as assigning a role does. A Move that keeps none needs only `User` `Write`
    (item 17).
21. **Roles above the caller's reach in `GetUserRolesQuery`.** Shown with their grants, as a
    recorded exception to "visibility = reach": they are facts about the user (*Contracts*).
22. **Remove with no membership.** 404, as for Move, so the answer does not tell "none" from
    "one you cannot see" (item 18).
23. **Add over a membership outside reach.** 409 without naming the organization. It reveals
    only that the user is a member of the application, and is accepted (item 16).

Answered on 2026-09-30, after the third `/spec-review`:

24. **Move up that would keep a role from above the mover.** Refused with 403. Otherwise a
    Move would widen a role the mover could neither assign nor create, which goes beyond the
    escalation accepted for assignment (item 17, step 8). After the fourth review this was
    widened on 2026-09-30 to a Move sideways too: any Move whose target is not at or below
    the current organization. Only a Move down may keep such a role.

Decided by the author while applying the third review, and confirmed on 2026-09-30:

25. **A foreign-key violation at commit answers 409, generically.** Needed so an assignment
    racing a Remove does not answer 500 (item 19). It is a BuildingBlocks change, so it
    applies to every service: any such violation after a handler's own checks means another
    writer changed the referenced row.
26. **`GetAssignableRolesQuery` leaves out roles already held.** Assigning one again would
    be a no-op, so offering it only adds noise (*Contracts*).

Answered on 2026-09-30, after the fourth `/spec-review`:

27. **A duplicate key at commit.** Two concurrent Adds, or two concurrent assignments of
    the same role, may answer 500. Accepted on 2026-09-30 as rare, with the data consistent;
    23505 stays unmapped (item 19).
