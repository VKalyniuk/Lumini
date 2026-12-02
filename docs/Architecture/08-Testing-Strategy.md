# Testing Strategy

ADR — one decision, recorded with context, decision, and consequences.

**Status:** Accepted · **Applies to:** `test/`, `pipelines/`, every `src/` service

> **Implementation status.** The strategy below is **accepted** and is the rule
> for all new code from now on. The CI integration is **wired** — the shared
> `pipelines/steps/dotnet-test.yml` runs the zone's unit and integration tests, as
> RepoLint's `tests` command selects them from `pipelines/test-zones.json`, with trx +
> coverage, and each service's `path_filters` include its `test/**` paths. Every zone has
> test projects; a selection that comes out empty logs "No test projects selected" and
> passes the step.

## Context

Lumini is a microservice platform where every backend service follows the same
internal shape — Clean Architecture, a rich DDD domain model, and CQRS with
explicit read/write separation (see `02-Service-Architecture.md`). As services
multiply, two risks grow:

1. **Regressions in domain logic and handlers** go unnoticed until they reach a
   running system, because much of the wiring is resolved at runtime, not compile
   time. The clearest example is already called out in the project conventions: a
   MediatR handler whose response type does not exactly match its
   `IQuery<T>`/`IPaginatedQuery<T>` fails handler resolution **at runtime**, not
   compile time.
2. **No shared definition of "tested"**, so coverage depends on individual
   discipline and PR-to-PR judgement, with nothing to keep it consistent across
   services.

This document settles the testing approach so it is uniform across services,
cheap to run, and enforced where it matters: the merge into `main`.

## Decision

### Tiers: unit now, integration as the planned next phase

- **Unit tests (now, mandatory).** Fast, in-process, no I/O, no database, no HTTP.
  They cover the layers that hold behaviour:
  - **`*.Domain`** — entities, aggregate roots, value objects, invariants, domain
    events. Pure logic, no mocking needed.
  - **`*.Application`** — CQRS command/query handlers, with their dependencies
    (services, repositories, the cache abstraction) replaced by test doubles.
  - **`BuildingBlocks.Domain` / `BuildingBlocks.Application`** — the shared base
    types (`Entity<TId>`, `AggregateRoot`, `ValueObject`, domain-event dispatch)
    every service inherits. These are tested **once**, centrally, and not
    re-tested per service.
- **Integration tests (first step in place, the rest planned).** Unit tests deliberately do
  **not** cover composition: DI registration, endpoint auto-registration
  (`IEndpoint`/`AddEndpoints`), MediatR handler resolution, Refit SDK contracts,
  or EF persistence. That gap is real and is owned by a future integration tier:
  - `WebApplicationFactory`-based API tests that exercise an endpoint end-to-end
    through the real DI container and MediatR pipeline (this is what catches the
    runtime handler-resolution mismatch described above).
  - **Testcontainers** for PostgreSQL so persistence and the cache abstraction are
    tested against a real database, not an in-memory fake.

  Its first step, in-process host tests, landed with spec Q-002 under its own
  project suffix (`*.IntegrationTests`); see *Integration tier, first step*. It does
  not change the unit tier.

### Layout: `test/` mirrors `src/`, one test project per testable project

`test/` mirrors the `src/` zone structure (`BuildingBlocks/`, `Access/`,
`Customer/`, `Platform/`, …): each service's test projects sit in its own zone
(`test/Access/`), `test/Platform/` holds the Platform BFF's and Web's, `test/LeadGen/` the
LeadGen BFF's and Web client's (`Kmg.Lumini.LeadGen.Web.UnitTests`, spec LG-006), and `test/Quant/`
the Quant BFF's, the Quant Web client's (`Kmg.Lumini.Quant.Web.UnitTests`, spec Q-006) and the lab engine's (`Kmg.Lumini.Quant.LabEngine.UnitTests`, spec Q-003). There is **one test project per production project that has a
unit-testable surface** — not one per service, and not a 1:1 mirror of every
project. Projects that are essentially declarations carry no unit-test project of
their own:

| Production project | Unit test project? | Why |
|---|---|---|
| `*.Domain` | **Yes** | Rich behaviour and invariants |
| `*.Application` | **Yes** | CQRS handlers |
| `*.Api` | Only for logic that needs no I/O | Mostly thin endpoint wiring resolved at runtime, but some of it is a real decision — e.g. which exception maps to which status |
| `*.Sdk` | No | DTOs / contracts, no behaviour |
| `*.Infrastructure` | Only for logic that needs no I/O | The I/O itself is covered later by integration; schema/DI decisions are not I/O |
| `Host/` (`ServiceDefaults`) | Only for logic that shapes runtime behaviour | Mostly Aspire wiring, but some of it is a real decision — e.g. which port may answer health |

#### Exceptions to the default

The default is the first two rows. The rest are **exceptions, not an invitation**:
a test project appears there only when a unit-testable decision actually exists, and
the test must stay a unit test (no DB, no HTTP, no cluster). Existing exceptions:

#### `Kmg.Lumini.BuildingBlocks.Api.UnitTests`

- `Kmg.Lumini.BuildingBlocks.Api.UnitTests` — `ResponseDecorator`'s exception-to-status
  mapping. The mapping decides whether a caller sees 400, 404, 409 or an opaque 500, and it
  matches on our own exception types on purpose so that an EF internal never dresses up as
  a client error. That is a decision, not wiring, and it needs no I/O to test.

#### `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`

- `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests` — that the unit of work turns a lost
  optimistic-concurrency race, a foreign-key violation or a duplicate key at commit, into
  `ConcurrencyConflictException`, which the decorator answers 409 - logging the duplicate key's
  constraint at `Warning` - and leaves any other database failure alone (spec 028).
  Untranslated, the race is an EF exception and an opaque 500. The commit is faked by a
  context whose `SaveChangesAsync` throws, so no provider and no database is involved.
  It also covers:
  - that the commit removes queued cache keys only after it succeeds, and survives a removal
    that fails;
  - what the cache serializes: a context round-trips every grant, and a payload of another
    shape reads as a miss;
  - how `RedisCacheService` maps each member to the client, over a substitute multiplexer, and
    the cache's registration and client options (spec 030);
  - that a write model without a cache fails at startup;
  - the message bus's decisions (spec 022), against fakes of its ports (`IOutboxStore`,
    `IInboxStore`, `IMessageTransport`, `IBrokerConnector`): the outbox relay - order, marking
    sent only after the confirm, retrying without limit, retention; the dispatcher - one scope and
    one commit per message, the inbox, no authorization gate, retry or dead-letter from `x-death`;
    the queues `ConsumerTopology` describes; the options' defaults; and that `MessagingHost`
    survives an unreachable broker and reconnects after the configured delay. Not the EF Core and
    RabbitMQ implementations of those ports - `FOR UPDATE SKIP LOCKED`, publisher confirms, the
    queues as declared - which wait for the integration tier and were checked by running the
    AppHost.

#### `Kmg.Lumini.BuildingBlocks.Bff.UnitTests`

- `Kmg.Lumini.BuildingBlocks.Bff.UnitTests` (spec Q-002, moved from Platform.Bff) — the
  Content Security Policy directive set both BFFs send (`ContentSecurityPolicy`): its
  directives in and outside Development, that it admits exactly the hash or nonce sources it
  is given and never `'unsafe-inline'` or `'unsafe-eval'` script, and that the enforcing
  header is set and replaces one already there. A security header, decided once for every
  frontend; it needs no I/O to test.

#### `Kmg.Lumini.Access.Infrastructure.UnitTests`

- `Kmg.Lumini.Access.Infrastructure.UnitTests` — schema naming and DI composition.
  It also checks the EF model's keys, the seeded administrator, the Platform Admin role's
  seeded grants - Write on every catalog entry - and the Quant seeds (Quant Platform and its
  closure rows, the Quant application, Quant Admin holding exactly `QuantTypes`; spec Q-001),
  all read from the design-time model without a database connection.

#### `Kmg.Lumini.Customer.Infrastructure.UnitTests`

- `Kmg.Lumini.Customer.Infrastructure.UnitTests` — schema naming and DI composition, including
  that the Access gate sources are registered.

#### `Kmg.Lumini.Access.Sdk.Gate.UnitTests`

- `Kmg.Lumini.Access.Sdk.Gate.UnitTests` (spec 026, moved from Customer) — the
  two sources that ask Access for the gate's facts on a cache miss: how an answer maps, that
  a grant of an unknown entity type is dropped, that "no such user" stays "nobody", and that
  anything else - a refused token, a failure, no connection - is a platform failure (500),
  never a refusal. The HTTP client is substituted; the call itself waits for the integration
  tier. Also that the inbound token is forwarded, over a scripted handler, and that
  `AddAccessGateSources` registers both sources and the handler.

#### `Kmg.Lumini.Notifications.Infrastructure.UnitTests`

- `Kmg.Lumini.Notifications.Infrastructure.UnitTests` — the email delivery's decisions
  (spec 023), against fakes of `IEmailDeliveryStore` and `IEmailSender`: the relay - one delivery
  claimed and completed at a time, the batch size, going on after a refused email, ending the pass
  when the server cannot be reached (a sender that throws counts as such), the retry delay, both
  retentions, and that the subject and body are never logged. Also the SMTP rule (a 5xx is
  permanent, a 4xx transient, anything else an unreachable server), how the MIME message is
  composed (the sender always from `Email:From`, a plain-text part always), the options' defaults,
  the schema name, the email template table's mapping (unique by organization and kind, spec
  027) and the DI composition. Not the EF Core store (its transaction, `FOR UPDATE SKIP
  LOCKED`) or MailKit against a server - checked by running the AppHost.

#### `Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`

- `Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests` (spec LG-005) — the Google Places adapter
  over a scripted handler: the request (key in `X-Goog-Api-Key` only, the field mask, the text
  query, the page token of a next page), how an answer maps (absent fields stay null), and that a
  non-2xx answer, a transport error, a timeout or a missing key is a source failure that logs
  neither the key nor the body. Also the options' defaults, that the Places client carries no
  resilience handler, that a missing key only warns at startup, and that a limit of 0 or less
  refuses without SQL. Spec LG-041: `UnexportedMeterFactory` (one cached meter), the website handler's primary handler uses it while other clients keep the host's factory, and `DnsLookupView` keeps only `error.type` on `dns.lookup.duration` and leaves other instruments alone; that a real request exports nothing is the manual dashboard check, open until the integration tier exists. Not the usage counters' upsert - it waits for the integration tier.
  Spec LG-008 adds `LeadMappingsTests` (the declared unique indexes, columns and restricted local
  foreign keys) and `LeadSchemaMigrationTests` (the `Leads` migration leaves the Search shape
  unchanged and backfills nothing). Spec LG-011 adds the attribution cases to `GooglePlacesTextSearchTests` (field mask, mapped entries, checked-empty, strings kept as text). Spec LG-021 adds the protocol cases over the same scripted handler: a success that is an empty body, JSON `null`, an array, a scalar, invalid JSON or a known field of the wrong type is a source failure after exactly one request, with the body in neither the log nor the exception; `{}`, a missing or `null` `places` and unknown fields are an empty page; `null` and unidentified entries are skipped with the kept places ranked contiguously; absent optional fields stay null; and the caller's cancellation, before or during the request, propagates as a cancellation without a log entry. Spec LG-022 adds the response bounds: `PlacesOptionsTests` pins the 1 MiB default of `Places:MaxResponseBytes` and that a nonpositive or unreadable value refuses with a message that names the setting and not its value; `GooglePlacesTextSearchTests` serves the body through a probe content and stream that count the bytes handed out and record disposal - a declared length over the budget is refused with the body never opened, an absent or understated length over an endless stream reads at most the budget plus one byte, exactly the budget of valid JSON is accepted, and an oversize body is one request with nothing of it in the log or the exception. A blocked stream and a manual clock prove the adapter's own deadline over the body with no sleeps: advancing the clock past `RequestTimeout` disposes the stream and the response and fails the page as its source, while the caller's cancellation of the same read propagates as itself. Spec LG-024 adds the startup boundary of `Places:RequestTimeout` to `PlacesOptionsTests` over in-memory configuration: zero, negative, infinite and over Int32.MaxValue ms refuse naming the key, with neither the value nor an inner exception, the exact bound is accepted, a page deadline longer than the run's stays valid, an unconvertible value refuses the same way, a missing or blank key still reads and only warns, and omitted settings keep their defaults. Unit mocks do not prove unique-index behavior: the race of two
  saves, one surviving row and the loser's 409, and deleting an organization with leads belong to
  the disposable-PostgreSQL check and stay manual until the integration tier covers them.

