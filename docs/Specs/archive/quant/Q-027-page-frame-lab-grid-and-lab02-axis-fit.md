# Q-027 - Page frame, lab grid and LAB02 axis fit

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: `Styles/app.css`, the lab explanation components, LAB02's chart
  model, SVG and stage-module drawing, `ChartTicks`, `Text/Formulas.cs`, `Text/Lab02Text.cs`;
  Quant.Bff: the `MainLayout` and page wrapper markup only)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1 - decided by tech-lead: one zone (the Quant frontend), presentation only; no SDK contract,
public path, persistence, engine version (ENG-44: rendering-only changes keep it) or deployment
change. It needs more than one commit, so it keeps `Plan`. As in Q-025, a task that must change
the CSP (`BuildingBlocks.Bff` `ContentSecurityPolicy`), `StageLayout.Version` or a packed layout
table - an index, a length, a value range or a value's meaning - or a Quant.Bff hosting file
(`Program.cs`, the App/host composition, headers) raises the spec to Tier 2; `MainLayout.razor` and
the page components are markup, not hosting.

The source is the owner's screenshots in `findings/` (2026-10-20) and the blind `ui-reviewer`
audit of `/labs/law-of-large-numbers` run the same day against the new design rules DS-16..DS-20
(`docs/Quant/spec/02-experience-and-design.md`, DEC-192..194, PR 152) on a Release publish of
`main`. Decisions of this spec are DEC-195..DEC-205.

## Problem

The audit found seven defects; the ids below are this spec's, the audit's in brackets.

| Id | Sev. | Where | Problem |
|---|---|---|---|
| P1 | major | `Components/Layout/MainLayout.razor:19, :104, :111`; the lab pages' `quant-lab-grid mx-auto max-w-[1440px]` (`Pages/Labs/*.razor:18-20`); `Home.razor:15`, `Labs/Index.razor:14` (`mx-auto max-w-6xl`); `About.razor:16`, `Methodology.razor:14` (`mx-auto max-w-prose`); `NotFound.razor:3` (`mx-auto max-w-5xl`) | Every page has two or three content frames: header and footer content in a centred 1024 px box, `main` full width with `px-4`, and each page its own centred box. Above about 1056 px the edges part: on a lab page at 1280 px the header and footer content start at 144 px and the title at 16 px; at 1920 px at 464 px and 240 px. Breaks DS-16. [UI-1] |
| P2 | major | `Styles/app.css:822-852` (the `width >= 1200px` grid: `"whatyousee whatyousee readouts"` .. `"caveats caveats readouts"`); `max-w-prose` on `Lab0NWhatYouSee.razor:5`, `Lab01Theory.razor`, `Lab02TheoryBlock.razor`..`Lab07TheoryBlock.razor`, `LabTryThis.razor:10` and every lab page's Caveats section | The explanation blocks keep their 65ch measure in a two-track area while Readouts is their right neighbour: an empty strip of 254 px at 1280, 414 px at 1440 and 446 px at 1920 lies between them, on all seven labs. Breaks DS-17. [UI-2] |
| P3 | major | `Labs/Lab02/Lab02ChartModel.cs:944-970` (`WriteRanges`, `RangeSigmas = 3`) | The Running means y range is E[X] ± 3σ clamped to the support, but what the parameters draw - the band at its widest, E[X] ± 1.96σ at k = 1 - spans 65-74 % of it: Exp(1) 0..4 with the band up to 2.96, Normal ±3 with the band ±1.96, Poisson λ = 50 28.8..71.2 with the band 36.1..63.9. Breaks DS-18. [UI-3] |
| P4 | major | `Lab02ChartModel.cs:972-981` (`ErrorLowFactor`, `ErrorHighSigmas`, decades) | The Error chart's log y axis runs from the decade below 0.1·σ/√n to the decade above 3σ; the reference σ/√k (k = 1..n) spans 40-50 % of it and the top decade is always empty. Breaks DS-18. [UI-4] |
| P5 | major | `Lab02ChartModel.cs:605-615` (`XTicks`, `YTicks`, `ErrorXTicks`, `ErrorYTicks`); `lab-stage.js` `drawPathsFrame` (3096-3112) | Axis ends carry no label although the nearest labelled tick is more than 5 % of the axis away: the log x axis ends at n = 2 000 with "1 000" its last label (91 %); under `x=lin` the first label "500" sits at 25 %; Normal's y ends ±3 are 16.7 % from ±2; at n = 1 the x axis 1..2 has only "1". Breaks DS-20. [UI-5] |
| P6 | minor | `Lab02StageSvg.razor:259-316` (band polygon and edges, path and error polylines); `lab-stage.js` `drawPaths`, `paintBand` | A path with one drawn point - every path at n = 1, and every path on the first playback frame of any run - is invisible (a one-point polyline draws nothing); at n = 1 the band too, while the readouts show values. [UI-6] |
| P7 | minor | `Text/Formulas.cs:20-21` (`Expectation`, `Variance`), `:54` (E[S_k]), `:322` (E[width]), `:336`, `:341` (E[s²]), `:476` (E[π̂]) | `[` and `]` are stretchy operators: in an `mrow` with a fraction they stretch to its height, so E[X], Var[X] and the other bracket fragments show tall brackets that read like absolute-value bars, on LAB01-LAB07. [UI-7] |

Two more facts the fix depends on:

