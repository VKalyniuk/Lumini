# 021 - An identity for a service

- **Status:** Implemented
- **Tier:** 2
- **Services:** BuildingBlocks (Api, Application, Infrastructure, Sdk), Platform.Bff, Access, Host
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/05-BFF-Topology.md, docs/Architecture/06-Orchestration.md

Tier 2: it touches authentication - a new kind of caller every service must recognise and the
gate must decide for - in BuildingBlocks pieces every service composes, and it adds deployment
configuration.

## Problem

Every caller a Lumini service recognises is a person. The BFF's `CallerTokenFactory.Mint(Session,
string audience)` (`Platform.Bff/Auth/CallerTokenFactory.cs`) is the only place a caller token is
minted, from a session: `sub` and `idp` (the identity), `app`, `org`, signed with the shared
`CallerToken:SigningKey` under the issuer `lumini:bff`. On the receiving side
`HttpCallerIdentity.Current` (`BuildingBlocks.Api/Identity/`) returns a `Caller(Issuer, Subject,
ApplicationId, ActiveOrganizationId)` only when both `idp` and `sub` are present, and
`UserContextProvider` then maps that identity to a user.

So nothing in the platform can call another service except while relaying a person's request.
`11-Authentication-and-Authorization.md` records it as the ⏳ *An identity for a service*, and the
work that is coming needs it:

- an **outbox relay** (the next spec) runs in the background, after the commit, with no request
  and no person behind it;
- the **Notifications service** will be called by that relay;
- the cost visible today: **nothing validates `Bff:ApplicationId`** (`05-BFF-Topology.md`, *Sign-in
  and the session*). The BFF could ask Access whether the application exists, but only
  anonymously, and the anonymous answer is a refusal that looks exactly like a wrong id.

## Outcome

- **A service can mint a caller token for itself.** A new `ServiceTokenFactory`
  (`BuildingBlocks.Infrastructure`) mints, per call, a token with the claim `svc` naming the
  calling service (`access`, `customer`, `platform`, later `notifications`), the destination's
  audience (`lumini:<cluster id>`, as today), the issuer `lumini:<svc>`, the same signing key, and
  the same short lifetime as the BFF's (`CallerTokenOptions.Lifetime`, 2 minutes). It carries no
  `sub`, `idp`, `app` or `org`: a service is nobody's identity, belongs to no application and
  stands in no organization.
- **An outbound SDK client can carry it, and its SDK says where it goes.** Each SDK's marker
  interface declares the service it belongs to with a new `[ServiceAudience("<cluster id>")]`
  (`BuildingBlocks.Sdk/HttpClient/`): `IAccessApi` is `[ServiceAudience("access")]`,
  `ICustomerApi` is `[ServiceAudience("customer")]`. The audience is `lumini:<cluster id>`, the
  convention `CallerTokenAudience.For` already uses in the BFF. A `ServiceTokenHandler<TClient>`
  (a `DelegatingHandler`, next to the factory) reads the attribute off `TClient` and attaches a
  fresh service token for that audience, so a service registers a client with
  `AddApiHttpClientsFor<IAccessApi, ServiceTokenHandler<IAccessApi>>` the way Customer registers
  `ForwardCallerTokenHandler` today. Nothing is configured per client, so a registration cannot
  name the wrong audience; a marker without the attribute throws when its handler is first
  used, naming the marker.
- **A receiving service recognises a service caller, and keeps it apart from a person.**
  `ICallerIdentity` gains `Service`, returning a new `ServiceCaller(string Name)`
  (`BuildingBlocks.Application/Identity/`), or `null`. `HttpCallerIdentity`:
  - reads `svc` into `Service` only when the token's issuer is exactly `lumini:<svc>`, so a token
    cannot name one service while signed as another;
  - treats a token carrying both `svc` and `sub`/`idp` as **neither** - `Current` and `Service`
    are both `null` - because a caller that is a person and a service at once is a forgery or a
    bug, and either way must not pass;
  - applies the same audience rule it applies to people (`AcceptsAudienceAttribute`).
- **Every service validates the issuers it trusts.** `AddCallerAuthentication` accepts the BFF's
  issuer (`CallerToken:Issuer`) plus the service issuers listed under
  `CallerToken:ServiceIssuers` (e.g. `lumini:platform`). A service not listed is refused by the
  bearer handler, and the request arrives with nobody behind it.
- **Who you are is checked before what you may do.** A request type that admits a service but
  declares nothing for people (no `[RequiresPermission]`, no `[NoPermissionRequired]`) answers
  **401** (`NotAuthenticatedException`) to a request with neither a person nor a service behind
  it - no token, an expired one, or one from an issuer not listed - and **403** only to a caller
  that is known but not admitted: a person, or a service it does not name. So a service with a
  wrong key or issuer sees an authentication failure, not a missing permission. Requests that
  declare a rule for people keep answering as they do today.
- **The gate decides for a service by name, and silence is refusal.** A request type admits a
  service only by declaring `[AllowsService("<name>")]` (new, `BuildingBlocks.Sdk/Authorization/`),
  once per service it admits. In `RequestAuthorizer.AuthorizeAsync`, when the caller is a service:
  - a request type naming that service passes, and nothing else about it is checked - no user
    context, no membership, no active organization, no permission tuple: a service holds no
    grants;
  - every other request type is refused with `ForbiddenException` ("'<request>' does not admit
    the service '<name>'"), **including** `[NoPermissionRequired]` ones: those are open to any
    person, and a service is not one;
  - `[AllowsService]` on a request type does not change what a person needs: the request's
    `[RequiresPermission]` or `[NoPermissionRequired]` still governs people.
- **No user context is loaded for a service.** `UserContextProvider` and `CallerContext` are never
  asked for one; a handler that does ask (`ICallerScope`, `ICallerContext`) gets what it gets for
  nobody - `NotAuthenticatedException` from the provider - so a request admitting a service must
  not depend on a person. That is the provider's existing behaviour when `ICallerIdentity.Current`
  is `null`, which it is for a service, already pinned by
  `UserContextProviderTests.GetAsync_WithNoCaller_ThrowsNotAuthenticated`; no new test.
- **First consumer: the BFF validates `Bff:ApplicationId` at startup** (Open question 1). The BFF
  asks Access whether the application exists, with a service token (`svc = platform`), through a
  new `GetApplicationExistsQuery` (`GET /api/applications/{id}/exists`, answering `bool`). It is
  a new query rather than `GetApplicationByIdQuery`, because that one answers only within the
  caller's reach (`ICallerScope`), which a service does not have. The new query declares
  `[AllowsService("platform")]` and nothing for people, so a person calling it - it sits under
  the proxied `applications` resource - is refused, by *silence is refusal*. The check runs while
  the host starts, before it serves:
  - Access answers that the application exists - the BFF starts;
  - Access answers that it does not - the BFF stops at once, without retrying, with a message
    naming the id;
  - Access does not answer - the BFF retries every 5 seconds for up to 60 seconds, then stops
    with a message saying Access could not be reached and the last status it saw. **Only a
    successful response carrying `true` or `false` is an answer**; anything else is not:
    unreachable, a timeout, any non-success status, 401 and 403 included. That is `11`'s *a
    failure is not a refusal*, and it also rides out an Access that is still the previous
    version - which has no such route and answers 404 - while the two releases roll out. That
    rides out Access being redeployed in k3s, where the `access` and `platform` releases deploy
    independently (Open question 1); under the AppHost the BFF already waits for Access
    (`WaitFor(accessApi)`).

  The interval and the deadline come from a `TimeProvider`, so the retries are tested without
  waiting. The check calls Access through a client of its own, built with
  `ServiceTokenHandler<IAccessApi>`: the BFF's registered Access SDK clients carry the person's
  token (`AddAccessSdk<CallerTokenHandler>` in `ConfigureAuth`), and an SDK interface can be
  registered with only one handler. That removes the bullet *Nothing validates
  `Bff:ApplicationId`* from `05-BFF-Topology.md`.

An observer can check it: start the AppHost with a mistyped `Bff:ApplicationId`, and the BFF
refuses to start naming it; start it correctly, and it starts. A service token sent to an
endpoint that does not admit its service answers 403 inside the `Result` envelope.

## Out of scope

- **The outbox and the Notifications service** - the next specs, which use this.
- **Asymmetric keys per service.** Every service still holds the one symmetric key, so a service
  could already mint a token in any name, a person's included; `11` says it out loud ("the
  audiences separate services by configuration, not by cryptography"). Signing each service's
  tokens with a key only it holds is a later spec (Open question 3).
- **Grants for services.** A service is admitted per request type by name, not through roles,
  `EntityTypeAccess` or the permission tuple `CLAUDE.md` describes for people (Open question 2).
- **A service acting on behalf of a person.** A call made while relaying a person's request keeps
  forwarding the person's token (`ForwardCallerTokenHandler`); this spec adds nothing to it.
- **Service tokens from a browser.** The BFF never hands one out, and `ProxyRoutesTests` already
  keeps service-only resources off its route table.

## Contracts

- `BuildingBlocks.Sdk/HttpClient/ServiceAudienceAttribute` - new: `[ServiceAudience(string
  clusterId)]` on an SDK marker interface; `IAccessApi` and `ICustomerApi` carry it.
- `BuildingBlocks.Sdk/Authorization/AllowsServiceAttribute` - new: `[AllowsService(string
  service)]`, `AllowMultiple = true`, on a request type. Its argument is the service's `svc` name.
- `Access.Sdk` (if Open question 1 keeps the BFF as the first consumer): new
  `GetApplicationExistsQuery { Guid Id }` : `IQuery<bool>`, `[AllowsService("platform")]` only, on
  `IApplicationApi` as `GET /api/applications/{id}/exists`; its handler in
  `Access.Application/Applications/` reads `IReadDb.Applications` and asks nothing of
  `ICallerScope`. No existing contract changes.
- Configuration: `CallerToken:ServiceName` (the `svc` a service mints under) and
  `CallerToken:ServiceIssuers` (the service issuers it accepts), set by the AppHost
  (`src/Host/Kmg.Lumini.AppHost/AppHost.cs`) and by `deploy/values/<service>-dev.yaml`. What
  each service gets in this spec:

  | Service | `CallerToken:ServiceName` | `CallerToken:ServiceIssuers` |
  |---|---|---|
  | BFF (`platformbff`, `platform-dev.yaml`) | `platform` | - : it validates no caller tokens |
  | Access (`accessapi`, `access-dev.yaml`) | - : it mints none yet | `lumini:platform` |
  | Customer (`customerapi`, `customer-dev.yaml`) | - | - |

  A service that later mints or accepts service tokens adds its row in its own spec.

## Domain

No aggregate, domain event or migration. The pieces, by layer:

- `BuildingBlocks.Application/Identity/` - `ServiceCaller(string Name)`; `ICallerIdentity.Service`.
- `BuildingBlocks.Api/Identity/` - `HttpCallerIdentity` reads `svc` and the issuer binding;
  `CallerAuthentication.AddCallerAuthentication` adds `CallerToken:ServiceIssuers` to the valid
  issuers.
- `BuildingBlocks.Application/Authorization/` - `RequestAuthorizer` decides a service caller before
  anything about a person; `AuthorizationBehavior` is unchanged.
- `BuildingBlocks.Infrastructure` - `ServiceTokenFactory` and `ServiceTokenHandler`, with the JWT
  package they need (today only `BuildingBlocks.Api` references `Microsoft.AspNetCore.Authentication.JwtBearer`).
  Infrastructure rather than Api: the callers are background workers and SDK clients, which
  `CLAUDE.md`'s layering puts in a service's `*.Infrastructure`.
- `Platform.Bff` - the startup check, an Access SDK client registered with `ServiceTokenHandler`.
- `Access.Sdk`, `Access.Application`, `Access.Api` - `GetApplicationExistsQuery`, its handler, and
  its endpoint in `Endpoints/Applications.cs`.

`docs/Architecture/` at merge: `11` - a section on service callers replacing the ⏳, and a new ⏳
for per-service asymmetric keys (Open question 3); `05` - the
`Bff:ApplicationId` bullet; `06` - the new configuration keys.

**`CLAUDE.md` changes too** (Open question 2), in its own task: the authorization principle gains
that a service - not a person - is admitted per request type by name through `[AllowsService]`,
outside the permission tuple, and holds no roles or grants. Without that sentence the code would
contradict a prescriptive rule, which `CLAUDE.md`'s *Authority* table makes a defect in the code.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Api.UnitTests
- HttpCallerIdentityTests
  - Service_WithASvcClaimAndItsOwnIssuer_IsTheService
  - Service_WithASvcClaimUnderAnotherIssuer_IsNull
  - Service_WithBothSvcAndSub_IsNull
  - Current_WithBothSvcAndSub_IsNull
  - Service_WithoutASvcClaim_IsNull
  - Service_ForAnotherAudienceOnAnEndpointThatDoesNotAcceptIt_IsNull
- CallerAudienceTests (where the existing AddCallerAuthentication_* tests live)
  - AddCallerAuthentication_WithServiceIssuers_AcceptsThemBesideTheBffIssuer
  - AddCallerAuthentication_WithNoServiceIssuers_AcceptsOnlyTheBffIssuer

Kmg.Lumini.BuildingBlocks.Application.UnitTests
- RequestAuthorizerTests
  - AuthorizeAsync_ServiceNamedByTheRequest_Allows
  - AuthorizeAsync_ServiceNotNamedByTheRequest_IsForbidden
  - AuthorizeAsync_ServiceOnANoPermissionRequiredRequest_IsForbidden
  - AuthorizeAsync_ServiceNamedByTheRequest_ReadsNoUserContext
  - AuthorizeAsync_PersonOnARequestThatAllowsAService_StillNeedsThePermission
  - AuthorizeAsync_PersonOnARequestDeclaringOnlyAService_IsForbidden
  - AuthorizeAsync_NobodyOnARequestDeclaringOnlyAService_IsNotAuthenticated

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- ServiceTokenFactoryTests
  - Mint_CarriesTheServiceNameAndItsIssuer
  - Mint_CarriesTheDestinationAudience
  - Mint_CarriesNoPersonApplicationOrOrganization
  - Mint_ExpiresAfterTheConfiguredLifetime
  - Mint_WithNoSigningKey_Throws
- ServiceTokenHandlerTests
  - SendAsync_AttachesAServiceTokenForTheAudienceItsMarkerDeclares
  - SendAsync_MintsAFreshTokenForEachRequest
  - SendAsync_WithAMarkerDeclaringNoAudience_ThrowsNamingTheMarker

Kmg.Lumini.Access.Application.UnitTests
- ContractDeclarationTests
  - AccessApi_DeclaresTheAccessAudience
  - GetApplicationExistsQuery_AllowsOnlyThePlatformService
- GetApplicationExistsTests
  - Handle_ForAnExistingApplication_IsTrue
  - Handle_ForAnUnknownApplication_IsFalse
  - Handle_AsksNothingOfTheCallerScope

Kmg.Lumini.Customer.Application.UnitTests
- SubscriptionContractsTests
  - CustomerApi_DeclaresTheCustomerAudience

Kmg.Lumini.Platform.Bff.UnitTests
- ApplicationCheckTests
  - EnsureApplicationExists_WhenAccessHasIt_Passes
  - EnsureApplicationExists_WhenAccessDoesNotHaveIt_ThrowsNamingTheIdWithoutRetrying
  - EnsureApplicationExists_WhenAccessAnswersAfterARetry_Passes
  - EnsureApplicationExists_WhenAccessStaysUnreachable_ThrowsAfterTheDeadline
  - EnsureApplicationExists_WhenAccessRefusesTheToken_RetriesThenThrowsNamingTheStatus
  - EnsureApplicationExists_SendsAServiceToken
```

