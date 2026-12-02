# LG-014 - LeadGen social profile discovery backend

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch
- **Depends on:** LG-011; implemented LG-005
- **Follow-up:** LG-015 supplies browser integration; it is not a prerequisite.
- **Architecture docs:** docs/Architecture/02-Service-Architecture.md, docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/04-Api-Endpoints.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: a new SDK/API operation adds scoped authorization, external HTTP access and
deployment configuration across service layers, even though it stores no new data.

## Problem

FR-ENRICH-01..04 require public social-link discovery independent of saving a Lead.
`IBusinessSource` currently exposes `SearchAsync` only; there is no website-discovery
port, Place Details method, worker or stored website. `FoundBusinessDto.WebsiteUrl`
exists only in the live response. Stored `SearchResultReadModel` proves a source/place
identity by Search/rank, not a website's ownership. LG-008 intentionally saves no social
data. A new endpoint must not accidentally become an authenticated arbitrary web proxy
or represent an observed link as a verified business profile.

## Outcome

1. **R1 - Explicit bounded operation.** Discover candidates for one readable stored
   Search/result on explicit POST. No automatic discovery after search/save, batch,
   background job, polling, recursion, social-platform fetch, login or paid service.
   Inspect only the submitted website origin's robots policy and homepage; no other
   pages/resources. This is link discovery, not ownership verification (LG-DEC-19).
2. **R2 - Permission and proof.** Require Search Write over the caller's active
   organization, then explicitly authorize `GetSearchByIdQuery` before loading source
   proof. The stored Search must belong to that active organization; resolve Rank from
   its stored results and derive Source/SourcePlaceId there, never from body business
   fields. Refuse missing membership, unknown/out-of-reach Search, foreign organization
   or missing authorized rank before outbound work/admission. Lead permission is neither
   required nor granted. Proof establishes identity access, not that WebsiteUrl appeared
   in the provider response or belongs to that business. Return `WebsiteAssociationVerified=false`.
3. **R3 - Source gates.** Extend LG-011's effective capabilities with
   `CanDiscoverSocialProfiles=false` by default. It is true only when GooglePlacesEnabled,
   `SocialDiscovery:Enabled` and a nonempty valid AllowedOrigins are configured. Recheck
   server policy for every POST; stale browser flags confer nothing. Operators add exact
   canonical HTTPS origins only after recording permitted automated access and permitted
   use of the originating provider's website data. No wildcards or implied subdomains;
   empty allowlist disables fetching. Robots permission alone is insufficient. A disabled
   feature or unlisted origin returns NotChecked with its distinct reason, without fetch.
4. **R4 - Input and origin.** Accept optional WebsiteUrl of at most 2,048 characters,
   trimmed. Missing/blank yields NotChecked/MissingWebsite; malformed/non-HTTPS/credentials/
   non-default-port/IP-literal URLs are 400 before network. Canonicalize DNS host via IDN,
   lowercase and remove a final dot before exact-origin comparison; reject ambiguous or
   invalid host syntax and non-443 ports. Discard submitted path/query/fragment and fetch
   canonical root `/` only; return the actual inspected homepage. The submitted URL is
   untrusted, even with valid stored proof. Do not recover it by re-running a search or
   silently adding provider Details calls.
5. **R5 - Network boundary.** Use a dedicated anonymous client with normal TLS validation,
   redirects/cookies/proxies/automatic decompression/retries disabled. Never send browser
   session, caller token, Places key, Authorization, client certificates or referrer.
   Identify as `LuminiLeadGen/1.0`. Resolve DNS at connection time, reject any address
   that is non-global, loopback, private, link-local, multicast, reserved or in configured
   deployment internal ranges, including IPv4-mapped IPv6. Fail the resolution if any
   candidate address is disallowed. Connect only to an address validated by that resolution
   through `SocketsHttpHandler.ConnectCallback`, preserving original-host TLS/SNI; never
   validate one DNS answer then let the HTTP stack independently resolve another.
   Apply the same checks to both requests; 3xx is a failure, not a followed redirect.