- The SVG clips the band with the paths' inflated rect (`PlotClipPx` = 3, `Lab02StageSvg.razor:21-22,
  259, 325-331`), so on Exp(1) the band's fill shows a 3-unit strip below the x axis; the canvas's
  `paintBand` clips to the exact plot (`lab-stage.js` 2948-2951). DS-19 holds on the canvas only.
- The equal explanation columns of DEC-196 are 380 px wide at 1200 px and 420 px at 1280. Measured
  natural widths of the widest Theory formula (script off): LAB01 249 px, LAB02 132, LAB03 172,
  LAB04 414 (`NaiveZQuantile`), LAB05 446 (`FamilyRate`), LAB06 311, LAB07 316. LAB04's and LAB05's
  would scroll sideways on a desktop.

## Outcome

- On every Quant page, at every width from 320 to 1920 px, the header content, the page body and
  the footer content share one left edge, and their right edges where they span the frame, within
  1 px; the frame's content is min(100% - 2rem, 1440px) wide and centred.
- On every lab page from 1200 px the explanation stands in two equal columns beside Readouts, the
  title spans the left region and Share starts at the panel column's left edge; no horizontal gap
  between two blocks of one row is wider than 3rem; no Theory formula scrolls sideways at 1200 px.
- On LAB02 both charts' axes fit what the parameters draw (at least 80 % of each axis, except the
  named settings), every axis end is labelled or has a labelled tick within 5 % of it, one-point
  paths show as dots, n = 1 shows the band as a whisker mid-plot and the Error chart a message, and
  every E[...] / Var[...] keeps text-height brackets - in the SVG prerender, the no-script view and
  the canvas.

## Out of scope

- DS-18..DS-20 for LAB01 and LAB03-LAB07 charts: the next spec audits them (DEC-200). A shared
  helper this spec adds keeps their output identical (optional parameters only), and Q-027's review
  screenshot-checks every lab's charts for regressions.
- Below 1200 px the lab layout is unchanged (the wrapping column, the tablet drawer, the phone
  dock), apart from the frame, which is the same width there as today, and the formula breaks.
- `columnalign` on the existing multi-row formulas (`UniformDensity`, `Lab06Step`), which may
  render centred in Chromium: noted for the next audit (tech-lead).
- Presentation mode, the header's and the footer's contents, Platform.Web (DS-16/17 are Quant rules).

## Contracts

No SDK contract, endpoint, public path, engine version, link key, `StageLayout.Version` or packed
layout value change (decided by tech-lead, T2, T5, M2).

### Styles (`Styles/app.css`, `@layer components`)

- `.quant-frame` (new), next to `.quant-lab-grid`: `width: 100%; max-width: calc(1440px + 2rem);
  margin-inline: auto; padding-inline: 1rem;` - border-box (Tailwind preflight), so the content is
  min(100% - 2rem, 1440px), equal to today's lab content (`main` `px-4` plus the grid's 1440 px).
  `1rem` is literal, not a space token (decided by tech-lead, T7).
- `.quant-lab-prose` (new): `max-width: 65ch` (Tailwind's `max-w-prose`), and `max-width: none`
  inside the `width >= 1200px` block next to the grid, so the breakpoint lives in one place. It
  replaces the `max-w-prose` utility on the explanation blocks, because a utility beats
  `@layer components` and CSS alone could not release it (decided by tech-lead, T6).
- The `width >= 1200px` grid (replaces the template and areas at `app.css:824-835`):

  ```css
  grid-template-columns: minmax(0, 1fr) minmax(0, 1fr) minmax(320px, 360px);
  grid-template-areas:
      "title title share"
      "noscript noscript noscript"
      "notices notices panel"
      "stage stage panel"
      "playback playback panel"
      "whatyousee theory readouts"
      "trythis caveats readouts";
  ```

  The share bar keeps the default `justify-self: stretch` (it is a flex row whose content starts at
  its left edge, so it starts at the panel column's left edge, and `LabCopyFallback`'s
  `absolute right-0` panel keeps opening right-aligned at the grid edge); the existing
  `align-self: center` of the title and share stays. Rejected (tech-lead, T6): four tracks with
  `auto` (the halves differ by the title's width), the h1 and Share overlapping one area, CSS anchor
  positioning, a wrapper around the title and Share (the h1 is static page markup and Share an
  island root), measuring the title in script (the no-script view uses the same grid).
- `.quant-formula mtable.quant-formula-lines mtd { text-align: left; }` (new) in the layer of
  `.quant-formula` (`app.css:474-478`): the left alignment of a broken formula's lines, since
  `columnalign` is not in MathML Core (tech-lead, M1).
- The layout comment above `.quant-lab-grid` (`app.css:613-642`) is updated to the new desktop
  composition.

### Markup

- `MainLayout.razor`: the header's and the footer's inner `div` replace `mx-auto max-w-5xl px-4`
  with `quant-frame` (their flex, gap and padding-block classes stay); `<main>` becomes
  `<main class="quant-frame flex-1 py-12">`, no wrapper; the comment at `:103` is corrected.
- The seven lab pages (`Pages/Labs/Distributions.razor`, `LawOfLargeNumbers.razor`,
  `CentralLimitTheorem.razor`, `EstimationAndConfidenceIntervals.razor`, `HypothesisTests.razor`,
  `RandomWalks.razor`, `MonteCarlo.razor`): `quant-lab-grid` loses `mx-auto max-w-[1440px]`; their
  Caveats `section` swaps `max-w-prose` for `quant-lab-prose`.
- `Home.razor:15` and `Labs/Index.razor:14` drop `mx-auto max-w-6xl`; `About.razor:16` and
  `Methodology.razor:14` drop `mx-auto` and keep `max-w-prose`; `NotFound.razor:3`'s
  `mx-auto max-w-5xl` becomes `max-w-prose`. The inner `max-w-prose` lead paragraphs of Home and the
  catalogue stay (a narrower block at the frame's left edge).
- `Lab01WhatYouSee`..`Lab07WhatYouSee`, `Lab01Theory`, `Lab02TheoryBlock`..`Lab07TheoryBlock` and
  `LabTryThis`: `max-w-prose` becomes `quant-lab-prose`. DOM order unchanged.

### `ChartTicks` (`Labs/ChartTicks.cs`) and their stage-module mirrors

Every helper with a mirror names it in its summary, and the mirror carries a "Mirrors
Labs/ChartTicks.cs ..." comment, as `Thin` and `Spread` do (decided by tech-lead, T2, T4).

- `public static double NiceStepFor(double min, double max, int target = 6, double minStep = 0)`
  (new): the step `For` uses, extracted unchanged (`For` calls it); NaN for an empty or non-finite
  range. No JS mirror: the ranges reach the canvas in the geometry header.
- `public static IReadOnlyList<double> WithEnds(IReadOnlyList<double> ticks, double min, double max, bool log = false)`
  (new): `ticks` plus the exact `min` when no tick lies within 0.05 of the axis length of `min`,
  plus the exact `max` likewise, ascending; on a log axis lengths and distances are in log10. An
  empty or non-finite range returns `ticks` unchanged. Mirror `withEnds(ticks, min, max, log)` next
  to `ticks()`/`decades()` in `lab-stage.js`.
- `public static IReadOnlyList<double> LogTicks(double min, double max)` (new): the powers of ten
  inside `[min, max]`; when fewer than two lie inside, also 2·10^k and 5·10^k inside, ascending
  (DEC-197). Mirror `logTicks(min, max)`.
- `public static IReadOnlyList<int> ClearEnds(IReadOnlyList<double> positions, IReadOnlyList<double> labelWidths, double length, double gap, bool addedLow, bool addedHigh)`
  (new): the indices that stay - every index, except that the regular label next to an added end
  is dropped when the two fail `Thin`'s clearance test on centres clamped by half a label width
  (`ChartTicks.cs:73-81`). `Thin` then runs on the positions and widths of the kept indices, and its
  result is mapped back through them to indices of the full list. Mirror `clearEnds(...)` next to
  `thin()`, applied in `drawPlotAxes` only when the caller passes end flags; without them `thin`
  runs exactly as today (decided by tech-lead, T2).
- `public static string EndLabel(double value, bool count)` (new): the text of an added end label
  (DEC-202) - on a count axis (`count`, the observations k) `NumberFormat.Plain` of the exact
  integer, grouped as the readouts ("12 345"); on a real axis the value rounded to nearest at 3
  significant digits, trailing zeros dropped, through `NumberFormat.Plain`, in E notation with 3
  significant digits when its magnitude is below 1e-4 (DEC-57). Mirror `endLabel(value, count)`.
  Regular tick labels keep `Plain` of their round value.
- An added end gets a tick mark and a label, never a grid line: grid lines stay at the regular
  ticks (default proposed by tech-lead, T2c). The label sits at the exact end; only its text is
  rounded.

### `Lab02ChartModel` (`Labs/Lab02/Lab02ChartModel.cs`)

- `WriteRanges` follows rules 1-5. `RangeSigmas` (3) is replaced by `RangeHeadroom` = 1.1 used with
  the existing `Lab02.BandZ` (`LabEngine/Labs/Lab02/Lab02.cs:25`); `ErrorLowFactor` and
  `ErrorHighSigmas` by `ErrorMarginShare` = 0.1 and `ErrorMinDecades` = 1;
  `FallbackErrorYMin`/`FallbackErrorYMax`, `ZeroSigmaHalfSpan` and `CauchyRangeScales` stay.
- `XTicks()`, `YTicks()`, `ErrorXTicks()`, `ErrorYTicks()` stay the grid ticks; `ErrorYTicks()`
  becomes `ChartTicks.LogTicks(ErrorYMin, ErrorYMax)`. New `XLabelTicks()`, `YLabelTicks()`,
  `ErrorXLabelTicks()`, `ErrorYLabelTicks()`: `ChartTicks.WithEnds` over the grid list (log for the
  log axes); an end is "added" when the label list's first or last value is not in the grid list.
- n = 1 (rule 8): in `Write` (868-882) the effective x axis is `Lab02XAxis.Linear` whatever
  `parameters.XAxis` is, and `EnsureGrids` gets it (the grid is [1]); `WriteRanges` sets `XMin` = 0,
  `XMax` = 2 (`ErrorXMin`/`ErrorXMax` stay 1 and 2); `ErrorPointsPerPath` = 0 (the existing
  "no Error points" meaning used under Cauchy, 907-910). New
  `public bool HasTooFewObservations => Observations == 1 && HasLine`; `HasReference` (303) adds
  `&& !HasTooFewObservations`; `ErrorMessageText` (333-337) returns `Lab02Text.TooFewObservations`
  when `ErrorMessage` is `None` and `HasTooFewObservations` (Cauchy keeps its Undefined message).
- No new layout or geometry slot and no new value: at n = 1 layout [5] packs 1 (linear) and g[0]
  packs 0, values the table already allows; layout [17] keeps its rule (0 at n = 1); the canvas
  derives n = 1 from layout [7] (`ObservationsIndex`). Both table comments (`Lab02ChartModel.cs:87`
  and `lab-stage.js` 149, 157) get one producer note: "[5] is 1 whenever n = 1; [21] is 0 at n = 1"
  (decided by tech-lead, M2).

### SVG (`Labs/Lab02/Lab02StageSvg.razor`, `Lab02Stage.razor`) and canvas (`lab-stage.js`)

- Grid lines: the loops at `Lab02StageSvg.razor:253` and `:291` iterate `Model.YTicks()` /
  `Model.ErrorYTicks()` (the grid lists), not `AxisText.Ticks`; `drawPathsFrame` passes the grid
  lists to `drawGrid`.
- Axes: `AxisText.ForX`/`ForY` and `Axes()` (`:285`, `:321`) take the label lists, so an added end
  gets a tick mark and a label; `ClearEnds` runs inside their `Thin` lambdas (`:386-390`,
  `:400-404`); y labels are built at `:118`, `:120` with `Plain` for regular ticks and `EndLabel`
  for added ends; x labels in `ForX` likewise (count axis). `drawPathsFrame` passes the label lists
  with end flags to `drawPlotAxes`.
- The y-label gutter is sized from the label texts on both sides, so the prerender and the canvas
  keep one gutter and one height: `_yChars` (`:117-123`) from `YLabelTicks`/`ErrorYLabelTicks`
  texts, and `yTickLabels()` for the paths kind (`lab-stage.js` 1936-1942) from
  `withEnds(ticks(...))` and `withEnds(logTicks(...), log)` texts through `endLabel`/`plain`. The
  LAB02 card preview (compact) shows the end tick marks too.
- Band clip: a second clipPath `$"{IdPrefix}-clip-{chart}-band"` (rect 0, 0, `Width`, the chart's
  height, no `PlotClipPx`) beside `Clip` (`:325-332`) wraps the band polygon and both edge
  polylines (`:260-265`); paths, the E[X] line and the reference keep the inflated clip (decided by
  tech-lead, finding 7).
- Dots (rule 7): wherever a path has one drawn point (P = 1, or P_e = 1 on the Error chart), at
  any n. SVG: a zero-length subpath with `stroke-linecap="round"`, `stroke-width` = the diameter and
  `vector-effect="non-scaling-stroke"` (precedent `Lab07StageSvg.razor:98-100, 523-531`), no glow.
  Canvas: a helper called after `drawPlotAxes`, sequence 1 with the marker glow
  (`glowMarkerBlur`/`glowMarkerAlpha`, precedent `lab-stage.js` 5426) in the dark theme.
- Whisker (rule 8): at n = 1 with the band on, instead of the band polygon - at x = 1 from E[X] ∓
  the band half-width at grid point 0 (`BandHalfWidth(0)`; g[`BandOffset`] on the canvas), clamped
  to the y range, caps 8 px, none on an end at a support bound. SVG in viewBox units with a
  non-scaling 1 px stroke (precedent `Lab01StageSvg.razor:215-216`; its cap size is approximate,
  default proposed by tech-lead); canvas in the post-axes helper. Layout [9] `HasBand` stays 1, so
  the legend keeps its band entry.
- Too-few message: `Lab02Stage.razor` adds `data-error-too-few="@Lab02Text.TooFewObservations"`
  beside `data-error-all-zero` (`:31-32`); `drawPathsFrame` (3127-3135) shows it when the message
  slot is 0, layout [7] is 1 and the line is on, in DEC-191's layout; the SVG already renders
  `ErrorMessageText` there (`Lab02StageSvg.razor:55`). The canvas reference line (3114) adds
  `&& n !== 1`.
- Every change lands in the SVG and the canvas in the same task commit (tech-lead, T4).

### `Text/Formulas.cs` and `Text/Lab02Text.cs`

- Non-stretchy brackets (rule 13): `Expectation` =
  `<mi mathvariant="normal">E</mi><mo stretchy="false">[</mo><mi>X</mi><mo stretchy="false">]</mo>`,
  `Variance` likewise with `<mi>Var</mi>`, and the same `stretchy="false"` on the `[`/`]` of
  E[S_k] (`:54`), E[width] (`:322`), E[s²] (`:336`, `:341`) and E[π̂] (`:476`). Basis: MathML Core's
  operator dictionary makes brackets stretchy fences; ISO 80000-2 writes E[X] at text height. This
  changes LAB01-LAB07's Theory (DEC-200).
- Formula breaks (rule 12): a private `BlockTwoLines(string first, string second)` next to `Block`
  (`:586`) writes one `<math display="block">` whose top-level `<mrow>` holds a one-column,
  two-row `<mtable class="quant-formula-lines">`; row 2 starts with `<mspace width="1em"></mspace>`.
  Used by `FamilyRate` (`:580-584`, so `Lab05FamilyRateNull` and `Lab05FamilyRateAtMu`, `:392`,
  `:395`), breaking before its relation sign, and by `NaiveZQuantile` (`:314-318`) and
  `StudentTQuantile` (`:308-311`), breaking before ", coverage" so the pair matches (DEC-196). Not two
  `<math>` elements: assistive technology would announce two formulas (tech-lead, M1).
- `Lab02Text.TooFewObservations` = "Needs at least 2 observations to show a trend." (DEC-203).

## Domain

No aggregate, persistence or engine change. The rules, numbered for `Acceptance`:

**LAB02 Running means y axis (DEC-198)**

1. Not Cauchy, σ > 0: raw low/high = E[X] ∓ 1.1·`Lab02.BandZ`·σ; each is clamped to the support
   (`Support`: Uniform [a, b], Exponential [0, ∞), Binomial [0, trials], Poisson [0, ∞), Normal
   unbounded). An end that was clamped is the support bound exactly (DS-19's hard bound as the axis
   start).
2. An end that was not clamped is rounded outward to one decimal place finer than the tick step:
   step = `ChartTicks.NiceStepFor(low, high, target: 5)` over the range after clamping, decimals =
   that step's decimals + 1, then clamped to the support again (Exp(1): raw high 3.1560, step 1,
   1 decimal, high 3.2; Normal(0, 1): ±2.1560, step 1, 1 decimal, ±2.2; DEC-198's "3.16" example
   assumed a 0.5 step). The band at k = 1 then covers at least 80 % of the axis (DS-18): 92.5 % and
   89 % here, about 82 % at worst.
3. σ = 0: E[X] ± `ZeroSigmaHalfSpan`, clamped to the support, as today. Cauchy: x₀ ± 10γ, as today
   (a named setting with no bounding reference, DS-18).
4. The range is the same with the band on or off and at every progress: a view toggle never
   rescales an axis (DEC-198). It depends on the parameters only, as today.

**LAB02 Error y axis (DEC-197)**

5. σ finite and > 0, n ≥ 2: L = 0.5·log10(n), c = log10(σ) - L/2, S = max(1.2·L, 1);
   ErrorYMin = 10^(c - S/2), ErrorYMax = 10^(c + S/2) - not rounded. For n ≥ 47 the reference
   covers 1/1.2 ≈ 83 % of the axis; n ≤ 46 are DEC-197's named one-decade settings. σ = 0 or not
   finite (Cauchy): today's fallback [0.01, 1] with its message. Constant during playback. Errors
   beyond the axis are clipped at the plot edge as today (DS-19). LAB02 draws no current-point
   marker, so DS-19's off-scale cue has nothing to apply to.
6. The Error y ticks are `LogTicks(ErrorYMin, ErrorYMax)`.

**Single points (DEC-199)**

7. A path with one drawn point is a filled dot in its role colour at any n (the first playback
   frame included): 6 px across for sequence 1 (marker glow on the canvas in the dark theme), 4 px
   for the others at their usual alpha; on the Error chart likewise when P_e = 1. A dot outside the
   y range is drawn whole with its centre on the nearest y edge and LAB07's open chevron (DEC-166)
   pointing out of the plot, in its role colour and alpha, on the plot side of the dot; an error of
   exactly 0 stays a gap; sequence 1 is drawn last (DEC-205, after review CR-1).
8. n = 1: the Running means x axis is linear [0, 2] whatever the X-axis setting (ticks 0, 1, 2;
   the control stays enabled, keeps its value and applies again from n = 2); the dots sit at k = 1
   mid-plot; with the band on, the band is an I-shaped whisker in the theory role at k = 1 (1 px,
   8 px caps, E[X] ± 1.96σ clamped to the y range, no cap on a support bound; not drawn at all when
   σ = 0, DEC-205 after review CR-2) instead of the polygon; E[X] stays the dashed line. The Error chart draws no paths, dots or reference and shows
   "Needs at least 2 observations to show a trend." in DEC-191's layout (DEC-203); under Cauchy its
   Undefined message instead. Readouts unchanged. The charts' text alternative
   (`Lab02Text.ChartSummary`) says so at n = 1: band on "the mean E[X] as a dashed line, crossed at
   k = 1 by the ≈ 95 % band drawn as a vertical bar", Error clause "the error chart is empty: it
   needs at least 2 observations to show a trend"; band off, σ = 0 and Cauchy keep their clauses
   (DEC-203, after review UX-1).

**End labels (DS-20, DEC-194, DEC-202)**

9. On both charts every axis (Running means x and y, Error x and y) labels both ends: an end gets
   an added label at its exact position unless a regular tick lies within 5 % of the axis length
   (log10 length on a log axis); its text is `EndLabel` (count axes exact, real axes 3 significant
   digits: Exp(1) "3.2"; n = 2 000 "2 000"; the default Error y ends "0.0153" and "1.46"); an added
   end draws a tick mark but no grid line; a regular label the added one would overlap is dropped
   (`ClearEnds`), then `Thin` as today; the y gutter widens to the widest label on both charts. Same
   in the SVG and on the canvas.

**Band at a hard bound (DS-19)**

10. Where the band crosses a support bound it ends at the bound with its fill; nothing of it -
    fill or edge - shows outside the plot: in the SVG the band has its own exact-plot clip, on the
    canvas as today.

**Frame and grid (DEC-195, DEC-196, DEC-201)**

11. One frame (`.quant-frame`) holds the header content, the page body and the footer content on
    every page; no page sets its own centred width. From 1200 px: columns 1fr / 1fr / 320-360 px;
    the title spans the left region; Share starts at the panel column's left edge, centred on the
    title; the explanation is two independently stacked columns - What you see then Theory in a
    `.quant-lab-explain` wrapper (area `explain`) on the left, Try this then Caveats on the right -
    each block filling its track; Readouts spans those two rows under the panel; the last row is
    `1fr` so the excess of a taller column trails below Caveats (DEC-196 amended after review UI-1).
    Below 1200 px nothing changes but the frame (the wrapper is `display: contents` there).

**Formulas (DEC-196, DEC-200)**

12. No Theory formula is wider than 380 px (its column at 1200 px): `FamilyRate`, `NaiveZQuantile`,
    `StudentTQuantile` and `Lab05Power` (398.6 px at 1200, found by ui-check in task 9; it breaks
    before its relation sign, DEC-196 covers any formula over 380 px) break onto two lines, the second indented 1em and left-aligned, at every
    width; the `.quant-formula` scroll box stays the fallback.
13. Every E[...] and Var[...] bracket is non-stretchy.

## Acceptance

Unit tests (xUnit v3, Shouldly), small N only:

```
Kmg.Lumini.Quant.Web.UnitTests  (Labs/ChartTicksTests.cs)
- NiceStepFor_SameRangeAsFor_IsTheStepForUses
- NiceStepFor_EmptyOrNonFiniteRange_IsNaN
- WithEnds_TickWithinFivePercentOfBothEnds_AddsNothing
- WithEnds_NoTickNearMax_AppendsExactMax
- WithEnds_NoTickNearMin_PrependsExactMin
- WithEnds_LogAxis_MeasuresDistanceInDecades
- WithEnds_EmptyOrNonFiniteRange_ReturnsTicksUnchanged
- LogTicks_TwoOrMoreDecadesInside_IsDecadesOnly
- LogTicks_FewerThanTwoDecadesInside_AddsTwoAndFiveMultiples
- ClearEnds_AddedEndOverlapsNeighbour_DropsNeighbour
- ClearEnds_AddedEndClearOfNeighbour_KeepsAll
- ClearEnds_NoEndAdded_KeepsAll
- EndLabel_RealValue_RoundsToThreeSignificantDigits                 ("0.0153", "1.46", "3.2")
- EndLabel_BelowOneTenThousandth_UsesENotation                       ("8.91e−5")
- EndLabel_CountAxis_IsExactGroupedInteger                           ("12 345")

