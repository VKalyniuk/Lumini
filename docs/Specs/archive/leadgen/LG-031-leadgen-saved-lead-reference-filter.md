# LG-031 - LeadGen saved Lead reference filter

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch.Sdk, LeadGenSearch.Application, LeadGen.Web
- **Depends on:** Implemented LG-008; LG-009 for Web integration
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 2: an additive SDK query field carries filtering semantics across Application and Web.

## Problem

Actual `Sdk/Leads/Queries/GetLeadsQuery.cs` supports Skip, Take and Status only.
Actual `Application/Leads/GetAll.cs` joins BusinessIdentities, filters the active
organization and status, then orders/pages. LG-009's proposed Lead list shows reference
IDs but provides no way to locate a known saved reference without paging.
UF-05 and MVP-07 support this narrow usability extension; it is not business-name
search. Lead pages are still proposed LG-009 files, not current production components.

## Outcome

1. **R1 - Literal identity.** Add an optional exact source-place-ID filter. Trim
   surrounding whitespace from filter input; blank is absent. Compare the remaining
   string case-sensitively with stored SourcePlaceId, without changing stored identity.
   A filter is not a substring, regex, Maps URL parser or business-name query.
2. **R2 - Bounded input.** Reject normalized input longer than 256 UTF-16 code units
   with 400 before accessing queryables. This is a new query-input limit, not a storage
   invariant: BusinessIdentity.Create currently has no maximum length. Longer stored
   references remain reachable through the ordinary list/detail.
3. **R3 - Scope and composition.** Existing Lead Read applies; AND the reference
   predicate with active-organization and Status predicates before count and paging.
   Omitted input preserves results and CreatedAt-descending/Id-ascending order.
   No existence result or count from another organization is exposed.
4. **R4 - UI.** On LG-009's /leads add a labeled Reference ID input and Apply filters /
   Clear filters. Editing does not fetch. Apply validates and resets Skip to zero;
   Clear removes status/reference and resets Skip. Paging retains applied values.
   Zero matches offers Clear filters; unfiltered empty state retains LG-009's text.
5. **R5 - Lifetime and errors.** Keep draft/applied input in list memory until LG-033
   adds URL state. Reset on context/sign-out/Read loss and reject late request generations.
   Failed GET preserves input and retry intent, hides old successful rows for the new
   intent and never requests provider content. Retry is an explicit GET only.

## Out of scope

Tags, exports, CRM, notes/name search, source catalogs, provider-content fetching,
changes to LG-008 duplicate policy, bulk writes and new indexes.

## Contracts

Add `string? SourcePlaceId` to existing `GetLeadsQuery`. Existing
`ILeadApi.GetListAsync`, GET /api/leads, DTOs and BFF GET allowlist remain unchanged.
Application `Leads/GetAll.cs` validates once, then uses equality in the existing
BusinessIdentities join projection before ToPaginatedListAsync; never materialize
all rows to filter. PostgreSQL text equality must retain case. Existing paging/status
validation and permission attributes remain authoritative.
Proposed Web `Leads/LeadReferenceFilterState.cs` separates draft/applied input and
request generations; integrate LG-009's proposed `Pages/Leads.razor`.
Deploy backend support before Web controls so old servers cannot silently ignore filters.

## Domain

No aggregate, event, migration or stored-field change. Preserve exact stored identity
and reference-only retention in LG-DEC-09/13; trimming affects filter input only.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `GetLeads_ExactReference_TrimsInputAndPreservesCase` (R1)
- `GetLeads_ReferenceOverLimit_RejectsBeforeQueryAccess` (R2)
- `GetLeads_ReferenceWithStatus_CountsAndPagesOnlyActiveOrganization` (R3)
- `GetLeads_OmittedReference_PreservesExistingResultsAndOrder` (R3)

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `LeadReference_EditApplyClear_ResetsPagingOnlyOnApplication` (R4)
- `LeadReference_PageOrEmptyResult_PreservesFiltersAndOffersClear` (R4)
- `LeadReference_ContextChangeOrLateReply_DiscardsOldIntent` (R5)
- `LeadReference_FailedRead_PreservesInputForExplicitRetry` (R5)

Final review: disposable PostgreSQL verifies case-sensitive exact equality, whitespace
normalization, literal %, underscore and backslash, filtered count and paging.
Browser verifies labels, Apply/Clear, no-match and error states. These are review
checks, not extra implementation tasks or unit-test claims.

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: optional exact-reference input and query-only bound.
- `09-Persistence-and-CQRS.md`: predicate composition before count/paging.
- `05-BFF-Topology.md`: Lead list Apply/Clear and state lifetime.

## Plan

First ship additive query/handler and unit tests, retaining old-client behavior.
Then integrate the already-implemented LG-009 list using a pure state helper.
Build affected projects and run assigned tests and RepoLint per commit. At final
review run the relational and browser checks above. No migration; backend precedes Web.

## Tasks

Wave 1: 1. Wave 2: 2.

- [x] 1. Add exact-reference SDK input and handler predicate in GetLeadsQuery.cs / Leads/GetAll.cs; extend LeadQueriesTests.cs with `GetLeads_ExactReference_TrimsInputAndPreservesCase`, `GetLeads_ReferenceOverLimit_RejectsBeforeQueryAccess`, `GetLeads_ReferenceWithStatus_CountsAndPagesOnlyActiveOrganization`, `GetLeads_OmittedReference_PreservesExistingResultsAndOrder`. Published SDK: additive field; migration: none; deploy before task 2. Depends on: none
- [x] 2. Add LeadReferenceFilterState.cs and integrate Pages/Leads.razor; add LeadReferenceFilterStateTests.cs with `LeadReference_EditApplyClear_ResetsPagingOnlyOnApplication`, `LeadReference_PageOrEmptyResult_PreservesFiltersAndOffersClear`, `LeadReference_ContextChangeOrLateReply_DiscardsOldIntent`, `LeadReference_FailedRead_PreservesInputForExplicitRetry`. Register new files and update indexed docs. Depends on: 1

## Review

Pre-code independent spec review and plan audit: root. Independent technical review
and plan audit: specs_021_025. Both completed 2026-11-04 against the actual code and
declared predecessor designs; the narrow re-review confirmed all accepted fixes.
No unresolved spec or technical findings.
Task waves and acceptance assignments audited; ready for implementation after prerequisites.
Implementation review and execution of the specified tests have not started.

Security review round 1 (security-reviewer, range 03e575be..3cbe533e): PASS, no findings. Other reviewers: not run, review=none (owner's default).

Implementer choices:

- The status filter became an Apply-draft with the reference: `LeadHistory.FilterAsync` and `StatusFilter` were replaced by `Filters` with `ApplyFiltersAsync` and `ClearFiltersAsync`. This changes the status select from fetch-on-change to apply-on-Apply, consistent with R4.
- `LeadHistoryTests`: the status test was updated (status is dropped on organization change, per R5) and `SourcePlaceId` was added to the query property list.
- `ListNoMatch` now covers filters generally, not status alone.
- A blank reference input is treated as absent.

## Open questions

- Exact matching and UI defaults? Default proposed by independent product-owner (specs_026_030): trimmed, case-sensitive exact ID with Apply/Clear, consistent with content-free references.
- Query bound vs storage bound? Decided by independent tech-lead (root): 256 is a new reversible input default; no existing BusinessIdentity maximum is claimed.
