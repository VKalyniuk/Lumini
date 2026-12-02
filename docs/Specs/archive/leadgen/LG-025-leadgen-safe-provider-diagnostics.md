# LG-025 - LeadGen safe provider diagnostics

- **Status:** Implemented
- **Tier:** 2 - security-sensitive exception containment across Application/Infrastructure.
- **Services:** LeadGenSearch
- **Depends on:** LG-021, LG-022, LG-024 (shared adapter/options integration).
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md; docs/Architecture/09-Persistence-and-CQRS.md

## Problem

`GooglePlacesTextSearch.SearchAsync` logs only exception type names, but wraps caught
transport/JSON exceptions as `BusinessSourceUnavailableException.InnerException`.
Those exception messages can contain arbitrary provider details or request URLs.
Current adapter tests check rendered log messages, leaving the thrown exception graph
and structured log properties unpinned. LG-020 plans pilot verification; this spec
removes the production diagnostic leak path rather than only checking it manually.

## Outcome

1. **R1 - Finite classification.** Add proposed public Application enum
   `BusinessSourceFailureKind` with MissingConfiguration=0, HttpStatus=1, Transport=2,
   RequestTimeout=3, InvalidResponse=4 and ResponseTooLarge=5. Add proposed `FailureKind`
   property and enum constructor to existing `BusinessSourceUnavailableException`.
   Preserve the existing message/inner constructor for source compatibility; the Google
   adapter exclusively uses the new constructor with fixed messages and no inner exception.
   LG-021 invalid envelopes use InvalidResponse; LG-022 size failures use ResponseTooLarge.
2. **R2 - Safe exception boundary.** Adapter-owned failures expose only a fixed
   classification-derived message and optional numeric HTTP status; no raw transport,
   parser or provider exception graph crosses the adapter boundary. Keep unexpected
   programming exceptions visible. Caller cancellation propagates unchanged, is not
   wrapped and emits no failure event. Distinguish adapter request timeout from
   cancellation of the supplied run/caller token, preserving current RunSearch handling.
3. **R3 - Event.** Emit exactly one structured `ProviderRequestFailed` event per
   failed adapter invocation, with stable EventId 2101, fixed Source=google-places,
   FailureKind, and optional integer StatusCode. For HttpStatus, retain the exact
   current predicate: Warning for 429 or status >=500, Error for every other
   unsuccessful status, including 3xx. Other failure
   kinds use Warning. Missing configuration makes no HTTP call. No exception object
   is attached to the log event. Success emits no failure event.
4. **R4 - Exclusions.** Never emit API key, query, location, response body, URL,
   page token, provider fields, authorization token or organization identifier in this
   adapter's failure event, including structured values and scopes it creates. Do not
   add request/header/body logging, metric labels or diagnostic endpoints. Framework
   telemetry is outside this event's guarantee and is separately verified by LG-020.
5. **R5 - Run compatibility.** `RunSearch` continues catching the existing exception
   type and returning the coarse public SourceUnavailable reason, preserving prior
   pages, counted reservations and cancellation behavior. FailureKind is not serialized,
   persisted or exposed through SDK/API DTOs. No retry or provider failover.

## Out of scope

Global telemetry pipeline changes, dashboards, exception middleware refactors, quota
alerts and new public failure codes. LG-021 owns protocol validity, LG-022 bounded
reads, LG-020 pilot checks, and LG-040 automated performance checks.

## Contracts

No SDK, endpoint or auth change. The exception and new enum are Application symbols;
the adapter references Application as it already does. The new enum is proposed and
does not exist today. Existing exception constructor remains available; its use by
other adapters does not inherit a false claim that arbitrary inner exceptions are safe.

Exact proposed Application API: constructor
`BusinessSourceUnavailableException(BusinessSourceFailureKind failureKind, int? statusCode = null)`,
read-only `BusinessSourceFailureKind? FailureKind` and `int? StatusCode`. The legacy
`(string message, Exception? innerException = null)` constructor sets both new properties
null and preserves its existing message/inner behavior. The classified constructor rejects
undefined kinds, requires StatusCode in 100..599 only for HttpStatus and null for all
other kinds. Its InnerException is always null. Its exact messages by enum order are
`Places source is not configured.`, `Places source returned an unsuccessful status.`,
`Places source transport failed.`, `Places source request timed out.`,
`Places source response was invalid.`, and `Places source response was too large.`
The status integer is a property, never interpolated into the message.

## Domain

