# 007 - Organization Switcher: see where you stand, and move within your reach

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer (Sdk, Application, Api), Platform.Web
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2 because it crosses the Customer service and the Web client. It changes a published
`Customer.Sdk` contract: `CurrentUserDto` gains a member, and records are positional, so that
breaks every constructor call. It adds three read contracts, puts a UI on the
authentication flow that moves a session (`POST /auth/active-organization`), and brings the
first script of our own into the Web client. There is no persistence change and no BFF change
(see *Contracts*).

## Problem

Spec 006 gave a session an active organization and shipped everything a switcher would call.
It left the switcher out on purpose ("a separate spec, because the component has to be
designed", archived 006 open question 7). `11-Authentication-and-Authorization.md` lists it
under *What is not here*. Today:

- **The client does not know where it stands.** `AuthState`
  (`Platform.Web/Auth/AuthState.cs`) reads `CurrentUserDto` in `RefreshAsync` only to decide
  `AuthStatus`, then keeps `Status` and `Email` and nothing else. `CurrentUserDto.ActiveOrganizationId`
  is an id with no name. The name is available only when the active organization happens to be
  a membership (`UserMembershipDto.OrganizationName`), and an active organization may be any
  descendant of one.
- **Nothing shows where the user stands, and nothing moves them.** `Layout/NavMenu.razor`
  renders a fixed "Lumini Platform" link and the nav links. Nothing in `Platform.Web` calls
  `POST /auth/active-organization` or `IUserApi.GetReachableOrganizationsAsync`.
- **The only read of reach is flat and all-at-once.** `GetReachableOrganizationsQuery`
  (`GET /api/users/me/organizations`, handler `Customer.Application/Users/GetReachableOrganizations.cs`)
  pages the whole reach ordered by level and name. A client that wants a tree has to page
  through all of it and build the tree itself. It cannot ask for one node's children, cannot
  ask for the path to the active organization, and cannot search.
- **The Web client has no reusable components.** There is no dialog and no tree. Pages use
  inline Tailwind markup, and organizations are picked from a flat `<select>`
  (`Pages/Organizations.razor`, `Pages/Roles.razor`, `Pages/Applications.razor`).

The user's decisions, stated before this spec was written:

1. **The tree is a forest, one root per membership** in the caller's application. Reach is
   the union of the membership subtrees, and a membership that lies inside another
   membership's subtree is not a root of its own: it collapses into the higher one.
2. **A new backend read for the tree**, with **server-side search** and **lazy loading** of
   children, rather than building the tree in the client from the flat list.
3. **Choosing a node switches immediately**, then **reloads the current page**. When the
   organization is no longer reachable, a message is shown and nothing is switched.
4. **Only the path to the active organization is expanded** when the dialog opens, and the
   active organization is **selected and highlighted**. **Keyboard navigation**: arrows,
   Enter, Esc.
5. **Generic, reusable `Dialog` and `TreeView` components.** Replacing the flat organization
   `<select>`s with them is not part of this change.
6. **The switcher is visible on mobile**, in the top bar next to the title.
7. The tree logic is **unit-tested**, in `Kmg.Lumini.Platform.Web.UnitTests`.

The user did not name everything below. Where they did not, the choice is the spec author's
and not a requirement: the WAI-ARIA keys beyond arrows, Enter and Esc (Home and End), every
message text, the order of children by name, and the switcher's look in rule 4. Review may
change any of these without reopening a decision above. The answers to the open questions
are the user's.

## Outcome

### Where the user stands

1. **The client knows the active organization's name.** `CurrentUserDto` gains
   `string? ActiveOrganizationName`, the `Name` of `ActiveOrganizationId`. It is `null`
   exactly when `ActiveOrganizationId` is `null`. `GetCurrent` reads it from
   `IReadDb.Organizations` for the id `ICallerScope.ActiveOrganizationAsync` returned, so the
   name always belongs to the organization the gate uses.

2. **`AuthState` keeps it.** `AuthState` gains `Guid? ActiveOrganizationId` and
   `string? ActiveOrganizationName`. `RefreshAsync` sets them from `CurrentUserDto` when the
   status is `Ready`, and clears them in every other status: `SignedOut`,
   `MustChangePassword` and `NoAccess`. They change only through `Set`, so `Changed` fires
   for them as it does for `Email`.

### The switcher

3. **`OrganizationSwitcher` sits directly under the title** in `Layout/NavMenu.razor`, in the
   top block that is always shown, outside the part the hamburger collapses. It is therefore
   visible on mobile and on desktop alike. The top block grows from the fixed `h-14` to fit
   the two lines. The switcher renders only while `AuthState.Status` is `Ready`.

4. **It reads as clickable.** It is a `<button type="button">` showing
   `ActiveOrganizationName` with a chevron icon. The icon is inline SVG, because there is no
   icon package and none may be added. The button changes background on hover and shows a
   focus ring. It carries `aria-haspopup="dialog"` and a `title` of
   "Switch organization: <full name>". A long name is truncated with an ellipsis on one line,
   and the `title` still carries it in full. Names can be up to 200 characters
   (`Organization.Name`).

5. **Clicking it opens a dialog.** The dialog is titled "Switch organization" and holds a
   search field and the tree. **Every opening starts afresh** (open question 10):
   - a new `TreeModel` and a new `OrganizationSearch`;
   - an empty search field;
   - the tree loaded and revealed as rule 8 says.

   Nothing expanded or typed during an earlier opening survives it.

### The tree

6. **The tree is the caller's reach, one root per top-most membership** (user decision 1).
   The roots are the reached organizations whose parent is outside reach: the organizations
   `GetReachableOrganizationsQuery` already answers with `ParentId` `null`. A membership
   nested inside another membership's subtree is an ordinary node of that subtree, not a
   second root. Roots are ordered by level, then name; children by name.

7. **Children load lazily**, one page at a time, the first time a node is expanded. A node
   shows an expander only when it has children (`OrganizationNodeDto.HasChildren`). When a
   node has more children than one page holds, a final "Show more" row loads the next page,
   starting at a `Skip` equal to the number already loaded. A node already loaded is never
   added a second time, so a sibling created between two pages cannot appear twice.
   Collapsing a node keeps its loaded children, so expanding it again asks nothing.

8. **On opening, only the path to the active organization is expanded** (user decision 4).
   `TreeModel.OpenAsync(revealKey)` does this, with `ActiveOrganizationId` as the key:
   - It asks the source for the path to the key (`GetReachableOrganizationPathQuery`).
   - It loads the roots, then the children of each ancestor on the path, top-down. Each of
     these loads names the next node on the path as the one to **include**. The page is then
     extended until that node is in it, however far down among its siblings it sorts (open
     question 11, `Include` in *Contracts*). Only the children of those ancestors are loaded.
   - The active organization is then both **selected** and **focused**. Selected means
     highlighted as "you are here". Focused means it has the keyboard cursor. The two are
     distinct: moving the cursor does not move the highlight.

   **When the path cannot be loaded**, the roots are loaded without an `Include`, nothing is
   selected, and the first root is focused. This covers a 404, when the active organization
   has left reach since `RefreshAsync`, and any other failure. **When the roots cannot be
   loaded**, the tree shows "Could not load your organizations." with a "Try again" button
   that runs `OpenAsync` again.

9. **Keyboard**, following the WAI-ARIA tree pattern, scoped to the dialog's tree:

   | Key | Does |
   |---|---|
   | ArrowDown / ArrowUp | focus the next / previous visible node; stay put at either end |
   | ArrowRight | on a collapsed node with children, expand it; on an expanded one, focus its first child; on a leaf, nothing |
   | ArrowLeft | on an expanded node, collapse it; otherwise focus its parent; on a root, nothing |
   | Home / End | focus the first / last visible node |
   | Enter | choose the focused node (rule 12) |
   | Esc | close the dialog, anywhere inside it |

   The tree renders `role="tree"`, each node `role="treeitem"` with `aria-expanded` and
   `aria-selected`, and a roving `tabindex`: only the focused node is in the tab order.
   Our script (rule 18) suppresses the browser's own action for ArrowUp, ArrowDown,
   ArrowLeft, ArrowRight, Home and End, which is scrolling the panel. Every other key,
   including Tab, keeps its default.

### Search

10. **Typing in the search field searches the whole reach on the server** (user decision 2).
    `SearchReachableOrganizationsQuery` matches a fragment of the name, ignoring case. While
    the field holds a term, the tree is replaced by a flat list of hits. Each hit shows its
    name and its path inside reach (for example `Acme / Acme Netherlands`), so two
    organizations with one name can be told apart. Clearing the field returns to the tree as
    it was left. The client sends a term only once it has **at least 2 characters** after
    trimming, and only after typing has paused for **300 ms** (open question 2). A newer
    term's hits are never overwritten by an older term's answer arriving late. Hits show the
    first page only (`Take = 50`). When `TotalCount` exceeds it, a line under the list says
    "Refine your search to see more." There is no "Show more" for hits (open question 3).

11. **The hit list takes the same keys as the tree**, apart from the ones that expand and
    collapse. `OrganizationSearch.HandleKey` decides them (rule 17):

    | Key | Does |
    |---|---|
    | ArrowDown | from the search field, focus the first hit; in the list, the next hit, staying put on the last |
    | ArrowUp | focus the previous hit; on the first hit, return focus to the field |
    | Home / End | focus the first / last hit |
    | Enter | choose the focused hit |
    | Esc | close the dialog |

    The same navigation keys are kept from scrolling the list (rule 18).

### Switching

12. **Choosing an organization switches immediately** (user decision 3). A click or Enter on a
    tree node or a search hit calls `AuthState.SwitchOrganizationAsync(organizationId)`. That
    sends `POST auth/active-organization` with `{ organizationId }` on the `bff` client:
    - **204**: the switcher reloads the current page with
      `NavigationManager.Refresh(forceReload: true)`. The next load reads the new organization
      through `RefreshAsync`, and every page fetches its data again.
    - **404**, the organization is no longer within reach: the dialog stays open and shows
      "That organization is no longer available to you." Nothing is switched.
    - **409**, a concurrent change to the user: the dialog stays open and shows "Your
      organizations changed at the same time. Try again." Nothing is switched.
    - **401**: the token is forgotten and the state becomes `SignedOut`, per the token rule in
      `05-BFF-Topology.md`. `AuthGate` then sends the browser to sign-in.
    - **403**, the user has no membership left in the application, or the request names no
      application: `SwitchOrganizationAsync` calls `RefreshAsync`. That finds no active
      organization and sets `NoAccess`, and `AuthGate` sends the browser to `/no-access`
      (open question 12). The token is kept.
    - anything else, including the network: "The organization could not be switched." The
      token is kept.

    `SwitchOrganizationAsync` returns the message to show, or `null` on success and on 403,
    the way `ChangePasswordAsync` does. Until its answer arrives, choosing again does nothing.

    **Every other tab reloads too** (open question 9). Tabs of one browser share one session
    token, and so one session (`05-BFF-Topology.md`). After a switch the service already
    treats every tab as standing in the new organization. A tab still showing the old one
    would let somebody act in an organization other than the one on the screen.

    On a 204, before it returns, `SwitchOrganizationAsync` calls
    `IActiveOrganizationBroadcast.Announce(organizationId)`:
    - `LocalStorageActiveOrganizationBroadcast` writes `lumini.activeOrganization` in
      `localStorage`, holding the organization id and the instant from `TimeProvider`. The
      instant makes every announcement a change, even when the same organization is announced
      twice.
    - Every other tab of the origin receives the browser's `storage` event for that key and
      reloads itself (rule 18).
    - The tab that switched receives no event for its own write. It reloads by rule 12 alone.

    Nothing is announced on any failure.

13. **Choosing the organization already active closes the dialog** and sends nothing.

### Reusable components

14. **`Components/Dialog.razor`** is a modal with no knowledge of organizations. Parameters:
    `IsOpen`, `Title`, `OnClose`, `ChildContent`. It renders a backdrop and a panel with
    `role="dialog"`, `aria-modal="true"` and `aria-labelledby` pointing at the title. It
    closes on Esc, on a click on the backdrop, and on its close button, and in every case it
    calls `OnClose`.

    **While it is open, Tab and Shift+Tab cycle only through the focusable elements inside
    the panel. When it closes, focus returns to the element that had it before it opened.**
    Blazor can do neither: it cannot read `document.activeElement`, and it cannot list an
    element's focusable descendants. Both therefore belong to our script (rule 18, open
    question 5).

