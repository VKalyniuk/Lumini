# Authentication and Authorization

How the Access service learns who is calling and decides what they may do. Describes what
is built; when code and this document disagree, the code wins and this document should be
updated.

The other half — how somebody signs in, and where the BFF's session lives — is described in
[05-BFF-Topology.md](05-BFF-Topology.md); what this document adds is the credential behind
it and the rules that outlive any one screen.

## The seam

> The BFF forwards a **stable issuer-qualified subject key**, the **application context** of
> the request and the **organization the session stands in**, and nothing else. The Access
> service maps that key to a `User` and derives permissions from that user's roles. **No grant
> is read from a token claim**: the token says who is calling and where from, never what they
> may do.

Two consequences follow, and both are the point of the arrangement:

- **A role change takes effect on the next request**, not at the next token refresh, because
  nothing about permissions travels in the token.
- **Adding an identity provider does not reach past the seam.** The issuer half of the key
  distinguishes providers, and nothing below the seam inspects it.

### Which claims carry it

The token's own `iss` is the **BFF**, which mints it and whose signature the service
validates. The **identity** issuer is the provider that vouched for the person, and it is a
different value.

| Claim | Carries |
|---|---|
| `sub` | the identity subject: opaque and stable |
| `idp` | the identity issuer, e.g. `lumini:local` |
| `app` | the application the caller signed in to, from the BFF's own configuration |
| `org` | the organization the session stands in; absent when the session names none |
| `iss` | the BFF, which mints and signs the token; never read as an identity |
| `aud` | the service the token is for, `lumini:<cluster id>`: each service accepts its own |

`app` and `org` are the request's context, not grants. `HttpCallerIdentity` reads them into
`Caller.ApplicationId` and `Caller.ActiveOrganizationId`; a missing, blank or non-GUID value is
`null` and the caller is still a caller, and whatever needs one refuses without it. `app`
decides which membership counts - and with it which roles - and that entering needs one (see
*Memberships and the active organization*). `org` is a **request**: the service honours it
only while the caller reaches it, from their membership as it is now.

An identity is present only when both `sub` and `idp` are present and non-blank on an
authenticated principal. Anything less is absent, which denies.

Every service validates the token through `AddCallerAuthentication` (`BuildingBlocks.Api`),
which configures the bearer handler with **`MapInboundClaims = false`**. With the
default mapping ASP.NET renames `sub` to `ClaimTypes.NameIdentifier`, no caller is ever
found, and every request is denied — a misconfiguration indistinguishable from a working
fail-closed system.

**A token is for one service.** The BFF mints the audience of the cluster a request is proxied
to (see [05-BFF-Topology.md](05-BFF-Topology.md)), and a service validates
`CallerToken:Audience`, its own. A service another one forwards tokens to also lists that
service's audience under `CallerToken:AdditionalAudiences` - Access lists `lumini:customer`,
`lumini:notifications` and `lumini:leadgensearch` - and such a token names a caller only on an endpoint carrying
`AcceptsAudienceAttribute` for it: Access's `authorization` resource, which carries one for each. Anywhere else `HttpCallerIdentity` answers no caller and the
gate answers 401, inside the `Result` envelope. The key is symmetric and every service holds
it, so the audiences separate services by configuration, not by cryptography.

It adds **authentication only**: no `AddAuthorization`, no `RequireAuthorization()`. Those
short-circuit before the endpoint filter that builds the `Result` envelope, and a bare 401
is the one failure shape the SDK cannot read like the others.

## Reading the caller

| Piece | Where |
|---|---|
| `ICallerIdentity`, `Caller` | `BuildingBlocks.Application/Identity/` |
| `HttpCallerIdentity` | `BuildingBlocks.Api/Identity/`, registered by `AddEndpoints` |

The port is declared where handlers can see it and implemented where HTTP lives, mirroring
`IDataBinder`/`HttpDataBinder` — `Api → Application → Domain` means a handler cannot reach
`HttpContext` itself.

`Current` returns `null` when there is no usable caller. There is deliberately no empty or
anonymous `Caller`: a default value is how "we do not know who this is" becomes "this is
somebody".

## Identity on the user

`User` holds a **set** of `UserIdentity` (`Access.Domain/Users/`), each an issuer and a
subject, persisted in `user_identities` with a unique index on the pair.

1. Issuer and subject are required, bounded, and compared **ordinally** — case-folding would
   merge two distinct identities.
2. The pair is globally unique. The application layer checks first; the index is the net.
3. Adding one the user already holds is a no-op.
4. **A user always keeps at least one.** Removing the last would leave an account nobody can
   sign in to.
5. The subject is **opaque and stable**, never a sign-in handle. A handle that changes must
   not detach a person from their account.

A collection rather than a column pair is what makes a second provider a row instead of a
migration. The issuer is a free, opaque string — deliberately not a catalog like
`EntityTypeAccess`, because nothing branches on which provider a person used.

## Deciding

`EffectivePermissions` (`BuildingBlocks.Domain/Authorization/`) is a pure calculation over two
independent parts:

- **What** — an `AccessType` per entity type, by its catalog id, unioned over the caller's
  roles **defined at their active organization or above it**, higher level winning, `Write`
  satisfying a `Read` requirement. A role defined below where the caller stands, or in another
  branch, counts for nothing until they switch to its organization or below; with no active
  organization nothing counts. `UserContext.Permissions` filters by the active organization's
  ancestry, which `CallerContext` resolves per request. It knows no catalog,
  so whoever builds it from stored rows drops a grant for an entity type the build does not
  know first: it cannot be checked, so it cannot be honoured. In Access that is
  `UserContextSource`.
- **Where** — one subtree: the caller's **membership** in the application the request is
  for. A user has no home organization; roles are assigned on a membership, and a grant
  reaches that membership's organization and everything below it, wherever the role itself
  was defined and wherever the caller stands. The active organization decides which roles
  count, never where they apply. A role on a membership in another application counts for nothing here. With
  no application, or no membership in it, the caller holds `EffectivePermissions.None`: a
  `null` scope that nothing passes, not even an empty set of grants.
  `OrganizationClosure` answers the ancestry in one flat query.

Keeping them apart matters because a bug that mixes them up grants the right level in the
wrong branch — the failure that looks like the system working.

### The gate

| Piece | Where |
|---|---|
| `AuthorizationBehavior`, `IRequestAuthorizer`, `RequestAuthorizer`, `AccessTypeMap`, `ICallerContext`, `IUserContextProvider`, `IOrganizationAncestry`, and the ports `IUserContextSource`, `IOrganizationAncestrySource`, `ITargetOrganizations` | `BuildingBlocks.Application/Authorization/` |
| `EffectivePermissions`, `ActiveOrganization`, the domain `AccessType` | `BuildingBlocks.Domain/Authorization/` |
| `RequiresPermissionAttribute`, `NoPermissionRequiredAttribute`, `IScopedRequest`, `IOrganizationScopedRequest`, `EntityType`, `AccessType` | `BuildingBlocks.Sdk/Authorization/` |
| `UserContextSource`, `OrganizationAncestrySource` and their caching decorators, `TargetOrganizations`, `ICallerScope`, the `authorization` resource's handlers | `Access.Application/Authorization/` |
| `TargetOrganizations` | `Customer.Application/Authorization/`, `Notifications.Application/Authorization/` |
| `AccessUserContextSource`, `AccessOrganizationAncestrySource`, `ForwardCallerTokenHandler`, `AddAccessGateSources` | `Access.Sdk.Gate` |
| `PlatformRoot` | `BuildingBlocks.Sdk/Authorization/` |

