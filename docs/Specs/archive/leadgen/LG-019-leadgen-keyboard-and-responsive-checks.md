# LG-019 - LeadGen keyboard and responsive regression checks

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web (test tooling only)
- **Depends on:** LG-006, LG-007, LG-009, LG-010, LG-011, LG-012, LG-013, LG-015, LG-017, LG-018
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: adds a browser verification tool for one frontend, with no production contract,
authorization, deployment or persistence changes. Product defects found by it are
reported against their owning specs; broader fixes require their own scoped work.

## Problem

Document 02 section 11 requires keyboard operation and labeled errors. LG-007/009/015
add dynamic selection, dialogs, expanded details and transient outcomes, but existing
`test/LeadGen/Kmg.Lumini.LeadGen.Web.UnitTests` tests pure decisions with a fake JS
runtime. They cannot prove browser focus, layout or actual live-region markup.
`LeadGen.Web/Components/Dialog.razor` and `wwwroot/js/dialog.js` implement focus
behavior that needs a real DOM. `test/Quant/ui-check` supplies a local browser-tool
precedent, but its public/static-page assumptions do not cover authenticated LeadGen.

## Outcome

1. **R1 - Dedicated runner.** Add a local `test/LeadGen/ui-check` tool that drives
   system Chrome using a development dependency, never script shipped by Web. Keep
   it independent of the Quant runner and its page catalog. Missing browser, fixtures
   or target startup is an explicit setup failure, not a skipped success.
2. **R2 - Fixtures.** Default to a loopback-only running LeadGen BFF serving the real
   built Web client. Intercept its browser-facing auth/API calls in the test driver
   and supply deterministic, synthetic LG-006..018 envelopes. Deny any unexpected
   external request. Exercise Search/Lead read-only and writable contexts in two
   synthetic organizations. No production credentials or provider requests.
   Mocked capability availability is test data, never deployment permission evidence.
3. **R3 - Keyboard journeys.** Use keyboard activation for sign-in form validation,
   organization switcher, new Search, live result selection, inline detail expansion,
   save confirmation, Lead edit/cancel/delete, explicit rerun prefill, allowance
   refresh and history Apply/Clear. Check Tab order, visible focus and appropriate
   accessible names. Selecting a result must not save it; opening a form must not
   submit it. Search Read-only hides Write actions; Lead-only remains usable.
4. **R4 - Dialog focus.** For bulk save and Lead deletion, opening moves focus into
   the modal; Tab/Shift+Tab remain inside; Escape/Cancel closes without a write and
   returns focus to a still-mounted trigger. When a trigger disappears because of
   context/navigation, focus moves to the destination page's meaningful heading or
   primary action. Confirm initiates only the explicit intended write. Repeated
   activation while busy does not dispatch a second request.
5. **R5 - Dynamic states.** Assert labeled fields and error associations; textual
   loading/partial/failed states; one status announcement for save/refresh outcomes;
   expanded-state relationships; distinct Not checked/Not found/Failed social text;
   and selection count including hidden rows. Do not require a particular screen
   reader's speech from a DOM assertion. A focused live row must remain identifiable
   after filtering/sorting; no accidental navigation or focus sent to a hidden row.
6. **R6 - Responsive checks.** Run representative Search list/form/detail and Lead
   list/detail/edit at 360x740, 768x1024 and 1280x800 CSS pixels. At 320 CSS-pixel
   width, controls, notices and text stay readable with no page-wide horizontal
   overflow. A deliberately scrollable result table may scroll inside a labeled
   region. Dialog buttons and form errors remain reachable at 200% browser zoom.
   Use long synthetic references/query/note text and missing optional fields.
7. **R7 - Context and errors.** Delay reads/writes, switch organization and release
   old replies. Assert stale content does not appear, old notes/selections clear and
   POST/PUT/DELETE are not replayed after recovery. Include enveloped failures,
   network loss and capability disabled states. These are Web checks against mocks;
   they do not prove server authorization or real DNS/TLS/egress behavior.
8. **R8 - Evidence.** Emit a machine-readable result with case ID, viewport, outcome
   and failing assertion, plus failure screenshots. Nonzero exit for any failed or
   unexpectedly missing case. Use synthetic data only; no auth headers, storage
   dumps, response-body archives or credential-bearing traces. Output is local and
   ignored by git. Document a short manual keyboard/screen-reader pass separately;
   unchecked manual items stay unchecked. Do not claim general accessibility certification.

## Out of scope

Full standards certification, automated contrast certification, all browser/device
combinations, real Access authorization, provider integration, pipeline changes and
rewriting shared Platform components. Fix only test code in this slice; product
findings identify the owning spec and block that affected acceptance claim.

## Contracts

No public SDK, proxy or product-route changes.

Proposed test-only files: `test/LeadGen/ui-check/package.json`, pinned lockfile,
`check.mjs`, `fixtures.mjs`, `README.md`, `.gitignore`. Use the repository's browser
tooling pattern (`playwright-core` with system Chrome); select and lock a compatible
installed/tested exact version during implementation,
not by copying an unverified version claim from another tool.

