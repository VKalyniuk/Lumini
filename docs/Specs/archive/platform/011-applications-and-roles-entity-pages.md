# 011 - Applications and roles follow the active organization and get detail pages

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer, Platform.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/08-Testing-Strategy.md

Tier 2: the change alters published Customer SDK contracts (`GetApplicationsQuery`,
`GetRolesQuery`, `CreateApplicationCommand`, `CreateRoleCommand`), changes which rows two
scoped queries return, and spans the Customer service and Platform.Web.

## Problem

`CLAUDE.md` has three rules that the Applications and Roles pages do not follow. The
05-BFF-Topology.md *Current state* lists both pages as not yet under the entity page rule.
11-Authentication-and-Authorization.md (*What is not here*) lists them as not yet filtered by
the active organization.

- **The lists show the whole reach, not the active organization.**
  - `Applications/Get` (`Customer.Application/Applications/Get.cs`) returns every application
    whose organization is in `ICallerScope.ReachableOrganizationsAsync`. `GetApplicationsQuery`
    has an optional `OrganizationId` that narrows this to one organization.
  - `Roles/Get` (`Customer.Application/Roles/Get.cs`) does the same for roles, through
    `GetRolesQuery.OrganizationId`.
  - Neither page sets `OrganizationId`. `Pages/Applications.razor` and `Pages/Roles.razor`
    call `GetListAsync` with `Take = 200` only. A caller standing in the root therefore sees
    the applications and roles of every organization in the tree.
- **A create must name its organization.**
  - `CreateApplicationCommand.OrganizationId` and `CreateRoleCommand.OrganizationId` are a
    non-nullable `Guid`.
  - Both pages render an organization `<select>` filled from `GetOrganizationsQuery`
    (`Take = 200`) and pre-select `organizations[0]`, not the active organization.
  - `CreateUserCommand.OrganizationId` is already `Guid?` with `null` meaning the active
    organization. The gate (`RequestAuthorizer`, the `IOrganizationScopedRequest` arm)
    already resolves a null `TargetOrganizationId` from `ActiveOrganizationAsync`. Only the
    application and role contracts and handlers do not use this.
- **The list page does everything, and an entity has no page.**
  - Both pages have an inline "New ..." form above the table.
  - Neither page can show or edit one entity. `GetApplicationByIdQuery`,
    `UpdateApplicationCommand`, `GetRoleByIdQuery` and `UpdateRoleCommand` exist with
    endpoints and `IApplicationApi`/`IRoleApi` methods, but nothing in Platform.Web calls
    them.
  - The create form is shown to every caller, whatever their grants.

## Outcome

### The lists follow the active organization

- **`Applications/Get`** returns the applications whose `OrganizationId` is the caller's
  active organization itself, not its descendants. `TotalCount` counts the same set.
  - With no active organization the page is empty. The gate refuses such a caller first,
    so this is a guard, not a path, as in `Users/Get`.
  - The order stays by name. The type name is still resolved from the catalog.
- **`Roles/Get`** does the same for roles, with each role's grants as today.
- The active organization lies within reach, so both lists only narrow what the caller sees.
- `GetApplicationsQuery.OrganizationId` and `GetRolesQuery.OrganizationId` are removed
  (*Open question 1*).
- `Applications/GetById` and `Roles/GetById` do not change. A detail page is not a list
  page, so `/applications/{id}` and `/roles/{id}` show anything in reach, including an entity
  of a descendant organization. This is the same rule as `/users/{id}`.

### Creates default to the active organization

- `CreateApplicationCommand.OrganizationId` and `CreateRoleCommand.OrganizationId` become
  `Guid?`. `null` means the caller's active organization, and the XML doc says so, in the
  words of `CreateUserCommand`.
- **`Applications/Create`** and **`Roles/Create`** resolve a null organization from
  `ICallerScope.ActiveOrganizationAsync`, the same per-request scope the gate resolved it
  from. With no active organization they throw `ForbiddenException`, as
  `Registration.PlaceAsync` does. `Applications/Create` gains an `ICallerScope` dependency
  for this.
- An organization named explicitly is gated as today, by the `IOrganizationScopedRequest`
  arm of `RequestAuthorizer`.

### Applications, under the entity page rule

