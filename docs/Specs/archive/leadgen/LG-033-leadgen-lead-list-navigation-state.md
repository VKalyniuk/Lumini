# LG-033 - LeadGen Lead list navigation state

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** LG-009, LG-031, LG-032
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: Web-only list navigation consumes already-decided queries without changing auth,
SDK, persistence or deployment.

## Problem

LG-009 proposes `Pages/Leads.razor` and `Pages/LeadDetail.razor`; neither exists
in current Web. Its list reset/paging rule does not decide browser Back, reload,
or a direct list URL with applied state. LG-031/032 add a reference filter and sort,
so losing page/filter intent while inspecting a Lead makes UF-05 triage cumbersome.
This slice specifies state serialization; it does not rewrite their query semantics.

## Outcome

1. **R1 - Allowlist.** /leads accepts only list-state keys `status`, `skip`,
   `reference`, `sort`. Use status tokens new/reviewing/qualified/notInterested,
   sort tokens createdNewest/createdOldest/updatedNewest, decimal Skip >=0 and
   reference normalized as LG-031. Take remains 50. Omit default/absent values.
   Reject duplicate known keys, malformed/overflow Skip, invalid tokens or overlong
   normalized reference by resetting the complete state to defaults and replacing
   the URL; never partly apply invalid intent or issue a write.
2. **R2 - Apply and paging.** Draft controls do not alter URL. Apply creates a
   canonical list URL with Skip=0 and all applied status/reference/sort. Clear creates
   /leads. Page navigation retains filters/sort with Skip in multiples of 50; a
   nonmultiple incoming Skip resets to defaults. Percent-decode once through the
   framework; canonical serialization percent-encodes reference exactly once.
   Unknown keys are ignored and removed by canonical replacement, never forwarded
   to SDK or interpreted as organization, returnUrl or destination.
3. **R3 - Back and reload.** Applying/page changes push history; canonical cleanup
   replaces it. Browser Back/Forward and reload parse the location, fetch one scoped
   GET for that intent and ignore old generations. Detail navigation uses the normal
   entity URL and browser Back returns to the prior list URL; no arbitrary returnUrl,
   note draft cache or provider-content cache. Direct detail/create/edit navigation
   keeps LG-009's default return behavior.
4. **R4 - Context isolation.** Initial AuthState Unknown-to-Ready hydration establishes
   the context and then adopts the valid incoming list URL; it does not reset it.
   After context establishment, an organization/session/Read change clears
   list memory and replaces the current list URL with /leads before a new fetch.
   Ignore old completions. A past URL later reopened manually is a fresh authorized
   query over the current organization, never restored rows or organization authority.
   Incoming URLs never choose/switch an organization.
5. **R5 - Empty page recovery.** After a successful GET with Skip>0 and no rows,
   replace only Skip with zero, fetch once and retain filters/sort. A zero-row page
   at Skip=0 shows the ordinary no-match/empty state. Failed reads do not trigger
   this recovery or loop. This handles ordinary concurrent deletion/filter changes
   without claiming snapshot paging.

## Out of scope

Search-history URL state (LG-018 deliberately remains memory-only), saved presets,
arbitrary redirect targets, organization IDs, provider content, notes, browser storage,
write replay and changing create/edit Cancel behavior.

## Contracts

No SDK or proxy change. Consume existing `GetLeadsQuery` plus LG-031/032 fields.
Proposed pure Web `Leads/LeadListLocation.cs` parses/serializes a typed intent;
proposed `Leads/LeadListNavigationState.cs` owns generation and single empty-page
recovery. Integrate LG-009/031/032 `Pages/Leads.razor` using NavigationManager
location changes; unsubscribe on dispose. These symbols are proposed.
Actual `Auth/AuthState.cs` supplies Changed and ActiveOrganizationId, and its server
grants remain authoritative. Do not change AuthState or session storage keys.
A reference in the URL is retained content-free identity as in LG-009 create URLs;
no title/contact/note is serialized.

## Domain

