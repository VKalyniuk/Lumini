# Q-042 - Lab tabs and the measure badge

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web and its stage module), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/frontend.md

Tier 2: it adds a `tabs` row to the shared lab grid, a measure pill to the shared stage module
(`lab-stage/core.js`) and the first measure badge with the `measure-p` / `measure-q` tokens
(FIN-03), which every later finance lab reads.

Split out of Q-035 (the LAB10 page) to fit the spec size limit: this spec is the shared part -
`LabTabs`, `LabMeasureBadge`, the measure pill and the two tokens; Q-035 is their first consumer.
This spec merges only after Q-035's spec has passed `/spec-review` (DEC-236's order, a shared part
before the page that consumes it); its code lands before Q-035's code starts, and Q-035's start
gate re-checks every member marked *(Q-042)*. Decisions DEC-296 and DEC-313..315, from Q-035's
range.

## Problem

No lab has tabs, and LAB10 (Q-035) needs three. Doc 02 leaves the `measure-p` / `measure-q`
colours "to be set ... when LAB10 is specified" (line 148), and no component draws FIN-03's P or Q
badge.

## Outcome

- A shared tab strip (`LabTabs`): each tab a link to the lab's canonical state on that tab, working
  without script, and a WAI-ARIA tab whose keys go through the stage module as a segmented
  control's do.
- A shared P or Q badge (`LabMeasureBadge`), a canvas pill and an SVG pill in the `measure-p` /
  `measure-q` colour with the letter, both themes passing A11Y-01 (DEC-296).
- Nothing renders any of them until Q-035; the `tabs` grid row is zero-height on every lab page.

## Out of scope

- **Their use on a page**: LAB10's tabs and their `tab` parameter, which charts and readouts carry
  which badge, the tab section's heading, where a chart's pill sits, the stage's tabpanel
  attributes and the manual verification on a page (Q-035; later Q-036, Q-038, Q-040).

## Contracts

No `*.Sdk`, no endpoint, no bridge call and no `ILabStage` change.