- **`/applications`** lists the active organization's applications by name and type.
  - The subtitle names the active organization (`AuthState.ActiveOrganizationName`), as
    `/users` does.
  - The Organization column goes, because every row is in the active organization. The
    Settings column also goes and moves to the detail page (*Open question 4*).
  - Each row opens `/applications/{id}`.
  - A caller with `Application` / `Write` sees a "New application" button above the table.
  - The inline create form is removed.
- **`/applications/{id}`** shows the following, read from `IApplicationApi.GetByIdAsync`:
  - name and type;
  - the settings JSON in a monospace block.

  It does not show the owning organization (*Open question 3*).

  A caller with `Application` / `Write` sees "Edit". When the read answers 404 or 403, the
  page says the application does not exist or is not the caller's to see. It does not say
  which.
- **`/applications/{id}/edit`** shows the name as an input and the settings as a multi-line
  input.
  - The type is shown read-only. `UpdateApplicationCommand` does not change it.
  - Save sends `UpdateApplicationCommand` through `IApplicationApi.UpdateAsync`, then goes
    to `/applications/{id}`, which reads the application again.
  - On a failure the page stays in edit mode, keeps what was typed and shows the service's
    message. That message is the domain's for a 400 (an empty name, or settings that are not
    valid JSON).
- **`/applications/new`** shows a type `<select>` filled from `IApplicationApi.GetTypesAsync`,
  the name and the settings.
  - It has no organization field (*Open question 2*). A note says the application is created
    in the active organization, as `/users/new` does.
  - Save sends `CreateApplicationCommand` with `OrganizationId = null` and goes to the new
    application's detail page.

### Roles, under the entity page rule

- **`/roles`** lists the active organization's roles, with each role's grants as badges, as
  today.
  - The subtitle names the active organization, and the Organization column goes.
  - Each row opens `/roles/{id}`.
  - A caller with `Role` / `Write` sees "New role". The inline create form is removed.
- **`/roles/{id}`** shows the following, read from `IRoleApi.GetByIdAsync`:
  - the name;
  - one line for each entity type in the catalog (`IRoleApi.GetEntityTypeAccessesAsync`),
    with its level: None, Read or Write.

  It does not show the owning organization (*Open question 3*).

  A caller with `Role` / `Write` sees "Edit". A failed read reads as for an application.
- **`/roles/{id}/edit`** shows the name as an input and a None / Read / Write `<select>` per
  catalog entity type, as today's create form does.
  - Save sends `UpdateRoleCommand` with every entity type not set to None, so that a type
    set to None is revoked by the reconcile.
  - After a successful Save the page goes to `/roles/{id}`. A failure keeps the page in
    edit mode with the service's message.
- **`/roles/new`** shows the same fields and a note that the role is created in the active
  organization. Save sends `CreateRoleCommand` with `OrganizationId = null`.
- **Accepted consequence: "Edit" is shown, and Save is refused.** `GrantGuard` refuses a
  create or an update whose resulting grants exceed what the caller holds, and answers 403
  "A role cannot grant access the caller does not hold."
  - This also applies to a rename alone. `UpdateRoleCommand` always carries the full set of
    grants, so renaming a role that grants more than the caller holds is refused.
  - "Edit" is decided by `Role` / `Write` only. The page shows the 403 message and stays in
    edit mode. Hiding "Edit" would need the client to compare the role's grants with the
    caller's. `AuthState.Can` could do that, but that is a decision for another spec
    (*Open question 5*).
- **Accepted risk: two concurrent edits, and the last write wins.** Neither `Application`
  nor `Role` has a concurrency token. Only `User` carries a `Version`
  (`UserConfiguration`).
  - For an application, the second Save overwrites the name and settings of the first.
  - For a role it is wider. `UpdateRoleCommand` reconciles the whole grant set, so a Save
    from an edit page opened before another administrator's change silently restores the
    grants that change removed, or removes the ones it added.
  - Accepted on the user's decision (*Open question 7*). Every change is still recorded by
    `RoleAccessGrantedDomainEvent` and `RoleAccessRevokedDomainEvent`.

### Shared

- Both pages are built on `Components/EntityPage`, `EntityRoutes` and `EntityPageModel` as
  they stand, including:
  - the mode re-read on `NavigationManager.LocationChanged`;
  - the redirect without write: `/edit` to the detail page, `/new` to the list, replacing the
    history entry.
- **A 401 is handled as `UserDetail.UpdateAsync` handles it.** Every read and save on these
  pages goes through `IApplicationApi`, `IRoleApi` and `IOrganizationApi`, and none goes to a
  BFF route. A 401 on a read shows the "could not be loaded" message. A 401 on a save shows
  the service's message and stays in edit mode. Neither refreshes `AuthState`.
  `SessionTokenHandler` does nothing on a 401, so this is today's behaviour for every Refit
  call, not a choice of these pages.
