# LG-011 - LeadGen provider attribution and capability availability

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch, LeadGen.Bff, LeadGen.Web
- **Depends on:** Implemented LG-005; LG-006, LG-007 for authenticated presentation
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: provider response metadata crosses Infrastructure, SDK and Web; capability
availability adds an authorized endpoint, backend configuration and BFF integration.

## Problem

`GooglePlacesTextSearch.FieldMask` omits `places.attributions`, its private `Place`
record cannot deserialize them, and `FoundBusinessDto` cannot carry them to a client.
LG-007 R8 deliberately supplies a reference-only baseline; positive provider-content
presentation is deferred to this spec. LG-008/009 keep reference-only Leads. The existing `RunSearch` starts external work without
a separate switch for whether the deployed provider use is permitted.

The owner supplied Ukraine as the Google billing address and authorized continued
drafting/development with conditional source use: use a capability when permitted,
otherwise disable it or separately replace the source (LG-DEC-16). This is not a
finding that Google's non-EEA terms permit every LeadGen scenario.

## Outcome

1. **R1 - Conditional use.** Add server configuration `LeadGenSources` with
   `GooglePlacesEnabled=false` and `GooglePlacesLocalTransformsEnabled=false` by default.
   The second is effective only when the first is enabled. The deployment owner records
   the applicable provider terms and permitted use before enabling each capability.
   Unresolved/prohibited use stays disabled; drafting and local tests continue. No blanket
   written Google approval is required. A paid source or changed retention needs its own
   decision; these switches authorize neither.
2. **R2 - Enforcement and availability.** Disabled Google search refuses `RunSearch`
   with a safe 409 domain message before quota reservation or provider I/O. An authorized
   capabilities GET exposes effective booleans, without configuration evidence or secrets.
   Web loads it for the current auth/organization generation, hides or disables unavailable
   Run/transform controls with an explanation, and treats failed/missing/unknown capabilities
   as unavailable. Recheck on explicit GET retry and context reload; never replay a POST.
   Live provider content also requires effective CanRunSearch and valid public notices;
   losing either clears it and shows reference-only fallback, including expanded cards
   and transient discovery. Server switches are rechecked on each external-work request.
   A switch is a product availability control, not proof that browser-held data cannot be
   processed by its recipient. No provider failover occurs automatically.
3. **R3 - Metadata.** Request `places.attributions` alongside the current field mask.
   Carry all returned provider names and URI strings with their own result; do not merge
   attribution across businesses or strip entries during rank assignment/deduplication.
   A successfully parsed response with no entries yields an empty collection. An older
   producer that omitted the new DTO property remains distinguishable as null.
4. **R4 - Google Maps credit.** Every live Places-content container uses the official
   Google Maps attribution asset served locally, with its accessible name and official
   proportions/clear space. Use the official 16-19dp height and 10dp left/right/top,
   5dp bottom clear space. Only where the available layout cannot fit it, use the exact
   unlocalized text `Google Maps`, `translate="no"`, sans-serif normal weight 400,
   12-16sp, with at least 4.5:1 contrast and no wrapping. Credit stays visible in the same
   container near the content, including after filters/expansion; a global footer alone
   is insufficient. The implementation verifies CSS sizing against the official guidance.
5. **R5 - Third-party credit.** Render each result's attribution as plain provider text
   with its supplied absolute HTTP(S) URI as a safe external link. Invalid URI becomes
   non-clickable text, never HTML or a repaired destination. Preserve notices and their
   association with the result. A malformed entry with no usable provider name suppresses
   that result's provider content and offers a reference-only fallback; null attribution
   metadata also uses this fallback. An empty checked collection requires Google credit
   but no invented third-party entry. Keep LG-007's safe-link rules.
6. **R6 - Separation and retention.** Visually separate provider content from user notes,
   statuses and later website-discovery candidates; Google credit must not claim those
   independent fields. Attribution travels only with the live response, in the same
   in-memory lifetime as LG-007. Add no database/browser storage, log payload or history
   re-fetch. Reference-only Search/Lead pages keep their Maps references; they do not
   pretend to display a restored business card. Do not store attribution with Leads.
