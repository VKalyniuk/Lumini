# LG-032 - LeadGen saved Lead sort order

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch.Sdk, LeadGenSearch.Application, LeadGen.Web
- **Depends on:** Implemented LG-008; LG-009 for Web integration; LG-031 for backend and Web integration
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md

Tier 2: extends a published SDK query and implements server ordering consumed by Web.

## Problem

Actual Application `Leads/GetAll.cs` always sorts CreatedAt descending then Id.
LeadSummaryDto already exposes CreatedAt and UpdatedAt. A researcher returning to
triage cannot order recently changed Leads first. LG-009 defines paging/status but
no sort choice. LG-012 sorts live Search businesses only, so it cannot solve this
reference-only saved-Lead list need. UF-05/MVP-07 ground the extension.

## Outcome

1. **R1 - Sort contract.** Add SDK enum `LeadSortOrder`: CreatedNewest=0,
   CreatedOldest=1, UpdatedNewest=2. Add `SortOrder` defaulting to CreatedNewest.
   Undefined values fail with 400 before query execution.
2. **R2 - Stable ordering.** CreatedNewest orders CreatedAt descending; CreatedOldest
   orders CreatedAt ascending; UpdatedNewest orders UpdatedAt descending. Every
   option adds Id ascending. Order filtered IQueryable before count/Skip/Take,
   without page-local sorting or additional unfiltered counts. Preserve organization
   scope, status and LG-031 reference filtering.
3. **R3 - UI.** Add labeled Sort by select with Newest saved, Oldest saved, Recently
   updated to LG-009's list. It uses the existing Apply filters action from LG-031;
   Apply or Clear resets Skip; Clear returns CreatedNewest. Paging retains sort.
   The omitted/default wire value produces the existing order.
4. **R4 - Refresh semantics.** This remains offset paging over current data, not a
   snapshot: updates may move rows across pages. Do not claim audit-history order
   or freeze triage. Explicit GET retry uses applied sort; context/Read loss resets
   intent and rejects stale replies as LG-009/LG-031 require.

## Out of scope

Sorting by provider name, notes or status; custom direction fields; client-side
reordering of one page; keyset cursors, snapshots, audit logs and indexes.

## Contracts

Proposed `Sdk/Leads/LeadSortOrder.cs`; additive `GetLeadsQuery.SortOrder`.
No new endpoint/DTO/BFF route. Existing serializer/query-binding enum conventions
apply; zero remains backward-compatible default. Actual `Application/Leads/GetAll.cs`
selects one of three OrderBy branches over its existing projection; all end in ThenBy(Id).
No provider-specific dependency in Application. Proposed Web `Leads/LeadSortState.cs`
integrates the LG-031 Apply/Clear coordinator rather than adding another fetch loop.
Backend must deploy before controls advertise nondefault orders.

## Domain

No aggregate/event/persistence-shape change and no migration. UpdatedAt retains
Lead.UpdateTriage semantics, including no timestamp change for normalized no-op updates.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `GetLeads_UndefinedSort_RejectsBeforeQueryAccess` (R1)
- `GetLeads_AllSortOrders_UsesDocumentedFieldAndIdTieBreak` (R2)
- `GetLeads_FilteredSort_PagesAndCountsActiveOrganizationOnly` (R2)
- `GetLeads_OmittedSort_PreservesCreatedNewestBehavior` (R1-R3)

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `LeadSort_EditApplyClear_ResetsPagingAndRestoresDefault` (R3)
- `LeadSort_PagingOrRetry_RetainsAppliedSort` (R3-R4)
- `LeadSort_ContextChangeOrLateReply_RejectsOldOrder` (R4)

Final review: PostgreSQL verifies each ordering, equal timestamps, count-before-page
and composed reference/status filters. Browser verifies select labels and that Apply
changes the whole result order while preserving filters. Test fixtures include rows
with different CreatedAt/UpdatedAt so UpdatedNewest cannot accidentally pass using creation.

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: enum values and default compatibility.
- `09-Persistence-and-CQRS.md`: three ordering expressions and offset semantics.
- `05-BFF-Topology.md`: sort select and Apply/Clear coordination.

## Plan

Build additive SDK/Application first, then Web integration. Assigned tests and RepoLint
run per commit; final review includes relational translation and browser checks above.
LG-031 is an implementation dependency because both extend GetLeadsQuery/GetAll/list.
No migration. Deploy backend before nondefault Web requests.

## Tasks

Wave 1: 1. Wave 2: 2.

- [x] 1. Add LeadSortOrder.cs, GetLeadsQuery.SortOrder and GetAll ordering branches; extend LeadQueriesTests.cs with `GetLeads_UndefinedSort_RejectsBeforeQueryAccess`, `GetLeads_AllSortOrders_UsesDocumentedFieldAndIdTieBreak`, `GetLeads_FilteredSort_PagesAndCountsActiveOrganizationOnly`, `GetLeads_OmittedSort_PreservesCreatedNewestBehavior`. Published SDK: additive field/enum; migration: none. Depends on: none
- [x] 2. Add LeadSortState.cs and integrate LG-031 list coordinator; add LeadSortStateTests.cs with `LeadSort_EditApplyClear_ResetsPagingAndRestoresDefault`, `LeadSort_PagingOrRetry_RetainsAppliedSort`, `LeadSort_ContextChangeOrLateReply_RejectsOldOrder`. Update indexed docs and registrations. Depends on: 1

## Review

Pre-code independent spec review and plan audit: root. Independent technical review
and plan audit: specs_021_025. Both completed 2026-11-04 against the actual code and
declared predecessor designs; the narrow re-review confirmed all accepted fixes.
Root consistency correction accepted: LG-031 is a backend and Web prerequisite.
Task waves and acceptance assignments audited; ready for implementation after prerequisites.
Security review round 1 (security-reviewer, range 2463f58b..5de9f20f): PASS, no findings. Other reviewers: not run, review=none (owner's default).

Implementer choices: `LeadHistoryTests`' property list gained `SortOrder`; the test helper `Lead(...)` takes an optional `updatedAt`; the sort applies only when the filter Apply succeeds (a refused reference leaves the applied sort unchanged); the sort is not part of `IsApplied`, so an empty result with only a sort keeps LG-009's empty state; an order outside the enum is sent as `CreatedNewest`. Browser checks were not performed.

## Open questions

- Which sort options? Default proposed by independent product-owner (specs_026_030): CreatedNewest default, CreatedOldest and UpdatedNewest cover saved/triaged work without provider-content sorting.
- Tie-break/default compatibility? Decided by independent tech-lead (root): Id ascending, additive enum with zero preserving current ordering; no speculative index/migration.
