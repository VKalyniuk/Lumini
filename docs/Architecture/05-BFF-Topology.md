# Frontend and BFF Topology

## Decision

The web frontend is **Blazor WebAssembly** served behind a **Backend-For-Frontend (BFF)**. The browser talks only to the BFF; internal services are not publicly exposed. Quant's frontend is a Blazor Web App behind a BFF of its own; see *Quant frontend (Blazor Web App)*.

```text
Browser (Blazor WASM)
   │  same-origin, Authorization: Bearer <opaque session token>, over TLS
   ▼
Platform.Bff
   │  • YARP reverse proxy: pass-through routing to services
   │  • bearer session token resolved to a server-side session in the `bff` schema
   │  • handles /auth/* itself: sign-in, sign-out, password and address changes
   │  • mints a short-lived caller token per request; services validate it
   │  • (planned) aggregation endpoints tailored to UI pages
   ▼
Internal services (Access, …)  — not publicly exposed
```

## Rationale

- **Token security** — the caller token stays server-side in the BFF and never reaches the browser. The browser holds an opaque session token in `localStorage`, which script on the page can read. What bounds the damage of a leaked one: the server-side session (30 minutes idle, 12 hours absolute, revocable on sign-out and on any password change), the fact that it resolves nowhere but this BFF, that the server stores only its SHA-256, and that no browser client loads third-party script (`CLAUDE.md`). Platform sets and reads no cookie, so there is no cross-site request for a browser to attach credentials to; Quant's frontend is the one zone that may set cookies, within DEC-16 ([`docs/Quant/spec/07-decisions.md`](../Quant/spec/07-decisions.md)), and sets none yet.
- **Topology hiding** — only the BFF is public, so internal services need no public TLS/CORS and the service map is not exposed.
- **Aggregation** — UI pages that need data from several services make one call to the BFF, which fans out over the fast internal network.

This supersedes the earlier "web clients talk directly to services; BFF only for mobile" stance.

## Sign-in and the session

The BFF is **an application's BFF**, not the platform's: every application gets its own
sign-in form, and `Bff:ApplicationId` in its configuration names the one it serves. Two
exist today: the Platform's and LeadGen's (spec LG-006; *LeadGen frontend*). An application with no form of its own reuses the
platform's, which is a later spec.

- **`Bff:ApplicationId` is checked before the BFF serves.** An absent or empty value is refused
  in `AddBffAuth`, while the host is composed. Then `ApplicationCheck` asks Access, as the service
  `platform` (`GetApplicationExistsQuery`), whether the application exists, through an Access
  client of its own - the BFF's SDK clients carry the person's token. A definite no stops the BFF
  at once, naming the id. Anything that is not an answer - no connection, a timeout, a non-success
  status, the 404 of an Access still on the previous version - is retried every 5 seconds for up
  to 60, then stops the BFF: Access and the BFF roll out independently. See *A service calling on
  its own behalf* in [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md)
  (spec 021).
- **A session belongs to one application.** Signing in to one is not signing in to another;
  the session row carries the application id and a session issued elsewhere is treated as no
  session at all. Crossing between applications without signing in again would need a ticket
  flow, which nothing builds yet.
- **Entering an application is being a member of it.** Sign-in names `Bff:ApplicationId` to
  the service, and a correct password with no membership in it answers **403** with no session
  and no token - distinct from the 401 of a wrong password, because it reveals only that the
  password was right, to somebody who typed it. The client says "You have no access to this
  application."
- **A session stands in an organization.** Sign-in starts it where the service resolved - the
  organization last switched to while still within reach, else the organization of the
  caller's membership in the application - and every caller
  token carries it as `org`, which the service re-checks against reach. It is per session: two
  devices of one person can stand in different organizations; tabs of one browser share one,
  because they share the one token. A session opened before sessions carried an organization
  has none and is placed on the caller's membership.
- **`POST /auth/active-organization` moves it.** `{ organizationId }` answers 204, 401 without a
  session, or the service's own status on refusal. The BFF sends the switch to the unproxied
  `active-organization` resource first and moves the session only once it was accepted, so the
  next caller token carries the new `org`.
- **`POST /auth/invitation` follows an invitation link** (spec 024). `{ token, password }`
  needs no session, is rate-limited by `ConfigureAuth.InvitationPolicy` (sign-in's 20 a minute
  per source address, in a bucket of its own), and calls the unproxied `credentials` resource
  (`AcceptInvitationCommand`). On success it ends every session of the user it names and
  answers 204; otherwise the service's own status (400, 404, 409), or 502 with no answer. Its
  decision lives in `AcceptInvitation`, a class of its own so it is unit-tested;
  `ServiceStatus.PassThrough` is the status pass-through every `/auth` route shares.
  `MustChangePasswordGate` lets it through, since the browser may hold anybody's session.
  Inviting a user is not an `/auth` route: it carries no secret and is proxied
  (`POST /api/users/invitations`). `POST /auth/users/{userId}/password` sets somebody else's
  password and ends all their sessions.
- **`POST /auth/forgot-password` asks for a password-reset link** (spec 025). `{ email }` needs no
  session, touches none, and calls `RequestPasswordResetCommand` on the unproxied `credentials`
  resource. It passes 400 through and answers 502 with no answer, and **204 to everything else** -
  success or refusal, which it logs by status - so the answer never tells who has an account
  (`RequestPasswordReset`).
- **`POST /auth/reset-password` follows a password-reset link.** `{ token, password }` needs no
  session and calls `ResetPasswordCommand`; on success it ends every session of the user it names
  and answers 204, otherwise the service's own status (400, 404, 409), or 502 with no answer
  (`ResetPassword`). Both reset routes are rate-limited by `ConfigureAuth.PasswordResetPolicy`:
  sign-in's numbers, in one bucket the two share. `MustChangePasswordGate` lets both through.
- **Sessions live in a `bff` schema shared by every application's BFF**, so ending somebody's
  sessions is one query rather than a call to every other BFF. See
  [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md).
- **Sliding, 30 minutes idle, 12 hours absolute.** The idle expiry is written only once less
  than half the window is left; the absolute deadline is what stops an actively used stolen
  token from being immortal.
- **The token is 32 random bytes, and only its hash is stored.** Sign-in returns it as
  `{ token, mustChangePassword }`; the `sessions` row keeps `SHA-256(token)` in a unique
  `token_hash` column, and the session id - what revocation and sliding address - never
  leaves the server. A read of the `bff` schema therefore yields nothing that can be
  presented as a session. A missing, malformed or unknown bearer is a request with no
  session, answered as an anonymous one; nothing is written back, and forgetting a dead
  token is the client's job.
- **The client forgets its token only when the BFF says the session is gone:** on sign-out
  (after the request, which must still carry it), on `signedIn: false`, and on a 401. Any
  other failure leaves it in place, so a server's bad minute does not sign anybody out.
  `Platform.Web` keeps it in `localStorage` under `lumini.session`, read on every request,
  so every tab sees the same token.
- **`/auth/*` is mapped inline, not through `IEndpoint`/`AddEndpoints`.** That machinery wraps
  every outcome in the `Result` envelope for typed SDK clients, and these routes face a
  browser and answer a real 401. `CLAUDE.md`'s endpoint rule is about service APIs behind the
  identity seam; this is the documented exception.
- **The browser's `Authorization` header is consumed at the BFF and never forwarded.** It
  carries the session token; the proxy transform removes it and sets one minted from the
  session, so a service only ever sees the two-minute caller token.
- **TLS is required for anything beyond a developer's own machine.** Nothing in the browser
  refuses plain HTTP for a bearer, so what keeps the password and the token off the wire is
  that the BFF is reachable only through TLS. Dev publishes it through the Traefik ingress
  alone; see [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md).

## Reverse proxy (YARP)