7. **R7 - Public notices.** The English shell links to configured public Terms of Use
   and Privacy Policy URLs on sign-in and authenticated pages. Configuration accepts only
   absolute HTTP(S), with HTTPS required in deployment. Terms identify Maps content and
   incorporate the Google Maps end-user terms and Google Privacy Policy. Missing/invalid
   notice URLs make provider Run/display unavailable in Web, without blocking sign-in,
   reference history or Lead triage. These are ordinary external links, with no third-party
   fonts, scripts, embedded pages, cookies or changed CSP. Final operator-specific legal
   text is a deployment input, not fabricated by this spec.
8. **R8 - Compatibility.** Preserve every current route and DTO constructor. Missing
   capability response fields deserialize false; missing attribution deserializes null.
   Roll out the enriched API before the new Web, keeping provider features disabled until
   the consuming Web is deployed and notices are valid. Existing clients may ignore the
   additive fields; that is wire compatibility, not evidence that their UI supplies credit.

## Out of scope

- Legal clearance of prospect discovery, directories, advertising products or local
  result modification; enabled flags require the actual use to have been established.
- Photos, review text, AI summaries and their author-attribution contracts.
- New map integration, provider-content cache, export, automatic fallback provider.
- Filters, business expansion and social discovery: LG-012..015.
- Rewriting LG-006's TLS/ingress requirements or the product's geography requirements.

## Contracts

Add `PlaceAttributionDto(string Provider, string? ProviderUri)` under the existing
`LeadGenSearch.Sdk/Searches/`. Extend `FoundBusinessDto` with a non-positional init property
`IReadOnlyList<PlaceAttributionDto>? Attributions` defaulting to null; existing constructor
call sites remain valid. The adapter always sets it, even when empty. Keep raw strings
for safe UI rendering; never mark them as HTML. `RunSearch`'s `with { Rank = ... }` retains
this property. `SearchDto` and `SearchResultRefDto` do not change.

Add `SearchCapabilitiesDto` with init booleans `CanRunSearch` and
`CanTransformLiveResults`, default false. Add `GetSearchCapabilitiesQuery :
IQuery<SearchCapabilitiesDto>, IOrganizationScopedRequest`, requiring Search Read and
returning null as TargetOrganizationId (active organization). It has no input fields or
service admission. `ISearchApi.GetCapabilitiesAsync` returns
`Result<SearchCapabilitiesDto>` from GET `/api/searches/capabilities`.
Add the literal `SearchEndpoints.Capabilities` and mediated GET in `Api/Endpoints/Searches.cs`.
Keep the existing by-ID route; its BFF match is GUID-constrained.

Proposed `SourceUsageOptions` in Application reads the `LeadGenSources` section;
`ConfigureApplication.AddApplication` registers `SourceUsageOptions.Read(configuration)`
once as a singleton and registers `ISourceUsagePolicy`, following existing SearchOptions.
The policy returns effective capability values to the new query and existing `RunSearch`,
with no provider I/O. Resolve it only after layer registration completes, with no temporary
service provider. It does not capture a scoped caller/database in a singleton.
LG-014 extends that policy and DTO for website discovery rather than adding a second
availability endpoint. Auth errors retain the existing Result envelope conventions.

Add exactly GET `/api/searches/capabilities` to LG-006's proposed `ProxyRoutes`, cluster
`leadgensearch`, audience `lumini:leadgensearch`. No wildcard or internal policy route.
Web uses LG-007's SDK registration/session handler and a new pure `SearchCapabilitiesState`
helper. Proposed `ProviderAttribution` helper/component lives under `Searches/` and is
reused by LG-012/013. Proposed Web `ProviderNotices` options read public Terms/Privacy
URLs from normal client configuration; they contain no credentials.

## Domain

No aggregate, event, persistence column or migration. The new policy gates external
work; it changes neither stored Search identity nor permissions. Disabling live search
does not erase history, Leads or quota records. Keep LG-DEC-09/10/13 unchanged.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- GooglePlacesTextSearch_AttributionField_RequestsAndMapsEveryEntry (R3)
- GooglePlacesTextSearch_AttributionAbsent_SetsCheckedEmptyCollection (R3)
- GooglePlacesTextSearch_AttributionStrings_PreservesWithoutHtmlInterpretation (R3,R5)

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- SourceUsagePolicy_MissingOrDisabledSettings_DisablesEffectiveCapabilities (R1,R2,R8)
- RunSearch_ProviderDisabled_RefusesBeforeQuotaOrSourceCalls (R2)
- GetSearchCapabilities_EnabledPolicy_ReturnsEffectivePublicFlagsOnly (R2)
- RunSearch_RankedOrDuplicateBusinesses_PreservesAcceptedRowAttributions (R3)