1. **`Labs/LabTabs.razor`** (shared, `@implements IHandleEvent`, as `LabSegmented`): parameters
   `IReadOnlyList<LabTab> Tabs` (`record LabTab(string Value, string Label)`), `string Active`,
   `string ParameterId` (the lab's tab parameter), `string IdPrefix`, `string PanelId`, `string
   Label`, `Func<string, string> Href`, `Action<string>? OnSelect`. It renders only the tablist: a
   `div role="tablist" aria-label=Label data-enhance-nav="false"`, per tab an `<a role="tab"
   id="{IdPrefix}-tab-{Value}" href="@Href(Value)" aria-selected aria-controls=PanelId
   data-lab-param=ParameterId>` with roving `tabindex` (0 active, -1 others). No `aria-orientation`
   (horizontal is the default). `Href` returns the lab's absolute path, `?` and the canonical query
   - the page base is `/` (`App.razor:7`), so a relative `?tab=` would open the home page; the
   island builds it as `LabLink.Format(lab, values.With(tab), seed, 0)`, progress 0 because a
   tab's progress bound differs (`LabLink.cs:50-63`).
2. **Activation.** One markup prerendered and interactive: without script, and before the island
   is live, a tab is a plain enabled link (never `aria-disabled`, never dimmed - DEC-314) and the
   server renders the linked state. Live, a click is `@onclick:preventDefault` and calls
   `OnSelect` (a navigation would `Reopen` and reset playback and per-tab memory);
   `data-enhance-nav="false"` keeps Blazor's enhanced navigation, whose document click listener
   may run before Blazor's handler, from fetching the page. A modified click selects the tab in
   place; the href still serves the context menu and a middle click (DEC-314).
3. **Keys.** Each tab carries `data-lab-param`, so `lab-stage/core.js`'s keydown listener
   (1017-1056) sends ArrowLeft, ArrowRight, Home and End on it to the existing `SliderKey`
   (`KeyboardEvent.key`, `Repeat+` for a held key, never with Ctrl/Alt/Meta), as for
   `LabSegmented`'s radios. The island answers the tab parameter with `LabTabsModel.Key`
   (rule 4), selects the new tab and calls `LabTabs.FocusActive()`. Every other key is not
   handled: ArrowUp/ArrowDown, PageUp/PageDown keep the browser default; Enter's click on the
   focused tab is already the active one (automatic activation); Space passes to the shortcuts,
   where `ShortcutPolicy` refuses it. `ShortcutPolicy.Focus` gains `IsTab` (role `tab` or
   `tablist`) and Space, ArrowRight, Home and End on it are never playback shortcuts - today
   `IsLink` needs an empty role, so `a||tab` would fire them (`ShortcutPolicy.cs:78-106`).
   `focusKind` is unchanged.
4. **`Labs/LabTabsModel.cs`** (plain static, tested): `Key(int active, int count, string key)` ->
   `(bool Handled, int? Next)`: ArrowLeft/ArrowRight by `LabControls.NextChoice` with wrap,
   ArrowUp/ArrowDown excluded; Home to 0, End to `count - 1`; `Repeat+` of those keys handled
   without a move (one tab per press); anything else not handled. `TabIndex(index, active)` is 0
   or -1. `LabTabs.FocusActive()` focuses the active anchor after the next render, catching
   `JSException`, as `LabSegmented.FocusChecked`.
5. **Panel and layout.** The tabpanel is one real element, the stage's root `<figure>` (grid area
   `stage`), never `display: contents`: the island gives it `id=PanelId`, `role="tabpanel"` and
   `aria-labelledby="{IdPrefix}-tab-{Active}"` (the stage figures have no `figcaption`, so the
   role replaces nothing read). Each tab hit area >= 44 px high on phones; three labels fit one row
   at 320 px (checked on Q-035's page). The island renders `LabTabs` after `LabPaper` in the DOM,
   grid area `tabs`: in the >= 1200 px grid (`app.css:867-886`) a row `"tabs tabs ."` after
   `"paper paper ."`, `grid-template-rows` gaining one `auto` (nine rows, `1fr` still last); the
   grid has only `column-gap`, so the row is zero height on a lab without tabs. Below 1200 px the
   DOM order places it.
6. **`Labs/LabMeasureBadge.razor`** (shared, DEC-296): parameter `LabMeasure Measure` (`enum
   LabMeasure { P, Q }` in Labs; a lab maps its own measure to it); a pill with the letter in the
   measure colour and a 1px outline in the same colour, `aria-label` and `title`
   `LabText.MeasureP` "Measure P (real world)" / `LabText.MeasureQ` "Measure Q (risk-neutral)".
   Beside chart headings and readout labels; visible readouts rely on its `aria-label`.
7. **Pills on the stage.** `lab-stage/core.js` exports `drawMeasurePill(ctx, x, y, letter,
   colour, tokens)`, the badge's shape at the stage's text size; `readTokens` gains `measureP` and
   `measureQ` with the final light values as fallbacks. `Labs/LabMeasurePillSvg.razor` draws the
   same pill (`<g>`, rect and text) at `X`, `Y` for the prerendered and no-script SVG stand-ins.
   A kind decides where and from which data it draws (Q-035).
8. **Text alternatives** (DEC-315): a measure-dependent chart's accessible name, its summary
   sentence and its readout-table caption begin `LabText.UnderQ` "Under Q (risk-neutral): " or
   `LabText.UnderP` "Under P (real world): "; a value of the other measure names its measure in
   its label; an announcement states the lead only when the measure changes; a chart or readout
   that does not depend on a measure gets no lead.
9. **Tokens** (DEC-296): `--quant-measure-p` (teal family) and `--quant-measure-q` (orange family)
   in `Styles/app.css`, light and dark (both dark blocks, parity by
   `DarkFallbackBlock_EqualsDarkThemeBlock`), and `--color-measure-p` / `--color-measure-q` in
   `@theme inline`. Starting points: P light `#0F7C74`, dark `#2DD4BF`; Q light `#B4530F`, dark
   `#FB923C`. Rules, both themes, in `TokenContrastTests` over `QuantTokenSets.All` and `Themes`:
   - hard (A11Y-01): each measure colour >= 4.5:1 against `surface` and `bg`;
   - CIEDE2000 >= 20 between each measure colour and `empirical` and `theory` (drawn beside it);
     >= 12 against `positive`, `warning` and `negative`;
   - the letter is always on the badge (WCAG 1.4.1).
   Where a starting point fails, the ladder (DEC-313, product-owner): lightness first,
   then hue within HSL 165-195 deg (P) or 15-35 deg (Q), then >= 10 against `positive`/`warning`/
   `negative` only, the pair recorded and the test renamed. 4.5:1 and >= 20 never relax; if they
   still fail, implementation stops and goes back to product-owner. The CIEDE2000 helper is
   test-only, `test/.../Styles/Ciede2000.cs` over `CssColor`. Doc 02's token row gets the final
   values at merge.

## Domain

No aggregate, persistence or migration; no LabEngine change.

## Acceptance

```
One bullet per class, its test names comma-separated; a note in parentheses follows its test.

Kmg.Lumini.Quant.Web.UnitTests

- LabTabsModelTests: Key_ArrowsWrapHomeEndGoToEnds, Key_RepeatIsHandledWithoutMove,
  Key_UpDownSpaceEnterTabAndOthers_NotHandled, TabIndex_ActiveZeroOthersMinusOne
- LabMeasureBadgeTests: Text_PAndQ_LetterLabelAndLeadPerMeasure (LabText strings, rules 6 and 8)
- ShortcutPolicyTests: FocusOnTab_ArrowRightHomeEndSpace_AreNotPlaybackShortcuts
- PaperViewsTests: AppCss_DesktopGrid_HasTabsRowAfterPaper (nine rows, 1fr last)
- TokenContrastTests (DEC-296): MeasureTokens_TextContrastOnSurfaceAndBg_BothThemes,
  MeasureTokens_DistinctFromEmpiricalAndTheoryByTwenty_BothThemes,
  MeasureTokens_DistinctFromPositiveWarningNegativeByTwelve_BothThemes,
  Ciede2000_SharmaReferencePairs_MatchPublishedValues (all 34 pairs of Sharma, Wu and Dalal
  2005, within 1e-4)
```

**Manual verification**: none here. Q-035's covers on the LAB10 page the tab strip (keys, focus
follows the active tab, no playback shortcut on a tab, 44 px and 320 px, no-script links, and live,
a tab click fetches no document in the Network panel and keeps playback state), the pills and
badges in both themes.

