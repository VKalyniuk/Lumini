# 012 - The Organizations list page is a lazy tree, and an organization gets its detail page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer, Platform.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/08-Testing-Strategy.md

Tier 2: the change alters two published Customer SDK contracts (`GetOrganizationsQuery`,
`CreateOrganizationCommand`), changes which rows a scoped query returns, and spans the
Customer service and Platform.Web.

## Problem

`Pages/Organizations.razor` is the last list page outside the `CLAUDE.md` rules. The
05-BFF-Topology.md *Current state* and 11-Authentication-and-Authorization.md (*What is not
here*) both list it as ⏳, waiting for a spec of its own that makes it an exception to *List
pages follow the active organization*.

- **The list is the whole reach, flat.**
  - `Organizations/Get` (`Customer.Application/Organizations/Get.cs`) returns every
    organization in `ICallerScope.ReachableOrganizationsAsync`, ordered by level and then by
    name, as `OrganizationDto(Id, Name, Level, ParentId)`.
  - The page asks for it with `GetOrganizationsQuery { Take = 200 }` and draws a flat table
    with Name, Level, Parent and Id columns. A caller standing in the root sees the whole tree
    as one list, and the 201st organization is not shown at all.
  - The active organization plays no part.
- **A create must name its parent.**
  - `CreateOrganizationCommand.ParentId` is a non-nullable `Guid`.
  - The page has an inline "New organization" form above the table, with a parent `<select>`
    pre-set to `organizations[0]`, not to the active organization.
  - The form is shown to every caller, whatever their grants.
  - `IOrganizationScopedRequest.TargetOrganizationId` is already `Guid?`, and
    `RequestAuthorizer` already resolves a null from `ActiveOrganizationAsync`. Only the
    contract and `Organizations/Create` do not use this.
- **An organization has no page.**
  - Nothing in Platform.Web shows or edits one organization. `GetOrganizationByIdQuery`,
    `UpdateOrganizationCommand` and `DeleteOrganizationCommand` exist, with endpoints and
    `IOrganizationApi` methods. Only `ApplicationDetail.razor` and `RoleDetail.razor` call
    `GetByIdAsync`, to read an owner's name.
  - Nothing can rename or delete an organization from the UI.
- **The tree pieces exist, but not as a table.**
  - `Components/TreeModel` and `ITreeSource` hold a lazily loaded tree's rules in plain C#:
    paging, expanding, collapsing, the keyboard.
  - `Components/TreeView` draws one as an ARIA `tree` of `<li>` rows with one template per
    item. It has no columns.
  - The only source, `Organizations/ReachableOrganizationTreeSource`, reads
    `GetReachableOrganizationChildrenQuery`. That query is `[NoPermissionRequired]`, because
    reach is navigation and not a grant, and its roots are the roots of reach, not the active
    organization's children.

## Outcome

### The rule this page follows, and its exception

An organization belongs to its parent. So, read with the list page rule, the organizations
that belong to the active organization are its direct children. The page follows that rule
for what it shows first. The exception is that a row can be expanded to show more levels
below it:

- **The first level** of the tree is the active organization's direct children. The active
  organization itself is not a row, and neither is anything above it.
- **Every row with children can be expanded**, on request, one level at a time, down to any
  depth within reach. That is the exception to "not its descendants": the descendants are
  shown only when a row is expanded, and only one level per request.
- **Every read stays inside reach.** The query refuses a parent outside reach, so expanding
  narrows the caller's scope and never widens it.

This exception is recorded in 11-Authentication-and-Authorization.md and 05-BFF-Topology.md at
close-out, as `CLAUDE.md` requires.

### The list query reads one level

- **`GetOrganizationsQuery`** gains an optional `ParentId` and returns `OrganizationNodeDto`
  (`Id`, `Name`, `Level`, `ParentId`, `HasChildren`) in place of `OrganizationDto`
  (*Open question 1*).
- **`Organizations/Get`**:
  - with no `ParentId`, returns the direct children of the caller's active organization. With
    no active organization it returns an empty page. The gate refuses such a caller first, so
    this is a guard, not a path, as in `Users/Get`;
  - with a `ParentId` within reach, returns that organization's direct children;
  - with a `ParentId` outside reach, or one that does not exist, throws `NotFoundException`.
    Both answer the same, as in `Users/GetReachableOrganizationChildren`;
  - orders by name, then by id, so pages neither overlap nor skip siblings that share a name;
  - fills `HasChildren` from the closure table (a depth-1 row below the organization), so a
    row knows whether it can expand before anything below it is loaded;
  - counts in `TotalCount` the same level it lists.
- **The gate does not change.** The query stays `[RequiresPermission(Organization, Read)]`
  with no target, so only the level is gated and the handler confines the rows.
  `IScopedRequest.TargetId` is not nullable, so a scoped arm does not fit an optional parent.
- **`Organizations/GetById` does not change.** A detail page is not a list page, so
  `/organizations/{id}` shows any organization in reach, the active one and those above it
  included. This is the same rule as `/applications/{id}`.

### A create defaults to the active organization