6. **R6 - Permission policy and budgets.** One injected-clock 10-second deadline covers
   admission, resolution, robots and HTML; client cancellation propagates without a
   fabricated success. At most two sequential HTTP requests, no retries or redirects.
   Fetch `/robots.txt` first (64 KiB maximum consumed bytes), then `/` as text/html
   (512 KiB maximum). Bound total response headers to 16 KiB per response and read streams
   only up to the limit plus one byte; do not trust Content-Length alone. Accept only
   uncompressed UTF-8/ASCII (optional UTF-8 BOM); unsupported charset/content encoding,
   media type, timeout, TLS/DNS failure, 3xx/non-2xx HTML or limit overflow cannot yield
   NotFound. Do not fetch a homepage after a robots refusal or uncertain policy.
7. **R7 - Conservative robots handling.** An explicit robots 404/410 means no robots
   restrictions, not permission to fetch independently of R3. A 401/403 denies; other
   non-2xx/3xx/transport/oversize outcomes fail. For a 2xx file, use a deliberately
   conservative subset: blank lines, comments, User-agent groups, Allow and Disallow;
   choose the case-insensitive `LuminiLeadGen` group, otherwise `*`. Empty Disallow permits;
   any nonempty Disallow in the selected group denies this slice, regardless of Allow
   exceptions. An unsupported directive, malformed group or ambiguous duplicate matching
   group refuses with UnsupportedRobots. No matching group imposes no restriction.
   Report RobotsDenied/UnsupportedRobots as NotChecked, never absence of social profiles.
8. **R8 - Candidate extraction.** Parse a complete accepted homepage with a bounded,
   forward-only tokenizer of quoted anchor `href` values. Skip comments and script,
   style, textarea, title and other raw-text elements; never execute content, load
   resources or apply `<base>`. Decode entities once and resolve root-relative or
   protocol-relative href against the inspected origin. Malformed/unsupported anchor
   syntax, ambiguous encoding or unterminated skipped markup yields ParseFailed;
   conservative failure is preferable to a false checked absence. No regex-only
   whole-document HTML parsing or new runtime parser dependency in this slice.
9. **R9 - Platforms and meaning.** Initially support Instagram, Facebook, LinkedIn and
   YouTube. Accept only HTTP(S) candidates on exact approved hosts/path shapes in Contracts;
   normalize to HTTPS, drop fragments/tracking queries, deduplicate canonical URLs and
   sort ordinally. Return the first eight distinct canonical URLs in ordinal order per
   platform; further unique candidates
   set that platform's Truncated flag. Every candidate is Unverified, with website-link
   provenance and the actual inspected homepage/time. A platform is Found if candidates
   were observed, NotFound only after a complete successful homepage inspection with none,
   and Failed after fetch/parse failure; do not retain partial parse candidates on failure.
   NotFound means no supported link on that homepage, never no profile anywhere. Missing,
   disabled or disallowed inputs leave all platforms NotChecked. Pending is client-only.
10. **R10 - Admission.** Proposed per-instance limits: one in-flight operation and five
    admitted starts per fixed UTC minute per organization, four in flight globally, no
    queue. Key by resolved active organization, not user/body URL. Atomically admit all
    required slots or none; release in-flight slots on every exit, but do not refund an
    admitted start. Cap limiter state at 1,024 organization keys, evict only idle expired
    windows, and refuse new keys when full. Refuse with 409 and a retry-later message
    before network; do not retry automatically. These are process-local resource bounds,
    not global deployment quotas; replicas multiply them. No change to search/Places
    financial counters, and no new billable provider request.
11. **R11 - Isolation.** Keep request HTML, URLs and results only for this request and
    the matching live browser view. No DB, Redis, outbox, job, response cache, browser
    storage, analytics or payload logs. API and later BFF responses use `Cache-Control:
    no-store`; transport diagnostics must redact request/body/host URLs and log only
    outcome codes/durations/counts. Cancelling/failing discovery never updates Search,
    BusinessIdentity, Lead, note or saved triage. Organization deletion needs no new
    cleanup. A repeated explicit POST is a fresh bounded inspection, never cache reuse.

## Out of scope

- Social-profile/website ownership verification, storage, enrichment history and Lead writes.
- Crawling beyond robots/homepage, redirects, social API access, queued/bulk work or paid services.
- Generic crawler/parser frameworks, new runtime dependencies or global deployment quotas.

