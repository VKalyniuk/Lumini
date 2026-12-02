# SDK and Contracts

## SDK-first integration

**Decision:** every service publishes a typed SDK (`*.Sdk`) that owns its public contracts and a ready-to-use HTTP client. Consumers depend on the SDK, never on hand-written HTTP calls or duplicated DTOs.

What lives in `*.Sdk`:

- **DTOs** — the data shapes returned to clients (e.g. `UserDto`).
- **Commands and queries** — the request contracts, implementing the CQRS marker interfaces.
- **Client interfaces** — Refit interfaces describing the service's HTTP API.

Handlers that execute these contracts live in `*.Application`, which references `*.Sdk`.

## CQRS contracts (BuildingBlocks.Sdk)

Marker and request interfaces, all building on MediatR's `IRequest`:

```text
IBaseQuery                       IBaseCommand
   ▲                                ▲
IQuery<TResult>                  ICommand           ICommand<TResult>
   ▲                                ▲                   ▲
IPaginatedQuery<TResult>         IUpdateCommand      ICreateCommand   (ICommand<Guid>)
  (Skip/Take, → PaginatedList<TResult>)  (Id)
```

- `IQuery<TResult>` / `ICommand`, `ICommand<TResult>` — base request contracts.
- `IPaginatedQuery<TResult>` — a query with `Skip`/`Take` that returns `PaginatedList<TResult>`.
- `ICreateCommand` — returns the created entity's `Guid`.
- `IUpdateCommand` — carries the target `Id`, a `Guid`. A command whose target has another key is a plain `ICommand` carrying it: `UpdateEmailTemplateCommand` names a template by its kind, at the active organization (specs 026, 027).

**Authorization contracts** live beside them, in `BuildingBlocks.Sdk/Authorization/`, because
every service's requests declare them and every service's gate reads them:

- `RequiresPermissionAttribute` and `NoPermissionRequiredAttribute`, one of which every
  request type carries;
- `IScopedRequest` and `IOrganizationScopedRequest`, which name what a request acts on. An
  `IOrganizationScopedRequest` names the organization it acts in: a create, the one the new thing
  will belong to, or `null` for the active one; an email template request, always `null` (spec
  027). Such a request implements the property explicitly
  (`Guid? IOrganizationScopedRequest.TargetOrganizationId => ...`), as `CreateRoleCommand` does, so
  it is not serialized into the request;
- `PlatformRoot.OrganizationId`, the root organization's id as a contract can name it. It equals
  `Access.Domain`'s `Organization.RootId`, but is a separate literal, because a Domain does not
  reference an Sdk; `PlatformRootTests` pins the two together (spec 026). No request names it
  since spec 027; Notifications' Domain pins its own literal to it, where an email with no
  organization path stands;
- `EntityType`, the platform-wide catalog - `EmailTemplate = 6` is its newest member (spec 026);
- `AccessType`.

See [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md),
*The gate*.

> Contract types reference **`MediatR.Contracts`**, not the full `MediatR` package. The Sdk only needs the `IRequest` markers; the full dispatcher (and its licensing/DI weight) stays in `Application`. The versions are kept compatible so request types are shared across the boundary.

## CQRS handler abstractions (BuildingBlocks.Application)

The Application-side counterpart to the Sdk request contracts. Handlers implement these typed aliases instead of MediatR's raw `IRequestHandler<,>`, so they state intent (command vs. query) and the request/result pairing is enforced by the type system:

```text
ICommandHandler<TCommand>            : IRequestHandler<TCommand>            where TCommand : ICommand
ICommandHandler<TCommand, TResult>   : IRequestHandler<TCommand, TResult>   where TCommand : ICommand<TResult>
IQueryHandler<TQuery, TResult>       : IRequestHandler<TQuery, TResult>      where TQuery   : IQuery<TResult>
IPaginatedQueryHandler<TQuery, TItem>: IQueryHandler<TQuery, PaginatedList<TItem>>  where TQuery : IPaginatedQuery<TItem>
```