15. **`Components/TreeView.razor`** is a generic tree (`@typeparam TItem`) with no knowledge
    of organizations. It renders a `TreeModel<TItem>`, takes an `ItemTemplate` for a node's
    content and an `OnChoose` callback, and maps key presses to
    `TreeModel<TItem>.HandleKeyAsync`. All behaviour lives in the model (rule 16), so the
    component holds no decision a test would need to reach.

16. **`Components/TreeModel<TItem>`** holds the tree's state and every rule in rules 7 to 9.
    It is plain C#, with no Blazor types, which is what makes it unit-testable:
    - nodes (`TreeNode<TItem>`: the item, parent, loaded children, `IsExpanded`,
      `HasChildren`, `HasMore`, `IsLoading`, `Error`), `Visible` (the flattened visible
      order), `Focused`, `Selected`, and a tree-level `Error` for roots that failed;
    - `OpenAsync(revealKey)`, which runs rule 8, fallbacks included, and `ExpandAsync`,
      `Collapse` and `LoadMoreAsync` (rule 7);
    - `HandleKeyAsync(string key)`, taking the DOM `KeyboardEvent.key` names in rule 9 except
      Esc, which belongs to the dialog. It returns whether the key was handled. Enter raises
      `Chosen` with the focused item;
    - everything comes from an `ITreeSource<TItem>`, where `TItem : class`. It has four
      members:
      - `string KeyOf(TItem)`: the identity used for selection, focus and the no-duplicates
        rule;
      - `bool HasChildren(TItem)`: whether a node gets an expander, known before any child is
        loaded (rule 7). Added while implementing: the model cannot show an expander from an
        item it cannot read;
      - `ChildrenAsync(TItem? parent, int skip, TItem? include, CancellationToken)`: one page
        of a node's children, or of the roots when there is no node, as a `TreePage<TItem>`
        (the items, and whether more follow);
      - `PathAsync(string key, CancellationToken)`: the path from a root down to the key.

      A source signals failure by throwing. When a node's children fail to load, the node
      stays collapsed, its `Error` is set, and the tree shows "Could not load." on that
      node's row. Expanding it again retries. Collapsing a node that holds the cursor below it
      moves the cursor up to the node, so the cursor never rests on a hidden node.