Names follow the existing test classes where one exists (`RequestAuthorizerTests`,
`ContractDeclarationTests`); `/plan` checks the rest against the real class names.

## Plan

Inside out: what a caller is (Application), how a token says so (Api), where an SDK goes (Sdk),
how a service mints one (Infrastructure), then the first consumer on both ends (Access, BFF),
then the rule in `CLAUDE.md`. Every task builds and leaves behaviour unchanged for people; a
service token is recognised from task 2, minted from task 4, and used from task 6.

`docs/Architecture/` is folded in by `/implement` at close-out.

**No migration.** **Contracts:** task 1 adds `AllowsServiceAttribute`, task 3
`ServiceAudienceAttribute` on two SDK markers, task 5 a new query - all additive.
**Deployment order:** none required. Access and the BFF deploy independently on merge; a BFF
that starts before the new Access retries while it gets no answer (a 404 from the old version
is not one) and passes once Access is up. An Access rollout longer than 60 seconds costs BFF
restarts until it finishes - accepted (Open question 1).

## Tasks

- [x] 1. feat(authorization): the gate admits a service by name, and only that
  - `BuildingBlocks.Application/Identity/`: `ServiceCaller(string Name)`; `ICallerIdentity.Service`.
    `HttpCallerIdentity.Service` returns `null` until task 2.
  - `BuildingBlocks.Sdk/Authorization/AllowsServiceAttribute` (new contract, additive).
  - `RequestAuthorizer`: takes `ICallerIdentity`; decides a service caller first; answers 401 to
    nobody and 403 to a person on a request declaring only a service.
  - Tests (`RequestAuthorizerTests`, BuildingBlocks.Application):
    `AuthorizeAsync_ServiceNamedByTheRequest_Allows`,
    `AuthorizeAsync_ServiceNotNamedByTheRequest_IsForbidden`,
    `AuthorizeAsync_ServiceOnANoPermissionRequiredRequest_IsForbidden`,
    `AuthorizeAsync_ServiceNamedByTheRequest_ReadsNoUserContext`,
    `AuthorizeAsync_PersonOnARequestThatAllowsAService_StillNeedsThePermission`,
    `AuthorizeAsync_PersonOnARequestDeclaringOnlyAService_IsForbidden`,
    `AuthorizeAsync_NobodyOnARequestDeclaringOnlyAService_IsNotAuthenticated`.
