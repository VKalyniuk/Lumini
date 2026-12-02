# 010 - An entity has a detail page, and is edited on it

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer, Platform.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/04-Api-Endpoints.md,
  docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/08-Testing-Strategy.md

Tier 2: the change adds a query to the published Customer SDK (`IUserApi`), consumes it in
Platform.Web, adds a rule to `CLAUDE.md` that every frontend entity page must follow, and
changes who may rename a user, which is authorization.

## Problem

Each Platform page does create and edit in its own way, and none of them has a place that
shows one entity.

- **The Users list page does everything.** `Platform.Web/Pages/Users.razor` (`@page "/users"`)
  has an inline "New user" form above the table, an "Edit user" `Dialog` and a
  "Set password" `Dialog`. Each row has "Edit" and "Set password" buttons. An entity cannot be
  opened or linked to, because it has no address of its own.
- **Nothing reads one user.** `IUserApi` (`Customer.Sdk/IUserApi.cs`) has `GetListAsync`,
  `CreateAsync` and `UpdateAsync`, but no by-id read. Roles and organizations have one
  (`GetRoleByIdQuery`, `GetOrganizationByIdQuery`). Users do not. The edit dialog works from
  the `UserDto` row the list already loaded.
- **Renaming a user is stricter than reading one.** The gate admits a `User` request through
  any one of the target's memberships within reach. `Users/Update`
  (`Customer.Application/Users/Update.cs`) also calls `MemberOrganization.EnsureVisibleAsync`
  for every membership the user holds and otherwise answers not-found.
  11-Authentication-and-Authorization.md records this as *An operation on the whole account
  needs every membership*. As a result, an administrator with `User` / `Write` who can open a
  user cannot always rename them.
- **The client does not know what the caller may do.** `AuthState.RefreshAsync`
  (`Platform.Web/Auth/AuthState.cs`) reads `CurrentUserDto.EffectiveAccesses`, but only to
  decide `NoAccess`. It does not keep the grants. Because of that, `Users.razor` shows
  "Edit", "Set password" and the create form to a caller who holds only `User` / `Read`.
  The server then refuses the request (403).
- **No rule says how an entity page is shaped.** `CLAUDE.md` says what a list page shows
  ("List pages follow the active organization") and what a create defaults to. It does not
  say where an entity is shown, created or edited.

## Outcome

### The rule

A new principle in `CLAUDE.md`, under *Architecture principles*, placed after "List pages
follow the active organization". This is the text, word for word:

> - **An entity is shown and edited on its own detail page.** Every entity type with a list
>   page in a frontend also has a detail page there. The list page only lists: a row opens
>   `/<entities>/{id}`, a "New" button above the list opens `/<entities>/new`, and the list
>   holds no create form and no edit controls. The detail page shows the entity read-only;
>   "Edit" opens `/<entities>/{id}/edit`, the same page in edit mode with Save and Cancel, and
>   `/<entities>/new` is that page in edit mode with an empty entity. Save returns to the
>   entity's detail page; Cancel discards without asking and returns to the detail page, or to
>   the list from a create. An action that is not editing a field - setting a password, for
>   one - is a button on the detail page outside edit mode, confirmed in a dialog. A control
>   for what the caller's grants do not allow is not shown, and an edit or new URL opened
>   without them goes to the detail page or the list; the server still decides, and hiding is
>   a convenience, not a check

The rule names no component. `CLAUDE.md` holds rules, and it applies to every frontend.
Platform.Web builds these pages on `Components/EntityPage`. That fact is a description of the
current code, so it goes into 05-BFF-Topology.md at close (see *Domain*, close-out).

Pages that do not yet follow the rule are listed in 05-BFF-Topology.md as ⏳ planned work
(*Open question 1*).

### Users, the first entity under it

- **`/users`** lists the active organization's members, as it does today (`Users/Get`, which is
  unchanged). Each row opens `/users/{id}`. A caller with `User` / `Write` sees a "New user"
  button above the table. The inline create form, the "Edit" and "Set password" row buttons,
  and both dialogs are gone from this page.