- **`CreateOrganizationCommand.ParentId`** becomes `Guid?`. `null` means the caller's active
  organization, and the XML doc says so in the words of `CreateApplicationCommand`.
- **`Organizations/Create`** gains an `ICallerScope` dependency. It resolves a null parent
  from `ActiveOrganizationAsync`, the same per-request scope the gate resolved it from. With
  no active organization it throws `ForbiddenException`, as `Applications/Create` does.
- A parent named explicitly is gated as today, by the `IOrganizationScopedRequest` arm of
  `RequestAuthorizer`.

### `/organizations`, a table tree

- **The page shows a treegrid.** It is a `<table role="treegrid">` with one column, Name, for
  now. It is a table because more columns are coming.
  - The subtitle names the active organization (`AuthState.ActiveOrganizationName`), as
    `/applications` does.
  - With no children it says the active organization has no organizations under it.
  - When the first level fails to load, it shows `OrganizationMessages.ForList`: 403 says the
    caller may not see organizations, anything else that they could not be loaded.
  - Opening the page loads the first level only. Nothing is expanded.
  - **Opening the page does not move focus.** It stays where `FocusOnNavigate` puts it, on the
    `h1`. The first row carries `tabindex="0"`, so Tab enters the tree there. The browser's
    focus follows the model's cursor only while focus is already inside the tree.
- **A row's click opens `/organizations/{id}`**, as on every other list page. The name is also
  a link to it.
- **A separate expander expands a row.** It is a chevron button at the start of the Name cell,
  indented by depth, and it is drawn only on a row with children.
  - Its click expands or collapses the row and does not open the detail page: it stops the
    row's click.
  - The first expand loads that row's first page of children. Collapsing keeps what has been
    loaded, and expanding again shows it without asking again.
  - While the children load, the row says "Loading...". If they fail to load, the row says
    "Could not load." and stays collapsed, and the next click retries.
  - As in `TreeView`, the chevron is `aria-hidden` with `tabindex="-1"`. The row carries
    `aria-expanded`, and the keyboard expands through the arrows.
- **Children page with "Show more"**, the same as in the switcher: a level with more children
  than one page gets a "Show more" row after its last loaded child. The first level gets one
  after the last root.
- **The keyboard is the treegrid's row mode**, through `TreeModel.HandleKeyAsync`:
  - Up and Down move between rows; Home and End go to the first and the last row;
  - Right expands a row, or moves into its first child;
  - Left collapses a row, or moves to its parent;
  - Enter opens the focused row's detail page.

  The browser does not scroll on these keys, through `navigation-keys.js` as for `TreeView`.
  Moving between cells is not needed while there is one column (*Out of scope*).
- **"New organization"** stands above the tree for a caller with `Organization` / `Write`. It
  opens `/organizations/new`. The inline form is removed.
- **Switching organization** reloads the page, as it does today (spec 007), so the tree is
  read again from the new active organization.

### `/organizations/{id}`, `/organizations/{id}/edit`, `/organizations/new`

The pages are built on `Components/EntityPage`, `EntityRoutes` and `EntityPageModel` as they
stand, as in spec 011. That includes the mode re-read on `LocationChanged` and the redirect
without write.

- **`/organizations/{id}`** reads `IOrganizationApi.GetByIdAsync` and shows:
  - the name;
  - the parent organization, read only and never editable. Its name is read through
    `IOrganizationApi.GetByIdAsync` and shown as a link to its detail page. When that read
    fails, or there is no parent (the platform root), it shows "-", not the id
    (*Open question 3*);
  - nothing else: no level and no id (*Open question 4*).

  A 404 or 403 on the read says the organization does not exist or is not the caller's to
  see. It does not say which.
- **For a caller with `Organization` / `Write`, the detail page offers:**
  - "Edit";
  - in the `Actions` slot, shown in view mode only:
    - **"New child"**, which opens `/organizations/new?parent={id}`;
    - **"Delete"**, confirmed in a `Dialog` that names the organization. On success it goes
      to `/organizations`. On a refusal the dialog stays open and shows the service's message,
      for example: "An organization with child organizations cannot be deleted.", "... with
      applications ...", "... with members ...", "The root organization cannot be deleted."
      "Delete" is shown on the platform root too, and the dialog shows the refusal
      (*Open question 7*).
    - **Deleting the active organization reloads the app.** When the deleted organization is
      `AuthState.ActiveOrganizationId`, the page goes to `/organizations` with a full reload,
      as a switch does, so `AuthState` and the tree are read again from where the service
      now stands the session. Otherwise it goes there without a reload. The rule is
      `OrganizationNavigation.AfterDelete` (*Open question 5*).
- **`/organizations/{id}/edit`** shows the name as an input, and the parent read only.
  - Save sends `UpdateOrganizationCommand` through `IOrganizationApi.UpdateAsync`, then goes to
    `/organizations/{id}`, which reads it again.
  - A failure stays in edit mode, keeps what was typed and shows the service's message. For a
    400 that is the domain's: an empty name, or one longer than `Organization.NameMaxLength`.