`Kmg.Lumini.Platform.Bff` hosts [YARP](https://microsoft.github.io/reverse-proxy/) configured **declaratively** in `appsettings.json` under `ReverseProxy` (routes + clusters). `Program.cs` only loads that configuration:

```csharp
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

app.MapReverseProxy();
```

Adding a downstream service is a configuration change (a new route + cluster), not a code change. Cluster destinations are **service names** (e.g. `http://accessapi`), not host addresses — they are resolved at runtime via .NET Aspire service discovery (see [06-Orchestration.md](06-Orchestration.md)).

The table follows two conventions, both pinned by `ProxyRoutesTests`:

- **A route's key is `<cluster>-<resource>`** and a cluster reaches the service's AppHost resource `<cluster>api`: `access` (`/api/users`, `/api/organizations`, `/api/applications`, `/api/roles`), `customer` (`/api/subscriptions`) and `notifications` (`/api/email-templates`, route `notifications-email-templates`, spec 026).
- **The caller token is minted for the cluster a request goes to.** Its audience is `lumini:<cluster id>` (`CallerTokenAudience`), decided once per route; the BFF's own SDK calls, which all go to Access, carry `lumini:access`. Each service accepts only its own audience, so a token minted for one is refused by another. The key is symmetric and shared, so this separates services by configuration, not by cryptography.
- **What the table leaves out is as deliberate as what it holds.** `credentials`, `active-organization` and `authorization` never get a route (see [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md)); `ProxyRoutesTests` refuses one.

## Pass-through vs. aggregation

To avoid the BFF degenerating into a hand-maintained copy of every service endpoint:

- **Pass-through** CRUD-style calls go through YARP routing — zero per-endpoint code.
- **Aggregation / UI-shaped** endpoints are written explicitly, only where there is real composition or transformation for the UI.

## Per-frontend BFFs

A BFF is *Backend For a (specific) Frontend*. As additional frontends appear, prefer a dedicated thin BFF per frontend over one shared gateway, so frontend teams do not contend over a single edge layer.

There are three. `Platform.Bff` is the Platform's; `Quant.Bff` is Quant's (spec Q-002), a Blazor Web App host with no session, proxy or token, described under *Quant frontend (Blazor Web App)*; `LeadGen.Bff` is LeadGen's (spec LG-002), a standalone-WASM host with no session, proxy or token, described under *LeadGen frontend (standalone WASM)*. They share only the Content Security Policy directive set, in `Kmg.Lumini.BuildingBlocks.Bff`, and ServiceDefaults; nothing from Platform.Web is shared with Quant or LeadGen, and LeadGen's CSP entry-point hashing and SPA entry point are copies of Platform's.

## Web client and static hosting

`Kmg.Lumini.Platform.Web` is a Blazor WebAssembly app (`Microsoft.NET.Sdk.BlazorWebAssembly`). It is **hosted by the BFF**: `Platform.Bff` references the Web project and serves its assets, so browser and API share one origin.

**`index.html` is served with `Cache-Control: no-cache`** (`Hosting/SpaEntryPoint`). It is the
one file that names every other asset by fingerprint, through its import map. Served with only
an `ETag`, a browser may reuse a stale copy after a new build, and then ask for fingerprinted
files that no longer exist, so the client never starts. `no-cache` makes it revalidate: a 304
when nothing changed. The fingerprinted assets stay cacheable, because a build renames them.

In .NET 10 the WASM assets (including `_framework`) are delivered through the endpoint-based static-assets system. The BFF therefore serves them with `app.MapStaticAssets()` — **not** the legacy `UseStaticFiles()`/`UseBlazorFrameworkFiles()` pair, which does not map the `_framework` endpoints in this setup. The middleware order is:

```csharp
app.MapStaticAssets();                 // WASM client incl. _framework
app.MapReverseProxy();                 // /api/* → internal services
app.Map("/api/{**path}", () => Results.NotFound()); // unmatched /api/*: 404, not index.html
app.MapSpaEntryPoint();                // SPA client-side routing: index.html
```

### The organization switcher

`Organizations/OrganizationSwitcher` sits under the title in `NavMenu`, in the block the
hamburger does not collapse, so it is visible on every width. It is also on `/no-access`, drawn
for the light card (`OnLight`), for a member who holds nothing where they stand: `AuthState`
keeps the active organization in `NoAccess` when there is a membership, and
`AuthState.CanSwitchOrganization` - `Ready`, or `NoAccess` with an active organization - decides
where it is offered. A user with no membership in the application sees no switcher (spec 019). It shows
`AuthState.ActiveOrganizationName`, which comes from `CurrentUserDto` and is the name of the
organization the service stands the session in. Clicking it opens a dialog with a search
field and a tree of the caller's reach.
- **Every opening starts afresh.** The tree loads the roots and the path to the active
  organization, expands only that path, and selects the active organization.
- **The tree loads lazily.** Children are fetched one page at a time, with "Show more", and
  collapsing a node keeps what it has loaded.
- **Search** runs on the server from two characters, after a 300 ms pause. Hits come as a
  flat list with their paths, and a late answer to an older term is dropped. Every input
  clears the old hits, focus and errors at once (`OrganizationSearch.Hold`), before the pause
  and the send. A cancelled search is no failure: it ends quietly, and only the latest one
  stops the loading state.
- **Choosing an organization switches at once** through `POST /auth/active-organization`.
  `AuthState.SwitchOrganizationAsync` says whether the session moved (`SwitchResult`), and
  `OrganizationNavigation.AfterSwitch` decides from that alone, never from the status: a move
  reloads the page (`NavigationManager.Refresh(forceReload: true)`), so every page reads its
  data again - from `/no-access` too, where `AuthGate` then takes a user who now holds something
  into the app. Messages cover the rest:
  - 404 means the organization left reach, and 409 means a concurrent change; nothing moves
    in either case;
  - 403 means no membership is left, and `RefreshAsync` lands on `/no-access`;
  - choosing the active organization only closes the dialog.
- **Every other tab reloads too**, because tabs share the session. A successful switch writes
  `lumini.activeOrganization` (the id and the instant) to `localStorage`. Every other tab gets
  the browser's `storage` event and reloads. The tab that switched gets no event and reloads
  by itself.

#### Picker lifetime and switch completion

This controller is LeadGen.Web's; Platform.Web has none, and its `OrganizationSwitcher` holds
the 300 ms timer and the `switching` guard itself. In LeadGen.Web,
`Organizations/OrganizationSwitcherState` owns one opening of the picker; the component owns
the 300 ms timer, the auth callbacks and the reload, and the controller holds no timer or JS.
- **One opening, one state.** `OpenAsync(activeOrganizationId, ct)` captures the active
  organization, builds a fresh `Tree` and `Search` and bumps `OpeningRevision`; the previous
  opening's cancellation source is cancelled and disposed. `Close()` and `Dispose()` (idempotent)
  cancel reads, detach subscriptions, invalidate the tree (`TreeModel.Invalidate()`) and clear
  hits and messages. The picker does not subscribe to `OrganizationSearch.Chosen`; a choice goes
  through the controller. Losing `CanSwitchOrganization` or a changed active organization closes
  the opening.
- **Input revisions.** `UpdateTerm(term)` returns a per-term `Revision` and clears the old hits.
  `SearchAsync(revision, ct)` sends nothing unless that revision is current and the opening is
  open (`IsCurrent`).
- **A choice is validated at dispatch.** `TryChoose(openingRevision, termRevision, organizationId,
  eligible)` returns an `OrganizationSwitchAttempt`, or null unless the opening and term are
  current, `eligible` (live `CanSwitchOrganization`) is true, and the id is among the current
  hits or the loaded tree. The component's `switching` single-flight guard stays in front of it.
- **Completion.** `CompleteSwitch(attempt, SwitchResult)` returns a `SwitchFollowUp?`: a moved
  session always reloads, even if the dialog closed after dispatch; a refusal in the current
  opening is decided by `OrganizationNavigation.AfterSwitch`; a refusal for a closed or older
  opening returns null, so it never shows a message in or closes a newer picker. A context write
  is never retried and cancelling is never taken as a rollback.

The pieces are generic where they can be. `Components/Dialog`, `Components/TreeView` and
`Components/TreeGrid` know nothing about organizations. `Components/TreeModel` and `Organizations/OrganizationSearch`
hold every rule in plain C#, so the rules are unit-tested and the components only draw them.

### Entity pages

`CLAUDE.md` sets the rule: an entity is shown and edited on its own detail page. In
`Platform.Web` the pages are built this way:

- **Routes.** The list page lists. `/<entities>/{id}` shows one entity read-only,
  `/<entities>/{id}/edit` is the same page with inputs, and `/<entities>/new` is that page
  with an empty entity. One Razor page carries all three `@page` routes, with a `guid`
  constraint on the id so that `new` is not read as one.
- **The key is a string** (spec 026). `EntityRoutes.Detail`/`Edit` and `EntityPageModel.Key`
  take the route segment that addresses the entity; an entity keyed by a `Guid` passes it
  formatted as before, so no existing URL changed. An email template is keyed by its kind's
  name (`/email-templates/{Kind}`), which its page parses itself.
- **Rules in plain C#.** `Components/EntityRoutes` derives the addresses from the list path
  and reads the mode from the address. It drops the query string and the fragment.
  `Components/EntityPageModel` decides what each mode offers:
  - "Edit" and the actions only in view mode, with write;
  - Save to the detail page;
  - Cancel to the detail page, or to the list from a create;
  - a caller without write sent from `/edit` to the detail page and from `/new` to the list,
    replacing the history entry.
- **`Components/EntityPage`** draws that and knows nothing of the entity: a title, a link back
  to the list, loading and error states, the fields, and Save and Cancel in the form footer.
  An action that is not editing a field is a button in its `Actions` slot. It is shown on the
  read-only page only and confirms in a `Dialog`.
- **The mode is re-read on `NavigationManager.LocationChanged`.** Moving between
  `/<entities>/{id}` and its `/edit` changes no parameter. Blazor then does not set the
  parameters again, so `OnParametersSet` alone would never see it.
- **Hiding is not a check.** `AuthState` keeps the caller's effective accesses from
  `/api/users/me` while they are able to work. `AuthState.Can(EntityType, AccessType)` decides
  which controls are shown, with `Write` covering `Read`. The service still decides every
  request.
  - Setting a user's password needs every membership of the user in reach, which `Can`
    cannot know. So "Set password" can be shown for a user whose password the caller may not
    set. The dialog then shows the refusal.

#### Pages per entity

- **Users** are the first entity under the rule:
  - `Pages/Users.razor` is the list;
  - `Pages/UserDetail.razor` shows first name, last name and email from `GetUserByIdQuery`,
    edits the names, invites through the proxied `POST /api/users/invitations`, shows whether the
    address is verified or where its invitation stands (`Users/InvitationStatus`), resends an
    invitation and sets a password through `POST /auth/users/{userId}/password`;
  - in view mode, `Pages/UserDetail.razor` also has a **Memberships** section (spec 029). See
    *The Memberships section* below;
  - `Pages/Invitation.razor` (`/invitation`) is where an invitation link lands: it reads the
    token from the fragment (`Auth/InvitationToken`), takes the password twice, posts it to
    `POST /auth/invitation` and sends the person to `/sign-in?passwordSet=true`. AuthGate leaves
    it alone in every state (`Auth/AuthGateRoutes`), so the fragment survives;
  - `Pages/ForgotPassword.razor` (`/forgot-password`, linked from the sign-in page) takes an
    address, posts it to `POST /auth/forgot-password`, and then says the same thing whatever the
    answer (`UserMessages.PasswordResetSent`);
  - `Pages/ResetPassword.razor` (`/reset-password`) is where a reset link lands, shaped like the
    invitation page: it posts to `POST /auth/reset-password`, refreshes the auth state and sends
    the person to `/sign-in?passwordSet=true`; a link that cannot be used offers
    `/forgot-password`. AuthGate leaves both pages alone in every state;
  - `Users/UserForm` and `Users/UserMessages` hold the fields and the failure texts.
- **Applications** (spec 011):
  - `Pages/Applications.razor` lists the active organization's applications by name and
    type;
  - `Pages/ApplicationDetail.razor` shows the name, the type and the settings JSON. It
    edits the name and the settings. It creates through
    `CreateApplicationCommand` with a type, and with no organization, so the application
    lands where the caller stands;
  - `Applications/ApplicationForm` and `Applications/ApplicationMessages` hold the fields
    and the failure texts. A failed save shows the service's own message.
- **Roles** (spec 011):
  - `Pages/Roles.razor` lists the active organization's roles with their grants;
  - `Pages/RoleDetail.razor` shows the name and a level per catalog entity type, and edits
    both. See
    [10-Roles-and-Access.md](10-Roles-and-Access.md) for the reconcile and for an "Edit"
    that `GrantGuard` may refuse;
  - `Roles/RoleForm` and `Roles/RoleMessages` hold the fields and the failure texts.
- **Subscriptions** (spec 015), from the Customer service through `ISubscriptionApi`:
  - `Pages/Subscriptions.razor` lists the active organization's subscriptions by name;
  - `Pages/SubscriptionDetail.razor` shows and edits the name, creates through
    `CreateSubscriptionCommand` with no organization, and deletes from a button on the
    read-only page, confirmed in a dialog, returning to the list;
  - `Subscriptions/SubscriptionForm` and `Subscriptions/SubscriptionMessages` hold the field
    and the failure texts.
- **Neither the application, the role nor the subscription detail page shows the owning
  organization**, so none reads `IOrganizationApi`.
  Only the create page names it, in a note saying the entity is created in the active
  organization.
- **Organizations** (spec 012):
  - `Pages/Organizations.razor` is a table tree, `Components/TreeGrid` over
    `Organizations/OrganizationTreeSource`. Its first level is the active organization's direct
    children, and a row with children expands one level on a click of its chevron or on Right,
    loading lazily with "Show more". A click on the row, or Enter, opens the detail page. This
    is the recorded exception to the list page rule, see
    [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md), *Scoping
    what is read*. It has one column, Name, and is a table so that columns can be added;
  - `TreeGrid` draws the same `TreeModel` as `TreeView`, as an ARIA `treegrid` in row mode.
    Unlike `TreeView`, it moves the browser's focus to the model's cursor only while focus is
    already inside it, so opening the page leaves focus where `FocusOnNavigate` put it;
  - `Pages/OrganizationDetail.razor` shows the name and the parent, as a link, or "-" when the
    parent cannot be read (the platform root, or a parent outside reach). It renames. The
    parent is never edited. `/organizations/new` creates under the active organization, and
    `/organizations/new?parent={id}`, from the "New child" action, under that organization.
    `?parent` is bound as a string, because Blazor throws on a query value it cannot bind to a
    `Guid`. A value that is not an id reads like a parent that cannot be read;
  - "Delete" is an action confirmed in a `Dialog`, which shows the service's refusal (children,
    applications, members, the root, the built-in Quant Platform). After a delete the page goes to the list, and with a full
    reload when the deleted organization was the active one, so the app reads again where the
    service now stands the session (`OrganizationNavigation.AfterDelete`);
  - `Organizations/OrganizationForm`, `Organizations/OrganizationMessages` and
    `Organizations/OrganizationNavigation` hold the fields, the failure texts and where a
    delete goes. A rename is last-write-wins: `Organization` has no concurrency token.