`Kmg.Lumini.LeadGen.Web.UnitTests` (proposed in LG-006):

- SearchCapabilitiesState_MissingFailedOrStaleResponse_DoesNotEnableActions (R2,R8)
- ProviderAttribution_CheckedMetadata_SelectsGoogleAndAssociatedProviderCredits (R4,R5)
- ProviderAttribution_UnsafeUri_KeepsPlainProviderNameWithoutLink (R5)
- ProviderAttribution_NullMetadataOrNamelessEntry_UsesReferenceFallback (R5,R8)
- ProviderAttribution_UserOrWebsiteContent_DoesNotClaimGoogleProvenance (R6)
- SearchCapabilitiesState_ContextInvalidated_ClearsLiveCreditsAndFlags (R2,R6)
- SearchCapabilitiesState_DisplayCapabilityOrNoticesRevoked_DropsLiveCardsAndDiscovery (R2,R6,R7)
- ProviderNotices_MissingInvalidOrInsecureDeploymentUrl_DisablesProviderPresentation (R7)

`Kmg.Lumini.LeadGen.Bff.UnitTests`:

- ProxyRoutes_Capabilities_OnlyExactGetReplacesBearerAndForwards (R2,R8)

Tests use scripted adapters and pure presentation decisions, not a Razor test harness.
At implementation, browser-check official asset size/contrast/spacing, mobile text fallback,
row association after sorting/expansion, public notice access without sign-in, disabled
features, reference-only fallback, and zero provider-content persistence (R1-R8).

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: additive attribution/capability contracts and compatibility.
- `05-BFF-Topology.md`: exact route, notices and attribution containers.
- `08-Testing-Strategy.md`: adapter and pure attribution-policy cases.
- `11-Authentication-and-Authorization.md`: active-organization capabilities query and unchanged source-read rules.

## Plan

Implement after LG-006/007 and the existing LG-005 backend. Establish the additive
SDK/policy types, then parallelize the provider/API path, exact BFF proxy and pure Web
presentation helpers; integrate Web last. Null attribution remains distinguishable from
checked-empty, and capability/notices failures retain reference-only operation.

SDK impact: additive init metadata, capabilities DTO/query and ISearchApi GET; preserve
constructors and default missing flags to false. No migration. Deploy enriched API before
Web, with source switches false until the consuming Web and valid public notices are
deployed and permitted use is recorded. Actual legal text/URLs are operator inputs.
Independent spec/technical review is recorded below; this spec is ready for code
after its declared predecessors. Runtime/deployment checks remain implementation gates.

Each task builds and runs its assigned tests plus RepoLint. Implementation browser review
checks official local asset sizing/spacing, per-row credit, notices without sign-in,
mixed fallback rows and capability revocation; no paid provider request is needed.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

No blocking, major or minor finding remained for this spec.

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1 - Wave 2: 2, 3, 4 - Wave 3: 5.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Add source policy and compatible attribution/capability contracts.**
  Add PlaceAttributionDto, nullable FoundBusinessDto init metadata, SearchCapabilitiesDto/query and ISearchApi/route constant. Add Application SourceUsageOptions/ISourceUsagePolicy and register its default-false implementation once in ConfigureApplication. Keep the policy independent of scoped caller/database state.
  Tests shipped:
  - `SourceUsagePolicy_MissingOrDisabledSettings_DisablesEffectiveCapabilities`
  Depends on: none

- [x] 2. **Enforce source capability and preserve attribution through API results.**
  Extend GooglePlacesTextSearch field mask/parsing and RunSearch gating before quota/source I/O; add the authorized capabilities query handler and mediated GET in Api/Endpoints/Searches.cs. Update affected existing handler test setup for the policy dependency and cover rank/dedup metadata preservation.
  Tests shipped:
  - `GooglePlacesTextSearch_AttributionField_RequestsAndMapsEveryEntry`
  - `GooglePlacesTextSearch_AttributionAbsent_SetsCheckedEmptyCollection`
  - `GooglePlacesTextSearch_AttributionStrings_PreservesWithoutHtmlInterpretation`
  - `RunSearch_ProviderDisabled_RefusesBeforeQuotaOrSourceCalls`
  - `GetSearchCapabilities_EnabledPolicy_ReturnsEffectivePublicFlagsOnly`
  - `RunSearch_RankedOrDuplicateBusinesses_PreservesAcceptedRowAttributions`
  Depends on: 1