- The `NavMenu` links stay highlighted on every sub-route through `NavLink`'s prefix match.
  Nothing changes there.

## Out of scope

- **The Organizations list page.** It keeps its reach-wide list and its current shape. It
  becomes an exception to *List pages follow the active organization*, decided in a spec of
  its own and then recorded in `docs/Architecture/`. Until then 05-BFF-Topology.md and
  11-Authentication-and-Authorization.md keep it as ⏳.
- **Deleting an application or a role from the UI.** `DeleteApplicationCommand` and
  `DeleteRoleCommand` exist, but no page calls them today. A confirmed "Delete" action on the
  detail pages is a later spec (*Open question 6*).
- **Moving an application or a role to another organization, and changing an application's
  type.** No command exists for either.
- **Assigning a role from its detail page, or listing who holds it.** The assignment
  contracts are on the user (`AssignRoleToUserCommand`), and a page for them is the ⏳
  membership-administration item in 11.
- **A warning about unsaved changes.** This is the same decision as in spec 010.
- **Client-side JSON validation of settings.** The domain validates and answers 400. The
  ⏳ FluentValidation item stays.
- **A Razor rendering test.** 08 records that there is no bUnit. The page rules live in plain
  C# and are tested there.

## Contracts

### Customer SDK

`Customer.Sdk/Applications/Queries/GetApplicationsQuery.cs`. The `OrganizationId` property
and its doc comment are removed. The summary becomes:

```csharp
/// <summary>
/// The Applications list page: the applications of the caller's active organization itself,
/// not of the organizations below it.
/// </summary>
[RequiresPermission(EntityType.Application, AccessType.Read)]
public class GetApplicationsQuery : IPaginatedQuery<ApplicationDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
```

`Customer.Sdk/Roles/Queries/GetRolesQuery.cs` changes the same way.

`Customer.Sdk/Applications/Commands/CreateApplicationCommand.cs`:

```csharp
/// <summary>
/// The organization the application is created in, or <c>null</c> for the caller's active
/// organization.
/// </summary>
public Guid? OrganizationId { get; set; }

Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
```

`Customer.Sdk/Roles/Commands/CreateRoleCommand.cs` changes the same way.

- **Breaking.**
  - Removing `OrganizationId` from the two list queries breaks any consumer that sets it.
    The only consumers in the repo, `Pages/Applications.razor` and `Pages/Roles.razor`, do not
    set it.
  - A `?organizationId=` still sent to `GET /api/applications` or `GET /api/roles` is
    ignored by binding, not refused.
  - Making the create commands nullable is wire-compatible: a body that names a `Guid` binds
    as before. It is source-breaking only for a consumer that reads the property as `Guid`.
- No route changes. `IApplicationApi` and `IRoleApi` keep their signatures. The BFF already
  proxies `/api/applications/*` and `/api/roles/*`.
- **Deployment order:** the Customer service must be deployed before, or together with, the
  BFF that hosts the new Web client. The Refit client serializes with
  `JsonSerializerDefaults.Web` (`BuildingBlocks.Sdk/HttpClient/HttpClientConfiguration.cs`),
  which writes `"organizationId": null`. An older service cannot bind a null to its `Guid`,
  so the create fails before it reaches the gate.

### Platform.Web

The names are proposed after spec 010's `Users/` types and may change at `/plan`. The
behaviour may not.

- **`Applications/ApplicationForm`** holds `TypeId`, `Name` and `Settings`.
  - `FromApplication(ApplicationDto)` copies the name and the settings.
  - `CanSave(EntityPageMode)`: a non-blank name, and on a create also a type.
  - `ToCreateCommand()` gives `OrganizationId = null`, the type, the trimmed name, and the
    trimmed settings or `null` when blank.
  - `ToUpdateCommand(Guid)` gives the id, the trimmed name, and the trimmed settings or
    `null` when blank. The domain stores a blank as `{}`.
- **`Applications/ApplicationMessages`**:
  - `ForRead(HttpStatusCode?)`: 403 and 404 give the same message, and anything else gives
    "could not be loaded";
  - `ForSave(string?)`: the service's message when there is one, otherwise "could not be
    saved".
