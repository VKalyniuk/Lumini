# Q-057 - Theme and motion in the Display dropdown at every width

- **Status:** Implemented
- **Tier:** 1 - one frontend zone, one layout component and its markup tests; no contract, auth, persistence or deployment change
- **Services:** Quant.Bff (`Components/Layout/MainLayout.razor`)
- **Architecture docs:** docs/Architecture/quant/frontend.md (*The top bar*)

## Problem

In `MainLayout.razor` the `#quant-display` popover carries `md:static md:flex md:flex-row ...`
classes, so from 768 px the Theme and Motion choices are laid out inline in the top bar as two
rows of segmented buttons, and the "Display" button (`md:hidden`) exists only below 768 px.
The owner wants the choices out of the bar and in one dropdown with two sections at every
width. DEC-35 (a Default) puts theme and motion in the top bar; frontend.md *The top bar* and
the layout's comment describe the inline row from 768 px.

## Outcome

Rules (R1-R7). Everything not named here - the Labs menu, Methodology link, footer,
`js/theme.js`, `js/motion.js`, the boot script in `App.razor`, storage keys, the choices'
values and labels - stays as it is.

1. **R1 Trigger.** The top bar has the text button "Display" (`popovertarget="quant-display"`)
   at every width: `md:hidden` is removed, its classes otherwise stay as the "Labs" button's.
   No icon, no caret, no current value in the label.