No aggregate, events or migration. Query-only UI navigation leaves active-organization
server scope and last-write-wins triage untouched.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `LeadListLocation_ValidAllowlistedState_RoundTripsCanonicalIntent` (R1-R2)
- `LeadListLocation_InvalidDuplicateOverflowOrOversizedInput_ResetsAllDefaults` (R1-R2)
- `LeadListLocation_UnknownOrRedirectKeys_RemovesWithoutForwarding` (R2)
- `LeadListNavigation_ApplyClearOrPage_UsesCorrectHistoryAndIntent` (R2-R3)
- `LeadListNavigation_BackReloadOrLateReply_LoadsOnlyCurrentIntent` (R3)
- `LeadListNavigation_ContextChange_ClearsMemoryAndReplacesCurrentUrl` (R4)
- `LeadListNavigation_InitialAuthHydration_PreservesValidIncomingUrl` (R3-R4)
- `LeadListNavigation_EmptyNonzeroPage_RecoversOnceWithoutLoop` (R5)

Final review browser matrix covers detail/Back, Back/Forward across two applied
filters, reload, malformed direct URLs, escaping of literal %, &, + and Unicode,
organization switch and one empty-page recovery. Verify the actual framework
location event and Razor bindings; pure helper tests alone do not prove navigation.

## Architecture docs at merge

- `05-BFF-Topology.md`: canonical Lead list URL keys, context reset and browser history.
- `08-Testing-Strategy.md`: location-state helpers and browser navigation checks.

## Plan

One coherent Web commit: location codec, navigation coordinator, existing list wiring
and eight tests; no server changes. Build Web/test project, run the assigned tests
and RepoLint; perform browser matrix at final review. Implement LG-031/032 first
because this change serializes their applied state. No deployment order or migration.

## Tasks

Wave 1: 1.

- [x] 1. Add LeadListLocation.cs and LeadListNavigationState.cs; integrate Pages/Leads.razor and add LeadListLocationTests.cs / LeadListNavigationStateTests.cs with `LeadListLocation_ValidAllowlistedState_RoundTripsCanonicalIntent`, `LeadListLocation_InvalidDuplicateOverflowOrOversizedInput_ResetsAllDefaults`, `LeadListLocation_UnknownOrRedirectKeys_RemovesWithoutForwarding`, `LeadListNavigation_ApplyClearOrPage_UsesCorrectHistoryAndIntent`, `LeadListNavigation_BackReloadOrLateReply_LoadsOnlyCurrentIntent`, `LeadListNavigation_ContextChange_ClearsMemoryAndReplacesCurrentUrl`, `LeadListNavigation_InitialAuthHydration_PreservesValidIncomingUrl`, `LeadListNavigation_EmptyNonzeroPage_RecoversOnceWithoutLoop`. Register files and update indexed docs. Depends on: none

## Review

Pre-code independent spec review and plan audit: root. Independent technical review
and plan audit: specs_021_025. Both completed 2026-11-04 against the actual code and
declared predecessor designs; the narrow re-review confirmed all accepted fixes.
TL033-1 accepted: initial auth hydration adopts a valid incoming URL; subsequent
established-context changes clear it. The added hydration test belongs to task 1.
Task waves and acceptance assignments audited; ready for implementation after prerequisites.
Security review round 1 (security-reviewer, range 92a05d10..273ff395): PASS, no findings. Other reviewers: not run, review=none (owner's default).

Implementer choices: known keys match case-insensitively (a duplicate in another case resets the whole URL) while tokens are case-sensitive; `+` is read as a space and a literal `+` is written `%2B`; a skip above `int.MaxValue` less 50 counts as overflow; the context key is (ActiveOrganizationId, Email, Grants.ShowsLeads), with Email standing in for session identity because AuthState exposes none; Refresh pushes the same filters at skip 0 as a page change; Apply, Clear and Refresh landing on the current URL reload without adding a history entry; `LeadHistory` gained `LoadAppliedAsync`. The browser matrix was not performed.

## Open questions

- Persist filters where? Default proposed by independent product-owner (specs_026_030): strict URL allowlist including normalized reference/sort, consistent with LG-009 reference IDs; notes/provider content excluded.
- Coexistence with LG-031/032? Decided by independent tech-lead (root): declare both dependencies and preserve their filters/sort instead of silently discarding them.