- **`Roles/RoleForm`** holds `Name` and a level per entity type id (None, Read, Write).
  - `FromRole(RoleDto, IEnumerable<EntityTypeAccessDto>)` sets each catalog type to the
    role's level, or None when it has no grant.
  - `CanSave()`: a non-blank name.
  - `ToCreateCommand()` and `ToUpdateCommand(Guid)` give the trimmed name and a
    `RoleAccessInput` for every type not at None. The create gives `OrganizationId = null`.
- **`Roles/RoleMessages`**: `ForRead` and `ForSave`, as for applications.
- **`Pages/Applications.razor`** and **`Pages/Roles.razor`** keep `@page "/applications"` and
  `@page "/roles"`, and become list-only, in the shape of `Pages/Users.razor`.
- **`Pages/ApplicationDetail.razor`** and **`Pages/RoleDetail.razor`** are new. Each has the
  three routes `/<entities>/new`, `/<entities>/{Id:guid}` and `/<entities>/{Id:guid}/edit`,
  in the shape of `Pages/UserDetail.razor`.

## Domain

No aggregate, invariant, domain event or migration changes. `Application.Create`, `Rename`
and `ChangeSettings`, and `Role.Create`, `Rename`, `GrantAccess` and `RevokeAccess` are used
as they are. Existing data is untouched.

### Close-out: what moves into docs/Architecture

- **11-Authentication-and-Authorization.md**
  - In *Scoping what is read*, after the Users list paragraph: the Applications and Roles
    list pages follow the active organization (`Applications/Get`, `Roles/Get`), and their
    by-id reads are not list pages.
  - In *What is not here*, in the *Filtering by the active organization* bullet:
    - Applications and Roles move from "still filter by reach" to done;
    - their creates default to the active organization;
    - Organizations is the one list page left, its exception to be decided by its own spec.
- **10-Roles-and-Access.md**
  - In *API and SDK surface*: `GetRolesQuery` loses "(optional `organizationId`)" and lists
    the active organization's roles.
  - The paragraph on the Blazor `Roles` page is replaced with the list page and `RoleDetail`,
    and the accepted Edit-then-403 consequence.
  - Under *Role business rules*: concurrent updates are last-write-wins, and an update
    reconciles the whole grant set, so a stale Save overwrites another administrator's
    grant change. This is the accepted risk from *Outcome*.
- **05-BFF-Topology.md**
  - In *Entity pages*, add Applications and Roles after Users: their pages and their
    `Form`/`Messages` types.
  - In *Current state*, the ⏳ line names only the Organizations page, and a ✅ line records
    Applications and Roles.
- **08-Testing-Strategy.md**: the `Kmg.Lumini.Platform.Web.UnitTests` entry also covers
  `ApplicationForm`, `ApplicationMessages`, `RoleForm` and `RoleMessages`.

## Acceptance