- **`/organizations/new`** shows the name and, read only, the parent it will be created under:
  - **Without `?parent`**, the parent is the active organization, named from
    `AuthState.ActiveOrganizationName`. Save sends `CreateOrganizationCommand` with
    `ParentId = null`.
  - **With `?parent={id}`**, the parent is that organization, named from
    `IOrganizationApi.GetByIdAsync`. Save sends `ParentId = {id}`. If the parent cannot be
    read, the page shows the read failure (`ForRead`) and no form. A value that is not a
    `Guid` reads the same as a parent that cannot be read; it does not throw.
  - Save goes to the new organization's detail page. Cancel goes to `/organizations`, as the
    rule says for every create, also when it was opened from "New child".
  - The parameter is bound with `[SupplyParameterFromQuery(Name = "parent")]` as a `string?`,
    not a `Guid?`, because Blazor throws on a value it cannot parse. `OrganizationForm`
    parses it.
    `EntityRoutes.ModeOf` already ignores the query string, so `/organizations/new?parent=...`
    is the create mode.
- **Accepted risk: two concurrent edits, and the last write wins.** `Organization` has no
  concurrency token. A rename saved from a stale edit page overwrites a rename made in
  between, as for applications in spec 011. `OrganizationRenamedDomainEvent` records both
  (*Open question 6*).
- **A 401** on these pages is handled as on the application pages. A read shows the "could not
  be loaded" message, and a save or a delete shows the service's message. Neither refreshes
  `AuthState`.

## Out of scope

- **Moving an organization to another parent.** No command exists. The parent is shown, never
  edited.
- **More columns in the tree,** and moving between cells with the arrow keys. The treegrid is
  built so a column can be added. Which columns come is a later spec, and so is cell
  navigation once a second cell holds something to act on.
- **Search in the list page.** The switcher has a server-side search. The list page does not
  get one here.
- **Revealing a path in the list,** for example opening the tree at the organization a detail
  page came from. `TreeModel.OpenAsync(revealKey)` can do it, but the list opens with nothing
  expanded.
- **Changing the switcher.** `OrganizationSwitcher`, `TreeView`,
  `ReachableOrganizationTreeSource` and the `GetReachableOrganization*` queries stay as they
  are.
- **A warning about unsaved changes,** as in specs 010 and 011.
- **A Razor rendering test.** 08 records that there is no bUnit. The rules live in plain C#
  and are tested there.

## Contracts

### Customer SDK

`Customer.Sdk/Organizations/Queries/GetOrganizationsQuery.cs`:

```csharp
/// <summary>
/// The Organizations list page, one level at a time: with no <see cref="ParentId"/>, the direct
/// children of the caller's active organization; with one, that organization's direct
/// children. Ordered by name, then id.
/// </summary>
/// <remarks>
/// A parent outside the caller's reach, or one that does not exist, answers not-found.
/// </remarks>
[RequiresPermission(EntityType.Organization, AccessType.Read)]
public class GetOrganizationsQuery : IPaginatedQuery<OrganizationNodeDto>
{
    public Guid? ParentId { get; set; }

    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
```

`IOrganizationApi.GetListAsync` returns `Result<PaginatedList<OrganizationNodeDto>>`.
`OrganizationNodeDto` moves nowhere: it is already in `Customer.Sdk/Organizations/`.

`Customer.Sdk/Organizations/Commands/CreateOrganizationCommand.cs`:

```csharp
/// <summary>
/// The organization the new one is created under, or <c>null</c> for the caller's active
/// organization.
/// </summary>
public Guid? ParentId { get; set; }

Guid? IOrganizationScopedRequest.TargetOrganizationId => ParentId;
```

- **Breaking.**
  - `GetOrganizationsQuery` changes its item type, its order and which rows it returns. The
    only consumer in the repo is `Pages/Organizations.razor`, which this spec rewrites. Its
    tests are `Organizations/GetTests` and two `ReadScopingTests`, which change with it.
  - `CreateOrganizationCommand.ParentId` becoming nullable is wire-compatible: a body that
    names a `Guid` binds as before. It is source-breaking only for a reader of the property.
- No route changes. `GET /api/organizations?parentId=` is the same route with a new query
  parameter. The BFF already proxies `/api/organizations/*`.
- **Deployment order:** the Customer service must be deployed before, or together with, the
  BFF that hosts the new Web client.
  - An older service binds `parentId` to nothing and returns the flat reach-wide list as
    `OrganizationDto`, which has no `HasChildren`, so no row could be expanded.
  - It also cannot bind a null `parentId` in a create body, so the create fails before it
    reaches the gate, as in spec 011.

### Platform.Web

The names follow spec 011's types and may change at `/plan`. The behaviour may not.

- **`Components/TreeGrid`** (Razor, new) draws a `TreeModel<TItem>` as a
  `<table role="treegrid">`.
  - Its parameters are `Model`, `Label`, a `Columns` fragment for the header cells, a
    `RowTemplate` (`RenderFragment<TreeNode<TItem>>`) for a row's cells after the first,
    `FirstCellTemplate` (`RenderFragment<TItem>`) for the first cell's content, and
    `OnChoose`.
  - The first cell carries the depth indent, the expander, the loading and failure text, and
    the content. Each row is a `<tr role="row">` with `aria-level`, `aria-expanded` (on a row
    with children) and a roving `tabindex`.
  - Like `TreeView`, it holds no rules. Keys go to `TreeModel.HandleKeyAsync`. Unlike
    `TreeView`, browser focus follows `TreeModel.Focused` only while focus is inside the
    table (tracked by `focusin`/`focusout`), because a list page must not take focus from
    `FocusOnNavigate`.
