# Service Architecture

Every backend **domain/API service** follows the same internal shape so that the codebase is uniform across zones. Access (`src/Access`), Customer (`src/Customer`) and Notifications (`src/Notifications`) each have this shape, each in a zone of its own. LeadGenSearch (`src/LeadGenSearch`, specs LG-003, LG-005) has the same shape: caller authentication, the authorization gate, a schema, a message handler and an HTTP API for searches and, since spec LG-008, for leads (reference-only saved businesses with triage; the same service, schema and gate, no new runtime service, BFF route or queue). Notifications got its HTTP API, the email templates, in spec 026: its `*.Api` configures caller authentication like Customer's, and its `*.Application` registers the same authorization gate; its message handlers still pass no gate (spec 023). The frontend projects in the `Platform` zone are exceptions: the BFF (`Platform.Bff`) is a YARP host + WASM host, and the web client (`Platform.Web`) is a Blazor WebAssembly app — neither uses the five-project layering below. See [05-BFF-Topology.md](05-BFF-Topology.md).

## Layers and projects

A service is composed of five projects:

| Project | Responsibility |
|---|---|
| `*.Domain` | Rich domain model, entities, domain logic. No outward dependencies. |
| `*.Application` | Use cases: CQRS handlers, application services. Orchestrates the domain. |
| `*.Infrastructure` | Technical concerns: persistence, external integrations. Implements Application abstractions. |
| `*.Api` | HTTP host: minimal API endpoints, composition root. |
| `*.Sdk` | Public contracts (DTOs, commands, queries) and a typed HTTP client for consumers. |

**One project in a service zone sits outside the five:** `Kmg.Lumini.Access.Sdk.Gate` (spec 026). It holds the Access-backed sources another service's authorization gate asks on a cache miss - `AccessUserContextSource` (`IUserContextSource`), `AccessOrganizationAncestrySource` (`IOrganizationAncestrySource`) and the `ForwardCallerTokenHandler` that forwards the caller's token to Access - all `internal`, behind one extension, `AddAccessGateSources(accessAddress)`. Customer, Notifications and LeadGenSearch call it from their `*.Infrastructure` with `http://accessapi`. It is not part of `Access.Sdk` because it needs `BuildingBlocks.Application` and the ASP.NET framework (for the inbound request), and `Access.Sdk` references only `BuildingBlocks.Sdk`, so a consumer that only calls Access gains neither. It is not named `Access.Sdk.Authorization` because `Access.Sdk` already has an `Authorization` namespace.

**Frontend BFFs share one persistence owner** (spec LG-006): `Platform.Bff` and `LeadGen.Bff` both call `AddBffInfrastructure` and `MigrateBffDatabaseAsync` from `Kmg.Lumini.BuildingBlocks.Bff.Infrastructure`, which owns the `bff` schema (sessions and Data Protection keys) with its existing migration history. Neither BFF owns a database project of its own, and no backend service references it.

## Reference graph

```text
Api ──────────► Application ──────────► Domain
 │                   │
 │                   └──► Sdk
 └──► (each layer also references its BuildingBlocks counterpart)

Infrastructure ──► Application
Sdk ──────────────► BuildingBlocks.Sdk
```

Rules:

- Dependencies point inward: `Api → Application → Domain`.
- `Infrastructure → Application` (it implements interfaces declared there).
- Each layer references the matching BuildingBlocks layer (`Access.Api → BuildingBlocks.Api`, etc.).
- Contracts that cross the wire (DTOs, commands, queries) live in `*.Sdk`, so `Application` references `Sdk`. See [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md).

## Architectural style

- **Clean Architecture** — dependencies point toward the domain; outer layers depend on inner ones, never the reverse.
- **DDD with a Rich Domain Model** — behavior lives in the domain, not in anemic data bags.
- **CQRS** — reads and writes are explicit, expressed as queries and commands dispatched through MediatR.

## Dependency injection composition

Each layer exposes its own `Configure*` registration extension; `Program.cs` is only a composition root that chains them.

- `*.Application` → `AddApplication()` registers MediatR (handlers from the Application assembly) and application services; most services pass it the configuration.
- `*.Infrastructure` → `builder.AddInfrastructure()` registers the service's persistence and its other adapters; `app.MigrateDatabaseAsync()` applies the service's pending migrations at startup.
- `*.Api` → `AddApi(configuration)` / `UseApi()` wrap endpoint registration and mapping.

Example composition root:

```csharp
builder.AddServiceDefaults();   // Aspire defaults — see 06-Orchestration.md
builder.Services.AddApplication(builder.Configuration);
builder.AddInfrastructure();
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();
await app.MigrateDatabaseAsync();
await app.SeedAdministratorAsync(); // Access only
app.MapDefaultEndpoints();      // /health, /alive
app.UseApi();
app.Run();
```

**Rationale:** each project owns its own wiring, so adding a service or endpoint does not require editing `Program.cs`, and the host stays free of layer-specific knowledge. `AddServiceDefaults()` / `MapDefaultEndpoints()` come from the shared `ServiceDefaults` project ([06-Orchestration.md](06-Orchestration.md)).

## CQRS handler caveat

