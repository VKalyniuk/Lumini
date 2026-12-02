# LG-035 - LeadGen Lead deletion confirmation identity

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** Implemented LG-008; LG-009, LG-034 (shared LeadDetail.razor integration order)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: Web-only operation ownership makes existing deletion behavior concrete without
changing authorization, wire contracts, shared Dialog or persistence.

## Problem

Actual backend `Application/Leads/DeleteLead.cs` removes the requested Lead and
its note; actual `Components/Dialog.razor` delegates close to its owner. LG-009
R9/R12/R14 decide confirmation, context invalidation and no replay, but not how a
confirmation binds its target when a reused detail component receives another Id
or a user closes a pending dialog. LG-019 exercises common delayed replies, not
this fine-grained ownership. Lead detail is a proposed LG-009 component today.

## Outcome

1. **R1 - Captured target.** Opening Delete from read-only authorized detail captures
   Lead Id, active organization and a monotonic view generation. Show that Lead's
   reference and permanent note-loss warning from LG-009. Confirmation uses the
   captured Id, never a mutable route parameter. Any identity/context/Read/Write
   change closes confirmation and invalidates its dispatch capability.
2. **R2 - Dispatch fence.** Confirm rechecks matching captured identity/context and
   current Lead Write before dispatch. Maintain one in-flight deletion operation per
   mounted detail state. Repeated click/Enter and close/reopen cannot dispatch a
   second DELETE while its previous operation is unresolved.
3. **R3 - Close semantics.** Before dispatch, Cancel/Escape/backdrop sends nothing.
   During a pending DELETE, closing only dismisses presentation: do not say Cancelled
   or imply rollback. Show Deletion requested while the same detail stays mounted;
   keep Delete disabled until resolution. Do not retry automatically. Disposing or
   cancelling a transport does not prove whether the backend committed.
4. **R4 - Completion ownership.** Only a successful Result for the same captured
   identity/context/view may navigate to /leads and announce deletion. A late success
   for an invalidated/disposed view neither navigates nor edits the new view. A
   known failure in the still-current view keeps detail and an actionable safe
   error; 403/404 use LG-009's inaccessible messaging, not Deleted.
5. **R5 - Unknown outcome.** Transport failure after dispatch is reported as outcome
   unknown, distinct from known rejection. Offer an explicit Reload GET; do not
   offer a one-click automatic repeat DELETE. Reload reauthorizes and resolves
   accessible detail or generic inaccessible state, never assumes absence proves
   this request's success. A new deletion requires fresh loaded detail and confirmation.

## Out of scope

Changing permanent deletion semantics, undo/restore/archive, retrying writes, shared
Dialog focus/import lifecycle (LG-030), bulk deletion, concurrency tokens and new APIs.

## Contracts

Existing `ILeadApi.DeleteAsync(Guid,CancellationToken)`, DELETE /api/leads/{id},
`DeleteLeadCommand` and Result envelopes are unchanged. Server remains authoritative.
Proposed `Leads/LeadDeleteState.cs` owns captured target, pending operation and
completion result decisions, and is consumed by LG-009's
`Pages/LeadDetail.razor`. Existing `AuthState.Changed` invalidates the state;
unsubscribe/dispose when the view leaves. Keep the existing shared Dialog API.
A local cancellation token may stop awaiting work, but its cancellation outcome is
Unknown; request generation is the UI correctness fence.

## Domain

No aggregate, event, migration or data shape changes. Existing DeleteLead/Lead.MarkDeleted
semantics stay unchanged; this specification makes no idempotence or rollback promise.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `LeadDelete_OpenThenRouteChange_CannotDeleteNewIdentity` (R1)
- `LeadDelete_ContextOrPermissionLoss_InvalidatesConfirmation` (R1-R2)
- `LeadDelete_RepeatedConfirmOrReopen_DispatchesAtMostOnceWhilePending` (R2-R3)
- `LeadDelete_CloseBeforeOrAfterDispatch_DistinguishesDismissalFromRollback` (R3)
- `LeadDelete_CurrentSuccessOrStaleSuccess_NavigatesOnlyCurrentView` (R4)
- `LeadDelete_KnownFailure_PreservesDetailWithSafeError` (R4)
- `LeadDelete_TransportUnknown_RequiresReloadBeforeFreshConfirmation` (R5)

Final review browser matrix: open on Lead A then navigate to B, close while pending,
repeat keyboard activation, switch organization, delayed success, network loss and
explicit reload. Assert exact DELETE target/count at the intercepted boundary.
Focus behavior remains shared Dialog/LG-019's responsibility; confirm this owner
does not report a pending close as a cancelled backend write.

## Architecture docs at merge

- `05-BFF-Topology.md`: captured deletion ownership, pending-close and unknown outcomes.
- `08-Testing-Strategy.md`: LeadDeleteState and focused browser race checks.

## Plan

Implement LG-034 first because both specs modify LeadDetail.razor. One Web commit
adds the pure operation state and integrates the existing LG-009
detail/dialog. All seven tests use controllable pending tasks, synthetic IDs and
fake context, without HTTP or clocks. Build Web/tests, run assigned tests and RepoLint;
perform browser matrix during review. No migration/deployment order.

## Tasks

Wave 1: 1.

- [x] 1. Add LeadDeleteState.cs and integrate Pages/LeadDetail.razor using existing Dialog; add LeadDeleteStateTests.cs with `LeadDelete_OpenThenRouteChange_CannotDeleteNewIdentity`, `LeadDelete_ContextOrPermissionLoss_InvalidatesConfirmation`, `LeadDelete_RepeatedConfirmOrReopen_DispatchesAtMostOnceWhilePending`, `LeadDelete_CloseBeforeOrAfterDispatch_DistinguishesDismissalFromRollback`, `LeadDelete_CurrentSuccessOrStaleSuccess_NavigatesOnlyCurrentView`, `LeadDelete_KnownFailure_PreservesDetailWithSafeError`, `LeadDelete_TransportUnknown_RequiresReloadBeforeFreshConfirmation` and register/update indexed docs. Depends on: none

## Review

Pre-code independent spec review and plan audit: root. Independent technical review
and plan audit: specs_021_025. Both completed 2026-11-04 against the actual code and
declared predecessor designs; the narrow re-review confirmed all accepted fixes.
Shared-file integration order is explicit: implement LG-034 before LG-035 because
both modify LeadDetail.razor.
Task waves and acceptance assignments audited; ready for implementation after prerequisites.

Security review round 1 (security-reviewer, range 8c1f3ce6..95801886): PASS, no findings. Other reviewers: not run, review=none (owner's default).

Implementer choices: the delete members moved out of `LeadDetailState` into `LeadDeleteState` (its `IsBusy` now covers updates only); LG-009's `LeadDelete_ConfirmCancelOrFailure_PreservesDeclaredRemovalFlow` moved to `LeadDeleteStateTests` and keeps its name; the 403 mapping is local to `LeadDeleteState` and `LeadErrors.ForChange` is unchanged; three new strings (`DeletionRequested`, `CloseLabel`, `ReloadLabel`); the browser checks were not run.

## Open questions

- Bind deletion to what? Decided by independent product-owner (specs_026_030): captured Id/organization/generation implements LG-009 without introducing new deletion semantics.
- Close during pending request? Default proposed by independent product-owner (specs_026_030): allow dismissal but retain operation busy fence and never imply rollback/replay.