- **`Organizations/OrganizationTreeSource`** (new) is an `ITreeSource<OrganizationNodeDto>`
  over `IOrganizationApi.GetListAsync`.
  - `ChildrenAsync(null, ...)` asks with `ParentId = null`, and `ChildrenAsync(node, ...)`
    asks with `ParentId = node.Id`. It passes `Skip`, and `HasMore` is
    `Skip + Items.Count < TotalCount`. It ignores `include`: the list never reveals a path.
  - `PathAsync` returns an empty path. `OpenAsync(null)` never asks for one.
  - A refusal throws, as `ReachableOrganizationTreeSource` does, so a failed level reads as a
    failure and not as an empty level.
- **`Organizations/OrganizationForm`** holds `Name` and `ParentId` (`Guid?`).
  - `FromOrganization(OrganizationDto)` copies the name.
  - `ForNewChild(string? parent)` starts a create from the `?parent` value: no value means
    under the active organization (`ParentId = null`), a `Guid` means under it, and anything
    else is unreadable (`HasUnreadableParent`), which the page shows as a failed read.
  - `CanSave()`: a non-blank name.
  - `ToCreateCommand()` gives `ParentId` as held and the trimmed name.
  - `ToUpdateCommand(Guid id)` gives the id and the trimmed name.
- **`Organizations/OrganizationNavigation`** has `AfterDelete(Guid deletedId,
  Guid? activeOrganizationId)`, which gives the list path and whether to force a reload: only
  when the deleted organization is the active one.
- **`Organizations/OrganizationMessages`** has `ForList(HttpStatusCode?)`, `ForRead(HttpStatusCode?)` and
  `ForSave(string?)`, as for applications, and `ForDelete(string?)`: the service's message
  when there is one, otherwise "could not be deleted".
- **`Pages/Organizations.razor`** keeps `@page "/organizations"` and becomes the tree.
- **`Pages/OrganizationDetail.razor`** (new) has `/organizations/new`,
  `/organizations/{Id:guid}` and `/organizations/{Id:guid}/edit`, in the shape of
  `Pages/ApplicationDetail.razor`.

## Domain

No aggregate, invariant, domain event or migration changes. `Organization.CreateChild`,
`Rename` and `MarkDeleted` and the rules in `Organizations/Delete` are used as they are.
Existing data is untouched.

### Close-out: what moves into docs/Architecture

- **11-Authentication-and-Authorization.md**
  - In *Scoping what is read*, after the Applications and Roles paragraph: the Organizations
    list page lists the active organization's direct children, and on request the children of
    a reached organization, one level at a time. This is the recorded exception to the list
    page rule, with the reasoning from *Outcome*. `Organizations/GetById` is not a list page.
  - In *What is not here*, the *Filtering by the active organization* bullet:
    - the Organizations list page moves from "still filters by reach" to its recorded
      exception;
    - `CreateOrganizationCommand` joins the creates that default to the active organization.

    The bullet then has nothing left to wait for, and is removed or turned into a ✅ in the
    same document's style.
- **05-BFF-Topology.md**
  - In *Entity pages*, add Organizations after Roles: the tree list, `OrganizationDetail`, the
    "New child" and "Delete" actions, `OrganizationForm` and `OrganizationMessages`.
  - Add `Components/TreeGrid` and `Organizations/OrganizationTreeSource` next to the switcher's
    generic pieces, and `TreeGrid` to the `navigation-keys.js` row of *Our own script*.
  - In *Current state*, the ⏳ Organizations line becomes a ✅ line.
- **08-Testing-Strategy.md**: the `Kmg.Lumini.Platform.Web.UnitTests` entry also covers
  `OrganizationTreeSource`, `OrganizationForm`, `OrganizationNavigation` and
  `OrganizationMessages`.

## Acceptance