- Spec LG-025 pins the adapter's failure diagnostics as structure, not only as text. `TestDoubles/CapturingLoggerProvider` records each entry's level, event id, formatted message, structured state (the template as `{OriginalFormat}`), the scopes open when it was logged and the exception attached. `GooglePlacesTextSearchTests` asserts, for every reachable kind, one exception whose `FailureKind`, `StatusCode`, fixed message and null `InnerException` are exact, and one event 2101 whose only values are `Source`, `FailureKind` and the status, with no exception and no scope; the severity of 3xx, 4xx, 429 and 5xx; that sentinel strings in a transport message, the parser's input, the query, the key, the URL and the page token reach neither `exception.ToString()` nor any state value, scope or message; that the caller's cancellation, a success and a programming error log nothing, the last propagating as itself; and that a missing key sends no request.

- Spec LG-014 adds the social discovery cases: `PublicAddressPolicyTests` (non-global, mapped IPv6, configured CIDRs), `SafeWebsiteHttpClientTests` (pinned connect, no redirect, size and header bounds), `HomepageLinkTokenizerTests`, `ConservativeRobotsPolicyTests`, `SocialProfileLinksTests`, `WebsiteOriginTests`, `SocialDiscoveryAdmissionTests` (atomic slots, window, key cap, no refund) and `WebsiteSocialDiscoveryTests`. Application: `DiscoverSocialProfilesTests` (handler order with substitutes: nothing outbound before authorization and proof) and `SocialDiscoveryOptionsTests`; Api: `SocialDiscoveryRequestGuardTests`. They do not prove deployment egress denial or the allowlisted sites' real behavior; those are the operator's pre-enable checks (02-Service-Architecture.md).

#### `Kmg.Lumini.Platform.Bff.UnitTests`

- `Kmg.Lumini.Platform.Bff.UnitTests` — the BFF's decisions, extracted from `Program.cs` into
  classes so they can be checked at all: session policy against a passed-in instant, the
  minted token's claims, reading the bearer and hashing the session token, the block that
  stands in front of everything while a password change is outstanding, the refusal to
  compose a BFF with no `Bff:ApplicationId`, that the SPA entry point is served for
  revalidation, what `POST /auth/invitation` and `POST /auth/reset-password` answer and which sessions
  they end (`AcceptInvitation`, `ResetPassword`), and that `POST /auth/forgot-password` hides every
  refusal but a bad request (`RequestPasswordReset`). Also Platform's side of the Content
  Security Policy (`EntryPointContentSecurityPolicy`): the hashing of the inline scripts of
  `index.html` (read from a substituted `IFileProvider`), the refusal to start without that
  file, and that the Development policy is built in Development; the directive set itself is
  tested in `BuildingBlocks.Bff.UnitTests`. That the client starts under it needs a browser,
  and was checked by hand (spec 016). The other `/auth`
  routes are inline minimal-API code and wait for the integration tier. The proxy route
  table is read from the `appsettings.json` the project reference copies: every route goes to
  the cluster its key names, and none reaches `credentials`, `active-organization` or
  `authorization`. So is the audience a token is minted for. Not the wiring: that the
  middleware runs in that order waits for the integration tier.

#### `Kmg.Lumini.Platform.Web.UnitTests`

- `Kmg.Lumini.Platform.Web.UnitTests` — the WASM client's decisions about its session token:
  that every request to the BFF carries it, and when it is kept or forgotten. Getting that
  wrong means either a browser that keeps sending a dead token or one that drops a live one
  on a transient failure. The token store is faked and HTTP is scripted, so no JavaScript
  runtime and no browser is involved. Not the wiring: which clients the handler is attached
  to, and the `localStorage` calls themselves.
  It also covers the organization switcher's rules, which are kept in plain C# for this reason:
  `TreeModel` (lazy loading, "Show more", revealing a path, the WAI-ARIA tree keys),
  `OrganizationSearch` (the minimum length, stale answers, the list keys),
  `ReachableOrganizationTreeSource`, and when a switch is announced to other tabs. And the
  entity page rules, for the same reason: `EntityRoutes` (the addresses and the mode),
  `EntityPageModel` (what each mode offers and where Save, Cancel and a caller without write
  go), `AuthState.Can`, the user page's `UserForm`, `UserMessages` and `MembershipList`
  (which membership and role controls show, and the applications Add membership offers,
  spec 029), the application
  page's `ApplicationForm` and `ApplicationMessages`, the role page's `RoleForm` and
  `RoleMessages`, the organization pages' `OrganizationTreeSource`, `OrganizationForm`,
  `OrganizationMessages` and `OrganizationNavigation`, and the email template pages'
  `EmailTemplateForm` (including the source text, spec 027) and `EmailTemplateMessages`
  (spec 026). Not the
  Razor components and not the JavaScript modules: a component render or a browser event
  would need bUnit or a JavaScript runner, and neither is in the toolchain.

#### `Kmg.Lumini.LeadGen.Bff.UnitTests`

- `Kmg.Lumini.LeadGen.Bff.UnitTests` (specs LG-002, LG-006) - the BFF's decisions: the Content
  Security Policy built from `index.html` and the revalidated entry point (`Hosting/`), the
  exact proxy route table, including the LG-015 social discovery POST and its no-store responses, and the `/api` fallback (`ProxyRoutesTests`), the authenticated
  shell hosting, the auth endpoint subset, account recovery, `ApplicationCheck`, the
  configuration that removes resilience from the credential clients, and repository
  configuration checks (`Deployment/`: deploy values, pipeline triggers, build wiring). The
  checked-in values prove only what is in the repository; they do not prove the ingress
  certificate or effective deadlines (see `docs/Selfhosted/01-K3s-Deployment.md`, 4.4).

#### `Kmg.Lumini.LeadGen.Web.UnitTests`

- `Kmg.Lumini.LeadGen.Web.UnitTests` (spec LG-006) - the client's testable logic, ported with
  its classes from `Platform.Web.UnitTests`: `AuthState` and its gate routes, the
  isolated browser keys and switch broadcast, the session token handler, invitation tokens,
  account messages, the organization tree and search sources, and keyboard handling of the
  tree. Since spec LG-007 (`Searches/`) it also pins the Search pages' decisions: navigation
  and grants (`SearchNavigationTests`), history paging and states (`SearchHistoryTests`), the
  form, run state and generation handling (`SearchFormTests`, `SearchRunStateTests`), error,
  domain and quota messages (`SearchErrorsTests`, `SearchMessagesTests`), the detail view and
  safe links (`SearchResultsTests`, `SearchDetailTests`, `SearchLinksTests`) and the Search
  client registration (`SearchClientRegistrationTests`). Razor markup is a manual browser
  check; those for the Search pages (keyboard-only, narrow screen, delayed run, two-tab
  switch, reload, lost POST response, expired session) were not performed at LG-007. Spec LG-009 adds the Lead pages' decisions (`Leads/`: `LeadState`, `LeadErrors`, `LeadDetailState`, `LeadBatchSave`, `LeadSelection`, `LeadSourcePicker`, `LeadForm`, `LeadHistory`, `LeadNavigation`, `LeadPresentation`, grants in `AuthStateTests`; spec LG-031 adds `LeadReferenceFilterStateTests`: Apply-only drafts, Skip reset, Clear, paging, context change and late reply, failed read kept for retry - its browser checks were not performed; spec LG-032: `LeadSortStateTests` pin the sort as an Apply-draft with the filters, Clear back to `CreatedNewest`, Skip reset, paging and retry keeping the applied sort, context change and late reply rejecting the old order, a refused reference leaving the applied sort unchanged, sort not counting toward `IsApplied` and an undefined order sent as `CreatedNewest`; its browser checks were not performed; spec LG-033: `LeadListLocationTests` pin the allowlisted keys, canonical address and round trip, rejection of the whole address for duplicate, invalid, overflowing, unaligned or oversized input and dropping of unknown keys, and `LeadListNavigationStateTests` pin push versus replace for Apply, Clear and paging, Back and reload loading only the current intent with late replies rejected, context change clearing memory and replacing the address, hydration keeping a valid incoming address and a single empty-page recovery; its browser matrix (detail and Back, Back and Forward, reload, escaping, organization switch) was not performed; spec LG-034: `LeadNoteFeedbackTests` pin the note count (UTF-16 code units after the domain's trim, blank as null, the 4000 bound mirrored from the domain), the raw draft kept and never cut, an invalid save blocked, no PUT for an invalid or busy submit, validity transitions announced once, and the draft kept after a failure and discarded on cancel or context change, including a late save answer; its browser checks were not performed; spec LG-035: `LeadDeleteStateTests` pin the captured target (a route change cannot delete the new Lead), invalidation by context or permission loss, at most one DELETE while pending, close before dispatch as dismissal and after it as no rollback, navigation only for the current view's success, a known failure keeping the detail with a safe error, and an unknown outcome needing an explicit reload before a fresh confirmation; LG-009's `LeadDelete_ConfirmCancelOrFailure_PreservesDeclaredRemovalFlow` moved there from `LeadDetailStateTests`; its browser checks were not performed) and the BFF's exact Lead proxy routes (`ProxyRoutesTests`); its browser checks were not performed. Spec LG-011 adds `SearchCapabilitiesStateTests`, `ProviderAttributionTests` and `ProviderNoticesTests` (pure decisions, no Razor harness) and the capabilities route in `ProxyRoutesTests`; its browser checks were not performed. Spec LG-012 adds `SearchResultFiltersTests` and `SearchResultViewTests` (filters, sort modes, counts, eligibility, invalidation) and hidden-selection cases in `LeadSelectionTests`; its browser checks were not performed. Spec LG-013 adds `BusinessResultDetailsTests` (expansion state, field presentation, provenance, history references, save entry); its browser checks were not performed. Spec LG-015 adds `SocialDiscoveryStateTests`, `SocialDiscoveryMessagesTests`, `SocialCandidateLinksTests` and `SocialStatusFilterTests` (`Searches/SocialDiscovery/`: coordinator, defensive links, status filters; scripted `ISearchApi` responses, no Razor harness); its browser checks were not performed. Spec LG-017 adds `SearchAllowanceStateTests` (the allowance helper, deterministic with an NSubstitute `ISearchApi`) and, in `Kmg.Lumini.LeadGen.Bff.UnitTests`, the exact-GET allowance route and its fallback cases (`ProxyRoutesTests`); its browser checks (keyboard, live region, narrow viewport) were not run. Spec LG-026 adds deterministic overlapping-request cases to `TreeModelTests` (older opening or failure completing last, cancellation during path, roots or reveal, one request per parent, old nodes after reopening, `Invalidate` with an uncooperative source, retry after a cancelled or failed page), driven by `FakeTreeSource`'s holding mode that ignores cancellation. Spec LG-027 adds `OrganizationSwitcherStateTests` (opening and close cleanup, input revisions, `TryChoose` and `CompleteSwitch` decisions, repeated disposal) and cancelled-search cases in `OrganizationSearchTests`; its browser checks were not performed. Spec LG-028 adds `AccountSubmissionStateTests` (`Auth/`: single flight, generic failure message, retry, propagation of unexpected exceptions, secret cleanup ordering) and sign-in failure classification cases in `AuthStateTests`; its browser checks were not performed. Spec LG-029 adds password-policy cases to `AccountMessagesTests` (policy-neutral 400 for invitation and reset, known non-policy refusals, hint without a number) and `AuthStateTests` (change-password 400 and 401/403); its browser check of the rendered hint was not performed. Spec LG-030 adds `DialogInteropStateTests` (`Components/`: import ownership, disposal during import, closed and reopened panels, idempotent cleanup, a failing `end`), driven by `FakeDialogInterop`, a scripted `IJSRuntime` whose import replies are held and released by the test; its browser checks were not performed.

#### `Kmg.Lumini.BuildingBlocks.Sdk.UnitTests`

- `Kmg.Lumini.BuildingBlocks.Sdk.UnitTests` (spec LG-006) - the HTTP-client registration
  overloads (`HttpClient/`): the configuration callback runs once per resource client, after
  the optional handler.

#### `Kmg.Lumini.LeadGenSearch.*.UnitTests`

