# LG-007 - LeadGen search pages

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Draft review:** Ready for `/plan` (2026-11-03); spec-reviewer and independent technical review found no open findings.
- **Tier:** 2
- **Services:** LeadGen.Web, LeadGenSearch.Sdk, BuildingBlocks.Sdk (LG-006 callback seam)
- **Depends on:** LG-006; implemented LG-005
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: SDK registration and the browser/BFF/service flow cross layers and handle
organization-sensitive data. LG-006 supplies authentication, switching and proxy routes.

## Problem

`LeadGenSearch.Sdk/ISearchApi.cs` exposes run/list/detail, but LeadGen.Web has no page
using them. The current frontend is a placeholder; LG-006's proposed shell is a dependency,
not an implemented feature. `SearchRunDto` contains live businesses; persisted
`SearchDto` contains only metadata and `SearchResultRefDto` references (LG-DEC-09/10).
The shared client-registration API currently cannot customize its timeout.

The broader MVP's filters, selection, Business cards and rerun are not this slice
(LG-005 *Out of scope*; LG-DEC-03). Search DTOs contain neither creator nor provider
attribution metadata. No current contract resolves an ambiguous geographic input.
LG-011 supplies attributed live business presentation later; this slice's deployable
baseline must remain reference-only rather than assuming that a source label suffices.

## Outcome

Each R number identifies one rule; Acceptance refers to these numbers.

1. **R1 - Routes and permissions.** `/` opens `/searches`; Read enables list/detail and
   Write additionally enables `/searches/new`. Apply Platform's entity-route guards:
   unauthorized New returns to the permitted list, no Read to LG-006's `/no-access`.
2. **R2 - History scope.** `/searches` uses the server's active-organization list unchanged,
   with `Take=50`, server ordering and TotalCount-based paging. Refresh/context change
   resets Skip to zero; no organization parameter or descendants union is introduced.
3. **R3 - History presentation.** Show only the existing summary's query, location, created
   time, status and result count. A row opens its detail; New search is above the list.
   Loading, error and empty history have distinct states; failed GETs offer explicit retry.
   Label Location as entered location, never a resolved geographic area (LG-DEC-20).
4. **R4 - Run input.** `/searches/new` uses the entity-detail page in operation mode:
   trimmed Query/Location are required and at most 200 characters each. Invalid input
   sends nothing; valid input sends `OrganizationId=null` and names active organization
   read-only. Run search submits; Cancel returns to history. Search has no edit/Save flow.
5. **R5 - Single submission.** A run stays busy until its request settles and rejects
   duplicate submission. Do not poll or invent backend queued/running/progress states;
   the existing run is synchronous.
6. **R6 - Transport.** Register the Search client once through the SDK callback overload
   in Contracts, with 210-second timeout and the session handler. Access clients retain
   their timeouts; POST is never automatically retried/replayed, including after auth refresh.
7. **R7 - Run outcome.** A successful `SearchRunDto` opens `/searches/{id}` with its live
   response. Completed, Partial and Failed use the existing enum meanings. Completed
   empty is distinct from failure; Partial keeps received rows; actual count/status/reason
   remain visible. A metadata GET failure does not discard already received live rows.
8. **R8 - Reference baseline and later live rows.** Before LG-011 is implemented and its
   display gates are enabled, show only authorized stored metadata and ranked
   reference/Maps links. Suppress live company name, address, contacts, rating and other
   provider fields; missing attribution metadata is not checked-empty attribution. The
   live response may remain transiently held under R11 but does not enable display.
   If metadata GET fails, show its retry state and actual run count/status, without
   reconstructing a reference list from suppressed business fields. LG-011 later adds
   the exact attribution metadata, public notices and source capabilities needed for
   live business display. Its enabled view preserves rank and missing-value uncertainty;
   this slice adds no selection, enrichment state or completeness claim.
9. **R9 - Safe links.** Render provider strings as text; only valid absolute HTTP(S)
   website/Maps URLs become external links. New-tab links use `noopener noreferrer` and
   external navigation labeling. Do not render provider HTML or embed third-party scripts.
10. **R10 - Persisted detail.** Direct/refresh/new-tab detail uses the existing `SearchDto`:
    metadata plus ranked Maps links, without Places re-fetch (LG-DEC-09/10). Explain the
    transient live-details boundary. A reachable search in another organization shows its
    owning ID without switching active context or inventing an organization-name lookup.