```
Kmg.Lumini.Customer.Application.UnitTests
  Organizations/GetTests
  - Handle_WithNoParent_ReturnsTheActiveOrganizationsDirectChildren
  - Handle_WithNoParent_LeavesOutTheActiveOrganizationAndDeeperDescendants
  - Handle_WithNoParentAndNoActiveOrganization_ReturnsAnEmptyPage
  - Handle_WithAParentInReach_ReturnsItsDirectChildren
  - Handle_WithAParentOutsideReach_ThrowsNotFound
  - Handle_WithAnUnknownParent_ThrowsNotFound
  - Handle_OrdersByNameThenId
  - Handle_MarksWhetherEachChildHasChildren
  - Handle_CarriesTheLevelAndTheParentIntoEachNode
  - Handle_CountsOnlyTheListedLevel
  - Handle_AppliesSkipAndTake (kept)
  (Handle_OrdersByLevelThenName, Handle_ResolvesDirectParentFromTheClosureTable and
  Handle_CarriesLevelIntoTheDto are replaced by the tests above.)
  Authorization/ReadScopingTests
  - GetOrganizations_WithAMembershipInAChild_RefusesAParentAboveIt
    (replaces GetOrganizations_WithAMembershipInAChild_ReturnsOnlyItsSubtree)
  - GetOrganizations_WhenCallerIsInTheRootOrganization_ListsTheRootsChildren
    (replaces GetOrganizations_WhenCallerIsInTheRootOrganization_ReturnsEveryOrganization)
  - GetOrganizationById_ForAnAncestorOfTheActiveOrganizationInReach_ReturnsIt
  - GetOrganizationById_OutsideTheMembershipSubtree_ReturnsNotFound (kept)
  Organizations/CreateTests
  - Handle_WithNoParent_CreatesTheOrganizationUnderTheActiveOrganization
  - Handle_WithNoParentAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing
  - Handle_CreatesChildUnderTheParentAndReturnsItsId (kept: a named parent)
  (The three existing CreateTests keep their names and assertions and construct Create with
  the new ICallerScope argument. No new gate test: RequestAuthorizer's
  IOrganizationScopedRequest arm does not change, and
  Authorization_WhenACreateNamesNoOrganization_IsGatedOnTheActiveOrganization and
  Authorization_WhenACreateNamesNoOrganizationAndTheCallerHoldsOnlyRead_Denies already cover a
  null target. ContractDeclarationTests covers the changed contracts with no new name.
  DeleteTests, UpdateTests and GetByIdTests do not change.)

Kmg.Lumini.Platform.Web.UnitTests
  Organizations/OrganizationTreeSourceTests
  - OrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheActiveOrganizationsChildren
  - OrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip
  - OrganizationTreeSource_ChildrenAsync_WhenMoreFollow_SaysSo
  - OrganizationTreeSource_ChildrenAsync_OnTheLastPage_SaysNoMoreFollow
  - OrganizationTreeSource_ChildrenAsync_IgnoresTheIncludedNode
  - OrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws
  - OrganizationTreeSource_PathAsync_Always_IsEmpty
  Organizations/OrganizationFormTests
  - FromOrganization_Always_CopiesTheName
  - ForNewChild_WithNoValue_NamesNoParent
  - ForNewChild_WithAGuid_HoldsIt
  - ForNewChild_WithAValueThatIsNotAGuid_IsUnreadable
  - ToCreateCommand_WithNoParent_NamesNoParent
  - ToCreateCommand_WithAParent_NamesIt
  - ToCreateCommand_Always_TrimsTheName
  - ToUpdateCommand_Always_TrimsTheName
  - CanSave_Always_RequiresAName
  Organizations/OrganizationMessagesTests
  - ForList_Forbidden_SaysTheCallerMayNotSeeOrganizations
  - ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded
  - ForRead_ForbiddenOrNotFound_DoesNotSayWhich
  - ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded
  - ForSave_WithAServiceMessage_ShowsIt
  - ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved
  - ForDelete_WithAServiceMessage_ShowsIt
  - ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted
  Organizations/OrganizationNavigationTests
  - AfterDelete_OfTheActiveOrganization_GoesToTheListWithAReload
  - AfterDelete_OfAnotherOrganization_GoesToTheListWithoutAReload
  (Expanding, collapsing, "Show more", the retry after a failure and the keys are
  TreeModelTests and TreeModelKeyboardTests, unchanged: TreeGrid draws the same model
  TreeView does. The routes, modes and redirects are EntityRoutesTests and
  EntityPageModelTests, unchanged; EntityRoutes_ModeOf already drops the query string.)
```

Not covered by a unit test, and checked by hand in a browser before merge, as 08 records for
Razor:

- the tree's first level is the active organization's direct children, the active
  organization is not a row, and switching organization changes the first level;
- with no children, the empty message; after a full load, focus is on the `h1`, and Tab
  reaches the first row;
- a row click and the name link open the detail page;
- the chevron expands and collapses without opening the detail page, the first expand loads,
  and a second expand after a collapse does not ask again;
- "Show more" appears on a level with more children than one page, and loads the next page;
- the keys: Up, Down, Home, End, Right, Left, and Enter opening the detail page;
- the mode switches both ways between the detail page and `/edit`, Cancel discards, and Save
  re-reads the detail page;
- `/organizations/new` creates under the active organization, and "New child" creates under
  the organization it was pressed on. Both land on the new organization's detail page, and
  the parent is shown and not editable;
- the parent is a link to its detail page, and "-" for the platform root and for a parent
  outside reach; `/organizations/new?parent=` with an unknown id or a value that is not a
  `Guid` shows the read failure and no form;
- "Delete" removes a leaf and returns to the list, and a refusal (children, applications,
  members, the root) keeps the dialog open with the service's message;
- deleting the organization the session stands in reloads the app, and the switcher then
  names the organization the service fell back to;
- "New organization", "Edit", "New child" and "Delete" are absent without `Write`, and `/edit`
  and `/new` redirect.

