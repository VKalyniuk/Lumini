# Q-055 - Tablet drawer focus

- **Status:** Implemented
- **Tier:** 1, with a Plan
- **Services:** Quant (Quant.Web: `wwwroot/js/lab-stage/core.js`, `Labs/LabStageBridge.cs`, a new
  `Labs/ParameterDrawerRegistry.cs`, `Labs/LabParameterSheet.razor`, every `Lab*Lab.razor`),
  docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/status.md

## Problem

From 768 to 1199 px, with script, every lab's parameter panel is a non-modal drawer fixed to the
right edge (`Styles/app.css`, "Tablet: the drawer"), opened by the "Parameters" toggle
(`LabHeader.razor`, `aria-controls="<prefix>-params"`) and closed by its Close button or by
Escape inside it (`LabParameterSheet.razor`, `@onkeydown`), both returning focus to the toggle
(`LabNNLab.CloseSheet`, `SheetFocus.Back`). Tab past its last control, or Shift+Tab before its
first, moves focus to page content the open drawer can cover, so the focused element is hidden
(WCAG 2.2 2.4.11 Focus Not Obscured; Q-047 review, `docs/Architecture/quant/status.md`). Escape
with focus outside the drawer does nothing to it (the Escape listener in `core.js` handles
tooltips and canvas overlays only).

## Outcome

At tablet width an open drawer closes when keyboard focus moves outside it, and on Escape from
anywhere on the page, leaving focus where it is; a mouse click or touch tap outside leaves it
open; Close and Escape inside it behave as today. The drawer stays non-modal.

## Out of scope

- **A modal drawer** (focus trap, `aria-modal`, inert page): the drawer is non-modal so values
  are changed while the stage stays live (Q-006).
- **Light dismiss** on a pointer press outside (DEC-431).
- **The phone sheet** (below 768 px): it already reserves its height through
  `scroll-padding-bottom` (Q-025 F01) and closes on Escape; the review checks it at 320 and
  390 px, and a failure becomes a `status.md` follow-up, not this spec.
- **Desktop** (from 1200 px): the panel is in the flow.
- **A stage module that failed to load** (see *Open questions*).

## Contracts

No `*.Sdk` change. Quant.Web:

- `ParameterDrawerRegistry` (new, plain C#, as `LabStageRegistry`): `Shared`;
  `Register(string panelId, Func<bool> dismiss)`, a later registration for the same id replacing
  the earlier; `Unregister(string panelId, Func<bool> dismiss)`, removing the entry only when the
  registered delegate `Equals` `dismiss` (same target and method; an island re-created by Q-053
  keeps the new one), the sheet passing the delegate it kept in a field; `bool Dismiss(string
  panelId)`, false for an unknown id.
- `LabStageBridge.DismissDrawer(string panelId)` (`[JSExport]`): `ParameterDrawerRegistry.Shared
  .Dismiss(panelId)`.
- `LabParameterSheet`: a new `[Parameter] EventCallback OnDismiss`; `@implements IDisposable`.
- `core.js`: the focus-leave listener and the extended Escape listener of rules 3-6.

## Domain

No aggregate, no migration. Rules:

1. **Registration.** `LabParameterSheet` registers its `TryDismiss` under its panel id in
   `OnAfterRender(firstRender)` when `RendererInfo.IsInteractive && OperatingSystem.IsBrowser()`,
   and unregisters it in `Dispose`. `TryDismiss` returns false while `Position` is `Closed`;
   otherwise it runs `InvokeAsync(OnDismiss.InvokeAsync)` and returns true.
2. **Close without moving focus.** Each `LabNNLab.razor` passes `OnDismiss="() => _sheet.Close()"`
   and sets no `_sheetFocus`, so focus stays where it is. `ParameterSheet` is unchanged.
3. **Tablet drawer only.** `core.js` acts only while `matchMedia("(768px <= width < 1200px)")`
   matches, `<html>` has `data-motion` (the CSS condition of the drawer) and an open panel
   exists (`.quant-lab-dock:not([data-sheet="closed"]) .quant-lab-params`).
4. **Keyboard focus outside** (amended by review UX-1, product-owner). A capture `keydown` sets
   the last input to keyboard, a capture `pointerdown` to pointer. A capture `focusin` on any
   element outside the open panel - the toggle included - calls `bridge.DismissDrawer(panel.id)`
   when the last input is keyboard, focus staying where it went; so Tab after a pointer press
   outside closes it too. Focus moving into or inside the panel keeps it open, as does a focus
   change with no new focused element (window blur, a removed element) (DEC-431).
5. **No light dismiss.** A mouse click or touch tap outside never closes it, even when the
   browser focuses the clicked control: the last input is pointer (DEC-431).
6. **Escape from anywhere.** In the Escape listener, in this order: a focused `[data-tip]` not
   yet `data-tip-dismissed` takes it (dismissed, `preventDefault`, return, as today); an open
   popover returns, as today; the canvas overlays are cleared and the last hovered `[data-tip]`
   not yet dismissed is dismissed, as today; focus inside a `[role="dialog"]` (the copy fallback,
   which closes itself) returns (review CR-1); the listener now returns, without
   `preventDefault`, when either dismissed something (a change: today it goes on); only then,
   with the drawer open (rule 3) and `document.activeElement` outside the panel, it calls
   `bridge.DismissDrawer(panel.id)` and prevents the default. So a second Escape on a dismissed
   tip reaches the drawer. Escape inside the panel stays with `LabParameterSheet`'s `@onkeydown`
   and returns focus to the toggle (DEC-431).

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests (Labs/ParameterDrawerRegistryTests.cs)
- Dismiss_Registered_ReturnsItsResult            (1)
- Dismiss_UnknownId_ReturnsFalse                 (1)
- Register_SameIdTwice_LaterWins                 (1)
- Unregister_SameDelegate_RemovesIt              (1)
- Unregister_OtherDelegate_KeepsCurrent          (1)

Kmg.Lumini.Quant.Web.UnitTests (Labs/ParameterSheetTests.cs)
- Toggle_AfterClose_OpensAgain                   (regression guard, no rule)
```

Rules 2-7 are page and script wiring, with no bUnit or JS runner; they are checked in a browser
at 768-1199 px in the review round, on LAB02 and LAB11: Tab out of the last control and Shift+Tab
out of Close close it, focus staying where it went; a mouse click on a playback button outside
leaves it open, and a Tab after that click closes it, focus on the next control and visible
(review UX-1); Escape in the copy fallback closes only the fallback; switching browser tab and back leaves it open; Escape with focus on the stage
closes it, focus staying; Escape on a hovered tooltip closes only the tooltip; with focus on a
readout tip outside, a first Escape dismisses the tip and a second closes the drawer; Escape
inside returns focus to the toggle; the toggle still opens and closes it; with the drawer
closed, Escape on the stage changes nothing (rule 1's closed case). At 1280 px and at 390 px,
Escape on the stage and Tab out of the panel leave the panel or sheet as it is (rule 3), and at
320 and 390 px Tab past the open sheet's last control lands on a visible element (*Out of
scope*).

## Architecture docs at merge

- `quant/lab-framework.md`: *The bridge* gains `DismissDrawer` and `ParameterDrawerRegistry`;
  *Key routing* gains the drawer's focus-leave and Escape rules and the changed Escape order
  (rule 6).
- `quant/status.md`: the bullet "Tablet drawer focus" removed, an Implemented line added.

## Plan

1. The .NET side (task 1): `ParameterDrawerRegistry`, `LabStageBridge.DismissDrawer`, and
   `LabParameterSheet`'s registration, `TryDismiss` and `OnDismiss`, with the unit tests. Nothing
   calls it yet, so every page builds unchanged.
2. The callers (tasks 2 and 3, in parallel): `core.js`'s focus-leave listener and Escape order
   (rules 3-6), and the twelve pages' one-line `OnDismiss` wiring (rule 2).

The browser checks (*Acceptance*) run in the review round.

## Tasks

Wave 1: 1 - Wave 2: 2, 3

- [x] 1. `ParameterDrawerRegistry` (new), `LabStageBridge.DismissDrawer` (`[JSExport]`), and
  `LabParameterSheet` (`OnDismiss`, `TryDismiss`, register in `OnAfterRender(firstRender)`,
  unregister the kept delegate in `Dispose`; rule 1 and *Contracts*). Tests: the five
  `ParameterDrawerRegistryTests` names and `Toggle_AfterClose_OpensAgain`. Depends on: none
- [x] 2. `wwwroot/js/lab-stage/core.js`: the last-input tracking and focus-leave listener (rules
  3-5) and the Escape listener's new order calling `bridge.DismissDrawer` (rule 6), with its
  header comment updated. Tests: none, a script (browser checks in review). Depends on: 1
- [x] 3. Every `LabNNLab.razor` (LAB01-LAB12): `OnDismiss="() => _sheet.Close()"` on its
  `<LabParameterSheet>`, no `_sheetFocus` (rule 2). Tests: none, page wiring. Mechanical: yes.
  Depends on: 1

## Review

Round 1 (`2981dceb..9794a057`, review=full: code, security, UI, UX; app under the AppHost):
security PASS, UI PASS (LAB02 and LAB11 at 1024x800, both themes: the drawer leaves the canvas,
the focused element visible). Round 2 (`9794a057..f3b1737d`, UX only, app restarted): PASS, UX-1
closed.

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| UX-1 | major | `core.js` focus-leave listener | after a pointer press outside left the drawer open, Tab moved focus onto controls under it | fixed in f3b1737d: a capture `focusin` outside after a key closes it, toggle included (DEC-431 amended fab521d9, product-owner) |
| CR-1 | minor | `core.js` Escape listener | Escape in the copy fallback dialog also closed the drawer | fixed in f3b1737d: focus in a `[role="dialog"]` returns before the drawer branch |

Browser checks (Playwright, headless Chrome, 1000x800 unless stated; scratch script, not
committed), after f3b1737d on LAB02 and before it on LAB11: Tab out of the last control and
Shift+Tab out of Close close it, focus outside and visible; a mouse click on Play leaves it open
(LAB02 only - LAB11 has no playback button), and a Tab after it closes it; Escape with focus on
the h1 closes it, focus staying; with it closed Escape changes nothing; Escape inside returns
focus to the toggle; on a focused readout tip a first Escape dismisses the tip, a second closes
the drawer; at 1280 px and 390 px Escape on the h1 leaves the panel or sheet as it was. Keyboard
focus on the toggle while open closes it (amended DEC-431), so Enter there re-opens it. Not
checked: a real window switch, the copy fallback's Escape in a browser (from the code), the
320 px sheet Tab order.

## Open questions

- Leaving the drawer by keyboard? Close it, focus stays; non-modal - product-owner (DEC-431), WCAG 2.4.11 Understanding.
- Pointer press outside? Leaves it open - default proposed by product-owner (DEC-431), the drawer serves live tweaking.
- Escape outside the drawer? Closes it, focus stays, tooltips first - product-owner (DEC-431).
- Phone sheet? No change, checked at review - product-owner.
- Detecting focus leaving? In `core.js` by `relatedTarget` and the last input type - default proposed by tech-lead, a touch tap focuses after pointerup.
- Route into .NET? `LabStageBridge.DismissDrawer` through `ParameterDrawerRegistry` - default proposed by tech-lead, `ILabStage` would mean 24 implementations.
- Escape path? Extend `core.js`'s Escape listener, not `ShortcutPolicy` - default proposed by tech-lead, keeps the tooltip order.
- Tab after a pointer press outside (review UX-1)? Closes it: keyboard focus anywhere outside, toggle included - product-owner (DEC-431 amended).
- Tier and reviewers? 1; security-reviewer runs (browser JavaScript) - tech-lead.
- Stage module failed to load? The drawer keeps Close and Escape inside only, no fallback - default proposed by tech-lead, the page already says to reload.