17. **`Organizations/ReachableOrganizationTreeSource`** is the one organization-specific
    `ITreeSource<OrganizationNodeDto>`. It is backed by `IUserApi`
    (`GetReachableOrganizationChildrenAsync`, `GetReachableOrganizationPathAsync`). It keys a
    node by its id, and throws when the service answers with a failure.

    **`Organizations/OrganizationSearch`** runs the search in rule 10 through
    `IUserApi.SearchReachableOrganizationsAsync`. It owns:
    - the minimum length;
    - whether more hits exist than are shown;
    - the rule that a stale answer is dropped;
    - the keys of rule 11, through `HandleKey(string key)`, with `FocusedHit`, `FocusField`
      and `Chosen`.

    The pause before a term is sent belongs to the component, because it needs a timer.

### Our own script

18. **Three small ES modules in `Platform.Web/wwwroot/js/`.** They are imported on demand
    through `IJSRuntime.InvokeAsync<IJSObjectReference>("import", ...)`, which is JavaScript
    isolation, so `index.html` gains no `<script>` tag (open question 5).

    They are the Web client's first script of its own. `CLAUDE.md`'s rule against
    third-party script allows them, because we build them and serve them from the BFF's
    origin. No package and no CDN is added.
    - `dialog.js`: on open, remembers `document.activeElement` and keeps Tab and Shift+Tab
      cycling inside the panel. On close, it stops and focuses the remembered element again
      (rule 14).
    - `navigation-keys.js`: on one element, calls `preventDefault` for ArrowUp, ArrowDown,
      ArrowLeft, ArrowRight, Home and End, and for nothing else. The Blazor handler still
      receives the event. `TreeView` and the search hit list use it (rules 9 and 11).
    - `active-organization.js`: listens for the `storage` event on
      `lumini.activeOrganization` and reloads the page when it arrives (rule 12). `MainLayout`
      starts it after its first render, so only a tab showing the working application
      listens.

    Each module exposes a function that returns a handle with a `dispose`. The component that
    imported it disposes the handle along with itself, so no listener outlives its
    component.

## Out of scope

- **Replacing the flat organization `<select>`s** on `Organizations`, `Roles` and
  `Applications` with `TreeView` (user decision 5). This is left for the page rework
  `11-Authentication-and-Authorization.md` already names.
- **Filtering lists by the active organization, and creates defaulting to it.** These are
  still pending in `11-Authentication-and-Authorization.md` and are unchanged here. Reloading
  after a switch (rule 12) refetches every page, but no page's query changes, so a list shows
  what it showed before.
- **Removing `GetReachableOrganizationsQuery`.** After this change nothing in the repository
  calls it, but it is a published contract, so it stays (open question 6).
- **A page that administers memberships.** Still the separate item in
  `11-Authentication-and-Authorization.md`.
- **Rendering tests of the Razor components** (bUnit or similar), **and tests of the
  JavaScript modules.** Neither bUnit nor a JavaScript test runner is in the toolchain
  (`08-Testing-Strategy.md`), and adding either is a decision of its own. The components and
  modules are kept free of decisions (rules 15 to 18), so nothing untested lives in them.
- **Keeping other devices in step.** Each device has its own session, and so its own active
  organization (`05-BFF-Topology.md`). A switch on one device is right not to move another.
- **Any BFF change.** The new reads sit on the `users` resource, which the BFF already
  proxies (`customer-users`, `/api/users/{**catch-all}`). The switch uses the existing
  `POST /auth/active-organization`.

## Contracts

`Customer.Sdk`, new unless marked:

```
Organizations/OrganizationNodeDto.cs
/// One node of the caller's reach. ParentId is null at the edge of reach. HasChildren: whether
/// it has any child. Every child of a reached organization is itself reached, because reach
/// is closed under descendants.
public record OrganizationNodeDto(Guid Id, string Name, int Level, Guid? ParentId, bool HasChildren);

Organizations/OrganizationSearchHitDto.cs
/// A search hit and the names of its reached ancestors, top-down, excluding itself.
public record OrganizationSearchHitDto(Guid Id, string Name, int Level, IReadOnlyList<string> Path);

Users/Queries/
[NoPermissionRequired]
GetReachableOrganizationChildrenQuery : IPaginatedQuery<OrganizationNodeDto>
    { Guid? ParentId; Guid? Include; int Skip; int Take = 50 }
[NoPermissionRequired]
GetReachableOrganizationPathQuery : IQuery<List<OrganizationNodeDto>>
    { Guid OrganizationId }
[NoPermissionRequired]
SearchReachableOrganizationsQuery : IPaginatedQuery<OrganizationSearchHitDto>
    { string? Search; int Skip; int Take = 50 }
```

Behaviour of the three handlers (`Customer.Application/Users/`: `GetReachableOrganizationChildren`,
`GetReachableOrganizationPath`, `SearchReachableOrganizations`). All three filter through
`ICallerScope.ReachableOrganizationsAsync`, as `GetReachableOrganizations` does. They answer
whatever the caller's grants are, for the reason archived 006 open question 10 gives: reach is
navigation, not a grant.

- **Children**, with no `ParentId`: the roots of reach (rule 6), ordered by level, then name.
  With a `ParentId` inside reach: its depth-1 descendants from `OrganizationClosures`,
  ordered by name. With a `ParentId` outside reach, or one that does not exist:
  **`NotFoundException`**. This is the by-id rule in *Scoping what is read*: saying that
  something exists but is out of reach would answer the question the refusal declines.
- **`Include`** (open question 11): when it names one of the organizations being listed,
  at position `p` in the whole ordered list, the page is extended to end at it. The handler
  answers `Take = max(Take, p - Skip + 1)` items from `Skip`, and reports the `Take` it used.
  So the answer is always a prefix from `Skip`, never a window in the middle, and the client
  pages on from `Skip + Items.Count` as usual.
  - When `Include` is not among them - outside reach, unknown, or a child of another parent -
    it is ignored and the page is the usual one. Ignoring it tells the caller nothing about
    whether the id exists.
  - The extension has no ceiling. A node that sorts at position 800 costs an 800-row answer,
    once per opening. That is accepted because such a list is rare.