Run during tasks 6 and 7 against the local Aspire host, as the seeded administrator:

- **Passed:**
  - the first level under Platform was Acme and Globex. After switching to a new leaf, it read
    "There are no organizations under ..." and the subtitle named the leaf;
  - after a full load, focus was on the `h1`. Tab went to "New organization" and then to the
    first row;
  - the chevron expanded Acme without leaving the page. Collapsing and expanding again showed
    the loaded children at once, Acme Netherlands still expanded;
  - the keys: Down, Right (expand, then into Amsterdam), Left (to the parent, then collapse),
    End, Home, and Enter opening Acme's detail page. The page did not scroll;
  - a click on a row away from the name opened Globex's detail page;
  - Edit and Cancel discarded the change, and Save renamed and re-read it. A name over 200
    characters stayed in edit mode with the domain's message;
  - "New child" on Acme created under Acme, and `/organizations/new` showed Platform as the
    parent. Both landed on the new detail page;
  - the parent was a link, and "-" on Platform. `?parent=garbage` and an unknown id showed
    "does not exist, or is not yours to see" and no form;
  - Delete refused Acme ("... with child organizations ...") and Platform ("The root ...")
    in the dialog, and deleting a leaf returned to the list;
  - deleting the organization the session stood in reloaded the app, and the switcher then
    named Platform.

  The organizations created for these checks were deleted again.
- **Not run in a browser:**
  - "Show more" in the tree: no level holds more than 50 children. The rule is
    `TreeModelTests`, and `TreeGrid` places the row with the same `MoreRowsAfter` as
    `TreeView`;
  - absent controls and the redirects for a caller without `Write`: no such account was at
    hand, as in spec 011. Both rest on `AuthState.Can` and
    `EntityPageModel.RedirectWithoutWrite`, and are left for the PR reviewer.
- **Not a defect:** as in spec 011, the first click after a full page load sometimes did
  nothing in the browser automation. A second click worked.

## Plan

The work has three slices. Each slice builds and passes its tests on its own.

1. **Customer service (tasks 1-2).** Each task changes one SDK contract together with its
   handler, because the handler cannot compile against the contract without the other.
   - Task 1 makes the list read one level. `Pages/Organizations.razor` binds
     `List<OrganizationDto>` and reads `Level`, so the same commit retypes it to
     `OrganizationNodeDto` and drops the Level column, or the Web project stops compiling.
     From then on the old page shows the active organization's direct children only, flat.
   - Task 2 lets a create name no parent. The old page's `Guid` still assigns to `Guid?`.
2. **Web client building blocks (tasks 3-5).** The tree source, the plain C# form, message
   and navigation types with their tests, and the `TreeGrid` component. Nothing uses them
   yet.
3. **The switch (tasks 6-7).** The detail page comes first, so that the list's "New
   organization" and row links never point at a page that does not exist. Then the list
   becomes the tree. The browser checks under *Acceptance* for each page are done before its
   task is ticked.

Task 8 is the close-out, which `/implement` does.

**Flags**

- **Migration:** none.
- **Published SDK contract, breaking:**
  - task 1 changes `GetOrganizationsQuery`'s item type, order and rows, and adds `ParentId`;
  - task 2 makes `CreateOrganizationCommand.ParentId` nullable. This is wire-compatible, and
    source-breaking only for a reader of the property.
- **Deployment order:**
  - tasks 6 and 7 send `ParentId = null` and expect `OrganizationNodeDto`, so the Customer
    service with tasks 1 and 2 must be deployed before, or together with, the BFF that hosts
    them;
  - inside one Aspire run, or one release of both, there is no constraint.
- **Authorization:** no gate change. Task 1 changes what a scoped query returns.

## Tasks

