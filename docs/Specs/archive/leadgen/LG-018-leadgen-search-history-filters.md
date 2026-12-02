# LG-018 - LeadGen search history filters

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch.Sdk, LeadGenSearch.Application, LeadGen.Web
- **Depends on:** Implemented LG-005; LG-006, LG-007 for pages; LG-010 for rerun integration checks
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 2: extends an SDK query and carries its filter semantics from server to Web.

## Problem

`Searches/Queries/GetSearchesQuery.cs` has Skip/Take only. Application
`Searches/GetAll.cs` scopes to the active organization, sorts StartedAt descending
then Id, and pages. LG-007 supplies history pages but no search-history filters.
Finding a previous partial run currently requires paging through unrelated runs.
LG-009 already specifies the saved-Lead status filter; this change does not duplicate it.

Product basis: MVP-09, FR-HISTORY-01 and UF-06. History filtering is a proposed
usability extension to those requirements, not a previously approved Must feature.

## Outcome

1. **R1 - Scope and order.** Filter only stored Searches of the active organization
   itself, under the existing Search Read permission. Apply organization scope and
   filters before Count/Skip/Take; retain StartedAt descending then Id ordering.
   Never aggregate descendants or accept an organization selector.
2. **R2 - Status.** Offer All statuses, Completed, Partial and Failed, matching
   `Sdk/Searches/SearchStatus`. Null means All; undefined numeric enum values are
   400 validation failures. Do not add queued/running persisted statuses to a backend
   that writes terminal Search records only.
3. **R3 - Text.** Offer one Query or location filter. Trim it; null/empty means no
   text filter; length above 200 characters is a validation failure. Match a literal
   case-insensitive substring of stored Query OR Location; no regex, wildcard syntax,
   provider request, note search, business-name search or external geocoding.
   Use parameterized query translation and literal treatment of `%`, `_` and `\\`.
   Case folding follows database/provider behavior; no accent/transliteration promise.
4. **R4 - Composition.** Status AND text combine; within text, Query OR Location
   combine. Return filtered TotalCount with the existing DTO/page envelope. Existing
   callers omitting fields receive unchanged valid-page results. Validate Skip >= 0
   and Take > 0 before executing a query; the current handler and
   shared pagination helper do not validate them. Keep default Take = 50.
   Unknown query members never broaden organization scope.
5. **R5 - UI.** Add labeled status/text inputs, Apply filters and Clear filters to
   `/searches`. Filter changes take effect only on Apply; Clear applies defaults.
   Each application resets Skip to zero. Page navigation retains applied filters.
   An unfiltered empty page says No searches yet; zero matches with any applied
   filter says No searches match these filters and offers Clear filters. Do not fetch
   a second unfiltered count to distinguish them. Detail links open the entity page.
6. **R6 - State.** Store filters in view memory only, not URL or local/session storage.
   Retain them only while the list remains mounted; every remount/reload starts
   defaults. No navigation cache is required. Organization switch, sign-out or lost
   Read clears filters, results and pending requests. Ignore stale generations so
   an older response cannot overwrite newer filters or another organization.
7. **R7 - Failures and integration.** Failed Apply shows a retryable error, preserving
   input and applied intent, without presenting old rows as a successful filtered
   result. Retry is GET only. Use LG-006 session handling and envelope semantics.
   Opening detail/rerun does not rerun a search automatically; clearing filters never
   issues a provider call. Buttons/status/error messages work by keyboard and text.

## Out of scope

Date ranges, business-content filters, exports, saved filter presets, tags, Lead
filters, persistent full-text indexes and changes to Search retention. Performance
indexing requires measured need and a separate persistence change, not an invented
catalog of stored provider content.

## Contracts

- Add optional `SearchStatus? Status` and `string? Text` to existing
  `GetSearchesQuery`; GET `/api/searches` and its `ISearchApi.GetListAsync` remain
  unchanged. Add explicit filter and paging guards to `Application/Searches/GetAll.cs`
  using `ArgumentException` (400 in `ResponseDecorator`); there is no existing
  Search-list validator to extend. Validate trimmed text length, never truncate it.
- Keep `SearchSummaryDto` and `PaginatedList<SearchSummaryDto>` unchanged. Apply
  predicates in `Searches/GetAll.cs`, using a tested relational translation for
  literal case-insensitive matching. Domain-to-SDK enum mapping stays explicit.
  Follow `Access.Application/Users/SearchReachableOrganizations.cs`: lower the
  trimmed term once, then use `Query.ToLower().Contains(lowered)` OR the equivalent
  Location expression. Keep it in IQueryable before count/paging; no client-side
  materialization or Npgsql-specific API in Application. Let the provider escape
  Contains parameters; do not pre-escape wildcard characters a second time.
- The BFF's existing exact GET route suffices; no new proxy route or wider matching.
- Proposed Web helper `SearchHistoryFilterState` separates edit/apply values and
  request generation; wire to LG-007's implemented list when it exists.

## Domain

No aggregate, event, migration, new stored fields or retention changes. Read existing
query/location metadata only. No provider-content hydration from references.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `GetSearches_Filters_AlwaysNarrowsToActiveOrganization` (R1)
- `GetSearches_StatusFilter_ReturnsMatchingTerminalRuns` (R2)
- `GetSearches_UndefinedStatusOrLongText_ReturnsValidationFailure` (R2-R3)
- `GetSearches_InvalidPaging_RefusesBeforeQueryExecution` (R4)
- `GetSearches_WhitespaceText_PreservesUnfilteredBehavior` (R3-R4)
- `GetSearches_TextFilter_MatchesQueryOrLocationAsLiteralSubstring` (R3)
- `GetSearches_CombinedFilters_CountsBeforePagingInStableOrder` (R1, R4)
- `GetSearches_OmittedFilters_PreservesExistingContractBehavior` (R4)

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `HistoryFilters_EditThenApply_ResetsPagingOnlyWhenApplied` (R5)
- `HistoryFilters_ClearOrPage_KeepsCorrectAppliedIntent` (R5)
- `HistoryFilters_NoMatches_DistinguishesEmptyHistory` (R5)
- `HistoryFilters_ContextChangeOrLateResponse_DiscardsStaleRows` (R6)
- `HistoryFilters_FailedApply_PreservesInputWithoutClaimingSuccess` (R7)
- `HistoryFilters_DetailAndRerunNavigation_DoesNotSubmitSearch` (R7)

