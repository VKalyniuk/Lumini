# LG-012 - LeadGen live result filters and sorting

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** LG-007, LG-009, LG-011
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 1: deterministic projections over the existing live DTOs add no endpoint, SDK
change, persistence shape, authorization policy or deployment setting.

## Problem

FR-RESULTS-03/04 and MVP-05 require filters and sorting. LG-007 explicitly defers them,
and LG-009 introduces selection by stored rank without defining filtered views.
`FoundBusinessDto` already contains the required name/address/contact/rating fields;
historical `SearchResultRefDto` does not. The current Web is still a placeholder;
the Search components named below are proposed by LG-007, not implemented today.

## Outcome

1. **R1 - Availability.** Offer local transformations only on a currently authorized
   live response when LG-011's effective `CanTransformLiveResults` is true. Missing,
   failed or disabled capability leaves source-rank display available under its own
   display rules, with an explanation instead of filter/sort controls. Reference-only
   history has no business-field controls. LG-DEC-16 does not establish permission to
   alter Google's results; enabling this capability requires the actual path be permitted.
   Only rows eligible for provider-content display under LG-011 enter business-field
   filters/sorts. Keep reference-only fallback rows in a separate original-rank section,
   selectable through stored proof; never use their suppressed fields in predicates,
   sort keys, control availability or labels. Report received, displayable and fallback
   counts separately; the filtered visible count applies to displayable rows only.
2. **R2 - Text.** Add independent Name and Address contains filters, trimmed and compared
   using `OrdinalIgnoreCase`, without culture-dependent or accent normalization. Empty
   text matches all rows. Null address cannot match a nonempty address filter. Fields
   remain provider text; no geocoding, category taxonomy or regional inference.
3. **R3 - Contacts.** Website and Phone each offer Any, Available and Not supplied.
   Available means a non-whitespace DTO value, not a successful website/phone check.
   Invalid nonempty website text still counts as supplied but is not a working link
   under LG-007. Explain Not supplied as missing from this response, never absence of
   the contact in the real world. Social filters wait for LG-015's explicit state model.
4. **R4 - Rating.** Optional minimum rating accepts decimal 1.0 through 5.0, inclusive;
   blank removes it. Invalid text/range displays validation and retains the last valid
   projection, without issuing a request. A set minimum excludes null ratings. Enable
   this control only if at least one live row has a rating; combine every filter with AND.
5. **R5 - Ordering.** Default is original Rank ascending. Offer Name ascending/descending;
   Rating descending and Review count descending only when that field has a value in
   the unfiltered response. Use ordinal case-insensitive name comparison. Missing values
   always sort after present values, including descending order. Every tie uses original
   Rank ascending. Zero reviews is a value, not missing. Show that an alternate ordering
   is the user's view; never call it Google's ranking.
6. **R6 - Projection.** Filter/sort produce a separate view without mutating DTOs,
   original ranks, the source response, Search.ResultCount or history metadata. Show
   visible count of received count, preserving completed/partial/failed messages and
   LG-011 attribution for each visible business. Zero matches differs from an empty
   provider response and offers Reset filters. Reset clears all filters and restores
   source rank; there is no provider call, rerun, save or export.
7. **R7 - Selection.** With LG-009 present, keys are Search ID plus persisted Rank, never
   display position. Filtering/sorting preserves selected references, including hidden
   ones; show total selected and hidden-selected count. Select all selects visible rows;
   Clear visible selection removes only visible selections. Its checkbox is checked/
   mixed/unchecked from visible rows and disabled when none are visible. Bulk confirmation
   explicitly counts all selected references, including hidden ones; dispatch stays in
   original-rank order under LG-009. A different Search/context clears selection.
   Here visible includes displayed fallback references as well as filtered business rows;
   fallback references have no business-field filter controls of their own.
8. **R8 - Lifetime and accessibility.** Keep controls and projections only in the current
   Search detail's memory. Clear on the invalidations in LG-007; opening/closing LG-013
   inline details is not a departure. No content/filter text in URLs, browser storage,
   logs or analytics. Use labeled keyboard-accessible controls, textual counts/status
   announcements and existing responsive English shell; changing a filter does not
   steal focus or automatically open a business.

## Out of scope

- Server filtering, historical provider-content queries, search-history/Lead-list filters.
- Category/geographic resolution, fuzzy search, scoring, new provider fields or requests.
- Social-link filtering before LG-015, persistence, export and changed save semantics.
- Pagination for the at-most-60 live rows; do not claim FR-RESULTS-06 is implemented.

## Contracts

No SDK/wire changes. Add pure proposed Web helpers under `Searches/`:
`SearchResultFilters` (values/validation), `SearchResultSort` (defined modes),
`SearchResultView` (projection/counts), using the existing `FoundBusinessDto` fields.
Extend LG-007's proposed `Pages/SearchDetail.razor` and LG-009's proposed
`Leads/LeadSelection` by stable Search/rank keys. Keep capability loading in LG-011's
`SearchCapabilitiesState`, not another SDK registration or authorization mechanism.

The view accepts immutable original rows, LG-011 display eligibility and validated filter/sort values. Recompute
locally on valid input; a capability refresh that disables transforms resets the view
to source rank and clears filters, without clearing the valid original live response.

## Domain