## Contracts

All types below are proposed, not existing. Add `SocialDiscovery/` under
`LeadGenSearch.Sdk` with `DiscoverSocialProfilesCommand : ICommand<SocialDiscoveryDto>,
IOrganizationScopedRequest`. Its explicit TargetOrganizationId is null (active only);
attribute `[RequiresPermission(EntityType.Search, AccessType.Write)]`. Fields:
`Guid Id` (Search), `int Rank`, `string? WebsiteUrl`. Reject empty ID/non-positive Rank.
Secondary `IRequestAuthorizer.AuthorizeAsync(new GetSearchByIdQuery { Id = ... })`
supplies the ordinary by-ID Read gate; do not invent multi-attribute conjunctions.

Extend `ISearchApi` with `DiscoverSocialProfilesAsync(Guid id, int rank,
DiscoverSocialProfilesCommand command, CancellationToken)` returning
`Result<SocialDiscoveryDto>`. POST `/api/searches/{id}/results/{rank}/social-discovery`,
mapped with GUID/int route constraints by existing mediated endpoint/binder patterns.
Route Id/Rank overwrite body values as the existing binder does; no OrganizationId or
SourcePlaceId is accepted. Add the route constant and mediated POST to `SearchEndpoints`
and `Api/Endpoints/Searches.cs`. API request body limit is 8 KiB, not an uploaded HTML proxy.
Reject every nonempty query string on this exact POST before invoking HttpDataBinder;
it otherwise lets query WebsiteUrl override JSON. Add proposed API-local
`SocialDiscoveryRequestGuard` as an endpoint filter inside the existing ResponseDecorator,
throwing a fixed-message ArgumentException (400 envelope) before binding/admission/fetch.
WebsiteUrl is JSON-only; Id/Rank remain route-authoritative. Do not modify shared binder
semantics or accept a query-string URL on any alias of this operation.

Response fields: `Guid SearchId`, `int Rank`, derived `string Source`, derived
`string SourcePlaceId`, `string? InspectedHomepage`, `DateTimeOffset? CheckedAt`,
`bool WebsiteAssociationVerified` (always false), `SocialDiscoveryOutcome Outcome`,
`SocialDiscoveryReason Reason`, `IReadOnlyList<SocialPlatformCheckDto> Platforms`.
Every business response contains all four platforms in the order below. No input raw
URL echo beyond the canonical inspected homepage, and no website body/provider details.

- `SocialPlatform`: Instagram=0, Facebook=1, LinkedIn=2, YouTube=3.
- `SocialCheckStatus`: NotChecked=0, Pending=1, Found=2, NotFound=3, Failed=4;
  the synchronous backend never emits Pending.
- `SocialDiscoveryOutcome`: Completed=0, NotChecked=1, Failed=2.
- `SocialDiscoveryReason`: None=0, MissingWebsite=1, FeatureDisabled=2,
  OriginNotAllowed=3, RobotsDenied=4, UnsupportedRobots=5, FetchFailed=6,
  Timeout=7, SizeLimit=8, UnsupportedContent=9, ParseFailed=10, RedirectRefused=11.
- `SocialPlatformCheckDto`: Platform, Status, `IReadOnlyList<SocialLinkCandidateDto>`
  Candidates, bool Truncated. Non-Found checks have no candidates.
- `SocialLinkCandidateDto`: string Url, `SocialLinkConfidence Confidence`;
  the only current confidence is Unverified=0. Source is website-link observation,
  never a verified social-provider response. CheckedAt is set only after completed
  HTML inspection; failed/NotChecked responses have null CheckedAt and no candidates.

Canonical candidate rules (case-insensitive host; preserve case-sensitive path):

| Platform | Accepted hosts | Accepted profile path |
| --- | --- | --- |
| Instagram | instagram.com, www.instagram.com | one username segment, excluding accounts, about, developer, explore, p, reel, reels, stories, direct, share, sharing, oauth |
| Facebook | facebook.com, www.facebook.com, m.facebook.com | one vanity segment excluding reserved action routes, or profile.php with only a numeric id query; reject sharer, share, dialog, login, plugins, l.php, groups, events, watch, reel, story.php |
| LinkedIn | linkedin.com, www.linkedin.com | /company/{slug}; exclude personal /in profiles |
| YouTube | youtube.com, www.youtube.com | /@{handle}, /channel/{id}, /c/{slug}, /user/{name}; exclude watch/share/redirect/login routes |

