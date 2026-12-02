# LG-009 - LeadGen Lead pages

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Draft review:** Ready for `/plan` (2026-11-03); spec-reviewer and independent technical review found no open findings.
- **Tier:** 2
- **Services:** LeadGen.Web, LeadGen.Bff, LeadGenSearch.Sdk
- **Depends on:** LG-006, LG-007, LG-008 (accepted predecessors; implement first)
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: new BFF routes and expanded product-readiness authorization connect the new Lead
SDK to the browser. LG-008 owns all backend contracts and persistence.

## Problem

The current frontend is a placeholder; LG-006/007 propose authentication and Search pages,
but are not implemented dependencies. Neither supplies saved Leads, editing, removal or
partial bulk-save feedback. LG-006's Search-only readiness and LG-007's unconditional
Search landing would exclude a member granted only Lead access.

LG-008 proposes reference-only Leads and single-item save/read/update/delete contracts.
The UI cannot promise named company cards or reconstruct provider content from those
references. Adding ILeadApi also means the SDK registration callback proposed in LG-007
will run for more than one resource, so its Search timeout must remain selective.

## Outcome

1. **R1 - Product entry.** Expand LG-006's readiness to Search Read OR Lead Read, with
   Write implying its corresponding Read. Root opens Searches if readable, otherwise
   Leads. Neither grant gives `/no-access` with the existing switcher (revised LG-DEC-11).
2. **R2 - Navigation.** Expose only readable resource sections. Use `/leads`, `/leads/new`,
   `/leads/{id}` and `/leads/{id}/edit`, with one detail component for create/view/edit,
   as Platform's entity-page convention. Lead Read suffices for existing reference details
   without Search Read; Edit/Delete require Lead Write. Server gates remain authoritative.
3. **R3 - Lead list.** Call GetLeadsQuery with Take 50, server order/TotalCount, optional
   status and no organization field. Reset paging on filter/context change. Show reference,
   source, status and times, with distinct loading/error/empty/no-filter-match states.
   Rows navigate to detail; there are no inline edit/create forms.
4. **R4 - Create entry.** Show New only with Lead Write and Search Read. Single Save as
   lead on Search detail opens `/leads/new?searchId={id}&rank={rank}`. The query holds IDs
   only and preselection is validated by a fresh authorized stored detail read. Without
   context, offer a paginated active-organization Search/result picker; no manual place ID.
5. **R5 - Create confirmation.** Display selected rank/Maps reference and active target
   organization read-only. Save sends LG-008's SourceSearchId/Rank with OrganizationId
   omitted; Added/AlreadySaved opens the returned Lead detail and announces the outcome.
   Cancel returns to `/leads`; initial status/note come from backend defaults.
6. **R6 - Create restrictions.** Missing Search Read prevents New while existing Leads
   remain usable. A source in another readable organization offers switching instead of
   save controls; switching never submits. Empty source history links to New search only
   with Search Write. Direct unauthorized create/edit URLs follow permitted-route guards.
7. **R7 - Reference presentation.** A Lead shows "Saved business", provider/reference ID,
   safe Maps link, status, note and times from its DTO, without invented name/contacts or
   enrichment claims. Source Search links appear only with Search Read; their own gate
   still decides access. Keep LG-007's safe-text/link rules and reference-only baseline;
   later provider-content display applies LG-011 without restoring it on Lead pages.
8. **R8 - Editing.** Edit exposes only defined status and optional note, using LG-008's
   normalization/4,000-character bound. Save updates and returns to detail; Cancel discards
   edits without confirmation and returns to detail. Invalid input issues no PUT; failed
   saves preserve the draft while the context remains valid. Last-write-wins is unchanged.
9. **R9 - Removal.** Delete is a confirmed action on read-only detail, outside edit mode.
   Explain permanent loss of this Lead/note and preservation of Search history; Cancel
   sends nothing. Success returns to active-organization list; failure preserves detail.
10. **R10 - Bulk save.** Search detail can select its stored result references and confirm
    Save selected as leads with count and target organization. For live rows use their
    persisted ranks; history references work without restoring company details. Require
    Search Read, Lead Write and source organization equal to active. Empty selection sends
    nothing, repeated activation while busy does not start another batch.
11. **R11 - Partial success.** After confirmation, save each selected reference in rank
    order, at most one request in flight, via separate single-item POSTs. Report per-item
    Added/AlreadySaved/Error and aggregate counts; preserve committed successes. Do not
    add a bulk endpoint, all-or-nothing promise or automatic retry of failed saves.
12. **R12 - Interrupted batches.** On session/context change, navigation, transport-unknown
    outcome or permission loss, stop dispatching remaining items and mark them NotAttempted.
    Ignore late completions in a new view/context. A lost response is Unknown/Error, not
    proof of rollback; View leads/explicit later save can reconcile ordinary duplicates.