No domain change, event, migration or data update. Original stored Search and result
proof remain immutable. A hidden selected business is still saved through LG-008's
authorized stored proof; a projection never authorizes or changes a target organization.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- SearchResultView_HistoryOrUnavailableCapability_OffersNoTransforms (R1)
- SearchResultView_MixedCreditedAndFallbackRows_DoesNotProjectSuppressedFields (R1,R6,R7)
- SearchResultFilters_TextAndNullAddress_UsesTrimmedOrdinalContains (R2)
- SearchResultFilters_ContactPresence_DistinguishesSuppliedFromVerified (R3)
- SearchResultFilters_RatingBoundaryInvalidOrMissing_UsesLastValidPredicate (R4)
- SearchResultView_CombinedFilters_UsesAndWithoutNetworkCalls (R2,R3,R4,R6)
- SearchResultView_AllSortModes_OrdersMissingLastAndTiesByOriginalRank (R5)
- SearchResultView_ZeroReviewsOrAbsentFields_ChoosesAvailableSortOptions (R4,R5)
- SearchResultView_FilteredOrReset_PreservesRowsCountsRanksAndAttributions (R6)
- SearchResultView_ZeroMatchesOrEmptyResponse_ExposesDifferentStates (R6)
- LeadSelection_FilterSortAndVisibleToggle_PreservesHiddenStableReferences (R7)
- LeadSelection_FilteredBatchConfirmation_IncludesHiddenCountAndOriginalOrder (R7)
- SearchResultView_SearchOrContextChanges_ClearsTransientProjection (R7,R8)
- SearchResultView_CapabilityRevoked_RestoresOriginalRankWithoutAnotherRun (R1,R6)
- SearchResultView_InlineDetailsToggle_PreservesControlsAndSelection (R8)

At implementation, browser-check mixed selection, keyboard filters, rating validation,
visible/received counts, announcements, focus, responsive controls and attribution after
each ordering/filter change (R1-R8). No Razor snapshot/component-test framework is added.

## Architecture docs at merge

- `05-BFF-Topology.md`: local Search-result projection and stable selection behavior.
- `08-Testing-Strategy.md`: pure filter/order/selection cases.
- `09-Persistence-and-CQRS.md`: history remains reference-only; views never mutate results.

## Plan

Implement after LG-007/009/011, completing both projection and selection acceptance; LG-013 is optional and consumes the stable expanded-row visibility signal
when it lands. Build filters/sort/projection and integrate controls/selection as one
commit so helper and its only caller are not artificial sequential tasks. Exclude
suppressed provider fields even when reference fallback rows remain selectable.

No SDK, API, migration or rollout order change. Independent spec/technical review is complete (recorded below). Build Web, run every assigned case and RepoLint; implementation
browser checks cover keyboard controls, rating validation, visible/hidden counts and
credit association. Transform availability remains conditional on permitted deployed use.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| TL-3 | tech-lead | Require LG-009 for the assigned selection acceptance. The inline-toggle test covers a pure preservation seam without requiring future LG-013 components. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1 - Wave 2: 2.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Add deterministic live-result filters and projection controls.**
  Add SearchResultFilters, SearchResultSort and SearchResultView; integrate SearchDetail controls/counts/announcements, checked eligibility and capability invalidation. Preserve original DTOs, ranks and fallback section; reset locally without network. Scope this unit to projection and its UI, leaving selection changes to task 2. The inline-toggle case tests the pure view-preservation signal; it does not depend on LG-013 components.
  Tests shipped:
  - `SearchResultView_HistoryOrUnavailableCapability_OffersNoTransforms`
  - `SearchResultView_MixedCreditedAndFallbackRows_DoesNotProjectSuppressedFields`
  - `SearchResultFilters_TextAndNullAddress_UsesTrimmedOrdinalContains`
  - `SearchResultFilters_ContactPresence_DistinguishesSuppliedFromVerified`
  - `SearchResultFilters_RatingBoundaryInvalidOrMissing_UsesLastValidPredicate`
  - `SearchResultView_CombinedFilters_UsesAndWithoutNetworkCalls`
  - `SearchResultView_AllSortModes_OrdersMissingLastAndTiesByOriginalRank`
  - `SearchResultView_ZeroReviewsOrAbsentFields_ChoosesAvailableSortOptions`
  - `SearchResultView_FilteredOrReset_PreservesRowsCountsRanksAndAttributions`
  - `SearchResultView_ZeroMatchesOrEmptyResponse_ExposesDifferentStates`
  - `SearchResultView_SearchOrContextChanges_ClearsTransientProjection`
  - `SearchResultView_CapabilityRevoked_RestoresOriginalRankWithoutAnotherRun`
  - `SearchResultView_InlineDetailsToggle_PreservesControlsAndSelection`
  Depends on: none

- [x] 2. **Preserve hidden stable selections in transformed results.**
  Extend LG-009 LeadSelection and SearchDetail batch/visible-toggle integration after task 1. Include displayed fallback references, hidden-selected totals and confirmation in original-rank order; inline details preserve filters/selection. LG-009 is a prerequisite for this spec.
  Tests shipped:
  - `LeadSelection_FilterSortAndVisibleToggle_PreservesHiddenStableReferences`
  - `LeadSelection_FilteredBatchConfirmation_IncludesHiddenCountAndOriginalOrder`
  Depends on: 1

## Review

Not reviewed: review=none (owner's default)

## Open questions

- Filter and selection scope? Live-only AND filters, stable rank identity, visible-row selection and explicit hidden-selected totals - default proposed by product-owner, LG-DEC-17; preserve LG-009 proof.
- Comparison/null handling? Ordinal comparisons, missing-last ordering and original-rank ties - confirmed by tech-lead; deterministic across browser cultures.
- Source permission? Inherit LG-011's capability-specific deployment gate; unavailable transformations are disabled rather than silently asserted permissible.
