# 029 - Memberships and role assignments on the user detail page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access, Platform.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: it changes a published SDK DTO and adds an Access query (Sdk + Application) and
the Web client together, and it is the UI of authorization administration.

## Problem

Access already administers memberships and role assignments end to end, but no page uses it:

- `IUserApi` exposes `GetMembershipsAsync`, `AddMembershipAsync`, `MoveMembershipAsync`,
  `RemoveMembershipAsync` (`GetUserMembershipsQuery`, `AddUserMembershipCommand`,
  `MoveUserMembershipCommand`, `RemoveUserMembershipCommand`, gated as `User`) and
  `GetRolesAsync`, `GetAssignableRolesAsync`, `AssignRoleAsync`, `RemoveRoleAsync`
  (`GetUserRolesQuery`, `GetAssignableRolesQuery`, `AssignRoleToUserCommand`,
  `RemoveRoleFromUserCommand`). The BFF already proxies `/api/users/*` to Access.
- `Pages/UserDetail.razor` shows names, email and address status, and offers "Set password"
  and "Resend invitation". It shows no membership and no role.
- `docs/Architecture/11-Authentication-and-Authorization.md` carries the marker
  "⏳ A page that administers memberships, or role assignments. The contracts exist; the pages
  do not."

So today an administrator can put a user in a second application, move them, or give them a
role only by calling the API directly.

Two contract gaps stand in the way of a page:

- `UserMembershipDto(ApplicationId, OrganizationId, OrganizationName)` names the organization
  but not the application, so a page would show an application as a GUID.
- Nothing lists the applications a membership can be added in. `GetApplicationsQuery` is the
  Applications list page: it returns only the active organization's own applications, while a
  membership may be in an application of the chosen organization or of any organization above
  it (`User.AddMembership` requires the organization at or below the application's). The
  Platform application at the root, the one most users join, is never in that list for an
  administrator standing below the root.

## Outcome

On `/users/{id}` in view mode, below the user's fields, a **Memberships** section lists every
membership `GetUserMembershipsQuery` returns, one block each, in the order the server returns
them (by application name):

- the application's name and the membership organization's name;
- the roles on that membership from `GetUserRolesQuery`, each by name, linking to
  `/roles/{id}`; grants are not expanded. "No roles" when there are none. A role from above the
  caller's reach is shown, linked and offered for removal like any other: its link lands on
  RoleDetail's "does not exist, or is not yours to see", and its removal on the dialog's 403
  text. The page does not know the caller's reach, and hiding is a convenience, not a check
  (the same holds for "Set password", doc 05). Decided with the user, 2026-10-13.

The section is not shown in edit mode or on `/users/new`. Every action below is its own
request, sent when its dialog is confirmed; nothing waits for the page's Save.

Membership actions are shown only when `AuthState.Can(EntityType.User, AccessType.Write)`:

- **Add membership** (above the list) opens a dialog with an organization, pre-selected to the
  caller's active organization and chosen from the caller's reach, and an application from the
  applications a membership in that organization can be in (`GetMembershipApplicationsQuery`),
  leaving out the applications the user already has a listed membership in. The application list
  is read again each time the organization changes, and shows "Loading..." until it arrives; an
  empty list says there is no application to add. Confirm, enabled once both are chosen, sends
  `AddUserMembershipCommand`.
- **Move** (per membership) opens a dialog with an organization from the caller's reach,
  pre-selected to the membership's current one, and says that roles whose organization is not on
  the new organization's line are removed, and that keeping roles needs `Role` `Write`. It does
  not list which roles. The tree is the whole reach, not limited to the application's
  organization: a target outside it answers 409 with the server's reason (decided with the user,
  2026-10-13). Confirm sends `MoveUserMembershipCommand`.
- **Remove** (per membership) opens a confirmation that names the application and says the roles
  on the membership are removed with it. Confirm sends `RemoveUserMembershipCommand`. The button
  is shown on the last listed membership as well: the user may have memberships outside the
  caller's reach, which the list leaves out, so only the server knows which one is the last.

Role actions are shown only when `AuthState.Can(EntityType.Role, AccessType.Write)`:

- **Add role** (per membership) opens a dialog listing `GetAssignableRolesQuery` for that
  membership, "Loading..." until it arrives; an empty list says there is no role to assign.
  Confirm sends `AssignRoleToUserCommand`.
- **Remove** (per role, an "×" next to its name) opens a short confirmation naming the role and
  the application. Confirm sends `RemoveRoleFromUserCommand`.