```
Kmg.Lumini.Customer.Application.UnitTests
  Applications/GetTests
  - Handle_WithApplicationsOfTheActiveOrganization_ReturnsOnlyThem
    (replaces Handle_WhenOrganizationFilterSet_ReturnsOnlyThatOrganizationsApplications)
  - Handle_WithApplicationsInADescendantOfTheActiveOrganization_LeavesThemOut
  - Handle_WithApplicationsElsewhere_CountsOnlyTheActiveOrganizations
  - Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage
  - Handle_OrdersByNameAndResolvesTypeName (kept)
  - Handle_AppliesSkipAndTake (kept)
  Roles/GetTests
  - Handle_WithRolesOfTheActiveOrganization_ReturnsOnlyThem
    (replaces Handle_WhenOrganizationFilterSet_ReturnsOnlyThatOrganizationsRoles)
  - Handle_WithRolesInADescendantOfTheActiveOrganization_LeavesThemOut
  - Handle_WithRolesElsewhere_CountsOnlyTheActiveOrganizations
  - Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage
  - Handle_OrdersByName (kept; its fixture puts Auditor in OrgB, so the fixture's roles
    move into the active organization OrgA, or the test would see only Admin)
  - Handle_IncludesEachRolesGrants_WithResolvedEntityTypeNames (kept)
  Authorization/ReadScopingTests
  - GetApplicationById_InADescendantOfTheActiveOrganization_ReturnsIt
  - GetRoleById_InADescendantOfTheActiveOrganization_ReturnsIt
  - GetApplications_WithAMembershipInAChild_ExcludesApplicationsAbove (kept)
  - GetRoles_WithAMembershipInAChild_ExcludesAncestorOrganizationsRoles (kept)
  - GetApplicationById_OutsideTheMembershipSubtree_ReturnsNotFound (kept)
  - GetRoleById_OutsideTheMembershipSubtree_ReturnsNotFound (kept)
  Applications/CreateTests
  - Handle_WithNoOrganization_CreatesTheApplicationInTheActiveOrganization
  - Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing
  - Handle_CreatesApplicationInOrganizationAndReturnsId (kept: a named organization)
  (The three existing CreateTests - the one above, Handle_WithUnknownType_ThrowsAndStagesNothing
  and Handle_WhenOrganizationNotFound_ThrowsAndStagesNothing - keep their names and
  assertions, but construct Create with the new ICallerScope argument.)
  Roles/CreateTests
  - Handle_WithNoOrganization_CreatesTheRoleInTheActiveOrganization
  - Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing
  - Handle_CreatesRoleInOrganizationWithAccesses_AndReturnsId (kept: a named organization)
  (No new gate test: RequestAuthorizer's IOrganizationScopedRequest arm does not change.
  Authorization_WhenACreateNamesNoOrganization_IsGatedOnTheActiveOrganization and
  Authorization_WhenACreateNamesNoOrganizationAndTheCallerHoldsOnlyRead_Denies already
  cover a null organization. ContractDeclarationTests covers the changed contracts with no
  new name.)

Kmg.Lumini.Platform.Web.UnitTests
  Applications/ApplicationFormTests
  - FromApplication_Always_CopiesNameAndSettings
  - ToCreateCommand_Always_NamesNoOrganization
  - ToCreateCommand_Always_TrimsTheNameAndSettings
  - ToCreateCommand_WithBlankSettings_SendsNull
  - ToUpdateCommand_Always_TrimsTheNameAndSettings
  - ToUpdateCommand_WithBlankSettings_SendsNull
  - CanSave_InEdit_RequiresOnlyAName
  - CanSave_InCreate_RequiresANameAndAType
  Applications/ApplicationMessagesTests
  - ForRead_ForbiddenOrNotFound_DoesNotSayWhich
  - ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded
  - ForSave_WithAServiceMessage_ShowsIt
  - ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved
  Roles/RoleFormTests
  - FromRole_Always_CopiesTheNameAndEachGrantsLevel
  - FromRole_ForACatalogTypeWithNoGrant_IsNone
  - ToCreateCommand_Always_NamesNoOrganization
  - ToCreateCommand_Always_TrimsTheName
  - ToCreateCommand_LeavesOutTypesSetToNone
  - ToUpdateCommand_LeavesOutTypesSetToNone
  - CanSave_Always_RequiresAName
  Roles/RoleMessagesTests
  - ForRead_ForbiddenOrNotFound_DoesNotSayWhich
  - ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded
  - ForSave_WithAServiceMessage_ShowsIt
  - ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved
  (The routes, modes and redirects are EntityRoutesTests and EntityPageModelTests, unchanged:
  they take the list path as a parameter.)
```

Not covered by a unit test, and checked by hand in a browser before merge, as 08 records for
Razor. For both entities:

- the list shows only the active organization's entities, and switching organization changes
  it;
- a row click opens the detail page;
- the mode switches both ways between the detail page and `/edit`;
- Cancel discards;
- Save re-reads the detail page;
- a create lands on the new entity's detail page, in the active organization;
- a failed Save, such as invalid settings JSON or a role granting more than the caller holds,
  keeps what was typed and stays in edit mode;
- "New ..." and "Edit" are absent without `Write`, and `/edit` and `/new` redirect.

Run during tasks 7 and 8 against the local Aspire host, as the seeded administrator:
- **Passed, for both entities:**
  - the list shows only the active organization's entities: Amsterdam listed none until one
    was created there, and Platform listed only its own;
  - switching to Platform changed the Applications list;
  - a row click and the name link open the detail page;
  - the mode switches both ways, including through the browser's Back;
  - Cancel discards, and the next Edit starts from what is stored;
  - Save re-reads the detail page, and a role's type set back to None is revoked;
  - a create lands on the new entity's detail page, in the active organization;
  - a failed Save keeps what was typed and stays in edit mode, showing the domain's
    message: invalid settings JSON for an application, a name over 200 characters for a
    role.
  - An application of Amsterdam opens on its detail page while Platform is active, because a
    detail page is not a list page. An unknown id reads "does not exist, or is not yours to
    see".
