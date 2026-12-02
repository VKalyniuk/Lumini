# API Endpoints

The Api layer uses a small endpoint framework from `BuildingBlocks.Api.Endpoints` so that endpoints are discovered automatically and share consistent behavior.

## IEndpoint registration

An endpoint is a class implementing `IEndpoint`:

```csharp
internal class Users : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{UserEndpoints.Resource}");
        group.MediateGet<GetUsersQuery>(UserEndpoints.GetList);
    }
}
```

Wiring:

- `AddEndpoints(assembly)` scans the assembly and registers every `IEndpoint` implementation (including `internal` ones) as transient, configures JSON (camelCase enum converter), and registers the data binder.
- `UseEndpoints()` resolves all `IEndpoint` instances and calls `MapEndpoint` on each, optionally within a `RouteGroupBuilder`.

Endpoints reuse the route constants defined in the SDK (e.g. `UserEndpoints.Resource`) so the server and the Refit client cannot drift apart.

## Mediated endpoints

`EndpointExtensions` maps endpoints straight onto MediatR, removing handler boilerplate from the Api layer:

- `MediateGet<TQuery>(pattern)` — for `IBaseQuery` requests (no body).
- `MediatePost<TCommand>(pattern)` / `MediatePut<TCommand>(pattern)` — bind a request body, then send.
- `MediateDelete<TCommand>(pattern)` — for body-less commands.

Each mediated endpoint:

1. resolves the request model (binding it via `IDataBinder`),
2. sends it through `IMediator`,
3. has the result wrapped by the `ResponseDecorator` filter.

## Data binding

`IDataBinder` / `HttpDataBinder` populate a request model from the HTTP **query string** and **route values**. The binder:

- supports `Guid`, enums (case-insensitive), nullable types, and primitives,
- lets route values take precedence over query-string values,
- uses invariant culture and silently skips unparseable input instead of throwing,
- skips read-only properties.

This is what lets a `GetUsersQuery { Skip, Take }` be populated directly from `?skip=1&take=2`.

## Response decoration

`ResponseDecorator` is an `IEndpointFilter` applied by the `Mediate*` helpers. It:

- wraps a successful result in `Result<object>.Success(...)`,
- answers a `null` result with a 404 (`"The requested resource was not found."`): a single-item query whose id matched nothing,
- maps the expected exceptions to a status and keeps their message, logged at Information: `NotAuthenticatedException` 401, `ForbiddenException` 403, `NotFoundException` 404, `BusinessRuleException` and `ConcurrencyConflictException` 409, `ArgumentException` 400,
- catches any other exception, logs it server-side with the request path, and returns `Result<object>.Failure("An unexpected error occurred.")` with 500 — **internal exception details are never sent to the client**.

The HTTP status remains `200`; success/failure is conveyed by the `Result` envelope (see [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md)).

## LeadGenSearch endpoints

`LeadGenSearch.Api/Endpoints/Searches.cs` and `Leads.cs` map the service's resources with the Mediate helpers. `Leads` (spec LG-008) is `POST /api/leads` (`SaveLeadCommand`), `GET /api/leads` (`GetLeadsQuery`), `GET`, `PUT` and `DELETE /api/leads/{id}`. Outcome statuses travel in the Result envelope: 400 for malformed save proof, triage or paging, 403 for a gate refusal and for a source search of another organization, 404 for a missing rank or a record deleted after the gate, 409 for a commit race. Spec LG-011 adds `GET /api/searches/capabilities` (`GetSearchCapabilitiesQuery`, Search Read over the active organization), mapped before the by-id route. Spec LG-016 adds `GET /api/searches/allowance` (`GetSearchAllowanceQuery`), also mapped before the by-id route; the `SearchAllowanceNoStore` middleware, mounted in `ConfigureApi` ahead of authentication, marks every answer on that path `Cache-Control: no-store`. `POST /api/searches` answers 409 when the source switch is off. The contracts are in [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md).

### Social discovery endpoint (spec LG-014)

`POST /api/searches/{id}/results/{rank}/social-discovery` (`SearchEndpoints`, `Searches.cs`, mediated; GUID and int route constraints; route values overwrite the body). The 8 KiB body limit applies. `SocialDiscoveryRequestGuard`, an endpoint filter inside the response decorator, rejects any nonempty query string with a fixed-message 400 before binding, so a query `WebsiteUrl` can never override the JSON one. The response carries `Cache-Control: no-store`. Status follows the Result envelope: 400 bad shape, 403 gate or foreign organization, 404 missing rank, 409 admission full, 500 opaque; a not-checked or failed inspection is a successful DTO with `Outcome` and `Reason`. Contract: [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md).