- [x] 2. feat(identity): recognise a service caller token
  - `HttpCallerIdentity.Service`: `svc` bound to `iss = lumini:<svc>`; `svc` with `sub`/`idp` is
    neither; the audience rule as for people.
  - `CallerAuthentication.AddCallerAuthentication`: `CallerToken:ServiceIssuers` beside
    `CallerToken:Issuer`.
  - Tests: `HttpCallerIdentityTests` - `Service_WithASvcClaimAndItsOwnIssuer_IsTheService`,
    `Service_WithASvcClaimUnderAnotherIssuer_IsNull`, `Service_WithBothSvcAndSub_IsNull`,
    `Current_WithBothSvcAndSub_IsNull`, `Service_WithoutASvcClaim_IsNull`,
    `Service_ForAnotherAudienceOnAnEndpointThatDoesNotAcceptIt_IsNull`;
    `CallerAudienceTests` - `AddCallerAuthentication_WithServiceIssuers_AcceptsThemBesideTheBffIssuer`,
    `AddCallerAuthentication_WithNoServiceIssuers_AcceptsOnlyTheBffIssuer`.
- [x] 3. feat(sdk): an SDK marker names the service it goes to
  - `BuildingBlocks.Sdk/HttpClient/ServiceAudienceAttribute` (new contract, additive);
    `IAccessApi` is `[ServiceAudience("access")]`, `ICustomerApi` `[ServiceAudience("customer")]`.
  - Tests: `ContractDeclarationTests.AccessApi_DeclaresTheAccessAudience`;
    `SubscriptionContractsTests.CustomerApi_DeclaresTheCustomerAudience`.