- **Not run in a browser:**
  - absent controls and the redirects for a caller without `Write`: no such account was at
    hand;
  - a role save refused by `GrantGuard` (403): the administrator holds `Write` on every type,
    so nothing they grant exceeds it.

  Both rest on unit-tested rules (`AuthState.Can`, `EntityPageModel.RedirectWithoutWrite`,
  `GrantGuard`) and are left for the PR reviewer.
- **Not a defect: a first click that seemed lost.** During these checks a click sent right
  after a full page load sometimes did nothing. Focus stayed on the `h1`, where
  `FocusOnNavigate` correctly puts it. Instrumenting the page showed the cause: such a click
  never reached the page, and no `pointerdown` or `mousedown` was dispatched. Once a
  screenshot had been taken, the very first click arrived and focused its target. So this is
  an artifact of the browser automation, not of the application, and nothing was changed for
  it.

## Plan

The work has three slices. Each slice builds and passes its tests on its own.

1. **Customer service (tasks 1-4).** Each task changes one SDK contract together with its
   handler, because the handler cannot compile against the contract without the other.
   - Tasks 1 and 2 narrow the two lists to the active organization.
   - Tasks 3 and 4 let the two creates name no organization.

   The old Web pages keep working throughout:
   - they never set the removed `OrganizationId` on the list queries;
   - their `Guid` assigns to the new `Guid?` on the create commands.

   From task 2 on, the old pages show only the active organization's entities, which is the
   intended end state for the lists.
2. **Web client building blocks (tasks 5-6).** These are the plain C# form and message
   types with their tests. Nothing uses them yet.
3. **The switch (tasks 7-8).** One entity per task: the list is slimmed down and its detail
   page is added. The browser checks under *Acceptance* for that entity are done before the
   task is ticked.

Task 9 is the close-out, which `/implement` does.

**Flags**

- **Migration:** none.
- **Published SDK contract, breaking:**
  - tasks 1 and 2 remove `OrganizationId` from `GetApplicationsQuery` and `GetRolesQuery`;
  - tasks 3 and 4 make `OrganizationId` nullable on `CreateApplicationCommand` and
    `CreateRoleCommand`. This is wire-compatible, and source-breaking only for a reader of
    the property.
- **Deployment order:**
  - tasks 7 and 8 send `OrganizationId = null`, so the Customer service with tasks 3 and 4
    must be deployed before, or together with, the BFF that hosts them;
  - inside one Aspire run, or one release of both, there is no constraint.
- **Authorization:** no gate change. Tasks 1 and 2 narrow what two scoped queries return.

## Tasks

- [x] 1. Customer: the Applications list follows the active organization
  - `GetApplicationsQuery` loses `OrganizationId`, and its summary names the list page.
  - `Applications/Get` filters on `ICallerScope.ActiveOrganizationAsync`, and with no active
    organization returns an empty page.
  - **Published SDK contract, breaking.**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`):
    - in `Applications/GetTests`:
      - `Handle_WithApplicationsOfTheActiveOrganization_ReturnsOnlyThem`, which replaces
        `Handle_WhenOrganizationFilterSet_ReturnsOnlyThatOrganizationsApplications`
      - `Handle_WithApplicationsInADescendantOfTheActiveOrganization_LeavesThemOut`
      - `Handle_WithApplicationsElsewhere_CountsOnlyTheActiveOrganizations`
      - `Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage`
      - kept and still green: `Handle_OrdersByNameAndResolvesTypeName`,
        `Handle_AppliesSkipAndTake`
    - in `Authorization/ReadScopingTests`:
      - `GetApplicationById_InADescendantOfTheActiveOrganization_ReturnsIt`
      - kept and still green: `GetApplications_WithAMembershipInAChild_ExcludesApplicationsAbove`,
        `GetApplicationById_OutsideTheMembershipSubtree_ReturnsNotFound`
- [x] 2. Customer: the Roles list follows the active organization
  - `GetRolesQuery` loses `OrganizationId`, and its summary names the list page.
  - `Roles/Get` filters on the active organization, and with none returns an empty page.
  - **Published SDK contract, breaking.**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`):
    - in `Roles/GetTests`:
      - `Handle_WithRolesOfTheActiveOrganization_ReturnsOnlyThem`, which replaces
        `Handle_WhenOrganizationFilterSet_ReturnsOnlyThatOrganizationsRoles`
      - `Handle_WithRolesInADescendantOfTheActiveOrganization_LeavesThemOut`
      - `Handle_WithRolesElsewhere_CountsOnlyTheActiveOrganizations`
      - `Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage`
      - kept: `Handle_OrdersByName`, with the fixture's roles moved into the active
        organization OrgA
      - kept and still green: `Handle_IncludesEachRolesGrants_WithResolvedEntityTypeNames`
    - in `Authorization/ReadScopingTests`:
      - `GetRoleById_InADescendantOfTheActiveOrganization_ReturnsIt`
      - kept and still green: `GetRoles_WithAMembershipInAChild_ExcludesAncestorOrganizationsRoles`,
        `GetRoleById_OutsideTheMembershipSubtree_ReturnsNotFound`
