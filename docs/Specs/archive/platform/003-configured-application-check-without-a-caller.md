# 003 - The configured-application check, without a caller

- **Status:** Implemented
- **Tier:** 2
- **Services:** Platform.Bff
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2 because it touches authentication and the Platform.Bff -> Customer boundary, and
because it withdraws a guarantee an operator was told they had.

## Problem

`ConfiguredApplicationCheckService` (`src/Platform/Kmg.Lumini.Platform.Bff/Auth/ConfiguredApplicationCheck.cs`)
is an `IHostedService`. Its `StartAsync` resolves `ConfiguredApplicationCheck` and awaits
`EnsureKnownAsync`, which throws `InvalidOperationException` when the Customer service does
not confirm `Bff:ApplicationId`. A throw out of `IHostedService.StartAsync` aborts host
startup, so the process exits.

That call cannot succeed, and has not been able to since spec 001:

1. `CallerTokenHandler.SendAsync` reads
   `httpContext.HttpContext?.RequestServices.GetService<CurrentSession>()?.Value` and sets
   `Authorization` only when a session is found. During `StartAsync` there is no
   `HttpContext` at all, so the request leaves anonymous. This is deliberate and correct for
   sign-in - verifying a credential is what produces an identity, so it cannot require one.
2. `GetById` (`src/Customer/Kmg.Lumini.Customer.Application/Applications/GetById.cs`) filters
   on `ICallerScope.VisibleOrganizationsAsync`, and `CallerScope.ResolveCore`
   (`src/Customer/Kmg.Lumini.Customer.Application/Authorization/CallerScope.cs`) throws
   `NotAuthenticatedException("The request carries no identity.")` when
   `ICallerIdentity.Current` is `null`. `HttpCallerIdentity.Current` returns `null` for an
   unauthenticated principal by design - there is no anonymous `Caller`.
3. `ResponseDecorator` (`src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Api/Endpoints/ResponseDecorator.cs`)
   answers HTTP 200 for every mediated endpoint and carries the outcome in `Result<T>`;
   `StatusFor` maps `NotAuthenticatedException` to `HttpStatusCode.Unauthorized`.

So the BFF receives HTTP 200 whose envelope is `IsFailure` with
`StatusCode == Unauthorized`. `EnsureKnownAsync` collapses
`result is null || result.IsFailure || result.Data is null` into one message that names the
id and says the Customer service "does not know" it. **An authentication failure is reported
as a configuration error**, which is what sent the investigation of the incident below in the
wrong direction.

Observed on dev, Platform build 214: `Error`, exit 139, `CrashLoopBackOff`, 6 restarts, with
`Hosting failed to start` and that message in the pod log. The pod still serving dev started
before the Customer rollout that introduced the scoped query, so it passed its check against
the earlier image and has been running on a check that would now fail. **Any restart of it
crash-loops.**

`ConfiguredApplicationCheckTests` did not catch this because it substitutes `IApplicationApi`
directly, so no caller is ever involved.

### Moving the call to a moment with a caller does not fix it

The obvious repair - ask Customer later, on the first request that has a session, when
`CallerTokenHandler` can mint a token by its normal path - was specified, reviewed and
rejected. It cannot give a trustworthy answer, for a reason that outlives this incident.

`GetApplicationByIdQuery` (`Customer.Sdk/Applications/Queries/`) carries
`[RequiresPermission(EntityType.Application, AccessType.Read)]` and `IScopedRequest`, so
`RequestAuthorizer` runs ahead of the handler. For an id no application row has,
`AncestryOf` -> `OwnerOf` finds nothing, yields an empty ancestry, and
`permissions.Allows(..., [])` is false, so the request is refused with `ForbiddenException`
(`Customer.Application/Authorization/RequestAuthorizer.cs`) - HTTP **403**, deliberately,
under the rule in `11-Authentication-and-Authorization.md`: *a refusal names the permission,
never the target.*

Three consequences follow, and together they end the idea:

- **A wrong `Bff:ApplicationId` answers 403, not 404.** The one fault the check exists to
  catch is indistinguishable from "this caller may not ask".
- **404 is effectively unreachable.** The gate passes only when the target's ancestry meets
  the caller's scope - that is, when the application exists inside the caller's subtree - and
  then `VisibleOrganizationsAsync` contains it too and the handler returns the row.
- **For most callers the answer is 403 whatever the configuration says.** The Platform
  application is seeded into the Platform root organization
  (`20260704201948_AddApplications.cs`), so anybody outside that subtree, or without
  `Application/Read`, is refused. A check that must retry after an answer it cannot use would
  then put an extra call to Customer on the request path of essentially every request
  carrying a session cookie, static assets included, because `UseBffSession` runs ahead of
  `MapStaticAssets`.

