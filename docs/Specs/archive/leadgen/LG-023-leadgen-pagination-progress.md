# LG-023 - LeadGen pagination progress

- **Status:** Implemented
- **Tier:** 1 - internal search-loop behavior; no new SDK state, auth or storage shape.
- **Services:** LeadGenSearch.Application
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md; docs/Architecture/09-Persistence-and-CQRS.md

## Problem

`Searches/RunSearch.cs` assigns every `BusinessSourcePage.NextPageToken` to the next
request without checking whether it was already requested. A broken provider can
repeat a page until `MaxSourceRequests`, consuming reserved provider requests for no
new traversal. Deduplication prevents duplicate results but does not prevent duplicate
requests. Requirements section 9 of `05_Search_Enrichment_Spec.md` requires stop conditions.

## Outcome

1. **R1 - Progress.** Track nonnull continuation tokens already submitted during this
   run with ordinal exact-string equality. When a response's next token would reuse a
   submitted token, stop before reserving or sending that repeated request. This
   covers immediate repetition and longer cycles. Never trim, repair or case-fold
   provider tokens, and never share the set between runs.
2. **R2 - Result.** Retain valid unique businesses from the response that reveals the
   cycle, then stop with existing `SourceUnavailable`. Existing `Search.Stop` yields
   Partial with accepted results, Failed without. ProviderRequestCount includes only
   calls actually made; reservations already made stay counted and none are refunded.
3. **R3 - Planned bounds.** Preserve completion on reaching `MaxResults` or the
   configured `MaxSourceRequests`, even if a next token exists: those are the planned
   volume, not provider completeness. If a page ends at either planned bound, completion
   takes precedence over cycle detection. No new incomplete enum value or data rewrite.
4. **R4 - Sparse progress.** A tokenless empty page completes successfully with zero
   results. An empty or duplicate-only page with a fresh next token continues within
   the existing bounds. Unique results retain original stable contiguous ranks.
5. **R5 - Safety.** Keep existing caller cancellation, one run deadline, quota
   admission, organization scope and authorization unchanged. Never log tokens or
   retain them after the invocation; no retry or additional provider operation.

## Out of scope

Provider retry/backoff, asynchronous jobs, durable runs, new termination-reason DTOs,
and cross-run token caching. LG-021/LG-022 own adapter validation/byte bounds.

## Contracts

No public or private port signature changes. Use existing `BusinessSourcePage`,
`SearchRunDto`, and matching domain/SDK `SourceUnavailable=2`. Existing POST route,
Search Write gate and active-or-explicit organization targeting remain unchanged.

## Domain

No migration or aggregate shape change. `Search.AddResult` deduplicates and `Search.Stop`
finalizes the detected cycle. Persist result references only, never tokens.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `Handle_RepeatedContinuationToken_StopsBeforeAnotherReservation` - R1/R2.
- `Handle_ContinuationTokenCycle_StopsBeforeReusingAnySubmittedToken` - R1.
- `Handle_CycleWithOrWithoutResults_StoresExistingIncompleteState` - R2.
- `Handle_CycleAtPlannedBound_CompletesPlannedVolume` - R3; theory for result/request bound.
- `Handle_DuplicatePagesAtRequestBound_CompletesWithUniqueRanks` - R3/R4.
- `Handle_EmptyPageWithFreshToken_ContinuesWithinBounds` - R4.
- `Handle_EmptyTokenlessPage_CompletesWithZeroResults` - R4.
- `Handle_TokensDifferOnlyByCase_TreatsThemAsDistinct` - R1/R5.
- `Handle_CancelledBeforeCycleFinalization_StoresNothing` - R5.

Use the existing scripted source, fake quota/repository and fake TimeProvider test seams.

## Architecture docs at merge

- `docs/Architecture/09-Persistence-and-CQRS.md`: per-run token progress and planned-cap completion semantics.
- `docs/Architecture/08-Testing-Strategy.md`: cycle and no-extra-reservation coverage.

## Plan

One Application commit updates the traversal loop and existing scripted-source tests. It can proceed independently of adapter specs; integrate overlapping RunSearchTests.cs changes serially. Keep existing completed-at-planned-bound tests green. No migration, SDK change or deployment ordering.

### Pre-code review (2026-11-04)

Independent spec-reviewer: specs_026_030. Independent tech-lead: specs_031_035. Both read the actual source; accepted findings and dispositions are recorded below. Both independent reviewers rechecked fixes and audited the completed plans: READY-FOR-IMPLEMENT. No implementation or runtime verification is claimed.

No blocking findings. Existing planned-cap completion and cycle precedence accepted.

## Tasks

Wave 1: 1.

- [x] 1. Add per-run submitted-token tracking and cycle terminal decision to RunSearch.cs; extend RunSearchTests.cs and update stated architecture docs. Ship `Handle_RepeatedContinuationToken_StopsBeforeAnotherReservation`, `Handle_ContinuationTokenCycle_StopsBeforeReusingAnySubmittedToken`, `Handle_CycleWithOrWithoutResults_StoresExistingIncompleteState`, `Handle_CycleAtPlannedBound_CompletesPlannedVolume`, `Handle_DuplicatePagesAtRequestBound_CompletesWithUniqueRanks`, `Handle_EmptyPageWithFreshToken_ContinuesWithinBounds`, `Handle_EmptyTokenlessPage_CompletesWithZeroResults`, `Handle_TokensDifferOnlyByCase_TreatsThemAsDistinct`, `Handle_CancelledBeforeCycleFinalization_StoresNothing`. Build Application and run its unit suite plus RepoLint. Migration: none; published SDK: unchanged. Depends on: none

## Review

Independent pre-code spec review and technical review completed 2026-11-04; fixes verified and plans audited READY-FOR-IMPLEMENT.

Not reviewed: review=none (owner's default). The range touches only LeadGenSearch.Application, so security-reviewer was not selected.

## Open questions

- Planned caps? Preserve existing Completed behavior, following `RunSearchTests.Handle_ThreePagesWithDuplicates_CompletesWithFewerThanSixty` and source lifecycle's planned-volume definition; this is not a completeness claim.
- Cycle state? Existing SourceUnavailable before repeated-token reservation, decided by tech-lead (root advisor, 2026-11-04); fresh-token empty pages continue and planned caps retain their established precedence.