Disposable PostgreSQL verification must prove actual query translation for `%`, `_`,
backslash, mixed case, Unicode text, combined predicates and filtered counts. In-memory
LINQ tests alone do not prove SQL semantics. Browser check covers labels, keyboard,
empty/error states and page changes; it makes no new throughput target.

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: optional query fields and literal matching contract.
- `09-Persistence-and-CQRS.md`: predicates, ordering and count-before-paging.
- `05-BFF-Topology.md`: history filter state lifetime and UI behavior.

## Plan

Implement the additive SDK fields and handler predicates together, then the Web
list integration. Keep domain/SDK enum conversion explicit. Reuse the provider-independent
lower/Contains precedent in Access; no new provider dependency, index or migration.
The unknown real history volume is not replaced by a fabricated performance promise:
record representative row counts and query plans/duration during relational verification.

Build changed projects, run assigned unit tests and RepoLint per task. At final review,
run the Acceptance PostgreSQL literal-character/count checks and the browser list
matrix; in-memory LINQ is insufficient. These checks do not depend on LG-020 being
implemented. Deploy the additive backend before exposing Web filter controls; the
existing exact BFF route needs no change.

### Pre-code review (2026-11-04)

Independent spec-reviewer: ready for planning, no verified findings. Product-owner
confirmed the narrow history extension (LG-DEC-22). Main-agent verification removed
the unsupported existing-validator claim and specified explicit input guards.
Tech-lead identified Access.Application/Users/SearchReachableOrganizations.cs as
the existing lower/Contains translation precedent. Database semantics and performance
remain execution checks, not claims made by this plan.

Final independent plan-audit: ready; every named Acceptance case has one task owner.

## Tasks

Wave 1: 1 - Wave 2: 2

- [x] 1. **Add and enforce Search history filters in the published query.**
  Add optional SDK Status/Text, guard enum/trimmed length/Skip/Take with ArgumentException, then compose scoped status and literal text predicates before ordering/count/paging in GetAll. Keep DTOs and omitted-field valid requests compatible. Published SDK addition; no migration.
  Tests/cases shipped:
  - `GetSearches_Filters_AlwaysNarrowsToActiveOrganization`
  - `GetSearches_StatusFilter_ReturnsMatchingTerminalRuns`
  - `GetSearches_UndefinedStatusOrLongText_ReturnsValidationFailure`
  - `GetSearches_InvalidPaging_RefusesBeforeQueryExecution`
  - `GetSearches_WhitespaceText_PreservesUnfilteredBehavior`
  - `GetSearches_TextFilter_MatchesQueryOrLocationAsLiteralSubstring`
  - `GetSearches_CombinedFilters_CountsBeforePagingInStableOrder`
  - `GetSearches_OmittedFilters_PreservesExistingContractBehavior`
  Depends on: none

- [x] 2. **Integrate explicit filters into Search history.**
  Add SearchHistoryFilterState and extend LG-007's SearchHistory/Pages/Searches.razor using task 1's SDK fields. Keep edit/applied intent separate, preserve it across page requests, clear it on invalidation and discard stale rows/errors. Keep detail/rerun navigation explicit. Update listed architecture sections and index at close-out.
  Tests/cases shipped:
  - `HistoryFilters_EditThenApply_ResetsPagingOnlyWhenApplied`
  - `HistoryFilters_ClearOrPage_KeepsCorrectAppliedIntent`
  - `HistoryFilters_NoMatches_DistinguishesEmptyHistory`
  - `HistoryFilters_ContextChangeOrLateResponse_DiscardsStaleRows`
  - `HistoryFilters_FailedApply_PreservesInputWithoutClaimingSuccess`
  - `HistoryFilters_DetailAndRerunNavigation_DoesNotSubmitSearch`
  Depends on: 1

## Review

Independent pre-code review is recorded under Plan.

Implementation review (2026-11-07, review=none, the owner's default): only
`security-reviewer` ran, selected because the range changes an organization-scoped query.
Round 1 verdict PASS, no findings (static review; authorization attribute, scope before
filters, parameterized Contains, Enum.IsDefined before the cast, escaped Blazor binding,
memory-only state, fixed error text). No round 2.

Integrator notes: task 1 also updated two LeadGen.Web tests that pin
`GetSearchesQuery`'s property names (now Skip, Take, Status, Text). Task 2 kept LG-007's
existing unfiltered empty text ("No searches have been run in this organization yet.")
in place of R5's shorter "No searches yet"; same meaning, no copy change in this spec.

Residuals: the Acceptance relational verification against a disposable PostgreSQL and
the browser check were not executed; both are recorded as "not yet verified (LG-018)" in
`09-Persistence-and-CQRS.md` and `05-BFF-Topology.md`.

## Open questions

- Filter scope/interaction? Confirmed default by product-owner, 2026-11-04,
  LG-DEC-22: terminal status plus literal text, explicit Apply and memory-only state.
- SQL/volume? Tech-lead, 2026-11-04: reuse Access lower/Contains, validate paging;
  measure real row counts/plans during verification, with no invented volume promise.