The gate is the same in every service. A service supplies the three ports: where its users and
grants come from, where its organization tree comes from, and which organizations its targets
belong to. Access owns the authorization data, so its sources read its own tables. Customer
supplies only the third - a subscription belongs to its organization - and takes the other two
from Access (*A second service that authorizes*, below). Notifications does the same, and its
third places nothing: its template requests act in the active organization (*Email templates*,
below).

The requirement is declared **on the request type**, not the route, so the same rule governs
every caller of the handler and `Platform.Web` can read the same metadata. The behaviour is
registered in `AddApplication`, which `Program.cs` composes before `AddInfrastructure`, so it
runs ahead of `CommitUnitOfWorkBehavior`: a refused command never opens a transaction.

Three rules:

- **Silence is refusal.** A request type with no attribute is denied. Declaring one open is
  an act, not an omission.
- **A refusal names the permission, never the target.** An unknown target resolves to an
  empty ancestry, which no scope reaches, so it is refused for want of permission. A refusal
  that leaks existence answers the question it refused.
- **`BuildingBlocks.Sdk`'s `EntityType` is the one catalog for the whole platform**, because
  one role grants over every service's entity types. Adding a service's entity type edits it.
  `Access.Domain`'s `EntityTypeAccess` stays the authority, and `EntityTypeMirrorTests`
  pins the two together by id and name.

A request acting on an existing thing declares `IScopedRequest`; one that names the
organization it acts in declares `IOrganizationScopedRequest`, and the gate takes that
organization directly (`TargetOrganizationId ?? active`). A create is one use: it names the
organization the new thing will belong to rather than an existing entity of its own type. A
request that acts in the active organization itself is the other: it answers `null`, as every
email template request does (*Email templates*, below). The property is implemented
explicitly, so it is not serialized into the request.

**A user is wherever any of their memberships is.** For `EntityType.User` the target's
ancestries are those of all its memberships, in every application, and the request passes
if any one does - which is what lets an administrator in the Platform manage a user who is a
member only of another application. Passing through one membership opens no other: a
command or query that works on one membership also finds that membership's organization
within the caller's reach, and answers not-found otherwise.

**An operation that could take over the account needs every membership.** One that changes
how the account is entered rather than one membership - today `SetInitialPasswordCommand` -
is allowed only when every membership of the target, in every application, lies within the
caller's reach; otherwise it answers not-found, so the refusal does not say where else the
target is. Without it an administrator low in one application could set the password of
somebody who is a root administrator in another, and sign in as them. Blocking and deleting
fall under the same rule when they arrive.

**Renaming does not need every membership.** `UpdateUserCommand` is admitted like reading the
user, through any one membership within reach. Accepted with its cost said out loud: an
administrator with `User` / `Write` over a small subtree in one application can rename a user
who is a root administrator in another, and every application shows the new name. A name
grants no sign-in, no grant and no session, and `UserRenamedDomainEvent` records every change,
so the cost is confusion, not takeover (spec 010).

### The cached caller

Who the caller is and what they hold change only when an administrator changes something, so
they are read from the shared cache rather than rebuilt per request (spec 013).

- **A `UserContext`** is the user id, the application, the membership's organization there,
  and the grants of every role held there, each with the organization its role was defined in
  (`Grant.RoleOrganizationId`). Which of them count depends on where the caller stands, so all
  are cached and the filtering happens per request. A grant with no role organization - written
  by an Access from before spec 018, in a cache entry or an answer - counts wherever the caller
  stands, as every grant did then; Access always fills it, and the optional field is what lets
  either service deploy first. `UserContextProvider` reads it through two entries,
  so that each can be invalidated from what a domain event knows:
  - `AuthorizationCacheKeys.Identity(issuer, subject)` maps an identity to its user id;
  - `AuthorizationCacheKeys.UserContext(userId, applicationId)` holds the context, with
    `none` standing for a request that names no application.

  Both carry a **backstop lifetime of one hour**. An identity that maps to no user is never
  cached. The keys do not fold case, because subjects are compared ordinally.
- **An organization's ancestry** is cached by `OrganizationAncestry` with no expiry.
  Organizations never move, so it stays true until the organization is deleted. An unknown
  organization's empty ancestry is not cached.
- **The active organization is not cached.** `CallerContext` resolves it on every request,
  from the `org` claim, the cached membership and the cached ancestry.
- **Reach is not cached.** `ICallerScope.ReachableOrganizationsAsync` stays a subquery over
  `OrganizationClosures`, composed into the scoped queries; only its root comes from the
  context.
- **Which organization a target belongs to is not cached.** Access's `TargetOrganizations`
  answers it with one query; only the ancestry of the answer is.

**Invalidation is per entry and after the commit.** Access's handlers in
`Authorization/Invalidation/` queue the keys a change makes stale into `ICacheInvalidation`;
`CommitUnitOfWorkBehavior` removes them once the commit has succeeded (see
[09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md), *Cache*).

| Event | Keys made stale |
|---|---|
| `RoleAccessGranted`, `RoleAccessRevoked` | the context of every holder of the role, in their application |
| `RoleAssignedToUser`, `RoleRemovedFromUser` | that user's context in that application |
| `UserJoinedOrganization`, `UserLeftOrganization`, `UserMembershipMoved` | that user's context in that application |
| `UserIdentityAdded`, `UserIdentityRemoved` | the identity |
| `OrganizationDeleted` | the organization's ancestry |

Nothing else needs one:

- A role still held, or an application somebody is a member of, cannot be deleted.
- A new organization has nothing cached yet.
- Organizations never move.
- The active organization is not in the context.
- Names are not in it either.

**The risk accepted, said out loud.** If a removal fails after a successful commit - the
connection drops between them - the command still succeeds and the key is logged at `Error`.
The same holds when a request rebuilds an entry from the old rows just before a commit lands.
In either case, for up to an hour from when the stale entry was written:

- the user it concerns keeps the access they had before the change, so a revoked grant still
  works;
- a newly granted right shows up late.

Recovery is manual: `DEL` the key named in the log as the cache user `access`, or restart the
cache (`kubectl -n lumini-dev rollout restart deployment/cache`). Nothing alerts on that log yet.
A deployment that changes seeded grants or the shape of `UserContext` restarts the cache by hand.
Under `Lumini:UseDevDb` a local run shares the dev database but not the dev cache: after a local
session that wrote authorization data, restart the dev cache or `DEL` the affected keys. An entry whose shape no longer deserializes is a miss in any
case.

**Only the owner of the authorization data writes these entries, and the types say so.** That
is Access, the service in its own zone (`Kmg.Lumini.Access.*`) that owns users, their
identities and local credentials, memberships, roles, applications and the organization tree,
and that alone applies the shared `cache` schema's migrations. `UserContextProvider` and
`OrganizationAncestry` take only `ICacheReader`: the gate reads, in every service. The write on
a miss is a decorator around Access's own sources - `CachingUserContextSource` and
`CachingOrganizationAncestrySource` - so no other service composes code that can write these
entries. Another service, on a miss, asks the owner for the facts - the context and the
ancestry - never for a verdict; answering fills the cache. Its own `RequestAuthorizer` decides,
because only that service knows where its targets belong.