- These live in **`BuildingBlocks.Application`** (which references `MediatR` and `BuildingBlocks.Sdk`), not in the Sdk — handlers are an Application concern and are never shipped to clients.
- `IPaginatedQueryHandler<TQuery, TItem>` is stated in terms of the **item** type, so a handler reads `IPaginatedQueryHandler<GetUsersQuery, UserDto>` rather than repeating `PaginatedList<UserDto>`.
- Because each alias constrains the handler's result to the request's declared result, the response type **cannot drift** from the contract — turning the runtime resolution mismatch below into a compile-time error (see [02-Service-Architecture.md](02-Service-Architecture.md)).
- `ICreateCommand` / `IUpdateCommand` need no dedicated handler alias: they are `ICommand<Guid>` / `ICommand`, so `ICommandHandler<…, Guid>` / `ICommandHandler<…>` cover them.

### LeadGenSearch leads contracts (spec LG-008)

`LeadGenSearch.Sdk/Leads/` holds `ILeadApi : ILeadGenSearchApi` (`[RestResource("leads")]`) and the requests below; each carries `[RequiresPermission]` over `Lead` and none carries `[AllowsService]`.

| Request | Answers | Needs |
|---|---|---|
| `SaveLeadCommand` (`SourceSearchId`, `Rank`, `OrganizationId?`) | `SaveLeadResultDto { Id, Outcome }`, outcome `Added` (0) or `AlreadySaved` (1) | Lead Write over the target (`IOrganizationScopedRequest`; null is the active organization) |
| `GetLeadsQuery` (`Skip`, `Take` default 50 at most 100, `LeadStatus? Status`, `string? SourcePlaceId`) | paginated `LeadSummaryDto` | Lead Read, active organization only; no organization parameter |
| `GetLeadByIdQuery` | `LeadDto?` | Lead Read over the lead's organization |
| `UpdateLeadCommand` (`Id`, `Status`, `Note?`) | Result | Lead Write over the lead's organization |
| `DeleteLeadCommand` (`Id`) | Result | Lead Write over the lead's organization |

`LeadStatus` is `New` 0, `Reviewing` 1, `Qualified` 2, `NotInterested` 3 (camel-case JSON: `notInterested`). `LeadSummaryDto` is `Id, OrganizationId, BusinessId, Source, SourcePlaceId, MapsUrl, Status, CreatedAt, UpdatedAt`; `LeadDto` adds `SourceSearchId` and `Note`. A lead carries references and triage only, never provider content, and `BusinessId` is an opaque internal id, not a provider id. `MapsUrl` is generated from the escaped place id, never stored. Save takes no business content, status or note; the source and place id come from the stored search result at the rank. There is no bulk command: a caller submits one request per business.

#### Exact reference filter (spec LG-031)

`GetLeadsQuery.SourcePlaceId` is an optional, additive field; `ILeadApi.GetListAsync` and `GET /api/leads` are unchanged. It is a literal lookup of a saved reference: surrounding whitespace is trimmed, a null or blank value means no filter, and the rest is compared case-sensitively and exactly with the stored `SourcePlaceId` - not a substring, pattern, Maps URL or business-name search. A trimmed value longer than 256 UTF-16 code units is refused with 400 (`ArgumentException` in the handler). The bound belongs to the query only: `BusinessIdentity` has no maximum length, so a longer stored reference stays reachable through the plain list and the detail. Deploy the server before a client that sends the field, so an old server cannot ignore it silently.

#### Saved Lead sort order (spec LG-032)

`GetLeadsQuery.SortOrder` is an optional, additive field of the enum `LeadSortOrder` (`Leads/LeadSortOrder.cs`): `CreatedNewest` 0 (the default, so an omitted field keeps the earlier order), `CreatedOldest` 1 and `UpdatedNewest` 2. A value outside the enum is refused with 400 (`ArgumentException` in the handler) before any query access. `ILeadApi.GetListAsync` and `GET /api/leads` are unchanged; no endpoint, DTO or BFF route was added. Every order ends in `Id` ascending. Deploy the server before a client that sends a nondefault order, so an old server cannot ignore it silently.

### LeadGenSearch attribution and capability contracts (spec LG-011)

Additive; no migration, and every existing constructor and route is unchanged.

