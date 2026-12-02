# LG-029 - LeadGen password policy messages

- **Status:** Implemented
- **Tier:** 2 - auth failure presentation, without changing credential policy.
- **Services:** LeadGen.Web
- **Depends on:** LG-028 (shared AuthState/account-form files; serialize implementation)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md; docs/Architecture/08-Testing-Strategy.md

## Problem

`AuthState.ChangePasswordAsync` maps every 400 to a short-password assertion and
hardcodes twelve characters. `AccountMessages.ForAcceptInvitation` and
`ForResetPassword` describe every 400 as minimum length. Access's existing
`Credentials/PasswordPolicy.cs` makes MinimumLength configurable and also rejects
more than 256 characters. The BFF passes a status rather than policy metadata, so
the current specific explanation is unsupported. This scope corrects client text;
it does not duplicate LG-006's auth behavior or create a policy-discovery feature.

## Outcome

1. **R1 - Policy-neutral rejection.** For 400 on change-password, invitation and
   reset-password show exactly `That password does not meet the password requirements.`
   Never infer the configured minimum, maximum or reason from the HTTP status.
2. **R2 - Existing distinctions.** Preserve 401/403 session/current-password handling,
   invalid-or-expired link equivalence, throttling text and generic failures.
   Do not display raw service bodies or distinguish unknown/used/expired links.
3. **R3 - One message source.** Reuse a shared AccountMessages policy-rejection
   constant from all three mappings. No client-side numerical policy is introduced;
   existing required and confirmation checks remain, and the server is authoritative.
4. **R4 - Visible hint.** Replace ChangePassword.razor's `Choose one of at least twelve
   characters.` with `Choose a new password that meets your organization's password
   requirements.` from a shared AccountMessages constant. Preserve its preceding
   forced-password explanation; no configured numeric minimum is implied.

## Out of scope

Policy SDK/API/endpoint, changing Access PasswordPolicy, new password composition
rules or validation, Platform wording, success flow and LG-028 submission recovery.

## Contracts

No SDK/BFF contract change. Existing `AccountMessages.ForAcceptInvitation` and
`ForResetPassword` keep signatures; add `public const string PasswordPolicyRejected`
with R1 text. Existing `AuthState.ChangePasswordAsync` returns that constant for 400.
Do not add an Application/Domain project reference from Web. Files touched:
`Auth/AccountMessages.cs`, `Auth/AuthState.cs`, `Pages/ChangePassword.razor` and
their existing tests. Add `public const string PasswordPolicyHint` with R4 text.

## Domain

No domain change/migration. `PasswordPolicy.MinimumLength` and MaximumLength=256
remain authoritative and are cited as evidence only, never copied into client logic.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:
- ForAcceptInvitation_BadRequest_UsesPolicyNeutralMessage (R1,R3)
- ForResetPassword_BadRequest_UsesPolicyNeutralMessage (R1,R3)
- ChangePasswordAsync_BadRequest_UsesSharedPolicyNeutralMessage (R1,R3)
- AccountMessages_KnownNonPolicyRefusals_PreservesExistingDistinctions (R2)
- ChangePasswordAsync_UnauthorizedOrForbidden_PreservesSessionAndPasswordDistinctions (R2)
- PasswordPolicyHint_ConfigurablePolicy_MakesNoNumericPromise (R4)

Extend existing AccountMessagesTests/AuthStateTests with scripted responses; no
real Access host is needed because the correction depends only on response status.
Final browser review verifies the actual ChangePassword hint renders the shared text.

## Architecture docs at merge

- `05-BFF-Topology.md`, LeadGen frontend: policy-neutral credential validation messages.
- `08-Testing-Strategy.md`, LeadGen.Web: 400 mapping regression coverage.

## Plan

Implement LG-028 first because both edit AuthState and account-form behavior. One small follow-on commit changes only copy/mapping and regressions.

No migration, published SDK change or deployment-order requirement. Files: AccountMessages, AuthState, ChangePassword.razor and existing account tests.
Use existing xUnit v3/NSubstitute/Shouldly; no new test packages.

## Tasks

Wave 1: 1. One commit, bounded to at most twelve files and 1500 changed lines.

- [x] 1. Centralize policy-neutral 400 rejection and visible hint copy, retaining known refusal distinctions and existing input validation. Ship every acceptance test: `ForAcceptInvitation_BadRequest_UsesPolicyNeutralMessage`, `ForResetPassword_BadRequest_UsesPolicyNeutralMessage`, `ChangePasswordAsync_BadRequest_UsesSharedPolicyNeutralMessage`, `AccountMessages_KnownNonPolicyRefusals_PreservesExistingDistinctions`, `ChangePasswordAsync_UnauthorizedOrForbidden_PreservesSessionAndPasswordDistinctions`, `PasswordPolicyHint_ConfigurablePolicy_MakesNoNumericPromise`. Build LeadGen.Web and run Kmg.Lumini.LeadGen.Web.UnitTests; update stated architecture sections and docs index at close-out. Final review owns browser checks. Depends on: none

## Review

Pre-code independent spec-review by specs_031_035 and technical review by root on
2026-11-04 completed; author verified findings in the cited existing source files.
SR29-1: corrected the visible twelve-character hint as well as error text; TL29 confirmed shared-file ordering. All listed corrections are incorporated. Independent narrow spec re-review and plan
audit by specs_031_035, plus root technical re-review/plan audit, passed on
2026-11-04: exact contracts settled, no unanswered design questions, every acceptance
name assigned once and tasks bounded. Ready for implementation after stated prerequisites.
Not reviewed: review=none (owner's default). The security-reviewer was not run: the change is message copy only, with no auth logic. The implementer replaced the old test `ForResetPassword_BadRequest_SaysPolicy` with the acceptance test `ForResetPassword_BadRequest_UsesPolicyNeutralMessage`. Browser checks were not performed.

## Open questions

- Policy rejection wording? DECIDED by independent product-owner (specs_031_035): R1 text follows configurable minimum and maximum in Access PasswordPolicy; no minimum can be inferred from status alone.