- [x] 4. feat(identity): a service mints its own caller token
  - `BuildingBlocks.Infrastructure`: `ServiceTokenFactory`, `ServiceTokenHandler<TClient>`, the
    options they read (`CallerToken:ServiceName`, `:SigningKey`, the 2-minute lifetime), and the
    JWT package reference.
  - Tests: `ServiceTokenFactoryTests` - `Mint_CarriesTheServiceNameAndItsIssuer`,
    `Mint_CarriesTheDestinationAudience`, `Mint_CarriesNoPersonApplicationOrOrganization`,
    `Mint_ExpiresAfterTheConfiguredLifetime`, `Mint_WithNoSigningKey_Throws`;
    `ServiceTokenHandlerTests` - `SendAsync_AttachesAServiceTokenForTheAudienceItsMarkerDeclares`,
    `SendAsync_MintsAFreshTokenForEachRequest`,
    `SendAsync_WithAMarkerDeclaringNoAudience_ThrowsNamingTheMarker`.
- [x] 5. feat(access): answer whether an application exists, to the platform service
  - `Access.Sdk`: `GetApplicationExistsQuery` (`[AllowsService("platform")]` only) on
    `IApplicationApi`, `GET /api/applications/{id}/exists` - **new SDK contract, additive**.
  - `Access.Application/Applications/`: its handler over `IReadDb.Applications`; `Access.Api`:
    the endpoint in `Endpoints/Applications.cs`.
  - Configuration: Access accepts `lumini:platform` - `CallerToken__ServiceIssuers__0` in
    `AppHost.cs` and `deploy/values/access-dev.yaml`.
  - Tests: `ContractDeclarationTests.GetApplicationExistsQuery_AllowsOnlyThePlatformService`;
    `GetApplicationExistsTests` - `Handle_ForAnExistingApplication_IsTrue`,
    `Handle_ForAnUnknownApplication_IsFalse`, `Handle_AsksNothingOfTheCallerScope`.