- [x] 1. Customer: the Organizations list reads one level below the active organization
  - `GetOrganizationsQuery` gains `ParentId` and returns `OrganizationNodeDto`;
    `IOrganizationApi.GetListAsync` follows.
  - `Organizations/Get` lists the active organization's direct children, or a reached
    parent's, by name then id, with `HasChildren`. A parent outside reach or unknown throws
    `NotFoundException`.
  - `Pages/Organizations.razor` is retyped to compile: `OrganizationNodeDto`, no Level column.
  - **Published SDK contract, breaking.**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`):
    - in `Organizations/GetTests`:
      - `Handle_WithNoParent_ReturnsTheActiveOrganizationsDirectChildren`
      - `Handle_WithNoParent_LeavesOutTheActiveOrganizationAndDeeperDescendants`
      - `Handle_WithNoParentAndNoActiveOrganization_ReturnsAnEmptyPage`
      - `Handle_WithAParentInReach_ReturnsItsDirectChildren`
      - `Handle_WithAParentOutsideReach_ThrowsNotFound`
      - `Handle_WithAnUnknownParent_ThrowsNotFound`
      - `Handle_OrdersByNameThenId`
      - `Handle_MarksWhetherEachChildHasChildren`
      - `Handle_CarriesTheLevelAndTheParentIntoEachNode`
      - `Handle_CountsOnlyTheListedLevel`
      - kept and still green: `Handle_AppliesSkipAndTake`
      - removed: `Handle_OrdersByLevelThenName`, `Handle_ResolvesDirectParentFromTheClosureTable`,
        `Handle_CarriesLevelIntoTheDto`
    - in `Authorization/ReadScopingTests`:
      - `GetOrganizations_WithAMembershipInAChild_RefusesAParentAboveIt`, which replaces
        `GetOrganizations_WithAMembershipInAChild_ReturnsOnlyItsSubtree`
      - `GetOrganizations_WhenCallerIsInTheRootOrganization_ListsTheRootsChildren`, which
        replaces `GetOrganizations_WhenCallerIsInTheRootOrganization_ReturnsEveryOrganization`
      - `GetOrganizationById_ForAnAncestorOfTheActiveOrganizationInReach_ReturnsIt`
      - kept and still green: `GetOrganizationById_OutsideTheMembershipSubtree_ReturnsNotFound`
- [x] 2. Customer: an organization created with no parent lands under the active one
  - `CreateOrganizationCommand.ParentId` becomes `Guid?`, documented as in
    `CreateApplicationCommand`.
  - `Organizations/Create` takes `ICallerScope` and resolves a null parent from
    `ActiveOrganizationAsync`. With none it throws `ForbiddenException`.
  - **Published SDK contract, breaking (source only).**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Organizations/CreateTests`):
    - `Handle_WithNoParent_CreatesTheOrganizationUnderTheActiveOrganization`
    - `Handle_WithNoParentAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing`
    - kept, constructed with the new `ICallerScope` argument:
      `Handle_CreatesChildUnderTheParentAndReturnsItsId`,
      `Handle_LooksUpTheParentByTheRequestedParentId`,
      `Handle_WhenParentDoesNotExist_ThrowsAndStagesNothing`
    - No gate test. The existing `Authorization_WhenACreateNamesNoOrganization_*` tests and
      `ContractDeclarationTests` cover it.
- [x] 3. Web: add `OrganizationTreeSource`, the list page's tree source
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Organizations/OrganizationTreeSourceTests`):
    - `OrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheActiveOrganizationsChildren`
    - `OrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip`
    - `OrganizationTreeSource_ChildrenAsync_WhenMoreFollow_SaysSo`
    - `OrganizationTreeSource_ChildrenAsync_OnTheLastPage_SaysNoMoreFollow`
    - `OrganizationTreeSource_ChildrenAsync_IgnoresTheIncludedNode`
    - `OrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws`
    - `OrganizationTreeSource_PathAsync_Always_IsEmpty`
- [x] 4. Web: add `OrganizationForm`, `OrganizationMessages` and `OrganizationNavigation`, the
  organization pages' fields, messages and where a delete goes
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`):
    - `Organizations/OrganizationFormTests`:
      - `FromOrganization_Always_CopiesTheName`
      - `ForNewChild_WithNoValue_NamesNoParent`
      - `ForNewChild_WithAGuid_HoldsIt`
      - `ForNewChild_WithAValueThatIsNotAGuid_IsUnreadable`
      - `ToCreateCommand_WithNoParent_NamesNoParent`
      - `ToCreateCommand_WithAParent_NamesIt`
      - `ToCreateCommand_Always_TrimsTheName`
      - `ToUpdateCommand_Always_TrimsTheName`
      - `CanSave_Always_RequiresAName`
    - `Organizations/OrganizationMessagesTests`:
      - `ForList_Forbidden_SaysTheCallerMayNotSeeOrganizations`
      - `ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded`
      - `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`
      - `ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded`
      - `ForSave_WithAServiceMessage_ShowsIt`
      - `ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved`
      - `ForDelete_WithAServiceMessage_ShowsIt`
      - `ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted`
    - `Organizations/OrganizationNavigationTests`:
      - `AfterDelete_OfTheActiveOrganization_GoesToTheListWithAReload`
      - `AfterDelete_OfAnotherOrganization_GoesToTheListWithoutAReload`
- [x] 5. Web: add `Components/TreeGrid`, a `TreeModel` drawn as an ARIA treegrid
  - Expander, depth indent, loading and failure text, "Show more" rows, keys through
    `TreeModel.HandleKeyAsync` and `navigation-keys.js`, and focus that follows the cursor
    only while it is inside the table.
  - No unit tests: Razor (08). Its rules are `TreeModelTests` and `TreeModelKeyboardTests`,
    unchanged. Checked in the browser with task 7.
- [x] 6. Web: an organization is shown, edited, created and deleted on `/organizations/{id}`
  - `Pages/OrganizationDetail.razor` is new, with `/organizations/new`,
    `/organizations/{Id:guid}` and `/organizations/{Id:guid}/edit`, the parent as a link or
    "-", `?parent` bound as a string, and the "New child" and "Delete" actions.
  - **Deployment order:** after or with tasks 1 and 2's Customer service.
  - No unit tests: Razor (08). The browser checks under *Acceptance* for the detail, edit,
    create and delete pages are done and pass before this task is ticked.