The check therefore cannot distinguish *misconfigured* from *not allowed to look* until the
BFF has an identity of its own. Until then every version of it either says nothing or says
something false.

It is also the only call the BFF makes to Customer that is both caller-less and behind the
permission gate: sign-in goes through `VerifyCredentialCommand`, which declares
`[NoPermissionRequired]` on purpose, and every other SDK call in `AuthEndpoints` runs with a
session - `SetPasswordAsync` answers 401 without one.

## Outcome

Observable end state:

1. **The BFF makes no call to the Customer service on its own behalf, at startup or later.**
   `ConfiguredApplicationCheck`, `ConfiguredApplicationCheckService` and both of their DI
   registrations in `ConfigureAuth.AddBffAuth` are gone. Every SDK call the BFF still makes
   either carries a session or targets a `[NoPermissionRequired]` contract.
2. A BFF whose `Bff:ApplicationId` is absent or `Guid.Empty` still refuses to start, with the
   message it uses today. The guard is pure configuration, performs no I/O, and runs inside
   `AddBffAuth` during composition - before the host is built, so a missing id is a wire-up
   failure rather than a crash-looping process.
3. A BFF whose `Bff:ApplicationId` is set **starts**, whether or not the Customer service is
   reachable, willing or authenticated. A restart of the pod now serving dev stops
   crash-looping.
4. No log line and no exception blames the configured application for anything. Nothing
   checks it, so nothing can misreport it.
5. The three architecture documents match the code again:
   - `11-Authentication-and-Authorization.md`, under *What is not here*, records with the
     planned-work marker that section already uses: **internal service-to-service calls carry
     no caller identity**. The BFF mints a token only from a session, so anything it asks
     Customer on its own behalf arrives anonymous and `CallerScope` refuses it. The entry
     names the consequence this spec accepts - nothing verifies `Bff:ApplicationId` - and
     points at the service-identity spec.
   - `05-BFF-Topology.md`, where `Bff:ApplicationId` is introduced under *Sign-in and the
     session*, says plainly that the id is configuration nobody validates, and what a mistyped
     one costs: sessions written for an application that does not exist, and nothing a person
     was granted applying.
   - `08-Testing-Strategy.md` loses "and the startup check of the configured application"
     from the `Kmg.Lumini.Platform.Bff.UnitTests` exception entry, which would otherwise
     promise a test for code that no longer exists.

## Out of scope

- **Giving the BFF a service identity.** The real fix, deliberately not attempted here: it
  needs a decision about what a non-person caller may see, and all seven scoped handlers
  listed in `11-Authentication-and-Authorization.md` under *Scoping what is read* assume a
  person resolved to a user row. Goes to a later spec - which is also where the confirmation
  this spec deletes can come back, correct this time.
- **An unscoped existence probe in Customer** - a `[NoPermissionRequired]` "does this
  application id exist" contract the BFF could call anonymously. It would work, and it would
  punch a hole in *silence is refusal* for the sake of a diagnostic, exporting one service's
  configuration problem onto another service's public surface. Rejected here; if it is ever
  wanted it is a Customer-side decision with its own spec.
- **Failing `/health` when the configured application cannot be confirmed.** Nothing confirms
  it any more, and `/health` is `MapDefaultEndpoints` in `ServiceDefaults`, which every
  service shares. See question 4.
- **Restoring the guarantee that a session is never written for an application Customer does
  not have.** Nothing guarantees it after this change, and nothing has since spec 001 - see
  question 5. It belongs to the service-identity spec.
- Changing `GetById`'s scoping, `RequestAuthorizer`'s refusal rule, `ResponseDecorator`'s
  always-200 envelope, or `CallerTokenHandler`'s rule that nothing is attached without a
  session. All four are correct as they stand; the check was the thing built on an assumption
  that stopped holding.
- TLS in front of the BFF, and the diagnostics/rollback ordering in
  `pipelines/templates/container-deploy-stage.yml`. Both already changed, separately.

## Contracts

**No `*.Sdk` change. No contract added, changed or removed. No route added, changed or
removed.** The BFF stops calling `IApplicationApi.GetByIdAsync`; the method, its route and
every other consumer of it are untouched.

`Result<T>.StatusCode` (`BuildingBlocks.Sdk/Endpoints/Result.cs`), which the reviewed draft
would have made load-bearing for the BFF, stays as unused by the BFF as it is today.

## Domain

**Nothing.** No aggregate, no invariant, no domain event, and **no migration** - neither in
`Customer.Infrastructure/Database/Migrations/` nor in `Platform.Bff.Infrastructure/Migrations/`.

The code change is a deletion and one guard:

