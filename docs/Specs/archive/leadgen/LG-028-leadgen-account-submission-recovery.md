# LG-028 - LeadGen account submission recovery

- **Status:** Implemented
- **Tier:** 2 - account/auth presentation and failure classification.
- **Services:** LeadGen.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md; docs/Architecture/08-Testing-Strategy.md

## Problem

`Pages/SignIn.razor` and `ChangePassword.razor` set `busy` before awaiting AuthState
without `finally`; HTTP/JSON/session-refresh failures leave forms stuck and retain
password fields. Their handlers do not reject a repeated event while busy. Invitation,
ResetPassword and ForgotPassword catch exceptions/finally but also lack a handler-level
busy guard. `AuthState.SignInAsync` labels every unrecognized non-success response as
wrong credentials, including server faults. FR-UX-01 requires clear error states;
LG-006's live-token policy must survive a server failure.

## Outcome

1. **R1 - Single flight.** Each account form rejects another submit synchronously
   while its submission is pending, even if called without the disabled DOM button.
   Existing required-field/confirmation validation runs before dispatch.
2. **R2 - Recoverable failure.** Network failures, HTTP timeout and malformed JSON
   leave a generic alert and release busy state in `finally`; no raw exception,
   response body, token or password is displayed. An explicit later user submit is
   possible; no automatic retry of any account write is added.
3. **R3 - Secret clearing.** SignIn and ChangePassword clear their existing password
   fields in `finally` on every completion path, preserving their current intended
   lifetime. Other account forms retain their existing input policy. Passwords are
   passed only to the existing callback, never stored in the new submission state.
4. **R4 - Truthful sign-in errors.** Keep current 401 credential-mismatch, 403
   application-access and 429 throttling text. Other HTTP failures use
   `Sign-in is temporarily unavailable. Try again.`; do not imply bad credentials
   or expose whether an account exists. Network/timeout/JSON failures on sign-in use
   the same unavailable text. Other forms use existing specific failure text where
   available, otherwise `The request could not be completed. Try again.`
5. **R5 - Auth policy.** Preserve AuthState's current token transitions and all
   success navigation. A failed post-write refresh is a failure to confirm context,
   never proof that the credential write rolled back. Show the generic failure and
   do not replay the write; existing gate/retry can reconcile the current session.

## Out of scope

Session-state generation redesign, new auth endpoints, password-policy validation,
policy rejection copy (LG-029), credential retries, bUnit/new packages and account
feature additions. No new retained secret storage or logging.

## Contracts

Existing BFF `/auth/sign-in`, `/auth/change-password`, `/auth/invitation`,
`/auth/reset-password`, `/auth/forgot-password` requests/responses remain unchanged.
`AuthState.SignInAsync`/`ChangePasswordAsync` signatures remain `Task<string?>`.
Add `Auth/AccountSubmissionState.cs`: `bool IsBusy`, `string? Message`,
`Task<bool> RunAsync(Func<Task<string?>> submit, string unavailableMessage, Action? clearSecrets = null)`.
Return false without invoking callback when busy; return true only if callback
completes with null message. Catch HttpRequestException, TaskCanceledException and
System.Text.Json.JsonException into supplied generic message, release IsBusy in
finally; unexpected programming exceptions propagate after cleanup. Invoke clearSecrets
only for the dispatched operation (never busy reentry), on success, refusal or exception.
Clear IsBusy before invoking cleanup; a throwing cleanup still leaves the state idle
and propagates after the submission completes. State stores no
callback after completion. Pages wrap their existing submit/success decisions in
this helper and use its message/busy state. Existing page catches must not bypass
single-flight or convert an unsuccessful helper result into navigation.

## Domain

No backend/domain/persistence change or migration. No session-token removal is added.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:
- RunAsync_ReenteredBeforeCompletion_InvokesSubmissionOnce (R1)
- RunAsync_NetworkTimeoutOrJsonFailure_ReleasesBusyAndShowsGenericMessage (R2)
- RunAsync_ExplicitRetryAfterFailure_CanSubmitAgain (R2)
- RunAsync_UnexpectedException_ReleasesBusyAndPropagates (R2)
- RunAsync_SuccessRefusalOrFailure_CallsSecretCleanupOnce (R3)
- RunAsync_BusyReentry_DoesNotClearActiveSecrets (R1,R3)
- RunAsync_SecretCleanupThrows_RemainsIdleAndPropagates (R3)
- SignInAsync_ServerFailure_UsesUnavailableMessageWithoutDiscardingToken (R4,R5)
- SignInAsync_KnownRefusal_PreservesCredentialAccessAndThrottleMessages (R4)
- RunAsync_RefreshFailsAfterWrite_DoesNotReplayOrClaimSuccess (R5)