- [x] 6. feat(bff): refuse to start for an application Access does not have
  - `Platform.Bff`: the startup check (`EnsureApplicationExists`), its own Access client with
    `ServiceTokenHandler<IAccessApi>`, a `TimeProvider` for the 5-second retries and the
    60-second deadline.
  - Configuration: `CallerToken__ServiceName=platform` for the BFF in `AppHost.cs` and
    `deploy/values/platform-dev.yaml`.
  - Tests (`ApplicationCheckTests`): `EnsureApplicationExists_WhenAccessHasIt_Passes`,
    `EnsureApplicationExists_WhenAccessDoesNotHaveIt_ThrowsNamingTheIdWithoutRetrying`,
    `EnsureApplicationExists_WhenAccessAnswersAfterARetry_Passes`,
    `EnsureApplicationExists_WhenAccessStaysUnreachable_ThrowsAfterTheDeadline`,
    `EnsureApplicationExists_WhenAccessRefusesTheToken_RetriesThenThrowsNamingTheStatus`,
    `EnsureApplicationExists_SendsAServiceToken`.
  - Checked by running the AppHost: starts with the configured id; refuses with a mistyped one.
- [x] 7. docs(claude): a service is admitted by name
  - `CLAUDE.md`, the authorization principle, as answered in Open question 2.