2. **R2 Always a dropdown.** `#quant-display` is a native popover at every width: the `md:*`
   classes that lay it out inline are removed, it keeps `quant-popover quant-popover-end`
   (anchored to the Display button's end edge) and is a vertical column. The bar holds no
   `data-theme-choice` or `data-motion-choice` element outside it.
3. **R3 Sections.** Inside the popover: a Theme section, then a divider, then a Motion section;
   no divider before the first or after the last. Each section's heading is a `span` with
   `id` `quant-theme-label` / `quant-motion-label`, text "Theme" / "Motion", in the Labs menu's
   group-label classes (`block px-3 pb-1 pt-2 text-caption tracking-label case-label
   text-text-muted`); the divider is the Labs menu's (`role="separator"`, `my-1 border-t
   border-border`). Each section's items sit in an element with `role="group"` and
   `aria-labelledby` set to its heading's id.
4. **R4 Items.** Each section is a vertical list of three full-width items, in order
   System / Light / Dark and System / Reduced / Full. Each item stays `<button type="button">`
   with its `data-theme-choice` / `data-motion-choice` value and `aria-pressed`, System
   rendered `true`, the others `false` (the scripts set it after load, unchanged). The item
   look is the Labs menu's item (`MenuItemClass`: block, rounded-small, px-3 py-2, text-text,
   hover:bg-bg), with the label left-aligned.
5. **R5 Chosen mark.** Every item starts with a check column of fixed width (1rem) so labels
   align. The column holds an `aria-hidden="true"` inline SVG check, visible only when the
   item has `aria-pressed="true"` - by CSS off the attribute (as the current
   `aria-pressed:` variants), no script change; the chosen item's label is also
   `font-strong`. The state is not carried by colour alone (A11Y-05). No `role="menu"` or
   `menuitemradio`.
6. **R6 Stays open.** A choice applies at once and leaves the dropdown open; it closes on
   Escape, a click outside or the Display button (native popover light dismiss), with no new
   script. `motion.js`'s link-in-popover close does not apply, since the items are buttons.
7. **R7 Fits.** The bar holds logo, Labs, Methodology (from 400 px) and Display without
   wrapping or horizontal scroll from 320 px to 1920 px, and the open dropdown stays inside
   the viewport at 320 px. No sideways scroll is ui-check F21 (320, 360, 768, 1920 px);
   wrapping and the open dropdown at 320 px are the visual check at the review (DEC-424).

## Out of scope

- Arrow-key navigation inside the dropdown (no menu role, R5) - nowhere.
- Any change to the Labs menu, the theme or motion values, or their storage - nowhere.
- A shared item class for both menus: the implementer may extract one from `MenuItemClass`
  within `MainLayout.razor` only.

## Contracts

None. No `*.Sdk`, endpoint or route changes.

## Domain

None. No aggregate, event or migration.

## Acceptance

The existing `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs` keeps its Labs and
Methodology checks; its "Below 768 px ..." and theme/motion assertions move into the tests
below. R6 and the visual part of R7 are browser behaviour, checked by the UI and UX review in a
running app.

```
Kmg.Lumini.Quant.Bff.IntegrationTests (QuantBffHostTests.Shell.cs)
- Get_Page_DisplayButtonShownAtEveryWidth                         (R1)
- Get_Page_DisplayPopoverHasNoInlineLayoutClasses                 (R2)
- Get_Page_ThemeAndMotionChoicesOnlyInsideDisplayPopover          (R2)
- Get_Page_DisplayPopoverHasThemeThenMotionSectionsDividedOnce    (R3)
- Get_Page_DisplaySectionsAreGroupsNamedByTheirHeadings           (R3)
- Get_Page_DisplayItemsAreButtonsInOrderWithSystemPressed         (R4)
- Get_Page_DisplayItemsHaveHiddenCheckShownByAriaPressed          (R5)
- Get_Page_DisplayItemsUseMenuItemLookWithStrongChosenLabel       (R4, R5)
```

## Architecture docs at merge

- `docs/Architecture/quant/frontend.md`, *The top bar*: replace the 768 px inline/panel
  sentence with the dropdown at every width - two sections, check on the chosen item, stays
  open after a choice (DEC-433).
- `docs/Architecture/08-Testing-Strategy.md`, the shell bullet: Theme, Motion and Display move
  from `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs` to the `Get_Page_Display*` tests.
- `docs/Quant/spec/02-experience-and-design.md` 2.1 (rule and wireframe): "theme · motion" in
  the bar becomes "Display ▾" holding theme and motion (DEC-433).
- The comment above `<header>` in `MainLayout.razor` describes the dropdown (task note, not a rule).

## Tasks

One commit, so no `Plan`. No migration, no SDK contract, no deployment order.

- [x] 1. Display dropdown at every width in `MainLayout.razor` (R1-R5; the header comment per
  *Architecture docs at merge*), and in `QuantBffHostTests.Shell.cs` the eight tests in
  `Acceptance`, with the
  theme, motion and "Below 768 px" assertions removed from
  `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs`. Mechanical: yes - Depends on: none

Wave 1: 1

## Review

Round 1 (`security`, `ui`, `ux`; app at http://localhost:5098): all PASS, no findings. UX
confirmed R6 (stays open; Escape, outside click and Display close it, focus back on Display)
and R7 at 320 px (dropdown x 112-304, no sideways scroll); UI ran ui-check F21 and frame
edges on every page's top bar (312 cases, 0 failed) and captured the open dropdown at
320-1920 px in both themes. No round 2.

## Open questions

- Item form? Vertical list per section, Labs-menu item look, check plus font-strong on the chosen one, no menu role - decided by product-owner (dropdown convention, colour not alone).
- Close on choice? No, stays open; closes on Escape / outside / button - decided by product-owner (today's panel behaviour; two settings in one visit).
- Trigger? Text "Display" at every width, no icon or value - default proposed by product-owner (matches "Labs"; bar width below 400 px).
- Sections? Theme then Motion, Labs-menu group labels, one divider - decided by product-owner (one family with the Labs menu).
- Decision log? DEC-433 added, amending DEC-35 - decided by product-owner; dropdown itself is the owner's request.
- Wireframe in 02 2.1 shows theme and motion inline? Updated at close-out to "Display ▾" - follows DEC-433 (spec-reviewer question; no new decision).