Kmg.Lumini.Quant.Web.UnitTests  (Labs/Lab02ChartModelTests.cs)
- YRange_Exponential_StartsAtSupportZeroAndEndsAtBandTopRoundedOutward    (rules 1, 2: [0, 3.2])
- YRange_Normal_IsBandWithHeadroomRoundedOutward                          (rule 2: [-2.2, 2.2])
- YRange_Uniform_IsTheSupport                                             (rule 1)
- YRange_Binomial_ClampedToTrials                                         (rule 1)
- YRange_EveryCatalogueDistribution_BandAtKOneCoversAtLeast80Percent      (DS-18)
- YRange_BandOff_SameAsBandOn                                             (rule 4)
- YRange_ZeroSigma_HasNonZeroSpan                                         (rule 3, kept)
- Cauchy_YRange_IsClippedNotFittedToExtremes                              (rule 3, kept)
- YRange_IndependentOfProgress                                            (rule 4, kept)
- ErrorYRange_ReferenceCoversAtLeast80Percent_ForNFrom47ToHundredThousand (rule 5)
- ErrorYRange_NUpTo46_IsOneDecadeCentredOnReference                       (rule 5: n = 2, 10, 46)
- ErrorYRange_ZeroSigma_KeepsFallback                                     (rule 5)
- ErrorYRange_IndependentOfProgress                                       (rule 5)
- ErrorYTicks_ShortAxis_HasTwoAndFiveMultiples                            (rule 6)
- ErrorChart_IsLogLogWithReferenceLine                                    (kept on purpose: σ = 2, n = 2 000 has two decades)
- Paths_OnePointDrawn_PointsPerPathIsOneAtAnyN                            (rule 7: n = 2 000 at k = 1)
- ObservationsOne_XAxisIsLinearZeroToTwo_WhateverTheSetting               (rule 8)
- ObservationsOne_ErrorChartHasNoPointsNoReference_AndTooFewMessage       (rule 8)
- ObservationsOne_Cauchy_KeepsUndefinedMessage                            (rule 8)
- Pack_ObservationsOne_LayoutValuesInsideTheTable                         (rule 8, Tier 1 guard)
- XAxis_Log_ObservationsOne_HasNonEmptyDomain                             (updated: XMin 0, ViewX(1) = 400, XTicks [0, 1, 2])
- XLabelTicks_LogAxisAtNonDecadeN_EndsWithN                               (rule 9)
- XLabelTicks_LinearAxis_StartsWithOne                                    (rule 9)
- YLabelTicks_Normal_HasBothEnds                                          (rule 9)
- ErrorYLabelTicks_Default_HasBothEnds                                    (rule 9)
- GridTicks_NeverIncludeAddedEnds                                         (rule 9)

