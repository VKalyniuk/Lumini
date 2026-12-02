# LG-013 - LeadGen business result details

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** LG-007, LG-009, LG-010, LG-011, LG-012 (implementation sequence for full integration acceptance)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 1: an inline view over existing live Search DTOs adds no entity, API, permission,
persistence shape or deployment setting.

## Problem

FR-BUSINESS-01..04 require a readable business card. LG-007 only specifies live rows;
LG-009's Lead detail intentionally shows references and triage, not stored company data.
`FoundBusinessDto` already carries the received business fields, while reopening a
`SearchDto` yields references only. Adding a permanent Business URL would imply content
availability and a catalog that neither the code nor LG-008 supplies.

## Outcome

1. **R1 - Entry.** Each displayable live row has an accessible View business toggle inside
   `/searches/{id}`. Expand one inline section at a time, identified by original result
   Rank, without navigating or creating a Business list/entity URL. Search Read suffices.
   Missing live content or LG-011's reference fallback has no provider-details expansion.
2. **R2 - Fields.** Show the received name, category, address, phone, website, Maps link,
   rating, review count and business status. Label null/blank optional values Not supplied
   by source. Zero reviews is shown as zero; a missing rating is not zero stars. Do not
   invent categories, split addresses, verify a phone, infer closed status from no website
   or turn provider values into user-editable fields.
3. **R3 - Links and credit.** Use LG-007's plain-text/absolute HTTP(S)/new-tab link rules
   and LG-011's attribution helper in the expanded content container. Unsafe supplied
   URLs remain non-clickable source text and get an unavailable-link explanation. No
   raw provider HTML, embedded site, map, social widget, remote image or third-party script.
4. **R4 - Provenance.** Identify Google Maps as provider and show the Search's FinishedAt
   as the run completion time only when authorized metadata is available. It is neither
   a per-field verification time nor a claim of current freshness. If metadata GET fails,
   keep the live card with time unavailable and LG-007's retry state. Label social
   discovery Not checked until LG-015 supplies its separate state; absent source fields
   are not failed checks.
5. **R5 - Lifetime.** Expanding/collapsing or switching rows stays within LG-007's current
   live Search lifetime and preserves LG-012 filters and LG-009 selection. If filtering
   hides the expanded row, close its section without changing selected references. Opening
   another Search, leaving detail, refresh, new tab, sign-out, permission invalidation or
   organization switch clears live cards by LG-007. URLs contain no business content;
   no automatic source fetch restores it.
6. **R6 - History.** A reference-only historical row explains that the stored record
   contains a reference, and offers its safe Maps link. Offer LG-010's explicit Rerun only
   where Search Write allows it and that slice is present; there is no automatic rerun,
   implicit Place Details call or false Not found claim for unavailable company content.
7. **R7 - Saving.** When LG-009 is present, the expanded business offers the same Save as
   lead entry and permissions as its row, using Search ID and original Rank only. No
   name/contact/website/attribution/social data is copied into a Lead or note. Discovery
   loading/failure and optional missing fields never disable otherwise permitted saving.
   Navigating to Lead creation ends the live Search view under LG-007; retain its departure
   explanation rather than retaining provider content across entity pages.
8. **R8 - Accessible presentation.** Use a button with expanded state and controlled
   section identity. The section has a business heading, a labeled definition list and
   Close control. Closing with focus inside returns focus to its row toggle; opening
   another row moves focus only by explicit activation. Preserve responsive English
   layout, distinguish status by text and keep URLs/names wrapped without horizontal
   overflow. LG-015 adds discovery within this section, not another Business route.

## Out of scope

- Persisted Business aggregate/catalog, standalone business route, editing company data.
- Re-fetch/history restoration, provider photos/review text, maps, enrichment execution.
- Full verification/completeness scoring, saved-Lead content enrichment and export.

## Contracts

No SDK/API/DB changes. Extend LG-007's proposed `Pages/SearchDetail.razor` with proposed
`Searches/BusinessResultDetails.razor` and pure `BusinessResultDetailsState` helper.
Read fields from `FoundBusinessDto`, metadata from the existing authorized `SearchDto`,
and credit from LG-011's additive attribution metadata. A missing metadata response
does not make a live business reference a new stored identity.

The helper uses Search ID plus Rank, never name or rendered row index. LG-012 notifies
it when its expanded row leaves the visible set. Open/close does not touch navigation
history or change `SearchRunState` ownership. LG-015 can subscribe to row-close/context
invalidation to cancel its own transient operation.

## Domain