11. **R11 - Transient association.** Hold at most one live run in WASM memory, associated
    with Search ID, captured active organization, submitted inputs and request generation.
    Only the immediate New-to-matching-detail transition retains it. No provider content
    is persisted in browser storage, URLs, service workers, logs or analytics.
12. **R12 - Context invalidation.** Leaving detail, sign-out, auth-context change or
    successful switch clears live state. Cancel/dispose outstanding view loads and ignore
    stale generations; they cannot render, navigate or replay in a new context. Switching
    remains available during a run and follows LG-006/LG-DEC-12.
13. **R13 - Departure and unknown outcome.** Explain that leaving/switching loses live
    details and browser interruption does not prove no charge/quota consumption or commit.
    A lost POST response offers View history and an explicit later New search, never replay.
14. **R14 - Domain outcome messages.** Map every existing IncompleteReason to its
    timeout/source-unavailable/monthly-allowance message. Explain that actual received
    counts reflect limits and do not establish exhaustive coverage or guaranteed entitlement.
15. **R15 - Quota refusals.** Preserve service validation, daily-quota and initial-monthly
    refusal messages as text. Both quota refusals currently use 409 and produce no Search;
    do not recommend immediate retry or mislabel them as concurrency conflicts.
16. **R16 - Request errors.** Apply LG-006's token policy: 401 refreshes session state,
    403 refreshes permission state, and neither a network failure nor 403 discards a live
    token. For by-id 403/404/null show a generic inaccessible/unavailable message without
    asserting existence. Other 409s preserve the service message with a generic fallback;
    GET transport/no-envelope failures offer retry, POST failures follow R13.
17. **R17 - Presentation.** Preserve the shell's English, responsive and keyboard/focus
    conventions; page navigation focuses its heading. Busy/status/error/empty states have
    text labels and accessible announcements, not color-only distinctions.
18. **R18 - Geographic scope.** Location is descriptive free text through the unchanged
    contract. Before Run, show guidance to include country/region, such as Paris, France,
    and explain that the provider interprets the text and LeadGen does not validate or
    resolve the area. Keep it editable until explicit submission and label it Entered
    location afterward. Add no ambiguity heuristic, coordinates, geocoder or area picker.
    This 1.0 scoped exception defers product document 05 section 3's resolved-area selection;
    it does not claim to implement that fuller requirement (LG-DEC-20).

## Out of scope

- Lead saving/selection, Business aggregate/detail, filters/sorting, enrichment, tags and export: later slices; FR-RESULTS/FR-BUSINESS requirements remain pending.
- Rerun: later 1.0 slice per LG-DEC-03. No async jobs, status polling or cancellation endpoint.
- Creator column: answered scope default below; no creator identity contract or migration.
- Geographic resolution: explicitly deferred under LG-DEC-20; no geocoder, map or resolved-area promise.
- Authentication/organization administration: LG-006 and Platform. No provider-content persistence or revision of LG-DEC-09/10.

## Contracts

**R2-R4, R7-R10.** Use `ISearchApi.GetListAsync`, `RunAsync`, `GetByIdAsync` and their
existing `SearchEndpoints` routes unchanged. SDK DTOs/enums and shared Result serialization
remain the authority; do not duplicate their field lists here. List has Skip/Take only;
the run command omits its optional organization. `SearchRunDto` lacks organization,
inputs and persisted timestamps: capture inputs/context for R11, then fetch metadata by ID.
No creator or attribution metadata is implied by that response. This slice consumes no
new capability endpoint or optional attribution DTO property; LG-011 owns those additions
and enables positive live-provider presentation after this reference-only baseline.

**R6.** Add the forwarding SDK overload below, using LG-006's shared callback API:

```csharp
// LeadGenSearch.Sdk.ConfigureSdk; preserve its existing constraint and overloads
IServiceCollection AddLeadGenSearchSdk<TDelegatingHandler>(
    this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure);
```

The wrapper forwards to `AddApiHttpClientsFor<ILeadGenSearchApi,TDelegatingHandler>`.
LeadGen.Web registers `AddLeadGenSearchSdk<SessionTokenHandler>(origin,
client => client.ConfigureHttpClient(http => http.Timeout = TimeSpan.FromSeconds(210)))`
once. Preserve resource paths and `HttpClientConfiguration.RefitSettings`; no direct
duplicate Refit registration or global timeout change. Browser Web does not invoke
ServiceDefaults; do not attach a retry policy. The proxy's 180-second activity timeout
and operational ingress checks belong to LG-006.