Kmg.Lumini.Quant.Web.UnitTests  (Text/FormulasTests.cs, Text/Lab02TextTests.cs)
- BracketFragments_Each_AreNotStretchy                                    (rule 13: every [ and ] in Formulas.All)
- FamilyRate_IsTwoLineTable_SecondLineStartsWithRelation                  (rule 12)
- NaiveZQuantile_IsTwoLineTable_SecondLineStartsWithCoverage              (rule 12)
- StudentTQuantile_IsTwoLineTable_SecondLineStartsWithCoverage            (rule 12)
- Lab05Power_IsTwoLineTable_SecondLineStartsWithRelation                  (rule 12, added in task 9)
- Lab02TextTests (:69, the Var[X] markup assertion)                       (updated for stretchy="false")
```

The existing `YRange_Catalogue_IsMeanPlusMinusThreeSigmaClippedToSupport` and
`ErrorChart_YRange_FromSigmaAndN` are replaced by the rule 1-2 and rule 5 tests above.

Host tests (`Kmg.Lumini.Quant.Bff.IntegrationTests`), on the prerendered markup:

```
QuantBffHostTests.Shell.cs
- Get_AnyPage_HeaderMainAndFooterUseOneFrame                              (rule 11; every page incl. 404; replaces the
                                                                           assertion at :121-122 that main does not limit the width)