No aggregate, event or migration. A live business presentation is not the conceptual
Business catalog in product document 04. LG-008's identity remains content-free, Search
history remains immutable, and LG-DEC-09/10/13 continue to govern retention.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- BusinessResultDetailsState_LiveOrReferenceRow_OffersOnlyValidExpansion (R1)
- BusinessResultDetailsState_SecondRowOpened_ClosesFirstByOriginalRank (R1,R5)
- BusinessResultDetails_OptionalFieldsAndZeroReviews_DoesNotInventValues (R2)
- BusinessResultDetails_UnsafeLinksAndAttribution_UsesSharedSafePresentation (R3)
- BusinessResultDetails_MetadataAvailableOrFailed_SeparatesRunTimeFromVerification (R4)
- BusinessResultDetails_NoDiscoveryResult_ShowsNotChecked (R4)
- BusinessResultDetailsState_CloseOrFilterHide_PreservesSelectionAndFilters (R5)
- BusinessResultDetailsState_DepartureReloadOrContextChange_DropsLiveContent (R5)
- BusinessResultDetails_ReferenceHistory_OffersMapsAndOnlyExplicitAuthorizedRerun (R6)
- BusinessResultDetails_SaveEntry_UsesOnlyAuthorizedSearchRankProof (R7)
- BusinessResultDetails_DiscoveryPendingFailedOrMissingContacts_DoesNotBlockSave (R7)
- BusinessResultDetailsState_OpenAndClose_ExposesStableSectionAndFocusTarget (R8)

Use pure presentation helpers and scripted SDK responses. At implementation,
browser-check keyboard expansion/Close focus, filtering an open row, long/malicious
strings, mobile layout, attribution, metadata failure, reload/reference fallback,
and save navigation's live-data departure explanation (R1-R8).

## Architecture docs at merge

- `05-BFF-Topology.md`: inline live business view, link/credit reuse and state lifetime.
- `08-Testing-Strategy.md`: business presentation/expansion cases.
- `09-Persistence-and-CQRS.md`: no persistent Business content or history re-fetch.

## Plan

Implement after LG-007/009/010/011/012 so every assigned save, rerun and filter
integration case ships in this spec. Runtime controls remain permission/capability
conditional; expansion itself requires no transformation capability. The helper,
component and its SearchDetail caller form one bounded commit, not separate starts.

No new entity route, SDK/API, migration or deployment order. Independent spec/technical
review is complete (recorded below). Build Web, run assigned tests and RepoLint; complete
the keyboard/focus/mobile and malformed-string browser checks in Acceptance during
implementation review. Keep all provider fields inside LG-011 display eligibility.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| PA-4 | plan-audit | Schedule after LG-009/010/012 so every save/rerun/filter integration test ships; runtime controls remain conditional on permissions/capabilities. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Add accessible transient inline business details.**
  Add BusinessResultDetailsState and BusinessResultDetails.razor in Searches and wire SearchDetail by original rank. Reuse safe links/credit, distinguish run completion from verification, preserve null/zero meanings and close focus. Integrate the predecessor filter-hide, save and rerun hooks; leaving detail clears provider data and no discovery result means Not checked.
  Tests shipped:
  - `BusinessResultDetailsState_LiveOrReferenceRow_OffersOnlyValidExpansion`
  - `BusinessResultDetailsState_SecondRowOpened_ClosesFirstByOriginalRank`
  - `BusinessResultDetails_OptionalFieldsAndZeroReviews_DoesNotInventValues`
  - `BusinessResultDetails_UnsafeLinksAndAttribution_UsesSharedSafePresentation`
  - `BusinessResultDetails_MetadataAvailableOrFailed_SeparatesRunTimeFromVerification`
  - `BusinessResultDetails_NoDiscoveryResult_ShowsNotChecked`
  - `BusinessResultDetailsState_CloseOrFilterHide_PreservesSelectionAndFilters`
  - `BusinessResultDetailsState_DepartureReloadOrContextChange_DropsLiveContent`
  - `BusinessResultDetails_ReferenceHistory_OffersMapsAndOnlyExplicitAuthorizedRerun`
  - `BusinessResultDetails_SaveEntry_UsesOnlyAuthorizedSearchRankProof`
  - `BusinessResultDetails_DiscoveryPendingFailedOrMissingContacts_DoesNotBlockSave`
  - `BusinessResultDetailsState_OpenAndClose_ExposesStableSectionAndFocusTarget`
  Depends on: none

## Review

Not reviewed: review=none (owner's default); security-reviewer not selected (range touches only LeadGen.Web UI). The browser checks named in Acceptance (keyboard expansion and Close focus, filtering an open row, malformed strings, mobile layout, attribution, metadata failure, reload fallback, save navigation) were not run; unit tests only.

## Open questions

- Detail location/lifetime? Inline expansion within the Search, preserving local controls and clearing on departure - default proposed by product-owner, LG-DEC-18; no new entity/catalog promise.
- Time label? Authorized Search FinishedAt is run completion, never per-field verification - default proposed by product-owner; current contracts have no per-field observation timestamps.
- Provider availability? Reuse LG-011 credit/fallback and LG-DEC-16 conditional enablement; this spec grants no extra storage or display permission.