- [x] 3. **Allow the exact capabilities GET at the BFF.**
  Add only GET /api/searches/capabilities and its bearer/audience route test to the existing BFF allowlist; retain GUID constraints for by-ID matches.
  Tests shipped:
  - `ProxyRoutes_Capabilities_OnlyExactGetReplacesBearerAndForwards`
  Depends on: 1

- [x] 4. **Implement safe attribution, notices and capability view decisions.**
  Add Web SearchCapabilitiesState, ProviderNotices validation and ProviderAttribution pure helpers with generation invalidation, safe URI/text rules and fallback decisions. Ship pure tests for invalid/missing metadata and revocation, independent of the Razor integration task.
  Tests shipped:
  - `SearchCapabilitiesState_MissingFailedOrStaleResponse_DoesNotEnableActions`
  - `ProviderAttribution_CheckedMetadata_SelectsGoogleAndAssociatedProviderCredits`
  - `ProviderAttribution_UnsafeUri_KeepsPlainProviderNameWithoutLink`
  - `ProviderAttribution_NullMetadataOrNamelessEntry_UsesReferenceFallback`
  - `ProviderAttribution_UserOrWebsiteContent_DoesNotClaimGoogleProvenance`
  - `SearchCapabilitiesState_ContextInvalidated_ClearsLiveCreditsAndFlags`
  - `SearchCapabilitiesState_DisplayCapabilityOrNoticesRevoked_DropsLiveCardsAndDiscovery`
  - `ProviderNotices_MissingInvalidOrInsecureDeploymentUrl_DisablesProviderPresentation`
  Depends on: 1

- [x] 5. **Render credited live rows and public notice links.**
  Add locally served official attribution asset/component and wire task 4 helpers into SearchDetail, Search run entry, account/public shell and configured notices. Keep per-row credit association, reference fallback and transient lifetime; apply any already-present detail/discovery invalidation hooks without inventing a dependency on later slices.
  Validation: build affected projects and run their existing regression tests.
  Depends on: 2, 3, 4

## Review

Review: security-reviewer round 1 PASS, no findings. Not otherwise reviewed: review=none (owner's default).

Residual / follow-up:

- The browser checks listed in Acceptance (official asset size and contrast, mobile text fallback, per-row association after sorting/expansion, public notices without sign-in, disabled features, revocation) were not run; recorded in `docs/Architecture/05-BFF-Topology.md` as not yet verified.
- The `SearchResults` / `LeadDetailState` doc remarks that say "until LG-011" are stale.

## Open questions

- Source-use gate? Continue development with per-capability enablement, disable/replace when not permitted - decided by owner, LG-DEC-16; Ukraine billing uses non-EEA terms.
- Credit presentation? Official local Google Maps asset plus returned provider notices, separate from independent content - provider documentation below; product-owner confirms shared presentation scope.
- Compatibility and policy composition? Nullable init metadata, fail-closed flags and one Application-owned options binding - confirmed by tech-lead; preserve constructors and detect legacy producers.
- Before enabling provider features: deployment owner records applicability of directory/advertising and search-result-integrity restrictions for the actual LeadGen path; this is not a Draft/Accepted gate or a blanket written-approval requirement.
- Before enabling provider presentation: supply operator-specific public Terms/Privacy URLs and verify their content; no unknown legal identity or policy text is invented here.

Primary sources checked 2026-11-03 (verify again when enabling):
[Places policies and attribution](https://developers.google.com/maps/documentation/places/web-service/policies),
[Place Attribution](https://developers.google.com/maps/documentation/places/web-service/reference/rest/v1/places#Attribution),
[Text Search fields](https://developers.google.com/maps/documentation/places/web-service/text-search#fieldmask),
[non-EEA terms, sections 3.2.2 and 3.2.3](https://cloud.google.com/maps-platform/terms).