- [x] 3. Customer: an application created with no organization lands in the active one
  - `CreateApplicationCommand.OrganizationId` becomes `Guid?`, documented as in
    `CreateUserCommand`.
  - `Applications/Create` takes `ICallerScope` and resolves a null organization from
    `ActiveOrganizationAsync`. With none it throws `ForbiddenException`.
  - **Published SDK contract, breaking (source only).**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Applications/CreateTests`):
    - `Handle_WithNoOrganization_CreatesTheApplicationInTheActiveOrganization`
    - `Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing`
    - kept, constructed with the new `ICallerScope` argument:
      - `Handle_CreatesApplicationInOrganizationAndReturnsId`
      - `Handle_WithUnknownType_ThrowsAndStagesNothing`
      - `Handle_WhenOrganizationNotFound_ThrowsAndStagesNothing`
    - No gate test. The existing `Authorization_WhenACreateNamesNoOrganization_*` tests and
      `ContractDeclarationTests` cover it.
- [x] 4. Customer: a role created with no organization lands in the active one
  - `CreateRoleCommand.OrganizationId` becomes `Guid?`.
  - `Roles/Create`, which already takes `ICallerScope`, resolves a null organization from
    the active one. With none it throws `ForbiddenException`.
  - **Published SDK contract, breaking (source only).**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Roles/CreateTests`):
    - `Handle_WithNoOrganization_CreatesTheRoleInTheActiveOrganization`
    - `Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing`
    - kept and still green: `Handle_CreatesRoleInOrganizationWithAccesses_AndReturnsId`
- [x] 5. Web: add `ApplicationForm` and `ApplicationMessages`, the application page's field
  state and messages
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Applications/ApplicationFormTests`):
    - `FromApplication_Always_CopiesNameAndSettings`
    - `ToCreateCommand_Always_NamesNoOrganization`
    - `ToCreateCommand_Always_TrimsTheNameAndSettings`
    - `ToCreateCommand_WithBlankSettings_SendsNull`
    - `ToUpdateCommand_Always_TrimsTheNameAndSettings`
    - `ToUpdateCommand_WithBlankSettings_SendsNull`
    - `CanSave_InEdit_RequiresOnlyAName`
    - `CanSave_InCreate_RequiresANameAndAType`
  - Tests (`Applications/ApplicationMessagesTests`):
    - `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`
    - `ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded`
    - `ForSave_WithAServiceMessage_ShowsIt`
    - `ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved`
- [x] 6. Web: add `RoleForm` and `RoleMessages`, the role page's field state and messages
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Roles/RoleFormTests`):
    - `FromRole_Always_CopiesTheNameAndEachGrantsLevel`
    - `FromRole_ForACatalogTypeWithNoGrant_IsNone`
    - `ToCreateCommand_Always_NamesNoOrganization`
    - `ToCreateCommand_Always_TrimsTheName`
    - `ToCreateCommand_LeavesOutTypesSetToNone`
    - `ToUpdateCommand_LeavesOutTypesSetToNone`
    - `CanSave_Always_RequiresAName`
  - Tests (`Roles/RoleMessagesTests`):
    - `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`
    - `ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded`
    - `ForSave_WithAServiceMessage_ShowsIt`
    - `ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved`
- [x] 7. Web: move application create and edit onto `/applications/{id}`
  - `Pages/ApplicationDetail.razor` is new, with `/applications/new`,
    `/applications/{Id:guid}` and `/applications/{Id:guid}/edit`.
  - `Pages/Applications.razor` keeps a list of name and type, rows that open the detail
    page, and "New application".
  - **Deployment order:** after or with task 3's Customer service.
  - No unit tests: Razor (08). The browser checks under *Acceptance* are done and pass for
    applications before this task is ticked.