- **Email templates** (specs 026, 027), from the Notifications service through
  `IEmailTemplateApi`. Both pages follow the active organization: they show the text it sends
  each kind with, and say where that text comes from - "Overridden here", "Inherited from
  <organization>" or "Default" (`EmailTemplateForm.SourceText`). The ancestor is named through
  `IOrganizationApi.GetByIdAsync`; one the caller may not read is "an organization above":
  - `Pages/EmailTemplates.razor` lists the kinds of email, each with its name and its source.
    There is no "New" and no `/email-templates/new`: the kinds are fixed in code;
  - `Pages/EmailTemplateDetail.razor` (`/email-templates/{Kind}` and `/edit`) shows the
    effective subject and both bodies read-only, with the placeholders and the source, and edits
    the three. Save stores the active organization's own override; an ancestor's is never
    changed. A kind that does not parse shows the read error, as a 404 does. "Remove override"
    is an action on the read-only page, shown only where the active organization overrides the
    kind (`EmailTemplateForm.CanRemoveOverride`) and confirmed in a `Dialog`; the kind then
    inherits again. A save is last-write-wins; two first saves at one organization race, and
    the loser's 409 is shown by `EmailTemplateMessages.ForSave`;
  - `EmailTemplates/EmailTemplateForm` and `EmailTemplates/EmailTemplateMessages` hold the
    fields, the kind's parsing, the source text and the failure texts.
- **A 401 on these pages** shows the failure message. It does not refresh `AuthState`:
  every request goes through a Refit SDK, and `SessionTokenHandler` does nothing on a 401.
  The user page is the exception: it refreshes `AuthState` on a 401, in its Memberships
  section too (see below).

### The Memberships section

On `/users/{id}` in view mode, below the user's fields, `Pages/UserDetail.razor` lists the
user's memberships (spec 029). It is not shown in edit mode or on `/users/new`.

- **What it shows.** Each membership from `GetUserMembershipsQuery`, in the server's order (by
  application name):
  - the application's name and the organization's name;
  - its roles from `GetUserRolesQuery`, each linking to `/roles/{id}`, or "No roles".
- **Roles from above the caller's reach.** Such a role is shown, linked and offered for removal
  like any other. Its link lands on RoleDetail's "does not exist, or is not yours to see", and
  its removal on the dialog's 403 text. The page does not know the caller's reach.
- **Every action is its own request,** sent when its dialog is confirmed. Nothing waits for the
  page's Save. There are five dialogs:
  - **Add membership** has an organization picker and an application list. The organization is
    pre-selected to the active organization. The applications come from
    `GetMembershipApplicationsQuery` (`GET /api/users/membership-applications`), less those the
    user already has a listed membership in. The list is read again whenever the organization
    changes.
  - **Move** has an organization picker, pre-selected to the membership's organization. It
    says that roles off the new organization's line are removed, and that keeping roles needs
    `Role` `Write`. The tree is the caller's whole reach, not limited to the application's
    organization: a target outside it answers 409 with the server's reason.
  - **Remove membership** says the roles go with it. It is offered on the last listed
    membership too: the user may have memberships outside the caller's reach, so only the
    server knows which one is the last.
  - **Add role** lists `GetAssignableRolesQuery` for the membership.
  - **Remove role** is the "×" next to a role's name.
- **Which controls show.** The membership actions show with `User` `Write`, the role actions
  with `Role` `Write`. `Users/MembershipList` makes these decisions in plain C#. It takes the
  two grants as booleans and works out the applications Add membership offers.
- **The organization picker.** `Organizations/OrganizationPicker` is the switcher's tree
  (`Components/TreeView` over `Organizations/ReachableOrganizationTreeSource`) used as a form
  field. It opens on the pre-selected organization's path, and `TreeModel.Select` keeps what
  was chosen shown as chosen.
- **Failures stay in the dialog, which stays open.** `Users/UserMessages` holds the texts:
  - a 409 shows the server's message, or the action's general failure without one;
  - a 403 and a 404 read alike ("You may not change this user's memberships." or "... roles."),
    except that Move shows the server's 403 message when there is one;
  - a 401 shows `UserMessages.NoLongerSignedIn` and refreshes `AuthState`;
  - a failed lookup inside a dialog shows its message and leaves Confirm disabled.
- **After a success** the dialog closes, the memberships and their roles are read again, and
  `AuthState.RefreshAsync()` runs, because the change may be to the caller's own grants.
- **A failed read** of the memberships, or of one membership's roles, shows a message in the
  section; the user's fields stay shown.

### Our own script

Platform.Web's JavaScript is our own: isolated ES modules in `wwwroot/js/`, imported through
`IJSRuntime` (`import`), with no `<script>` tag, no package and no CDN. That is what
`CLAUDE.md`'s rule against third-party script allows. Each module returns a handle that its
component disposes.

| Module | Does | Used by |
|---|---|---|
| `dialog.js` | keeps Tab inside an open dialog and gives focus back when it closes | `Dialog` |
| `navigation-keys.js` | suppresses scrolling for arrows, Home and End, and for nothing else | `TreeView`, `TreeGrid`, the switcher's hit list |
| `active-organization.js` | reloads the tab when another tab switched the organization | `MainLayout` |

Blazor cannot do these itself. It cannot read `document.activeElement`, cannot list an
element's focusable descendants, and cannot set `preventDefault` per key. They are served
from the BFF's own origin, so the Content Security Policy (below) allows them under `'self'`.
Quant loads its own script differently, by tag; see *Quant's script tags* under *Quant frontend
(Blazor Web App)*.

### Content Security Policy

Every response of Platform.Bff carries one enforced `Content-Security-Policy` header (spec 016).
The session token sits in `localStorage`, where any script on the page can read it. The rule
against third-party script keeps out script we would write; the policy keeps out script an
injection would. The directive set is built in `Kmg.Lumini.BuildingBlocks.Bff`
(`Hosting/ContentSecurityPolicy`: `Build(scriptSources, isDevelopment)` and `Apply`), shared by
both BFFs; each passes the sources of the inline scripts it admits (spec Q-002). Platform admits
its import map by hash, Quant by a per-request nonce (see *Quant frontend (Blazor Web App)*). In
Platform.Bff, `Hosting/EntryPointContentSecurityPolicy` builds the policy, and its
`UseContentSecurityPolicy` sets it first in `Program.cs`, so static assets, `/auth/*`, proxied `/api/*` and the SPA
fallback all carry it. A browser applies it to documents and ignores it on JSON.

```
default-src 'self';
script-src 'self' 'wasm-unsafe-eval' 'sha256-<each inline script of index.html>';
style-src 'self';
style-src-attr 'unsafe-inline';
img-src 'self' data:;
font-src 'self';
connect-src 'self';
object-src 'none';
base-uri 'self';
form-action 'self';
frame-ancestors 'none'
```

What is not plain `'self'`, and why:

- **The import map is admitted by hash.** It is the one inline script in `index.html`, filled
  by the build with fingerprinted names, so its content changes with every build. The BFF
  reads `index.html` from its web root once at startup and hashes every `<script>` without
  a `src`. It hashes the text the way a browser's parser produces it: CRLF and a lone CR
  become LF, and nothing is trimmed. A nonce would mean rewriting `index.html` per request,
  which breaks the `ETag`/304 revalidation of *Web client and static hosting*.
- **A Platform.Bff whose web root has no `index.html` does not start.**
  `EntryPointContentSecurityPolicy.ForEntryPoint` throws, the
  way `BffOptions.EnsureConfigured` refuses a missing `Bff:ApplicationId`. A policy without
  the hash would serve a client that never starts.
- **`'wasm-unsafe-eval'`**: the .NET runtime compiles WebAssembly. `'unsafe-eval'`, which
  would also admit JavaScript `eval`, is not there.
- **`style-src-attr 'unsafe-inline'`**: `TreeView` and `TreeGrid` indent rows with a `style`
  attribute computed from the depth. A `<style>` element is still refused.