Every dialog shows a failure inside itself and stays open, the way "Set password" does:

- 409 shows the server's message (`Result.ExceptionMessage`): a business rule such as "A user
  must keep at least one membership." or "The user is already a member of this application.",
  or a race lost at commit, which already reads "reload and try again" (spec 028). A 409
  without a message gets the action's general failure text.
- 403 and 404 read alike, "You may not change this user's memberships." or "... roles.":
  out of reach and not there are answered alike by the service. The exception is Move: its
  handler answers 403 with a reason the caller can act on ("Moving a membership that keeps roles
  requires Write access over Role.", "A membership keeping a role from above the caller can only
  be moved down."), so a Move 403 shows the server's message when there is one.
- 401 shows `UserMessages.NoLongerSignedIn` and refreshes `AuthState`.
- Anything else shows the action's general failure text.

After a success the dialog closes, the memberships and their roles are read again, and
`AuthState.RefreshAsync()` runs, because the change may be to the caller's own grants.

A failed read of the memberships or of a membership's roles shows a message in the section,
not on the whole page; the user's fields stay shown. A failed read inside a dialog - the
applications lookup in Add membership, the assignable roles in Add role - shows its message in
the dialog, with Confirm disabled: 403 and 404 read "You may not change this user's memberships."
or "... roles.", 401 as above, anything else "The list could not be loaded.".

## Out of scope

- A preview of which roles a move removes: it needs a new query; a later spec if wanted.
- Showing a role's grants on the user page: they are on `/roles/{id}`.
- Memberships outside the caller's reach: `GetUserMembershipsQuery` leaves them out by design.
- Choosing an application or organization when inviting a user: `/users/new` keeps creating
  in the active organization.
- The ⚠️ that an assigner may hand out rights they do not hold (doc 11): unchanged.
- Blocking or deleting a user.

## Contracts

**Changed - `Kmg.Lumini.Access.Sdk.Users.UserMembershipDto`**: gains `ApplicationName`.

```csharp
public record UserMembershipDto(Guid ApplicationId, string ApplicationName, Guid OrganizationId, string OrganizationName);
```

Additive on the wire (JSON by name), so a deployed client that does not know the field keeps
working. The positional constructor changes, so every place that constructs it changes in the
same PR: `Users/GetMemberships.cs` and `Users/GetCurrent.cs` in `Kmg.Lumini.Access.Application`
both join `IReadDb.Applications` for the name. The join is inner, which loses nothing:
`DeleteApplication` refuses an application that still has members. `GetMemberships` orders by
application name instead of by `ApplicationId` (a user has at most one membership per
application, so nothing further is needed); the page keeps that order. `CurrentUserDto.Memberships`
carries the name too; nothing reads it yet. The existing fixtures that read memberships through
these handlers - `MembershipAdministrationTests` and the `GetCurrent` tests - stub
`IReadDb.Applications` from then on; without it they would return empty lists rather than fail.

**New - an applications lookup for a membership** (Open question 1, answer (a)):

```csharp
/// The applications a membership in OrganizationId can be in: those of that organization and
/// of every organization above it, ordered by name. A lookup for a form field, not a list page.
[RequiresPermission(EntityType.User, AccessType.Write)]
public class GetMembershipApplicationsQuery : IQuery<List<MembershipApplicationDto>>, IOrganizationScopedRequest
{
    public Guid OrganizationId { get; set; }
    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}

/// An application a membership can be added in: its id and name only.
public record MembershipApplicationDto(Guid Id, string Name);
```

Both in `Kmg.Lumini.Access.Sdk/Users`. It is an `IOrganizationScopedRequest`, not an
`IScopedRequest`: the gate resolves a `User` `TargetId` as a user id
(`TargetOrganizations.MembershipOrganizationsOf`), so an organization id there would resolve to
nothing and be refused for everyone. As an organization-scoped request the gate checks
`User` `Write` over the named organization, and an organization outside the caller's reach is
refused there with 403 - the handler is not reached. The handler still throws not-found for an
organization it cannot find.

The DTO is narrow on purpose: Open question 1 accepted showing the names of applications above
the caller's reach, which `AddUserMembershipCommand` already accepts; not their type or settings,
which `GetApplicationByIdQuery` would refuse.

Exposed as `GET /api/users/membership-applications?organizationId={id}` on `IUserApi`
(`GetMembershipApplicationsAsync`), passing through the existing BFF route. The literal segment
does not clash with `/{id}`, as `/me` shows.

No other contract changes. No BFF change: `/api/users/*` is already proxied.

**Web** (`Kmg.Lumini.Platform.Web`):

- `Pages/UserDetail.razor` gains the section and its five dialogs.
- `Users/UserMessages` gains `ForReadMemberships`, `ForReadMembershipChoices` (the two dialog
  lookups), `ForAddMembership`, `ForMoveMembership`, `ForRemoveMembership`, `ForAssignRole` and
  `ForRemoveRole`. The ones for changes take the status and the server's message:
  `(HttpStatusCode? status, string? serverMessage)`.
- An organization picker for the two dialogs, built on the existing `Components/TreeView`
  and `Organizations/ReachableOrganizationTreeSource` that the organization switcher uses. Its
  file placement is the plan's business.
- `Users/MembershipList` is a plain class with the decisions the page makes. It works out the
  applications to offer in "Add membership" (the lookup minus those already listed) and which
  controls show. It takes the grants as two booleans, `canWriteUser` and `canWriteRole`, which the
  page reads from `AuthState.Can`, not `AuthState` itself, so it stays free of HTTP and
  unit-testable without rendering. It does not reorder: the server's order stands.

## Domain

None. Every rule the page relies on - one membership per application, a role only from the
membership's line, the last membership kept, roles off a move's line removed, roles removed with
their membership - is already enforced by `User` and the handlers, and tested. No migration.

## Acceptance

```
Kmg.Lumini.Access.Application.UnitTests
- GetUserMemberships_ReturnsTheApplicationName
- GetUserMemberships_OrdersByApplicationName
- GetCurrentUser_Memberships_CarryTheApplicationName
- GetMembershipApplications_ReturnsApplicationsOfTheOrganizationAndItsAncestors
- GetMembershipApplications_LeavesOutApplicationsOfDescendantsAndSiblings
- GetMembershipApplications_ForAnUnknownOrganization_ThrowsNotFound
- RequestAuthorizer_GetMembershipApplications_WithUserWriteOverTheOrganization_Admits
- RequestAuthorizer_GetMembershipApplications_ForAnOrganizationOutsideTheCallersReach_Refuses

Kmg.Lumini.Platform.Web.UnitTests
- ForReadMemberships_EachStatus_ReturnsTheMessage
- ForAddMembership_Conflict_ReturnsTheServerMessage
- ForAddMembership_ConflictWithoutAMessage_ReturnsTheGeneralFailure
- ForMoveMembership_Conflict_ReturnsTheServerMessage
- ForRemoveMembership_Conflict_ReturnsTheServerMessage
- ForAssignRole_Conflict_ReturnsTheServerMessage
- ForRemoveRole_Conflict_ReturnsTheServerMessage
- ForMoveMembership_ForbiddenWithAMessage_ReturnsTheServerMessage
- ForMembershipChanges_ForbiddenOrNotFound_ReadAlike
- ForRoleChanges_ForbiddenOrNotFound_ReadAlike
- ForMembershipAndRoleChanges_Unauthorized_SaysNoLongerSignedIn
- ForReadMembershipChoices_EachStatus_ReturnsTheMessage
- MembershipList_ApplicationsToAdd_LeaveOutTheOnesTheUserIsAlreadyIn
- MembershipList_WithUserWrite_ShowsMembershipActions
- MembershipList_WithoutUserWrite_HidesMembershipActions
- MembershipList_WithRoleWrite_ShowsRoleActions
- MembershipList_WithoutRoleWrite_HidesRoleActions
- MembershipList_LastListedMembership_StillOffersRemove
- MembershipList_RoleFromAboveTheCallersReach_StillOffersRemove
```

Not unit-testable without rendering (no component test framework in this repo), so checked in the
run checks below: "No roles" and the empty-list texts, "Loading..." in the dialogs, the reload
and `AuthState.RefreshAsync()` after a success, a 401 refreshing `AuthState`, and a failed
section read leaving the user's fields shown.

Run checks, not unit tests (needs a signed-in administrator under the AppHost):

- add, move and remove a membership and assign and remove a role on a test user, and see each
  stored after a reload;
- removing a user's only membership shows "A user must keep at least one membership." in the
  dialog;
- an administrator without `Role` `Write` sees no role controls.
- a membership with no role shows "No roles"; dialogs show "Loading..." and then their list or
  its empty text;
- after a change the section shows the stored state and the caller's controls follow their
  refreshed grants;
- with the memberships read failing (Access stopped), the user's fields stay shown with the
  section's message.

Run on 2026-10-14 under the AppHost, signed in as the seeded administrator, on a test user:

- **Done:** a role was assigned and removed. A membership was added in a test application at
  Spec019 Parent, moved to Spec019 Child and removed. Each was stored after a reload.
- **Done:** removing the user's only membership showed "A user must keep at least one
  membership." in the dialog, which stayed open.
- **Done:** "No roles" was shown. Add membership showed "Loading..." and then the tree, with the
  active organization pre-selected. Its empty text showed where every application on the line
  was already held.
- **Done:** after each change the section showed the stored state. A grant change on the caller
  was not exercised, because the caller was the root administrator.
- **Done, simulated:** the memberships read was made to answer 503 in the browser. Stopping
  Access would also have failed the user read. The user's fields stayed shown, with "The
  memberships could not be loaded." in the section. There were no console errors.
- **Not done:** an administrator without `Role` `Write`. This session had no second signed-in
  administrator. The user accepted `MembershipList_WithoutRoleWrite_HidesRoleActions` and
  `MembershipList_WithRoleWrite_ShowsRoleActions` as covering it.

## Plan

Inside out: the Access contract and handlers first, then the endpoint, then the Web client from
its testable pieces up to the page. Every task builds and passes on its own.

- **SDK contract changes.** Task 1 changes `UserMembershipDto`'s positional constructor. That is
  additive on the wire but source-breaking for anybody constructing it; only the two Access
  handlers do. Tasks 2 and 3 add `GetMembershipApplicationsQuery`, `MembershipApplicationDto`
  and `IUserApi.GetMembershipApplicationsAsync`.
- **No migration.** Every read is over existing tables.
- **Deployment order.** Platform's page (tasks 7 to 9) calls the endpoint from task 3 and reads
  `ApplicationName` from task 1. On merge, the Access and Platform pipelines run side by side.
  - If Platform lands first, "Add membership" answers 404 and the application names read empty
    until Access lands. That window is minutes, on dev only, with nothing persisted.
  - So no ordering is enforced, but Access should be confirmed deployed before the run checks.

1. **Task 1 - SDK + Access.Application.**
   - `UserMembershipDto` gains `ApplicationName`.
   - `GetMemberships` and `GetCurrent` join `IReadDb.Applications`, and `GetMemberships` orders
     by application name.
   - The `MembershipAdministrationTests`/`MembershipAdministrationFixture` and
     `GetCurrentTests` fixtures stub `db.Applications`.
   - Tests: `GetUserMemberships_ReturnsTheApplicationName`,
     `GetUserMemberships_OrdersByApplicationName`,
     `GetCurrentUser_Memberships_CarryTheApplicationName`.
2. **Task 2 - SDK + Access.Application.**
   - `GetMembershipApplicationsQuery` (`IOrganizationScopedRequest`) and
     `MembershipApplicationDto` in `Kmg.Lumini.Access.Sdk/Users`.
   - The handler `Users/GetMembershipApplications.cs`: the applications whose organization is on
     the named organization's path to the root, through `IReadDb.OrganizationClosures`, ordered
     by name. It answers not-found for an unknown organization.
   - Tests:
     - `GetMembershipApplications_ReturnsApplicationsOfTheOrganizationAndItsAncestors`
     - `GetMembershipApplications_LeavesOutApplicationsOfDescendantsAndSiblings`
     - `GetMembershipApplications_ForAnUnknownOrganization_ThrowsNotFound`
     - `RequestAuthorizer_GetMembershipApplications_WithUserWriteOverTheOrganization_Admits`
     - `RequestAuthorizer_GetMembershipApplications_ForAnOrganizationOutsideTheCallersReach_Refuses`
       (in `Authorization/RequestAuthorizerTests.cs`)
3. **Task 3 - SDK + Access.Api.**
   - `UserEndpoints.MembershipApplications` (`/membership-applications`).
   - `IUserApi.GetMembershipApplicationsAsync`.
   - `group.MediateGet<GetMembershipApplicationsQuery>` in `Endpoints/Users.cs`.
   - No unit test: `*.Api`/`*.Sdk` wiring. The AppHost run shows the route answering.
4. **Task 4 - Web, `Users/UserMessages`.**
   - Adds `ForReadMemberships`, `ForReadMembershipChoices`, `ForAddMembership`,
     `ForMoveMembership`, `ForRemoveMembership`, `ForAssignRole` and `ForRemoveRole`.
   - Tests:
     - `ForReadMemberships_EachStatus_ReturnsTheMessage`
     - `ForReadMembershipChoices_EachStatus_ReturnsTheMessage`
     - `ForAddMembership_Conflict_ReturnsTheServerMessage`
     - `ForAddMembership_ConflictWithoutAMessage_ReturnsTheGeneralFailure`
     - `ForMoveMembership_Conflict_ReturnsTheServerMessage`
     - `ForMoveMembership_ForbiddenWithAMessage_ReturnsTheServerMessage`
     - `ForRemoveMembership_Conflict_ReturnsTheServerMessage`
     - `ForAssignRole_Conflict_ReturnsTheServerMessage`
     - `ForRemoveRole_Conflict_ReturnsTheServerMessage`
     - `ForMembershipChanges_ForbiddenOrNotFound_ReadAlike`
     - `ForRoleChanges_ForbiddenOrNotFound_ReadAlike`
     - `ForMembershipAndRoleChanges_Unauthorized_SaysNoLongerSignedIn`
5. **Task 5 - Web, `Users/MembershipList`.**
   - The applications to offer, and which controls show, from `canWriteUser`/`canWriteRole`.
   - Tests:
     - `MembershipList_ApplicationsToAdd_LeaveOutTheOnesTheUserIsAlreadyIn`
     - `MembershipList_WithUserWrite_ShowsMembershipActions`
     - `MembershipList_WithoutUserWrite_HidesMembershipActions`
     - `MembershipList_WithRoleWrite_ShowsRoleActions`
     - `MembershipList_WithoutRoleWrite_HidesRoleActions`
     - `MembershipList_LastListedMembership_StillOffersRemove`
     - `MembershipList_RoleFromAboveTheCallersReach_StillOffersRemove`
6. **Task 6 - Web, an organization picker component.**
   - Built on `Components/TreeView` and `Organizations/ReachableOrganizationTreeSource`, with a
     pre-selected organization, for the dialogs.
   - The switcher is left as it is.
   - No unit test: markup over already-tested sources.
7. **Task 7 - Web, `Pages/UserDetail.razor`: the read-only Memberships section.**
   - Memberships with application and organization names, and their roles linked to
     `/roles/{id}`.
   - "No roles".
   - A failed read shown in the section.
8. **Task 8 - Web, `Pages/UserDetail.razor`: the membership dialogs.**
   - Add membership, Move and Remove membership.
   - Failures in the dialog; reload and `AuthState.RefreshAsync()` after a success.
9. **Task 9 - Web, `Pages/UserDetail.razor`: the role dialogs.**
   - Add role and remove role, with the same failure and refresh handling.
10. **Task 10 - Close-out, after the run checks.**
    - Doc 05 describes the section.
    - Doc 10 or doc 11 records the decisions on roles above reach and the unrestricted Move tree.
    - The doc 11 ⏳ marker is cleared.
    - `Status: Implemented`; the spec moves to `archive/` and its path changes in `Lumini.slnx`.

## Tasks

- [x] 1. `UserMembershipDto` carries `ApplicationName`; memberships are ordered by it (SDK contract change)
- [x] 2. `GetMembershipApplicationsQuery` and its handler, gated over the named organization (new SDK contract)
- [x] 3. `GET /api/users/membership-applications` endpoint and `IUserApi.GetMembershipApplicationsAsync`
- [x] 4. `UserMessages` texts for memberships, roles and dialog lookups
- [x] 5. `MembershipList`: applications to offer and which controls show
- [x] 6. Organization picker component for the membership dialogs
- [x] 7. User detail page shows memberships and their roles
- [x] 8. User detail page adds, moves and removes memberships
- [x] 9. User detail page assigns and removes roles
- [x] 10. Close-out: run checks, architecture docs, spec archived

## Open questions

1. **Where does "Add membership" get its application list?** Nothing lists the applications
   a membership can be in (see Problem). Options:
   - (a) The new `GetMembershipApplicationsQuery` above (recommended). It lists the
     applications of the chosen organization and of every organization above it. That
     includes applications above the caller's reach, whose names an administrator below the
     root has not been shown before. `AddUserMembershipCommand` already accepts an application
     the caller cannot see, so this changes what is shown, not what is allowed.
   - (b) The same query, limited to applications within the caller's reach. A Platform
     application at the root could then be joined only by a root administrator.
   - (c) No new query: Add membership offers the active organization's own applications from
     `GetApplicationsQuery`. Joining the Platform application from below the root is then not
     possible from the page.

   **Answered (2026-10-13): (a).** The lookup lists the applications of the chosen
   organization and of every organization above it, including those above the caller's reach;
   it shows names the command already accepts, and grants nothing new.