- [x] 8. Web: move role create and edit onto `/roles/{id}`
  - `Pages/RoleDetail.razor` is new, with `/roles/new`, `/roles/{Id:guid}` and
    `/roles/{Id:guid}/edit`.
  - `Pages/Roles.razor` keeps a list of name and grant badges, rows that open the detail
    page, and "New role".
  - **Deployment order:** after or with task 4's Customer service.
  - No unit tests: Razor (08). The browser checks under *Acceptance* are done and pass for
    roles before this task is ticked.
- [x] 9. Close-out (`/implement`)
  - Folds the *Close-out* list under *Domain* into 11, 10, 05 and 08.
  - Archives this spec with `Status: Implemented` and moves its `Lumini.slnx` entry to
    `/docs/Specs/archive/`.

## Open questions

1. **Remove `OrganizationId` from `GetApplicationsQuery` and `GetRolesQuery`, or keep it?**
   - Proposed: remove it. The list follows the active organization, and a parameter that
     names another organization would be a reach-wide list by another route, which the rule
     forbids for a list page. `GetUsersQuery` has no such parameter.
   - Against: it breaks the published SDK contract. And a future form field, for example "pick
     an application" on a membership page, may want a reach-wide lookup. `CLAUDE.md` exempts
     a lookup for a form field from the rule, but that would then be a contract of its own.
   *Answered:* remove it, as proposed. A lookup for a form field, when one is needed, is a
   contract of its own.
2. **Does the create form have an organization field?** `CLAUDE.md` says "A form pre-selects
   the active organization", which assumes a field.
   - Proposed: no field, as on `/users/new`. The entity is created in the active organization,
     and to create one elsewhere the caller switches first. A field would also let the caller
     create something that the list they return to does not show.
   - Alternative: an organization picker over reach, pre-selected to the active organization.
     That needs a reach source for a field. The switcher's tree exists, but no form uses it
     yet.
   *Answered:* no field, as proposed. With no field there is nothing to pre-select; the
   default the rule asks for is applied by the server through `OrganizationId = null`.
3. **How the detail page shows the owning organization.** `ApplicationDto` and `RoleDto`
   carry only `OrganizationId`.
   - Proposed: read the name through `IOrganizationApi.GetByIdAsync`. When that read fails,
     show the id, as today's lists fall back to it. The read can fail because
     `GetOrganizationByIdQuery` needs `Organization` / `Read`, which a caller with only
     `Application` / `Read` may lack.
   - Alternatives: add `OrganizationName` to the DTOs, which is a contract change; or show
     nothing.
   *Answered:* read it through `IOrganizationApi.GetByIdAsync` and fall back to the id, as
   proposed.
   *Revised after implementation (user's decision):* show nothing. Neither detail page shows
   the organization, in view or in edit mode, so neither reads `IOrganizationApi`. The create
   page keeps its note that the entity is created in the active organization.
4. **What the Applications list shows.** Proposed: name and type. The truncated settings
   column moves to the detail page. The Roles list keeps its grant badges.
   *Answered:* as proposed.
5. **"Edit" on a role whose grants exceed the caller's.** The proposal accepts the 403 on
   Save (see *Outcome*). Should "Edit" instead be hidden when the role's grants are not
   covered by `AuthState`'s effective accesses? The client has both. A rule that duplicates
   `GrantGuard` in the client can drift, but it is only a convenience.
   *Answered:* accept the 403 on Save, as proposed in *Outcome*. "Edit" is decided by
   `Role` / `Write` only.
6. **Delete as a detail-page action.** Should `/applications/{id}` and `/roles/{id}` get a
   "Delete" action, confirmed in a `Dialog`, that goes to the list on success? The service
   answers 409 for an application with members, or a role somebody holds. Today no page
   deletes either. If yes, it adds `ForDelete` messages and their tests to *Acceptance*.
   *Answered:* not in this spec. The user agreed to the spec as drafted, which leaves Delete
   out (see *Out of scope*). It is a later spec that adds an action to the detail pages.
7. **Concurrent edits of an application or a role** (review). Neither aggregate has a
   concurrency token, and a role's Save overwrites its whole grant set.
   *Answered:* accept it as a risk. The last write wins and is recorded in *Outcome*. A
   `Version` on `Application` and `Role` would need a migration and a 409 path on both pages,
   and is a later spec if the risk is ever met in practice.
