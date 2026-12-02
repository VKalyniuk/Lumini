# LG-021 - LeadGen provider protocol validation

- **Status:** Implemented
- **Tier:** 1 - adapter-local behavior inside LeadGenSearch; no published contract, auth or persistence change.
- **Services:** LeadGenSearch.Infrastructure
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md; docs/Architecture/09-Persistence-and-CQRS.md

## Problem

`Sources/GooglePlacesTextSearch.cs` in LeadGenSearch.Infrastructure deserializes a nullable
`TextSearchResponse` and `Map` treats JSON `null` as an empty successful page. An explicit
null entry in `Places` is dereferenced outside the guarded deserialization block. Thus a
malformed success can masquerade as no matches or escape the source-unavailable path.
The source requirements are `05_Search_Enrichment_Spec.md` sections 5 and 8.

## Outcome

1. **R1 - Envelope.** A successful HTTP response must be a JSON object. Empty body,
   JSON null, array, scalar, invalid JSON and incompatible known-property types become
   `BusinessSourceUnavailableException`. A valid `{}` or absent/null `places` means an
   empty page, preserving the provider's sparse empty-result representation. Unknown
   properties are ignored. No content-type-only rejection is introduced.
2. **R2 - Entries.** Null array entries and entries missing a nonblank ID or display
   name are skipped. Valid siblings survive, with contiguous one-based ranks. Optional
   missing fields remain null. A structural type mismatch rejects the whole page;
   do not salvage a partially deserialized document.
3. **R3 - Containment.** Protocol validation and mapping run inside the adapter's
   expected-failure boundary. Return no businesses from a rejected page, make exactly
   one HTTP attempt, and expose no response body in logs or exception messages. Caller
   cancellation propagates. Do not broadly catch programmer exceptions.
4. **R4 - Run semantics.** Keep `RunSearch`'s existing source-unavailable behavior:
   prior pages survive as Partial, or zero accepted results yields Failed. Quota
   reservations remain counted. Do not persist provider content.

## Out of scope

Response byte limits belong to LG-022, token cycles to LG-023 and diagnostic taxonomy
to LG-025. Attribution parsing still follows LG-011; this spec does not replace its
per-result fallback rule or authorize provider use. No DTO normalization of URLs or ratings.

## Contracts

No SDK, route or authorization change. Keep `IBusinessSource.SearchAsync`,
`BusinessSourcePage`, `SearchRunDto` and `IncompleteReason.SourceUnavailable` unchanged.
Existing Search Write permission and organization resolution remain authoritative.
`TextSearchResponse` and `Place` are existing private adapter records, not SDK symbols.

## Domain

No aggregate change or migration. Existing `Search.Stop` chooses Partial/Failed.
All parsing is transient; persisted search references stay provider IDs only.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- `SearchAsync_InvalidSuccessEnvelope_ThrowsSourceUnavailable` - R1/R3; theory covers each invalid envelope and wrong known-property types.
- `SearchAsync_SparseEmptyObject_ReturnsEmptyPage` - R1; theory includes missing/null places and unknown fields.
- `SearchAsync_NullOrUnidentifiedEntries_SkipsAndRanksValidSiblings` - R2.
- `SearchAsync_AbsentOptionalFields_PreservesNullValues` - R2.
- `SearchAsync_ProtocolFailure_MakesOneAttemptAndExcludesBody` - R3.
- `SearchAsync_CallerCancellation_PropagatesCancellation` - R3.

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `Handle_RejectedProviderPage_PreservesPriorResultsAndReservations` - R4; theory first/later page and zero/nonzero accepted results.

Scripted HTTP handlers and fake ports only; no network or database. Existing adapter
tests remain regression coverage for request headers and mapping.

## Architecture docs at merge

- `docs/Architecture/08-Testing-Strategy.md`: adapter protocol cases and deterministic test seam.
- `docs/Architecture/09-Persistence-and-CQRS.md`: malformed pages use the existing incomplete-run lifecycle.

## Plan

LG-021 first; LG-022 and LG-025 subsequently edit the same adapter and must follow it. One coherent adapter commit includes protocol guards and caller-facing lifecycle regression tests. No migration, SDK change or deployment order. Existing attribution work from LG-011 must be preserved if already merged.

### Pre-code review (2026-11-04)

Independent spec-reviewer: specs_026_030. Independent tech-lead: specs_031_035. Both read the actual source; accepted findings and dispositions are recorded below. Both independent reviewers rechecked fixes and audited the completed plans: READY-FOR-IMPLEMENT. No implementation or runtime verification is claimed.

No blocking findings. Protocol and sparse-empty behavior accepted.

## Tasks

Wave 1: 1.

- [x] 1. Validate and map provider envelopes in GooglePlacesTextSearch.cs; extend adapter tests and RunSearchTests.cs; update stated architecture docs and registrations. Ship `SearchAsync_InvalidSuccessEnvelope_ThrowsSourceUnavailable`, `SearchAsync_SparseEmptyObject_ReturnsEmptyPage`, `SearchAsync_NullOrUnidentifiedEntries_SkipsAndRanksValidSiblings`, `SearchAsync_AbsentOptionalFields_PreservesNullValues`, `SearchAsync_ProtocolFailure_MakesOneAttemptAndExcludesBody`, `SearchAsync_CallerCancellation_PropagatesCancellation`, `Handle_RejectedProviderPage_PreservesPriorResultsAndReservations`. Build affected projects and run these deterministic suites with RepoLint. Migration: none; published SDK: unchanged. Depends on: none

## Review

Independent pre-code spec review and technical review completed 2026-11-04; fixes verified and plans audited READY-FOR-IMPLEMENT.

Implementation review (2026-11-07), `review=none` (owner's default): the range changes an `*.Infrastructure` project, so `security-reviewer` ran round 1 alone - verdict PASS, no findings. No round 2. Not reviewed by code, UI or UX reviewers: review=none (owner's default).

## Open questions

- None unanswered: retain current sparse-empty semantics and existing source-unavailable contract; decisions follow the inspected adapter and `RunSearch` rather than adding a product state.