## Architecture docs at merge

- `quant/lab-framework.md`: *Shared controls, readouts and feedback* - `LabTabs` (absolute links,
  enabled before live, one real tabpanel on the stage, the `tabs` grid row), `LabMeasureBadge`, the
  pills and the text-alternative lead; *Key routing* - a tab carries `data-lab-param`, the island
  handles Home/End for it, `ShortcutPolicy` excludes role tab; *The bridge* - unchanged, no new
  export.
- `quant/frontend.md`, *Quant design tokens*: `measure-p` / `measure-q`, the CIEDE2000 rule and the
  fallback ladder.
- Doc 02: the `measure-p` / `measure-q` row with the final values and any relaxed pair.

## Plan

Three tasks in one zone (Quant.Web and its tests), split where the halves touch different files.
Task 1 owns `Styles/app.css` (the tokens, `@theme inline` and the grid row) and the style tests;
task 2 owns the tab strip and `ShortcutPolicy`; task 3 the badge, the pills and their strings,
after task 1 because `readTokens`' fallbacks are task 1's final light values. No `*.Sdk`, no
endpoint, no migration, no deployment order. Each task runs `Kmg.Lumini.Quant.Web.UnitTests`
while working, then the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2 - Wave 2: 3.

- [x] 1. Measure tokens and the `tabs` grid row in `Styles/app.css`: `--quant-measure-p` / `--quant-measure-q` light and both dark blocks, final values by rule 9's rules and ladder (a relaxed pair or a failure of 4.5:1 or >= 20 stops and goes back to product-owner), `--color-measure-p` / `--color-measure-q` in `@theme inline`, the `"tabs tabs ."` row with one more `auto`; test-only `Styles/Ciede2000.cs` over `CssColor`. Tests: `Ciede2000_SharmaReferencePairs_MatchPublishedValues` and the three `MeasureTokens_*` of `TokenContrastTests`, `AppCss_DesktopGrid_HasTabsRowAfterPaper`. - Depends on: none
- [x] 2. The tab strip: `LabTab`, `LabTabsModel` (`Key`, `TabIndex`), `LabTabs.razor` (rules 1-5: tablist only, absolute `Href`, `data-lab-param`, `data-enhance-nav="false"`, `@onclick:preventDefault`, `Action<string>? OnSelect`, `IHandleEvent`, `FocusActive`, grid area `tabs`); `ShortcutPolicy.Focus.IsTab` with Space, ArrowRight, Home and End excluded, its XML summary updated. Tests: every `LabTabsModelTests` name, `FocusOnTab_ArrowRightHomeEndSpace_AreNotPlaybackShortcuts`. - Depends on: none
- [x] 3. The measure badge and pills: `LabMeasure`, `LabText.MeasureP` / `MeasureQ` / `UnderP` / `UnderQ`, `LabMeasureBadge.razor`, `LabMeasurePillSvg.razor`, `drawMeasurePill` exported from `lab-stage/core.js` and `measureP` / `measureQ` in `readTokens` with task 1's light values as fallbacks. Tests: `Text_PAndQ_LetterLabelAndLeadPerMeasure`. - Depends on: 1