SignIn and ChangePassword supply their field-reset action as clearSecrets; other
pages omit it. Unit tests assert callback execution and ordering through RunAsync, not
source-text assertions; final browser review exercises all five actual page handlers,
repeat Enter, failed fetch and successful navigation without a new test framework.

## Architecture docs at merge

- `05-BFF-Topology.md`, LeadGen frontend: single-flight account forms and recoverable failures.
- `08-Testing-Strategy.md`, LeadGen.Web: account submission failure/single-flight coverage.

## Plan

One coherent task owns helper plus all account form call sites; no production SDK/server changes. Keep the change below twelve files by grouping new helper tests in one file and extending existing AuthStateTests.

No migration, published SDK change or deployment-order requirement. Files: AccountSubmissionState, five account pages, AuthState and account tests.
Use existing xUnit v3/NSubstitute/Shouldly; no new test packages.

## Tasks

Wave 1: 1. One commit, bounded to at most twelve files and 1500 changed lines.

- [x] 1. Implement the shared single-flight submission/cleanup helper, wire all five forms and truthful sign-in fault classification with scripted regressions. Ship every acceptance test: `RunAsync_ReenteredBeforeCompletion_InvokesSubmissionOnce`, `RunAsync_NetworkTimeoutOrJsonFailure_ReleasesBusyAndShowsGenericMessage`, `RunAsync_ExplicitRetryAfterFailure_CanSubmitAgain`, `RunAsync_UnexpectedException_ReleasesBusyAndPropagates`, `RunAsync_SuccessRefusalOrFailure_CallsSecretCleanupOnce`, `RunAsync_BusyReentry_DoesNotClearActiveSecrets`, `RunAsync_SecretCleanupThrows_RemainsIdleAndPropagates`, `SignInAsync_ServerFailure_UsesUnavailableMessageWithoutDiscardingToken`, `SignInAsync_KnownRefusal_PreservesCredentialAccessAndThrottleMessages`, `RunAsync_RefreshFailsAfterWrite_DoesNotReplayOrClaimSuccess`. Build LeadGen.Web and run Kmg.Lumini.LeadGen.Web.UnitTests; update stated architecture sections and docs index at close-out. Final review owns browser checks. Depends on: none

## Review

Pre-code independent spec-review by specs_031_035 and technical review by root on
2026-11-04 completed; author verified findings in the cited existing source files.
SR28-1/TL28-1: optional clearSecrets callback specifies testable finally ownership and excludes busy reentry. All listed corrections are incorporated. Independent narrow spec re-review and plan
audit by specs_031_035, plus root technical re-review/plan audit, passed on
2026-11-04: exact contracts settled, no unanswered design questions, every acceptance
name assigned once and tasks bounded. Ready for implementation after stated prerequisites.
Security review round 1 (security-reviewer, range 3d15f4c2..f4431b82): PASS, no findings. Other reviewers: not run, review=none (owner's default). Browser checks were not performed.

Implementer choices (within the contract):
- ChangePassword, Invitation and ResetPassword pass the generic `AccountMessages.RequestFailed` as the unavailable message, so a failed refresh after the write does not claim the write failed (R5).
- The pages' old `catch (Exception)` is removed; unexpected exceptions propagate after cleanup, per the helper contract.
- A 400 on sign-in now shows the unavailable text (only 401 is the credential mismatch).

## Open questions

- Failure copy/classification? DEFAULT-PROPOSED by independent product-owner (specs_031_035): generic transport text and unavailable sign-in 5xx; FR-UX-01 and existing non-enumerating defaults, no durable product-policy change.
- Secret cleanup seam? DECIDED by independent tech-lead (root, 2026-11-04): optional finally callback only for the dispatched operation; clear busy first so cleanup cannot strand state.