- `Kmg.Lumini.LeadGenSearch.Application.UnitTests` (specs LG-003, LG-005, LG-008) pins the composition (`ConfigureApplicationTests`), the run, list and read handlers, the contract's validation, the options, the source month and the target organizations, and (spec LG-011) the source usage policy, the run refusal before quota or source calls, the capabilities query and attribution kept through rank and dedup, (spec LG-021) a page the adapter rejects ending the run as `SourceUnavailable` with the earlier pages kept and every reservation counted, (spec LG-022) a page over the response budget ending the run the same way and the search's own deadline passing during a page's body read stored as `Timeout`, (spec LG-023) a repeated or cycling continuation token stopping the run as `SourceUnavailable` with no further reservation or request, planned caps completing ahead of a cycle, empty and duplicate-only pages with fresh tokens continuing, tokens differing only by case kept distinct and a cancellation during cycle detection storing nothing, (spec LG-024) the startup bounds of `SearchOptions` - nonpositive search limits, a timeout outside the timer's range (the exact bound accepted) and an unconvertible value refused naming only the key, nonpositive allowances kept as disabled, omitted settings kept at their defaults, and `AddApplication` failing during composition before the options are registered - (spec LG-025) `BusinessSourceUnavailableExceptionTests` (the classified constructor's fixed messages, null inner exception and kind/status validation, the legacy constructor unchanged) and a classified failure ending the run with only `SourceUnavailable`, and for leads the save handler (secondary Search Read proof, same-organization check, duplicates, no staging on refusal, no catch of a commit conflict), the list (spec LG-031: `LeadQueriesTests` pin the trimmed, case-exact reference filter, the 256-character bound refused before any query or caller context, and its composition with status and the active organization for count and paging; spec LG-032: an undefined sort refused before any query access, each sort order's field with the `Id` tie-break, the filtered sort's count and paging for the active organization only and an omitted sort keeping `CreatedNewest`), update and delete handlers, the gate cases (`LeadGateTests`) and the organization-deletion order. `Kmg.Lumini.LeadGenSearch.Domain.UnitTests` holds the `Search`, `BusinessIdentity` and `Lead` aggregates' tests (triage transitions, the 4,000-character trimmed note, no-op updates, content-free events). `Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests` is described above. `Kmg.Lumini.LeadGenSearch.Sdk.UnitTests` (spec LG-007) pins the one decision in the SDK, the registration callback overload (`RegisterSearchClient_Callback_PreservesResourcePathSerializationAndSingleRegistration`). `Kmg.Lumini.LeadGenSearch.Api.UnitTests` pins the endpoint decisions (`SearchAllowanceNoStoreTests`, `SocialDiscoveryRequestGuardTests`); the startup is a manual smoke through the AppHost.

#### `Kmg.Lumini.Quant.Bff.UnitTests`

- `Kmg.Lumini.Quant.Bff.UnitTests` (spec Q-002) — the Quant BFF's hosting decisions: the
  nonce (`CspNonce`: base64 of exactly 16 bytes from the byte source it is given, so no real
  randomness is involved), the policy for a nonce (`QuantContentSecurityPolicy`: script
  admitted by that nonce and by no hash, and its Development variant), and that
  `NoAntiforgeryStateProvider` never has a token. Not the wiring - that every response gets a
  fresh nonce, that no page sets a cookie, the 404 - which
  `Kmg.Lumini.Quant.Bff.IntegrationTests` checks through the host; see *Integration tier,
  first step*.

#### `Kmg.Lumini.Quant.Web.UnitTests`

- `Kmg.Lumini.Quant.Web.UnitTests` (spec Q-006) — the Quant WebAssembly client is a host
  project, and what is tested is the part of it that is a decision rather than wiring, kept in
  plain C# for that reason: the fixed "en" number format (`NumberFormat`), the UI text and the
  MathML Core formulas (`LabText`, `Formulas`), and the lab's rules - the controls' steps,
  ladders and grid moves (`Lab01Controls`), playback, the session and its transitions, the
  chart model and its axis ticks, the thinning of tick labels that do not fit (spec Q-008,
  DEC-40: `ChartTicksTests` for `ChartTicks.Thin` - first and last kept, the stride, visible
  neighbours never overlapping at any length; `ChartTickBandsTests` for the per-band visibility
  classes the SVG prerender carries, equal to the rule at each band's floor and only literal
  classes from the table), the per-frame step (`Lab01StageFrame`, with the draw as a
  recording delegate), the stage registry, the drawer and sheet positions, the readout tween,
  roll and announcer, the shortcut and URL-write policies, and the link's notices; for spec
  Q-007 the lab registry (`LabCatalogueTests`: unique ids and slugs from the engine, the path,
  a canonical `HeroQuery`, groups, featured labs, text and time), the preview rules
  (`PreviewPolicyTests`: the hero's still, cross-fade, hold, play once at 2x, replay, reduced
  motion and the link's `t`; the card's play once at 4x on hover or focus, the return to its
  still, no hover capability, reduced motion and the lost slot; `CardPreviewSlotTests`) and
  the Methodology's engine version (`MethodologyTextTests`); and for spec Q-008 the design
  tokens of `Styles/app.css` (in `Styles/`): `TokenContrastTests` checks A11Y-01 in both
  themes - text and muted text on bg and surface at least 4.5:1, every data role on the stage
  background (surface) at least 3:1, the focus ring (`--quant-theory`) and
  `--quant-control-boundary` at least 3:1 on bg and surface (DEC-38) - with a translucent
  colour composited over its background (source-over in sRGB) before the WCAG 2.2 ratio, and
  logs the measured ratios; `TokenSetTests` checks that the no-script dark block equals the
  scripted one, that no type size in any block is below 0.75rem, that `readout-compact` is
  smaller than `readout` (DEC-43) and that every glow token is zero in the light theme (DS-03).
  They read the stylesheet itself, not a hand-kept table of its values, so a token change is
  tested as it ships: `QuantTokenSheet` parses the `--quant-*` declarations per selector
  (comments dropped, an `@media` around a rule transparent, equal selectors merged in source
  order) and resolves each theme as `data-theme` applies it.

#### `Quant.Web.UnitTests`: the progressive preview (spec Q-009)

For spec Q-009 the progressive
  preview: `FillPolicyTests` (the three per-frame caps, filling up to the progress before the
  maximum, one preview per input during a continuous move, Final/Provisional/Hold/Updating and
  the hold clock by timestamps), `ReadoutCadenceTests` (the 100 ms cadence during a continuous
  move, release waiting for the first complete frame and then refreshing at once), and new
  cases in `Lab01SessionTests` (continuous moves and change kinds, the shown and complete
  pairs, failures inside the one refresh step), `Lab01StageFrameTests` (provisional, hold and
  Updating frames), `Lab01ChartModelTests` (the overlay cache, reused buffers, layout table
  version 2), `Lab01ReadoutRollTests` and `ReadoutAnnouncerTests` (the "≈" marks, nothing
  provisional announced), `Lab01ControlsTests` and `LabStageRegistryTests` (held keys),
  `LabTextTests` (the stage tag's words) and `TokenContrastTests` (`warning` on `surface` at
  4.5:1).

#### `Quant.Web.UnitTests`: lab-generic pieces and the LAB02 page (spec Q-011)

For spec Q-011 the lab-generic pieces and the LAB02 page: `LabControlsTests` (the key
  and slider algorithms over a `ControlSpec`; `Lab01ControlsTests` pass unchanged through its
  forwards), `StageLayoutTests` (version 3, the shared header written at `StageLayout`'s
  indices by every kind's `Pack`), `FillPolicyTests` (items per progress unit, 1 unchanged, below
  1 throws), `Lab01ChartModelTests` (LAB01's entries kept under version 3), `Lab02ControlsTests`
  (the table, the n ladder, the Sequences keys, the band checkbox under Cauchy),
  `Lab02SessionTests` (the bounded fill before live and `HasResult` above
  `Lab02.WorkWarningLevel`, preview and hold per change kind, the release after a move,
  transitions, playback at 100 observations per second, the work warning read from the level,
  the caps at their floors), `Lab02StageFrameTests` (the caps, items per unit = M, the held view
  re-packed without reading the run, an `x` change waiting for a hold, the first complete frame
  above the level drawn with no morph), `Lab02ChartModelTests` (every path drawn, the shared
  grid's bound and its appends, exact running means, the band, axis ranges from parameters
  only, clamped coordinates, the Error chart's log grid, gaps and messages, the not-computed
  model, the paths kind's pack and its grid identity), `Lab02ReadoutRollTests`,
  `Lab02LinkNoticesTests`, `Lab02TextTests` (the verbatim DEC-54 caption and reason, the work
  warning, the Theory formulas, no exact-outcome promise in Try this and presets),
  `NumberFormatTests` (`WorkTotal`), `LabCatalogueTests` (LAB02 after LAB01, featured, the hero
  still LAB01) and `NoticeTests`; LabEngine's `LabDefinitionTests` pins
  `Lab02.WorkWarningLevel` as a 1-2-5 value not below 100 000 and that no curated Try this sets
  n × M above it (DEC-56).

#### `Quant.Web.UnitTests`: the LAB03 page (spec Q-014)

For spec Q-014 the LAB03 page: `LabControlsTests` (`ProductStop`:
  unchanged within the effective maximum, else the largest rung or grid value at or below it
  strictly between the current and the proposed value, or the current one, with the boundary
  cue; Home and End through it), `StageLayoutTests` (version 4, the shared header for the means
  kind too), `Lab01ChartModelTests` and `Lab02ChartModelTests` (version 4, their indices kept),
  `Lab03ControlsTests` (the table, the n and R ladders, static range labels, the Show segmented
  control), `Lab03SessionTests` (the bounded fill before live and `HasResult` above
  `Lab03.WorkWarningLevel`, an affine model drag drawn exactly with no fill, a Binomial preview and
  its refill release, the n and R holds, transitions per change, playback at 200 replicates per
  second, the typed refusal over the product limit, the work warning read from the level, the
  caps at their floors), `Lab03StageFrameTests` (the caps, items per unit = n + 1),
  `Lab03ChartModelTests` (density bars at explicit bin edges, Z and raw means, the overlay, the x
  range from parameters only and widened to a lattice's outer edges, the ticks, LAB01's y rule,
  the Source chart, the not-computed model, the kind-3 pack with its 8-long geometry header),
  `Lab03ReadoutRollTests`, `Lab03LinkNoticesTests`, `Lab03TextTests` and `LabCatalogueTests`
  (LAB03 after LAB02, three featured, the hero still LAB01); LabEngine's `LabDefinitionTests`
  pins `Lab03.WorkWarningLevel` as the measured 1-2-5 N\*.

#### `Quant.Web.UnitTests`: the lab session extraction (spec Q-019)

For spec Q-019 the lab session
  extraction: `LabControlTableTests` (an unknown id throws, the Uniform stop equal to
  `LabControls.UniformStop` inside a constraint and the proposed value outside every one, the
  product stop over `EffectiveMax`, static range labels, slider values and positions equal to
  `LabControls`); the base session and stage frame have no test of their own and are exercised
  through LAB02-LAB04's session and stage-frame suites, which changed only by the type renames.
  Every policy, tween and announcer takes the frame timestamp as an argument, so no clock is read.
  Not the Razor components, the JavaScript modules (`lab-stage.js` and its `lab-stage/` graph,
  `motion.js`) or the `[JSImport]`/`[JSExport]` interop: they need bUnit, a JavaScript runner or
  a browser, none of which is in the toolchain; they are checked by hand (see *Manual browser
  checks*). The one exception reads source text, not behaviour: `Labs/StageModulesTests`
  (spec Q-041) embeds the stage modules and checks that every `StageLayout` kind has exactly one
  registered kind module and that every import is relative, core importing no kind and a kind
  only core.

#### `Quant.Web.UnitTests`: the control display scale (spec Q-044)

`ControlSpecTests` (identity at scale 1, exact decimal scaling, the double fallback, `DisplayText`,
typed text with a trailing unit, the display-unit messages, the init-accessor checks through
`with`), `LabControlTableTests` (scaled range labels, the constructor's ladder, integer, choice and
constraint-end checks) and `LabTextTests` (each message with and without a unit). No lab has a
scaled control yet, so the `LabSession` wiring is first tested by its first consumer's session and
host suites; the unchanged LAB02-LAB08 suites prove scale 1 changes nothing.

#### Labs without progress (spec Q-032)

A test-only definition `ModeLab` (a Choice `mode` none/size/bound, a size `n` applying for
`size`, a real `x` with a `ProgressBound` of LAB10 hedging's shape) is written once in each test
project that needs it: `Kmg.Lumini.Quant.LabEngine.UnitTests/ModeLab.cs` for `LabDefinitionTests`
and the `LabLink*Tests`, and a copy in `Kmg.Lumini.Quant.Web.UnitTests/Labs/` with `ModeSession`
(`Labs/ModeSession.cs`, over a fake computation whose `Max` is the work-item count) for
`LabSessionProgressModeTests` - open, change, re-pin, the agreements, `Failed` and the preview
card. There is no shared test project to hold one copy.

#### `Kmg.Lumini.ServiceDefaults.UnitTests`

- `Kmg.Lumini.ServiceDefaults.UnitTests` — the management-port rule behind
  `MapDefaultEndpoints` (health answers on the management port only). The rule
  replaced an `IsDevelopment()` gate, so getting it wrong either breaks every
  readiness probe or exposes health publicly; see
  [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md) §7.

#### Naming and the test tree

Naming follows the project convention `Kmg.Lumini.<Zone>.<Layer>` with a
`.UnitTests` suffix. The integration tier uses `.IntegrationTests` (see *Integration tier,
first step*).

```text
test/
├── BuildingBlocks/
│   ├── Kmg.Lumini.BuildingBlocks.Domain.UnitTests/
│   ├── Kmg.Lumini.BuildingBlocks.Application.UnitTests/
│   ├── Kmg.Lumini.BuildingBlocks.Api.UnitTests/
│   ├── Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests/
│   ├── Kmg.Lumini.BuildingBlocks.Bff.UnitTests/
│   └── Kmg.Lumini.BuildingBlocks.Sdk.UnitTests/
├── Host/
│   └── Kmg.Lumini.ServiceDefaults.UnitTests/
├── Access/
│   ├── Kmg.Lumini.Access.Domain.UnitTests/
│   ├── Kmg.Lumini.Access.Application.UnitTests/
│   ├── Kmg.Lumini.Access.Infrastructure.UnitTests/
│   └── Kmg.Lumini.Access.Sdk.Gate.UnitTests/
├── Platform/
│   ├── Kmg.Lumini.Platform.Bff.UnitTests/
│   └── Kmg.Lumini.Platform.Web.UnitTests/
├── Customer/
│   ├── Kmg.Lumini.Customer.Domain.UnitTests/
│   ├── Kmg.Lumini.Customer.Application.UnitTests/
│   └── Kmg.Lumini.Customer.Infrastructure.UnitTests/
├── Notifications/
│   ├── Kmg.Lumini.Notifications.Domain.UnitTests/
│   ├── Kmg.Lumini.Notifications.Application.UnitTests/
│   └── Kmg.Lumini.Notifications.Infrastructure.UnitTests/
├── LeadGen/
│   ├── Kmg.Lumini.LeadGen.Bff.UnitTests/
│   ├── Kmg.Lumini.LeadGen.Web.UnitTests/
│   ├── pilot/       # LeadGen pilot verification fixture and runbook (spec LG-020), own Directory.Build.props
│   │   ├── Kmg.Lumini.LeadGen.Pilot.AppHost/          # test-only executable, not a test project
│   │   ├── Kmg.Lumini.LeadGen.Pilot.Checks/           # test-only executable, not a test project
│   │   ├── Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests/
│   │   └── Kmg.Lumini.LeadGenSearch.PilotHost/        # test-only executable, not a test project
│   └── ui-check/    # LeadGen keyboard, focus and layout checks (check.mjs), manual, not a test project
├── LeadGenSearch/
│   ├── Kmg.Lumini.LeadGenSearch.Domain.UnitTests/
│   ├── Kmg.Lumini.LeadGenSearch.Application.UnitTests/
│   ├── Kmg.Lumini.LeadGenSearch.Api.UnitTests/
│   ├── Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests/
│   └── Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/
├── Tools/
│   └── Kmg.Lumini.Tools.RepoLint.UnitTests/
└── Quant/
    ├── Kmg.Lumini.Quant.Bff.UnitTests/
    ├── Kmg.Lumini.Quant.Bff.IntegrationTests/
    ├── Kmg.Lumini.Quant.Web.UnitTests/
    ├── Kmg.Lumini.Quant.LabEngine.UnitTests/
    ├── perf/        # LAB01-LAB03 performance script (measure.mjs), manual, not a test project
    └── ui-check/    # Quant pages' layout check script (check.mjs), manual, not a test project
```

#### A test project with no tests

A test project with no tests passes the gate: the tests run under VSTest
(`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`), where such a project reports "No test
is available" and exits 0, and the CI step fails only on a non-zero exit (`PublishTestResults`
has `failTaskOnMissingResultsFile: false`).

#### Mirrored in the solution file

Per the project convention, every folder/project added under `test/` on disk is
mirrored in `Lumini.slnx` at the same relative path, under a `/test/` solution
folder that mirrors the zones.

### Toolchain (all free for commercial use, no license fees)

| Concern | Choice | License |
|---|---|---|
| Test framework | **xUnit v3** | Apache 2.0 |
| Mocking / test doubles | **NSubstitute** | BSD |
| Assertions | **Shouldly** | BSD |
| Coverage collection | **coverlet** | MIT |
| Coverage reporting | Azure DevOps built-in publish | — |

Rationale for avoiding the common alternatives: **Moq** shipped the SponsorLink
telemetry episode and is avoided on trust grounds; **FluentAssertions v8** (2025)
requires a paid commercial license — Shouldly is the free equivalent. Nothing in
the chain above costs anything for commercial use. RepoLint's `banned-package` rule fails
a `PackageReference` or `PackageVersion` to Moq or FluentAssertions.

Shared test dependencies and target framework are centralized in a
`test/Directory.Build.props` so individual test `.csproj` files stay thin and
versions move in lockstep.

### Conventions for writing tests

- **Arrange–Act–Assert**, one behaviour per test. Prefer several focused tests
  over one test with many assertions.
- **Test naming:** `Method_Scenario_ExpectedOutcome`
  (e.g. `Handle_WhenSkipExceedsCount_ReturnsEmptyPage`). RepoLint's `test-name` rule
  accepts two to four PascalCase parts joined by single underscores, so the scenario part
  is optional (`Method_ExpectedOutcome`) and one extra part is allowed.
- **Test the public behaviour, not the implementation.** Assert on observable
  outcomes (returned values, raised domain events, thrown exceptions), not on
  private internals.
- **No I/O in unit tests** — no real database, file system, network, clock, or
  `Guid.NewGuid()`/`DateTime.Now` non-determinism. Inject those as abstractions
  and substitute them.
- **A test that needs a repository file's content embeds it** instead of reading it from
  disk: the test project links the file as an `<EmbeddedResource>` with a fixed
  `LogicalName`, and the test reads `GetManifestResourceStream` - assembly memory, so no file
  system and no path that depends on the working directory, and the test reads the shipped
  file itself rather than a hand-kept copy of its values that could drift. The precedent is
  Quant.Web's `Styles/app.css` in `Kmg.Lumini.Quant.Web.UnitTests` (spec Q-008).
- **Domain tests need no mocks** — construct the object and assert. Mocking in a
  domain test usually signals a leaked dependency.
- **Application handler tests** substitute every collaborator with NSubstitute and
  assert on the handler's result and its interactions with those collaborators.

### Numeric tests

`Kmg.Lumini.Quant.LabEngine` is pure computation, with nothing to substitute, so
`Kmg.Lumini.Quant.LabEngine.UnitTests` (spec Q-003) asserts values. **Known-answer tests**
check a primitive against published reference outputs (SplitMix64, xoshiro256**, the FNV
test vectors) or offline high-precision values (AS241 points, log-factorials); **golden-vector
tests** pin the values engine version 1 generates - stream keys, raw outputs, uniforms,
normals - so a change that alters one fails until the engine version is bumped (ENG-44). The
tolerance follows how a value is computed: values derived by integer arithmetic and exact
scaling (stream keys, raw outputs, uniforms) are compared **bit-exact**; anything that goes
through `System.Math`, and so through the platform's libm, at **relative 1e-12, or absolute
1e-12 near zero**, because CI runs on Linux and libm differs by an ulp or two between
platforms. Discrete draws are integers but are decided through `Math.Log`/`Math.Exp`, so they
are **not bit-exact across platforms**: golden fixtures choose every uniform far from a CDF
step, and histogram fixtures every value far from a bin edge, so their counts are exact.
**Statistical checks** - a sample's mean and variance within four standard errors - draw
from a fixed seed, so they are deterministic unit tests like any other and each runs well
under a second.

A lab's generation (spec Q-005) is tested the same way:

- **Golden margin first.** A golden test pins histogram counts and statistics, and first
  asserts its own margin: no observation within 1e-9 relative (absolute near zero) of a bin
  edge, and no base uniform within 1e-9 of a CDF step, so its counts are exact on every
  platform.
- **Golden values per distribution.** Each catalogue distribution's default run is pinned
  from the implementation; the Normal and Exponential defaults are also cross-checked against
  the values of the spike that measured them (seed `3f9a01c2`, n = 5 000, 40 bins). Snapshots
  are compared through a test helper (`SnapshotAssert`), since histograms and statistics
  have reference equality.
- **Sampling checks over many seeds.** "The sample mean converges to the theoretical mean" is
  checked as the mean of the estimates over 200 seeds (n = 1 000 each) lying within four
  standard errors of the theoretical value, the standard error taken from those 200
  estimates - one check per distribution and statistic, not one per seed, so the false-alarm
  rate stays negligible.
- **Link round-trip.** For valid values, seed and progress, parsing a formatted link gives
  back the same seed and progress, no rejected key, and the same values on every applying
  parameter (defaults elsewhere).
- **Progressive fill equals a fresh run** (spec Q-009). `Lab01RunTests` checks, across the
  five distributions and bitwise (`BitConverter.DoubleToInt64Bits`), that a run filled in
  chunks of any size, retargeted mid-fill, snapshotted at any sequence of progress values,
  across a checkpoint boundary, after a bins or size change, or read through `Provisional`,
  gives the same counts, below/above/total, statistics and recent observations as a new run
  with the final inputs; `RunningStatisticsTests`, `ContinuousHistogramTests` and
  `DiscreteHistogramTests` check that `Copy()` continues bit-identically and is independent.
- **Per-lab golden runs and statistics** (LAB02 onward) are in each lab's file under [quant/labs/](quant/README.md#labs), section *Engine tests*. A new lab adds its own there, not here.
- **Special functions against a high-precision reference** (spec Q-015). `StudentTTests`
  checks the t CDF's smaller side at relative 1e-12 and the quantile at relative 1e-10 against
  values computed with mpmath at 60 digits, cited in the test, over df 1..2 000 (spec Q-030;
  rows at df 1 998 and 2 000 straddle the continued fraction's branch switch) and tails down
  to 1e-300, plus monotonicity over a decade grid; a reference digit is never typed from
  memory. A float64 prototype checked against the reference before the C# is written is what
  found the first method's tail cancellation. `NormalTests` (spec Q-018) checks `Normal.Cdf`'s
  small side at relative 1e-13 against mpmath at 60 digits across every branch point down to
  `|x|` 37, non-negative and not NaN below the floor (`double.MinValue` and `double.MaxValue`
  included), bitwise symmetry, the round trip with `InverseCdf` over decades 1e-300 .. 0.5 and
  monotonicity over a decade grid; its float64 prototype was checked against the reference first.
  It also checks `Normal.InverseCdf` (AS241) at reference points from 1e-300 to 1 - 2^-53 at
  relative 1e-14 (absolute 1e-14 near zero).
- **Test size** (from spec Q-015 on). A test generates at most 1 M draws in total and runs well
  under a second; sequence, chunk and retarget tests use small sizes (Q-015: n <= 20, R <=
  300); a range-corner test retargets one run through its combinations instead of drawing a
  new one per combination. Earlier labs' larger tests stand as written.

### The rule: every feature is covered by tests

**Every new feature or behaviour change in a mandatory layer (`*.Domain`,
`*.Application`, `BuildingBlocks` Domain/Application) must ship with unit tests in
the same pull request.** A bug fix ships with a test that fails without the fix.
This rule is also recorded in `CLAUDE.md` so it applies to AI-assisted changes.

Enforcement is **qualitative at review plus hard at the gate**:

- **At PR review**, the reviewer confirms the feature is meaningfully covered.
  "Meaningfully" means the new behaviour and its edge cases, not a coverage number.
- **At the merge gate**, the build-validation policy (see `07-CICD-Pipelines.md`)
  runs the affected zone's tests and **blocks the merge into `main` if any test
  fails**. This is already how the gate works; tests simply become part of what it
  runs.
- **Coverage is collected and published for visibility, not gated.** We do not
  fail a build on a coverage percentage. A hard threshold this early invites
  gaming and blocks legitimate PRs; the qualitative rule plus a green,
  always-passing suite is the guarantee that matters. Revisiting a per-layer
  threshold on `*.Domain`/`*.Application` is an explicit open question for when the
  suite is mature.

### CI integration

Testing rides the existing trunk-based merge gate from `07-CICD-Pipelines.md` -
no new pipeline, no new gate mechanism. Concretely:

- Which tests a zone runs comes from the zone map `pipelines/test-zones.json`: each zone's
  own `tests` and the shared groups (`test/BuildingBlocks`, `test/Host`, ...) it compiles
  against (spec 031). A pipeline passes only its `zone` to `pipelines/steps/dotnet-ci.yml`;
  RepoLint's `tests` command selects every `*.UnitTests.csproj` and
  `*.IntegrationTests.csproj` under the selected paths, and each runs with `--logger trx`
  and the `XPlat Code Coverage` collector. Results and coverage are then published via
  `PublishTestResults@2` and `PublishCodeCoverageResults@2`.
- On a PR the gate runs the zone's own tests always and a shared group's tests only when
  the PR changes that group (`git diff HEAD^1 HEAD` on the merge commit), falling back to the
  zone's full set when the changes cannot be read, are empty, or touch an `alwaysFull` file.
  CD runs the zone's full set on the commit it ships. See `07-CICD-Pipelines.md`,
  *Which tests a pipeline runs*.
- Each service's CI also restores/builds its composition root, which catches the
  Api/Infrastructure wiring that unit tests do not cover. The gate is **path-scoped**:
  its filters are derived from the same map (`local.path_filters` in
  `terraform/azure-devops/project/main.tf`) and include the zone's test paths and the
  `alwaysFull` files, so a test-only change still triggers - and is validated by - the same
  gate.
- The Tools zone's tests (`test/Tools/`) run on the `repo-lint` gate
  (`pipelines/repo-lint.yml`), which has no path filter, so every PR runs them.
- The suite must stay **fast and deterministic** - unit tests and in-process host
  tests only at the gate, so PR feedback stays quick as services multiply.

#### Running the same selection locally

- One zone's full set: `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests <Zone> --run`.
- The zones a branch touches:
  `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests --changed-from origin/main --run`
  (committed, uncommitted and untracked changes; a file no zone covers selects nothing; an
  `alwaysFull` file or an unreadable diff selects every zone's full set).
- Without `--run` the command prints the selected test projects, one per line.

`/implement` uses the same selection: each wave gate (`.claude/scripts/wave-gates.sh --base
<sha>`) and each implementer test only the zones the wave or task touched, and one
whole-solution `dotnet test Lumini.slnx` runs before the final review.

### Integration tier, first step

The first integration tests are **host tests, run in process** (spec Q-002).
`Kmg.Lumini.Quant.Bff.IntegrationTests` starts the Quant BFF under
`WebApplicationFactory<Program>` (`Microsoft.AspNetCore.Mvc.Testing`, MIT, test-only) on a
`TestServer` and checks what only the composed host can show (`QuantBffHostTests`):

- no component route sets a cookie outside an allow-list, which is empty (DEC-16). The routes
  come from the host's `EndpointDataSource`, so a new page is covered without editing the test,
  and a route with parameters the test cannot fill fails it rather than being skipped;
- the nonce in the policy header is the one on the page's boot script (and on its import map,
  where the static-assets manifest resolves), and two requests get different nonces;
- an unknown path renders the not-found page with 404, the header's nonce and no cookie;
- a static asset carries the policy, and a page carries no `Cache-Control: no-store`;
- every HTML response is `Cache-Control: private, no-cache` - a page
  (`Get_Page_IsPrivateAndNoCache`) and the not-found page
  (`Get_UnknownPath_IsPrivateAndNoCache`) - while a static asset is not marked `private`
  (`Get_StaticAsset_IsNotMarkedPrivate`; the host runs in Development, where `MapStaticAssets`
  disables caching, so the deployed asset caching is not visible here) (spec Q-004);
- with a management port set, `/health` on the app port answers 404 with the not-found page
  (`Get_HealthOnAppPortWithManagementPort_RendersNotFoundPage`, spec Q-004);
- the boot script sets the motion attribute, and the LAB01 page's server HTML holds its
  title, explanation and formulas, the island prerendered as a WebAssembly component in the
  state its query opens (the ready-state SVG, empty readouts, disabled controls, an invalid
  query's notice), the `<noscript>` notice, the nonce and `noindex` (the `Get_Distributions_*`
  tests, spec Q-006);
- the shell (spec Q-007): the top bar's Labs menu from the catalogue ("All labs", divider,
  groups) and both Methodology links
  (`Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs`), the Display dropdown's Theme and
  Motion sections, items and check (the `Get_Page_Display*` tests, spec Q-057), `aria-current` on the current
  page's links (`Get_LabsPage_MarksAllLabsAriaCurrent`) and the footer
  (`Get_Page_HasFooterWithLabsMethodologyAbout`); the home page's text, calls to action and
  "Start here", and its hero prerendered as a `LabPreview` island with the Completed SVG, a
  disabled button and the link with `t=5000` (the `Get_Home_*` tests); the catalogue's grouped
  cards, hidden empty groups, roadmap line and one prerendered preview per built lab (the
  `Get_Labs_*` tests); Methodology's sections and MathML and About's roadmap anchor and credits;
  and each shell page's title, description, `noindex`, nonce and `private, no-cache`
  (`Get_ShellPages_CarryTitleDescriptionNoindexNonceAndPrivateNoCache`). `QuantBffHostTests`
  is a `partial` class with one file per area, among them one per lab page (LAB02 to LAB15)
  and the languages (`Languages`, `LanguagePages`, `OfferedLanguages`, spec Q-058 and Q-059);
- no endpoint other than a component takes a reserved product path (DEC-18).

What this tier settles:

- **The suffix is `.IntegrationTests`**: a second test project beside the production
  project's `.UnitTests`, in the same zone (`test/Quant/`) and in `Lumini.slnx` under `/test/`.
- **The same gate runs it.** RepoLint's `tests` command selects
  `*.IntegrationTests.csproj` together with `*.UnitTests.csproj` under a zone's test paths,
  so integration tests run on the same path-scoped gate, with no pipeline or policy of their
  own (see `07-CICD-Pipelines.md`).
- **They are exempt from the unit tier's "no HTTP" rule**, and only from that: the requests go
  to a `TestServer` inside the test process, with no socket, no network and no database, so
  the tests stay as fast and deterministic as the gate needs.
- **The host runs in the Development environment, set explicitly** by the factory, and the
  tests assert the Development variant of the policy. The host runs from build output, not
  a publish: its static assets (`css/app.css`, `js/theme.js`, `_framework/*`) live in other
  projects and are found through the static web assets runtime manifest, which only
  Development loads. The factory also points the cache connection string at a port nobody
  listens on (`localhost:1,abortConnect=false`, spec Q-058), so the host starts, its language
  snapshot fails to read and offers English only, and no connection succeeds.
- **A second factory, `QuantBffAllLanguagesHostFactory`** (spec Q-059), runs the same host with
  every supported language offered (English, Spanish, Ukrainian), so the es/uk URLs render or
  redirect as the translations decide rather than as the settings do.
- **Still deferred:** API tests through the real DI container and MediatR pipeline, and
  **Testcontainers** for PostgreSQL, as planned under *Tiers*.

### Manual browser checks

What runs only in a browser - a JavaScript module, the `[JSImport]`/`[JSExport]` interop, a
canvas, the layouts, focus, the clipboard - has no automated test, because the toolchain holds
no bUnit, JavaScript runner or browser driver. For a Quant page it is checked by hand, by the
task the spec names for it, and the results are recorded in that spec (spec Q-006 is the
first; its *Results* block shows the shape):

#### Browsers

- **Browsers.** Chromium and Firefox, and Safari (WebKit) when one is available - a run
  without it says so. Under the enforced Content Security Policy: no console error and no
  violation, no `Set-Cookie`; the page's own behaviour - controls by keyboard alone with a
  visible focus ring, the shortcuts key by key, focus after boot and after enhanced
  navigation, the layouts at each breakpoint, theme and motion switches, A11Y-01 contrast in
  both themes, reduced motion - and the live region where no screen reader is run.

#### Shell and previews (spec Q-007)

- **Shell and previews** (spec Q-007). One runtime download on a page with several islands;
  off-screen stages get no frames (a performance trace) and resume without a jump, and a
  below-the-fold preview stays SVG until scrolled in; reduced motion shows stills and a
  switch back to Full resumes; shortcuts are inert on pages without a lab; the hero plays once,
  pauses off-screen, pauses with `t` in its link and replays; a card plays on hover and focus
  only and returns to its still; enhanced navigation (`/` -> `/labs` -> lab -> back) disposes
  the stages, counted as live stages after each step; formulas render after an enhanced
  navigation into `/methodology`; a popover closes after following a link inside it and the
  new h1 gets focus; the Methodology link at 320, 360 and 390 px (in the menu) and from 400 px
  (in the bar), with no overflow; the footer and `aria-current` on every page; the video
  credit as a plain link with no request to a third party.

#### Design tokens (spec Q-008)

- **Design tokens** (spec Q-008). What the token tests cannot see: a theme switch recolours
  the chart without a reset, and the light theme draws no canvas shadow; reduced motion makes
  motion instant with the glow static; chart text at least 12 px with no overlapping tick
  labels in the canvas and, script off, in the SVG prerender (DEC-40, DEC-42); no horizontal
  scroll at 320 px (A11Y-07); the fonts come only from the own origin with `font-display:
  swap`, and with their responses held back the text shows in the fallbacks.

#### Progressive preview (spec Q-009)

- **Progressive preview** (spec Q-009). What the unit tests cannot see: the stage tag's words,
  fade and absence on a final view or a cross-fade, the "≈" marks and their hanging width at
  each breakpoint, a held arrow key behaving as a drag, holds and "Updating…" (forced with x20
  throttling), and that the live region announces no provisional value - read through canvas
  `fillText` instrumentation from an init script and a `MutationObserver`, never a page hook.

#### Per-lab pages

- **Per-lab pages** (LAB02 onward): each lab's file under [quant/labs/](quant/README.md#labs), section *Manual browser checks*. A new lab adds its checks there, not here.

#### The LAB01-LAB05 audit fixes and the page frame and lab grid (specs Q-025 and later)

- **The LAB01-LAB05 audit fixes** (spec Q-025) **and the page frame and lab grid** (spec
  Q-027). Layout is checked by a committed script,
  `test/Quant/ui-check/check.mjs` (its `README.md` says how to run it and lists every case):
  `npm ci` once (`playwright-core` 1.56.1, the only dependency, driving the system Chrome, as
  `test/Quant/perf`), then `node check.mjs <baseUrl>` against a Release publish in Production. It
  opens the twelve lab pages, `/`, `/labs`, `/about`, `/methodology` and a 404 path at 320 x 640,
  360 x 740, 768 x 1024, 1200 x 800, 1280 x 800, 1440 x 900 and 1920 x 1080, each with script on
  and off, a page only at the widths where one of its cases runs (plus LAB05 at `reps=5`, where
  R < m gives the families caption its longest note, and LAB03 at `dist=pois&n=5&t=100`), reads
  the DOM, computed styles and canvas pixels from outside the page (no hook ships), prints one
  line per case and exits non-zero on a failure. Q-025's cases run on LAB01-LAB07 (LAB06 and
  LAB07 since spec Q-047, V1, LAB06's scrubber at `steps=10000&t=0` and LAB07's mean-value title at
  `est=mean`) at 320, 360 and 768 px: **no
  sideways scroll** (`scrollWidth <= clientWidth`; LAB05's wrapping families caption included,
  F21); with the dock pinned, **every focused element ends above the dock** and **the footer
  scrolls into view** (F01; also on LAB06 and LAB07, `DOCK_LABS`); **the scrubber's width** at
  `n=100000&t=0` at least its minimum (F06); **the MathML script floor** - no element inside
  `math` on the lab pages and `/methodology` computes below 12 px (F07, DEC-41); **the y titles**
  without script - the y labels on the plot, every title inside column 1's allowed span and
  overlapping no other text, its measured L, W2 and W3 at most its `ChartTitleWidths` entry, a
  LAB01 scan at 320-400 px and a LAB03 scan at 320-380 px in 2 px steps, and LAB03's Source plot
  at least 3rem with and without script (F08, DEC-190); and **every tooltip named** by a
  `tabindex="0"` element's `aria-describedby` (F03). Q-027's cases (finding `Q027`), at the
  widths its *Acceptance* names: **frame-edges** - the header and footer content, the title row
  and the page body share one left edge, and their right edges where they span the frame, within
  1 px on every page at 320, 360, 768, 1280, 1440 and 1920 px (DS-16, DEC-195); **no-dead-strip**
  - no gap wider than 3rem between two horizontally adjacent blocks on the labs, `/` and `/labs`
  at 1280-1920 px (DS-17), the explanation wrapper standing for its blocks, so What you see and
  Theory are each measured against Try this and Caveats (spec Q-073); **share-at-panel-edge** - Share's left edge on the panel's at
  1200-1920 px (DEC-201); **explain-stacks-tight** - What you see over Theory and Try this over
  Caveats each stacked on its own at 1200-1920 px (DEC-196); **formula-fits** - every Theory and
  `/methodology` formula at most 380 px wide at 1200 px, no formula box scrolling - a cap kept
  well inside Theory's column, since spec Q-073 a half of the frame, about 570 px at 1200 px;
  and **l2-chevron-clear** - an off-scale dot's chevron 2 px from its dot and clear of it, in
  both LAB02 charts at 360 and 1440 px (DEC-205). Q-045's case (finding `Q045`): **axis-ends**
  (Q-027's `l2-axis-ends` widened) - without script at 360 and 1280 px, every numeric axis of
  LAB01-LAB07 labelled at both ends within 5 % of its expected end, the plot edge or on a
  discrete bar axis the outermost support value at its inset share (A4), at each lab's default
  and L-rule states, and no in-plot span taken for a tick label (DS-20). Q-047's case (finding `Q047`): **handoff-height** - the stage's chart box, legend
  excluded, as tall with script on (the canvas after its first paint) as without (the SVG
  wrapper), within 1 px (`HANDOFF_EPS`), on LAB01-LAB12 at their default state at 320, 360, 768
  and 1280 px; LAB03's `source-min-plot` again also compares the canvas Source plot's height with
  the SVG's (H6); and every run prints the measured L, W2 and W3 of LAB06's and LAB07's y titles
  (V2). Q-073's cases (finding `Q073`; DEC-597), on every lab at its default state, script on and
  off, at 1200 (x800), 1280, 1440 and 1920 px, within 1 px: **readouts-under-playback** - the
  readouts card's top at the playback bar's bottom plus its margin-top (the stage's bottom on a
  page without a bar), its edges the stage's, and it does not scroll; **playback-under-stage** -
  the bar's top at the stage's bottom plus its margin-top, with no growth exception;
  **panel-sliders-visible** - the panel at least 24rem tall with its second slider inside its
  visible height unscrolled, reporting (not gating) the preset row, the card's height and, at
  1200x800, the stage's top; **stage-width** - the stage as wide as the frame less 360 px and
  one gap; **no-playback-readouts** - on LAB11 and LAB12 no bar, and the card directly under the
  stage and as wide; **explain-halves** - What you see over Theory and Try this over Caveats on
  two equal halves of the frame; and **prose-measure** - every visible `p`, `li`, `blockquote` and
  `dd` in `.quant-lab-prose` at most 75ch plus 1 px wide (DS-17). It has no `.csproj`, so it is not in CI; it
  is registered in `Lumini.slnx` under `/test/Quant/ui-check/`. A spec that changes a lab page's
  layout, a y title or the formulas runs it on the branch and records the output in its
  *Results*; on Q-025's base `main` it fails the F01, F03, F06, F07, F08 and F21 cases, and on
  Q-027's base 182 of its then 500 cases (frame-edges, share-at-panel-edge, no-dead-strip,
  formula-fits, l2-axis-ends - now axis-ends), which is what it is for; Q-027's branch passed all 558. What it cannot see is checked by hand: **drawing** (the range track and thumb's
  contrast read from pixels, U+00A0 in summaries and canvas captions, the y titles on the canvas,
  LAB02's Error message and other sequences, LAB04's end labels, LAB05's families caption, share
  bar and power chevron) at 320, 360, 768 and 1280 px in both themes, script on and in the
  prerender, with no console error or CSP violation; **behaviour** (Try this with the stage off
  screen, in view and under reduced motion; a readout explanation by hover, focus, tap, pointer
  onto the tooltip and Escape, Escape still closing the sheet and popovers; the boundary cue on
  LAB03's n stopped by `reps=20000`, kept, announced once and cleared by the next free move;
  focus on the h1 after dismissing the last link notice); and **LAB06 and LAB07 unchanged** at
  320 and 768 px against the base (canvas pixels, stage heights, caption rows, no-script
  screenshots). Real screen readers, Firefox and Safari were not available for Q-025; the run
  says so.

#### Determinism

- **Determinism.** Readouts and histogram counts in each browser against the desktop .NET
  values for the same link (FINDINGS 4: counts equal, values within 1e-9 relative); for LAB02
  the readouts at a catalogue default, Binomial and Cauchy at n = 100 000, M = 5, Cauchy
  included; for LAB03 the readouts, the range counts and the histogram's bin edges and densities
  (read from the geometry handed to the canvas) at Exp defaults at n = 5, Binomial m 1, p 0.01 at
  n = 30, and Poisson lambda 50 at n = 500, R = 4 000.

#### Performance (ENG-60..62)

- **Performance** (ENG-60..62), with the committed script `test/Quant/perf/measure.mjs` (spec
  Q-009; the method Q-006 ran, itself a port of the spike's `perf/measure.mjs` on branch
  `spike/quant-lab-engine`). Its `README.md` says how to run it and lists every case: `npm ci` once
  (`playwright-core` 1.56.1, the only dependency, driving the system Chrome), then against the
  AppHost or, for numbers that go into a spec, against a Release publish of Quant.Bff
  (interpreted, Production) started with `--contentRoot <dir>`, after checking that
  `/css/app.css` answers 200 (a fresh worktree's first publish can leave it out). Its cases are
  the LAB01 drags (mu, Binomial p, Poisson lambda at n = 5 000 and 100 000, bins at 100 000,
  with release to settled), 64x playback, the scrubber, Step, the discrete changes (seed,
  distribution, preset, Try this and Reset at n = 5 000 and 100 000, each with the click's own
  task as well as the longest task) and the load at n = 100 000, and since spec Q-011 LAB02's
  `l2-` cases at n × M = 10 000 (the default), 100 000, 1 M and 5 M: every model drag (affine,
  Binomial p, Poisson λ, trials), n and `seqs` drags, seed, distribution, preset, Try this and
  Reset changes (with their hold frames and click to final draw), 64x playback under x = Linear
  and Log, the scrubber, Step, the load and a same-page `Reopen` above and at the level, and the
  N\* cases - a model drag or a `seqs`/n flick at 100 000 to 1 M, judged by **release to final
  draw** (a draw mark the init script sets by wrapping `clearRect`; last input to final draw is
  recorded for information), and since spec Q-012 `l2-speed-10k` - three playback speed changes
  through the bar's speed select, each to another speed, from a completed run at the default
  size, judged by the longest main-thread task of the worst change with the change's own task
  recorded, the reading of a discrete click. Since spec Q-014 LAB03's `l3-` cases mirror them at
  n × R = 4 000 (`default`: Exponential, n = 1) and 2 M (`2m`: n = 500, R = 4 000, the product
  limit): the Binomial p and the affine Exponential rate drags, n and `reps` drags over their
  ladders, 64x playback, seed, distribution and Show changes (click to final draw and longest
  task), `l3-speed-default`, Step at 2 M and a same-page `Reopen`, and `l3-memory-default`,
  `-2m`, `-retained` (n = 500, R = 4 000, then n = 100, R = 20 000 in the same island) and
  `-growth` (n 1 -> 500 at R = 4 000). **N\* for a replicate lab** (`l3-ns-*`) is the largest 1-2-5
  value of n × R at which every release reaches its final draw within 500 ms at x6 - the
  release of a Binomial p and of a Poisson lambda model drag from a completed run, and a flick of
  `reps` from 1 - bisected over {100 000, 200 000, 500 000, 1 M, 2 M} from 200 000 with at most
  three probes (`--l3-ns` adds other sizes); the lab's `WorkWarningLevel` is set to it. LAB02's fills run over many frames, so its cases wait until no
  animation frame callback has run for 500 ms x throttle, learnt from an init script that wraps
  `requestAnimationFrame`.

#### Performance: memory and the measurement method

**Memory** (ENG-65, the `l2-memory-*` cases, run at x1) is judged on
  the lab's working memory, the JS heap (CDP `Performance.getMetrics`) plus the .NET
  WebAssembly linear memory (the runtime's `HEAPU8` length; linear memory only grows, so it is
  the peak), at the default, at steady state at n = 100 000, M = 50 and on the growth path (n
  dragged from 1 to 100 000 at M = 50); the renderer process's private bytes and working set,
  which include Chrome's own memory, are recorded for information. `--samples` adds a split of
  script time by source (Blazor's JS, .NET, the stage module), `--longest` the longest task
  after each click, `--cases` and `--throttles` select. It has no `.csproj`, so it is not in
  CI; it is registered in `Lumini.slnx` under `/test/Quant/perf/`. Headless Chrome with the GPU on at a
  fixed viewport, CPU throttled through the Chrome DevTools Protocol at x1, x4 and x6 - x6 as
  the stand-in for the ENG-60 reference phone, x1 and x4 recorded for information - driving
  the page with scripted input (a drag is 120 mouse moves 16 ms apart after a 20-move
  warm-up); the work per update is read from a renderer trace (input, Blazor, frame, paint and
  GC; conservative), and the p95 is compared with the budget. A page with several stages (`/`,
  `/labs`) is measured as all its visible stages together per frame (spec Q-007), with the
  time from first byte to the first live frame recorded for information. A heavy change (a seed or
  distribution change) is measured by its longest main-thread task, a miss when it is longer
  than one x6 frame. Since spec Q-016 each click's window runs from the start of the click's own
  task (the top-level task holding its dispatch) to the start of the next click's own task, so the
  click's own task counts and the next click's never does; click 1 and the median of the later
  clicks are reported apart, because the first click is cold. Discrete-change tables before Q-016
  were read from the dispatch and omitted the click's own task. A threshold search (N\*) for a
  lab without a product limit releases an n flick at a fixed R: a `reps` flick from a short link
  leaves the progress where it was, so its final draw comes at once and measures no fill
  (spec Q-016).

#### Performance: the cases of LAB04 to LAB07 and how N\* is read

Since spec Q-017 LAB04's `l4-` cases cover the confidence drag at the default and
  at n 200, R 2 000, the n drag over its ladder, 64x playback, New seed and method clicks, Step at
  n 200, R 2 000, a same-page `Reopen`, the N\* n flicks (`l4-ns-n-*`, from n = 2 at R 2 000) and
  `l4-memory-default`/`-growth`. Since spec Q-020 LAB05's `l5-` cases cover the μ drag at the default and at
  n 200, R 10 000, the α drag (the recount path), the n drag over its ladder to the product stop,
  64x playback, New seed, Step at n 200, R 10 000, a same-page `Reopen`, the N\* n flicks
  (`l5-ns-n-*`, from n = 1 at R 10 000: 200 000 first, then 500 000 and 1 000 000 on a pass, or the
  one fallback probe at 100 000 on a fail, at most three probes) and `l5-memory-default`/`-growth`
  (a growth in two steps, through the `memory` kind's `steps`). Since spec Q-022 LAB06's `l6-`
  cases cover the p drag at the defaults and at K 10 000, M 500 and its release (the refill), the
  steps drag over its ladder at M 500, 64x playback at K 2 000, M 500, New seed (against the same
  session's `l5-seed-default`), Step at K 10 000, M 500, a same-page `Reopen`,
  `l6-memory-default`/`-growth` (a growth in four steps) and N\* by two cases per probe, both at
  t = K through `l6done(K, M)`, the worse of the two deciding: a `paths` flick 1 -> 500
  (`l6-ns-paths-*`) and a short p drag 0.5 -> 0.55 with its release at M 500 (`l6-ns-p-*`);
  500 000 first, then 1 000 000 and 2 000 000 on a pass, or the fallback probes 250 000, then
  100 000, on a fail, at most three probes. Since spec Q-024 LAB07's `l7-` cases, mostly at t = N
  through `l7done(N, R)` (`n=N&reps=R&t=N`; a LAB07 query without `t` opens at progress 0, so
  every case sets it), cover the estimator switch at the default (`l7-switch-estimator-default`,
  the morph frames; it fills nothing), the n drag at R 1 000 up to the product stop
  (`l7-drag-n-max`), 1x and 16x playback at the default (the 16x case with the items per hold
  frame and the hold frame's .NET share), the scrubber flicked back from 1 000 000 to about
  100 000 at R 1 (`l7-scrub-back-long`, the raster's checkpoint rebuild; the flick presses the
  thumb from the scrubber's end, `fromEnd`, because the playback bar's width follows its progress
  label), New seed at the default (against the same session's `l5-seed-default`), at
  `n=1000000&reps=5` (`l7-seed-long`) and at R 1 (`l7-seed-r1-*`, rule 2's R 1 hold reading and the
  `try-long-run` state's hold), a same-page `l7-reopen-default` (the default to the default with
  `s=7`), `l7-memory-default`/`-growth` (a growth in two steps, R lowered before n is raised) and N\*
  by a **`reps` flick** 1 -> 1 000 from `n=P/1000&reps=1&t=P/1000` (`l7-ns-reps-*`): in LAB07 an
  n flick fills nothing, while the flick at t = N fills every new replicate to the progress;
  200 000 first, then 500 000 and 1 000 000 on a pass, or the one fallback probe at 100 000 on a
  fail, at most three probes, read from the last input as below. For such a flick ENG-61 is read from the **last input** to the
  final draw: the flick releases at once and the delay before the release is dispatched is the
  page's own work, which the user waits through; the release reading (Q-011) applies only where
  the gap before the release is idle frame pacing. So N\* size flicks are read from the last
  input, model-drag releases from the release (LAB02's model releases, LAB06's `l6-ns-p-*`: the
  input's own preview frame is drag cost, gated by the drag cases). A same-page `Reopen` gate is
  read with the same session's `l5-reopen-default` as the control (spec Q-022, spec Q-024): a
  pass stands when the control is no faster than its own recorded reference, so a fast session
  does not flatter it (Q-024: LAB07 1 038.8 ms, the control 942.4 ms, slower than its reference),
  and a reading just over the gate is judged against the control's drift (Q-022: LAB06 1 143 ms,
  the control +5.2 %, within noise).

#### Performance: reading a change against its base, and the gate

A change that may add per-input cost without a performance
  aim of its own is read **against the same session's base** (spec Q-025, manual check 3: `--cases
  "^(drag-mu-5k|l2-scrub-10k)$"` at x6, three invocations per build interleaved, since the script
  has no repeat flag, the median of the three p95s per side; Q-025 accepted up to 1.10 x base). A run records the build (Debug or a Release publish, interpreted), the
  browser and the commit it ran from; a miss is named in the spec and opens a follow-up rather
  than blocking the merge (the open ones are in each lab file's *Current state* under
  [quant/labs/](quant/README.md#labs)). **A performance gate** in a spec (spec Q-012) runs an uninstrumented Release
  publish at x6 only, 3 repeats per case, and takes the median of the p95 (or, for a case read
  by its longest task, the median of the longest task). A gate set against an earlier baseline
  also measures the baseline commit in the same session, interleaved with the change, with the
  same repeats, and records the idle `requestAnimationFrame` interval of each run: headless
  Chrome's idle rAF is not stable between sessions, so a result is decided against an earlier
  table only when its idle rAF matches that table's, and otherwise against the same-session
  baseline.

### LeadGen browser checks (spec LG-019)

`test/LeadGen/ui-check/` is a local developer tool, not a test project and not a CI step: Node
and system Chrome through `playwright-core` (the one dependency, pinned in its lockfile), run
by hand. `README.md` there is the reference for commands, options, exit codes and the report;
`check.mjs` is the runner and its own two cases, `journeys.mjs` holds the browser journeys and
`fixtures.mjs` the synthetic answers. It checks what the .NET unit tests of
`Kmg.Lumini.LeadGen.Web.UnitTests` cannot see with a fake JS runtime - focus, the dialog's
Tab trap, live regions, ARIA relationships, layout - on the real built client. It is not an
accessibility certification and not an authorization test.

#### Mock boundary

- **Target.** A loopback origin (non-loopback is refused before a browser starts) that serves
  the built LeadGen Web client: the LeadGen BFF under the AppHost, or, where the AppHost cannot
  run, the Web project's own dev server (`dotnet run --project src/LeadGen/Kmg.Lumini.LeadGen.Web
  --no-launch-profile --urls http://127.0.0.1:<port>`), which serves the same client while
  every `/auth` and `/api` call is answered by a fixture. The runner starts nothing itself.
- **Fresh context, interception first.** Each check runs in a new browser context, service
  workers blocked, with one `context.route` and a WebSocket route installed before the first
  navigation. Only `GET`/`HEAD` of the origin's static assets and SPA documents reach the
  target, without credentials and without following a redirect.
- **Fixtures.** Every `/auth` and `/api` request is answered by an exact method-and-path
  fixture in the shapes of the merged SDK (`Result<T>`, `PaginatedList<T>`, camelCase, enums as
  camelCase strings), or aborted and recorded as a missing fixture; nothing under `/auth` or
  `/api` is ever forwarded. The client's `/appsettings.json` (the public notice addresses,
  without which it offers no run) is a fixture too. Two synthetic organizations and three
  personas (writer, Search read-only, Lead-only) carry synthetic Searches and Leads. A
  capability or allowance answered here is test data, never evidence that a deployment may
  enable anything.
- **Counting.** A request is counted when it arrives at the boundary, answered or not, so a
  write that was dispatched while its answer was held is counted. Delays are gated answers;
  network loss is an aborted request.
- **Violations.** Any request outside the rules (another origin, a write to a static path, an
  unknown route, a WebSocket) is blocked, recorded and fails the check unless the check
  provoked it. Unhandled client exceptions are collected and asserted absent by the journeys.

#### Cases and results

- **Manifest.** The eleven cases of the spec's Acceptance: keyboard journeys, read-only and
  Lead-only contexts, dialog focus (open, Tab, Escape, Cancel, busy Confirm), dynamic states,
  filtered selection, layout across viewports (360x740, 768x1024, 1280x800 and a 320 px
  width), zoom, context change with delayed replies, and the two runner self-checks. A full
  run (no `--case`) requires every case; `--case` is an explicit partial subset and never
  satisfies acceptance. Exit `0` only when every selected case passed.
- **Zoom.** Actual browser zoom is proved, never assumed: a profile whose default page zoom is
  200 percent, with `devicePixelRatio` doubled and the CSS viewport halved against an
  unzoomed baseline, no pinch scale and no CSS transform. Device-scale emulation or a
  narrower viewport is no proof. A run that cannot prove it reports the case Not run, and
  the exit stays nonzero until a validated `--manual-report` (matching commit, environment and
  browser, 200 percent, a recorded CSS viewport) stands in for it as a manual result.
- **Evidence.** `out/report.json` (ignored by git) holds `caseId`, `viewport`, `outcome`,
  `message`, `screenshotPath` and `source` per result, with the commit, environment and scope;
  failures keep a screenshot. Messages are sanitized: no token, password, header or query
  string; no trace, HAR, video, storage dump or response body.
- **A finding is a product defect, not a loosened check.** A case that fails on the client
  names the failing assertion and is reported against the spec that owns the page; the check
  is not weakened to pass.

#### Manual checks

What a DOM assertion cannot show stays a manual pass, recorded in the checklist of the runner's
`README.md` with the real environment and Pass, Fail or Not run - never an inferred Pass:
practical announcement order with a screen reader, focus visibility on the real display and
narrow-screen readability by eye. An unticked item is not done.

### LeadGen pilot verification (spec LG-020)

`test/LeadGen/pilot/` is the evidence matrix and verdict runbook for a LeadGen pilot. It is a
manual fixture, not a test project and not a CI step; its `README.md` is the runbook. Nothing in
it is a result: an outcome exists only in a report an operator writes after a run, and a full run
had not been executed when the spec merged (no container runtime on the machine that built it).

#### Fixture

- `start.ps1 -RunId <guid> -Scenario baseline|synthetic-enabled` publishes the real Platform and
  LeadGen BFFs into the ignored `runs/<RunId>/`, removes inherited application settings
  (`ConnectionStrings__*`, `Services__*`, `CallerToken__*`, `Places__*`, `PlatformAdministrator__*`
  and the other sections `PilotRun` lists) and starts the test AppHost
  `Kmg.Lumini.LeadGen.Pilot.AppHost`. Every process runs in the `PilotVerification` environment.
- The AppHost composes the real Access service, both published BFFs and
  `Kmg.Lumini.LeadGenSearch.PilotHost` under the production resource name `leadgensearchapi`,
  with fresh PostgreSQL, RabbitMQ and Valkey containers per run (no volume, no dev database),
  generated credentials and caller signing key, and loopback URLs only. Customer, Notifications,
  Quant and Mailpit are not composed.
- The pilot host runs LeadGenSearch's production entry assembly under `WebApplicationFactory`
  and replaces only the two external source ports (`IBusinessSource`,
  `IWebsiteSocialDiscovery`) with scripted ones; unknown scripts fail. A fixture success is
  never evidence of a real adapter, robots, parser, DNS or TLS behaviour.
- The users, roles and organizations are created through ordinary Platform routes, never SQL;
  `fixtures/README.md` lists them. The manifest and `fixture.json` hold no credentials; the
  generated passwords are in the run's `credentials.json`, which cleanup deletes.
- `cleanup.ps1 -RunId <guid>` (also run by `start.ps1` when the AppHost exits) removes only
  containers whose name, run label and recorded id match, and only paths inside the run
  directory; anything else is reported, and incomplete cleanup exits nonzero.

#### Cases and reports

`cases.json` defines the 13 `Pilot_*` cases (`id`, `spec`, `rules`, `tier` of `unit`, `browser`,
`database` or `deployment`, `prerequisites`, `setup`, `action`, `expected`, `cleanup`);
`report-template.json` is the report shape (`commit`, `environment`, `capturedAt`, `operator`,
`cases`, `cleanupOutstanding`), never committed filled in and never holding credentials. The
deployment cases are evidence from the intended pilot environment, not from the fixture; the
deployment and persistence documents cite such evidence only once it has been collected.

#### Retention check suite (spec LG-036)

`pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite retention` is an opt-in,
automated regression over one `synthetic-enabled` fixture run. start.ps1 publishes the
executable `Kmg.Lumini.LeadGen.Pilot.Checks` with the BFFs; the AppHost starts it once both
BFFs are healthy, with the BFF URLs and the private connection to the run's database in its
process environment only, and the run is started and disposed once per invocation. An unknown
suite exits nonzero before anything starts.

- **Coverage.** A positive control that the live Search answer and the synthetic social
  discovery answer carry the per-run sentinels; a scan of every textual, JSON, XML, array and
  binary column of every table in the `leadgensearch` schema, listed from the catalog with
  quoted identifiers in one read-only transaction, for any sentinel, together with assertions
  that the expected Search, result, business identity and Lead rows and the note exist; and the
  Search and Lead reopened through the LeadGen BFF holding their references and triage and no
  sentinel. RabbitMQ messages are not inspected. The handover is refused unless it names this
  run's own loopback fixture.
- **Outcome.** A missing fixture, a setup failure, any case that is not Pass and outstanding
  cleanup exit nonzero. `runs/<RunId>/report.json` (schema version 1) holds commit,
  environment, suite, case outcomes, evidence of named booleans and counts only, and
  `cleanupOutstanding`; never a sentinel, password, token, connection string, row or body.
- **Projects.** `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests` is an ordinary unit-test project
  for the runner's pure suite selection and report decisions, and runs with the LeadGen zone.
  `Kmg.Lumini.LeadGen.Pilot.Checks` is an executable with real I/O, not a test project; no
  pipeline runs it.
- **Limitation.** The suite has not yet been executed end to end (the implementing machine had
  no container runtime or `pwsh`), so no Pass has been observed. A report is regression
  evidence of its commit on a local fixture only: it is not deployment evidence, and no report
  is a pilot authorization.

#### Authorization check suite (spec LG-037)

`pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite authorization` runs the same
runner, lifecycle, handover and safe report as the retention suite, over one `synthetic-enabled`
fixture run, and checks the LeadGen BFF's composed boundary - `UseBffSession`, the auth routes,
YARP and `MapApiFallback` - in front of LeadGenSearch and Access with real sessions and grants.

- **Fixture.** The runner builds its own topology through the Platform BFF's administration
  routes as the run's administrator - parent, active child, the child's grandchild and a sibling -
  and seeds one Search and one Lead in each through the LeadGen BFF's write routes, with a writer
  per organization; it checks the seeds are stored before any case. No role, session or
  permission is written into SQL, no caller is replaced and no token is manufactured.
- **Coverage.** The six `Authorization_*` cases of `test/LeadGen/pilot/README.md`: list pages
  exclude the parent, a reachable grandchild and the sibling; a sibling's entity by id is a
  failed 403 Result with no data; missing, malformed, wrong-application and signed-out bearers
  get no session and a failed 401 Result; read-only and no-access writes are failed 403 Results
  that leave the Search, result, identity and Lead rows, the reserved searches, the source
  requests and the watched Lead row unchanged; wrong methods and paths below registered `/api`
  routes answer 404 and never the SPA. Each case inspects both the HTTP status and the Result
  envelope, and each signs in its own users.
- **Outcome.** As the retention suite's: a setup failure, an unavailable service, an unexpected
  envelope or outstanding cleanup fails the run; none is a skipped case.
- **Projects.** The pure judgement of a BFF answer (`BffAnswer`) and the suite selection are unit
  tested in `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests`; the scenarios are I/O in the runner.
- **Limitation.** Not yet executed end to end (the implementing machine had no container runtime
  or `pwsh`), so no Pass has been observed. The checks run on loopback and establish nothing about
  a real ingress, TLS or internet exposure, and no report is deployment evidence or a pilot
  authorization.

#### Quota check suite (spec LG-038)

`pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite quota` runs the same runner,
handover and safe report against the real PostgreSQL quota and the real `RunSearch` handler of
LeadGenSearch behind the real LeadGen BFF, in `synthetic-enabled` fixtures. Only the external
source port is scripted, as the pilot verification permits.

- **Coverage.** The five `Quota_*` cases of `test/LeadGen/pilot/README.md`: eight concurrent,
  separately signed-in Searches of one organization behind one barrier admit exactly three under a
  daily allowance of 3; eight across two organizations admit exactly three under a source monthly
  allowance of 3; a source failure after the reservations keeps them, and allowance reads reserve
  nothing; and the day and month keys a Search is stored under at three fixed instants. Every
  refusal is HTTP 200 with a failed Result of status 409 and no data; a timeout (30 seconds per
  request, 120 per phase), a source error or a commit failure fails the case.
- **Observer.** The pilot host's test-only `PilotCallObserver`, fed by the scripted source, writes
  `observer.json` into the run directory atomically, with the run, the phase and per test call
  (carried in the synthetic query) its source calls, cancellation and settled flag. The runner
  accepts it only for its own run and phase with every expected call present once and settled;
  missing data fails the case. No HTTP route serves it, and reports carry counts only.
- **Database reads.** The runner reads the quota tables and Searches of the run's own fixture in
  read-only transactions; it never resets or truncates a counter.
- **Projects.** Observer acceptance, suite and phase selection, the report and the boundary
  phases' expected keys are unit tested in `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests`; the
  scenarios are I/O in the runner.
- **Limitation.** Not yet executed end to end (the implementing machine had no container runtime
  or `pwsh`), so no Pass has been observed. A report is regression evidence of its commit on a
  local fixture, not deployment evidence or a pilot authorization.

#### Quota suite: phases and child runs

The quota suite is multi-phase: `quota-daily`, `quota-monthly`, `quota-boundary-1`,
`quota-boundary-2` and `quota-boundary-3`, in that order. The fixture is started and disposed once
per phase; a single-phase suite (`retention`, `authorization`, `cleanup`) once per invocation, on the path it
always had.

- **Child runs.** start.ps1 builds and publishes once into `runs/<RunId>/`, records one child RunId
  per phase in the parent manifest (`phases: [{name, runId}]`) before the child's directory or
  containers exist, and runs one complete fixture run per phase under its child RunId, with a copy
  of the published output. A child manifest adds `parentRunId` and `phase`; its containers, files
  and `cleanup.ps1 -RunId <child>` are a single run's. `cleanup.ps1 -RunId <parent>` cleans every
  recorded child. The first phase whose AppHost exits nonzero or whose cleanup is outstanding
  stops the sequence; later phases are Not run.
- **The phase travels by environment.** start.ps1 sets `LuminiPilot__Phase`; the AppHost checks
  it against the suite and passes `PilotChecks__Phase` to the runner, which runs that phase's
  cases only and writes `phase` into `checks.json`, and `PilotHost__Phase`, `PilotHost__RunId`
  and `PilotHost__ObserverFile` to the pilot host. The pilot host alone maps a phase to
  `Search__DailySearchesPerOrganization`, `Search__MonthlySourceRequests` and an optional fixed
  instant, replacing inherited values, and refuses to start unless the service resolved them.
- **Phases.** `quota-daily`: daily 3, monthly 900, real clock (the concurrent daily admissions on
  organization `a`, then the failed source and allowance reads on `b`, as deltas).
  `quota-monthly`: daily 50, monthly 3, real clock (the shared monthly ceiling across `a` and
  `b`). `quota-boundary-1..3`: daily 50, monthly 900, a fixed instant each, the boundary case only.
- **Report merge.** The parent's `report.json` (schema version 1) lists the suite's cases in suite
  order: a case is Pass only when every phase declaring it passed, Fail when it failed in any, and
  Not run otherwise - so a case that passed inside a phase that did not pass is shown Not run,
  never Pass, and the overall outcome is Fail. Each phase's own report - RunId, outcome, reason,
  cases with their evidence and cleanup - is kept under `phases`. A phase whose `checks.json`
  lists other cases than it declares fails.

#### Quota suite: the fixed clock

The boundary phases prove the period keys, not counter rollover within one database: each is a
fresh fixture at one fixed instant, so the three keys come from three databases.

| Phase | Fixed instant | Expected day | Expected month |
| --- | --- | --- | --- |
| `quota-boundary-1` | 2026-01-31T23:59:59Z | 2026-01-31 | 2026-01-01 |
| `quota-boundary-2` | 2026-02-01T00:00:00Z (Los Angeles 2026-01-31 16:00) | 2026-02-01 | 2026-01-01 |
| `quota-boundary-3` | 2026-02-01T08:00:00Z (Los Angeles 2026-02-01 00:00) | 2026-02-01 | 2026-02-01 |

- **The clock.** In a boundary phase only, the pilot host replaces the service's `TimeProvider`
  with `FixedUtcClock`, which overrides `GetUtcNow()` only: timers stay real, so the Search
  deadline still fires. The bearer scheme keeps the real clock
  (`PostConfigureAll<JwtBearerOptions>`, `TimeProvider = TimeProvider.System`), because the BFF
  mints service tokens now. The pilot host's composition check refuses to start unless both hold,
  and refuses a fixed clock in any other run. Access, the BFFs and the runner keep real clocks.
- **The gate.** Each boundary phase first makes an authenticated allowance read through the BFF;
  anything but a successful Result fails the phase's setup and its case.
- **The check.** One valid Search of organization `a`: completed, one source call, one stored
  completed Search, and exactly one daily row and one source month row, whose keys equal the
  expected literals. Three instants are the minimum: two cannot tell a Los Angeles month from a
  UTC month. The runner holds the expected keys as literals and never computes them with
  `SourceMonth.Of`.
- **Accepted reach.** The fixed clock also stamps messaging timestamps, retention deletes (a past
  instant deletes nothing), Lead stamps, social admission windows and deleted-organization
  cleanup in that service; a boundary phase runs the boundary case alone, so none of them is
  observed. The clock is never changed during a request.

#### Organization cleanup check suite (spec LG-039)

`pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite cleanup` runs the same runner,
lifecycle, handover and safe report as the retention suite, as a single-phase suite over one
`synthetic-enabled` fixture run. It checks what unit tests of `RemoveSearchesOfDeletedOrganization`
cannot: that an organization deleted in Platform loses its LeadGen content through the real Access
publication, RabbitMQ, the LeadGenSearch inbox and repository commits, against the real foreign keys.

- **Fixture.** Through the Platform BFF's administration routes the runner builds parent `p` and its
  children `a` and `b`, with one writer who is a LeadGen member of `p`, so `a` has no member or role
  and Access accepts its deletion. The writer seeds a Search, a Lead from its first result and a
  note in `a` and in `b` through the LeadGen BFF; both Leads reference one business identity.
- **Coverage.** The six `Cleanup_*` cases of `test/LeadGen/pilot/README.md`: once the runner has
  checked that `a` is its own, `DELETE /api/organizations/{a}` through the Platform BFF removes `a`'s
  Lead and Search (the restricting Lead foreign key makes that order observable) and their result
  rows within 30 seconds, polled every 100 ms; `b`'s rows are stored exactly as before (a digest of
  its exact ids), the shared identity stays and `b` still reads through the LeadGen BFF; `a`'s daily
  usage rows stay unchanged in a table without content columns; the outcome holds after the pilot
  host restarts; and the timeout path, run as a negative control over `b`'s rows, fails with
  remaining-row counts only. No consumer is called directly and no message is inserted.
- **Restart channel.** The runner asks the run's AppHost to restart the pilot host by a request
  file in the run directory's `control` folder (`schemaVersion` 1, `runId`, `requestId`,
  `operation` `restartPilotHost`), written atomically. Only the cleanup run's AppHost watches that
  folder; it accepts only its own run's requests, each id once and one at a time, restarts the
  resource it recorded through the orchestrator's `resource-restart` command, waits for it to be
  healthy and answers `Ready` or `Failed` in an atomic reply file. No caller names a resource,
  path or process. `control` is a removable path of the manifest.
- **Database reads.** Read-only transactions on the run's own fixture, by exact ids; no
  empty-table assertion, and the fingerprints are compared, never reported.
- **Projects.** The suite selection is unit tested in `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests`;
  the scenarios and the channel are I/O in the runner and the pilot AppHost.
- **Limitation.** Not yet executed end to end (the implementing machine had no container runtime
  or `pwsh`), so no Pass has been observed. The restart shows the completed cleanup is durable, not
  redelivery or exactly-once transport. Other consumers of the deletion (Customer, Notifications)
  are not in the fixture. A report is local regression evidence, not deployment evidence.

#### Search budget check suite (spec LG-040)

`pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite budgets` runs the same runner,
lifecycle, child runs and safe report as the quota suite, against the real `RunSearch` handler behind
the real LeadGen BFF, in three `synthetic-enabled` phases, each a fresh fixture: `budgets-caps`,
`budgets-deadline` and `budgets-workload`. Only the external source port is scripted.

- **Phases.** The pilot host pins `Search__MaxResults` 60, `Search__MaxSourceRequests` 3 and
  `Search__Timeout` per phase (two minutes; one second in `budgets-deadline`), with allowances of
  the phase's demand (4/12, 1/1, 14/42 daily/monthly; budgets-caps keeps monthly above its highest
  possible 9 source requests), and refuses to start unless the service
  resolved them. The caps scenarios share one fixture because each is correlated by its own call id.
- **Coverage.** The five `Budgets_*` cases of `test/LeadGen/pilot/README.md`: four offered pages of
  unique businesses stop at sixty results and three requests; duplicate-only pages with fresh tokens
  complete at the request cap; a failure after one page stops partial, source unavailable; a delayed
  source stops at the one-second deadline; a caller that drops its request while the source call is in
  flight leaves it settled with cancellation acknowledged within a five-second observation bound, and
  no source call follows after a further window, with no persisted Search required; ten sequential and
  four concurrent searches each stay within the bounds; and each phase shows its source calls are all
  its own, scripted and reserved.
- **Correlation.** Each search's synthetic query carries a call id: the answer, the observer's
  per-call count (spec LG-038, extended with the host's peak working set, a diagnostic) and the Search
  stored with that id in its query (status, reason, requests, result rows, distinct place ids) must
  agree. An unaccepted or unsettled observer summary fails the case, never proves a stop.
- **Timeouts and diagnostics.** Named defaults with no override: 30 s a request, the 5 s observation
  bound, 3 min a phase, refused when nonpositive, out of order or over ten minutes for the suite.
  Elapsed times, the configured deadline and the peak working set are reported, never gated, exclude
  warm-up, and are not Google latency or load capacity.
- **Projects.** The suite and phase selection lives in the runner's `CheckSuites`, unit tested with the
  others in `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests`; the scenarios are I/O in the runner.
- **Limitation.** Not yet executed end to end (the implementing machine had no container runtime or
  `pwsh`), so no Pass has been observed. Provider HTTP parser byte budgets remain LG-021/022's adapter
  tests; a replaced source port does not prove them. A report is local regression evidence of its
  commit, not deployment evidence.

## Consequences

- **Domain and handler regressions are caught before merge**, in seconds, without
  a running system or database.
- **One uniform shape across services** — same layout, same toolchain, same rule —
  so a developer (or AI agent) moving between services finds tests where expected.
- **No license cost or supply-chain trust concern** in the test toolchain.
- **A known, documented gap**: composition/wiring (DI, endpoint registration,
  handler resolution, SDK contracts, EF persistence) is *not* covered by this
  tier. It is explicitly deferred to the integration tier rather than pretended
  away. Until then, that class of bug can still reach a running environment.
- **Coverage is informational, not enforced** — the guarantee is "all tests green
  + reviewer confirms coverage," not a percentage.
- **The merge gate cost stays bounded** — a PR runs only the touched zone's unit and
  integration tests, plus a shared group's tests when the PR changes that group (the full set
  when it changes an `alwaysFull` file), consistent with the path-scoped design.

## Alternatives considered

- **Strictly unit tests, no integration plan.** Rejected: leaves the
  runtime-resolution gap undocumented and unowned.
- **Unit + integration both mandatory immediately.** Rejected for now: slows
  initial adoption; the integration tier needs Testcontainers infra and is better
  introduced deliberately once unit testing is established.
- **Hard coverage-percentage gate.** Rejected initially: brittle and game-able on a
  young suite; reconsidered per-layer once the suite matures.
- **FluentAssertions / Moq.** Rejected on license cost (FluentAssertions v8) and
  trust (Moq SponsorLink) respectively.
- **One test project per service, or per layer across services.** Rejected: blurs
  the `src` mirror and the service boundary that path-scoped CI gating relies on.