- delete `src/Platform/Kmg.Lumini.Platform.Bff/Auth/ConfiguredApplicationCheck.cs`;
- in `ConfigureAuth.AddBffAuth`, drop `AddScoped<ConfiguredApplicationCheck>()` and
  `AddHostedService<ConfiguredApplicationCheckService>()`, and validate `BffOptions` there
  instead;
- replace `test/Platform/Kmg.Lumini.Platform.Bff.UnitTests/Auth/ConfiguredApplicationCheckTests.cs`,
  whose three tests all exercise `EnsureKnownAsync` and cannot outlive it.

`Program.cs` needs no change: the check was never named there.

## Acceptance

```
Kmg.Lumini.Platform.Bff.UnitTests
- EnsureConfigured_WhenApplicationIdIsEmpty_Throws
- EnsureConfigured_WhenApplicationIdIsSet_Returns
- AddBffAuth_WhenApplicationIdIsMissing_ThrowsDuringComposition
```

Mapping, so nothing stated above is left unchecked:

| Rule in **Outcome** | Test |
|---|---|
| 1 - no call to Customer on the BFF's own behalf | not a unit test; a deletion, checked at review and by `IApplicationApi` no longer being referenced from the BFF |
| 2 - an empty id is still fatal, without I/O | `EnsureConfigured_WhenApplicationIdIsEmpty_Throws`, `AddBffAuth_WhenApplicationIdIsMissing_ThrowsDuringComposition` |
| 2 - a set id passes the guard | `EnsureConfigured_WhenApplicationIdIsSet_Returns` |
| 3 - the process starts with Customer unreachable | not a unit test; it is the absence of a startup call, and reproducing it needs a host |
| 4 - nothing blames the configured application | not a unit test; no code is left to make the claim |
| 5 - the three documents match the code | not a test; documentation, checked at review |

Three rules carry no test, and each is a deletion rather than a behaviour: a unit test cannot
assert that code does not exist. `CLAUDE.md`'s rule that a bug fix ships with a test failing
without the fix is met where it can be - the configuration guard keeps its coverage - and the
crash itself is a host-startup fault that needs the integration tier
(`08-Testing-Strategy.md`), which does not exist yet. Saying so here is better than inventing
a test that substitutes `IApplicationApi` and proves nothing, which is exactly how the
original defect passed review.

`AddBffAuth_WhenApplicationIdIsMissing_ThrowsDuringComposition` builds a
`HostApplicationBuilder` over an in-memory configuration and calls `AddBffAuth`; it touches
no socket, no disk and no clock. DI composition is already a tested concern in this repo -
see the `Kmg.Lumini.Customer.Infrastructure.UnitTests` entry in `08-Testing-Strategy.md`.

## Plan

Two slices. The first is the whole behaviour change and cannot be split: deleting the check
without the guard would drop the empty-id refusal that `EnsureKnownAsync` performs today, and
leaving `ConfiguredApplicationCheckTests` behind would not compile once the class is gone. The
second is documentation, which depends on the first having happened.

**1. The BFF stops calling Customer on its own behalf.**

- Delete `src/Platform/Kmg.Lumini.Platform.Bff/Auth/ConfiguredApplicationCheck.cs` - both
  classes in it. Nothing else references them: `ConfigureAuth.cs:43-44` and the test file are
  the only mentions, and `Program.cs` never named them.
- Add `EnsureConfigured()` to `BffOptions` (`Auth/BffOptions.cs`), throwing
  `InvalidOperationException` with the message `EnsureKnownAsync` uses today for the empty
  case, so the text an operator has already seen in a pod log survives the change. It reads
  configuration and nothing else.
- In `ConfigureAuth.AddBffAuth`, call it on the bound options immediately after
  `builder.Configuration.GetSection(BffOptions.Section).Get<BffOptions>()`, and remove
  `AddScoped<ConfiguredApplicationCheck>()` and
  `AddHostedService<ConfiguredApplicationCheckService>()`. `AddCustomerSdk<CallerTokenHandler>`
  stays: `ICredentialApi` and the rest of `AuthEndpoints` still need it.
- Replace `ConfiguredApplicationCheckTests` with `BffOptionsTests` and the composition test.
  `BffOptions` is `internal`, which the test project already reaches.

After this commit the BFF references `IApplicationApi` nowhere, which is what Outcome 1 is
checked against.

**2. The architecture documents stop promising the deleted behaviour.**

- `11-Authentication-and-Authorization.md`, *What is not here*: the entry from Outcome 5,
  carrying the same planned-work marker as its neighbours.
- `05-BFF-Topology.md`, *Sign-in and the session*: a bullet next to the `Bff:ApplicationId`
  paragraph saying nothing validates the id, and what a mistyped one costs.
