# LG-026 - LeadGen tree request lifecycle

- **Status:** Implemented
- **Tier:** 1 - multiple-file client state correction inside one frontend; no auth protocol change.
- **Services:** LeadGen.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md; docs/Architecture/08-Testing-Strategy.md

## Problem

`Components/TreeModel.cs` mutates roots after awaited `PathAsync`/`ChildrenAsync`
without an opening generation. Two `OpenAsync` calls can combine different trees;
`LoadMoreAsync(null)` has no in-flight guard. Cancellation during `OpenAsync`
escapes without clearing `IsLoading`. Existing node loading flags do not isolate
callbacks after a fresh opening. This is present code from LG-006, independent of
LG-007's future Search view lifetime rules. FR-UX-01 and UF section 11 require
usable loading/error and keyboard states.

## Outcome

1. **R1 - Opening identity.** Every `OpenAsync` invalidates the previous opening.
   Only its current generation may append nodes, change errors, selection/focus,
   loading flags or notify after an await; obsolete success/error/cancellation is
   inert even when the source ignores cancellation.
2. **R2 - Cancellation.** Caller cancellation ends that operation quietly, leaves
   no cancellation error and releases current loading flags. An interrupted initial
   opening clears its incomplete roots/focus/selection so retry starts consistently.
   Cancelled expansion/paging keeps already committed nodes; cancellation is not
   permission loss or a failed source.
3. **R3 - Paging identity.** At most one children request per parent, including the
   root parent, is in flight in a generation. Repeated activation sends no second
   request. Different parents can load independently. Reopening cancels/invalidates
   every old expansion/page; old node handles cannot be selected, focused, expanded
   or paged in the new opening.
4. **R4 - Invalidation.** New synchronous `Invalidate()` invalidates requests and
   clears roots, errors, paging, loading, focus and selection, notifying once.
   It is idempotent in observable state and does not permanently disable reopening.
5. **R5 - Existing semantics.** Preserve key deduplication, include-path reveal,
   cached collapse/re-expand and retryable genuine source errors. A failed current
   expansion/page may retry on each later explicit activation; no automatic request replay.

## Out of scope

Platform's copied tree, organization authorization, paging contracts, search result
state and browser keyboard harness changes. LG-027 owns switcher integration.

## Contracts

No SDK or endpoint change. Existing `ITreeSource<TItem>` and `TreePage<TItem>`
remain unchanged. Extend existing `TreeModel<TItem>` with `public void Invalidate()`;
retain all public method signatures. Track generation and per-parent ownership
privately; link operation cancellation without relying on its cooperation.
`TreeNode<TItem>` may carry internal ownership metadata, never an authorization grant.

## Domain

No domain/persistence changes or migration. All state is view-local memory.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:
- OpenAsync_OlderOpeningCompletesLast_KeepsOnlyCurrentTree (R1)
- OpenAsync_OlderFailureCompletesLast_KeepsCurrentErrorAndLoading (R1)
- OpenAsync_CancelledDuringPathOrRoots_ClearsIncompleteTreeAndLoading (R2)
- LoadMoreAsync_RepeatedSameParentWhilePending_SendsOneRequest (R3)
- LoadMoreAsync_DifferentParents_LoadIndependently (R3)
- ExpandAsync_ReopenedWithOldNode_IgnoresOldMutationAndActions (R1,R3)
- Invalidate_PendingUncooperativeSource_ClearsAndIgnoresLateCompletion (R4)
- OpenAsync_AfterRepeatedInvalidation_OpensNormally (R4)
- LoadMoreAsync_CancelledOrFailedCurrentPage_PreservesNodesAndAllowsExplicitRetry (R2,R5)
- ExpandAsync_ReexpandAndReveal_PreservesDeduplicationAndIncludePath (R5)

## Architecture docs at merge

- `05-BFF-Topology.md`, LeadGen frontend: current-generation tree ownership and cancellation.
- `08-Testing-Strategy.md`, LeadGen.Web: deterministic overlapping tree request tests.

## Plan

No predecessor implementation needed. One task owns the same tree state and tests; splitting the generation checks from mutation paths would leave an unsafe intermediate state.

No migration, published SDK change or deployment-order requirement. Files: TreeModel, TreeNode, existing tree tests and scripted fake source.
Use existing xUnit v3/NSubstitute/Shouldly; no new test packages.

## Tasks

Wave 1: 1. One commit, bounded to at most twelve files and 1500 changed lines.

- [x] 1. Implement opening/per-parent ownership, cancellation cleanup and Invalidate with all deterministic lifecycle regressions in one coherent tree commit. Ship every acceptance test: `OpenAsync_OlderOpeningCompletesLast_KeepsOnlyCurrentTree`, `OpenAsync_OlderFailureCompletesLast_KeepsCurrentErrorAndLoading`, `OpenAsync_CancelledDuringPathOrRoots_ClearsIncompleteTreeAndLoading`, `LoadMoreAsync_RepeatedSameParentWhilePending_SendsOneRequest`, `LoadMoreAsync_DifferentParents_LoadIndependently`, `ExpandAsync_ReopenedWithOldNode_IgnoresOldMutationAndActions`, `Invalidate_PendingUncooperativeSource_ClearsAndIgnoresLateCompletion`, `OpenAsync_AfterRepeatedInvalidation_OpensNormally`, `LoadMoreAsync_CancelledOrFailedCurrentPage_PreservesNodesAndAllowsExplicitRetry`, `ExpandAsync_ReexpandAndReveal_PreservesDeduplicationAndIncludePath`. Build LeadGen.Web and run Kmg.Lumini.LeadGen.Web.UnitTests; update stated architecture sections and docs index at close-out. Final review owns browser checks. Depends on: none

## Review

Pre-code independent spec-review by specs_031_035 and technical review by root on
2026-11-04 completed; author verified findings in the cited existing source files.
SR26-1: explicit retries remain unrestricted; TL26 found no blocker in the inspected TreeModel implementation. All listed corrections are incorporated. Independent narrow spec re-review and plan
audit by specs_031_035, plus root technical re-review/plan audit, passed on
2026-11-04: exact contracts settled, no unanswered design questions, every acceptance
name assigned once and tasks bounded. Ready for implementation after stated prerequisites.
Implementation review and behavior execution have not started.

Final review: Not reviewed: review=none (owner's default); security-reviewer not selected (change confined to `LeadGen.Web` component model classes). Browser checks were not performed.

## Open questions

- None requiring product choice: preserves existing tree behavior while preventing obsolete mutation; technical ownership passed independent review and plan audit on 2026-11-04.