Proposed invocation: `npm ci`, then `npm run check -- --base-url <loopback-bff>`
from that directory. `--base-url` must resolve only to a loopback host in this mock
mode; non-loopback targets are refused before navigation. The tool creates a fresh
browser context and cleans up even on assertion failure. Proposed result fields:
`caseId`, `viewport`, `outcome`, `message`, `screenshotPath`; output paths are local.
Record report-level commit, environment and scope (`full` or `partial`) as well.
Repeatable `--case <exact-id>` selects an explicit development smoke subset; each
selected case must exist and pass, and its report is always partial. Without --case,
require the complete case manifest. Partial success never satisfies slice acceptance.

Fixtures match the merged SDK and real session envelope; no fake production endpoint,
query flag, bypass role, token persistence mode or test-only script in `wwwroot`.
Register test-tool files in the matching `Lumini.slnx` folder and update docs index.

Install request interception before the first navigation; block service workers in
the fresh context so they cannot bypass it. Only GET/HEAD requests for the configured
origin's built static assets and SPA documents may reach the BFF. Fulfil every
`/auth` and `/api` request from an explicit fixture, including sign-in/session/current
user bootstrap, or abort and fail the case. Match origin, path and method, not a broad
URL suffix. Follow no external redirect, and reject WebSocket connections. Synthetic
tokens stay in the isolated browser profile; never preload a real session or send
an unhandled mutation to the BFF. Assert request counts at this same boundary.

For the zoom case, record actual browser zoom and resulting CSS viewport. Changing
deviceScaleFactor or applying a CSS transform is not proof of 200% browser zoom.
If system Chrome cannot automate actual zoom, require a documented manual result
for that case; the automated report must mark it Not run and exit nonzero until
the required manual result is attached. Do not substitute a narrow viewport Pass.

Attach manual evidence with `--manual-report <path>`. Its schema is `commit`,
`environment`, `browserVersion`, `capturedAt`, `operator`, and `cases` containing
`caseId`, `outcome`, `evidence`, `zoomPercent`, `cssViewport`. For the required zoom
case, validate matching revision/environment, 200 percent zoom and recorded viewport
and evidence. Missing, mismatched, Not run or Fail evidence keeps the exit nonzero.
A passing attachment produces an explicitly manual result, never an automated Pass.

## Domain

None. Every request that could write is mocked; fixture data has no retained business
content and cannot be mistaken for permission to enable an external capability.

## Acceptance

Browser runner case names (the runner uses repo test-name form for stable IDs):

- `Keyboard_SearchToLeadJourney_RequiresExplicitActivation` (R3)
- `Keyboard_ReadOnlyAndLeadOnlyContexts_ShowOnlyPermittedActions` (R2-R3)
- `Dialog_OpenTabEscapeAndCancel_PreservesFocusWithoutWriting` (R4)
- `Dialog_ConfirmWhileBusy_DispatchesOnlyOneIntendedWrite` (R4)
- `DynamicStates_ErrorsAndOutcomes_HaveLabelsRelationshipsAndText` (R5)
- `DynamicStates_FilteredSelection_KeepsCountAndMeaningfulFocus` (R5)
- `Layout_LongContentAcrossViewports_KeepsControlsAndNoticesReachable` (R6)
- `Layout_ZoomedDialogAndErrors_RemainsOperable` (R6)
- `ContextChange_DelayedReplies_DiscardsOldContentWithoutWriteReplay` (R7)
- `Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork` (R1-R2)
- `Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit` (R8)

No new .NET unit test project: the behavior under test is browser DOM/focus and belongs
in this runner. Run the existing Web unit suite alongside it. Manual evidence includes
keyboard focus visibility, practical announcement order and narrow-screen readability;
record actual environment and Pass/Fail/Not run, never inferred Pass.

## Architecture docs at merge

- `08-Testing-Strategy.md`: local LeadGen UI runner, mock boundaries and manual checks.
- `05-BFF-Topology.md`: link to the runner; product behavior stays with owning specs.

## Plan

Use the existing Quant local-runner pattern with test-only playwright-core and system
Chrome; select/test the exact version and generate its lockfile during implementation.
Do not install a dependency merely to accept this spec. The real built LeadGen BFF
must already be running on the supplied loopback URL; the runner neither starts a
production environment nor sends auth/API requests through to its services.

Keep engine/fixture work separate from journey cases, with one explicit dependency
because they share the runner registry. Every task runs its named browser cases against
the real client and existing Web unit tests; final review runs the complete required
matrix and checks manual evidence separately. No migration, production behavior or
deployment change. Product defects block the affected claim and are fixed under their
owning specs, never by weakening checks here.

### Pre-code review (2026-11-04)