Require nonempty segments, no escaped separators/control characters or userinfo; strip
one trailing slash, map approved host aliases to the platform's non-www canonical host.
For Facebook profile.php retain only numeric id; drop query parameters for other
accepted paths. Reject redirector/shortener hosts, subdomain suffix lookalikes and
non-profile paths. Unsupported links are ignored, not evidence of platform absence
beyond the supported-homepage scope. A platform candidate cap limits output, not whether
the rest of the bounded document is validated before reporting success.

Proposed Application types under `SocialDiscovery/`: `DiscoverSocialProfiles` handler,
`IWebsiteSocialDiscovery`, `ISocialDiscoveryAdmission`, `SocialDiscoveryOptions` and
validated input/result models. Infrastructure implements `WebsiteSocialDiscovery`,
`SafeWebsiteHttpClient`, `PublicAddressPolicy`, `HomepageLinkTokenizer`,
`SocialProfileLinks`, `ConservativeRobotsPolicy` and `SocialDiscoveryAdmission`.
Wire through existing ConfigureApplication/ConfigureInfrastructure. Keep network parsing
behind the application port; no Infrastructure reference from Application/Domain.

Options section `SocialDiscovery`: Enabled=false, AllowedOrigins=[], and the bounded
budgets above as defaults; reject invalid non-positive/oversized configured bounds at
startup rather than silently disabling network checks. Internal CIDR exclusions supplement,
never replace, mandatory non-public-address exclusions. An invalid allowlist entry fails
configuration. New client registration removes ServiceDefaults resilience as the existing
Places client does; it has no credential handler and no provider BaseAddress reuse.
Declare SocialDiscoveryOptions in Application and register its singleton once in
ConfigureInfrastructure; the source policy resolves it after both layers are composed.
Register the admission implementation as a singleton with injected time, no scoped
database/caller capture. Admission keys are supplied by the authorized handler.

Search capabilities adds an optional init boolean CanDiscoverSocialProfiles (default
false). Return only effective availability, never the origin allowlist. Authorized
capabilities are advisory; the POST validates actual origin after proof. 400/403/404/409
use the current Result envelope; authenticated not-checked/fetch outcomes are successful
DTOs with explicit Outcome/Reason. Unknown exceptions stay opaque 500. Authentication
at the edge may be real HTTP 401. No change to the generic response decorator is required.

## Domain