- **Path**: the reached ancestors of `OrganizationId` and the organization itself, top-down,
  from the root of reach that holds it. It stops at the edge of reach, so it names no
  organization outside reach. For an organization outside reach, or one that does not exist:
  `NotFoundException`.
- **Search**: a blank or whitespace `Search` answers an empty page. Otherwise it returns the
  reached organizations whose name contains the trimmed term, ignoring case, ordered by
  level, then name. Written as `Name.ToLower().Contains(term.ToLower())`, which Npgsql
  translates to `lower(name) LIKE`. It stays evaluable over the in-memory `IReadDb` the tests
  use, and `EF.Functions.ILike` would not be.
- `ParentId` and `Path` use the same edge-of-reach rule as `GetReachableOrganizations`. An
  ancestor outside reach is never named.

`IUserApi` / `UserEndpoints`:

| Constant | Route | Method |
|---|---|---|
| `ReachableOrganizationChildren = "/me/organizations/children"` | `GET /api/users/me/organizations/children?parentId=&skip=&take=` | `GetReachableOrganizationChildrenAsync([Query] GetReachableOrganizationChildrenQuery)` |
| `ReachableOrganizationPath = "/me/organizations/{organizationId}/path"` | `GET /api/users/me/organizations/{organizationId}/path` | `GetReachableOrganizationPathAsync(Guid organizationId)` |
| `ReachableOrganizationSearch = "/me/organizations/search"` | `GET /api/users/me/organizations/search?search=&skip=&take=` | `SearchReachableOrganizationsAsync([Query] SearchReachableOrganizationsQuery)` |

These are mapped in `Customer.Api/Endpoints/Users.cs` with `MediateGet`, next to
`ReachableOrganizations`. The literal segments `children` and `search` outrank
`{organizationId}`. `HttpDataBinder` already binds a nullable `Guid` and a `string` from the
query string.

Changed:

| Type | Change |
|---|---|
| `CurrentUserDto` (`Users/`) | gains `string? ActiveOrganizationName`, placed after `ActiveOrganizationId` (rule 1) |

The Web client's new internal types, none of them a contract: `IActiveOrganizationBroadcast`
and `LocalStorageActiveOrganizationBroadcast` in `Auth/`; `Dialog`, `TreeView`,
`TreeModel<TItem>`, `TreeNode<TItem>`, `ITreeSource<TItem>` and `TreePage<TItem>` in
`Components/`; `OrganizationSwitcher`, `ReachableOrganizationTreeSource` and
`OrganizationSearch` in `Organizations/`; the three modules in `wwwroot/js/`. `AuthState`'s
constructor gains `IActiveOrganizationBroadcast`. The broadcast, not `AuthState`, takes
`TimeProvider`, registered as `TimeProvider.System` in `Program.cs`.

The name goes on `CurrentUserDto`, rather than the client reading it from the path query on
every load, so that the name shown and the id the gate uses come from one answer.

Browser-facing BFF surface: unchanged.

Compatibility. `Platform.Web` ships in the BFF's image, and `Customer` ships in its own.
- A new Web against an old Customer: `ActiveOrganizationName` deserializes as `null`, and the
  switcher shows no name. The three new routes answer 404, so the dialog cannot load.
- An old Web against a new Customer ignores the extra member and the new routes.

**Customer first, the BFF straight after**, as for spec 006. The window is cosmetic: nobody is
locked out, and no session is touched.

## Domain

No aggregate, invariant or domain event changes. Reach is decided by `User.Reaches` and
`ICallerScope.ReachableOrganizationsAsync`, and this change only reads it. **No migration.**

Search scans reached organizations by `lower(name)` without an index. Reach is bounded by the
organization tree, and an expression index is a persistence-shape change that no measurement
asks for yet.

Architecture docs amended at merge:

- `11-Authentication-and-Authorization.md`, *Memberships and the active organization*:
  - rule 6 names the three new reads beside `GetReachableOrganizationsQuery`;
  - *Scoping what is read* lists the three new handlers as filtering by reach;
  - the switcher's pending line under *What is not here* goes, and the memberships page stays.
- `05-BFF-Topology.md`: the Web client's switcher, the reload after a switch in this tab and
  in every other one, the `Components/` folder of our own UI components, and the first
  scripts of our own: isolated modules in `wwwroot/js/`, no `<script>` tag, no package.
- `08-Testing-Strategy.md`: `Kmg.Lumini.Platform.Web.UnitTests` also covers the tree and
  search models.

## Acceptance

Tests that change because a signature does, keeping their names and assertions:
- `AuthStateTests`:
  - `UserWithAccess` constructs `CurrentUserDto`, which gains a member;
  - `Create` constructs `AuthState`, which gains `IActiveOrganizationBroadcast`.

Nothing else in `test/` constructs either type. `GetCurrentTests` only reads the DTO, and its
one production construction is `GetCurrent.cs`.

`ContractDeclarationTests` (`EveryContract_DeclaresExactlyOnePermissionDecision`,
`EveryContract_IsActuallyChecked`) cover the three new contracts without new names, and must
stay green.

No new test project. None of these tests needs I/O:
- The Customer handlers run over the in-memory `IReadDb` fixtures that
  `GetReachableOrganizationsTests` uses, extended with a deeper tree and a nested membership.
- The Web tests fake `ITreeSource`, script `IUserApi` with NSubstitute, and script the BFF
  with `AuthStateTests`' `ScriptedBff`. `IActiveOrganizationBroadcast` is a substitute, and
  `TimeProvider` a substitute returning a fixed instant.
- A late answer is ordered with `TaskCompletionSource`, not with a clock.