Proposed files under `src/LeadGen/Kmg.Lumini.LeadGen.Web/`: `Pages/Searches.razor`,
`Pages/SearchDetail.razor` (both new/detail routes), and pure state helpers under
`Searches/`: `SearchForm`, `SearchHistory`, `SearchRunState`, `SearchMessages`, `SearchLinks`.
Their responsibilities follow R2-R18; Razor renders state rather than owning untestable
request-ordering decisions. Substantial final page copy, if needed, belongs in `.copy.md`.

## Domain

No aggregate, domain event, message, endpoint, migration or stored data shape changes.
Search's immutable run behavior, server-side active-only list and by-id reach gate remain
LG-005's implementation (Architecture 09, *LeadGen searches*; Architecture 11, *A second
service that authorizes*). In particular, unknown/out-of-reach IDs currently give 403.
Transient state confers no authorization; a request accepted before a switch retains
the original caller organization. Cancellation is not a transaction outcome contract.
Reference-only display does not authorize real provider operation. Before LG-011's
server capability gates exist, deployments keep Places credentials absent and
`Search:MonthlySourceRequests=0`; run tests use controlled doubles. Real provider enablement
requires LG-011 and permitted actual use under LG-DEC-16. This is a rollout condition,
not an implementation dependency from LG-007 back to LG-011; no dependency cycle is added.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests` (introduced by LG-006):

- SearchNavigation_ReadAndWriteGrants_ApplyDeclaredRoutesAndControls (R1)
- SearchHistory_LoadAndPaging_PreserveServerScopeOrderAndTotalCount (R2)
- SearchHistory_RefreshOrContextChange_ResetsSkip (R2)
- SearchHistory_States_ShowOnlySummaryFieldsAndCorrectNavigation (R3)
- SearchForm_InvalidTrimmedInput_DoesNotSubmit (R4)
- SearchForm_ValidInput_OmitsOrganizationAndOffersRunCancel (R4)
- SearchRun_DuplicateClick_InvokesApiOnceUntilSettled (R5)
- SearchClient_Callback_Uses210SecondTimeoutAndSessionHandlerOnly (R6)
- SearchRun_AuthRefreshOrTransportFailure_DoesNotReplayPost (R6)
- SearchRun_TerminalStatuses_KeepActualCountAndLivePartialRows (R7)
- SearchRun_MetadataGetFails_PreservesLiveResponse (R7)
- SearchResults_BeforeAttributedCapability_SuppressesProviderFieldsAndShowsStoredReferences (R8)
- SearchResults_MissingMetadataOrAttribution_DoesNotReconstructProviderDetails (R7,R8)
- SearchLinks_ValidHttpOrHttps_ProducesSafeExternalNavigation (R9)
- SearchLinks_ExecutableOrInvalidInput_RendersInertText (R9)
- SearchDetail_DirectOrRefreshedLoad_UsesOnlyStoredMetadataAndReferences (R10)
- SearchDetail_OtherReachableOrganization_ShowsOwnerWithoutSwitching (R10)
- SearchRunState_MatchingTransition_RetainsOnlyOneRunInMemory (R11)
- SearchRunState_PersistenceAdapters_NeverReceiveProviderContent (R11)
- SearchRunState_ContextChangesOrViewLeaves_ClearsDataAndRejectsStaleResponse (R12)
- SearchRunState_SwitchWhileAwaiting_DoesNotNavigateOrReplay (R12)
- SearchRecovery_DepartureOrLostPostResponse_ExplainsUncertaintyAndOffersHistory (R13)
- SearchMessages_IncompleteReasonsAndCounts_DoNotPromiseExhaustiveCoverage (R14)
- SearchMessages_Quota409_PreservesRefusalWithoutConcurrencyOrRetryAdvice (R15)
- SearchErrors_StatusOrTransportFailure_UsesSessionPolicyAndCorrectRecovery (R16)
- SearchDetail_ForbiddenNotFoundOrNull_DoesNotDiscloseExistence (R16)
- SearchPresentation_StateTransitions_ExposeHeadingFocusAndAccessibleStatus (R17)
- SearchForm_FreeTextLocation_ShowsCountryGuidanceAndProviderInterpretationScope (R18)
- SearchForm_QualifiedLocation_SubmitsTrimmedTextWithoutResolution (R4,R18)
- SearchDetail_LocationMetadata_LabelsEnteredTextRatherThanResolvedArea (R3,R18)

`Kmg.Lumini.LeadGenSearch.Sdk.UnitTests` (new, testable registration behavior):

- RegisterSearchClient_Callback_PreservesResourcePathSerializationAndSingleRegistration (R6)

LG-011 owns positive attribution contract/mapping/rendering acceptance. The tests here
prove the concrete safe reference-only baseline, not a legal clearance or an unspecified
credit implementation. No provider content is stored or restored to satisfy this slice.

Retain LG-006's proxy/timeout tests rather than copying them. Unit tests use fake handlers,
controlled completion order and cancellation; no live provider call or browser storage.
At implementation, verify the routes and R17 with keyboard-only/narrow-screen browser
checks, and exercise a delayed run, two-tab switch, reload, lost POST response and expired
session (R5-R7,R10-R13,R16), geographic guidance (R18), and suppression before LG-011 (R8).

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: Search SDK callback wrapper and unchanged wire contract.
- `05-BFF-Topology.md`: list/new/detail, permission guards, transient live presentation and request recovery.
- `09-Persistence-and-CQRS.md`: UI history uses stored references without re-fetch or new persistence.
- `11-Authentication-and-Authorization.md`: active-only list versus reachable by-id detail and current 403 handling.
- `08-Testing-Strategy.md`: Web state/form/message/link decisions, SDK-registration tests and browser checks.
- `07-CICD-Pipelines.md`: LeadGenSearch.Sdk dependency gates and new SDK test coverage in affected pipelines.

## Plan

Implement after LG-006. Current ISearchApi, Search DTOs and the immutable backend
already supply the flow; only the SDK callback forwarding overload is additive. Build
history/navigation independently from the run state, then integrate the new/detail page.
Keep one live response in view memory and use authorized stored references as the display
baseline. LG-011 is a later display extension, never a reverse dependency.

No migration, new endpoint or deployment-order change. Deployments retain absent Places
credentials and Search:MonthlySourceRequests=0 until LG-011 enablement. Each task builds
and runs its named SDK/Web tests and RepoLint; the final implementation checks the browser
matrix in Acceptance, including switching during a delayed POST without a paid request.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

No blocking, major or minor finding remained for this spec.

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1, 2 - Wave 2: 3 - Wave 3: 4.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Forward the Search SDK registration callback.**
  Add the preserving overload in LeadGenSearch.Sdk/ConfigureSdk and the registration test project; use LG-006 callback support, resource paths and shared serialization. Register the new test project in Lumini.slnx.
  Tests shipped:
  - `RegisterSearchClient_Callback_PreservesResourcePathSerializationAndSingleRegistration`
  Depends on: none

- [x] 2. **Add Search history and permitted navigation.**
  Add Pages/Searches.razor, SearchHistory and navigation/message helpers for server paging, summary-only states and entered-location labels; update root/menu guards from LG-006. Keep the new/detail page links usable as the next slice lands; this commit must build without task 3 types.
  Tests shipped:
  - `SearchNavigation_ReadAndWriteGrants_ApplyDeclaredRoutesAndControls`
  - `SearchHistory_LoadAndPaging_PreserveServerScopeOrderAndTotalCount`
  - `SearchHistory_RefreshOrContextChange_ResetsSkip`
  - `SearchHistory_States_ShowOnlySummaryFieldsAndCorrectNavigation`
  - `SearchDetail_LocationMetadata_LabelsEnteredTextRatherThanResolvedArea`
  Depends on: none

- [x] 3. **Implement validated run and transient response ownership.**
  Add SearchForm and SearchRunState with controlled completion, generation/context invalidation and unknown-outcome recovery; register one typed Search client in Web Program.cs at 210 seconds. Extend task 2 messages for terminal status, quota and envelope errors. Tests use scripted SDK responses, not provider I/O.
  Tests shipped:
  - `SearchForm_InvalidTrimmedInput_DoesNotSubmit`
  - `SearchForm_ValidInput_OmitsOrganizationAndOffersRunCancel`
  - `SearchRun_DuplicateClick_InvokesApiOnceUntilSettled`
  - `SearchClient_Callback_Uses210SecondTimeoutAndSessionHandlerOnly`
  - `SearchRun_AuthRefreshOrTransportFailure_DoesNotReplayPost`
  - `SearchRun_TerminalStatuses_KeepActualCountAndLivePartialRows`
  - `SearchRun_MetadataGetFails_PreservesLiveResponse`
  - `SearchRunState_MatchingTransition_RetainsOnlyOneRunInMemory`
  - `SearchRunState_PersistenceAdapters_NeverReceiveProviderContent`
  - `SearchRunState_ContextChangesOrViewLeaves_ClearsDataAndRejectsStaleResponse`
  - `SearchRunState_SwitchWhileAwaiting_DoesNotNavigateOrReplay`
  - `SearchRecovery_DepartureOrLostPostResponse_ExplainsUncertaintyAndOffersHistory`
  - `SearchMessages_IncompleteReasonsAndCounts_DoNotPromiseExhaustiveCoverage`
  - `SearchMessages_Quota409_PreservesRefusalWithoutConcurrencyOrRetryAdvice`
  - `SearchErrors_StatusOrTransportFailure_UsesSessionPolicyAndCorrectRecovery`
  - `SearchForm_FreeTextLocation_ShowsCountryGuidanceAndProviderInterpretationScope`
  - `SearchForm_QualifiedLocation_SubmitsTrimmedTextWithoutResolution`
  Depends on: 1, 2

- [x] 4. **Render new and reference-only Search detail routes.**
  Add Pages/SearchDetail.razor for new/detail modes, SearchLinks and reference fallback decisions. Bind the existing run state, authorized metadata loading and safe links; suppress provider fields until LG-011, keep partial outcomes, heading focus and departure explanation. Cover direct/reload/foreign-reachable detail without another provider request.
  Tests shipped:
  - `SearchResults_BeforeAttributedCapability_SuppressesProviderFieldsAndShowsStoredReferences`
  - `SearchResults_MissingMetadataOrAttribution_DoesNotReconstructProviderDetails`
  - `SearchLinks_ValidHttpOrHttps_ProducesSafeExternalNavigation`
  - `SearchLinks_ExecutableOrInvalidInput_RendersInertText`
  - `SearchDetail_DirectOrRefreshedLoad_UsesOnlyStoredMetadataAndReferences`
  - `SearchDetail_OtherReachableOrganization_ShowsOwnerWithoutSwitching`
  - `SearchDetail_ForbiddenNotFoundOrNull_DoesNotDiscloseExistence`
  - `SearchPresentation_StateTransitions_ExposeHeadingFocusAndAccessibleStatus`
  Depends on: 2, 3

## Review

Review mode: review=none (owner's default). Only `security-reviewer` ran, because the range touches the
typed Search client registration with the session handler in `Program.cs`.

Round 1 (security, source only, no app run): PASS, no findings. Not reviewed: the BFF's `/api` searches proxy
route and the LeadGenSearch service's authorization, unchanged by this range.

Not reviewed: code, UI and UX reviewers did not run (review=none).

Residuals:

- The browser checks Acceptance assigns to the final implementation (keyboard-only, narrow screen, delayed
  run, two-tab switch, reload, lost POST response, expired session) were not performed; recorded as a marker in
  `docs/Architecture/05-BFF-Topology.md`.
- `LeadGen CI` path filters (`terraform/azure-devops/project/main.tf`, `pipelines/leadgen.yml`) do not list
  `src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/**`; recorded as a marker in
  `docs/Architecture/07-CICD-Pipelines.md`. A deployment change, left for its own PR.

## Open questions

- Page flow? List/new/read-only detail with Run and no edit/Save - default proposed by product-owner; follows the entity-page rule and immutable Search contract.
- Readiness and switching? Apply LG-DEC-11/12 - default proposed by product-owner; one access rule and one context-transition rule for LeadGen.
- Creator, filters and Business detail? Omit in this slice - default proposed by product-owner; current DTOs have no creator and LG-005 defers the broader UI.
- Live/history data? Apply LG-DEC-09/10 unchanged; no new decision about storage or re-fetch is made.
- SDK timeout registration? Forward a callback through the shared helper, default 210 s - default proposed by tech-lead; retain SDK-first registration and existing Refit settings.
- Provider display? Reference-only baseline here; LG-011 owns verified attribution metadata/rendering and later capability enablement - confirmed by tech-lead and product-owner, LG-DEC-16; no reverse implementation dependency or legal-clearance claim.
- Geography? Descriptive free text with country/region guidance and explicit provider-interpretation disclaimer; resolved-area selection deferred - default proposed by product-owner, LG-DEC-20; preserve existing contract without claiming full geographic resolution.