13. **R13 - State lifetime.** Selection, create context and edit/batch state live in memory
    and clear on switch/sign-out. Reloaded create URLs re-authorize proof, never replay.
    A changed organization cannot inherit old selected rows or unsaved note text.
14. **R14 - Failure semantics.** Inspect Result.IsSuccess/StatusCode, not HTTP 200 alone.
    Apply LG-008's 400/403/404/409 distinctions and LG-006's session policy. Show generic
    inaccessible messages for by-ID refusals, preserve safe service validation/conflict
    messages and never automatically repeat PUT/POST/DELETE after auth or network failure.
15. **R15 - Transport integration.** Add only the exact Lead route/method matches in
    Contracts and register SDK resources once with the existing session handler. Keep the
    210-second timeout on Search only; Lead clients keep the factory default.
16. **R16 - Accessibility.** Apply Platform entity-page/dialog focus and keyboard behavior
    and LG-007's responsive English shell. Selection labels identify rank/reference;
    outcome summaries and errors are announced with text, not color alone.

## Out of scope

- Backend data/duplicate/race policy: LG-008; repeat search: LG-010.
- Full Business cards, provider-content cache/re-fetch, contacts, enrichment, tags, export and creator display.
- Archive/restore, multiple notes, bulk triage/delete, drag/move between organizations and inline list editing.
- Changing membership reach, role activation or server-side source-proof checks.

## Contracts

Consume LG-008's proposed `ILeadApi` without new wire contracts. Create/edit/delete use
its SaveLeadCommand, UpdateLeadCommand and DeleteLeadCommand; list/detail use its queries.
Batching is a client operation over those same contracts. Cap selection to the currently
loaded Search's result set; the backend remains responsible for proof and duplicate checks.

**R15:** Add these BFF matches to LG-006's explicit allowlist, cluster `leadgensearch`,
destination `http://leadgensearchapi`, audience `lumini:leadgensearch`:

| Methods | Path |
| --- | --- |
| GET, POST | `/api/leads` |
| GET, PUT, DELETE | `/api/leads/{id:guid}` |

Do not proxy `/api/leads/{**path}`, global identity catalogs or internal authorization.
Retain bearer replacement, unknown API non-HTML handling and no replay from LG-006.

Replace LG-007's unconditional client-timeout callback with a resource-URI condition.
Derive `searchUri = new Uri($"{origin.TrimEnd('/')}/api/{SearchEndpoints.Resource}")`;
inside the existing SDK callback's `ConfigureHttpClient`, set Timeout=210 seconds only
when `client.BaseAddress == searchUri`. The shared helper sets BaseAddress before this
callback action executes. Keep one AddLeadGenSearchSdk registration for both resources;
no Refit-name inference, extra helper overload or duplicate registrations are needed.

Proposed Web files: `Pages/Leads.razor`, `Pages/LeadDetail.razor`, and pure helpers under
`Leads/` for LeadForm, LeadSourcePicker, LeadSelection, LeadBatchSave and LeadMessages.
Extend LG-007's SearchDetail and LG-006's AuthState/navigation rather than introducing a
second session or organization context. Create preselection contains no provider content.

## Domain

No new aggregate, migration or backend event. UI changes are deltas to LG-006 R4 and
LG-007 R1 (readiness/root), their Search result display (save controls), and their SDK
callback (selective timeout). Existing immutable identity/ownership and last-write-wins
are LG-008's authority. Client organization checks are convenience, never substitutes
for the backend proof gate.

Lead-only users can read/triage Leads without loading source Search records. The source
picker needs Search Read and lists only active-organization searches; rank references
are read from GetSearchByIdAsync. No automatic provider request is required for saving
or editing. Preserve LG-DEC-09/10 and reference-only LG-DEC-13/14.