- **`/users/{id}`** shows first name, last name and email, read from the new
  `GetUserByIdQuery`. A caller with `User` / `Write` sees "Edit" and "Set password". A caller
  with `User` / `Read` only sees neither.
  - When the read answers 404 or 403, the page says the user does not exist or is not the
    caller's to see. It does not say which.
  - The page shows any user the gate admits: one with at least one membership, in any
    application, inside the caller's reach. That includes a member of a descendant of the
    active organization, and a member of another branch the caller reaches through another of
    their own memberships. This page is not a list page, so the active-organization filter
    does not apply.
- **`/users/{id}/edit`** shows first name and last name as inputs. The email is shown read-only
  with today's note that only its owner can change it. Save sends `UpdateUserCommand`
  through `IUserApi.UpdateAsync`, as the edit dialog does today, then goes to `/users/{id}`.
  On a failure the page stays in edit mode, keeps what was typed and shows the message.
- **A caller who passes the gate for `UpdateUserCommand` can rename the user.** That gate
  check is `User` / `Write` over at least one of the user's memberships.
  - `Users/Update` drops the every-membership check. An unknown user still answers
    not-found. This is the user's decision (*Open question 3*).
  - Renaming becomes as wide as reading. A caller who can open a user's detail page with
    `Write` can also save the edit.
  - **Accepted risk:** an administrator with `User` / `Write` over a small subtree, in one
    application, can rename a user who is a root administrator in another application. Every
    application then shows the new name. This is the exact case the every-membership rule in
    11-Authentication-and-Authorization.md was written against ("or rename somebody every
    other application shows by that name"). It is accepted deliberately, on the user's
    decision.
    - A name grants nothing. Renaming gives the caller no sign-in, no grant and no session.
    - `UserRenamedDomainEvent` still records every change.
    - The cost is confusion, not takeover. Takeover is the case the rule stays in force for,
      on password.
  - Setting a password does not change. `SetInitialPasswordCommand` still requires every
    membership, because a password set from one corner of the tree would let that caller sign
    in as somebody who holds more elsewhere.
- **`/users/new`** shows first name, last name (optional), email and a starting password,
  with today's note that the user is created in the active organization and must change the
  password at first sign-in. Save posts to `POST /auth/users`, exactly as today.
  - The route answers `201` with `{ id }` (`RegisterUser.Response`), and the page goes to
    `/users/{id}`.
  - Failures show today's per-status messages: 400 for the fields, 409 for an address already
    taken, 403, and 401, which also refreshes `AuthState`.
- **"Set password"** opens a `Dialog` on `/users/{id}`. The dialog has the explanatory text
  ("signed out everywhere, must choose a new password at their next sign-in") and the new
  password field. Confirming posts `POST /auth/users/{userId}/password` and refreshes
  `AuthState`, as today. Cancel closes the dialog and sends nothing.
  - **Accepted consequence:** the button is shown to every caller with `User` / `Write`, but
    `SetInitialPasswordCommand` still requires every membership of the user to be in reach.
    So for a user who also holds a membership outside the caller's reach, the button is shown
    and the request is refused with 404. The dialog then shows today's "You may not set this
    user's password."
  - The client cannot tell this case in advance without learning about memberships it cannot
    see, so it does not try (*Open question 5*).
- **A caller without `User` / `Write` who opens `/users/{id}/edit` is sent to the detail page
  `/users/{id}`.** The navigation replaces the history entry (*Open question 2*). On
  `/users/new` there is no entity to show, so such a caller is sent to `/users`.
- The `Users` link in `NavMenu` stays highlighted on every `/users/...` route. `NavLink`'s
  default prefix match already does this, so nothing needs to change.

### What the client knows about the caller

- `AuthState` keeps `CurrentUserDto.EffectiveAccesses` while `Status` is `Ready`, and clears
  them in every other status, as it does `ActiveOrganizationId`.
- `AuthState.Can(EntityType, AccessType)` answers whether a grant covers the access asked
  for. `Write` covers `Read`, following the ladder the SDK's `AccessType` documents.

## Out of scope

- **Organizations, Applications and Roles pages.** They keep their current shape and move
  under the rule in later specs, one per entity. Until then they are the recorded gap from
  *Open question 1*.
- **Sections on the user's detail page for memberships and roles.** The API exists
  (`GetMembershipsAsync`, `GetRolesAsync` and the role and membership commands). Each
  section is a later spec that adds to `/users/{id}`.
- **A warning about unsaved changes** when leaving edit mode. Decided: Cancel and navigating
  away discard the changes silently. A later spec can add the warning to `EntityPage`.
- **Deleting a user.** Nothing deletes a user today (spec 009, *Out of scope*). When something
  does, it is an action button under this rule.
- **An administrator changing someone else's email.** Unchanged from spec 009. The email stays
  read-only in edit mode.
- **Client-side validation beyond the required fields.** The ⏳ FluentValidation item in
  05-BFF-Topology.md stays where it is.
- **A test for the Razor rendering itself.** 08-Testing-Strategy.md records that no bUnit is in
  the toolchain. The rules live in plain C#, as `TreeModel` and `OrganizationSearch` do, and
  are tested there.

## Contracts

### Customer SDK

`Customer.Sdk/Users/Queries/GetUserByIdQuery.cs`. It is new and follows `GetRoleByIdQuery`:

```csharp
/// <summary>Fetches a single user by id, or null when the caller cannot see them.</summary>
[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetUserByIdQuery : IQuery<UserDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
```

- Response: the existing `UserDto(Id, FirstName, LastName, Email)`. No new DTO.
- `UserEndpoints.GetById = "/{id}"`. This is the same path as `UserEndpoints.Update` with a
  different verb, as in `RoleEndpoints`.
- `IUserApi.GetByIdAsync(Guid id, CancellationToken)` returns `Result<UserDto?>` and is
  attributed `[Get(UserEndpoints.GetById)]`.
- `Customer.Api/Endpoints/Users.cs` adds `group.MediateGet<GetUserByIdQuery>(UserEndpoints.GetById)`.
- Route: `GET /api/users/{id}`. A null answer becomes 404 through `ResponseDecorator`.
- The BFF already proxies `/api/users/*` (`customer-users`), so the BFF does not change.

Gating:

- `RequestAuthorizer` already handles a `User` / `IScopedRequest` by admitting the caller
  through any one of the target's memberships, in any application. An unknown user, or one
  with no membership, has no ancestry, and the gate answers 403.
- The handler also returns `null` unless at least one of the user's memberships lies in
  `ICallerScope.ReachableOrganizationsAsync`. That gives the same answer as the gate, and the
  handler stays correct without it, as `Roles/GetById` does.
- After this change the read and `Users/Update` admit the same callers (*Open question 3*).

`UpdateUserCommand` keeps its shape. Its `<remarks>` lose the sentence about every membership
having to lie within reach, because the behaviour behind it is gone. The same goes for the
`<remarks>` on the handler `Customer.Application/Users/Update.cs`. They keep the line about
two concurrent renames, where the last write wins. No published contract
breaks: the change widens who is admitted and removes no field.

### BFF routes

There are no new BFF routes. `POST /auth/users` and `POST /auth/users/{userId}/password` are
used as they are.

### Platform.Web

The routes and plain C# types below are where the rule's decisions live, so that they are
unit-testable. Their names are proposed and may change at `/plan`. The behaviour may not.

- **`Components/EntityPageMode`**: `View`, `Edit`, `Create`.
- **`Components/EntityRoutes`**: built from a list path (`"users"`).
  - `List`, `New`, `Detail(Guid)` and `Edit(Guid)` give `users`, `users/new`, `users/{id}`
    and `users/{id}/edit`.
  - `ModeOf(Guid? id, string relativePath)` gives `Create` for no id, `Edit` for a path ending
    in `/edit` and `View` otherwise. The path comes from
    `NavigationManager.ToBaseRelativePath`, which keeps `?...` and `#...`. `ModeOf` drops the
    query string and the fragment before looking at the last segment.
- **`Components/EntityPageModel`**: given the mode, the id and whether the caller can write,
  it answers:
  - whether "Edit" and the action buttons are shown. They are shown only in `View` with write.
  - where Save goes: `Detail(id)`, or `Detail(newId)` after a create.
  - where Cancel goes: `Detail(id)` from `Edit`, `List` from `Create`.
  - where a caller without write is sent: `Detail(id)` from `Edit`, `List` from `Create`, and
    nowhere from `View`.
- **`Components/EntityPage.razor`**: the shared scaffold, which knows nothing about users.
  It has:
  - a title and a back link to the list
  - a loading or error state
  - the fields as a `RenderFragment`, which the entity page renders read-only or as inputs
    depending on the mode
  - "Edit" in view mode
  - "Save" and "Cancel" in edit mode, with a busy state and an error message
  - an `Actions` `RenderFragment`, shown in view mode only

  It draws what `EntityPageModel` decides.
- **The mode is re-read on every navigation, on `NavigationManager.LocationChanged`.**
  Blazor reuses the same component instance between `/users/{id}` and `/users/{id}/edit`.
  `OnParametersSet` alone is not enough, and this was found in the browser during task 8:
  - When every parameter is of a primitive type and none changed, Blazor does not call
    `SetParametersAsync` at all.
  - Going from `/users/{id}` to `/users/{id}/edit`, or back through Cancel, changes only the
    URL. `Id` stays the same.
  - So the page subscribes to `LocationChanged` and re-reads its mode there.
  - `OnParametersSet` still covers a change of `Id`.
- **`Users/UserForm`**: the user page's field state.
  - `FromUser(UserDto)` copies the names. A null last name becomes empty.
  - `ToUpdateCommand(Guid)` and `ToCreateRequest()` trim the names and the email. A blank last
    name becomes `null`. The password is never trimmed.
  - `ToCreateRequest()` returns a Web-side record `Users/CreateUserRequest(FirstName, LastName,
    Email, Password)`. The BFF's own `AuthEndpoints.RegisterUserRequest` is internal to the BFF
    and is not shared. The JSON `POST /auth/users` receives is the same as today's anonymous
    object: `firstName`, `lastName`, `email`, `password`.
  - `CanSave(EntityPageMode)`: a first name for an edit, and a first name, an email and a
    password for a create.
- **`Users/UserMessages`**: the per-status messages that are in `Users.razor` today, moved
  unchanged. They cover create (400, 409, 403, 401, other), set password (400, 403/404, 401,
  other) and the new read (403/404 and other).
- **`Pages/Users.razor`** keeps `@page "/users"` and loses everything except the list and
  the "New user" button.
- **`Pages/UserDetail.razor`** is new. It has `@page "/users/new"`,
  `@page "/users/{Id:guid}"` and `@page "/users/{Id:guid}/edit"`. The `guid` constraint keeps
  `new` from matching `{Id}`.
- **`AuthState.Can(EntityType, AccessType)`** and the kept grants, as described in *Outcome*.

## Domain

No aggregate, invariant, domain event or migration changes. `User.Rename`, `LocalCredential`
and the registration unit of work are used as they are. The new query reads `IReadDb.Users`
and `IReadDb.UserMemberships`, which already exist. Existing data is untouched.

### Close-out: what moves into docs/Architecture

- **11-Authentication-and-Authorization.md**
  - In *An operation on the whole account needs every membership*:
    - remove `UpdateUserCommand` from the "today" list and keep `SetInitialPasswordCommand`;
    - remove the clause "or rename somebody every other application shows by that name";
    - record the accepted risk from *Outcome*.
  - In the name bullet (*A user's name is a first name and an optional last name*), replace
    "which is whole-account (see *The gate*)" with: renaming is admitted through any one
    membership in reach, like reading.
  - Name `GetUserByIdQuery` (`GET /api/users/{id}`) next to the other user reads.
- **05-BFF-Topology.md**
  - Add a subsection *Entity pages*, in the style of *The organization switcher*. It covers:
    - the routes and modes;
    - `Components/EntityPage` with `EntityRoutes` and `EntityPageModel`;
    - `AuthState.Can` and the fact that hiding a control is not a check;
    - the accepted Set password consequence.
  - In *Current state*:
    - replace the spec 009 Users page line with what the Users list and detail pages now do;
    - add a ⏳ line naming the Organizations, Applications and Roles pages as not yet under
      the rule.
- **08-Testing-Strategy.md**
  - In the `Kmg.Lumini.Platform.Web.UnitTests` entry, add `EntityRoutes`, `EntityPageModel`,
    `UserForm`, `UserMessages` and `AuthState.Can` to what it covers.
  - The Razor pages stay out, as today.
- **CLAUDE.md**
  - Add the rule from *Outcome*, word for word. It goes in with the task that implements the
    user pages, not at close, because `CLAUDE.md` is a rule, not a description.

## Acceptance

```
Kmg.Lumini.Customer.Application.UnitTests
  Users/GetByIdTests
  - GetUserById_WithAMembershipInTheCallersReach_ReturnsTheUser
  - GetUserById_WithAMembershipInADescendantOfTheActiveOrganization_ReturnsTheUser
  - GetUserById_WithAMembershipReachableThroughAnotherOfTheCallersMemberships_ReturnsTheUser
  - GetUserById_WithAReachableMembershipInAnotherApplication_ReturnsTheUser
  - GetUserById_WithOneMembershipInReachAndAnotherOutside_ReturnsTheUser
  - GetUserById_WithEveryMembershipOutsideTheCallersReach_ReturnsNull
  - GetUserById_ForAnUnknownUser_ReturnsNull
  - GetUserById_Always_ReturnsFirstNameLastNameAndEmail
  Users/UpdateTests
  - UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_Renames
    (replaces UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound)
  - UpdateUser_WhenEveryMembershipIsWithinTheCallersReach_Renames (kept)
  - UpdateUser_ForAnUnknownUser_ThrowsNotFound (kept)
  Credentials (existing SetInitialPassword tests are kept unchanged: the every-membership
  rule still holds there)
  (No new gate test: the gate does not change. Authorization/RequestAuthorizerTests already
  covers a scoped User request through
  Authorization_OverAUserWithAMembershipInScopeInAnotherApplication_Allows and
  Authorization_OverAUserWithNoMembershipInScope_Denies. Authorization/ContractDeclarationTests
  already covers that GetUserByIdQuery declares one permission decision and is checked.)

Kmg.Lumini.Platform.Web.UnitTests
  Auth/AuthStateTests
  - AuthState_Can_WithAWriteGrant_AllowsWrite
  - AuthState_Can_WithAWriteGrant_AllowsRead
  - AuthState_Can_WithOnlyAReadGrant_RefusesWrite
  - AuthState_Can_WithNoGrantForTheEntityType_RefusesRead
  - AuthState_Can_WhenNoAccess_RefusesEverything
  - AuthState_Can_AfterSignOut_RefusesEverything
  - AuthState_Can_WhenMustChangePassword_RefusesEverything
  Components/EntityRoutesTests
  - EntityRoutes_Paths_AreListNewDetailAndEdit
  - ModeOf_WithNoId_IsCreate
  - ModeOf_WithAnIdAndNoEditSegment_IsView
  - ModeOf_WithAnIdAndTheEditSegment_IsEdit
  - ModeOf_WithAQueryStringOrFragmentAfterEdit_IsEdit
  Components/EntityPageModelTests
  - ShowsEdit_InViewWithWrite_IsTrue
  - ShowsEdit_InViewWithoutWrite_IsFalse
  - ShowsEdit_InEditOrCreate_IsFalse
  - ShowsActions_InViewWithWrite_IsTrue
  - ShowsActions_InViewWithoutWrite_IsFalse
  - ShowsActions_InEditOrCreate_IsFalse
  - AfterSave_FromEdit_GoesToTheDetail
  - AfterSave_FromCreate_GoesToTheNewEntitysDetail
  - AfterCancel_FromEdit_GoesToTheDetail
  - AfterCancel_FromCreate_GoesToTheList
  - RedirectWithoutWrite_FromEdit_GoesToTheDetail
  - RedirectWithoutWrite_FromCreate_GoesToTheList
  - RedirectWithoutWrite_FromView_StaysPut
  Users/UserFormTests
  - FromUser_WithNoLastName_LeavesItEmpty
  - ToUpdateCommand_Always_TrimsTheNames
  - ToUpdateCommand_WithABlankLastName_SendsNull
  - ToCreateRequest_Always_TrimsNamesAndEmailButNotThePassword
  - ToCreateRequest_WithABlankLastName_SendsNull
  - CanSave_InEdit_RequiresOnlyAFirstName
  - CanSave_InCreate_RequiresFirstNameEmailAndPassword
  Users/UserMessagesTests
  - ForCreate_EachStatus_ReturnsTheMessage
    ([Theory] over 400, 409, 403, 401 and any other status, each with today's text)
  - ForSetPassword_EachStatus_ReturnsTheMessage
    ([Theory] over 400, 403, 404, 401 and any other status, each with today's text)
  - ForRead_ForbiddenOrNotFound_DoesNotSayWhich
  - ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded
```

Not covered by a unit test, and checked by hand in a browser before merge, as 08 records for
Razor:

- that the pages render
- that a row click navigates
- that the mode switches when the URL changes
- that the Set password dialog sends nothing on Cancel
- that "New user", "Edit" and "Set password" are absent for a caller with `User` / `Read` only
- that a failed Save keeps what was typed and stays in edit mode
- that a 401 on create or set password refreshes `AuthState`

Run during task 8 against the local Aspire host:
- **Passed:** render; row click; the mode switching both ways; Cancel discarding; Save
  re-reading the detail; a fresh form on every Edit; the Set password dialog sending nothing on
  Cancel; a 409 on create keeping what was typed; a create landing on the new user's page.
- **Not run in a browser:**
  - absent controls for a caller with `User` / `Read` only. No such account was at hand to sign
    in with.
  - the 401 refresh. It needs a session expiring mid-action.

  Both rest on the unit-tested `AuthState.Can` and `EntityPageModel.RedirectWithoutWrite`, and
  are left for the PR reviewer.

## Plan

The work has three slices. Each slice builds and passes its tests on its own.

1. **Customer service (tasks 1-3).**
   - Task 1 widens the rename.
   - Task 2 adds the by-id read as an Application query: the contract and its handler. They
     ship together because the handler cannot compile without the query.
   - Task 3 exposes the read on the HTTP surface: `UserEndpoints`, `IUserApi` and the endpoint.

   The Customer service has no UI change, so it can ship before the Web client.
2. **Web client building blocks (tasks 4-7).** These are plain C# rules with their tests,
   plus the Razor scaffold, which draws those rules. Nothing uses them yet, so the existing
   Users page keeps working throughout this slice.
3. **The switch (task 8).**
   - The Users list is slimmed down and `UserDetail` is added.
   - The rule lands in `CLAUDE.md` in this commit: the first commit where the code it
     prescribes exists.
   - The browser checks listed under *Acceptance* are done before this task is ticked.

Task 9 is the close-out, which `/implement` does.

**Flags**

- **Migration:** none.
- **Published SDK contract:** task 3 adds `IUserApi.GetByIdAsync` and
  `UserEndpoints.GetById`. The change is additive only. No existing member changes, and no
  consumer has to move.
- **Authorization change:** task 1 widens who may rename a user. That is the accepted risk
  recorded in *Outcome*.
- **Deployment order:** the Customer service with task 3 must be deployed before, or together
  with, the BFF that hosts task 8's Web client. Otherwise `/users/{id}` reads an endpoint that
  does not exist yet and shows the "could not be loaded" message. Inside one Aspire run or one
  release of both, there is no constraint.

## Tasks

- [x] 1. Customer: admit a rename through any one membership in reach
  - `Users/Update` drops the `MemberOrganization.EnsureVisibleAsync` loop over memberships.
  - The `<remarks>` on `Users/Update` and on `UpdateUserCommand` lose the every-membership
    sentence.
  - **Authorization change.**
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Users/UpdateTests`):
    - `UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_Renames`, which replaces
      `..._ThrowsNotFound`
    - kept and still green: `UpdateUser_WhenEveryMembershipIsWithinTheCallersReach_Renames`,
      `UpdateUser_ForAnUnknownUser_ThrowsNotFound`
    - existing `SetInitialPassword` tests unchanged
- [x] 2. Customer: add `GetUserByIdQuery` and its handler `Users/GetById`
  - The query is `Customer.Sdk/Users/Queries/GetUserByIdQuery.cs`:
    `IQuery<UserDto?>, IScopedRequest`, `[RequiresPermission(User, Read)]`.
  - The handler is `Customer.Application/Users/GetById.cs`. It returns null unless one of the
    user's memberships lies in `ReachableOrganizationsAsync`.
  - Tests (`Kmg.Lumini.Customer.Application.UnitTests`, `Users/GetByIdTests`):
    - `GetUserById_WithAMembershipInTheCallersReach_ReturnsTheUser`
    - `GetUserById_WithAMembershipInADescendantOfTheActiveOrganization_ReturnsTheUser`
    - `GetUserById_WithAMembershipReachableThroughAnotherOfTheCallersMemberships_ReturnsTheUser`
    - `GetUserById_WithAReachableMembershipInAnotherApplication_ReturnsTheUser`
    - `GetUserById_WithOneMembershipInReachAndAnotherOutside_ReturnsTheUser`
    - `GetUserById_WithEveryMembershipOutsideTheCallersReach_ReturnsNull`
    - `GetUserById_ForAnUnknownUser_ReturnsNull`
    - `GetUserById_Always_ReturnsFirstNameLastNameAndEmail`
    - `ContractDeclarationTests` covers the new contract with no new test name.
- [x] 3. Customer: expose `GET /api/users/{id}`
  - Adds `UserEndpoints.GetById = "/{id}"` and `IUserApi.GetByIdAsync`.
  - `Customer.Api/Endpoints/Users.cs` gets `MediateGet<GetUserByIdQuery>`.
  - **Published SDK contract, additive.**
  - No new unit tests: the Api and Sdk have no unit-test project (08), and the mapping is
    wiring.
- [x] 4. Web: `AuthState` keeps the caller's grants and answers `Can(EntityType, AccessType)`
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Auth/AuthStateTests`):
    - `AuthState_Can_WithAWriteGrant_AllowsWrite`
    - `AuthState_Can_WithAWriteGrant_AllowsRead`
    - `AuthState_Can_WithOnlyAReadGrant_RefusesWrite`
    - `AuthState_Can_WithNoGrantForTheEntityType_RefusesRead`
    - `AuthState_Can_WhenNoAccess_RefusesEverything`
    - `AuthState_Can_AfterSignOut_RefusesEverything`
    - `AuthState_Can_WhenMustChangePassword_RefusesEverything`
- [x] 5. Web: add `EntityPageMode`, `EntityRoutes` and `EntityPageModel`, the entity page rules
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Components/EntityRoutesTests`):
    - `EntityRoutes_Paths_AreListNewDetailAndEdit`
    - `ModeOf_WithNoId_IsCreate`
    - `ModeOf_WithAnIdAndNoEditSegment_IsView`
    - `ModeOf_WithAnIdAndTheEditSegment_IsEdit`
    - `ModeOf_WithAQueryStringOrFragmentAfterEdit_IsEdit`
  - Tests (`Components/EntityPageModelTests`):
    - `ShowsEdit_InViewWithWrite_IsTrue`
    - `ShowsEdit_InViewWithoutWrite_IsFalse`
    - `ShowsEdit_InEditOrCreate_IsFalse`
    - `ShowsActions_InViewWithWrite_IsTrue`
    - `ShowsActions_InViewWithoutWrite_IsFalse`
    - `ShowsActions_InEditOrCreate_IsFalse`
    - `AfterSave_FromEdit_GoesToTheDetail`
    - `AfterSave_FromCreate_GoesToTheNewEntitysDetail`
    - `AfterCancel_FromEdit_GoesToTheDetail`
    - `AfterCancel_FromCreate_GoesToTheList`
    - `RedirectWithoutWrite_FromEdit_GoesToTheDetail`
    - `RedirectWithoutWrite_FromCreate_GoesToTheList`
    - `RedirectWithoutWrite_FromView_StaysPut`
- [x] 6. Web: add the shared `Components/EntityPage.razor` scaffold
  - It has a title, a back link, loading and error states, the fields fragment, "Edit",
    Save and Cancel in the footer, and the `Actions` fragment.
  - It draws `EntityPageModel` and nothing else.
  - No unit tests: Razor (08).
- [x] 7. Web: add `UserForm`, `CreateUserRequest` and `UserMessages`, the user page's field
  state and messages
  - Tests (`Kmg.Lumini.Platform.Web.UnitTests`, `Users/UserFormTests`):
    - `FromUser_WithNoLastName_LeavesItEmpty`
    - `ToUpdateCommand_Always_TrimsTheNames`
    - `ToUpdateCommand_WithABlankLastName_SendsNull`
    - `ToCreateRequest_Always_TrimsNamesAndEmailButNotThePassword`
    - `ToCreateRequest_WithABlankLastName_SendsNull`
    - `CanSave_InEdit_RequiresOnlyAFirstName`
    - `CanSave_InCreate_RequiresFirstNameEmailAndPassword`
  - Tests (`Users/UserMessagesTests`):
    - `ForCreate_EachStatus_ReturnsTheMessage`
    - `ForSetPassword_EachStatus_ReturnsTheMessage`
    - `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`
    - `ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded`
- [x] 8. Web: move user create, edit and set-password onto `/users/{id}`, and add the rule to
  `CLAUDE.md`
  - `Pages/UserDetail.razor` is new, with `/users/new`, `/users/{Id:guid}` and
    `/users/{Id:guid}/edit`.
  - `Pages/Users.razor` keeps the list, rows that open the detail page, and "New user".
  - The rule goes into `CLAUDE.md` word for word.
  - No unit tests: Razor (08). The browser checks under *Acceptance* are done and pass before
    this task is ticked.
- [x] 9. Close-out (`/implement`)
  - Folds the *Close-out* list under *Domain* into 11, 05 and 08.
  - Archives this spec with `Status: Implemented` and moves its `Lumini.slnx` entry to
    `/docs/Specs/archive/`.

## Open questions

1. **The rule lands in `CLAUDE.md` while Organizations, Applications and Roles do not follow
   it.** `CLAUDE.md` says code that contradicts a rule is a defect.
   *Answered:* land the rule anyway. List the three pages as ⏳ planned work in
   05-BFF-Topology.md, where planned work is tracked. A rule worded "new pages only" would
   never come into force for the old pages.
2. **What a caller without `Write` sees on `/users/new` or `/users/{id}/edit`.**
   *Answered:* the edit URL redirects to the detail page and replaces the history entry.
   Showing inputs that can only lead to a 403 helps nobody. `/users/new` has no detail page
   to fall back on, so it redirects to the list.
3. **"Edit" is shown, but the save is refused for a user with a membership outside the caller's
   reach.** The read admitted through any one reachable membership. `Users/Update` required
   every membership to be reachable.
   *Answered:* no `CanEdit` flag and no other alternative for now. Renaming works for any
   caller who holds `User` / `Write` and passes the gate. `Users/Update` drops its
   every-membership check (see *Outcome*), so "Edit" is never shown for a save that is
   certain to fail.
   The every-membership rule stays for `SetInitialPasswordCommand`: the user's answer was
   about update, and a password is what lets somebody sign in as the target.
4. **Where the `EntityPage` scaffold's save button and error message are placed** (top bar or
   form footer).
   *Answered:* in the form footer, matching today's forms.
5. **"Set password" is shown for a user whose password the caller may not set.** This is the
   same mismatch as question 3, but for the password, where the every-membership rule stays.
   *Answered (review):* accept it and show today's message, as recorded in *Outcome*. A
   per-user flag is the only way to hide the button. It would tell the caller something about
   memberships they cannot see, so it needs its own decision and its own spec.
6. **The shared `EntityPage` scaffold is built in this change, not when a second entity needs
   it.** In the conversation this was asked as a question, not given as a recommendation.
   *Answered:* built now, as part of agreeing to all proposals. The user pages are its first
   consumer. Organizations, Applications and Roles move onto it in their own specs.
