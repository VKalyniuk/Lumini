# LG-041 - Social discovery telemetry conformance

- **Status:** Implemented
- **Tier:** 2
- **Services:** LeadGenSearch
- **Depends on:** LG-014
- **Architecture docs:** docs/Architecture/02-Service-Architecture.md, docs/Architecture/08-Testing-Strategy.md

Tier 2 (tech-lead): it closes rule R11 of the Tier 2 LG-014 and changes what a service's
diagnostics expose; an unclear tier takes the higher one. The change is one zone,
`LeadGenSearch.Infrastructure`; `ServiceDefaults` and every other service are unchanged.

## Problem

LG-014 R11 says transport diagnostics must redact request and host URLs and log only outcome
codes, durations and counts. `ServiceDefaults` (`Extensions.cs`, `ConfigureOpenTelemetry`) calls
`AddHttpClientInstrumentation()` for metrics (.NET 8+: it subscribes the meters `System.Net.Http`
and `System.Net.NameResolution`), so for the `website-social-discovery` client
(`SafeWebsiteHttpClient`, registered in `ConfigureInfrastructure.AddSocialDiscovery`):

- `server.address` is exported on every System.Net.Http instrument and `network.peer.address`
  on the connection instruments;
- `dns.question.name` (the host) is exported on `dns.lookup.duration`, recorded by
  `Dns.GetHostAddressesAsync` in `DnsWebsiteAddressResolver`.

**Traces are already conformant.** `CreateHandler` sets `ActivityHeadersPropagator = null`, and
the runtime then builds no diagnostics handler, so no `HttpRequestOut` span exists for this
client (measured 2026-11-09 on .NET 10: a `SocketsHttpHandler` with a null propagator emits no
`System.Net.Http` span, one with the default does). The archived LG-014 R-1 and the note in
`02-Service-Architecture.md` claiming `url.full` is recorded were wrong for traces.

The host is an operator-allowlisted one, so this is a conformance gap, not an exploit. It must
close before `SocialDiscovery:Enabled` is set.

## Outcome

With discovery enabled and one allowlisted origin inspected, LeadGenSearch exports no
`http.client.*` series produced by that client and `dns.lookup.duration` without
`dns.question.name`; it has no client span for the website. Every other client in every
service keeps its spans and all its metric attributes. The only record of an inspection is the
existing log line of `WebsiteSocialDiscovery` (outcome, reason, duration, request and candidate
counts).

## Out of scope

- `ServiceDefaults` and any other service: no change, no View there (a View is per instrument,
  not per client, so a global one would strip every client).
- A per-client DNS metric: the runtime offers no switch, so the View is service-wide in
  LeadGenSearch.
- A dashboard or integration-tier check: the manual check is a residual (R6).
- Any change to the fetch, allowlist, admission or SDK contract of LG-014.

## Contracts

None. No SDK, route or DTO changes. One package reference is added (R5).

## Domain

None. No aggregate, event or migration.

## Rules

All in `Kmg.Lumini.LeadGenSearch.Infrastructure`, `SocialDiscovery/` and `ConfigureInfrastructure`.

1. **R1 - Own meter for the handler.** `UnexportedMeterFactory : IMeterFactory` returns, for
   every `Create`, one `Meter` it caches and owns, named `Kmg.Lumini.LeadGenSearch.SocialDiscovery.Transport`
   whatever name is asked, and disposes it. It is registered as a singleton under its concrete
   type, never as `IMeterFactory`. `SafeWebsiteHttpClient.CreateHandler(resolver, connector,
   policy, options, UnexportedMeterFactory meterFactory)` sets `SocketsHttpHandler.MeterFactory`;
   `ConfigureInfrastructure` and the two `SafeWebsiteHttpClientTests` call sites pass one.
   Nothing subscribes to that meter name, so the client's `http.client.*` instruments are not
   exported. `IHttpClientFactory` does not replace a handler's own factory
   (`MetricsFactoryHttpMessageHandlerFilter`: `MeterFactory ??=`, per tech-lead from runtime
   source); a test pins it.
2. **R2 - DNS metric.** `SocialDiscoveryTelemetry.DnsLookupView` is a
   `Func<Instrument, MetricStreamConfiguration?>`: for meter `System.Net.NameResolution`,
   instrument `dns.lookup.duration` it returns `TagKeys = ["error.type"]`; for any other
   instrument `null`. `AddSocialDiscovery` adds it with `ConfigureOpenTelemetryMeterProvider`.
   LeadGenSearch loses the host name on its other lookups (Places, service discovery); accepted.
3. **R3 - Untouched elsewhere.** A client other than `website-social-discovery` keeps its
   System.Net.Http meter and attributes; only the DNS View of R2 is service-wide.
4. **R4 - Constraint.** No service that runs discovery (a) adds the experimental System.Net
   NameResolution, Sockets or Http.Connections activity sources (they emit spans carrying the
   host when listened to; today `ServiceDefaults` subscribes only to the application source,
   ASP.NET Core and HttpClient), (b) subscribes the meter of R1, by name or by wildcard such as
   `Kmg.Lumini.*`, or (c) sets a propagator on the website handler (that brings its span back).
   Recorded in the architecture doc; no code.