No aggregate/event/migration. Existing IReadDb Search/rank proof remains read-only;
the command pipeline commits no staged changes. Admission is process-local. Persistent
social profiles remain deferred under LG-DEC-09/13/19; LG-008 saving is independent.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Api.UnitTests` (new, for the pure request-guard decision;
register under test/LeadGenSearch in the solution):

- SocialDiscoveryRequestGuard_QueryWebsiteUrl_RejectsBeforeBindingAdmissionOrFetch (R4,R11)
- SocialDiscoveryRequestGuard_EmptyQuery_AllowsBodyBindingWithAuthoritativeRouteValues (R2,R4)

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- SocialDiscoveryOptions_InvalidBoundsOrAllowlist_RejectsConfiguration (R3,R6)
- SocialDiscoveryOptions_MissingSettings_UsesDisabledBoundedDefaults (R3,R6)
- DiscoverSocialProfiles_ValidActiveSearchRank_DerivesIdentityAndReturnsUnverifiedObservation (R1,R2,R9)
- DiscoverSocialProfiles_MalformedProofOrUrl_RejectsBeforeExternalWork (R2,R4)
- DiscoverSocialProfiles_UnauthorizedMissingForeignOrDeletedProof_DoesNotAdmitOrFetch (R2)
- DiscoverSocialProfiles_SourceReadRefused_DoesNotRevealRankOrWebsite (R2)
- DiscoverSocialProfiles_DisabledUnlistedOrMissingWebsite_ReturnsDistinctNotCheckedStates (R3,R4)
- GetSearchCapabilities_DiscoveryPolicy_ReturnsEffectiveFlagWithoutAllowlist (R3)
- DiscoverSocialProfiles_AdmissionRefused_ReturnsRetryLaterWithoutFetch (R10)
- DiscoverSocialProfiles_CancelledOrFailed_DoesNotMutateSearchOrLead (R1,R11)
- DiscoverSocialProfiles_CompletedFailedOrNotChecked_ReturnsAllPlatformsWithConsistentTime (R9)

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- WebsiteOrigin_UnicodeAliasesOrUnsafeInput_UsesExactCanonicalHttpsAllowlist (R3,R4)
- PublicAddressPolicy_NonGlobalMappedOrInternalAddress_RejectsWholeResolution (R5)
- SafeWebsiteHttpClient_DnsChanges_ConnectsOnlyToValidatedAddressesWithOriginalTlsHost (R5)
- SafeWebsiteHttpClient_AnonymousRequest_DisablesCredentialsCookiesProxyRedirectsAndRetries (R5)
- WebsiteSocialDiscovery_DeadlineCancellationOrSizeOverflow_StopsWithinBoundedAttempt (R6)
- WebsiteSocialDiscovery_UnsupportedResponseOrRedirect_DoesNotReportAbsence (R5,R6)
- ConservativeRobotsPolicy_ExplicitAbsentDeniedOrUnsupportedPolicy_ControlsHomepageFetch (R7)
- WebsiteSocialDiscovery_RobotsRefusal_DoesNotFetchHomepage (R6,R7)
- HomepageLinkTokenizer_CommentsRawTextEntitiesAndBaseTag_ExtractsOnlyQuotedAnchors (R8)
- HomepageLinkTokenizer_MalformedOrUnsupportedMarkup_FailsWithoutPartialCandidates (R8,R9)
- SocialProfileLinks_HostPathQueriesAndLookalikes_NormalizesOnlySupportedPublicCandidates (R9)
- WebsiteSocialDiscovery_ValidHomepage_SeparatesFoundFromHomepageOnlyNotFound (R9)
- WebsiteSocialDiscovery_DuplicateOrExcessLinks_DeduplicatesOrdersAndMarksTruncation (R9)
- SocialDiscoveryAdmission_ConcurrentStartsOrKeyCapacity_EnforcesAtomicPerInstanceBounds (R10)
- SocialDiscoveryAdmission_FinishCancelOrMinuteBoundary_ReleasesSlotsWithoutRefundingStarts (R10)
- WebsiteSocialDiscovery_ResultsAndDiagnostics_DoNotPersistOrLogUrlsBodiesOrCredentials (R11)

Use fake time/resolver/connector/transport seams and scripted HTTP handlers; no unit test
contacts DNS, Google, a website, a browser or a database. At implementation, AppHost smoke
verifies request binding, exact POST, no-store responses, mediated auth/refusals and no-op
persistence, including query-string rejection before binding; isolated deployment checks verify real DNS/TLS behavior and network egress
denials. These checks do not certify website/provider permission (R1-R11).

## Architecture docs at merge

- `02-Service-Architecture.md`: discovery port and bounded anonymous adapter.
- `03-SDK-and-Contracts.md`, `04-Api-Endpoints.md`: synchronous DTO/POST and no-store behavior.
- `08-Testing-Strategy.md`: mocked handler, tokenizer/network-policy/admission tests and deployment verification limits.
- `09-Persistence-and-CQRS.md`: transient discovery, no BusinessSocialProfile migration or saved content.
- `11-Authentication-and-Authorization.md`: active Search Write plus secondary source Read/proof.

## Plan

Implement after LG-005/011. Introduce the additive SDK/application ports first,
then independently build the anonymous network boundary, conservative parsing and
admission limiter, then compose bounded inspection and the authorized API path. Task 1
owns Application options/ports and SDK additions; task 6 alone owns Infrastructure DI.
Use distinct test files for each independent seam and existing scripted-handler patterns.

SDK impact: additive discovery command/DTOs, ISearchApi POST and default-false capability.
No aggregate or migration. Deploy API with Enabled=false and AllowedOrigins=[] before
LG-015. Enable only after operator permission/allowlist evidence and isolated real DNS/TLS
and egress-denial checks; replicas multiply the documented process-local limits.
Independent spec/technical review is complete, including the URL/body and pinned-DNS
design boundaries. Real deployment checks and permission evidence are still required.

Each commit builds and ships assigned deterministic tests plus RepoLint. At implementation,
verify route-authoritative binding, query rejection before the shared binder, no-store,
no payload diagnostics and no-op persistence via AppHost. No unit uses DNS/HTTP/DB I/O.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| SR-2 | spec-reviewer | Add invalid-bounds/allowlist and missing-settings options acceptance in Application, assigned to task 1. |
| SR-3 | spec-reviewer | Remove repeated scope/domain/answered-question prose; retain all concrete network, parsing and contract rules below the 21,000-byte design target. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1 - Wave 2: 2, 3, 4 - Wave 3: 5, 6.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Add discovery SDK models and Application ports/options.**
  Add SocialDiscovery SDK command/DTOs/enums, ISearchApi POST/route constant and optional capability flag. Define IWebsiteSocialDiscovery, ISocialDiscoveryAdmission, input/result models and validated SocialDiscoveryOptions in Application. Declare types without resolving Infrastructure early; keep existing source policy effective behavior until composition in task 6.
  Tests shipped:
  - `SocialDiscoveryOptions_InvalidBoundsOrAllowlist_RejectsConfiguration`
  - `SocialDiscoveryOptions_MissingSettings_UsesDisabledBoundedDefaults`

  Depends on: none

- [x] 2. **Implement exact origins and pinned anonymous network transport.**
  Implement WebsiteOrigin normalization, PublicAddressPolicy and SafeWebsiteHttpClient with fake resolver/connector seams. Validate all resolved addresses, preserve TLS host and disable credentials/proxies/redirects/retries/decompression; bound headers and streamed bytes. No registration in ConfigureInfrastructure until task 6.
  Tests shipped:
  - `WebsiteOrigin_UnicodeAliasesOrUnsafeInput_UsesExactCanonicalHttpsAllowlist`
  - `PublicAddressPolicy_NonGlobalMappedOrInternalAddress_RejectsWholeResolution`
  - `SafeWebsiteHttpClient_DnsChanges_ConnectsOnlyToValidatedAddressesWithOriginalTlsHost`
  - `SafeWebsiteHttpClient_AnonymousRequest_DisablesCredentialsCookiesProxyRedirectsAndRetries`
  Depends on: 1

- [x] 3. **Implement conservative robots and homepage link parsing.**
  Implement ConservativeRobotsPolicy, HomepageLinkTokenizer and SocialProfileLinks in isolated files. Validate complete bounded input, exact hosts/path normalization, one entity decode and no partial success on malformed markup. Build without task 2 network types.
  Tests shipped:
  - `ConservativeRobotsPolicy_ExplicitAbsentDeniedOrUnsupportedPolicy_ControlsHomepageFetch`
  - `HomepageLinkTokenizer_CommentsRawTextEntitiesAndBaseTag_ExtractsOnlyQuotedAnchors`
  - `HomepageLinkTokenizer_MalformedOrUnsupportedMarkup_FailsWithoutPartialCandidates`
  - `SocialProfileLinks_HostPathQueriesAndLookalikes_NormalizesOnlySupportedPublicCandidates`
  Depends on: 1

- [x] 4. **Implement atomic process-local discovery admission.**
  Implement SocialDiscoveryAdmission with injected time, organization/global slots, minute starts and bounded key eviction. Release slots without refunding starts on every exit; no caller/database capture or service registration changes in this task.
  Tests shipped:
  - `SocialDiscoveryAdmission_ConcurrentStartsOrKeyCapacity_EnforcesAtomicPerInstanceBounds`
  - `SocialDiscoveryAdmission_FinishCancelOrMinuteBoundary_ReleasesSlotsWithoutRefundingStarts`
  Depends on: 1

- [x] 5. **Authorize discovery proof and expose guarded no-store POST.**
  Add DiscoverSocialProfiles handler with active target plus secondary Search Read, stored rank/identity proof, input/source checks, admission and no-op commit semantics. Extend source policy/capabilities handler using Application options. Add API request filter before binding inside ResponseDecorator, 8 KiB body limit, exact mediated POST, no-store and safe request diagnostics; add the Api.UnitTests project. Do not change shared HttpDataBinder.
  Tests shipped:
  - `SocialDiscoveryRequestGuard_QueryWebsiteUrl_RejectsBeforeBindingAdmissionOrFetch`
  - `SocialDiscoveryRequestGuard_EmptyQuery_AllowsBodyBindingWithAuthoritativeRouteValues`
  - `DiscoverSocialProfiles_ValidActiveSearchRank_DerivesIdentityAndReturnsUnverifiedObservation`
  - `DiscoverSocialProfiles_MalformedProofOrUrl_RejectsBeforeExternalWork`
  - `DiscoverSocialProfiles_UnauthorizedMissingForeignOrDeletedProof_DoesNotAdmitOrFetch`
  - `DiscoverSocialProfiles_SourceReadRefused_DoesNotRevealRankOrWebsite`
  - `DiscoverSocialProfiles_DisabledUnlistedOrMissingWebsite_ReturnsDistinctNotCheckedStates`
  - `GetSearchCapabilities_DiscoveryPolicy_ReturnsEffectiveFlagWithoutAllowlist`
  - `DiscoverSocialProfiles_AdmissionRefused_ReturnsRetryLaterWithoutFetch`
  - `DiscoverSocialProfiles_CancelledOrFailed_DoesNotMutateSearchOrLead`
  - `DiscoverSocialProfiles_CompletedFailedOrNotChecked_ReturnsAllPlatformsWithConsistentTime`
  Depends on: 1, 2, 3, 4

- [x] 6. **Compose bounded robots/homepage inspection and safe diagnostics.**
  Implement WebsiteSocialDiscovery over tasks 2/3/4, one total deadline, two bounded requests, all-platform typed results, first-eight ordering/truncation and no persistence/log payloads. ConfigureInfrastructure binds/registers options once, adds singleton admission and anonymous transport without resilience; document disabled defaults and operator egress checks. Use separate composition tests from task 5 handler/API tests.
  Tests shipped:
  - `WebsiteSocialDiscovery_DeadlineCancellationOrSizeOverflow_StopsWithinBoundedAttempt`
  - `WebsiteSocialDiscovery_UnsupportedResponseOrRedirect_DoesNotReportAbsence`
  - `WebsiteSocialDiscovery_RobotsRefusal_DoesNotFetchHomepage`
  - `WebsiteSocialDiscovery_ValidHomepage_SeparatesFoundFromHomepageOnlyNotFound`
  - `WebsiteSocialDiscovery_DuplicateOrExcessLinks_DeduplicatesOrdersAndMarksTruncation`
  - `WebsiteSocialDiscovery_ResultsAndDiagnostics_DoNotPersistOrLogUrlsBodiesOrCredentials`
  Depends on: 1, 2, 3, 4

## Review

Security review round 1 (security-reviewer, range 70d9bc7f..eaaeb450): PASS, no findings. Code/ui/ux reviewers not run: review=none (owner's default).

| ID | Severity | Place | Problem | Disposition |
| --- | --- | --- | --- | --- |
| R-1 | Residual | `ServiceDefaults` HTTP client instrumentation, client `website-social-discovery` | Telemetry conformance gap against R11: `AddHttpClientInstrumentation` records `url.full` and `server.address` (the allowlisted operator host and a fixed path, not attacker-controlled, not exploitable). | Deferred, to be done before enabling the feature (operator pre-enable checklist). Minimal fix: `HttpRequestOptionsKey` marker plus `HttpClientTraceInstrumentationOptions.FilterHttpRequestMessage` for traces and a metrics View dropping `server.address`, `url.*`, `network.peer.address`. Marker in `docs/Architecture/02-Service-Architecture.md`. |

## Open questions

None blocking implementation. Recorded defaults: product-owner selected explicit transient
homepage observation (LG-DEC-19); tech-lead selected same-active proof, untrusted URL input,
pinned anonymous transport, conservative parsing and bounded process-local admission.
LG-011 and LG-DEC-16 govern operator evidence before enabling any allowed origin.