### The application context

An application's frontend reads its application's settings without calling Access and without
a token (spec Q-058). Access keeps an **`ApplicationContext(ApplicationId, Settings)`**
(`BuildingBlocks.Application/Applications/`) in the shared cache under
`ApplicationCacheKeys.Context(id)` = `app-context:{id:D}`, with no lifetime. The key is not
digested: a GUID is not personal, and the cache ACL names it exactly.

- **Writers, all in Access.** `WriteApplicationContext` queues `Replace` of the context on
  `ApplicationSettingsChangedDomainEvent`, `RemoveApplicationContext` queues `Remove` on
  `ApplicationDeletedDomainEvent`; both apply after the commit (09, *Cache*). A remove alone
  would be wrong: no reader refills a miss. `ApplicationContextRefreshService`
  (Access.Infrastructure) runs `IApplicationContextRefresh` at start and every minute, writing
  every application's context straight to the cache; it covers a created application, a lost
  after-commit write and a restarted cache. It has no caller and passes no gate.
- **Readers.** Only Quant.Bff, through `AddRedisCacheReader` and the `quant` ACL user, which may
  `GET` its own application's key and nothing else (see
  [quant/frontend.md](quant/frontend.md), *Text per language and the offered languages*).
- **An application's Settings never hold a secret**: the whole document is readable by its
  frontend.
- **Accepted race.** A refresh that read before a commit can write the old settings after it,
  until the next pass; one that read an application just before its deletion leaves an orphan
  entry nobody reads until the cache restarts.

### A second service that authorizes

The Customer service composes the gate (spec 015). Its pieces:

- **The facts, from Access's `authorization` resource** (`IAuthorizationApi`), which is reachable
  service to service only - like `credentials` and `active-organization`, it is absent from the
  BFF's route table, and `ProxyRoutesTests` refuses a route to it:
  - `GET /api/authorization/me/context` (`GetCallerContextQuery`) answers the caller's own
    context, so it needs no permission; an identity that maps to no user answers 403, which
    Customer reads as "nobody";
  - `GET /api/authorization/organizations/{id}/ancestry` (`GetOrganizationAncestryQuery`) answers
    any organization's ancestry, empty when it does not exist. It needs no permission, because
    requiring reach would break the gate's use of it for targets outside reach, which must
    resolve so they can be refused; what keeps it from a browser is the route table.
- **Each grant names its role's organization** (`GrantDto.RoleOrganizationId`), so Customer
  counts the same roles Access does. Optional: Customer maps its absence to a grant with no role
  organization, which counts as above.
- **The token**: Customer forwards the one it received (`ForwardCallerTokenHandler`), minted
  for `lumini:customer`, which Access accepts there and nowhere else.
- **A failure is not a refusal.** Anything from Access that is not an answer - a refused token,
  an error, no connection - throws `AuthorizationSourceUnavailableException`, answered 500. Read
  as a 401 or 403, a misconfigured audience would look like a working fail-closed system.
- **A cache entry of another shape** - Access deployed with a changed `UserContext`, Customer
  not yet - reads as a miss, so Customer asks Access every time until Access has written the
  new shape. Correct, only slower; the deployment's flush ends it.
