# 019 - The organization switcher on the no-access page

- **Status:** Implemented
- **Tier:** 1
- **Services:** Platform.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/11-Authentication-and-Authorization.md

Tier 1: one project, `Platform.Web`; no SDK contract, no endpoint, no server-side rule changes -
every server contract the switcher uses already answers a caller who holds nothing.

## Problem

Since spec 018 a role counts only while the caller stands at its organization or below it. A user
whose roles all lie below where they stand therefore holds no grant there, and the Web shuts them
out with no way back. `11-Authentication-and-Authorization.md` records it as an accepted ⚠️
(*A caller can be shut out where they stand*). In the code:

- `AuthState.RefreshAsync` (`Platform.Web/Auth/AuthState.cs`) sets `AuthStatus.NoAccess` when
  `CurrentUserDto.EffectiveAccesses` is empty **or** `ActiveOrganizationId` is `null`, and
  `AuthState.Set` clears `ActiveOrganizationId` and `ActiveOrganizationName` for every status but
  `Ready`. The two cases - no membership in the application, and a membership with nothing held
  where it stands - become one state with nothing to tell them apart.
- `AuthGate` sends `NoAccess` to `/no-access`. `Pages/NoAccess.razor` uses `EmptyLayout`, which has
  no `NavMenu`, so no `OrganizationSwitcher`; it offers only "Sign out", and says "an administrator
  has to give you a role" to somebody who may already hold one.
- `Organizations/OrganizationSwitcher.razor` renders only when `Auth.Status == AuthStatus.Ready`.
- After a successful switch, `OrganizationSwitcher.ChooseAsync` reloads only when
  `Auth.Status == AuthStatus.Ready`, and otherwise closes the dialog, reading "not Ready" as "the
  403 branch already refreshed to `NoAccess`". A switch accepted from `NoAccess` would therefore
  move the session and leave the page where it was.
- `SetActiveOrganizationCommand` remembers the organization switched to, so the next sign-in lands
  in it again.

The server side is not the problem. `SetActiveOrganizationCommand`,
`GetReachableOrganizationChildrenQuery`, `GetReachableOrganizationPathQuery` and
`SearchReachableOrganizationsQuery` are all `[NoPermissionRequired]`, so `RequestAuthorizer` lets
them through for a member who holds nothing.

## Outcome

- **A member who holds nothing where they stand sees the switcher on `/no-access`** and can
  switch to any organization in their reach. A successful switch reloads the
  page; if they now hold something there, `AuthGate` takes them off `/no-access`, and the next
  sign-in lands there too.
- **The two no-access cases stay one status but become distinguishable.** `AuthStatus.NoAccess`
  keeps `ActiveOrganizationId` and `ActiveOrganizationName` when the service resolved one (a
  membership exists), and clears them when it did not (no membership). `AuthState.Can` still
  refuses everything in `NoAccess`.
- **`AuthState.CanSwitchOrganization`** says whether the switcher is offered:
  - `Ready` - always, as today;
  - `NoAccess` with an active organization - yes, whether or not the user holds any role
    (Open question 1);
  - `NoAccess` with no active organization - no: without a membership there is no reach to
    switch within;
  - any other status - no.
- **`OrganizationSwitcher` renders when `Auth.CanSwitchOrganization`**, not only in `Ready`.
- **Whether a switch moved the session is said, not inferred.** `AuthState.SwitchOrganizationAsync`
  returns a `SwitchResult(bool Moved, string? Message)` (`Platform.Web/Auth/`) instead of the bare
  message. What the switcher does next is decided by `OrganizationNavigation.AfterSwitch(SwitchResult)`
  (`Platform.Web/Organizations/OrganizationNavigation.cs`, beside `AfterDelete`), which answers one
  of three follow-ups, whatever the status:
  - the session moved - reload the page;
  - it did not move and there is a message (404, 409, 401, any other failure) - show it and stay
    open;
  - it did not move and there is no message (the 403 branch, which already refreshed to
    `NoAccess`) - close the dialog.

  `OrganizationSwitcher.ChooseAsync` only acts on the answer.
- **`/no-access` says which case it is.** With the switcher: the user holds nothing in
  `ActiveOrganizationName` - or "the organization you stand in" when the name is `null`, as every
  page already falls back, since `GetCurrent` reads the name separately and an organization
  deleted meanwhile has none; they can switch to another organization where they may hold
  something, or ask an administrator for a role. It does not claim they hold a role elsewhere,
  because a member with no role sees it too. Without it: today's text, unchanged. "Sign out"
  stays in both.

An observer can check it: a member at P holding only a role defined at C, standing in P, sees
`/no-access` with the switcher showing P; choosing C reloads into the application, and signing out
and in again lands in C.

## Out of scope

- **Telling the user where their roles apply.** `RoleDto` carries the role's `OrganizationId`, not
  its name; naming the organizations would need another lookup or a contract change. Decided
  against (Open question 2); nowhere.