```
Kmg.Lumini.Customer.Application.UnitTests
- GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationsName
- GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganizationName
- GetReachableOrganizationChildren_WithNoParent_ReturnsTheRootsOfReach
- GetReachableOrganizationChildren_WithNoParent_CollapsesAMembershipNestedInAnother
- GetReachableOrganizationChildren_WithNoParent_OrdersByLevelThenName
- GetReachableOrganizationChildren_WithNoParent_AnswersTheRootsWithNoParent
- GetReachableOrganizationChildren_ForAReachedParent_ReturnsItsDirectChildrenByName
- GetReachableOrganizationChildren_MarksWhetherEachNodeHasChildren
- GetReachableOrganizationChildren_PagesBySkipAndTake
- GetReachableOrganizationChildren_WithAnIncludedChildBeyondThePage_ExtendsThePageToIt
- GetReachableOrganizationChildren_WithAnIncludedChildWithinThePage_ReturnsTheUsualPage
- GetReachableOrganizationChildren_WithAnIncludedIdThatIsNotAChild_ReturnsTheUsualPage
- GetReachableOrganizationChildren_WithAnIncludedRootBeyondThePage_ExtendsThePageToIt
- GetReachableOrganizationChildren_ForAParentOutsideReach_ThrowsNotFound
- GetReachableOrganizationChildren_ForAnUnknownParent_ThrowsNotFound
- GetReachableOrganizationChildren_ExcludesOrganizationsReachedOnlyInAnotherApplication
- GetReachableOrganizationChildren_WithNoMembership_ReturnsEmpty
- GetReachableOrganizationChildren_WithNoGrants_StillAnswers
- GetReachableOrganizationPath_ForAReachedOrganization_ReturnsItsPathTopDown
- GetReachableOrganizationPath_StopsAtTheEdgeOfReach
- GetReachableOrganizationPath_ForARootOfReach_ReturnsOnlyItself
- GetReachableOrganizationPath_ForAnOrganizationOutsideReach_ThrowsNotFound
- GetReachableOrganizationPath_ForAnUnknownOrganization_ThrowsNotFound
- SearchReachableOrganizations_MatchesANameFragmentIgnoringCase
- SearchReachableOrganizations_ExcludesMatchesOutsideReach
- SearchReachableOrganizations_ReturnsEachHitWithItsPathInsideReach
- SearchReachableOrganizations_WithABlankTerm_ReturnsEmpty
- SearchReachableOrganizations_OrdersByLevelThenName
- SearchReachableOrganizations_PagesBySkipAndTake

Kmg.Lumini.Platform.Web.UnitTests
- AuthState_RefreshAsync_WhenReady_KeepsTheActiveOrganization
- AuthState_RefreshAsync_WhenNoAccess_ClearsTheActiveOrganization
- AuthState_RefreshAsync_WhenSignedOut_ClearsTheActiveOrganization
- AuthState_SwitchOrganizationAsync_WhenAccepted_PostsTheOrganizationAndReturnsNoMessage
- AuthState_SwitchOrganizationAsync_WhenNotFound_SaysItIsNoLongerAvailable
- AuthState_SwitchOrganizationAsync_WhenConflict_SaysToTryAgain
- AuthState_SwitchOrganizationAsync_WhenRefused_KeepsTheActiveOrganization
- AuthState_SwitchOrganizationAsync_WhenUnauthorized_ForgetsTheTokenAndSignsOut
- AuthState_SwitchOrganizationAsync_OnAnyOtherFailure_KeepsTheTokenAndSaysItFailed
- AuthState_SwitchOrganizationAsync_WhenForbidden_RefreshesToNoAccess
- AuthState_SwitchOrganizationAsync_WhenAccepted_AnnouncesTheOrganization
- AuthState_SwitchOrganizationAsync_WhenRefused_AnnouncesNothing
- LocalStorageActiveOrganizationBroadcast_Announce_WritesTheOrganizationAndTheInstant
- TreeModel_OpenAsync_WithNothingToReveal_ShowsTheRootsCollapsed
- TreeModel_ExpandAsync_LoadsTheChildrenOnce
- TreeModel_ExpandAsync_OnALeaf_AsksNothing
- TreeModel_ExpandAsync_WhenLoadingFails_StaysCollapsedWithAnError
- TreeModel_ExpandAsync_AfterAFailure_Retries
- TreeModel_Collapse_HidesTheDescendantsAndKeepsThemLoaded
- TreeModel_HasMore_WhenChildrenExceedAPage_IsTrue
- TreeModel_LoadMoreAsync_AppendsTheNextPage
- TreeModel_LoadMoreAsync_SkipsNodesAlreadyLoaded
- TreeModel_OpenAsync_ExpandsEveryAncestorAndSelectsAndFocusesTheTarget
- TreeModel_OpenAsync_LeavesOtherBranchesCollapsed
- TreeModel_OpenAsync_AsksEachLevelToIncludeTheNextNodeOnThePath
- TreeModel_OpenAsync_WhenThePathFails_ShowsTheRootsWithNothingSelectedAndFocusesTheFirst
- TreeModel_OpenAsync_WhenTheRootsFail_ReportsTheErrorForTheTree
- TreeModel_OpenAsync_AfterTheRootsFailed_Retries
- TreeModel_HandleKeyAsync_ArrowDown_FocusesTheNextVisibleNode
- TreeModel_HandleKeyAsync_ArrowDownOnTheLastVisibleNode_StaysPut
- TreeModel_HandleKeyAsync_ArrowUp_FocusesThePreviousVisibleNode
- TreeModel_HandleKeyAsync_ArrowUpOnTheFirstVisibleNode_StaysPut
- TreeModel_HandleKeyAsync_ArrowRightOnACollapsedNodeWithChildren_ExpandsIt
- TreeModel_HandleKeyAsync_ArrowRightOnAnExpandedNode_FocusesItsFirstChild
- TreeModel_HandleKeyAsync_ArrowRightOnALeaf_DoesNothing
- TreeModel_HandleKeyAsync_ArrowLeftOnAnExpandedNode_CollapsesIt
- TreeModel_HandleKeyAsync_ArrowLeftOnACollapsedNode_FocusesItsParent
- TreeModel_HandleKeyAsync_ArrowLeftOnARoot_DoesNothing
- TreeModel_HandleKeyAsync_Home_FocusesTheFirstVisibleNode
- TreeModel_HandleKeyAsync_End_FocusesTheLastVisibleNode
- TreeModel_HandleKeyAsync_Enter_ChoosesTheFocusedNode
- TreeModel_HandleKeyAsync_MovingFocus_LeavesTheSelection
- TreeModel_HandleKeyAsync_AnUnknownKey_IsNotHandled
- ReachableOrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheRootsOfReach
- ReachableOrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip
- ReachableOrganizationTreeSource_ChildrenAsync_PassesTheIncludedNode
- ReachableOrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws
- ReachableOrganizationTreeSource_PathAsync_ReturnsTheServicesPath
- ReachableOrganizationTreeSource_PathAsync_WhenTheServiceRefuses_Throws
- OrganizationSearch_SearchAsync_BelowTheMinimumLength_AsksNothingAndClearsTheHits
- OrganizationSearch_SearchAsync_ReturnsTheServicesHits
- OrganizationSearch_SearchAsync_WhenAnOlderAnswerArrivesLast_KeepsTheNewerHits
- OrganizationSearch_SearchAsync_WhenTheTotalExceedsThePage_SaysThereAreMore
- OrganizationSearch_SearchAsync_WhenTheTotalFitsThePage_SaysNoMore
- OrganizationSearch_Clear_EndsTheSearch
- OrganizationSearch_HandleKey_ArrowDownFromTheField_FocusesTheFirstHit
- OrganizationSearch_HandleKey_ArrowDownOnTheLastHit_StaysPut
- OrganizationSearch_HandleKey_ArrowUpOnTheFirstHit_ReturnsFocusToTheField
- OrganizationSearch_HandleKey_HomeAndEnd_FocusTheFirstAndLastHit
- OrganizationSearch_HandleKey_Enter_ChoosesTheFocusedHit
- OrganizationSearch_HandleKey_WithNoHits_IsNotHandled
```