- **`img-src data:`**: the template's `.blazor-error-boundary` background in `app.css` is a
  `data:` SVG. No other directive admits `data:`.
- **`frame-ancestors 'none'` is a decision**: no Lumini page is embedded anywhere. Embedding
  one in another application is a later spec that names the origins it allows.
- **Development adds localhost WebSockets to `connect-src`** (`ws://localhost:*`,
  `wss://localhost:*`), which hot reload opens to the IDE on another port, and relaxes
  nothing else. Deployed environments are not `Development` (dev runs as `Dev`), so they
  never get it.

Not covered: a reporting endpoint (nothing collects violations), the other security headers
(`X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, and HSTS, which belongs
with the trusted certificate), and a policy a proxied service might send of its own - YARP
would copy it next to ours. No service sends one.

### Styling

The Web app uses **Tailwind CSS** (v4) and ships **no external UI framework** (the template's Bootstrap was removed). Tailwind input lives in `Styles/app.css` (`@import "tailwindcss";` plus the Blazor framework UI styles); an MSBuild target (`TailwindCss`) runs the Tailwind CLI on build to produce `wwwroot/css/app.css`, which is git-ignored as a build artifact. `npm install` is run by the `NpmInstall` target when `package.json` changes — so the build requires Node 20 or later (Tailwind v4's floor; CI pins `20.x`) and npm on the machine. `package.json` declares `engines.node >=20` and the project's `.npmrc` sets `engine-strict=true`, so an older Node fails `npm install` with `EBADENGINE` instead of silently skipping Tailwind's native `@tailwindcss/oxide-<platform>` optional dependency.

## Quant frontend (Blazor Web App)

Quant's frontend - Quant.Bff, a Blazor Web App with static server rendering and WebAssembly islands, and its client Quant.Web - is described in its own folder, [quant/](quant/README.md): the shell and hosting in [quant/frontend.md](quant/frontend.md), what every lab shares in [quant/lab-framework.md](quant/lab-framework.md), and one file per lab under [quant/labs/](quant/README.md#labs).

## LeadGen frontend (standalone WASM)

LeadGen's frontend (specs LG-002, LG-006) is `Kmg.Lumini.LeadGen.Bff` hosting the standalone WebAssembly client `Kmg.Lumini.LeadGen.Web` in `src/LeadGen/`. Since LG-006 it is Platform's signed-in model for the application `Bff:ApplicationId=a2000000-0000-0000-0000-000000000003`, with a narrower endpoint set and no cookie on any route (the cookie exception in `CLAUDE.md` covers only `src/Quant/`). English only (`lang="en"`), `<meta name="robots" content="noindex">` in every environment until a launch decision removes it.

- **Composition.** `Program.cs`: `AddServiceDefaults`, `AddBffInfrastructure`, `AddBffAuth`, a YARP proxy with the caller-token transform, `MigrateBffDatabaseAsync`, `ApplicationCheck`, `UseContentSecurityPolicy`, `UseWebAssemblyDebugging` in Development, `MapDefaultEndpoints`, `UseRateLimiter`, `UseBffSession`, `MapAuthEndpoints`, `MapStaticAssets`, `MapReverseProxy`, `MapApiFallback`, `MapSpaEntryPoint`. The BFF does not start without `ConnectionStrings:bff`, a missing `Bff:ApplicationId`, or an application Access does not have.
- **Sign-in and the session.** Platform's rules (*Sign-in and the session*) apply unchanged: membership in the application is the entry (a Platform-only member gets 403), sessions are isolated per application, and the bearer, status masking, rate limits and forced-password gating are Platform's. `ApplicationCheck` runs as the service `leadgen` (`[AllowsService("leadgen")]` beside `platform` on `GetApplicationExistsQuery`), through its own startup-check client; the person-token and caller-token Access clients are separate registrations.
- **Enabled `/auth` subset.** GET `/auth/session`; POST `/auth/sign-in`, `/auth/sign-out`, `/auth/change-password`, `/auth/active-organization`, `/auth/invitation`, `/auth/forgot-password`, `/auth/reset-password` (`Auth/AuthEndpoints.cs`). Change-email and the admin set-password endpoints are not ported.
- **Exact proxy.** `appsettings.json` lists method and path pairs with no wildcard descendants: GET `/api/users/me`, `/api/users/me/organizations`, `.../children`, `.../{organizationId:guid}/path`, `.../search` to cluster `access`; GET and POST `/api/searches`, GET `/api/searches/capabilities` (exact, route `leadgensearch-search-capabilities`, spec LG-011) and GET `/api/searches/{id:guid}` to `leadgensearch` (`http://leadgensearchapi`). The browser bearer is replaced by a caller token for the destination audience (`CallerTokenAudience.For(clusterId)`), stripped even when anonymous. `Hosting/ApiFallback` answers 404 for any other `/api/*` request, including a known path with the wrong method, so none reaches the SPA or is forwarded. Access's `credentials`, `authorization`, `active-organization` and application-exists resources are never proxied. The `leadgensearch` cluster has `ActivityTimeout` 180 s over the backend's 120 s default and adds no POST replay.
- **Credential delivery.** The caller Access clients are registered with `AddAccessSdk<TDelegatingHandler>(baseUrl, client => client.RemoveAllResilienceHandlers())`, so a credential request is never replayed automatically; Platform keeps its retries. `ApplicationCheck` keeps its explicit retry loop (every 5 s for up to 60).
- **Content Security Policy and SPA entry point.** As in LG-002: `Hosting/EntryPointContentSecurityPolicy` hashes the inline scripts of `wwwroot/index.html`, the policy admits no origin but its own; `Hosting/SpaEntryPoint` answers unclaimed non-API paths with `index.html` and `Cache-Control: no-cache`.
- **Health.** `/health` and `/alive` from `MapDefaultEndpoints`; with `ManagementPort` set (deployed) only on that port.
- **Client.** `LeadGen.Web` references `Access.Sdk` and `BuildingBlocks.Sdk`: `Auth/` (`AuthState`, the session token handler, browser state), `Organizations/` (the switcher's tree source and search, ported from Platform), `Components/`, `Layout/` (`MainLayout`, `EmptyLayout`), and pages `SignIn`, `Invitation`, `ForgotPassword`, `ResetPassword`, `ChangePassword`, `NoAccess`, `Home`, `NotFound`. Its own scripts are `active-organization.js`, `dialog.js` and `navigation-keys.js`. The Access client is registered at the BFF's own origin.
- **Tree request lifecycle (spec LG-026).** `Components/TreeModel<TItem>` owns its requests by generation: every `OpenAsync` and the synchronous `Invalidate()` start a new one and cancel the previous one's requests (linked with the caller's token, awaited through `WaitAsync`, so a source that ignores cancellation is not waited for). Only the current generation mutates roots, errors, loading, focus or selection after an await; `TreeNode` carries its generation internally, and a node of an earlier one is inert for select, focus, expand, collapse and paging. At most one children request per parent (roots included) is in flight. Caller cancellation is quiet: it releases loading, keeps committed nodes, and an interrupted opening leaves no tree; an exception while the operation is not cancelled, a source's own timeout included, is a retryable error. `Invalidate()` clears the tree and notifies once; the next `OpenAsync` opens normally.
- **Readiness.** `AuthState` resolves context through `IUserApi.GetCurrentAsync`; the product is ready only where the session stands in an organization and the caller holds Search or Lead Read (or Write; `ProductGrants`, LG-DEC-11). Discovery still needs Search Read. Otherwise it is `NoAccess` (`/no-access`, with the switcher when there is a membership). A failed load is a retryable error that keeps a live token and enables nothing.
- **Isolated browser keys.** Session token `lumini.leadgen.session`, switch broadcast `lumini.leadgen.activeOrganization`; Platform's keys are untouched. The switcher otherwise follows *The organization switcher*, and a successful move reloads this and other tabs.
- **Home.** Authenticated `/` replaces itself with `ProductGrants.Landing`: `/searches` with Search Read or Write, otherwise `/leads` with Lead Read or Write, otherwise `/no-access`. The menu offers only the sections the caller holds Read or Write on.
- **Search pages (spec LG-007).** See *LeadGen Search pages* below.
- **Account forms (spec LG-028).** See *LeadGen account forms* below.
- **Search rerun (spec LG-010).** See *LeadGen Search rerun* below.
- **Lead pages (spec LG-009).** See *LeadGen Lead pages* below.
- **Run.** AppHost resource `leadgenbff` (ports 5321 and 7321); wiring in [06-Orchestration.md](06-Orchestration.md). Locally the seeded Platform administrator holds a Platform membership only, so LeadGen answers 403 until the administrator is given a LeadGen membership and the LeadGen Admin role in Platform.Web. The seed stays Platform-only: its membership is EF `HasData`, which ships in a migration to every environment.
- **Not yet implemented:** localisation (LG-DEC-02), and the deployed pilot gates (trusted certificate, effective ingress deadlines; `docs/Selfhosted/01-K3s-Deployment.md` 4.4). A disposable-database migration and session-continuity check for the persistence move was not run either.

### LeadGen account forms

Spec LG-028. `Auth/AccountSubmissionState` is one account form's submission; `SignIn`, `ChangePassword`, `Invitation`, `ResetPassword` and `ForgotPassword` each hold one and route their submit through `RunAsync(submit, unavailableMessage, clearSecrets?)`.

- **Single flight.** The busy guard is taken synchronously before the first await: a submit while one is pending (repeated Enter, a handler called without the disabled button) returns false and does not invoke the callback or clear secrets. Required-field and confirmation checks run before dispatch.
- **Recoverable failure.** `HttpRequestException`, `TaskCanceledException` and `JsonException` end in the page's generic message; busy is released in `finally`. Any other exception is a defect: it propagates once the form is idle again, and none is caught by the page. No raw exception, body, token or password is shown, and no account write is retried automatically.
- **Secret clearing.** `SignIn` and `ChangePassword` pass their field reset as `clearSecrets`; it runs once per dispatched submission on success, refusal or exception, after busy is released (a throwing cleanup leaves the form idle and propagates). The state keeps no callback and no password.
- **Messages.** `AuthState.SignInAsync` maps only 401 to the credential-mismatch text; 403 (no application access) and 429 (throttled) keep their messages; every other failure, 400 included, is `AccountMessages.SignInUnavailable` and the live token is kept. `ChangePassword`, `Invitation` and `ResetPassword` pass the generic `AccountMessages.RequestFailed` as the unavailable message, because a failed refresh after the write must not claim the write failed; HTTP status refusals keep their specific texts. `SignIn` passes `SignInUnavailable`; `ForgotPassword` passes its own request-failed text.
- **Tests.** `AccountSubmissionStateTests` and the sign-in cases of `AuthStateTests` (`Kmg.Lumini.LeadGen.Web.UnitTests`).

#### Password policy messages

Spec LG-029. The password policy (minimum and maximum length) is configured in Access (`Credentials/PasswordPolicy.cs`) and is authoritative; the client holds no numeric policy.

- **Policy-neutral rejection.** A 400 on a new password (change-password in `AuthState.ChangePasswordAsync`, `AccountMessages.ForAcceptInvitation`, `AccountMessages.ForResetPassword`) reads the shared `AccountMessages.PasswordPolicyRejected`. The client names no length and no reason, because a status carries neither.
- **Hint.** `ChangePassword.razor` shows `AccountMessages.PasswordPolicyHint` after the forced-password explanation; it promises no number.
- **Distinct refusals stay.** 401/403 session and current-password handling, the equivalent invalid-or-expired link text, throttling and the generic failure keep their own messages; no raw service body is shown.
- **Tests.** `AccountMessagesTests` and `AuthStateTests` (`Kmg.Lumini.LeadGen.Web.UnitTests`). Browser check of the rendered hint was not performed.

### LeadGen Search pages

Spec LG-007; code in `LeadGen.Web/Searches/`, `Pages/Searches.razor` and `Pages/SearchDetail.razor`. English only; the page heading takes focus on navigation; busy, status, error and empty states are text.

- **Routes and grants.** `/searches` (history) and `/searches/{id}` (detail) need Search Read; `/searches/new` needs Write. `SearchNavigation.RedirectFor` decides: no Read goes to `/no-access`, New without Write goes to the list; `ControlsFor` drives the menu entry and the New button. A search is immutable, so there is no edit page.
- **History.** `SearchHistory` pages the server's active-organization list unchanged: `Take` 50, server order, paging by `TotalCount`, no organization parameter, `Skip` reset on refresh or context change, a superseded load dropped. Rows show only query, entered location (never a resolved area), created time, status and result count; loading, error (explicit retry) and empty are distinct states. Status and text filters: *LeadGen Search history filters* below.
- **New.** `SearchForm`: trimmed Query and Location, required, at most 200 characters each; `OrganizationId` is sent null and the active organization is named read-only. Location guidance asks for country/region and says the provider interprets the text; LeadGen validates and resolves nothing.
- **Run state.** `SearchRunState` (one per application): one submission at a time, no polling, and no replay of the POST, not after a lost answer or an auth refresh. A refusal (`Refused`) or a lost answer (`OutcomeUnknown`, offering history or an explicit new search) becomes a `SearchProblem` from `SearchErrors`: 401 refreshes the session, 403 the permissions, and neither drops a live token. `SearchMessages` maps every `IncompleteReason` and the quota refusals.
- **Transient live response.** At most one `LiveSearchRun` is held in WASM memory (search id, organization, inputs, request generation). Only the immediate New-to-matching-detail transition (`Claim`) keeps it; leaving the view, a context change, a switch or a sign-out releases it, and stale generations are ignored. Nothing of it goes to browser storage, URLs or logs.
- **Detail.** `SearchResults.Detail` builds the view from the stored `SearchDto` (metadata and ranked Maps links, no Places re-fetch). A search of another reachable organization names its owner by id and switches nothing. A metadata failure keeps the live count and status and shows a retry state, never a reference list rebuilt from live rows. The stored detail shows no provider business fields (`ShowsProviderFields` stays false); live provider content comes only from a held live run, under *LeadGen provider attribution*. `SearchLinks` turns only absolute HTTP(S) addresses into links (`target=_blank`, `rel="noopener noreferrer"`, an accessible name that says it leaves the page); anything else is text.
- **Not yet verified (LG-007):** the browser checks the spec assigns (keyboard-only, narrow screen, delayed run, two-tab switch, reload, lost POST response, expired session) were NOT performed at implementation; only the unit tests cover the behavior.

### LeadGen Search history filters

Spec LG-018; code in `LeadGen.Web/Searches/SearchHistoryFilterState.cs`, `SearchHistory.cs` and `Pages/Searches.razor`. The BFF's existing exact GET route for the list carries the new query fields; no proxy route was added or widened.

- **Controls.** A labeled status select (All statuses, Completed, Partial, Failed), a labeled "Query or location" text input (`maxlength` = `GetSearchesQuery.MaxTextLength`), Apply filters (the form's submit, so Enter applies) and Clear filters.
- **Edit vs applied.** `SearchHistoryFilterState` keeps the edited `Status`/`Text` apart from `AppliedStatus`/`AppliedText`; editing changes nothing shown. `Apply` copies the edited values (blank text applies none, text is trimmed); `Clear` resets both to every search. Every request is built from the applied intent (`QueryFor`), so Previous/Next keep the applied filters.
- **Paging.** `ApplyFiltersAsync` and `ClearFiltersAsync` reset `Skip` to 0. Clearing reads again with GET only and never runs a search.
- **Lifetime.** The filters live only in the mounted page's memory: never in the URL, browser storage or logs, so a remount or reload starts with none. A change of active organization (`ContextChangedAsync`) clears them along with the rows and reloads; leaving the page drops the pending load.
- **Stale and failed loads.** A load overtaken by a newer one (generation counter plus cancellation) is dropped, so an older answer never replaces newer filters or another organization's rows. A failure clears the rows and shows the error with an explicit retry of the same page and applied filters; old rows are never shown as the filtered result, and the edited input stays.
- **Empty states.** With nothing applied, zero results is `Empty` ("No searches have been run in this organization yet."); with any applied filter it is `NoMatches` ("No searches match these filters.") with a Clear filters button. No second unfiltered count is fetched.
- **Not yet verified (LG-018):** the spec's browser check (labels, keyboard, empty and error states, page changes) was NOT performed; only the unit tests cover the behavior.

### LeadGen provider attribution

Spec LG-011; code in `LeadGen.Web/Searches/` (`SearchCapabilitiesState`, `ProviderNotices`, `ProviderAttribution`, `ProviderCreditView.razor`, `ProviderNoticeLinks.razor`), `Pages/SearchDetail.razor` and the two layouts. Contracts and the server switches are in [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md), *LeadGenSearch attribution and capability contracts*.

- **Capabilities.** `SearchCapabilitiesState` (one per application) loads GET `/api/searches/capabilities` once per context (auth and organization generation), on an explicit retry and on a context reload; it never sends a POST. Anything not known to be allowed is unavailable: before an answer, after a failure, a success without the flags, a missing field, or an answer to a request the context no longer owns. A change of context, a sign-out or a release drops every flag, and a failed recheck counts as a loss.
- **Gate on the UI.** `CanRunSearch` needs the server flag and valid public notices; `CanShowLiveContent` equals it; `CanTransformLiveResults` also needs the server's transform flag. `LiveContent<T>` withholds live content while not allowed and `LiveContentRevoked` tells holders (expanded cards, transient discovery) to drop it, leaving the reference-only view. Run is hidden or disabled with a reason (`RunUnavailableReason`); the server still decides each run.
- **Public notices.** `ProviderNotices` reads `ProviderNotices:TermsOfUseUrl` and `PrivacyPolicyUrl` from `LeadGen.Web/wwwroot/appsettings.json`. Both ship empty, so run and live content stay unavailable until a deployment sets them; only an absolute HTTP(S) address with a host is kept (`SearchLinks.Safe`), HTTPS in a deployment, anything else is dropped, never repaired. `ProviderNoticeLinks` shows ordinary external links in `MainLayout` and `EmptyLayout`, so they are reachable without signing in; no third-party font, script, embed or cookie, and no CSP change. Sign-in, stored history and Lead triage do not depend on them.
- **Credit.** `ProviderAttribution` decides per container (`ProviderCreditKind`): `Live` shows provider fields with the Google Maps credit and the business's own credits; `ReferenceOnly` (null metadata, or an entry without a provider name) shows rank and Maps link only; `NotProviderContent` (notes, statuses, website discovery) carries no Google credit. Each entry is plain provider text; a link only for a safe absolute HTTP(S) URI, otherwise plain text. An empty checked collection shows the Google credit and no invented entry.
- **Google Maps asset.** `ProviderCreditView` serves the official Google Maps logo SVGs locally (`wwwroot/img/google-maps/GoogleMaps_Logo_Gray.svg`, `GoogleMaps_Logo_White.svg`), with an accessible name, sized in CSS to the official 16-19 height and clear space; where it cannot fit, the text `Google Maps` (`translate="no"`). The credit stays in the same container as its content.
- **Lifetime.** Attribution lives only with the transient live run (LG-007); nothing goes to storage, URLs, logs or a Lead.
- **Not yet verified (LG-011):** the browser checks (asset size and contrast, mobile layout, notices without sign-in, capability revocation, per-row credit after sorting or expansion) were NOT run; unit tests cover the decisions. The `SearchResults` remarks that say "until LG-011" are stale.

### LeadGen Search rerun

Spec LG-010; code in `LeadGen.Web/Searches/SearchRerunPrefill.cs`, `Pages/SearchDetail.razor` (the New page) and `SearchNavigation.Rerun`. Frontend only: no route, endpoint, lineage column or SDK change.

- **Entry.** A caller who may run searches sees Rerun on a stored search's detail; it opens `/searches/new?fromSearch=<id>` (`SearchNavigation.Rerun`). A `fromSearch` value that is not a search id looks nothing up and offers only a plain New search.
- **Prefill.** `SearchRerunPrefill` reads the source through the ordinary by-id read, so the source-read gate and its generic unavailable message apply unchanged. Only the source's query and entered location fill the form, which stays editable; the source's owner, results, status and times are never copied. While the read is pending the form is neither editable nor runnable; a failed read draws no form, offers Try again and a plain New search.
- **Explicit submission.** Nothing runs a search by itself: reading, a retry, a reload or an organization switch only read again. Run search is the only submit and sends LG-007's `RunSearchCommand` with no organization, so the new run is owned by the caller's active organization and the page says so.
- **Stale loads.** One prefill per page view, memory only, with the source id, the organization the read started in and a generation. A read overtaken by a newer one, a clear or a context change is cancelled and its answer dropped, so it can neither fill the form nor name a source.
- **Source elsewhere.** A source in another readable organization still seeds the form; the page names that organization as the source and the active one as the target, and copies no ownership.
- **Not yet verified (LG-010):** see the archived spec's Review for the browser checks; only unit tests cover the behavior.

### LeadGen Lead pages

Spec LG-009; code in `LeadGen.Web/Leads/`, `Pages/Leads.razor`, `Pages/LeadDetail.razor` and the save entry in `Pages/SearchDetail.razor`. English only; reference-only (no provider name, address or contact on a Lead page).

- **BFF routes.** Two exact YARP routes to `leadgensearch`, no prefix match: `/api/leads` (GET, POST) and `/api/leads/{id:guid}` (GET, PUT, DELETE). Any other method or path under `/api/leads` is not proxied.
- **Pages and grants.** `/leads` (list), `/leads/new`, `/leads/{id}`, `/leads/{id}/edit`; one `LeadDetail` component for create, view and edit. Lead Read opens the list and details without Search Read; New needs Lead Write and Search Read; Edit and Delete need Lead Write. `LeadNavigation` redirects an unpermitted URL; the server still decides.
- **List.** `GetLeadsQuery` with `Take` 50, server order and `TotalCount`, optional status and exact saved reference (see *Lead list filters*), no organization parameter; paging resets on filter or context change.
- **Create.** From a Search detail (`/leads/new?searchId=&rank=`, ids only, proven by a fresh stored-detail read) or from an authorized active-organization source picker (`LeadSourcePicker`). Save sends `SourceSearchId` and `Rank` with `OrganizationId` omitted; Added and AlreadySaved open the returned Lead. A source in another readable organization offers a switch, never a save. A reloaded create URL proves the source again and never replays a save.
- **Batch save.** `LeadBatchSave` sends the selected references (`LeadSelection`, keyed by stable original rank) one request at a time; there is no shared transaction. The summary counts added, already saved, refused and unknown per reference. A 401, 403, a context change, leaving the page or a lost answer stops the batch; unsent references stay `NotSent`, a lost answer is `OutcomeUnknown` and is never resent by itself.
- **Recovery.** `LeadState` (one per application, memory only) carries a generation and the active organization; a sign-out, a not-ready status or an organization change releases it, so earlier requests cannot render, navigate or replay, and views drop selections, drafts and batches. `LeadErrors` maps a refusal: 401 refreshes the session, 403 the permissions, neither drops a live token; by-id 403, 404 and null show one generic unavailable message; 409 asks to reload.
- **Edit and delete.** Edit changes status and an optional note (trimmed, 4,000 characters; see *Lead note feedback*); invalid input sends no PUT and a failed save keeps the draft. Delete is a confirmed button on the read-only detail; `LeadDeleteState` owns it (see *Lead deletion confirmation*).
- **SDK timeout.** The 210-second client timeout applies only to the Search client, chosen by comparing the client's base address with the Search resource URI inside the SDK registration callback; Lead clients keep the factory default and no client retries (see [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md), *LeadGenSearch client registration*).
- **Not yet verified (LG-009):** no browser check was run; the spec's browser matrix (keyboard-only, narrow screen, two-tab switch, reload, lost answers) is covered by unit tests only.

### Lead list filters

Spec LG-031; code in `LeadGen.Web/Leads/LeadReferenceFilterState.cs`, `LeadHistory.cs`, `LeadMessages.cs` and `Pages/Leads.razor`. The BFF's exact GET route for `/api/leads` carries the new query field; no route changed.

- **Drafts and applied.** A labeled Reference ID input and the status select are drafts: editing them fetches nothing. Only **Apply filters** (or Enter in the input) copies them into the applied intent, resets `Skip` to zero and requests the list. A blank input is absent; an input over 256 characters (after trim) is refused in the page with no request.
- **Status changed.** Before LG-031 the status select fetched on change; it is now a draft applied only with the reference (`LeadHistory.Filters` with `ApplyFiltersAsync` and `ClearFiltersAsync` replaced `FilterAsync`/`StatusFilter`).
- **Clear.** **Clear filters** empties both drafts and the applied intent and resets `Skip`. A page with zero matches under an applied filter offers Clear (`ListNoMatch` covers filters generally); an unfiltered empty list keeps its own text.
- **Paging** keeps the applied values, never the unapplied drafts.
- **Lifetime.** Drafts live in memory only (`LeadReferenceFilterState`), never in the URL or browser storage; the applied values are also carried by the list address (see *Lead list address*, spec LG-033). An organization change, sign-out or loss of Lead Read resets them; a late reply of an older request generation is rejected.
- **Failure.** A failed GET keeps the input and the applied intent, hides the earlier rows for the new intent and retries only on an explicit action; no provider content is requested.
- **Not verified:** the browser checks (labels, Apply/Clear, no-match and error states) were not performed; the decisions are covered by unit tests.

#### Lead list sort (spec LG-032)

Code in `LeadGen.Web/Leads/LeadSortState.cs`; `LeadReferenceFilterState` owns it as `Filters.Sort`. Frontend only: no route changed.

- **Draft and applied.** A labeled **Sort by** select (Newest saved, Oldest saved, Recently updated) is a draft with the filters: choosing fetches nothing; **Apply filters** applies it and resets `Skip`, **Clear filters** returns it to `CreatedNewest` and resets `Skip`.
- **Retained.** Paging and an explicit retry use the applied sort, never the draft. A change of organization, sign-out or loss of Lead Read resets it, and a late reply of an older request generation is rejected, so an old order never shows.
- **Refused reference.** When Apply refuses the reference (over 256 characters), nothing is requested and the applied sort stays unchanged.
- **Empty state.** The sort does not count toward `IsApplied`: an empty list with only a sort applied keeps LG-009's empty state, not the no-match text with Clear.
- **Unknown order.** An order outside the enum is sent as `CreatedNewest`.
- **Not verified:** the browser checks (select label, Apply changing the whole order while keeping the filters) were not performed; the decisions are covered by unit tests.

#### Lead list address (spec LG-033)

Web only: no route, SDK or server change. Code in `LeadGen.Web/Leads/LeadListLocation.cs` (codec), `LeadListNavigationState.cs` (coordinator), `LeadHistory.LoadAppliedAsync(skip)` and `Pages/Leads.razor`.

- **Applied intent only.** `/leads` carries four keys: `status` (`new`, `reviewing`, `qualified`, `notInterested`), `reference` (trimmed, at most 256 characters, as the filter), `sort` (`createdNewest`, `createdOldest`, `updatedNewest`) and `skip` (a decimal multiple of 50). Drafts never reach the address; Take stays 50.
- **Canonical form.** Each key that holds its default is omitted, so the default list is `/leads`. The reference is percent-encoded exactly once; incoming values are decoded once, as the framework reads a query (`+` is a space, a literal `+` is written `%2B`). Known keys match case-insensitively, tokens case-sensitively.
- **Reject whole.** A known key given twice (in any case), an unknown token, a malformed, overflowing (above `int.MaxValue` less one page) or unaligned `skip`, or an over-long reference rejects the whole address: the list falls back to the defaults and never applies part of it, and no write is issued.
- **Unknown keys.** Any other key (`returnUrl`, `organization`, a destination) is dropped by the canonical address; it is never followed, forwarded to the SDK or taken as an organization.
- **History.** Apply (from `skip` 0), Clear, a page change and Refresh push an entry; replacing the address with its canonical spelling, a context change and the empty-page recovery replace the current one. An action that lands on the address already shown reloads without adding an entry.
- **Back, Forward, reload.** Each parses the address and loads exactly that intent with one request; a reply to an intent the address has left is rejected (generation), so only the current one shows. Opening a Lead uses its normal URL and Back returns to the list address; there is no `returnUrl`, note cache or provider-content cache.
- **Context.** The context is (`ActiveOrganizationId`, `Email`, `Grants.ShowsLeads`); `Email` stands in for the session identity because `AuthState` exposes none. The first context seen (session settling from unknown to ready) only establishes it and adopts a valid incoming address; a later change clears the list's memory and replaces the current address with `/leads` before asking again. A reopened old address is a fresh query over the current organization.
- **Empty page.** A successful read at `skip` above zero with no rows replaces only `skip` with zero (filters and order kept) and fetches once; a failed read, or an empty first page, does not recover, so it cannot loop.
- **Not verified:** the browser matrix (detail and Back, Back and Forward across two applied filters, reload, escaping of `%`, `&`, `+` and Unicode, organization switch) was not performed; the decisions are covered by unit tests.

#### Lead note feedback (spec LG-034)

Web only: no route, SDK or server change. Code in `LeadGen.Web/Leads/LeadNoteFeedback.cs`, `LeadForm.cs`, `LeadDetailState.cs`, `LeadMessages.cs` and `Pages/LeadDetail.razor` (edit mode).

- **Count.** The counter below the textarea shows the length of the note as the service keeps it: UTF-16 code units after `Trim`, zero for a blank note (sent as `null`), exactly as `Lead.UpdateTriage`. `LeadNoteFeedback.MaxLength` (4000) mirrors `Lead.NoteMaxLength`; Web does not reference the domain, so parity is pinned in tests. Interior whitespace and newlines stay as typed; there is no newline rewriting, Unicode normalization or grapheme counting. Exactly 4000 is valid.
- **Raw input kept.** No `maxlength` and no truncation: the draft stays as typed, including pasted excess and surrounding whitespace, and only the submitted value is normalized. The note is rendered as escaped text.
- **Invalid blocks save.** `LeadForm.NoteError` is derived from the current note on every change, not only on Save. An over-limit note shows an error tied to the field (`aria-describedby`, `aria-invalid` only while invalid) and issues no PUT; a failed Save focuses the note field and keeps the text.
- **Submit.** A busy or invalid submit dispatches nothing; a valid one sends the normalized note once through the LG-009 save.
- **Announcement.** A polite status region speaks the transitions valid to invalid and invalid to valid once each, never per keystroke; a keystroke that keeps the validity says nothing again.
- **Drafts.** A failed save keeps the draft while the context holds. Cancel returns to the detail page without asking and discards the draft; a change of context or Lead drops the draft and its feedback (one `LeadNoteFeedback` per draft).
- **Late answer.** `LeadDetailState.SaveEditAsync` ignores an answer that arrives after another Lead was loaded, so it cannot touch that Lead's draft or view.
- **Not verified:** the browser checks (3999/4000/4001 code units, whitespace-heavy paste, surrogate pairs, markup shown as text, described-by, error and focus bindings, screen-reader transitions) were not performed; the decisions are covered by unit tests (`LeadNoteFeedbackTests`).

#### Lead deletion confirmation (spec LG-035)

Web only: no route, SDK or server change. Code in `LeadGen.Web/Leads/LeadDeleteState.cs` (one per mounted detail page, the sole owner of deletion), `LeadMessages.cs` and `Pages/LeadDetail.razor`. `LeadDetailState` no longer has delete members; its `IsBusy` covers updates only.

- **Captured target.** Opening the confirmation captures the Lead Id, its reference, the `LeadState` ticket (active organization) and a view generation. Confirm deletes the captured Id, never the route parameter. A freshly loaded Lead is a new view (`Bind`); a route, mode or Lead change, a sign-out or switch (`LeadState.Released`) or the loss of Lead Read or Write ends the view, closes the confirmation and revokes its dispatch.
- **Dialog.** The dialog shows the captured Lead's reference above the permanent-loss explanation. The existing shared `Dialog` is unchanged.
- **Dispatch fence.** Confirm rechecks identity, context, view and current Lead Write before sending. One delete is in flight per detail state: repeated click or Enter, and close then reopen, send nothing more while it is pending, and nothing retries by itself.
- **Close.** Before dispatch, Cancel, Escape or backdrop sends nothing. After dispatch, Close only hides the dialog (button labelled Close, not Cancel): the delete goes on, nothing says it was cancelled or rolled back, and the detail shows "Deletion requested" with Delete disabled until the answer.
- **Completion.** Only a success for the view it was sent from goes to `/leads`; a late answer for an ended or disposed view neither navigates nor touches the new view. No list-page "deleted" announcement exists.
- **Known failure.** The Lead stays shown with a safe error. 403 and 404 use LG-009's inaccessible wording with `RefreshPermissions` (mapped locally in `LeadDeleteState`; `LeadErrors.ForChange` is unchanged and would give the change-forbidden text), never "deleted". Other refusals use `LeadErrors.ForChange`.
- **Unknown outcome.** A failure with no answer after dispatch is reported as outcome unknown, distinct from a refusal, with an explicit Reload (a GET that reauthorizes) and no one-click repeat. Delete opens again only on a freshly loaded Lead and a new confirmation; an absent Lead after reload is not taken as this request's success.
- **Not verified:** the browser matrix (Lead A then B, close while pending, repeated keyboard activation, organization switch, delayed success, network loss, reload; exact DELETE target and count) was not performed; the decisions are covered by unit tests (`LeadDeleteStateTests`).

### LeadGen result filters and sorting

Spec LG-012; code in `LeadGen.Web/Searches/` (`SearchResultFilters`, `SearchResultSort`, `SearchResultView`, `LiveBusinessCard.razor`), `Leads/LeadSelection.cs` and `Pages/SearchDetail.razor`. Frontend only: no endpoint, SDK, persistence or provider change; nothing is sent when a control changes.

- **Availability.** Controls appear only on the live response of the current run and only while LG-011's `CanTransformLiveResults` is true; otherwise the page shows source rank with an explanation. Reference-only history has no business-field controls. A capability refresh that disables transforms resets the view to source rank and clears the filters without discarding the live response.
- **Eligibility.** Only rows displayable under LG-011 enter predicates, sort keys and labels; reference-only fallback rows stay in their own original-rank section and are never read for their suppressed fields. Received, displayable and fallback counts are reported separately and the visible count covers displayable rows only.
- **Filters.** Name and Address contain (trimmed, `OrdinalIgnoreCase`, a null address never matches a nonempty filter); Website and Phone Any, Available or Not supplied (a non-whitespace DTO value, not a check result); minimum rating 1.0 to 5.0 inclusive, enabled only when a live row has a rating. All combine with AND. An invalid rating shows a message and keeps the last valid projection.
- **Ordering.** Original rank (default), Name ascending or descending, Rating descending and Review count descending (offered only when the unfiltered response has the field). Comparison is ordinal case-insensitive, missing values sort last in either direction, ties fall back to original rank, zero reviews is a value. The page labels an alternate order as the user's view, never the provider's ranking.
- **Projection.** `SearchResultView` is a pure, immutable projection over the original rows; DTOs, ranks, `ResultCount` and history are untouched. Zero matches (with Reset filters) is a different state from an empty provider response. Each visible business keeps its LG-011 attribution.
- **Selection.** `LeadSelection` is keyed by Search ID and persisted rank, never display position. Filtering and sorting keep hidden selections; the page shows total selected and hidden-selected. Select all and Clear visible act on visible rows only (displayed fallback references count as visible); the checkbox is checked, mixed or unchecked from visible rows and disabled when none are visible. Batch confirmation counts every selected reference, hidden included, and dispatch stays in original-rank order.
- **Lifetime.** Controls and projections live in the current Search detail's memory only: cleared on a different Search or context and on the LG-007 invalidations; no filter text reaches URLs, storage, logs or analytics. Opening an inline detail changes neither.
- **Open (LG-012):** the stored-references list in `SearchDetail` still lists every reference regardless of the filters; no browser check was run (keyboard filters, rating validation, announcements, focus, responsive controls, attribution after each change); unit tests only. Social filters shipped with LG-015 (see *LeadGen social discovery*).

### LeadGen business result details

Spec LG-013; code in `LeadGen.Web/Searches/` (`BusinessResultDetailsState`, `BusinessResultDetailsPresentation`, `BusinessResultDetails.razor`) inside `LiveBusinessCard.razor` on `Pages/SearchDetail.razor`. Frontend only: no endpoint, SDK, persistence, permission or provider change; opening or closing sends nothing.

- **Entry.** A View business toggle (`aria-expanded`, `aria-controls`) appears only on a live row whose provider content LG-011 allows (`BusinessResultDetailsState.Offers`); a reference-only fallback row has none. One section is open at a time, identified by original rank, with no Business URL or catalog.
- **Fields.** Name, category, address, phone, website, Maps link, rating, review count and status as received; null or blank shows Not supplied by source, zero reviews is zero, nothing is invented, split, verified or editable. Links follow LG-007's `SearchLinks` (unsafe stays inert text with a note); the section carries its own `ProviderCreditView`.
- **Provenance.** Provider is Google Maps. The Search's `FinishedAt` is shown only from authorized metadata of the same Search, as run completion and never a per-field verification time; without metadata the card stays with time unavailable. Social discovery is the separate LG-015 panel inside the section (see *LeadGen social discovery*); `Closed` is its cancel signal.
- **Lifetime.** State is keyed by Search ID, organization and generation of the live response; another Search, run or organization, leaving, sign-out or revoked capability calls `Clear`. A row hidden by LG-012 filters closes without moving focus and selection and filters are untouched. Closing from inside returns focus to the row toggle (`TakeFocus`); opening moves none. `Closed` tells the social discovery panel a row's transient work is no longer wanted.
- **History.** `BusinessResultDetailsPresentation.ForHistory` shows stored references with an explanation; Rerun is the detail page's one action-row link (LG-010), not repeated in the history note; no implicit fetch, no not-found claim.
- **Saving.** The section's Save as lead is the row's own entry by Search ID and original rank only, offered when the stored Search holds that rank; no provider data is copied, and discovery or missing fields never block it. Navigating there ends the live view under LG-007, and the section says so.
- **Not verified (LG-013):** no browser check was run (keyboard expansion and Close focus, filtering an open row, long or malicious strings, mobile layout, attribution, metadata failure, reload fallback, save navigation); unit tests only.

### LeadGen social discovery

Spec LG-015; code in `LeadGen.Web/Searches/SocialDiscovery/` (`SocialDiscoveryState`, `SocialDiscoveryMessages`, `SocialCandidateLinks`, `SocialStatusFilter`, `SocialDiscoveryPanel.razor`) inside `BusinessResultDetails.razor`. It consumes LG-014's `ISearchApi.DiscoverSocialProfilesAsync` through the one configured Search client; no new SDK, audience, cookie or CSP change, and the browser never requests a website.

- **Proxy.** `appsettings.json` route `leadgensearch-search-social-discovery`: only `POST /api/searches/{id:guid}/results/{rank:int}/social-discovery` forwards, to `leadgensearch` with the existing `lumini:leadgensearch` audience token in place of the session bearer. Responses, errors included, carry `Cache-Control: no-store`. WebsiteUrl travels in the JSON body only; query strings, bodies and website URLs stay out of diagnostics and access logs.
- **Entry.** Discover social links is offered in the expanded live business section only with Search Read, Search Write, the Search's organization equal to the active one, a safe HTTPS website on the live DTO and the effective `CanDiscoverSocialProfiles`; otherwise the panel explains which is missing without claiming absence. History, reference-only rows and Lead pages have none. The page says only the homepage is checked and results are unverified.
- **Request.** One explicit POST with Search ID, original rank and the live WebsiteUrl; one request in flight across the Search view, duplicates disabled. No auto-run, batch, polling or retry: auth failure, unknown transport outcome and admission limits never replay the POST, and an explicit Retry starts a new generation only while the entry conditions still hold. Success is read from `Result.IsSuccess`/status, not HTTP 200.
- **States.** All four platforms in LG-014 order: Not checked, Checking homepage (client Pending), Link found - not verified, No link found on the checked homepage (never No account), Failed with its safe reason. Unknown outcome or platform is an unavailable state, never absence. Candidates show platform, URL, inspected homepage and `CheckedAt` as unverified; a truncated list is a bounded list, not a count. Only validated absolute HTTPS URLs on LG-014's approved hosts and path shapes become `noopener noreferrer` new-tab links (`SocialCandidateLinks`); others stay inert text. Discovery provenance is separate from the Google credit.
- **Lifetime.** State is keyed by Search ID, rank, active organization, website and generation. Closing or changing the row cancels unfinished work and returns it to Not checked; completed observations stay in that live Search's memory only, and a new attempt replaces them. Leaving the Search, a new run, reload, sign-out, lost permission or an organization switch clears everything; late responses of an old generation are ignored. Nothing reaches URLs, storage, logs or analytics. Cancelling does not prove the server made no website request.
- **Saving.** Save as lead stays the LG-009 entry by Search ID and rank in every discovery state; no social data is copied into a Lead or note.
- **Status filters.** `SocialStatusFilter` adds per-platform Any, Link found, No link found on checked homepage, Not checked, Checking and Failed to LG-012's filters, only when transformations are permitted (hiding them leaves the panel); AND with the other filters, recomputed from current observations without changing rank or selection. A filter that hides the expanded row closes it (LG-013) and cancels unfinished work. Untouched or disabled origins count as Not checked.
- **Not verified (LG-015):** no browser check was run (late responses, keyboard and focus, announcements, mobile layout, Save during failure or pending, no URL in browser persistence or network); unit tests only. Capability, permission and allowed-origin evidence remain deployment gates; discovery stays disabled until satisfied.

### LeadGen search allowance

Spec LG-017; code in `LeadGen.Web/Searches/` (`SearchAllowanceState`, `SearchAllowanceView`, `SearchAllowancePanel.razor`) and `Pages/SearchDetail.razor` (new mode). It consumes LG-016's `ISearchApi.GetAllowanceAsync` unchanged through the one Search client; no new cookie, script or CSP change.

- **Proxy.** `appsettings.json` route `leadgensearch-search-allowance`: only `GET /api/searches/allowance` forwards, to the `leadgensearch` cluster with the caller-token transform. Every response, the proxy's own error answers included, carries `Cache-Control: no-store` (When: Always). Other methods and subpaths fall to the `/api` fallback.
- **State.** `SearchAllowanceState` holds the New search form's snapshot in memory only, keyed by the captured active organization and a request generation. It reads once on entry, on an explicit Refresh allowance (coalesced while one is in flight) and once after a run returns to the same mounted form, invalidating any pre-run read first. No timer, poll or retry. An organization switch, a grant change, sign-out or leaving the form cancels and discards; an answer whose `OrganizationId` does not match is dropped.
- **Advisory.** The snapshot never decides whether Run search is offered: grants and LG-011's capabilities do, and the service admits each run.
- **Presentation.** `SearchAllowanceView` holds the labels and decisions: UTC-labelled instants, reserved-attempts wording, and warnings that never promise recovery for disabled configuration. `SearchAllowancePanel.razor` renders it beside the run controls with one polite status region announcing refresh completion.
- **Browser checks.** Keyboard, focus, dialog, live-region and layout checks of LeadGen's pages run against fixtures in the local runner `test/LeadGen/ui-check/` (spec LG-019); see *LeadGen browser checks* in [08-Testing-Strategy.md](08-Testing-Strategy.md). Product behaviour stays with the owning specs.
- **Not yet implemented (LG-019 run, 2026-11-07):** the full browser run fails on five defects owned by earlier specs - Lead Edit navigation and Lead detail overflow (LG-009), the switcher's first-open script error (LG-006), Search detail overflow (LG-007) and unlabeled scrollable tables (LG-007, LG-009); fixes are specs LG-041..045. See the archived LG-019's Review.
- **Not verified (LG-017):** the browser checks (keyboard, live region, narrow viewport) were not run; unit tests only. See the archived spec's Review for the choices the spec left open.

### LeadGen dialog interop lifecycle

Spec LG-030. `Components/DialogInteropState` is the single owner of `Dialog`'s JS handles in `LeadGen.Web`: the imported `dialog.js` module and the focus session begun from it. `Dialog` forwards `OnParametersSet`, `OnAfterRenderAsync` and `DisposeAsync` to it and holds no handle itself; `dialog.js` is unchanged.

- **One import.** At most one module import is pending per component. A module that arrives after disposal is disposed at once and nothing is begun, trapped or focused from it.
- **Revisions.** `SetOpen(bool)` is synchronous and bumps a revision on every open/close transition; with the module loaded, opening calls `begin` before the content renders. Each render is remembered with the revision it showed, and only the latest render, while its revision is still current, gets its panel trapped. A close while the import is pending begins nothing; a close and reopen traps only the latest rendered panel, never an old one.
- **Cleanup.** Ending a session clears the local session and trapped flags before calling JS and releases the session even if `end` throws. Disposal is idempotent, releases each owned handle once and tolerates `JSDisconnectedException`; other exceptions propagate after cleanup.
- **Unchanged.** Esc, backdrop and close callbacks, parent ownership of `IsOpen`, Tab containment and return of focus to the opener. There is no nested-modal stack and no new focus destination.
- **Not verified (LG-030):** the browser checks (Escape, backdrop, Tab wrap and return focus on the organization picker) were NOT performed; unit tests cover the lifecycle.

## Current state

- ✅ `LeadGen.Bff` is Platform's signed-in model for the LeadGen application (spec LG-006): sign-in, session, the organization switcher, an exact proxy to Access and LeadGenSearch, the hashed-import-map Content Security Policy, no cookie and `noindex`; it runs under the AppHost as `leadgenbff`. See *LeadGen frontend (standalone WASM)*.
- ✅ `Platform.Bff` hosts the Blazor WASM client and proxies `/api/users/*`, `/api/organizations/*`, `/api/applications/*` and `/api/roles/*` to the Access service (cluster `access`, routes `access-*`), `/api/subscriptions/*` to the Customer service (cluster `customer`) and `/api/email-templates/*` to the Notifications service (cluster `notifications`, spec 026), minting each request's token for its cluster, and reaches its unproxied `credentials` and `active-organization` resources through the Access SDK (`AddAccessSdk`, base address `http://accessapi`). Verified end-to-end (incl. a real-browser render of the `/users` page): SPA routes serve the app, `_framework`/`css` assets load, and `/api/users` returns data through the BFF.
- ✅ Runs under .NET Aspire with service discovery — the cluster destination is the `accessapi` service name, resolved at runtime (see [06-Orchestration.md](06-Orchestration.md)).
- ✅ The Web client consumes services through their SDKs - Access's, Customer's and Notifications' (e.g. the `/users` page calls `IUserApi`) - with client base addresses pointed at the BFF's own origin.
- ✅ Bearer-token authentication against a server-side session, and the minting of the caller token, with sign-in, sign-out and the password and address changes handled by the BFF itself (specs 002 and 005). Platform sets and reads no cookie (Quant's frontend may, within DEC-16 in [`docs/Quant/spec/07-decisions.md`](../Quant/spec/07-decisions.md)). The service side — validation and everything it decides — is [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).
- ✅ Sign-in refuses a person with no membership in the application (403), the session carries the active organization as the caller token's `org`, and `POST /auth/active-organization` moves it once the service accepted (spec 006).
- ✅ Users follow the entity page rule: `/users` lists the active organization's members, and each opens its detail page, where the names are edited and a password is set. `/users/new` invites a user into the active organization: they are emailed a link to choose their own password, which verifies the address (specs 009, 010 and 024). The detail page also lists the user's memberships and the roles on each, and adds, moves and removes memberships and assigns and removes roles (spec 029). See *Entity pages* and *The Memberships section*.
- ✅ Applications and Roles follow the entity page rule: `/applications` and `/roles` list the active organization's entities, each opens its detail page where it is edited, and `/applications/new` and `/roles/new` create in the active organization (spec 011). See *Entity pages*.
- ✅ Subscriptions follow the entity page rule: `/subscriptions` lists the active organization's subscriptions, each opens its detail page where it is renamed or deleted, and `/subscriptions/new` creates in the active organization (spec 015). See *Entity pages*.
- ✅ Organizations follow the entity page rule: `/organizations` is a lazily loaded table tree whose first level is the active organization's direct children, the recorded exception to the list page rule, and each opens its detail page, where it is renamed or deleted. `/organizations/new` creates under the active organization or, from "New child", under another (spec 012). See *Entity pages*.
- ✅ Email templates follow the entity page rule without "New": `/email-templates` lists the two kinds of email as the active organization sends them, and each opens its detail page, where the organization's override is saved or removed (specs 026, 027). See *Entity pages*.
- ✅ The organization switcher in `Platform.Web`: it shows where the session stands, switches from a lazily loaded tree or a server-side search, and reloads this tab and every other one (spec 007). See *The organization switcher*.
- ⏳ Not yet implemented: aggregation endpoints tailored to UI pages, and sign-in forms for applications other than the Platform and LeadGen.
- ⏳ Not yet implemented in the Web client: FluentValidation, and the ViewModel + State pattern. Both are intended; neither exists in `Platform.Web` today.
- ⏳ Not yet implemented: **a trusted certificate in front of any BFF**. TLS is required for Platform because the session token is a bearer (see *Sign-in and the session*), and all three dev hosts - Platform's `vkalyniukkuber.sharpminds.com`, Quant's `quant-vkalyniukkuber.sharpminds.com` and LeadGen's `leadgen-vkalyniukkuber.sharpminds.com` - are reachable only through the Traefik ingress. It terminates TLS with Traefik's self-signed default certificate, which makes every first visit warn on all three; for Quant, which carries no password, bearer or cookie, that is accepted until its public launch. LeadGen takes passwords and bearers since LG-006, so deployed sign-in stays off for the pilot until a trusted certificate is recorded (`docs/Selfhosted/01-K3s-Deployment.md` 4.4, pending). The end state is a certificate in a Secret the chart names via `ingress.tls.secretName`. **Let's Encrypt over HTTP-01 is not an option**: the dev hosts are only in the internal DNS, pointing at a private address (`172.20.0.242`), so Let's Encrypt can neither resolve nor reach them. What remains is DNS-01 against the `sharpminds.com` zone (hosted at TransIP, so an API key for that zone), a certificate the company already holds, or an internal CA its machines trust - a decision for whoever owns the zone. Until then, dev is reachable only past a browser warning, and no environment beyond dev should be published this way.
- ✅ An enforced Content Security Policy on every BFF response: script from the own origin, the WebAssembly runtime and the import map by hash, nothing inline, no framing (spec 016). Checked under the AppHost: the hash matches the served import map, every page works with no violation, an injected inline script or `<style>` is refused, and hot reload and the WebAssembly debugger still attach. See *Content Security Policy*.
- ✅ `LeadGen.Bff` is deployed to dev by the `LeadGen` pipeline (spec LG-004) on its own host; on the deployed app port `/health` and `/alive` answer 404, because they are served only on the management port inside the pod.
- Quant's current state: [quant/status.md](quant/status.md) and each lab file.