- Get_AnyPage_NoPageWrapperSetsItsOwnCentredWidth                         (rule 11)

QuantBffHostTests.Lab02.cs
- Get_LawOfLargeNumbers_ExplanationBlocksUseLabProseNotMaxWProse         (rule 11)
- Get_LawOfLargeNumbers_SvgLabelsBothEndsOfEveryAxis                      (rule 9: "2 000", "3.2", "0.0153", "1.46")
- Get_LawOfLargeNumbers_SvgGridLinesOnlyAtRegularTicks                    (rule 9)
- Get_LawOfLargeNumbers_BandClippedToExactPlot                            (rule 10: band clip rect 0 0 800 400)
- Get_LawOfLargeNumbers_FirstFrame_PrerendersDots                         (rule 7: t=1, n = 2 000)
- Get_LawOfLargeNumbers_ObservationsOne_ShowsTooFewMessageAndWhisker      (rule 8)

QuantBffHostTests.TheoryFormulas.cs
- Get_LabPages_BracketsAreNotStretchy                                     (rule 13)
```

Layout checks, added to `test/Quant/ui-check/check.mjs` (run on a Release publish in Production,
script on and off; decided by tech-lead, T3). Its `LABS` list grows to all seven labs and
`VIEWPORTS` to 1200, 1280, 1440 and 1920 (with heights); `/`, `/labs`, `/about`, `/methodology`
and a 404 are added as pages; the header comment and `README.md` list every case:

- `frame-edges` (rule 11, DS-16): the content-box left edges of the header and footer inner divs
  (border-box left + padding-left) and the border-box left edges of the title row and the page body
  equal within 1 px, and the right edges of those spanning the frame - on every page above, at 320,
  360, 768, 1280, 1440 and 1920.
- `no-dead-strip` (rule 11, DS-17): at 1280, 1440 and 1920 on the seven lab pages, `/` and `/labs`,
  no gap wider than 3rem between two horizontally adjacent blocks (box to box; the h1 box, not its
  text).
- `share-at-panel-edge` (rule 11, DEC-201): at 1200, 1280, 1440 and 1920 on the seven labs, Share's
  left edge equals the panel's left edge within 1 px.
- `formula-fits` (rule 12): at 1200 on the seven labs and `/methodology`, every
  `.quant-formula > math` is at most 380 px wide (a named constant citing DEC-196) and every
  `.quant-formula` has `scrollWidth <= clientWidth + EPS`.
- `l2-axis-ends` (rule 9), script off: in LAB02's SVG at the default, `x=lin`, `dist=normal` and
  `n=1`, both ends of each axis carry a visible label or one within 5 % of the axis.

Manual checks, recorded in *Results*: on LAB02 at 320, 768, 1280 and 1920 px in both themes, script
on, against the SVG - the canvas's end labels and gutter (no jump at the hand-off), the dots on the
first frame, n = 1's whisker and message, the band at the bound on Exp(1); every lab's desktop
layout at 1200, 1280, 1440 and 1920 (no Try this row overflowing a column; focus order title, Share,
stage; the copy-link fallback opening at the grid's right edge); the broken formulas left-aligned in
Chrome and Edge; LAB01 and LAB03-LAB07 charts unchanged against `main` (DEC-200) and their Theory
brackets; Home's and the catalogue's cards at 1440; no console error or CSP violation.

## Architecture docs at merge

- `docs/Architecture/05-BFF-Topology.md`: the footer and layout bullets (~599-625) get the frame;
  the desktop grid description gets the two explanation columns and Share at the panel edge; *The
  LAB02 page* (~1189-1215) replaces "E[X] ± 3σ clipped to the support" (~1198) with rules 1-5, and
  gains the end labels, the single-point dots, n = 1 and the band clip; a "not yet implemented"
  marker for the DS-18..DS-20 audit of LAB01 and LAB03-LAB07 (DEC-200).
- `docs/Architecture/08-Testing-Strategy.md` (~710-733): the new ui-check cases, labs, pages and
  widths; the description "LAB01-LAB05 ... 320/360/768" broadened.
- `docs/Quant/spec/02-experience-and-design.md`: DS-16 note with the frame (DEC-195); DS-18 note
  that a view toggle never rescales (DEC-198); DS-20 note on the label text (DEC-202); 2.3 desktop
  and title-row bullets (DEC-196, DEC-201). `docs/Quant/spec/04-labs-probability-statistics.md`
  LAB02 Views: the Error axis and n = 1 (DEC-197, DEC-199, DEC-203).

## Plan

Inside out, one zone: the shared helpers first (`ChartTicks` with their stage-module mirrors, the
formula builder), then the page frame and the lab grid in CSS and markup, then LAB02's chart model,
then its two renderers, then the layout tool and the verification. No migration, no SDK contract,
no deployment order; no layout version change (a task that finds it needs one stops: Tier 2).

Files shared between tasks set the dependencies: `lab-stage.js` (1, 7, 8), `Styles/app.css`
(2, 3, 4), the lab page components (3, 4), `Lab02ChartModel.cs` (5, 6), `Lab02StageSvg.razor`
(7, 8), `QuantBffHostTests.Lab02.cs` (4, 7, 8). Parallel waves: {1, 2, 9}, {3, 5}, {4, 6}, {7},
{8}, {10}.

Each task keeps the build and every test green on its own; a JS mirror added before its first
caller (task 1) is dead code for one commit, which the module tolerates (no linter gate).

## Tasks

- [x] 1. `ChartTicks.NiceStepFor`, `WithEnds`, `LogTicks`, `ClearEnds`, `EndLabel` and their
  `lab-stage.js` mirrors `withEnds`, `logTicks`, `clearEnds`, `endLabel` (not yet called), with
  `ChartTicksTests`: NiceStepFor_SameRangeAsFor_IsTheStepForUses,
  NiceStepFor_EmptyOrNonFiniteRange_IsNaN, WithEnds_TickWithinFivePercentOfBothEnds_AddsNothing,
  WithEnds_NoTickNearMax_AppendsExactMax, WithEnds_NoTickNearMin_PrependsExactMin,
  WithEnds_LogAxis_MeasuresDistanceInDecades, WithEnds_EmptyOrNonFiniteRange_ReturnsTicksUnchanged,
  LogTicks_TwoOrMoreDecadesInside_IsDecadesOnly, LogTicks_FewerThanTwoDecadesInside_AddsTwoAndFiveMultiples,
  ClearEnds_AddedEndOverlapsNeighbour_DropsNeighbour, ClearEnds_AddedEndClearOfNeighbour_KeepsAll,
  ClearEnds_NoEndAdded_KeepsAll, EndLabel_RealValue_RoundsToThreeSignificantDigits,
  EndLabel_BelowOneTenThousandth_UsesENotation, EndLabel_CountAxis_IsExactGroupedInteger
  - Depends on: none
- [x] 2. Formulas: non-stretchy brackets in every fragment, `BlockTwoLines` for `FamilyRate`,
  `NaiveZQuantile` and `StudentTQuantile`, the `.quant-formula-lines` rule in `app.css` (rules 12,
  13), with BracketFragments_Each_AreNotStretchy, FamilyRate_IsTwoLineTable_SecondLineStartsWithRelation,
  NaiveZQuantile_IsTwoLineTable_SecondLineStartsWithCoverage,
  StudentTQuantile_IsTwoLineTable_SecondLineStartsWithCoverage, the updated `Lab02TextTests` (:69)
  and the host test Get_LabPages_BracketsAreNotStretchy
  - Depends on: none
- [x] 3. The page frame: `.quant-frame` in `app.css`, `MainLayout` header, main and footer, the
  page wrappers of the seven labs, Home, the catalogue, About, Methodology and NotFound (rule 11,
  frame half), with Get_AnyPage_HeaderMainAndFooterUseOneFrame (replacing `Shell.cs:121-122`'s
  assertion) and Get_AnyPage_NoPageWrapperSetsItsOwnCentredWidth
  - Depends on: 2
- [x] 4. The desktop lab grid: the `width >= 1200px` template and areas, `.quant-lab-prose` on
  every explanation block and Caveats section, the layout comment (rule 11, grid half), with
  Get_LawOfLargeNumbers_ExplanationBlocksUseLabProseNotMaxWProse
  - Depends on: 3
- [x] 5. `Lab02ChartModel` ranges and tick lists (rules 1-6, the model half of 9): `RangeHeadroom`,
  outward rounding, the Error axis with its one-decade floor, `LogTicks` for the Error y, the
  `*LabelTicks` accessors, with YRange_Exponential_StartsAtSupportZeroAndEndsAtBandTopRoundedOutward,
  YRange_Normal_IsBandWithHeadroomRoundedOutward, YRange_Uniform_IsTheSupport,
  YRange_Binomial_ClampedToTrials, YRange_EveryCatalogueDistribution_BandAtKOneCoversAtLeast80Percent,
  YRange_BandOff_SameAsBandOn, YRange_ZeroSigma_HasNonZeroSpan, Cauchy_YRange_IsClippedNotFittedToExtremes,
  YRange_IndependentOfProgress, ErrorYRange_ReferenceCoversAtLeast80Percent_ForNFrom47ToHundredThousand,
  ErrorYRange_NUpTo46_IsOneDecadeCentredOnReference, ErrorYRange_ZeroSigma_KeepsFallback,
  ErrorYRange_IndependentOfProgress, ErrorYTicks_ShortAxis_HasTwoAndFiveMultiples,
  ErrorChart_IsLogLogWithReferenceLine (kept), XLabelTicks_LogAxisAtNonDecadeN_EndsWithN,
  XLabelTicks_LinearAxis_StartsWithOne, YLabelTicks_Normal_HasBothEnds,
  ErrorYLabelTicks_Default_HasBothEnds, GridTicks_NeverIncludeAddedEnds (replacing
  YRange_Catalogue_IsMeanPlusMinusThreeSigmaClippedToSupport and ErrorChart_YRange_FromSigmaAndN)
  - Depends on: 1
- [x] 6. `Lab02ChartModel` at n = 1 and one-point paths (the model half of rules 7, 8): the
  effective linear [0, 2] axis, `ErrorPointsPerPath` 0, `HasTooFewObservations`, `HasReference`,
  `ErrorMessageText`, `Lab02Text.TooFewObservations`, the table producer notes, with
  Paths_OnePointDrawn_PointsPerPathIsOneAtAnyN, ObservationsOne_XAxisIsLinearZeroToTwo_WhateverTheSetting,
  ObservationsOne_ErrorChartHasNoPointsNoReference_AndTooFewMessage,
  ObservationsOne_Cauchy_KeepsUndefinedMessage, Pack_ObservationsOne_LayoutValuesInsideTheTable and
  the updated XAxis_Log_ObservationsOne_HasNonEmptyDomain
  - Depends on: 5
- [x] 7. LAB02 axes in the SVG and on the canvas (rules 9, 10): grid lines from the grid lists,
  axes and labels from the label lists with `ClearEnds` and `EndLabel`, the shared y gutter on both
  sides, the band's exact-plot clip in the SVG, with Get_LawOfLargeNumbers_SvgLabelsBothEndsOfEveryAxis,
  Get_LawOfLargeNumbers_SvgGridLinesOnlyAtRegularTicks and Get_LawOfLargeNumbers_BandClippedToExactPlot
  - Depends on: 1, 4, 5
- [x] 8. LAB02 marks in the SVG and on the canvas (rules 7, 8): one-point dots, the n = 1 whisker,
  no Error marks or reference at n = 1, the too-few message (`data-error-too-few`), drawn after the
  axes, with Get_LawOfLargeNumbers_FirstFrame_PrerendersDots and
  Get_LawOfLargeNumbers_ObservationsOne_ShowsTooFewMessageAndWhisker
  - Depends on: 6, 7
- [x] 9. ui-check: all seven labs, `/`, `/labs`, `/about`, `/methodology` and a 404, the desktop
  viewports, and the cases `frame-edges`, `no-dead-strip`, `share-at-panel-edge`, `formula-fits`,
  `l2-axis-ends`; header comment and `README.md` (a manual tool, not in CI)
  - Depends on: none
- [x] 11. `Lab05Power` (`Formulas.cs:383`) through `BlockTwoLines`, breaking before its relation
  sign (rule 12; found at 398.6 px by task 9's `formula-fits`), with
  Lab05Power_IsTwoLineTable_SecondLineStartsWithRelation and any test that pinned its markup
  - Depends on: 2
- [x] 10. Verification: a Release publish of the branch and of base `main`; the ui-check run on
  both (the branch passes; `main` fails the new cases); the manual checks of *Acceptance*; the
  results go into a *Results* block by a spec commit, and any failure goes back to the task that
  owns it
  - Depends on: 1, 2, 3, 4, 5, 6, 7, 8, 9, 11

## Results

Task 10, branch at d79ef3b0 plus the task-7 fix 3f1fc3ce, Release publish in Production, Chrome
155.0.8059.84 (playwright-core 1.56.1, channel chrome), 2026-10-20. Full `dotnet test Lumini.slnx`
green (22 projects).

ui-check (`node check.mjs`):
- branch: 500 cases, 0 failed.
- base `main` (Release publish): 500 cases, 182 failed, all Q027 - frame-edges 76,
  share-at-panel-edge 56, no-dead-strip 42, formula-fits 4, l2-axis-ends 4; no Q-025 case fails.
- `formula-fits` found `Lab05Power` at 398.6 px, added as task 11 (spec commit 945073bb).

Manual checks:
- LAB02 at 320, 768, 1280, 1920 px, light and dark, default, t=1, n=1&t=1 and n=1, script on
  against off: both ends of every axis labelled alike (3.2/0, 1/2 000, 1.46/0.0153; at n = 1
  0/1/2 and 2.66/0.266); one y gutter; dots on the first frame; at n = 1 the whisker (top cap, none
  on the support bound 0) and "Needs at least 2 observations to show a trend." with no Error marks;
  the Exp(1) band ends at 0 inside the plot. One defect found and fixed: at 1440 and 1920 the
  canvas kept the y label "3" beside "3.2" while the SVG dropped it, because the SVG decided at the
  48rem band floor - fixed in 3f1fc3ce (`ChartTickBands.StageBands` up to 63rem), re-checked equal at
  1280, 1440 and 1920.
- All seven labs at 1200, 1280, 1440, 1920: no Try this row, block or formula overflowing its
  column, no sideways scroll; focus title -> Share -> stage; the copy-link fallback opens under
  Share with its right edge on the grid's right edge; the broken formulas of LAB04 and LAB05
  left-aligned with a 1em indent in Chrome and Edge 155.
- LAB01 and LAB03-LAB07 stages at 1280 pixel-identical to `main` (0 differing pixels); every Theory
  bracket `stretchy="false"`.
- Home and `/labs` at 1440: cards in three columns on the frame, no overflow.
- No console error, page error or CSP violation on any page above.
- Same on `main`, not caused by this spec: the LAB02 stage is 8 px shorter on the canvas than in the
  SVG at every width (a jump at the hand-off); after Share, Tab reaches the readouts before the panel
  (DOM order title, Share, stage, readouts, dock).

## Review

### Round 1 (range 4f820f7b..bc0fd885; Release publish of the branch, Production, standalone Quant BFF)

Reviewers: code, security, ui, ux. Security: PASS, no finding.

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| CR-1 | code | major | `Lab02StageSvg.razor` dots, `lab-stage.js` `drawDots` | A one-point dot outside the y range was not drawn (about 19 % of seeds lose one at the default), recreating P6 and breaking DS-19's clamped-marker rule | Decided by product-owner (DEC-205: clamped to the edge with LAB07's chevron); fixed 6cc54018 |
| CR-2 | code | minor | `Whisker` / `drawWhisker` | At σ = 0 a zero-length whisker drew a cap on the support bound | Decided by product-owner (DEC-205: not drawn); fixed 6cc54018 |
| UI-1 | ui | major | `app.css` desktop grid | The row-paired 2x2 explanation left the left track empty beside a tall Theory, up to ~1190 px on LAB04 | Decided by product-owner (DEC-196 amended: independently stacked columns in DOM order); mechanism by tech-lead (`.quant-lab-explain` wrapper, last row 1fr); fixed 5def9d29 |
| UX-1 | ux | major | `Lab02Text.ChartSummary` | At n = 1 the charts' text alternative described a shaded band and log-log errors that are not drawn | Decided by product-owner (DEC-203 amended wording); fixed 6cc54018 |

Pre-existing (from unchanged code, verified, not fixed here):

- LAB02's summary does not mention the Error chart's all-zero message at σ = 0 (`Lab02Text.cs:398`,
  ux) - follow-up: the n = 1 fix of UX-1 touches the same method; the σ = 0 clause is folded into it
  only if it stays one line, otherwise a Tier 0 PR.
- After Share, Tab reaches the readouts before the panel (DOM order of the island; ux, also in
  *Results*) - follow-up: next lab audit.
- The live canvas stage differs in height from the SVG prerender on LAB02-LAB07 (8-32 px), a layout
  shift at the hand-off (ui, also in *Results*) - follow-up: next lab audit.

### Round 2 (range bc0fd885..6cc54018; Release publish of the branch, Production)

Reviewers: code, ui, ux (the ones with a round-1 finding accepted). Code: PASS, CR-1 and CR-2 closed.
UX: PASS, UX-1 closed (reading and focus order of the new columns checked). UI: UI-1 closed (two
independent stacks on all seven labs at 1200-1920, ui-check 556/556), one new finding:

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| UI-2 | ui | major | `Lab02StageSvg.razor` off-scale chevron | The SVG chevron was in viewBox units while the dot is a non-scaling px stroke: at 360 px it shrank to about 1 px under the dot, so a clamped dot looked in range (canvas correct) | Fixed b96a8eb1 following LAB07's precedent (a fixed-px inline SVG in the plot's HTML overlay); ui-check `l2-chevron-clear` added (558/558); diff and screenshots at 360, 768 and 1440 reviewed by the main agent - no third round |

Not covered: real screen readers, Firefox and Safari (the installed Playwright WebKit and Firefox
builds do not match playwright-core 1.56.1).

## Open questions

All answered; none escalated.

1. **Tier?** Tier 1 with Plan, with Q-025's Tier 2 triggers - decided by tech-lead (T1): one
   frontend zone, presentation only; `MainLayout` is markup, not hosting.
2. **The frame's width and the text pages?** 1440 px content, 1rem padding, centred, on every
   page; About, Methodology and NotFound keep `max-w-prose` left-aligned at the frame edge; Home
   and the catalogue use the full frame - default proposed by product-owner (DEC-195): one frame
   per site so the header never jumps between pages; 1440 is what the labs use; DS-16 requires the
   left alignment. Mechanism `.quant-frame` - decided by tech-lead (T7).
3. **Where does Readouts go on desktop?** It stays under the panel; the explanation becomes two
   equal columns - decided by product-owner (DEC-196): Readouts beside the stage would leave the
   panel 100-300 px tall (measured stage 523-1052 px, Readouts 587-940 px, panel content 846-1180
   px on the seven labs); "more columns" is DS-17's own remedy; reading order holds.
4. **How can the title row keep Share with equal columns?** It cannot right after the title text:
   the title spans the left region and Share starts at the panel column - mechanism decided by
   tech-lead (T6), placement default proposed by product-owner (DEC-201): still right of the title,
   on a grid column edge (DS-16).
5. **Error chart axis: parameter-fixed or data-fitted?** Parameter-fixed, 10 % of the reference's
   log span each side, at least one decade - default proposed by product-owner (DEC-197; the
   one-decade floor added in spec review): a running mean's error reaches 0, so a data fit would
   stretch without limit; a short reference cannot bound a readable log axis. Arithmetic decided by
   tech-lead (M3).
6. **Running means range with the band off, and snapping?** Same range with the band off; ends
   rounded outward one decimal finer than the step, not snapped to ticks - default proposed by
   product-owner (DEC-198): snapping to a whole step could fall below 80 % (3.156 -> 4).
7. **What do one point and n = 1 draw?** Dots at any n; at n = 1 a linear [0, 2] axis, a whisker
   mid-plot and an Error message - default proposed by product-owner (DEC-199, DEC-203, amended in
   spec review): a one-point line is invisible; whole-number ends keep the marks off the axis line
   only on an axis including 0; one point has no slope. Built without a new layout value - decided
   by tech-lead (M2).
8. **DS-20 for every lab now?** LAB02 only; the other labs next; typesetting fixes for every lab -
   decided by product-owner (DEC-200, amended in spec review; DEC-188 asks one notation everywhere).
9. **Where do the end labels live, and is a layout version bumped?** `ChartTicks.WithEnds`,
   `LogTicks`, `ClearEnds`, `EndLabel` with JS mirrors; no packed ticks, no `StageLayout.Version`
   bump; no grid line at an added end - decided by tech-lead (T2; T2c default proposed).
10. **Tests?** Unit tests for the helpers and ranges, host tests on the prerender, ui-check cases
    for the layout, manual checks for the canvas - decided by tech-lead (T3); no JS runner exists.
11. **End label text?** 3 significant digits on real axes, exact integers on count axes, E notation
    below 1e-4 - default proposed by product-owner (DEC-202): 2 digits misplace the label visibly,
    4 are readout precision and widen the gutter; a count must not contradict the readouts.
12. **Formulas wider than the column?** Broken onto two lines (before the relation sign, or before
    ", coverage"), at every width - default proposed by product-owner (DEC-196, amended in spec
    review: measured 414 and 446 px against 380); one `<math>` with a two-row `mtable` - decided by
    tech-lead (M1).