Rules with no unit test, stated so they are not mistaken for covered. All of them are
rendering, browser behaviour or wiring:

- rules 3 to 5: placement under the title, visibility on mobile, the chevron, truncation and
  the `title`, and rendering only while `Ready`;
- rule 12's reload through `NavigationManager.Refresh(forceReload: true)`, the dialog staying
  open with the message, and a second choice being ignored while one is in flight;
- rule 13: choosing the active organization closes the dialog without a request;
- rule 5: every opening creating a new `TreeModel` and `OrganizationSearch` and clearing
  the field;
- rule 14: the dialog closing on Esc, on the backdrop and on its button;
- rule 18: the three modules - Tab kept inside the dialog and focus returned, the
  navigation keys kept from scrolling and no other key, and another tab reloading on the
  `storage` event - and their disposal;
- rule 15: `TreeView`'s mapping of `KeyboardEventArgs.Key` to `HandleKeyAsync`, and the ARIA
  roles, `aria-*` attributes and roving `tabindex`;
- rules 10 and 11: the pause before a search is sent, and focus physically moving where
  `OrganizationSearch` says it is;
- that the three new routes are mapped and reachable through the BFF's `users` proxy route.
  This waits for the integration tier (`08-Testing-Strategy.md`).

## Plan

The order is inside out: the Customer service first, then the Web client from its state
outwards to the screen, then the architecture.

**Contract slices.** A slice that adds a contract carries three things in one commit: the
`*.Sdk` type, its handler and its `*.Api` mapping. The handler cannot compile without the
contract, and a contract with no mapping is dead code. There is no Domain slice, because no
aggregate changes. There is no Infrastructure slice, because nothing is persisted.

**The Web client has five layers**, and each rests only on the ones before it:
1. `AuthState`, which knows where the user stands and moves them;
2. the plain-C# models (`TreeModel`, `OrganizationSearch`) and the source that feeds the
   tree;
3. the scripts together with the component that owns each one (`Dialog`, `TreeView`);
4. the switcher that puts everything together in `NavMenu`, with the other-tab listener in
   `MainLayout`;
5. the architecture docs.

A model is tested before any component renders it. Nothing on screen calls a new
route before task 16, so tasks 6 to 15 ship behaviour that is tested but not yet visible.

1. **Customer:** the name of the active organization; the tree's three reads (children,
   then `Include`, then the path); search.
2. **Web state:** `AuthState` keeps the active organization, switches it, and announces the
   switch.
3. **Web models:** the tree's loading and opening, its keyboard, the organization source,
   the search and the search's keyboard.
4. **Web components and script:** the dialog, the tree view, the switcher and the other-tab
   reload.
5. **The architecture** describes what was built.

Flags:

- **Migrations:** none.
- **Published SDK contracts:**
  - changed in task 1: `CurrentUserDto` gains `ActiveOrganizationName`. That breaks the
    positional constructor, so the one construction in `test/` is updated in the same task;
  - added in tasks 2, 4 and 5; extended in task 3 (`Include`, a new optional member).

  The BFF and the Web client, the only consumers, move in the same PR.
- **Deployment order:** **Customer first, the BFF straight after**, for the release as a
  whole (*Contracts*, compatibility).
  - It is forced by task 16: from there the Web client calls the routes of tasks 2 to 5.
  - Against an old Customer, those routes answer 404, the dialog cannot load, and the
    switcher shows no name, because of task 1.
  - Nobody is locked out in either order.

## Tasks

