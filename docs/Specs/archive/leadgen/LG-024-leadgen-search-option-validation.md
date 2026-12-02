# LG-024 - LeadGen search option validation

- **Status:** Implemented
- **Tier:** 2 - deployment configuration validation across Application and Infrastructure.
- **Services:** LeadGenSearch
- **Depends on:** LG-022 (shared PlacesOptions validation).
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md; docs/Architecture/09-Persistence-and-CQRS.md

## Problem

`SearchOptions.Read` and `PlacesOptions.Read` bind configuration without validating
operational bounds. Nonpositive result/request limits can make `RunSearch` complete
without source work; invalid timer values fail only during a run or typed HTTP client
creation. `ConfigureApplication.AddApplication` and
`ConfigureInfrastructure.AddInfrastructure` already read these options during composition.
Failing there makes operator mistakes visible before admitting searches.

## Outcome

1. **R1 - Search bounds.** After binding, require `Search:MaxResults` and
   `Search:MaxSourceRequests` greater than zero. Require `Search:Timeout` greater
   than zero and at most 4294967294 milliseconds, the supported timer bound; compare
   TimeSpan values without lossy integer conversion. Reject infinite timeouts.
2. **R2 - Page deadline.** Require `Places:RequestTimeout` greater than zero and
   at most Int32.MaxValue milliseconds, matching HttpClient.Timeout. The request
   timeout need not be less than the total run timeout; linked cancellation already
   enforces the shorter effective deadline.
3. **R3 - Disabled allowance.** Preserve every Int32 value of
   `DailySearchesPerOrganization` and `MonthlySourceRequests`; zero and negative
   values mean disabled, as `EfSearchQuota` and LG-016 already specify. Add no arbitrary
   quota, result or request ceilings. Omitted settings retain their existing defaults.
4. **R4 - Safe startup failure.** `Read` throws InvalidOperationException with a
   fixed message naming only the invalid configuration key, never its value or an
   inner binder exception. Treat conversion errors for these settings the same way;
   reject before either options instance is registered. Startup fails, so no request
   reserves quota or invokes a provider with invalid bounds.
5. **R5 - Compatibility.** Missing/blank API key still permits startup and follows
   `PlacesApiKeyCheck` warning behavior. No changed endpoint, contract, capability,
   BaseAddress policy or live configuration reload. LG-022 validates its new
   MaxResponseBytes at the same composition boundary when implemented.

## Out of scope

Operational maxima tuning, changing default limits, allowance management UI, validating
provider hosts/credentials and configuration hot reload. No requirement to enable Google
search; LG-011 capability switches remain separate.

## Contracts

Deployment keys already exist; validation is the only operator-facing change. No SDK
or authorization change. `SearchOptions.Read` and `PlacesOptions.Read` are existing
public configuration helpers; exceptions are startup failures, not HTTP errors.

## Domain

No aggregate, storage shape or migration change. Existing reservations remain counted;
startup validation never queries or mutates counters.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `Read_NonpositiveSearchBounds_RejectsNamedKey` - R1.
- `Read_SearchTimeoutOutsideTimerRange_RejectsNamedKey` - R1; zero, negative, infinite, too large and exact boundary.
- `Read_NonpositiveAllowance_PreservesDisabledValue` - R3.
- `Read_OmittedSearchSettings_PreservesDefaults` - R3.
- `Read_InvalidSearchConversion_ExcludesValueAndInnerException` - R4.
- `AddApplication_InvalidSearchBounds_FailsDuringComposition` - R4.

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- `Read_RequestTimeoutOutsideClientRange_RejectsNamedKey` - R2; exact boundary and invalid cases.
- `Read_RequestTimeoutLongerThanRunTimeout_RemainsValid` - R2.
- `Read_InvalidPageTimeoutConversion_ExcludesValueAndInnerException` - R4.
- `Read_MissingApiKey_PreservesExistingStartupBehavior` - R5.
- `Read_OmittedPlacesSettings_PreservesDefaults` - R3/R5; exact current base address, empty key and thirty-second timeout, plus LG-022 response default when present.

Tests use in-memory configuration and direct composition; no host startup, PostgreSQL,
HTTP or real time. Existing option-default tests are retained.

## Architecture docs at merge

- `docs/Architecture/09-Persistence-and-CQRS.md`: operational bound validation and disabled quota distinction.
- `docs/Architecture/08-Testing-Strategy.md`: startup configuration boundary tests.

## Plan

Implement after LG-022 to preserve its PlacesOptions response-budget validation; do not implement it twice. One coherent options/composition commit validates both existing settings objects and tests the safe startup boundary. SearchOptions and PlacesOptions keep their current plain singleton registration pattern; no options-framework refactor. No migration or SDK change; correct invalid deployment values before rolling out the stricter startup validation.

### Pre-code review (2026-11-04)

Independent spec-reviewer: specs_026_030. Independent tech-lead: specs_031_035. Both read the actual source; accepted findings and dispositions are recorded below. Both independent reviewers rechecked fixes and audited the completed plans: READY-FOR-IMPLEMENT. No implementation or runtime verification is claimed.

SR24 minor accepted: add explicit omitted-Places-settings default coverage.

## Tasks

Wave 1: 1.

- [x] 1. Validate targeted operational settings/conversions in SearchOptions.Read and PlacesOptions.Read; preserve composition-time invocation and LG-022 MaxResponseBytes validation. Ship `Read_NonpositiveSearchBounds_RejectsNamedKey`, `Read_SearchTimeoutOutsideTimerRange_RejectsNamedKey`, `Read_NonpositiveAllowance_PreservesDisabledValue`, `Read_OmittedSearchSettings_PreservesDefaults`, `Read_InvalidSearchConversion_ExcludesValueAndInnerException`, `AddApplication_InvalidSearchBounds_FailsDuringComposition`, `Read_RequestTimeoutOutsideClientRange_RejectsNamedKey`, `Read_RequestTimeoutLongerThanRunTimeout_RemainsValid`, `Read_InvalidPageTimeoutConversion_ExcludesValueAndInnerException`, `Read_MissingApiKey_PreservesExistingStartupBehavior`, `Read_OmittedPlacesSettings_PreservesDefaults` in their Acceptance projects. Update stated docs; build affected projects, run their suites and RepoLint. Migration: none; SDK: unchanged; deployment: fix invalid bounds before service rollout. Depends on: none

## Review

Independent pre-code spec review and technical review completed 2026-11-04; fixes verified and plans audited READY-FOR-IMPLEMENT.

Round 1 (2026-11-08, review=none, owner's default): security-reviewer only, selected by the Infrastructure and configuration change; verdict PASS, no findings. No round 2. code-reviewer did not run: review=none (owner's default).

## Open questions

- Disabled quotas? Preserve nonpositive allowance semantics and validate only unsafe operational bounds, decided by tech-lead (root advisor, 2026-11-04), consistent with LG-016 and EfSearchQuota.