Add the existing SDK test projects from LG-006/007 and relevant LeadGen/BuildingBlocks
tests to affected gates as required by Architecture 07; the new interface is part of the
existing LeadGenSearch.Sdk dependency, not a new release or connection.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- AuthState_SearchOrLeadRead_EnablesPermittedLandingAndSections (R1,R2)
- LeadNavigation_ReadOnlyOrUnauthorized_UsesPermittedDetailAndEditRoutes (R2,R6)
- LeadHistory_ActiveStatusFilter_PreservesServerPagingOrderAndCount (R3)
- LeadHistory_LoadErrorEmptyAndNoMatch_AreDistinct (R3)
- LeadSourcePicker_PrefillOrManualSelection_UsesAuthorizedActiveStoredResults (R4)
- LeadCreate_ValidReference_SendsNullOrganizationAndOpensReturnedDetail (R5)
- LeadCreate_AlreadySaved_PreservesExistingTriageAndAnnouncesOutcome (R5)
- LeadCreate_NoSearchReadOrWrongSourceOrganization_DisablesSaveAndOffersRecovery (R6)
- LeadSourcePicker_EmptyHistory_OffersNewSearchOnlyWithWrite (R6)
- LeadDetail_ReferenceOnly_DoesNotInventProviderContentOrLoadSearchForLeadOnlyCaller (R7)
- LeadDetail_ProviderCapabilityUnavailable_StillOffersReferenceTriageWithoutRefetch (R7)
- LeadForm_InvalidStatusOrNote_DoesNotSendUpdate (R8)
- LeadForm_SaveCancelOrFailure_PreservesDeclaredEditFlow (R8)
- LeadDelete_ConfirmCancelOrFailure_PreservesDeclaredRemovalFlow (R9)
- LeadSelection_EmptyDuplicateOrForeignContext_DoesNotStartBatch (R10)
- LeadBatchSave_ConfirmedSelection_DispatchesOneIndependentSaveAtATime (R11)
- LeadBatchSave_MixedOutcomes_KeepsSuccessesAndCorrectSummary (R11)
- LeadBatchSave_ContextOrPermissionLost_StopsAndMarksRemainingNotAttempted (R12)
- LeadBatchSave_TransportUnknown_DoesNotReplayOrClaimRollback (R12)
- LeadState_ReloadSwitchOrSignOut_ClearsTransientDataAndRejectsLateCompletion (R13)
- LeadErrors_EnvelopeFailureOrReal401_UsesCorrectRecoveryWithoutReplay (R14)
- ResourceClients_SearchAndLead_ApplyTimeoutOnlyToSearchAndKeepSessionHandler (R15)
- LeadPresentation_SelectionAndOutcomes_ExposeKeyboardFocusAndStatusText (R16)

`Kmg.Lumini.LeadGen.Bff.UnitTests`:

- ProxyRoutes_LeadMethodsAndPaths_ReachOnlyLeadGenSearch (R15)
- ProxyRoutes_UnknownLeadSubpaths_AreNotForwarded (R15)

Retain LG-006/007 safety/link tests and LG-008 backend tests rather than copying their
cases. Browser checks at implementation cover Lead-only/Search-only/both/no-access
members; single create from live/history; a partial batch; refresh with preselection;
wrong organization; switch during batch/edit; cancel/delete; keyboard/narrow viewport.
Verify that provider content is absent from storage and that envelope failures render
correctly even on transport HTTP 200. No live Google request is needed for these checks.

## Architecture docs at merge

- `05-BFF-Topology.md`: expanded readiness/navigation, Lead entity pages, exact proxy matches and partial bulk operation.
- `03-SDK-and-Contracts.md`: resource-selective client timeout using the existing callback.
- `10-Roles-and-Access.md`, `11-Authentication-and-Authorization.md`: Lead-only entry, control gates and reference-only source-proof workflow.
- `08-Testing-Strategy.md`, `07-CICD-Pipelines.md`: UI state tests and affected dependency coverage.

## Plan

Implement after LG-006/007/008. Extend the existing auth context and single SDK
registration, then develop Lead entity pages and selection/batch decisions on separate
files, then attach Search save controls. Task 2 owns the shared LeadMessages/route/lifetime
contracts; tasks 3 and 4 use separate tests. Keep selection/proof reference-only.

No migration or new SDK contract: consume LG-008's deployed API before exposing Web
controls. BFF admits only the declared Lead methods/paths. Keep 210 seconds on Search
alone. Each task builds and runs assigned Web/BFF tests and RepoLint; finish with the
permission, interrupted-batch and accessible browser matrix in Acceptance.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| TL-4 | tech-lead | Replace stale all-Draft predecessor wording; the accepted predecessors still must be implemented first. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1, 2 - Wave 2: 3, 4 - Wave 3: 5.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Allow the exact Lead proxy methods and paths.**
  Extend LeadGen.Bff appsettings routes and BFF route tests, retaining bearer substitution, existing audience and non-HTML fallback. No wildcard identity/Lead descendants.
  Tests shipped:
  - `ProxyRoutes_LeadMethodsAndPaths_ReachOnlyLeadGenSearch`
  - `ProxyRoutes_UnknownLeadSubpaths_AreNotForwarded`
  Depends on: none

