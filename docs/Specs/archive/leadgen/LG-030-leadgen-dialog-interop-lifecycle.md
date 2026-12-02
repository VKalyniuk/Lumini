# LG-030 - LeadGen dialog interop lifecycle

- **Status:** Implemented
- **Tier:** 1 - shared client component lifecycle correction, no auth policy change.
- **Services:** LeadGen.Web
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md; docs/Architecture/08-Testing-Strategy.md

## Problem

`Components/Dialog.razor.OnAfterRenderAsync` awaits module import and assigns the
result without checking disposal. `DisposeAsync` can finish while import is still
pending; a later completion can recreate a session or retain an unowned module.
`End()` clears its fields only after JS calls, so an interop exception can leave a
stale trapped/session state. This affects the existing organization picker and
future LG-009 dialogs; LG-019 browser journeys do not cover deterministic interop
import/disposal ordering. UF section 11 requires reliable keyboard operation.

## Outcome

1. **R1 - Owned initialization.** At most one import is pending per component.
   A completed import belongs only to a live component. If disposal overtakes it,
   dispose the newly returned module and create no session/trap/focus operation.
2. **R2 - Latest visibility.** On import completion inspect current IsOpen; a
   close while pending creates no session, and a close/reopen attaches only the
   latest rendered panel. SetOpen increments a visibility revision on each transition.
   AfterRender captures that revision and its panel before import; a stale invocation
   must never trap its old panel after awaiting. A newer actual AfterRender supplies
   the current panel; retain one loaded module safely for it, never synthesize a panel
   from an old render. If current render arrived while import pending, attach its
   captured panel only after confirming its revision is still current. Once loaded
   preserve synchronous `begin` on opening
   before render, then `trap` after the corresponding panel has rendered.
3. **R3 - Cleanup.** Ending a session clears local ownership/trapped flags before
   calling JS, and releases the session reference even if `end` fails. Disposal
   is idempotent, releases every owned handle once and tolerates JSDisconnectedException
   without retaining local references. Other exceptions may propagate after cleanup.
4. **R4 - Existing modal behavior.** Preserve Esc/backdrop/close callbacks, parent
   ownership of IsOpen, Tab containment and return-to-connected-opener behavior.
   This adds no nested-modal stack, automatic parent close or new focus destination.

## Out of scope

Dialog visual redesign, new focus policy, Platform's copied component, business
confirmation logic and browser harness changes. LG-027 consumes the existing public
modal contract; LG-035 owns Lead deletion identity, not this lifecycle helper.

## Contracts

No SDK/endpoints. Existing Dialog parameters IsOpen, Title, OnClose and ChildContent
remain unchanged. Add `Components/DialogInteropState.cs`, an IAsyncDisposable helper
constructed with IJSRuntime: synchronous `SetOpen(bool)`,
`Task AfterRenderAsync(ElementReference panel)` and `ValueTask DisposeAsync()`.
It owns module/session handles, latest-open revision and disposed state. Component
forwards OnParametersSet/OnAfterRenderAsync/DisposeAsync to it; no reference is owned
by two objects. Existing `dialog.js` exports begin and session trap/end stay unchanged
unless cleanup needs a strictly idempotent end; focus semantics stay unchanged.

## Domain

No domain/persistence change or migration; no browser storage.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:
- AfterRenderAsync_DisposedDuringImport_DisposesModuleWithoutBeginOrTrap (R1)
- AfterRenderAsync_ConcurrentInitialization_ImportsOnce (R1)
- AfterRenderAsync_ClosedWhileImporting_DoesNotBegin (R2)
- AfterRenderAsync_ClosedAndReopened_AttachesOnlyLatestRenderedPanel (R2)
- AfterRenderAsync_OldImportCompletesBeforeOrAfterNewRender_NeverTrapsOldPanel (R1,R2)
- SetOpen_LoadedModule_BeginsBeforeTrapAndEndsOnceOnClose (R2,R4)
- DisposeAsync_EndThrows_ReleasesSessionAndModuleAndClearsState (R3)
- DisposeAsync_RepeatedOrDisconnected_ReleasesOwnedHandlesOnce (R3)
- SetOpen_ParentDeclinesClose_DoesNotEndSession (R4)

Use controlled TaskCompletionSource import replies and NSubstitute/fake JS handles,
no browser or real timer in unit tests. Final browser review verifies unchanged
Escape/backdrop/close, Tab wrap and return focus for organization picker; run LG-019
modal checks when that prerequisite exists, without requiring it for these unit tests.

## Architecture docs at merge

- `05-BFF-Topology.md`, LeadGen frontend: asynchronous modal initialization ownership.
- `08-Testing-Strategy.md`, LeadGen.Web: deterministic interop disposal race tests.

## Plan

One coherent task owns helper, component delegation and deterministic interop tests. Existing JS focus behavior is retained; change dialog.js only for required idempotent cleanup.

No migration, published SDK change or deployment-order requirement. Files: DialogInteropState, Dialog.razor and new interop lifecycle tests.
Use existing xUnit v3/NSubstitute/Shouldly; no new test packages.

## Tasks

Wave 1: 1. One commit, bounded to at most twelve files and 1500 changed lines.

- [x] 1. Implement single-owner dialog interop initialization, render revision handshake and idempotent cleanup with controlled JS completion tests. Ship every acceptance test: `AfterRenderAsync_DisposedDuringImport_DisposesModuleWithoutBeginOrTrap`, `AfterRenderAsync_ConcurrentInitialization_ImportsOnce`, `AfterRenderAsync_ClosedWhileImporting_DoesNotBegin`, `AfterRenderAsync_ClosedAndReopened_AttachesOnlyLatestRenderedPanel`, `AfterRenderAsync_OldImportCompletesBeforeOrAfterNewRender_NeverTrapsOldPanel`, `SetOpen_LoadedModule_BeginsBeforeTrapAndEndsOnceOnClose`, `DisposeAsync_EndThrows_ReleasesSessionAndModuleAndClearsState`, `DisposeAsync_RepeatedOrDisconnected_ReleasesOwnedHandlesOnce`, `SetOpen_ParentDeclinesClose_DoesNotEndSession`. Build LeadGen.Web and run Kmg.Lumini.LeadGen.Web.UnitTests; update stated architecture sections and docs index at close-out. Final review owns browser checks. Depends on: none

## Review

Pre-code independent spec-review by specs_031_035 and technical review by root on
2026-11-04 completed; author verified findings in the cited existing source files.
TL30-1: visibility/render revision handshake prevents old panels trapping after async import; independent spec-reviewer found no additional defect. All listed corrections are incorporated. Independent narrow spec re-review and plan
audit by specs_031_035, plus root technical re-review/plan audit, passed on
2026-11-04: exact contracts settled, no unanswered design questions, every acceptance
name assigned once and tasks bounded. Ready for implementation after stated prerequisites.
Not reviewed: review=none (owner's default). security-reviewer not run: client component lifecycle only, no auth, secret, route or JS-served change (dialog.js unchanged). Browser checks were not performed.

## Open questions

- Render handshake? DECIDED by independent tech-lead (root, 2026-11-04): capture visibility revision with each rendered panel; stale import continuations cannot trap it and newer actual render owns attachment.