- **Attribution.** `PlaceAttributionDto(Provider, ProviderUri?)` in `LeadGenSearch.Sdk/Searches/`. `FoundBusinessDto` gains a non-positional init property `Attributions` (`IReadOnlyList<PlaceAttributionDto>?`, default null). The Places adapter requests `places.attributions` and always sets it: **null means unknown** (a producer that predates the property), **empty means checked, none returned**. Entries stay raw strings, never HTML, travel with their own result, and survive rank assignment (`with { Rank = ... }`) and deduplication. They are never stored: not with a Search, a Lead or in a log.
- **Capabilities.** `GetSearchCapabilitiesQuery : IQuery<SearchCapabilitiesDto>, IOrganizationScopedRequest` (Search Read, null target organization, no input, no `[AllowsService]`); `ISearchApi.GetCapabilitiesAsync` is GET `/api/searches/capabilities` (`SearchEndpoints.Capabilities`). `SearchCapabilitiesDto` has init booleans `CanRunSearch` and `CanTransformLiveResults`, both false when a field is missing. It exposes effective values only, no configuration evidence or secret.
- **Source usage policy.** `Application/Sources/SourceUsageOptions` reads the `LeadGenSources` section: `GooglePlacesEnabled` and `GooglePlacesLocalTransformsEnabled`, both **off by default**; the second is effective only with the first. `ConfigureApplication.AddApplication` registers `SourceUsageOptions.Read(configuration)` once as a singleton and `ISourceUsagePolicy` (`CanRunSearch`, `CanTransformLiveResults`), which holds no scoped state and does no provider I/O. A deployment owner records the applicable provider terms before turning a switch on.
- **Enforcement.** `RunSearch` reads the policy on every run and, when disabled, throws a `BusinessRuleException` (409, "Search is not available: running a new search is turned off.") before the organization lookup, quota reservation or any source call.

### LeadGenSearch allowance contract (spec LG-016)

`GetSearchAllowanceQuery : IQuery<SearchAllowanceDto>` (`[RequiresPermission(Search, Read)]`, no fields, no `[AllowsService]`; it also declares a null `TargetOrganizationId`, so the gate checks the active organization) is served by `ISearchApi.GetAllowanceAsync` at `GET /api/searches/allowance` (`SearchEndpoints.Allowance`). The DTO carries the active organization's daily limit, reserved, remaining and UTC reset, a coarse `SourceAllowanceState` (`Available`, `Exhausted`, `Disabled`) with the next monthly reset in the source zone, and the configured `MaxResults`, `MaxSourceRequests` and `Timeout`. The shared source counter never leaves the service; a snapshot promises no admission. The path is `Cache-Control: no-store` for every method and failure through `SearchAllowanceNoStore`, mounted before authentication.

### LeadGenSearch client registration (spec LG-007)

`ConfigureSdk` (`LeadGenSearch.Sdk`) has three `AddLeadGenSearchSdk` overloads: base address only; with `TDelegatingHandler` in every client's pipeline; and the same plus an `Action<IHttpClientBuilder> configure`, handed each client's builder once per client after the handler is attached (it forwards to `AddApiHttpClientsFor<ILeadGenSearchApi, THandler>(baseUrl, configure)`). Resource paths and serialization stay the SDK's; no request, DTO or wire contract changed. `LeadGen.Web` (`Searches/SearchClientRegistration.AddSearchPages`) registers the clients once with `SessionTokenHandler` and a 210-second `HttpClient.Timeout` on the Search client only (since spec LG-009 the callback compares the client's base address with the Search resource URI, so the Lead clients keep the factory default), and adds no retry policy: a run is a paid request and is never sent twice. Tests: `Kmg.Lumini.LeadGenSearch.Sdk.UnitTests`.

### LeadGenSearch history filters (spec LG-018)

Additive; `GET /api/searches`, `ISearchApi.GetListAsync`, `SearchSummaryDto` and the `PaginatedList` envelope are unchanged, and a caller that omits the new fields gets the same page as before.

- **Fields.** `GetSearchesQuery` (`Sdk/Searches/Queries/`) gains `SearchStatus? Status` (null is every status; the choices are the stored terminal statuses `Completed`, `Partial`, `Failed`) and `string? Text`, with `MaxTextLength` 200. Status and text combine; there is still no organization parameter.
- **Text.** Trimmed; null or blank applies no text filter. A trimmed text longer than 200 characters is refused, never truncated. It matches a literal, case-insensitive substring of the stored `Query` OR `Location`: no wildcard, regex or provider call.
- **Validation.** `Application/Searches/GetAll.cs` checks before any query runs: `Skip` < 0, `Take` <= 0, an undefined `Status` value or a too-long text throws `ArgumentException` (no parameter name, so the message reaches the caller), which `ResponseDecorator` answers 400. Default `Take` stays 50. Persistence: *Search history filters* in [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md).