- [x] 2. **Add Lead readiness, list and shared view recovery.**
  Expand AuthState/root/menu/route guards to Search-or-Lead entry. Register both SDK resources once with a URI-specific Search timeout. Add Leads.razor, history state and shared LeadMessages/lifetime decisions for envelope recovery and context invalidation. Preserve source-free Lead-only entry.
  Tests shipped:
  - `AuthState_SearchOrLeadRead_EnablesPermittedLandingAndSections`
  - `LeadNavigation_ReadOnlyOrUnauthorized_UsesPermittedDetailAndEditRoutes`
  - `LeadHistory_ActiveStatusFilter_PreservesServerPagingOrderAndCount`
  - `LeadHistory_LoadErrorEmptyAndNoMatch_AreDistinct`
  - `LeadState_ReloadSwitchOrSignOut_ClearsTransientDataAndRejectsLateCompletion`
  - `LeadErrors_EnvelopeFailureOrReal401_UsesCorrectRecoveryWithoutReplay`
  - `ResourceClients_SearchAndLead_ApplyTimeoutOnlyToSearchAndKeepSessionHandler`
  Depends on: none

- [x] 3. **Add Lead create, detail, edit and delete pages.**
  Implement LeadDetail.razor modes, LeadForm and LeadSourcePicker over stored authorized proof. Apply normalization, explicit save/duplicate outcome, same-organization create, reference-only detail, confirmed delete and declared Cancel destinations; use task 2 recovery helpers.
  Tests shipped:
  - `LeadSourcePicker_PrefillOrManualSelection_UsesAuthorizedActiveStoredResults`
  - `LeadCreate_ValidReference_SendsNullOrganizationAndOpensReturnedDetail`
  - `LeadCreate_AlreadySaved_PreservesExistingTriageAndAnnouncesOutcome`
  - `LeadCreate_NoSearchReadOrWrongSourceOrganization_DisablesSaveAndOffersRecovery`
  - `LeadSourcePicker_EmptyHistory_OffersNewSearchOnlyWithWrite`
  - `LeadDetail_ReferenceOnly_DoesNotInventProviderContentOrLoadSearchForLeadOnlyCaller`
  - `LeadDetail_ProviderCapabilityUnavailable_StillOffersReferenceTriageWithoutRefetch`
  - `LeadForm_InvalidStatusOrNote_DoesNotSendUpdate`
  - `LeadForm_SaveCancelOrFailure_PreservesDeclaredEditFlow`
  - `LeadDelete_ConfirmCancelOrFailure_PreservesDeclaredRemovalFlow`
  Depends on: 2

- [x] 4. **Implement stable reference selection and partial batch saving.**
  Add LeadSelection and LeadBatchSave pure decisions, one request at a time in original-rank order, with independent outcomes, unknown transport handling, not-attempted remainder and generation invalidation. This task owns helper tests only; SearchDetail integration is task 5.
  Tests shipped:
  - `LeadSelection_EmptyDuplicateOrForeignContext_DoesNotStartBatch`
  - `LeadBatchSave_ConfirmedSelection_DispatchesOneIndependentSaveAtATime`
  - `LeadBatchSave_MixedOutcomes_KeepsSuccessesAndCorrectSummary`
  - `LeadBatchSave_ContextOrPermissionLost_StopsAndMarksRemainingNotAttempted`
  - `LeadBatchSave_TransportUnknown_DoesNotReplayOrClaimRollback`
  Depends on: 2

- [x] 5. **Connect Search save entry and accessible batch confirmation.**
  Extend SearchDetail with single reference create links, rank selection, confirmation/counts and partial summaries using tasks 3/4. Preserve departure behavior, reference-only history and context cleanup. Update affected CI/Terraform filters for the relevant existing SDK/shared test projects as Domain requires.
  Tests shipped:
  - `LeadPresentation_SelectionAndOutcomes_ExposeKeyboardFocusAndStatusText`
  Depends on: 1, 3, 4

## Review

Round 1: security-reviewer only (range touches a YARP route); verdict PASS, no findings. Not reviewed by code/ui/ux: review=none (owner's default). No browser check was run; the Acceptance browser matrix is not executed.

## Open questions

- Lead-only entry? Expand the Search-only baseline to Search Read OR Lead Read - default proposed by product-owner, revised LG-DEC-11; discovery still needs Search Read.
- Creation flow? Shared detail component, authorized source picker and explicit Save - default proposed by product-owner; comply with the entity-page rule.
- Same-organization saving? Offer switching for a foreign readable source, never automatic save - default proposed by product-owner, LG-DEC-13.
- Bulk transaction boundary? Sequential single-item requests with partial summaries - decided by tech-lead, product flow default proposed by product-owner; no shared failed transaction.
- Reference cards and removal? Apply LG-DEC-13/14 and LG-008, not a new provider snapshot or archive policy.
- SDK timeout selection? Compare configured resource URI in the existing callback - decided by tech-lead; preserve Search's margin without extending Lead timeouts.
- Provider presentation? Lead pages remain reference-only with independent triage; Search navigation inherits LG-007's safe fallback and LG-011 governs later live display - confirmed by product-owner and tech-lead, LG-DEC-16; no provider-content fetch or storage is implied.