A MediatR handler's declared response type must **exactly** match the result type of the `IQuery<T>` / `IPaginatedQuery<T>` it handles. MediatR resolves handlers by the closed `IRequestHandler<TRequest, TResponse>` type, so a mismatch (e.g. returning an interface where the query declares a concrete type) fails handler resolution **at runtime**, not at compile time.

To remove this footgun, implement the typed handler abstractions — `IQueryHandler<TQuery, TResult>`, `IPaginatedQueryHandler<TQuery, TItem>`, `ICommandHandler<TCommand[, TResult]>` (`BuildingBlocks.Application`) — rather than raw `IRequestHandler<,>`. Each constrains the handler's result to the request's declared result, so a mismatch becomes a **compile error**. See the handler abstractions in [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md).

## LeadGenSearch social discovery (spec LG-014)

An explicit, transient look at one result's website homepage for social profile links. Nothing is stored, cached, queued or logged with content; the result goes only to the caller. The contract is in [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md), the authorization in [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

- **Handler order** (`Application/SocialDiscovery/DiscoverSocialProfiles`): shape-validate Id, Rank and the URL (400, no echo) -> active organization (403 without) -> `IRequestAuthorizer` on `GetSearchByIdQuery` -> the search's organization must equal the active one (403) -> the result at the rank (404) -> `ISourceUsagePolicy.CanDiscoverSocialProfiles` (NotChecked/FeatureDisabled) -> missing URL (MissingWebsite) -> exact-origin allowlist (OriginNotAllowed) -> deadline starts -> `ISocialDiscoveryAdmission.TryAdmit` (409 "try again in a minute") -> `IWebsiteSocialDiscovery.DiscoverAsync`. No outbound work, admission or fetch happens before the permission and proof steps.
- **Options** `SocialDiscovery` (`SocialDiscoveryOptions`, declared in Application, read once and registered as a singleton by `ConfigureInfrastructure`): `Enabled=false`, `AllowedOrigins=[]`, `InternalNetworks=[]` (CIDRs, added to the mandatory non-public exclusions), and bounds `Timeout` 10 s, `RobotsBytes` 64 KiB, `HomepageBytes` 512 KiB, `ResponseHeaderBytes` 16 KiB, `InFlightPerOrganization` 1, `StartsPerOrganizationPerMinute` 5, `InFlightGlobally` 4, `OrganizationKeys` 1024. The bounds are ceilings: a configured value above its own ceiling (the default listed), non-positive, or an invalid origin/CIDR fails startup. `Api/appsettings.json` holds the safe defaults.
- **Infrastructure** (`LeadGenSearch.Infrastructure/SocialDiscovery/`): `WebsiteSocialDiscovery` (composition: robots first, homepage only after an allowing robots result), `SafeWebsiteHttpClient` (named client `website-social-discovery`: anonymous, no redirects/cookies/proxy/decompression/resilience/loggers, `LuminiLeadGen/1.0`; `ConnectCallback` connects only to an address `PublicAddressPolicy` accepted from the one resolution it made, TLS keeps the original host), `PublicAddressPolicy`, `IWebsiteAddressResolver`/`IWebsiteConnector` seams, `WebsiteOrigin` (canonical origin), `Parsing/ConservativeRobotsPolicy`, `Parsing/HomepageLinkTokenizer`, `Parsing/SocialProfileLinks` (platform path rules), `SocialDiscoveryAdmission` (singleton, injected `TimeProvider`).
- **Admission is per process.** The limits are per replica: N replicas allow N times the in-flight and per-minute starts. They bound resources, not a deployment quota. A started operation is never refunded; slots are released on every exit.
- **URL rules exist twice.** `Application/SocialDiscovery/SubmittedWebsite` (request-time 400) and `Infrastructure/SocialDiscovery/WebsiteOrigin` (allowlist and fetch) both canonicalize an origin, because Application may not reference Infrastructure. A change to one must change the other; both have tests.
- **Operator pre-enable checks.** Before setting `Enabled` and listing an origin: record the permitted automated access and use of that website's data (LG-011, LG-DEC-16); verify from the deployed pod that egress to cluster, node, metadata and private ranges is denied (network policy), and list the deployment's internal CIDRs in `InternalNetworks`. The unit tests prove the address policy, not the deployment's network.
- **Telemetry (spec LG-041).** An inspection leaves one log line (outcome, reason, duration, request and candidate counts) and nothing else: no span, because the handler has `ActivityHeadersPropagator = null` and the runtime then builds no diagnostics handler; no exported HTTP metrics, because `SafeWebsiteHttpClient.CreateHandler` sets `UnexportedMeterFactory` (one cached meter `Kmg.Lumini.LeadGenSearch.SocialDiscovery.Transport`, registered under its own type, never as `IMeterFactory`); and `dns.lookup.duration` keeps only `error.type` (`SocialDiscoveryTelemetry.DnsLookupView`, a service-wide View: the runtime has no per-client switch, so LeadGenSearch's other lookups lose their host too). `ServiceDefaults` is unchanged. Constraints: no service that runs discovery subscribes the experimental System.Net NameResolution, Sockets or Http.Connections activity sources (they emit spans with the host), subscribes that meter by name or wildcard, or sets a propagator on the website handler. Open residual: the dashboard check that the handler records on the factory's meter (needs the AppHost with discovery enabled).