### LeadGenSearch social discovery contracts (spec LG-014)

Additive; no migration. `LeadGenSearch.Sdk/SocialDiscovery/` holds `SocialDiscoveryDto(SearchId, Rank, Source, SourcePlaceId, InspectedHomepage?, CheckedAt?, WebsiteAssociationVerified, Outcome, Reason, Platforms)`, `SocialPlatformCheckDto(Platform, Status, Candidates, Truncated)`, `SocialLinkCandidateDto(Url, Confidence)` and the enums `SocialPlatform` (Instagram 0, Facebook 1, LinkedIn 2, YouTube 3), `SocialCheckStatus` (NotChecked 0, Pending 1 - client only, never emitted, Found 2, NotFound 3, Failed 4), `SocialDiscoveryOutcome` (Completed, NotChecked, Failed), `SocialDiscoveryReason` (None, MissingWebsite, FeatureDisabled, OriginNotAllowed, RobotsDenied, UnsupportedRobots, FetchFailed, Timeout, SizeLimit, UnsupportedContent, ParseFailed, RedirectRefused) and `SocialLinkConfidence` (Unverified only). `DiscoverSocialProfilesCommand : ICommand<SocialDiscoveryDto>, IOrganizationScopedRequest` carries `Id`, `Rank`, `WebsiteUrl?` (JSON only, at most 2,048 characters); `Source` and `SourcePlaceId` are derived from the stored result, never accepted. `ISearchApi.DiscoverSocialProfilesAsync` returns `Result<SocialDiscoveryDto>`. `SearchCapabilitiesDto` gains the init boolean `CanDiscoverSocialProfiles` (default false; effective value only, never the allowlist). Every response lists all four platforms in enum order; a non-Found platform has no candidates; at most eight candidates per platform, ordinal order, the rest set `Truncated`. A candidate is a link on the homepage, never a verified profile, and `WebsiteAssociationVerified` is always false. `ISourceUsagePolicy.CanDiscoverSocialProfiles` is true only with `GooglePlacesEnabled`, `SocialDiscovery:Enabled` and a nonempty `AllowedOrigins`.

**Consumer (spec LG-015).** `LeadGen.Web` calls `DiscoverSocialProfilesAsync` through the one configured typed Search client (same session handler and timeout, no second registration, no duplicated DTOs); the BFF adds only the exact POST proxy route (see *LeadGen social discovery* in [05-BFF-Topology.md](05-BFF-Topology.md)).

## Result envelope

Service responses are wrapped in a `Result<TResult>` envelope (`BuildingBlocks.Sdk.Endpoints`):

```jsonc
{ "isSuccess": true, "data": { ... }, "statusCode": "ok", "exceptionMessage": null }
```

- `Success(data)` sets `IsSuccess = true` and `StatusCode = OK`.
- `Failure(exception | message, statusCode = InternalServerError)` carries a status and a message; `Failure(exception)` copies `exception.Message` as it is. Internal details are kept out by `ResponseDecorator`, which keeps the message only for Lumini's own expected exceptions and `ArgumentException` and answers anything else with a generic 500.
- `Data` is omitted from the wire when it is the default (`JsonIgnoreCondition.WhenWritingDefault`). A refusal is written as `Result<object>` and read back as the request's own `Result<T>`; for a value type such as a create's `Guid`, a `"data": null` would make the reader throw and turn every refused create into a fault. An omitted value reads back as the same default, so nothing is lost.
- The HTTP status stays `200`; the logical outcome lives in the envelope. This keeps Refit from throwing on logical failures, so the client always receives a typed `Result`.

The envelope is applied on the server by the `ResponseDecorator` endpoint filter — see [04-Api-Endpoints.md](04-Api-Endpoints.md).

## Pagination

`PaginatedList<TData>` (`BuildingBlocks.Sdk.Models`) carries `Skip`, `Take`, `TotalCount`, and `Items`.

> Contracts use the **concrete** `PaginatedList<T>`, not the `IPaginatedList<T>` interface. System.Text.Json cannot deserialize into an interface, so clients must receive a concrete type.

## HTTP clients (Refit)