- [x] 7. Web: the Organizations list page is the tree
  - `Pages/Organizations.razor` draws `TreeGrid` over `OrganizationTreeSource`, with rows
    that open the detail page and "New organization". The inline form is removed.
  - **Deployment order:** after or with task 1's Customer service.
  - No unit tests: Razor (08). The browser checks under *Acceptance* for the list are done
    and pass before this task is ticked.
- [x] 8. Close-out (`/implement`)
  - Folds the *Close-out* list under *Domain* into 11, 05 and 08.
  - Archives this spec with `Status: Implemented` and moves its `Lumini.slnx` entry to
    `/docs/Specs/archive/`.

## Open questions

1. **Reshape `GetOrganizationsQuery`, or add a new query?**
   - Proposed: reshape it. It gains `ParentId` and returns `OrganizationNodeDto`. Its only
     consumer is the page this spec rewrites, and a reach-wide flat list is what the list page
     rule forbids, so nothing should keep it. The route and `IOrganizationApi.GetListAsync`
     stay.
   - Alternative: a new `GetOrganizationChildrenQuery` at `GET /api/organizations/children`,
     with `GetOrganizationsQuery` removed or kept. That costs a new route and a proxy line for
     no new caller.
   - Not proposed: reusing `GetReachableOrganizationChildrenQuery`. It is
     `[NoPermissionRequired]`, so the list page would show organizations to a caller without
     `Organization` / `Read`. Its roots are also the roots of reach, not the active
     organization's children.
   *Answered:* reshape `GetOrganizationsQuery`, as proposed.
2. **Where expanding may reach.** Proposed: any depth within reach. The query only refuses a
   parent outside reach. Expanding cannot go above the active organization, because the tree
   starts below it, so the organizations shown are always the active organization's
   descendants. Should the tree instead stop at some depth?
   *Answered:* any depth within reach, as proposed.
3. **How the parent is shown.** `OrganizationDto.ParentId` is the real parent, even when it is
   outside reach: the parent of the root of reach, or nothing for the platform root.
   - Proposed: read its name through `IOrganizationApi.GetByIdAsync` and show it as a link to
     its detail page. When the read fails, show "-", not the id. The caller holds
     `Organization` / `Read` to be on this page, so a failure means the parent is outside
     reach, and its id is not the caller's to see. For the platform root, show "-".
   - Alternative: the id as a fallback, as the application and role pages do for their owner.
     That fallback was for a caller without `Organization` / `Read`, which cannot happen here.
   *Answered:* the name as a link, and "-" when it cannot be read, as proposed.
4. **What the detail page shows.** Proposed: name and parent only. The old list showed Level
   and Id. Level is the depth in the tree, which the parent already says, and the id is in the
   address. Should either be shown?
   *Answered:* name and parent only, as proposed.
5. **Deleting the active organization.** Is it possible? The caller's membership must be
   elsewhere, because an organization with members cannot be deleted. Yet the session can
   stand in a descendant of the membership's organization, and that one can be a leaf with no
   applications.
   - After the delete, `CallerScope.ActiveOrganizationAsync` falls back to the membership's
     organization, because the claim is no longer within reach. But `AuthState` still names
     the deleted one.
   - Proposed: after deleting the organization that is `AuthState.ActiveOrganizationId`, go to
     `/organizations` with a full reload, as a switch does, so everything is read again.
     Otherwise go there without a reload. If accepted, this is a rule in plain C#, and it adds
     `OrganizationMessages` or a small helper and a test to *Acceptance*.
   - Alternative: hide "Delete" on the active organization's detail page.
   *Answered:* a full reload after deleting the active organization, as proposed. The rule
   is `OrganizationNavigation.AfterDelete`, with its tests in *Acceptance*.
6. **Concurrent renames.** `Organization` has no concurrency token. Proposed: accept the risk,
   last write wins, as for applications in spec 011. A rename is one field, and every rename
   is recorded by `OrganizationRenamedDomainEvent`. A `Version` would need a migration and a
   409 path, and is a later spec if the risk is ever met.
   *Answered:* accept it, as proposed.
7. **"Delete" on the platform root.** The service refuses it (409, "The root organization
   cannot be deleted."). Proposed: show "Delete" anyway and let the dialog show the refusal,
   as spec 011 does for an "Edit" that `GrantGuard` refuses. The root's detail page is opened
   only by a caller who can reach the root, and the client would otherwise need a rule of its
   own (`ParentId is null`). Should it be hidden instead?
   *Answered:* show it, and let the dialog show the refusal, as proposed.

### Review (spec-review, 2026-10-02)

- **Focus on load.** `TreeView` focuses the model's cursor after the first render, which on a
  list page would take focus from `FocusOnNavigate`. *Fixed:* `TreeGrid` follows the cursor
  only while focus is inside it, and the browser checks cover it.
- **An unparsable `?parent`.** A `Guid?` bound from the query throws in Blazor. *Fixed:* bound as
  a string and parsed by `OrganizationForm.ForNewChild`, with tests.
- **Uncovered rules.** The ignored `include`, a failed first level, the parent display and the
  unreadable parent had no test or check. *Fixed:* added to *Acceptance*.
- **The chevron's accessible name** was invented and contradicted `TreeView`. *Fixed:* it
  follows `TreeView`.