- **A subscription's organization is checked once, by the gate.** An organization that does not
  exist has no ancestry, so a create naming one is refused (403, "Write access over Subscription
  is required"). Customer holds the id by value, with no foreign key.
- **The sources are shared, not copied** (spec 026). The two Access-backed sources and the
  forwarding handler live in `Access.Sdk.Gate`, registered by `AddAccessGateSources`, which
  Customer and Notifications both call; see
  [02-Service-Architecture.md](02-Service-Architecture.md).

The Notifications service composes the same gate (specs 026, 027), for its email templates:
`AddApplication` registers it as Customer's does, `AddInfrastructure` calls
`AddAccessGateSources`, and it forwards a token minted for `lumini:notifications`, which Access
accepts on its `authorization` resource by configuration (`CallerToken:AdditionalAudiences`) and
by a second `AcceptsAudienceAttribute` - the configuration alone would leave every fact call
answered 401. Its `ITargetOrganizations` answers `[]` for every type: no Notifications request is
an `IScopedRequest`. Its message handlers still pass no gate.

The LeadGenSearch service (spec LG-005) composes the gate the same way, for `Search`
(`RunSearchCommand` needs `Write`, the two queries `Read`):

- **The audience** is `lumini:leadgensearch`. Access accepts it on its `authorization` resource
  by configuration (`CallerToken:AdditionalAudiences:2`) and by a third `AcceptsAudienceAttribute`
  (`LeadGenSearchAudience`); either alone leaves every fact call answered 401.
- **Its `ITargetOrganizations`** resolves only the type `Search`, to the organization the search
  belongs to; any other type, and an unknown id, resolve to none. The gate therefore refuses an
  unknown id and one outside the caller's reach alike with 403, never saying whether the search
  exists. The handler's own null (404) covers only a delete between the gate and the read.
- **The Searches list follows the active organization** (`GetSearchesQuery`): only the searches
  of the caller's active organization itself, not its descendants, newest first, none without an
  active organization. The query has no organization parameter.
- **The capabilities query (spec LG-011)** (`GetSearchCapabilitiesQuery`) needs Search Read over the active organization (null target, no input, no service admission) and answers only the effective public flags `CanRunSearch` and `CanTransformLiveResults` from the server's `LeadGenSources` switches. Source-read rules are unchanged; `RunSearchCommand` still needs Write and is additionally refused with 409 when its switch is off.
- **Social discovery (spec LG-014)** (`DiscoverSocialProfilesCommand`) needs Search Write over the active organization (null target, no `[AllowsService]`); the handler then authorizes `GetSearchByIdQuery` for the same id before reading proof (the ordinary Read gate), and the search must belong to the active organization itself. Lead permission is neither required nor granted. A foreign, unknown or out-of-reach search and a missing membership are refused before any outbound work or admission. The stored proof shows the caller may use that result, not that the submitted website belongs to the business.
- **The social discovery panel (spec LG-015)** shows its start control only with Search Read, Search Write, the Search's organization equal to the active one and the effective capability, and always leaves Save as lead to the independent Lead permissions (`LeadNavigation`); hiding is a convenience, LG-014's gate decides. The BFF route swaps the session bearer for the existing LeadGenSearch audience token and adds no grant.
- **The Search pages (spec LG-007)** use that scope as it is. The history list is active-organization only; the detail page reads by id, so a search of another organization the caller reaches opens and names its owner by id without switching. By-id 403, 404 and a null answer show one generic unavailable message, asserting nothing about existence. On a 401 the client asks for the session again; on a 403 it refreshes the caller's permissions and keeps its token. The controls follow Read and Write (`SearchNavigation`); hiding is a convenience, the service still decides.
- **The Lead pages (spec LG-009)** open on Search or Lead Read (`ProductGrants`): Lead Read reads, and with Lead Write edits and deletes, an existing lead without Search Read; New needs Lead Write and Search Read, and a source search is proven by a fresh authorized read. Controls and routes follow the grants (`LeadNavigation`); hiding is a convenience, the service decides.
- **Leads (spec LG-008).** `ITargetOrganizations` also resolves `Lead` to the lead's own
  organization, so a lead id that is unknown or outside reach is refused 403 like a search id.
  Lead Read is enough to read, update and delete an existing lead without Search Read.
  **`GetLeadsQuery` follows the active organization** like the other list pages: only that
  organization's leads, not its descendants, filtered by status on the server, newest first then
  id, none without an active organization.
- **Saving a lead needs two permissions, asked in order.** `SaveLeadCommand` is
  `IOrganizationScopedRequest` over `Lead` Write, which the gate checks. The gate reads one
  permission attribute, so the handler then calls `IRequestAuthorizer.AuthorizeAsync` with a
  `GetSearchByIdQuery` for the source search, before it reads any stored proof: Lead Write grants
  no Search Read, and a refusal says nothing about whether the search exists. The source search's
  organization must equal the resolved target (403 otherwise). The handler resolves a null
  organization from the same `ICallerContext` the gate used. Nothing about the business comes from
  the browser.
- **`RunSearchCommand`** takes an `OrganizationId` or, when null, the active organization; neither
  is a `ForbiddenException`. The organization is checked by the gate like any explicit target.

### Email templates

An email template override belongs to one organization (spec 027; the shape is in
[09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md), *Email templates*). Every template
request - `GetEmailTemplatesQuery`, `GetEmailTemplateQuery`, `UpdateEmailTemplateCommand`,
`RemoveEmailTemplateOverrideCommand` - implements `IOrganizationScopedRequest` with
`TargetOrganizationId => null`, so the gate judges it at the caller's active organization by the
ordinary reach rule; no request carries an organization of its own:

- Reading needs `EmailTemplate` `Read`; saving or removing an override needs `Write`. A caller
  whose membership is at Acme with `Write` may change Acme's overrides and those of every
  organization below it, never Platform's. No template request names a service.
- Saving and removing act at the active organization only; an ancestor's override is read, as
  the source of an inherited text, and never changed.
- Spec 026's rule that only a membership at the Platform root passes no longer applies; no
  request today names `PlatformRoot.OrganizationId`. `PlatformRoot` remains the root's id as a
  contract names it (pinned to `Organization.RootId` by `PlatformRootTests`), and Notifications
  pins its own literal to it: an email whose message carries no organization path is sent with
  the root's override or the default.

**Which organization an email is for.** An invitation or password-reset email uses the
recipient's **first membership**: `User.FirstMembership`, the earliest `UserMembership.JoinedAt`,
the application id breaking a tie, wherever that membership stands now. `InviteUser`,
`ResendInvitation` and `RequestPasswordReset` pass its organization to `Invitation` or
`PasswordReset` `Issue`/`Reissue`, which put it on `UserInvitedDomainEvent` or
`PasswordResetRequestedDomainEvent`; nothing new is stored. `PublishUserInvited` and
`PublishPasswordResetRequested` ask `IOrganizationAncestry` for that organization's path and
publish it, nearest first, as `OrganizationAncestry` on the message, or none when the
organization is gone. Notifications does not look the tree up: a message handler has no caller
token to ask Access with (spec 027, OQ2).

### A service calling on its own behalf

Not every caller is a person (spec 021). A service calling another outside a person's request -
a startup check, a background worker - carries a caller token of its own.

| Piece | Where |
|---|---|
| `ServiceCaller`, `ICallerIdentity.Service` | `BuildingBlocks.Application/Identity/` |
| `AllowsServiceAttribute` | `BuildingBlocks.Sdk/Authorization/` |
| `ServiceAudienceAttribute` | `BuildingBlocks.Sdk/HttpClient/` |
| `ServiceTokenFactory`, `ServiceTokenHandler<TClient>`, `AddServiceTokens` | `BuildingBlocks.Infrastructure/Identity/` |

- **The token.** `svc` names the service, the issuer is `lumini:<svc>` (`ServiceCaller.IssuerFor`),
  the audience the destination's, the key the one every service shares, the lifetime 2 minutes.
  No `sub`, `idp`, `app` or `org`: a service is nobody's identity, belongs to no application and
  stands in no organization. A service mints under `CallerToken:ServiceName`.
- **Where it goes.** An SDK's marker interface names its service, `[ServiceAudience("access")]`
  on `IAccessApi`, `[ServiceAudience("customer")]` on `ICustomerApi`,
  `[ServiceAudience("notifications")]` on `INotificationsApi`,
  `[ServiceAudience("leadgensearch")]` on `ILeadGenSearchApi`, and
  `ServiceTokenHandler<TClient>` reads it: a client registered with the handler cannot name the
  wrong audience.
- **Recognising it.** `HttpCallerIdentity.Service` reads `svc` only when the token's issuer is
  exactly `lumini:<svc>`, and a token carrying `svc` together with `sub` or `idp` is neither a
  person nor a service. A service validates the issuers it trusts: `CallerToken:Issuer` (the BFF)
  plus `CallerToken:ServiceIssuers`. Today Access lists `lumini:platform` and `lumini:leadgen`; Customer lists none.
- **Admitting it.** By name, per request type, and only there: `[AllowsService("<name>")]`.
  `RequestAuthorizer` decides a service first - before `[NoPermissionRequired]`, which is open to
  any person, and a service is not one - and reads no user context for it: a service holds no
  roles and no grants (the rule in `CLAUDE.md`). A request declaring only services answers **401**
  to nobody (no token, an expired one, an untrusted issuer) and **403** to a known caller it does
  not admit, a person included. `[AllowsService]` changes nothing for people.
- **Today's use.** The BFF, as the service `platform`, asks Access at startup whether
  `Bff:ApplicationId` exists (`GetApplicationExistsQuery`, `GET /api/applications/{id}/exists`,
  admitting `platform` and `leadgen` and no person); see [05-BFF-Topology.md](05-BFF-Topology.md).
  The LeadGen BFF asks as the service `leadgen` (spec LG-006); Access lists `lumini:leadgen` in
  `CallerToken:ServiceIssuers` beside `lumini:platform` and must be deployed first. LeadGen's person
  path is Platform's: the browser bearer becomes a caller token for the destination audience per request.

### A message handler is not a request through the gate

A handler of an integration message (`IMessageHandler<TMessage>`, spec 022) is dispatched by the
bus's `MessageDispatcher`, not by MediatR's request pipeline, so `AuthorizationBehavior` never
sees it. There is no caller to authorize: what the message reports was authorized where it
happened, by the gate of the service that published it. A handler therefore does exactly what its
message says and nothing broader, and the broker's credentials are what keep anybody else from
publishing. Wrapping a handler in an authorization would refuse it forever - it has no token -
so `CLAUDE.md` forbids it.

Today's uses: Access deletes an organization and publishes `OrganizationDeletedMessage`; Customer's
`RemoveSubscriptionsOfDeletedOrganization` removes that organization's subscriptions, each marked
deleted so `SubscriptionDeletedDomainEvent` is raised as on any other deletion, and Notifications'
`RemoveEmailTemplatesOfDeletedOrganization` removes its email template overrides, and LeadGenSearch's
`RemoveSearchesOfDeletedOrganization` removes its leads, each marked deleted, then its searches. And Access invites a
user and publishes `UserInvitedMessage`; Notifications' `SendInvitationEmail` records the email (see
*Invitations*), and `PasswordResetRequestedMessage` reaches `SendPasswordResetEmail` the same way
(see *Password reset*). Subscriptions
orphaned by deletions before spec 022 stay, until dead data is cleaned up across the platform.
The mechanics are in [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md).