- **Changing where sign-in lands.** The service still resolves the remembered organization, or the
  membership's; a landing that holds nothing is now recoverable from the page, not avoided.
- **Hiding the switcher from a member with no role.** They see it too: simpler, and it still lets
  them move their remembered organization (Open question 1). One consequence, accepted with
  that answer: such a member whose membership is a leaf sees a tree of one node, the organization
  they already stand in, and choosing it only closes the dialog. Harmless, and not a bug.
- **Other tabs.** A switch from `/no-access` announces through `IActiveOrganizationBroadcast` like
  any other, and other tabs reload as they do today.
- Server-side changes of any kind.

## Contracts

None. No `*.Sdk` type, route or endpoint changes. The Web reads fields `CurrentUserDto` already
carries (`ActiveOrganizationId`, `ActiveOrganizationName`, `EffectiveAccesses`).

Inside `Platform.Web`, `AuthState.SwitchOrganizationAsync` changes its return type from `string?`
to a result that carries both whether the session moved and the message to show; its callers are
`OrganizationSwitcher.razor` only.

## Domain

No aggregate, no domain event, no migration, no server code. The change is client state in
`Platform.Web`:

- `AuthState.Set` - `NoAccess` keeps the resolved active organization; `Ready` keeps it and the
  grants as today; every other status clears all three.
- `AuthState.CanSwitchOrganization` - new, derived as in *Outcome*: `Ready`, or `NoAccess` with an
  active organization. Nothing new is remembered; it reads the status and the active organization
  `Set` already keeps.
- `AuthState.SwitchOrganizationAsync` - returns `SwitchResult`.
- `OrganizationNavigation.AfterSwitch` - new, pure: the follow-up for a `SwitchResult`.
- `OrganizationSwitcher.razor` - renders on `CanSwitchOrganization`; `ChooseAsync` acts on
  `AfterSwitch`. Its button is styled for the dark `NavMenu`; on the light `/no-access` card it
  needs a readable variant.
- Doc comments that this makes false, rewritten in the same task: `AuthState.ActiveOrganizationId`
  ("while they are able to work; `null` in every other status"), the comment over `AuthState.Set`
  ("only ever set together with Ready"), and `AuthStatus.NoAccess`, which gains that the active
  organization is kept when there is a membership.
- `Pages/NoAccess.razor` - the switcher and the second text when `CanSwitchOrganization`.

**`docs/Architecture/` at merge.** `11-Authentication-and-Authorization.md` - the ⚠️ *A caller can
be shut out where they stand* is removed; what remains true (landing where one holds nothing) moves
next to *Memberships and the active organization* as a sentence saying the Web offers the switcher
there. `05-BFF-Topology.md`, *The organization switcher* - where it is shown, and the reload rule
reworded from the 403 branch to "the session moved".

## Acceptance

```
Kmg.Lumini.Platform.Web.UnitTests
- AuthStateTests
  - AuthState_RefreshAsync_WhenNoAccessWithAMembership_KeepsTheActiveOrganization
  - AuthState_RefreshAsync_WithNoActiveOrganization_ClearsTheActiveOrganization
  - AuthState_RefreshAsync_WhenReady_CanSwitchOrganization
  - AuthState_RefreshAsync_WhenNoAccessWithAMembership_CanSwitchOrganization
  - AuthState_RefreshAsync_WithNoActiveOrganization_CannotSwitchOrganization
  - AuthState_RefreshAsync_WhenSignedOut_CannotSwitchOrganization
  - AuthState_Can_WhenNoAccessWithAMembership_RefusesEverything
  - AuthState_SwitchOrganizationAsync_WhenAccepted_ReportsMoved
  - AuthState_SwitchOrganizationAsync_WhenForbidden_ReportsNotMovedWithNoMessage
  - AuthState_SwitchOrganizationAsync_WhenRefused_ReportsNotMovedWithAMessage
- OrganizationNavigationTests
  - AfterSwitch_WhenMoved_Reloads
  - AfterSwitch_WhenNotMovedWithNoMessage_Closes
  - AfterSwitch_WhenNotMovedWithAMessage_ShowsIt
```

`AuthState_RefreshAsync_WhenNoAccess_ClearsTheActiveOrganization` is replaced by the first two:
it pins the behaviour this spec changes. The existing `SwitchOrganizationAsync` tests move to the
new return type in the same task.

`AfterSwitch` takes a `SwitchResult` and not the status, so "reload from `NoAccess` too" is the
first test above, and no status-specific test is needed for it.

Not covered by a unit test, deliberately: what `NoAccess.razor` and `OrganizationSwitcher.razor`
render, including the name fallback and the leaf-only tree. `Platform.Web.UnitTests` has no
component-rendering library (`08-Testing-Strategy.md`), which is why every decision above lives in
`AuthState` and `OrganizationNavigation`, where it is tested; the razor files only read
`CanSwitchOrganization` and act on `AfterSwitch`.