5. **R5 - Package.** `LeadGenSearch.Infrastructure.csproj` references `OpenTelemetry` 1.16.0
   (the version `ServiceDefaults`' `OpenTelemetry.Extensions.Hosting` 1.16.0 already brings),
   plus any sibling package the implementer proves `ConfigureOpenTelemetryMeterProvider` and
   `AddView` need at that version. Not a new runtime dependency: the service ships it already.
6. **R6 - Manual check.** Before `Enabled`, under the AppHost with one allowlisted origin, the
   Aspire dashboard shows for LeadGenSearch no client span for the website, no `http.client.*`
   series for that host and no `dns.question.name`. This proves what a unit test cannot (the
   handler really records on the factory's meter); it is a residual in `Review` until an
   integration tier exists. The log line is unchanged and carries no URL.

## Acceptance

```
Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests
- UnexportedMeterFactoryTests.Create_AnyName_ReturnsMeterNamedSocialDiscoveryTransport (R1)
- UnexportedMeterFactoryTests.Create_CalledTwice_ReturnsSameMeter (R1)
- UnexportedMeterFactoryTests.Dispose_DisposesItsMeter (R1)
- ConfigureInfrastructureTests.WebsiteClient_PrimaryHandler_UsesUnexportedMeterFactory (R1)
- ConfigureInfrastructureTests.UnexportedMeterFactory_IsNotRegisteredAsIMeterFactory (R1, R3)
- ConfigureInfrastructureTests.OtherClient_PrimaryHandler_KeepsFactoryMeterFactory (R3)
- SocialDiscoveryTelemetryTests.DnsLookupView_DnsLookupDuration_KeepsOnlyErrorType (R2)
- SocialDiscoveryTelemetryTests.DnsLookupView_OtherInstrument_ReturnsNull (R2)
- SocialDiscoveryTelemetryTests.DnsLookupView_HttpMeterInstrument_ReturnsNull (R2, R3)
- ConfigureInfrastructureTests.AddInfrastructure_MeterProvider_AppliesDnsLookupView (R2)
```

Existing `SafeWebsiteHttpClientTests.SafeWebsiteHttpClient_AnonymousRequest_DisablesCredentialsCookiesProxyRedirectsAndRetries`
already pins the null propagator (no span; R4c). R4 is a documented constraint, R5 a project
reference, R6 the manual check.

## Architecture docs at merge

- `02-Service-Architecture.md`, LG-014 section: replace "Not yet implemented: telemetry
  conformance" (its `url.full` and marker-filter claims were wrong for traces) with what the
  website client emits: one log line; no span, because the handler has no propagator; no exported
  HTTP metrics; `dns.lookup.duration` without `dns.question.name`; and R4.
- `08-Testing-Strategy.md`: one sentence on the `LeadGenSearch.Infrastructure.UnitTests` entry
  for the LG-041 tests; the manual dashboard check as an open residual.
- `docs/LeadGen/specs/README.md`: a row for LG-041 at close-out.

## Plan

One slice in one zone. R1, R2 and R5 all edit `ConfigureInfrastructure.AddSocialDiscovery` and
the Infrastructure csproj, so they are one chain, not parallel halves; the docs at merge are
the close-out's. No migration, no SDK change, no deployment order.

## Tasks

- [x] 1. Keep the website client out of exported HTTP and DNS metrics: `UnexportedMeterFactory`
  (cached, concrete-type singleton), `CreateHandler(..., meterFactory)` setting
  `SocketsHttpHandler.MeterFactory` with its two test call sites and the registration,
  `SocialDiscoveryTelemetry.DnsLookupView` added with `ConfigureOpenTelemetryMeterProvider`,
  and the `OpenTelemetry` 1.16.0 reference (R1, R2, R3, R5). Ships every test of `Acceptance`:
  the three `UnexportedMeterFactoryTests`, the four `ConfigureInfrastructureTests`
  (handler uses the factory, not registered as `IMeterFactory`, other client keeps its factory,
  meter provider applies the View) and the three `DnsLookupView_*` tests; if the test host does
  not register `IMeterFactory`, the test builder calls `services.AddMetrics()`.
  Depends on: none

Wave 1: 1

## Review

Round 1: `security-reviewer` only (review=none; the range touches an `*.Infrastructure`
project): PASS, no findings. Not run: R6, the manual dashboard check (needs the AppHost with
discovery enabled); it stays the pre-enable residual. Whole solution: 10 740 tests green.
Implementer notes: only `OpenTelemetry` 1.16.0 was needed (no sibling package); the test host
already registers `IMeterFactory`; the View test copies `ConfigureOpenTelemetryMeterProvider`'s
registrations into a test meter provider by type name because the type is internal in 1.16.0.

## Open questions

- Per-client metrics isolation or a global View? Own `IMeterFactory` for the handler, no global
  View, DNS View LeadGenSearch-only. Decided by tech-lead: a View is per instrument, not per client.
- Spans: drop or redact? Moot: no span exists. Decided by tech-lead on runtime source, confirmed
  by a 2026-11-09 measurement (null propagator: no `HttpRequestOut`).
- Does `IHttpClientFactory` overwrite the handler's `MeterFactory`? No (`??=`). Decided by
  tech-lead from runtime source; test pinned. Fallback View removed: it hit every client.
- Where do the tests live? `LeadGenSearch.Infrastructure.UnitTests`, the View as a pure
  function. Decided by tech-lead.
- Unverified, left to R6: that the handler records its connection metrics on the meter it is given.