### You cannot grant what you do not hold

A caller may only hand out access they themselves have, compared per entity type against
their effective level — so holding `Write` covers granting `Read`. Enforced by
`GrantGuard` (`Access.Application/Roles/`) in two places, because leaving either out
leaks the rule:

| Command | What is checked |
|---|---|
| `CreateRoleCommand` | the grants the new role would carry |
| `UpdateRoleCommand` | the whole set of grants it would carry afterwards |

Guard only creation and somebody updates a role instead.

**Assigning a role is deliberately not guarded.** An assigner may put a role that grants
more than they hold on somebody's membership; see the ⚠️ at the end of this document. What
the guard protects is the content of roles, not who holds them. Assignment is still gated as
`Role` `Write` over the role, which keeps the roles a caller can hand out within their reach
(see [10-Roles-and-Access.md](10-Roles-and-Access.md)).

A grant naming an entity type this build does not know is **not** covered — an unknown grant
cannot be compared, and what cannot be compared cannot be approved. For that reason the
guard is handed raw catalog ids rather than resolved entries: resolving first and dropping
what does not resolve would let through exactly the grants nobody can evaluate.

For creation and update the catalog is resolved *before* the guard runs, so an unknown id is
reported as not-found rather than as a refusal. Bad input deserves to be told it is bad
input; answering "you may not" would be the wrong reason and nothing a caller can act on.

Two limits, stated rather than left to be found:

- The seeded administrator holds `Write` on every entity type, so bootstrapping is
  unaffected.
- Revoking somebody's own grant does not retroactively invalidate roles they handed out
  earlier. The rule governs the act of granting, not grants already made; unwinding history
  would mean deciding whose access to remove on somebody else's revocation.

### How a refusal reads

| Situation | Exception | Status |
|---|---|---|
| no identity on the request | `NotAuthenticatedException` | 401 |
| identified, no membership in the application entered (gated requests only) | `ForbiddenException` | 403 |
| identified, lacks the permission | `ForbiddenException` | 403 |

Both ride the `Result` envelope like every other failure, per the decision in
`04-Api-Endpoints.md`'s response decorator. The BFF, which faces a browser rather than the
SDK, answers a real 401 instead.

## Memberships and the active organization

A user is a **member** of an organization separately in each application instance
(`UserMembership`, owned by `User`, table `user_memberships`, keyed by user and
application). **Membership is the only link between a user and the tree**: there is no home
organization, and a user may stand in different organizations in different applications.

1. **At most one membership per application, and at least one in all.** `User.Register`
   creates the first, so a user never exists without one. `AddMembership` refuses a second in
   the same application with a 409 that names no organization, checked before the rule below.
   `RemoveMembership` refuses the last membership anywhere with a 409, and removes the roles on
   the one it removes. The aggregate's `Version` keeps two concurrent removals from emptying
   the user (see *Optimistic concurrency* in
   [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md)).
2. **A membership lies at or below its application's own organization.** `AddMembership` and
   `MoveMembership` take the `Application` and the organization's ancestry and refuse anything
   else with a 409. For the Platform, installed in the root, every organization qualifies.
3. **A membership moves.** `MoveUserMembershipCommand` (`PUT /{userId}/memberships/{applicationId}`)
   moves it to another organization, raising `UserMembershipMovedDomainEvent`. What happens
   to its roles is in [10-Roles-and-Access.md](10-Roles-and-Access.md). The handler answers
   in order: unknown application, no membership there, or the current or the target
   organization outside the caller's reach - 404; the organization it already has - a no-op;
   the target outside the application - 409; then the two refusals about kept roles - 403.
4. **Reach** is the subtree of the user's membership in the application - `User.Reaches` over
   the target's ancestry, with a static twin for the read side. It has exactly one root, and
   it is also what the user sees: visibility and reach are one set (see *Scoping what is
   read*).
5. **Where a user stands is decided, not trusted.** `ActiveOrganization.Resolve` honours a
   requested organization while it is within reach, else the membership's organization, else
   nothing. `ICallerContext.ActiveOrganizationAsync` (which `ICallerScope` hands on) resolves it
   once per request from the `org` claim; sign-in resolves it from the organization last switched to
   (`user_last_active_organizations`, one per user and application). Either way an
   organization that has left reach - a membership moved since - quietly falls back to the
   membership's organization.
6. **Entering an application is being a member of it.** `Verify` checks membership only after
   the password has verified, so refusing a non-member costs what a sign-in costs; the BFF then
   answers **403** with no session. On every request `RequestAuthorizer` refuses a gated request
   when `ActiveOrganizationAsync` is `null` - no application, or no membership left - so losing
   the last membership ends entry from the next request. `[NoPermissionRequired]` requests still
   answer, so the client can say why.
7. **A user may see the organizations they reach.** `GetReachableOrganizationsQuery`
   (`GET /api/users/me/organizations`) is `[NoPermissionRequired]` and returns the id, name and
   level of every reached organization, a parent outside reach answered as none. Reach is
   navigation, not a grant: nothing else about those organizations becomes readable.
   The switcher reads the same reach in three more shapes, all `[NoPermissionRequired]` on the
   `users` resource:
   - `GetReachableOrganizationChildrenQuery` (`/me/organizations/children`) answers one level
     at a time. With no parent it returns the root of reach: the reached organization whose
     parent is not reached, which is the membership's own. `Include` extends the page until
     it holds the named node, so revealing a path never pages through siblings.
   - `GetReachableOrganizationPathQuery` (`/me/organizations/{id}/path`) answers the path
     from the root of reach down to one reached organization.
   - `SearchReachableOrganizationsQuery` (`/me/organizations/search`) matches a fragment of a
     name, ignoring case, and returns each hit with its path inside reach.

   A parent or a target outside reach, or unknown, answers not-found. An `Include` that is
   not listed is ignored.
8. **Holding nothing where one stands is recoverable.** A member whose roles all lie below, or
   beside, the organization they stand in holds no grant there - after sign-in, or after
   switching there themselves, which `SetActiveOrganizationCommand` remembers. The Web then
   shows `/no-access` with the organization switcher, and switching to where a role counts
   takes them back in (spec 019). The reach queries and the switch are `[NoPermissionRequired]`,
   which is what lets a caller who holds nothing use them.
9. **Switching goes through the BFF.** `SetActiveOrganizationCommand` on the unproxied
   `active-organization` resource checks reach itself - anything outside it, or unknown, is
   not-found - and remembers the organization for the next sign-in; the BFF moves its session
   only once the service accepted.