## Plan

Three slices inside `Platform.Web`, state before UI. Each leaves the app working: the first two
change what `AuthState` knows and how the switcher reacts without putting the switcher anywhere
new, and only the third shows it on `/no-access`.

1. **State:** `NoAccess` keeps the active organization; `CanSwitchOrganization`; the switcher
   renders on it - which in `NavMenu` is exactly `Ready`, as today.
2. **Switch result:** `SwitchResult`, `OrganizationNavigation.AfterSwitch`, and `ChooseAsync`
   acting on it.
3. **Page:** `/no-access` shows the switcher and its text.

No migration, no SDK contract, no deployment order: nothing outside `Platform.Web` changes.
The rules in `docs/Architecture/` are folded in by `/implement` at close-out.

## Tasks

- [x] 1. feat(web): keep the active organization in NoAccess and say when the switcher is offered
  - `Auth/AuthState.cs`: `RefreshAsync` passes `ActiveOrganizationId` and `ActiveOrganizationName`
    to `Set` for `NoAccess` too; `Set` keeps them for `Ready` and `NoAccess`, the grants for
    `Ready` only; new `CanSwitchOrganization`. Doc comments of `ActiveOrganizationId`, `Set` and
    `AuthStatus.NoAccess` rewritten.
  - `Organizations/OrganizationSwitcher.razor`: renders on `Auth.CanSwitchOrganization`.
  - `AuthState_RefreshAsync_WhenNoAccess_ClearsTheActiveOrganization` is removed; it pins the
    behaviour this task changes.
  - Tests (`AuthStateTests`):
    `AuthState_RefreshAsync_WhenNoAccessWithAMembership_KeepsTheActiveOrganization`,
    `AuthState_RefreshAsync_WithNoActiveOrganization_ClearsTheActiveOrganization`,
    `AuthState_RefreshAsync_WhenReady_CanSwitchOrganization`,
    `AuthState_RefreshAsync_WhenNoAccessWithAMembership_CanSwitchOrganization`,
    `AuthState_RefreshAsync_WithNoActiveOrganization_CannotSwitchOrganization`,
    `AuthState_RefreshAsync_WhenSignedOut_CannotSwitchOrganization`,
    `AuthState_Can_WhenNoAccessWithAMembership_RefusesEverything`.
- [x] 2. feat(web): decide what follows a switch from whether the session moved
  - `Auth/SwitchResult.cs` (new): `SwitchResult(bool Moved, string? Message)`.
  - `AuthState.SwitchOrganizationAsync` returns it; the existing `SwitchOrganizationAsync` tests
    move to the new return type.
  - `Organizations/OrganizationNavigation.cs`: `AfterSwitch(SwitchResult)` and its follow-up
    enum (reload, show the message, close).
  - `OrganizationSwitcher.ChooseAsync` acts on `AfterSwitch`, dropping its `Auth.Status == Ready`
    test.
  - Tests: `AuthStateTests` - `AuthState_SwitchOrganizationAsync_WhenAccepted_ReportsMoved`,
    `AuthState_SwitchOrganizationAsync_WhenForbidden_ReportsNotMovedWithNoMessage`,
    `AuthState_SwitchOrganizationAsync_WhenRefused_ReportsNotMovedWithAMessage`;
    `OrganizationNavigationTests` - `AfterSwitch_WhenMoved_Reloads`,
    `AfterSwitch_WhenNotMovedWithNoMessage_Closes`, `AfterSwitch_WhenNotMovedWithAMessage_ShowsIt`.
- [x] 3. feat(web): offer the organization switcher on the no-access page
  - `Pages/NoAccess.razor`: with `Auth.CanSwitchOrganization`, the switcher and the text from
    *Outcome* (with the name fallback); without it, today's text. "Sign out" in both.
  - `OrganizationSwitcher.razor`: a parameter for a variant readable on the light card; `NavMenu`
    keeps today's look by default.
  - No unit tests: razor rendering only (see *Acceptance*). Checked by running the app.

## Open questions

1. **Offer the switcher only to a member who holds a role, or to every member?** The first draft
   offered it only when `CurrentUserDto.Roles` was non-empty: without a role, no organization in
   reach holds a grant. The alternative is simpler (membership alone) and lets a user move their
   remembered organization even with no role.

   **Answer (2026-10-11): every member** - the simpler alternative. `CanSwitchOrganization` reads
   the status and the active organization only, and the page's text does not claim a role
   elsewhere. Pinned by `AuthState_RefreshAsync_WhenNoAccessWithAMembership_CanSwitchOrganization`.
2. **Should `/no-access` name where the user's roles apply?** Helpful - "your roles apply in Acme
   NL" - but `RoleDto` has no organization name, so it needs either names looked up through the
   reach queries or a contract change.

   **Answer (2026-10-11): no.** The switcher's search and tree are the way to find it.