## Open questions

1. **Is the BFF's `Bff:ApplicationId` check the first consumer?** Without one, this spec ships a
   mechanism nobody uses until the outbox spec. With it, the mechanism is exercised end to end,
   and a known gap closes. If yes: what does the BFF do when Access is not reachable at startup -
   refuse to start (draft: the AppHost already starts the BFF after Access, and in k3s a crash
   loop restarts it), or start and log?

   **Answer (2026-10-11): yes, the BFF's check is the first consumer; it retries.** Every 5
   seconds for up to 60 while Access does not answer, then stops; an application Access does not
   have stops it at once. Raised by review: in k3s the two releases deploy independently, so a
   BFF restarting during an Access rollout would otherwise crash-loop.
2. **Is admitting a service per request type by name the rule?** It sits beside, not inside, the
   permission tuple `CLAUDE.md` makes the primary authorization unit - for people. The draft keeps
   services out of roles entirely: a service does exactly what the request types naming it do,
   decided in the contract. The alternative is roles and grants for service principals, which
   needs a "membership" for a non-person and an answer to which organization it stands in.

   **Answer (2026-10-11): admitted by name** (option A). `CLAUDE.md`'s authorization principle is
   amended to say so (see *Domain*).
3. **Is the shared symmetric key acceptable for service tokens?** Draft: yes for now, as for
   people today, with `iss = lumini:<svc>` binding the claim to a name by configuration only.
   Per-service asymmetric keys would make the binding cryptographic.

   **Answer (2026-10-11): the shared key stays.** `iss = lumini:<svc>` guards against a
   misconfiguration, not against a hostile service; every service is the platform's own and
   trusted. Per-service asymmetric keys are recorded at merge as a ⏳ in
   `11-Authentication-and-Authorization.md`, for a later spec.
4. **Service names.** The draft uses the cluster ids already in use for audiences: `access`,
   `customer`, `platform` (the BFF's cluster is not one today - its tokens are `lumini:bff`). Is
   `platform` the BFF's service name, or `bff`?

   **Answer (2026-10-11): `platform`.** It matches the BFF's pipeline, release and zone, and keeps
   service tokens (`lumini:platform`) apart from the person tokens the BFF signs as `lumini:bff`.