10. **Administrators manage memberships through the user**, under `User` `Read`/`Write` over the
   user: the application need only exist, the organization must lie within the caller's
   reach, so nobody hands a user reach into a branch they do not reach themselves, and the
   list shows only memberships within the caller's reach. Remove is addressed by user and
   application; no membership there, or one outside the caller's reach, answers 404.
   - `UserMembershipDto` names the application as well as the organization, and the list is
     ordered by application name. `CurrentUserDto.Memberships` carries the name too.
   - **Which applications a membership can be added in** is answered by
     `GetMembershipApplicationsQuery` (`GET /api/users/membership-applications?organizationId=`,
     spec 029). It returns the applications of the named organization and of every
     organization above it, ordered by name, as `MembershipApplicationDto` (id and name only).
     It is an `IOrganizationScopedRequest` under `User` `Write`, so the gate checks the named
     organization within the caller's reach and refuses one outside it with 403. The handler
     answers not-found for an unknown organization. The applications above the caller's reach
     are listed too; see *Refusals that say something*.
11. **A new user is a member of the caller's application** at the organization the create
    names - or at the caller's active organization when it names none - which the gate
    requires within the caller's reach, and holds no roles. A create from no application is
    refused.
12. **Nothing is deleted from under a member.** An organization or application somebody is a
    member of cannot be deleted (409, in front of restricted foreign keys). A remembered last
    organization holds nothing up and cascades away, and so do the roles on a membership
    when it goes. The built-in Quant Platform and Quant application, and the built-in LeadGen
    Platform and LeadGen application, cannot be deleted even with no members (specs Q-001 and
    LG-001; see *Seeded data: the Quant application* and *Seeded data: the LeadGen
    application* in [10-Roles-and-Access.md](10-Roles-and-Access.md)).

### Refusals that say something

*A refusal names the permission, never the target* has five accepted exceptions, each made
because the rule it serves cannot be kept otherwise:

- **Add's 409** says the user is already a member of the application, not where. The user is
  visible to the caller through the gate already, and one membership per application cannot
  be enforced without saying so.
- **Remove's 409 for the last membership** says the user has no membership anywhere else, and
  a success says they have one. A user always keeps a membership only if that is said.
- **The every-membership 404** of a password set says the user has a membership outside the
  caller's reach, and nothing about where.
- **`GetUserRolesQuery` returns every role on a membership**, including roles of
  organizations above the caller's reach - an exception to "visibility is reach" as well. A
  user's roles are facts about the user, and an administrator shown only part of them
  misjudges what the user can do.
- **`GetMembershipApplicationsQuery` names applications above the caller's reach** - the
  Platform application at the root, for one. `AddUserMembershipCommand` already accepts an
  application the caller cannot see, so listing it changes what is shown, not what is allowed.
  Without it, an administrator below the root could not add anybody to the Platform from the
  page. Only the id and the name are shown, not the type or the settings
  (spec 029, Open question 1, decided 2026-10-13).

## Scoping what is read

The gate says what a caller may do; it cannot say which rows a list may return. There is one
scope: the caller's reach, `ICallerScope.ReachableOrganizationsAsync` - the subtree of their
membership in the application they entered, empty without one. The scoped query handlers
filter through `IReadDb` by it:

`Organizations/Get`, `Organizations/GetById`, `Applications/Get`, `Applications/GetById`,
`Roles/Get`, `Roles/GetById`, `Users/Get`, `Users/GetById`, `Users/GetMemberships`, and the reach queries
`Users/GetReachableOrganizations`, `Users/GetReachableOrganizationChildren`,
`Users/GetReachableOrganizationPath` and `Users/SearchReachableOrganizations`.

`Users/GetRoles` and `Users/GetAssignableRoles` answer about one membership, and find it
within the caller's reach first.

**The Users list page follows the active organization.** `Users/Get` returns the users with a
membership, in any application, at the caller's active organization itself - not its
descendants - each once, with `TotalCount` counting the same set; with no active organization
it is empty. The active organization lies within reach, so this narrows the scope and never
widens it.

**So does the Subscriptions list page**, in the Customer service. `Subscriptions/Get`
(`GetSubscriptionsQuery`) returns the subscriptions whose organization is the caller's active
organization itself, ordered by name and then id - names are not unique - with `TotalCount`
counting the same set and an empty page with no active organization. `Subscriptions/GetById`
answers any subscription the gate let through, which is any in reach.

**So do the Applications and Roles list pages.** `Applications/Get` (`GetApplicationsQuery`)
and `Roles/Get` (`GetRolesQuery`) return the applications and roles whose organization is the
caller's active organization itself, ordered by name, with `TotalCount` counting the same set
and an empty page with no active organization. Neither query takes an organization: a
parameter naming another one would be a reach-wide list by another route. Their by-id reads,
`Applications/GetById` and `Roles/GetById`, are not list pages and still answer anything in
reach.

**So does the Email templates list page**, in the Notifications service (spec 027).
`EmailTemplates/GetAll` (`GetEmailTemplatesQuery`) lists every kind as the caller's active
organization sends it: its own override, the nearest ancestor's, or the default, with the source
(*Email templates*, above). It takes no organization.

**The Organizations list page is the recorded exception, and reads one level at a time**
(spec 012). An organization belongs to its parent, so what belongs to the active organization
is its direct children. `Organizations/Get` (`GetOrganizationsQuery`) returns them as
`OrganizationNodeDto`, each with `HasChildren`, ordered by name and then id, with `TotalCount`
counting that one level and an empty page with no active organization. That first level is
the list page rule. The exception is the expanding: with a `ParentId`, the query returns that
organization's direct children, so the page's tree shows descendants at any depth, but only
one level per request and only when a row is expanded. A `ParentId` outside reach, or one
that does not exist, answers not-found, so expanding narrows the scope and never widens it.
The query takes no target for the gate: `IScopedRequest.TargetId` cannot be optional, so the
gate checks the level only, and the handler confines the rows. `Organizations/GetById` is not
a list page and answers any organization in reach, the ones above the active organization
included.

**Creates default to the active organization.** `CreateUserCommand`,
`InviteUserCommand`, `CreateApplicationCommand`, `CreateRoleCommand`,
`CreateSubscriptionCommand` and `CreateOrganizationCommand` (its `ParentId`) take an optional organization that falls back
to the active one. The gate resolves a null `IOrganizationScopedRequest.TargetOrganizationId`
from the same per-request scope the handler does, and with no active organization the handler
refuses with 403. No create form has an organization field, so there is nothing to
pre-select. The organization create page shows the parent it creates under and cannot change
it.

`Applications/GetTypes` and `Roles/GetEntityTypeAccesses` are untouched — a hardcoded catalog
belongs to no organization.

**A user's detail is not a list page.** `Users/GetById` (`GetUserByIdQuery`,
`GET /api/users/{id}`) returns a user with at least one membership, in any application, within
reach - the same rule the gate admits by - so it shows members of descendants and of other
branches the caller reaches, not only of the active organization.

**A by-id query for something outside the subtree answers not-found, not forbidden.** Saying
a thing exists but is none of your business answers the question it refused.

`ICallerScope` answers from the same per-request `ICallerContext` the gate decides with. A copy
per handler of "which organizations can this person see" would eventually stop agreeing, and
the copy that disagreed quietly would be the one deciding what somebody is shown.

## The seeded administrator

| | Value |
|---|---|
| User id | `c1000000-0000-0000-0000-000000000001` |
| Name | `Platform` / `Administrator` (first / last) |
| Membership | the Platform application, at the root |
| Identity | `lumini:local` / its own user id |
| Role | `Platform Admin`, on that membership |