## Review

Round 1 (`37bb764e..316364b3`): `security-reviewer` only (browser JavaScript changed; review=none,
the owner's default, for code, UI and UX) - PASS, no findings. No round 2.

## Open questions

Answered:

1. Measure tokens and badges? `measure-p` teal, `measure-q` orange, letter always shown, Q on Price, Q or P on Monte Carlo by the measure - product-owner (DEC-296), thresholds in question 2.
2. Token values? Starting points, 4.5:1 hard, CIEDE2000 >= 20 against `empirical`/`theory` and >= 12 against `positive`/`warning`/`negative` - product-owner (DEC-296); CIEDE2000 helper with Sharma 2005 tests - tech-lead.
3. `LabTabs` as anchors? One markup, `role="tab"` anchors with absolute hrefs at progress 0, `@onclick:preventDefault`, `data-enhance-nav="false"`, one real tabpanel - tech-lead, since a navigation would `Reopen`.
4. The `tabs` grid row? After `paper`, one more `auto` row - tech-lead.
5. Keys through a new `TabKey` bridge call? No: `data-lab-param` and the existing `SliderKey`, as `LabSegmented`; no `ILabStage` change - tech-lead (spec review, over spec-reviewer's default-member variant).
6. Tabs before the island is live, and modified clicks? Enabled plain links; modified clicks select in place for 1.0 - product-owner (DEC-314).
7. ArrowUp/ArrowDown on the tablist? Not handled (WAI-ARIA APG, horizontal) - product-owner.
8. How a text alternative states the measure? The lead of rule 8 - product-owner (DEC-315).
9. No colour passes? The ladder of rule 9 - product-owner (DEC-313).
10. `LabTabs.Disabled`? Dropped, nothing disables a tab - tech-lead and product-owner.

Open: none.