No domain, data shape or migration change. No diagnostic payload is stored with
Search, Lead, usage counters or business identities.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `BusinessSourceUnavailableException_ClassifiedFailure_ContainsOnlyFixedSafeDetails` - R1/R2.
- `BusinessSourceUnavailableException_LegacyConstructor_PreservesSourceCompatibility` - R1.
- `BusinessSourceUnavailableException_InvalidClassification_RejectsInvalidKindOrStatus` - R1/R2 and Contracts.
- `Handle_ClassifiedProviderFailure_ReturnsOnlyExistingPublicReason` - R5; prior pages and reservation counts.

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- `SearchAsync_ExpectedFailure_EmitsOneFiniteClassifiedEvent` - R1/R3; theory for all reachable failure kinds.
- `SearchAsync_NonSuccessStatus_UsesExistingSeverityPolicy` - R3; include 3xx, 400, 403, 429 and 5xx.
- `SearchAsync_AdversarialExceptionAndBody_ExcludesSecretsFromExceptionGraphAndStructuredLog` - R2/R4; sentinel strings in transport message, parser input, query, key, URL and token.
- `SearchAsync_CallerCancellation_PropagatesWithoutFailureEvent` - R2.
- `SearchAsync_UnexpectedProgrammingException_RemainsVisible` - R2.
- `SearchAsync_Success_EmitsNoFailureEvent` - R3.
- `SearchAsync_MissingConfiguration_DoesNotSendRequest` - R3.

Capture event ID, template, state values, scopes and attached exception, not only
formatted text. Scripted handler and fake logger; no external I/O.

## Architecture docs at merge

- `docs/Architecture/08-Testing-Strategy.md`: exception-graph and structured-state diagnostic coverage.
- `docs/Architecture/09-Persistence-and-CQRS.md`: coarse public failure versus transient finite internal diagnostic kind.

## Plan

Implement after LG-021/LG-022 and LG-024 because their adapter/options work must not be overwritten. First add the compatible Application exception metadata, then convert the adapter paths and structured log capture. Each commit builds and ships its own assigned tests. No migration, SDK or topology change; one service deployment.

### Pre-code review (2026-11-04)

Independent spec-reviewer: specs_026_030. Independent tech-lead: specs_031_035. Both read the actual source; accepted findings and dispositions are recorded below. Both independent reviewers rechecked fixes and audited the completed plans: READY-FOR-IMPLEMENT. No implementation or runtime verification is claimed.

SR25 major accepted: decide exact classified constructor, nullable legacy metadata, fixed messages and kind/status validation. TL25 accepted: retain actual existing HTTP severity predicate, including Error for 3xx.

## Tasks

Wave 1: 1. Wave 2: 2.

- [x] 1. Add proposed Sources/BusinessSourceFailureKind.cs and the exact classified constructor/properties to BusinessSourceUnavailableException.cs, retaining the legacy constructor. Ship `BusinessSourceUnavailableException_ClassifiedFailure_ContainsOnlyFixedSafeDetails`, `BusinessSourceUnavailableException_LegacyConstructor_PreservesSourceCompatibility`, `BusinessSourceUnavailableException_InvalidClassification_RejectsInvalidKindOrStatus`, `Handle_ClassifiedProviderFailure_ReturnsOnlyExistingPublicReason` in Application.UnitTests. Register the new file; build and run Application tests. Migration: none; published SDK: unchanged. Depends on: none
- [x] 2. Convert every expected GooglePlacesTextSearch failure path to safe classification and single structured EventId2101; extend CapturingLoggerProvider to retain event/state/scopes/exception and add the assigned tests. Ship `SearchAsync_ExpectedFailure_EmitsOneFiniteClassifiedEvent`, `SearchAsync_NonSuccessStatus_UsesExistingSeverityPolicy`, `SearchAsync_AdversarialExceptionAndBody_ExcludesSecretsFromExceptionGraphAndStructuredLog`, `SearchAsync_CallerCancellation_PropagatesWithoutFailureEvent`, `SearchAsync_UnexpectedProgrammingException_RemainsVisible`, `SearchAsync_Success_EmitsNoFailureEvent`, `SearchAsync_MissingConfiguration_DoesNotSendRequest`. Update stated architecture docs/index and run Application/Infrastructure suites and RepoLint. Migration: none; published SDK: unchanged. Depends on: 1

## Review

Independent pre-code spec review and technical review completed 2026-11-04; fixes verified and plans audited READY-FOR-IMPLEMENT. Implementation review 2026-11-08 (review=none, owner's default): security-reviewer round 1 on 5295c913..HEAD - PASS, no findings; no round 2. Code-reviewer not run (review=none). Implementer choices accepted by the integrator: a status outside 100..599 is InvalidResponse; the caught exception set is unchanged (a body-read IOException still propagates unwrapped and unlogged, as before); two templates share EventId 2101 so StatusCode is in the state only for HttpStatus.

## Open questions

- Taxonomy/event identity? Six finite Application categories and EventId 2101, default proposed by tech-lead (root advisor, 2026-11-04); reversible metadata with no existing src collision and no SDK exposure.
- Legacy exception compatibility? Preserve its constructor, but prohibit raw inner exceptions on every adapter path, decided by tech-lead (root advisor, 2026-11-04); compatibility must not retain the observed leak.
