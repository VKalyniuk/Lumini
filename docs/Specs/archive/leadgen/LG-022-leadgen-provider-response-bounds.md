# LG-022 - LeadGen provider response bounds

- **Status:** Implemented
- **Tier:** 2 - provider I/O bounds and deployment configuration across Application/Infrastructure.
- **Services:** LeadGenSearch
- **Depends on:** LG-021; preserve LG-011 attribution if present.
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md; docs/Architecture/09-Persistence-and-CQRS.md

## Problem

`GooglePlacesTextSearch.SearchAsync` uses default `HttpClient.SendAsync` completion,
which buffers the body before `ReadFromJsonAsync`. `PlacesOptions` has a request
timeout but no byte bound; a small requested page size does not bound a hostile or
broken upstream body. Existing source requirements section 9 calls for bounded work.

## Outcome

1. **R1 - Budget.** Add proposed `PlacesOptions.MaxResponseBytes`, default 1048576
   (1 MiB), a positive Int32 deployment setting per provider page. It bounds bytes read
   from the content stream presented by HttpClient, after any configured decompression.
   This is a reversible defensive default, not a measured Google response maximum.
   Invalid configured values fail startup without logging configuration values.
2. **R2 - Read.** Use `ResponseHeadersRead`; if Content-Length exceeds the budget,
   refuse without reading the body. A length at/below budget is advisory: absent,
   chunked or understated lengths still get a bounded read. Read at most budget plus
   one bytes using overflow-safe arithmetic; exactly budget is allowed if valid JSON,
   the next byte rejects. Never hand an unbounded content stream to deserialization.
3. **R3 - Lifetime.** One linked per-page deadline covers headers and body reads,
   using existing `PlacesOptions.RequestTimeout` and injected `TimeProvider`.
   HttpClient.Timeout alone is insufficient after ResponseHeadersRead. Link the caller
   token; caller cancellation propagates, adapter deadline becomes source unavailable,
   and `RunSearch`'s total deadline still becomes Timeout. Dispose response, stream,
   temporary buffers and deadline resources on all paths; no background drain.
4. **R4 - Failure.** Oversize response becomes existing
   `BusinessSourceUnavailableException` with a fixed safe message; no payload, API key,
   URL, query or continuation token is logged. No retry or quota refund. RunSearch
   preserves previous pages as Partial or stores Failed with no accepted results.

## Out of scope

Request-body limits, aggregate business-field lengths, concurrency limiting and social
discovery bodies. LG-021 owns protocol validity; LG-025 owns finite diagnostic categories.
No changes to provider selection, retention or LG-011 capability gating.

## Contracts

No SDK/route/auth changes. Add only the deployment setting `Places:MaxResponseBytes`.
Proposed private bounded-reading code stays Infrastructure; Application consumes the
existing `IBusinessSource` and safe source-unavailable exception. Keep no-retry client
registration. Existing constructor changes for TimeProvider are internal DI only.

## Domain

No aggregate or database schema change; no migration. Failures use existing
`Search.Stop(SourceUnavailable, ...)`. Already reserved work remains counted.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- `Read_ResponseBudgetMissing_UsesOneMiBDefault` - R1.
- `Read_NonpositiveResponseBudget_RejectsConfigurationSafely` - R1.
- `SearchAsync_DeclaredOversize_DoesNotReadBody` - R2.
- `SearchAsync_UndeclaredOrUnderstatedLength_ReadsAtMostBudgetPlusOne` - R2; adversarial stream counts reads.
- `SearchAsync_ExactBudgetValidJson_AcceptsPage` - R2.
- `SearchAsync_BodyDeadlineExpires_DisposesAndThrowsSourceUnavailable` - R3; fake time, blocked stream, no sleeps.
- `SearchAsync_CallerCancelsBodyRead_DisposesAndPropagates` - R3.
- `SearchAsync_OversizeBody_DisposesMakesOneAttemptAndExcludesContent` - R4.

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `Handle_ResponseBudgetFailure_PreservesPriorPagesAndReservations` - R4.
- `Handle_TotalDeadlineDuringBodyRead_StoresTimeout` - R3.

## Architecture docs at merge

- `docs/Architecture/08-Testing-Strategy.md`: bounded stream and fake deadline tests.
- `docs/Architecture/09-Persistence-and-CQRS.md`: configured page budget, deadlines and reservation semantics.

## Plan

Implement after LG-021 because both change GooglePlacesTextSearch.cs; LG-024 follows this spec because both validate PlacesOptions. One coherent commit joins the bounded read helper, adapter deadline/resource lifecycle, deployment option and assigned tests. Preserve LG-021 envelope rules. No migration or published SDK change; deploy the service with an omitted setting to retain the default, or supply a validated explicit budget.

### Pre-code review (2026-11-04)

Independent spec-reviewer: specs_026_030. Independent tech-lead: specs_031_035. Both read the actual source; accepted findings and dispositions are recorded below. Both independent reviewers rechecked fixes and audited the completed plans: READY-FOR-IMPLEMENT. No implementation or runtime verification is claimed.

No blocking findings. Body deadline, disposal and configurable byte bound accepted.

## Tasks

Wave 1: 1.

- [x] 1. Add MaxResponseBytes/validation to PlacesOptions.cs and bounded response reading plus linked fake-time-testable deadline to GooglePlacesTextSearch.cs; add one private helper if needed and update ConfigureInfrastructure wiring. Ship `Read_ResponseBudgetMissing_UsesOneMiBDefault`, `Read_NonpositiveResponseBudget_RejectsConfigurationSafely`, `SearchAsync_DeclaredOversize_DoesNotReadBody`, `SearchAsync_UndeclaredOrUnderstatedLength_ReadsAtMostBudgetPlusOne`, `SearchAsync_ExactBudgetValidJson_AcceptsPage`, `SearchAsync_BodyDeadlineExpires_DisposesAndThrowsSourceUnavailable`, `SearchAsync_CallerCancelsBodyRead_DisposesAndPropagates`, `SearchAsync_OversizeBody_DisposesMakesOneAttemptAndExcludesContent`, `Handle_ResponseBudgetFailure_PreservesPriorPagesAndReservations`, `Handle_TotalDeadlineDuringBodyRead_StoresTimeout` in their Acceptance projects. Update architecture docs/registrations; build and run assigned suites and RepoLint. Migration: none; published SDK: unchanged; deployment setting: Places:MaxResponseBytes. Depends on: none

## Review

Independent pre-code spec review and technical review completed 2026-11-04; fixes verified and plans audited READY-FOR-IMPLEMENT.

Round 1 (2026-11-08, review=none, owner's default): security-reviewer only, selected by the Infrastructure and configuration change; verdict PASS, no findings. No round 2. code-reviewer did not run: review=none (owner's default).

## Open questions

- Response default? 1 MiB configurable positive budget, default proposed by tech-lead (root advisor, 2026-11-04); defensive bound is reversible and is not claimed as a measured provider size.