Clients are Refit interfaces marked with `[RestResource("...")]` and inheriting a per-service marker interface (itself an `IKmgHttpClient`).

Registration is convention-based via `AddApiHttpClientsFor<TClient>(baseUrl)` (`BuildingBlocks.Sdk.HttpClient`):

- scans the SDK assembly for client interfaces assignable to `TClient`,
- reads the resource segment from `[RestResource]`,
- registers a Refit client with base address `{baseUrl}/api/{resource}` and shared JSON settings (web defaults + camelCase enum converter).

An overload accepts a `DelegatingHandler` type for cross-cutting concerns such as auth-token forwarding.

Two further overloads (spec LG-006) take `Action<IHttpClientBuilder> configure`, with or without the handler type, and invoke it once per registered resource client after the optional handler is attached; `AddAccessSdk<TDelegatingHandler>(baseUrl, configure)` forwards to them. Existing signatures are unchanged. `ServiceDefaults` installs standard resilience on factory clients, so a caller that must not replay requests removes it in the callback (`client.RemoveAllResilienceHandlers()`, as LeadGen's caller Access registration does).

Each SDK exposes a thin `AddXxxSdk(baseUrl)` extension that calls `AddApiHttpClientsFor` for its marker interface, so a consumer registers a whole service's clients in one line.

`Notifications.Sdk` holds the email templates' contracts (specs 026, 027): the marker `INotificationsApi` (`[ServiceAudience("notifications")]`), `IEmailTemplateApi` on the resource `email-templates` (`GetListAsync`, `GetAsync`, `UpdateAsync`, `RemoveOverrideAsync`; `DELETE /api/email-templates/{kind}` is `EmailTemplateEndpoints.RemoveOverride`), `AddNotificationsSdk`, `EmailTemplateKind` (`Invitation = 1`, `PasswordReset = 2`), `EmailTemplateSource` (`Default = 0`, `Inherited = 1`, `Overridden = 2`), `EmailTemplateSummaryDto` and `EmailTemplateDto` (each with `Source` and `SourceOrganizationId`, the organization whose override is shown, `null` for `Default`), `GetEmailTemplatesQuery`, `GetEmailTemplateQuery`, `UpdateEmailTemplateCommand` and `RemoveEmailTemplateOverrideCommand`. Every one of them acts in the caller's active organization (`TargetOrganizationId => null`) and carries no organization of its own. The route value `{kind}` is the enum member's name (`/api/email-templates/Invitation`); in a JSON body the kind is camelCase, as every enum is. `Platform.Web` registers it beside the Access and Customer SDKs.

### Reading the caller's facts from Access

A service whose gate needs the caller's context and organization ancestries on a cache miss reads them from Access through **`Kmg.Lumini.Access.Sdk.Gate`**, not by calling `Access.Sdk` itself: `AddAccessGateSources(accessAddress)` registers `IUserContextSource` and `IOrganizationAncestrySource` over the `authorization` resource, with the caller's token forwarded. It publishes no wire contract. Customer and Notifications use it (spec 026); see [02-Service-Architecture.md](02-Service-Architecture.md) and [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md), *A second service that authorizes*.

## Integration messages

A message one service publishes over the bus is a contract too, and lives where its calls do: a record implementing `IIntegrationMessage` (`BuildingBlocks.Sdk/Messaging/`) in the publishing service's `*.Sdk`, under `Messages/` - today `Access.Sdk/Messages/OrganizationDeletedMessage(Guid OrganizationId)`, `UserInvitedMessage(Guid UserId, string Email, string FirstName, string Token, DateTimeOffset ExpiresAt, IReadOnlyList<Guid>? OrganizationAncestry = null)` and `PasswordResetRequestedMessage` of the same shape. `OrganizationAncestry`, added by spec 027, is the recipient's first membership's organization and each one above it, nearest first; `null` (also what a message published before it deserializes to, pinned by `UserInvitedMessage_WithoutAncestry_DeserializesWithNone`) means the Platform root. A consumer references the publisher's SDK for it, as the Application layers of Customer and Notifications reference `Access.Sdk` (specs 022, 024, 025).

- The record's name is the message's name and its routing key, so a message is **never renamed** once published.
- It changes only by **adding optional fields**; a consumer ignores what it does not know.
- It has no members of its own for the envelope: the message id and the time it was raised are the outbox's.

How it is published and consumed is in [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md).