Seeded by EF `HasData` alongside the role itself, rather than created by a deployment step:
a step that must be remembered is one that is eventually forgotten, and forgetting this one
leaves an environment nobody can administer. It is seeded with **no password**; its first
one arrives from configuration at startup, applied only while no usable hash exists — see
`Local credentials` below.

## Local credentials

`LocalCredential` is an aggregate of its own, keyed by the user's id: a password hash is not
what the `User` aggregate is a consistency boundary for, and loading a user to read their
roles should not drag a secret into memory with it. The hash is opaque to the domain,
produced and checked by the `IPasswordHasher` port.

- **The sign-in handle is `User.Email`**, required, lower-cased and unique across the
  platform — the form has two fields and no organization picker, so one address has to
  resolve to one person. It proves nothing until **`User.EmailVerifiedAt`** is set, which only
  accepting an invitation does (see *Invitations*); `User.ChangeEmail` clears it whenever the
  normalized address changes. No recovery flow may treat an unverified address as a way to
  reach the person - password reset serves verified addresses only (see *Password reset*).
- **A local credential implies a local identity.** Setting a password calls
  `User.EnsureLocalIdentity()`, which adds `(lumini:local, own id)` when there is none.
  Without it a password could verify and resolve to no identity at the seam.
- **There is no lockout.** Guessing is bounded by rate, not by locking an account that
  anybody who knows the address can lock on its owner's behalf: 20 attempts a minute per
  source address at the BFF, and 10 failed attempts per 15 minutes per address inside
  Access, cleared on success. Being throttled answers exactly like a wrong password, so the
  limit cannot be used to discover which addresses exist.
- **Verification is uniform in answer and in cost.** An unknown address, a missing credential
  and a wrong password all answer the same way, after a hash verification has actually run —
  against a dummy hash where there is no real one — because returning early lets response
  time enumerate the user list.
- **A correct password stored below current policy is re-hashed on sign-in**, which is how
  raising the cost later upgrades accounts as people use them. A re-hash raises no event and
  clears no forced change: nothing happened from the owner's point of view.
- **The password minimum is the environment's decision; the maximum is not.** No composition
  rules either way. `PasswordPolicy:MinimumLength` is bound in `AddApplication` and defaults
  to **12**, so an environment that configures nothing is a strict one — Stage and Prod keep
  the floor by saying nothing, and a lost Secret or a misspelled key cannot lower it. **Dev
  sets 1**, in `deploy/values/access-dev.yaml` and in the AppHost for local runs. A minimum
  above the maximum would refuse every password there is, so it is refused at composition
  instead. **The maximum is a `const` at 256 everywhere**: a cost rule, not a strength rule —
  hashing is deliberately slow, so an unbounded input is a way to make the server do
  arbitrary work.
- **An empty or whitespace password is refused however low the minimum goes**, and only the
  handler can refuse it: `LocalCredential.HasUsablePassword` reads the hash, and the hash of
  an empty string is not empty. Verification applies no length rule at all, so a password
  stored under one minimum keeps working under another — moving the floor upgrades nobody
  and locks nobody out.
- **The seeded administrator's password does not go through the policy.**
  `AdministratorSeed.Decide` asks only whether the configured value is whitespace. It is a
  bootstrap value an operator puts in a Secret and the platform applies once to an account
  nobody has used, not a password chosen in a form — deliberate, not an oversight.
- **`MustChangePassword`** is set whenever somebody other than the owner chooses a password,
  and cleared only when the owner changes it themselves.
- **A local user is invited, not given a password** (spec 024). `InviteUserCommand`
  (`POST /api/users/invitations`, proxied - it carries no secret) stages the user, their only
  identity `(lumini:local, own id)` from `User.RegisterLocal`, their first membership and an
  `Invitation`, and **no credential**: until the link is followed nobody can sign in as them, the
  administrator included. It places the user exactly as `CreateUserCommand` does - the caller's
  application, at the named or the active organization (`Registration.PlaceAsync`) - gives them
  no roles, and refuses a taken address (normalized) with a 409.
- **A user's name is a first name and an optional last name.** `User.FirstName` is required,
  `User.LastName` is `null` when absent - empty and whitespace are stored as `null` - and each
  is at most 200 characters. An administrator changes them through `UpdateUserCommand`
  (`PUT /api/users/{id}`), admitted through any one membership in reach like reading the user
(see *The gate*), and raises
  `UserRenamedDomainEvent` only on a change. Two renames at once: the last write wins, because
  a name is not what `User.Version` guards.
- **The address is the owner's to change.** No administrator command changes somebody else's
  email; the owner does, through `ChangeEmailCommand` and its password gate. A user created
  with a mistyped address therefore stays: nobody can sign in as them or correct them, and the
  administrator creates the user again (see *Switching a user off*).

### Invitations

`Invitation` (`Access.Domain/Users/`) is an aggregate keyed by the user's id - one per user, a new
one replaces the old - holding the SHA-256 of a one-time token, the normalized address it was sent
to, and an expiry `Invitation:Lifetime` (default 7 days) after issue. The token is 32 random bytes,
base64url (`IInvitationTokens`, implemented in Infrastructure).

- **The raw token is stored nowhere in Access's tables.** `UserInvitedDomainEvent` carries it to
  `PublishUserInvited`, which stages `UserInvitedMessage` in the outbox inside the commit. So it
  does exist, readable, in the outbox row until `Messaging:Retention` (7 days) deletes the sent
  row, in the broker, in a dead-lettered copy in `notifications.dead` if the handler failed, and
  in the delivery's body until the relay sends it. Anyone who can read those in that window can
  accept a pending invitation - accepted knowingly (spec 024, OQ2).
- **The email** links to `{Frontend:BaseUrl}/invitation#<token>`: the fragment never reaches
  a server, so the token stays out of ingress and proxy logs. Its text is the `Invitation` email
  template nearest to the recipient's first membership's organization (specs 026, 027; see *Email
  templates*). Notifications drops, with a warning
  naming only the user id, an address that is not one valid recipient
  (`EmailDelivery.IsValidRecipient`), instead of letting the bus retry it into `notifications.dead`.
  Access does not check the address's shape.