Independent spec-reviewer: ready for planning, no verified findings, including actual
zoom versus viewport scaling. Product-owner confirmed this limited regression scope.
Tech-lead confirmed test-only playwright-core and implementation-time version selection.
Main-agent corrections make request interception fail closed before navigation and
require provenance for manual zoom evidence. No browser case has run by this review.

Plan-audit correction accepted: task 1 uses an explicitly partial --case smoke run;
the complete runner gate remains deferred until all task 2 cases exist. Final audit:
ready; every named Acceptance case has one task owner.

## Tasks

Wave 1: 1 - Wave 2: 2

- [x] 1. **Create the isolated runner, synthetic fixtures and evidence output.**
  Add package/lockfile, runner engine, fixtures, CLI validation, exact mock boundary, fresh context/service-worker denial and sanitized report/screenshot output. Include --manual-report provenance validation and the complete required-case manifest; missing selected cases fail and the default full run fails until task 2 lands. Verify this commit with npm run check -- --base-url <loopback-bff> --case Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork --case Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit; the successful result is explicitly partial, not slice acceptance. README documents startup prerequisites, commands and manual schema. Register tool files in Lumini.slnx.
  Tests/cases shipped:
  - `Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork`
  - `Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit`
  Depends on: none

- [x] 2. **Implement the keyboard, layout and context regression journeys.**
  Add all remaining cases over task 1's runner and real DOM, including delayed replies, forbidden controls, focus/dialog assertions and viewport checks. Actual zoom is automated only when proved; otherwise attach the required manual evidence with explicit provenance. Complete the manual keyboard/announcement checklist and listed architecture links/index. These are test-tool changes only.
  Tests/cases shipped:
  - `Keyboard_SearchToLeadJourney_RequiresExplicitActivation`
  - `Keyboard_ReadOnlyAndLeadOnlyContexts_ShowOnlyPermittedActions`
  - `Dialog_OpenTabEscapeAndCancel_PreservesFocusWithoutWriting`
  - `Dialog_ConfirmWhileBusy_DispatchesOnlyOneIntendedWrite`
  - `DynamicStates_ErrorsAndOutcomes_HaveLabelsRelationshipsAndText`
  - `DynamicStates_FilteredSelection_KeepsCountAndMeaningfulFocus`
  - `Layout_LongContentAcrossViewports_KeepsControlsAndNoticesReachable`
  - `Layout_ZoomedDialogAndErrors_RemainsOperable`
  - `ContextChange_DelayedReplies_DiscardsOldContentWithoutWriteReplay`
  Depends on: 1
  Mechanical: yes

## Review

Not reviewed: review=none (owner's default); the range changes nothing under `src/`.

Run of 2026-11-07 (full, no `--case`), target the LeadGen Web dev server on loopback
(`http://127.0.0.1:5399`): no Docker on the machine, so the AppHost BFF could not start;
every `/auth` and `/api` call was fixture-answered either way, but the BFF's CSP and SPA
fallback were not exercised. Chrome 156.0.8078.75, playwright-core 1.56.1. Exit 1: 14
results, 9 Pass, 5 Fail. Actual 200% browser zoom automated and proved; no manual zoom
report. The manual checklist in the runner's README is unticked: Not run.

| ID | Owner | Case (viewport) | Defect | Disposition |
|---|---|---|---|---|
| D1 | LG-009 | Keyboard_SearchToLeadJourney, Keyboard_ReadOnlyAndLeadOnlyContexts | In-app `/leads/{id}` -> `/leads/{id}/edit` keeps the detail view: `LeadDetail` derives `Editing` from the URI, Blazor skips `SetParametersAsync` for unchanged `Id` | Residual, spec LG-041 |
| D2 | LG-006 | Keyboard_SearchToLeadJourney | First opening of the organization switcher throws in `preventNavigationKeys` (null element) | Residual, spec LG-042 |
| D3 | LG-007 | Layout_LongContent (360x740, 320x640) | Search detail and live cards overflow horizontally with long text | Residual, spec LG-043 |
| D4 | LG-009 | Layout_LongContent (768x1024) | Lead detail `dl` grid overflows with an unbreakable reference/note | Residual, spec LG-044 |
| D5 | LG-007, LG-009 | Layout_LongContent (360x740, 320x640) | Scrollable table wrappers on Searches and Leads have no accessible name | Residual, spec LG-045 |

Per Plan, product defects are fixed under their owning specs and the checks were not
weakened; the full run stays red until LG-041..045 land. Still owed: one run against the
AppHost-hosted BFF and the manual keyboard/screen-reader pass.

## Open questions

- Fixture boundary? Confirmed by tech-lead, 2026-11-04: real built loopback client,
  exact pre-navigation auth/API fixtures, denied unexpected traffic and fresh context.
- Coverage? Confirmed default by product-owner, 2026-11-04: listed viewports and
  actual zoom/manual announcement evidence define the slice, not a broader audit.
- Dependency/manual attachment? Tech-lead default, 2026-11-04: implementation-time
  tested pin/lock and --manual-report provenance validation as specified in Contracts.