- [x] 1. **Contract, deploy order.** The current user answers the name of the organization they stand in. `CurrentUserDto.ActiveOrganizationName` after `ActiveOrganizationId`; `GetCurrent` reads it from `IReadDb.Organizations` for the id the scope resolved (rule 1); `AuthStateTests.UserWithAccess` gains the argument. Tests: `GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationsName`, `GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganizationName`.
- [x] 2. **Contract.** A user can list the roots of their reach and a reached node's children, one page at a time. `OrganizationNodeDto`, `GetReachableOrganizationChildrenQuery` (`ParentId`, `Skip`, `Take`), `UserEndpoints.ReachableOrganizationChildren`, `IUserApi.GetReachableOrganizationChildrenAsync`, the `MediateGet` mapping, handler `Users/GetReachableOrganizationChildren` (rule 6, *Contracts*); a shared test fixture, `ReachFixture`, with a deeper tree and a nested membership (`GetReachableOrganizationsTests` keeps its own). Tests: `GetReachableOrganizationChildren_WithNoParent_ReturnsTheRootsOfReach`, `GetReachableOrganizationChildren_WithNoParent_CollapsesAMembershipNestedInAnother`, `GetReachableOrganizationChildren_WithNoParent_OrdersByLevelThenName`, `GetReachableOrganizationChildren_WithNoParent_AnswersTheRootsWithNoParent`, `GetReachableOrganizationChildren_ForAReachedParent_ReturnsItsDirectChildrenByName`, `GetReachableOrganizationChildren_MarksWhetherEachNodeHasChildren`, `GetReachableOrganizationChildren_PagesBySkipAndTake`, `GetReachableOrganizationChildren_ForAParentOutsideReach_ThrowsNotFound`, `GetReachableOrganizationChildren_ForAnUnknownParent_ThrowsNotFound`, `GetReachableOrganizationChildren_ExcludesOrganizationsReachedOnlyInAnotherApplication`, `GetReachableOrganizationChildren_WithNoMembership_ReturnsEmpty`, `GetReachableOrganizationChildren_WithNoGrants_StillAnswers`.
- [x] 3. **Contract.** A page of children can be extended to include a named node. `GetReachableOrganizationChildrenQuery.Include`; the handler extends `Take` to reach it and ignores an id that is not among those listed (*Contracts*, open question 11). Tests: `GetReachableOrganizationChildren_WithAnIncludedChildBeyondThePage_ExtendsThePageToIt`, `GetReachableOrganizationChildren_WithAnIncludedChildWithinThePage_ReturnsTheUsualPage`, `GetReachableOrganizationChildren_WithAnIncludedIdThatIsNotAChild_ReturnsTheUsualPage`, `GetReachableOrganizationChildren_WithAnIncludedRootBeyondThePage_ExtendsThePageToIt`.
- [x] 4. **Contract.** A user can read the path inside their reach down to a reached organization. `GetReachableOrganizationPathQuery`, `UserEndpoints.ReachableOrganizationPath`, `IUserApi.GetReachableOrganizationPathAsync`, the mapping, handler `Users/GetReachableOrganizationPath` (*Contracts*). Tests: `GetReachableOrganizationPath_ForAReachedOrganization_ReturnsItsPathTopDown`, `GetReachableOrganizationPath_StopsAtTheEdgeOfReach`, `GetReachableOrganizationPath_ForARootOfReach_ReturnsOnlyItself`, `GetReachableOrganizationPath_ForAnOrganizationOutsideReach_ThrowsNotFound`, `GetReachableOrganizationPath_ForAnUnknownOrganization_ThrowsNotFound`.
- [x] 5. **Contract.** A user can search their reach by a fragment of a name. `OrganizationSearchHitDto`, `SearchReachableOrganizationsQuery`, `UserEndpoints.ReachableOrganizationSearch`, `IUserApi.SearchReachableOrganizationsAsync`, the mapping, handler `Users/SearchReachableOrganizations` (rule 10, *Contracts*). Tests: `SearchReachableOrganizations_MatchesANameFragmentIgnoringCase`, `SearchReachableOrganizations_ExcludesMatchesOutsideReach`, `SearchReachableOrganizations_ReturnsEachHitWithItsPathInsideReach`, `SearchReachableOrganizations_WithABlankTerm_ReturnsEmpty`, `SearchReachableOrganizations_OrdersByLevelThenName`, `SearchReachableOrganizations_PagesBySkipAndTake`.
- [x] 6. The client keeps where the user stands. `AuthState.ActiveOrganizationId` and `ActiveOrganizationName`, set on `Ready` and cleared otherwise through `Set` (rule 2). Tests: `AuthState_RefreshAsync_WhenReady_KeepsTheActiveOrganization`, `AuthState_RefreshAsync_WhenNoAccess_ClearsTheActiveOrganization`, `AuthState_RefreshAsync_WhenSignedOut_ClearsTheActiveOrganization`.
- [x] 7. The client can switch the active organization and says why when it cannot. `AuthState.SwitchOrganizationAsync` on `POST auth/active-organization`: `null` on 204, the 404, 409 and fallback messages, the token rule on 401, `RefreshAsync` on 403 (rule 12). Tests: `AuthState_SwitchOrganizationAsync_WhenAccepted_PostsTheOrganizationAndReturnsNoMessage`, `AuthState_SwitchOrganizationAsync_WhenNotFound_SaysItIsNoLongerAvailable`, `AuthState_SwitchOrganizationAsync_WhenConflict_SaysToTryAgain`, `AuthState_SwitchOrganizationAsync_WhenRefused_KeepsTheActiveOrganization`, `AuthState_SwitchOrganizationAsync_WhenUnauthorized_ForgetsTheTokenAndSignsOut`, `AuthState_SwitchOrganizationAsync_OnAnyOtherFailure_KeepsTheTokenAndSaysItFailed`, `AuthState_SwitchOrganizationAsync_WhenForbidden_RefreshesToNoAccess`.
- [x] 8. A switch is announced to the browser's other tabs. `IActiveOrganizationBroadcast`, `LocalStorageActiveOrganizationBroadcast` writing `lumini.activeOrganization` with the id and the `TimeProvider` instant; `AuthState` takes it and announces only on a 204; `Program.cs` registers both and `TimeProvider.System`; `AuthStateTests.Create` passes a substitute (rule 12). Tests: `AuthState_SwitchOrganizationAsync_WhenAccepted_AnnouncesTheOrganization`, `AuthState_SwitchOrganizationAsync_WhenRefused_AnnouncesNothing`, `LocalStorageActiveOrganizationBroadcast_Announce_WritesTheOrganizationAndTheInstant`.
- [x] 9. A generic tree model loads lazily and opens on a revealed path. `Components/ITreeSource<TItem>`, `TreePage<TItem>`, `TreeNode<TItem>`, `TreeModel<TItem>` with `OpenAsync`, `ExpandAsync`, `Collapse`, `LoadMoreAsync`, `Visible`, `Focused`, `Selected` and both `Error`s (rules 7, 8, 16). Tests: `TreeModel_OpenAsync_WithNothingToReveal_ShowsTheRootsCollapsed`, `TreeModel_ExpandAsync_LoadsTheChildrenOnce`, `TreeModel_ExpandAsync_OnALeaf_AsksNothing`, `TreeModel_ExpandAsync_WhenLoadingFails_StaysCollapsedWithAnError`, `TreeModel_ExpandAsync_AfterAFailure_Retries`, `TreeModel_Collapse_HidesTheDescendantsAndKeepsThemLoaded`, `TreeModel_HasMore_WhenChildrenExceedAPage_IsTrue`, `TreeModel_LoadMoreAsync_AppendsTheNextPage`, `TreeModel_LoadMoreAsync_SkipsNodesAlreadyLoaded`, `TreeModel_OpenAsync_ExpandsEveryAncestorAndSelectsAndFocusesTheTarget`, `TreeModel_OpenAsync_LeavesOtherBranchesCollapsed`, `TreeModel_OpenAsync_AsksEachLevelToIncludeTheNextNodeOnThePath`, `TreeModel_OpenAsync_WhenThePathFails_ShowsTheRootsWithNothingSelectedAndFocusesTheFirst`, `TreeModel_OpenAsync_WhenTheRootsFail_ReportsTheErrorForTheTree`, `TreeModel_OpenAsync_AfterTheRootsFailed_Retries`.
- [x] 10. The tree model answers the WAI-ARIA tree keys. `TreeModel.HandleKeyAsync` and `Chosen` (rule 9). Tests: `TreeModel_HandleKeyAsync_ArrowDown_FocusesTheNextVisibleNode`, `TreeModel_HandleKeyAsync_ArrowDownOnTheLastVisibleNode_StaysPut`, `TreeModel_HandleKeyAsync_ArrowUp_FocusesThePreviousVisibleNode`, `TreeModel_HandleKeyAsync_ArrowUpOnTheFirstVisibleNode_StaysPut`, `TreeModel_HandleKeyAsync_ArrowRightOnACollapsedNodeWithChildren_ExpandsIt`, `TreeModel_HandleKeyAsync_ArrowRightOnAnExpandedNode_FocusesItsFirstChild`, `TreeModel_HandleKeyAsync_ArrowRightOnALeaf_DoesNothing`, `TreeModel_HandleKeyAsync_ArrowLeftOnAnExpandedNode_CollapsesIt`, `TreeModel_HandleKeyAsync_ArrowLeftOnACollapsedNode_FocusesItsParent`, `TreeModel_HandleKeyAsync_ArrowLeftOnARoot_DoesNothing`, `TreeModel_HandleKeyAsync_Home_FocusesTheFirstVisibleNode`, `TreeModel_HandleKeyAsync_End_FocusesTheLastVisibleNode`, `TreeModel_HandleKeyAsync_Enter_ChoosesTheFocusedNode`, `TreeModel_HandleKeyAsync_MovingFocus_LeavesTheSelection`, `TreeModel_HandleKeyAsync_AnUnknownKey_IsNotHandled`.
- [x] 11. The tree is fed from the caller's reach. `Organizations/ReachableOrganizationTreeSource` over `IUserApi`, keyed by id, throwing on a failed `Result` (rule 17). Tests: `ReachableOrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheRootsOfReach`, `ReachableOrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip`, `ReachableOrganizationTreeSource_ChildrenAsync_PassesTheIncludedNode`, `ReachableOrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws`, `ReachableOrganizationTreeSource_PathAsync_ReturnsTheServicesPath`, `ReachableOrganizationTreeSource_PathAsync_WhenTheServiceRefuses_Throws`.
- [x] 12. The client searches the caller's reach. `Organizations/OrganizationSearch`: `SearchAsync` with the 2-character minimum, stale answers dropped, whether more hits exist; `Clear` (rule 10). Tests: `OrganizationSearch_SearchAsync_BelowTheMinimumLength_AsksNothingAndClearsTheHits`, `OrganizationSearch_SearchAsync_ReturnsTheServicesHits`, `OrganizationSearch_SearchAsync_WhenAnOlderAnswerArrivesLast_KeepsTheNewerHits`, `OrganizationSearch_SearchAsync_WhenTheTotalExceedsThePage_SaysThereAreMore`, `OrganizationSearch_SearchAsync_WhenTheTotalFitsThePage_SaysNoMore`, `OrganizationSearch_Clear_EndsTheSearch`.
- [x] 13. The search hits answer the list keys. `OrganizationSearch.HandleKey`, `FocusedHit`, `FocusField` and `Chosen` (rule 11). Tests: `OrganizationSearch_HandleKey_ArrowDownFromTheField_FocusesTheFirstHit`, `OrganizationSearch_HandleKey_ArrowDownOnTheLastHit_StaysPut`, `OrganizationSearch_HandleKey_ArrowUpOnTheFirstHit_ReturnsFocusToTheField`, `OrganizationSearch_HandleKey_HomeAndEnd_FocusTheFirstAndLastHit`, `OrganizationSearch_HandleKey_Enter_ChoosesTheFocusedHit`, `OrganizationSearch_HandleKey_WithNoHits_IsNotHandled`.
- [x] 14. A reusable modal dialog keeps focus inside itself and gives it back. `Components/Dialog.razor` and `wwwroot/js/dialog.js`, imported and disposed by the component (rules 14, 18). Tests: none, a component and a script (*Acceptance*).
- [x] 15. A reusable tree view renders a tree model and takes its keys. `Components/TreeView.razor` with the ARIA roles and roving `tabindex`, and `wwwroot/js/navigation-keys.js` (rules 9, 15, 18). Tests: none, a component and a script (*Acceptance*).
- [x] 16. **Deploy order.** The active organization is shown under the title and can be switched from there, in this tab and every other. `Organizations/OrganizationSwitcher.razor` in `NavMenu`'s top block: the button, the dialog with the search field, the hit list and the tree, a fresh model per opening, the 300 ms pause, the reload, the in-flight guard and the active organization closing it; `wwwroot/js/active-organization.js` started by `MainLayout`; `_Imports.razor` gains `Components` and `Organizations` (rules 3 to 5, 12, 13, 18). Tests: none, components and a script (*Acceptance*).
- [x] 17. The architecture describes the switcher. `11-Authentication-and-Authorization.md` (the three new reads by reach, the switcher's pending line removed), `05-BFF-Topology.md` (the switcher, the reload in every tab, `Components/`, our own isolated modules), `08-Testing-Strategy.md` (the Web test project also covers the tree and search models) (*Domain*). Tests: none, documentation.

## Open questions

**1. How is a search shown: a flat list of hits with their paths, or the tree filtered to
the hits and their ancestors?**

A filtered tree has to load every hit's ancestors, and then the tree the user leaves no
longer matches the one lazily loaded. The flat list costs one query and keeps the tree
untouched underneath.

**Answered: the flat list, each hit with its path inside reach** (rule 10).

**2. How many characters before a search is sent, and how long a pause?**

Nothing in the repo sets a precedent. The server needs no minimum: it answers a blank term
with nothing, and any other term with a bounded page.

**Answered: 2 characters after trimming, and a 300 ms pause** (rule 10).

**3. The page size for children and for hits.**

**Answered: the SDK's usual `Take = 50` for both.** Children get "Show more" (rule 7). Hits
show the first page only, with "Refine your search to see more." when `TotalCount` exceeds it,
and no "Show more" (rule 10).

**4. Does choosing the active organization do anything?**

The alternative, re-posting the same organization, costs a round trip and a reload for no
change.

**Answered: it closes the dialog and sends nothing** (rule 13).

**5. Is the focus kept inside the open dialog, and is a script of our own allowed?**

Without a trap, Tab can leave the dialog for the page behind it. The first answer was
focus-sentinel elements and no script. Review found that the answer does not hold:
- Blazor cannot read `document.activeElement`, so it cannot return focus to where it was;
- a sentinel cannot find the first or last focusable element of arbitrary content;
- `@onkeydown:preventDefault` cannot be set per key, so the tree either lets the arrows
  scroll the panel or blocks Tab as well.

**Answered, replacing the first answer: a small script of our own** (rule 18). It is allowed,
because we build it and serve it ourselves. It lives in isolated modules and adds no
`<script>` tag.

**6. Does `GetReachableOrganizationsQuery` stay?**

After this change nothing in the repository calls it. Removing it breaks a published contract
for no functional gain.

**Answered: it stays.** Its removal is left to whoever next touches reach (*Out of scope*).

**7. Full reload, or a Blazor-level refresh?**

`NavigationManager.Refresh(forceReload: true)` is a real browser reload. It re-runs
`AuthGate`, `RefreshAsync` and every page's `OnInitializedAsync`, at the cost of reloading the
WASM runtime from cache. `Refresh(forceReload: false)` keeps the runtime, but it re-renders
only components whose parameters change, so a page that loaded its data in
`OnInitializedAsync` keeps showing the old organization's data.

**Answered: the full reload** (rule 12).

**8. (Review.) What does a failure while opening show?**

**Answered by the spec author, as review proposed** (rule 8):
- the path failing, including the 404 of an organization that left reach since
  `RefreshAsync`, shows the roots with nothing selected;
- the roots failing shows a message and "Try again".

**9. What do other tabs do after a switch?**

They share the session, so the service already stands them in the new organization while
they still show the old one. The options were:
- accept this and write it down;
- tell the other tabs through the `storage` event;
- recheck on `visibilitychange`, at a request per return to the tab.

**Answered: the `storage` event, and the other tabs reload themselves** (rule 12, rule 18).

**10. What does reopening the dialog show?**

Keeping the tree in memory costs no requests. But it goes stale, and after the user expanded
other branches it breaks user decision 4.

**Answered: every opening starts afresh** (rule 5).

**11. How is the active organization revealed when it sorts beyond the first page of its
siblings?**

The options were:
- the client pages on until it finds the node;
- the server answers the page that holds the node, a window that would need "Show earlier";
- the server extends the page from `Skip` until it holds the node.

**Answered: the server extends the page** (`Include`, *Contracts*). It is one request per
level, the answer stays a prefix, and "Show more" works unchanged.

**12. What does a 403 on a switch do?**

A 403 means the user has no membership left, and every request after it would be refused
too.

**Answered: `RefreshAsync`, which lands on `NoAccess`** and the existing `/no-access` screen
(rule 12).