- `08-Testing-Strategy.md`: drop "and the startup check of the configured application" from
  the `Kmg.Lumini.Platform.Bff.UnitTests` entry, which would otherwise promise a test for
  deleted code.

**Flags.** No migration. No published SDK contract changes. No deployment ordering
requirement - and one disappears: the BFF no longer needs the Customer service to be up, or
its rollout to land first, in order to start.

## Tasks

- [x] 1. Delete the configured-application check and refuse an unconfigured
  `Bff:ApplicationId` during composition instead.
  Tests: `EnsureConfigured_WhenApplicationIdIsEmpty_Throws`,
  `EnsureConfigured_WhenApplicationIdIsSet_Returns`,
  `AddBffAuth_WhenApplicationIdIsMissing_ThrowsDuringComposition`.
- [x] 2. Record in `05`, `08` and `11` that internal calls carry no caller identity and that
  nothing validates `Bff:ApplicationId`.

## Open questions

Questions 1 to 3 were answered before review. Review then found that the confirmation cannot
be made correct at all (question 6), which supersedes them. They stay, because the reasoning
is what explains why so little is left.

**1. Is a definitive *Unknown* memoized, or retried?**

Memoizing means an application created in Customer afterwards is not noticed until the BFF
restarts. Retrying means a misconfigured BFF repeats the lookup on every request until
somebody fixes it.

**Answered: memoized - then superseded by question 6.** `Bff:ApplicationId` is read once, at
startup (`AddBffAuth` binds `BffOptions` and registers the instance as a singleton, not
through `IOptionsMonitor`), so the id a check disagrees with cannot change while the process
lives, and retrying would write the same error line on every request. The reasoning holds;
there is simply no outcome left to memoize.

**2. Where does the confirmation hook live?**

Inside `UseBffSession` (`ConfigureAuth.cs`), immediately after `CurrentSession.Value` is set,
or as its own middleware registered after it in `Program.cs`?

**Answered: its own middleware - then superseded by question 6.** Declaring it beside
`UseBffSession` would have kept the auth wiring in one file while leaving that middleware
about sessions. No middleware is added now.

**3. Is the confirmation awaited on the request path?**

**Answered: awaited, on a shared attempt that does not carry the triggering request's
cancellation token - then superseded by question 6.** The cancellation point is worth keeping
for whoever writes the service-identity spec: a shared attempt must not run on
`context.RequestAborted`, or one caller closing a tab decides the outcome for everybody
queued behind them.

**4. Should an unconfirmable application degrade `/health`?**

It would restore part of what the crash gave - an operator noticing - and make a wrong
`Bff:ApplicationId` fail a deploy again.

**Answered: no.** `/health` is `MapDefaultEndpoints` in `ServiceDefaults`, shared by every
service, and this is one service's diagnostic. A readiness failure raised on somebody's first
sign-in rather than at startup takes a pod out of rotation at an arbitrary time after a deploy
reported success - the same trap in a new coat. After question 6 there is nothing left to
report anyway; the answer is recorded so the next spec does not re-litigate it.

**5. Does anything still guarantee a session is never written for an application that does
not exist?**

Today's check claimed to, and could not deliver it.

**Answered: no, nothing does - and the spec says so where a reader will look, in *Out of
scope* and in `05-BFF-Topology.md`.** The guarantee has been absent since spec 001: the check
cannot authenticate, so it confirms nothing. The pod still serving dev passed against a
Customer image that predates the scoped `GetById`, and the only outcome available to it now
is the crash loop in *Problem*. This change does not remove a working guarantee, it stops
pretending to have one.

**6. Can the confirmation be made correct without a service identity?**

Raised by review of the first draft, which specified confirmation on the first request
carrying a session.

**Answered: no. The check is removed rather than moved.** The gate refuses an unknown target
with 403 before the handler runs, so a wrong `Bff:ApplicationId` is indistinguishable from a
caller who may not ask; 404 - the status the draft used to mean "Customer does not have this
application" - is effectively unreachable; and for any caller outside the Platform subtree or
without `Application/Read` the answer is 403 whatever the configuration says, which would
have put a retried, awaited call to Customer on the request path of nearly every request
carrying a session cookie. See *Moving the call to a moment with a caller does not fix it*.

*Consequences, settled by this answer:*

- The `Confirmed` / `Unknown` / `Inconclusive` outcome, its memoization, its middleware and
  all thirteen `ConfirmAsync_*` tests of the reviewed draft are gone.
- `Result<T>.StatusCode` does not become load-bearing for the BFF, so no BFF behaviour comes
  to depend on an enum surviving a JSON round trip that no unit test can exercise.
- The operator signal the crash used to provide is genuinely lost, not replaced. That is the
  price of this spec; it is stated in `05-BFF-Topology.md` rather than hidden, and the
  service-identity spec is where it comes back.