- **Accepting** (`AcceptInvitationCommand`, `POST /api/credentials/invitation`, unproxied, reached
  from the BFF's anonymous `POST /auth/invitation`) checks the password against the policy first,
  then finds the invitation by the token's hash. An unknown, used or expired token, or one sent to
  an address the user no longer holds, answers the same 404. It then gives the user a credential
  of their own choice - `LocalCredential.Choose`, or `ChangePassword` over one an administrator
  set meanwhile, neither `MustChangePassword` - ensures their local identity, verifies the address
  and removes the invitation. It reads no caller identity: the token is the only proof.
- **The token hash is the concurrency token.** A resend that commits while an accept is in flight
  makes the accept fail with 409, so an old link never works after a new one is issued; of two
  accepts of one link, one wins and the other stores nothing.
- **Resending** (`ResendInvitationCommand`, `POST /api/users/{userId}/invitation`) issues a new
  token, or the first one for a user who had none - every user who existed before invitations.
  Like setting a password, it needs every membership of the user in reach and answers 404
  otherwise. It answers 409 once the address is verified, and for a user with no local identity:
  attaching a local sign-in to somebody who uses another provider is the undecided linking flow.
- **"Set password" stays** beside it: it neither verifies the address nor cancels a pending
  invitation.

### Password reset

The owner of a **verified** address resets their own password by email (spec 025). An unverified
address still needs an administrator: a resent invitation, or "Set password".

`PasswordReset` (`Access.Domain/Users/`) mirrors `Invitation`: an aggregate keyed by the user's id -
one pending per user, a new request replaces the old - holding the SHA-256 of a one-time token
(drawn through `IInvitationTokens`), the normalized address at issue, and an expiry
`PasswordReset:Lifetime` (default **1 hour**) after issue. The raw token is stored nowhere in
Access's tables; it travels exactly as an invitation's does, through
`PasswordResetRequestedDomainEvent`, `PublishPasswordResetRequested` and
`PasswordResetRequestedMessage` in the outbox, with the same readable window.

- **Asking** (`RequestPasswordResetCommand`, `POST /api/credentials/password-reset`, unproxied,
  reached from the BFF's anonymous `POST /auth/forgot-password`) issues a reset only when a user
  holds the normalized address, it is verified, and the user has a local identity. Every other
  case - unknown, unverified, no local identity, throttled - returns normally and stores nothing;
  only an empty or over-long address is refused (400). The response time is not equalized: an
  eligible address costs one more insert (spec 025, OQ4).
- **The answer does not tell who has an account, at the edge either.** The BFF passes 400 through
  and answers 502 with no answer from Access, and **204 to every other answer**, refusals included.
  A 409 (a request losing to a completion, or two first requests for one address colliding on the
  primary key, spec 028) happens only for an eligible address, so passing it on would enumerate. The
  BFF logs the status, never the address.
- **Requests per address are throttled in Access**: at most 3 per normalized address in a **fixed**
  1-hour window from the first request (`PasswordResetThrottle`, in the cache under its own key).
  The entry carries the window's end, and every write passes the lifetime left, so the window is
  never extended: renewing it on each write, as `SignInThrottle` does, would let one request every
  50 minutes keep an address throttled forever. Every request counts, eligible or not.
- **The email** links to `{Frontend:BaseUrl}/reset-password#<token>`, states the expiry in UTC, and
  says that somebody who did not ask can ignore it. Its text is the `PasswordReset` email template
  nearest to the recipient's first membership's organization (specs 026, 027; see *Email
  templates*, and [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md), *Email templates*).
- **Completing** (`ResetPasswordCommand`, `POST /api/credentials/password-reset/complete`,
  unproxied, reached from the BFF's anonymous `POST /auth/reset-password`) checks the password
  against the policy first, then finds the reset by the token's hash, and checks again what it was
  issued under: unexpired, the user still there, still holding that address, still verified, and
  still with a local identity. Any of those failing answers the same 404. It sets the owner's own
  password - `ChangePassword`, which clears `MustChangePassword`, or `LocalCredential.Choose` - and
  removes the reset. Unlike accepting an invitation, it never adds a local identity back. It reads
  no caller identity: the token is the only proof.
- **The token hash is the concurrency token**, as for invitations: of two completions of one link
  one wins and the other answers 409; a completion racing a newer request fails, so the old link
  never works after a new one is issued. A changed address clears the verification, so a pending
  reset stops working, and changing back does not revive it.
- **"Set password" stays unchanged**, and does not cancel a pending reset: completing it later
  replaces the administrator's password with the owner's (spec 025, OQ6, OQ7).
- **Not here:** an email telling the owner their password changed, and cleaning up expired rows -
  an expired reset stays until the next request or the user's deletion, which cascades.

### Two rules that live outside the code that enforces them

- **No route that carries a password is proxied.** They sit on the `credentials` resource,
  which is deliberately absent from the BFF's route table; proxy routes are opt-in per
  resource, so leaving it out is what keeps them unreachable from a browser. Adding one would
  silently remove the guarantee below.
- **Whoever changes a password ends the sessions that belong with it.** A domain event cannot
  reach the BFF — separate process, no bus — so the BFF handles those routes itself: changing
  your own password ends your other sessions, and an administrator setting somebody else's
  ends all of theirs - their own included, when it is their own row on the Users page.
  Accepting an invitation (`POST /auth/invitation`) and completing a password reset
  (`POST /auth/reset-password`) end every session the user holds, since the password they
  belonged with is gone; inviting a user ends nothing - they have none yet. A caller that reaches Access without going through a BFF changes the
  password and leaves sessions alone, bounded by the session's own 30 minutes and 12 hours.
- **The organization switch is not proxied either.** `active-organization` is absent from the
  route table for the same reason: a browser that reached it directly would move the
  remembered organization and leave its session standing where it was.

The seeded administrator's first password arrives from configuration at startup, applied only
while no usable hash exists — otherwise the configured value would be a permanent back door
that reinstates itself on every restart. An absent value is a warning, not a refusal to
start.

## What is not here

- ⏳ **A database user per service.** Every service connects to Postgres as the same user. The
  cache is already split: since spec 030 each service has its own Valkey ACL user, and
  `customer` and `notifications` may only read `authz-*`, so the cache itself stops Customer
  writing an authorization entry. Database users per service belong to the spec that splits
  them (spec 015, Open question 13).
- ⏳ **Password reset for an unverified address.** Its owner's only recovery path is still an
  administrator setting a new password or resending an invitation — an account-takeover primitive
  in the hands of every user administrator, accepted with its name said out loud and made
  auditable by `PasswordChangedDomainEvent`. "Set password" stays available for verified users too
  (spec 025, OQ7).
- ⏳ **MFA**, and **self-service registration**.
- ⏳ **Linking a second provider to an existing account.** The model supports several
  identities per user; the flow that attaches one does not exist, and the policy for it is
  undecided.
- ⏳ **The `Application` and `EntitySubTypeAccess` dimensions** of the permission tuple
  `CLAUDE.md` describes. Enforcement runs on (`EntityTypeAccess`, `AccessType`), scoped per
  application only through the membership a role is assigned on; a role itself belongs to an
  organization, not to an application. See [10-Roles-and-Access.md](10-Roles-and-Access.md).
- ⏳ **Switching a user off.** A user can be neither blocked nor deleted, and always keeps a
  membership, so nobody can be switched off - and an application whose members have no other
  membership cannot be deleted, its 409 standing - until a user can be blocked or deleted.
  The same wait holds for a user created with a mistyped address: they keep that address
  until they can be deleted.
- ⏳ **A key of its own for each service.** Service tokens are signed with the key every service
  holds, so `iss = lumini:<svc>` binds a token to its name by configuration, not cryptography: it
  stops a misconfigured service, not a hostile one. Signing each service's tokens with a key only
  it holds is a later spec (spec 021, Open question 3).
- ⚠️ **An assigner may hand out rights they do not hold.** Decided on 2026-09-29, knowingly:
  `AssignRoleToUserCommand` is gated as `Role` `Write` over the role and is not guarded by
  `GrantGuard`, so a caller can put a role granting more than they hold on somebody's
  membership within their reach. `GrantGuard` still stops anyone creating or raising a role
  beyond their own grants, so the route runs only through roles somebody with those grants
  already made.
