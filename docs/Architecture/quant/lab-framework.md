# Quant lab framework

What every lab page shares: the island, the per-lab contract, controls, the stage module and its layout table, the interop, progressive fill, the address bar and formulas. Descriptive: the code wins. Map: [README.md](README.md).

## The island and its prerender

`Lab01Lab` (Quant.Web, `Labs/`) is split into child
components (`LabHeader`, `LabNotices`, `Lab01Stage`, `Lab01Readouts`, `Lab01Panel` inside
`LabParameterSheet`, `LabPlaybackBar`, `Lab01WhatYouSee`, `Lab01Theory`, `LabTryThis`; the
`Lab*` ones are lab-generic, see *Lab-generic and per-lab types*), so per-frame work
re-renders only the child that changed. **The island's language** (spec Q-059, R13): every
`LabNNLab` and `LabPreview` take `[Parameter] public string Language` (a code, default `"en"`)
and wrap their content in `<CascadingValue Value="QuantText.For(QuantLanguage.FromCode(Language))"
IsFixed="true">`; a child that renders converted text takes `[CascadingParameter] QuantText
Text`. The page passes `PageLanguage.Language.Code`; `LabPreview` also takes `LinkLanguage`,
the code of the language its link's target is offered in, which the page computes with
`QuantPages` (`PageLanguage.LinkLanguage`) and the island cascades by name
(`LabPreview.LinkLanguageName`). Only strings cross the island boundary - never a bundle, a
`QuantLanguage` or a `LabEntry` - and no static holds a current language, since every island
shares one runtime. A lab page stays English until its lab is translated. On the server
(`!RendererInfo.IsInteractive`) it parses `Query` with the engine's `LabLink`, computes the
snapshot, and renders the chart as inline SVG (`Labs/Lab01Distributions/Lab01StageSvg`: the plot alone on
a fixed `0 0 800 400` `viewBox`, no `<style>` element) with its text as HTML around it - the
rotated y title (`ChartYTitle`, see *Chart y titles*), the y tick labels in a column reserved in `ch`, the x tick labels and the x
title in rows under the plot, each label placed by a percentage of the plot in a `style`
attribute - so chart text is never scaled with the drawing and keeps fixed sizes at every
width: tick labels 0.75rem, axis titles 0.875rem (`--quant-text-label`) (DEC-40, DEC-42, spec
Q-008). Labels that do not fit are thinned, never shrunk: the wrapper is a
CSS container, and each label carries literal visibility classes per band of container widths
(`ChartTickBands`), decided on the server by `ChartTicks.Thin` at each band's floor with the
reserved widths - first and last always, axis titles always, no script. The stage module
thins the canvas's labels with the same rule at its own width with measured widths, and draws
them at the same fixed rem sizes as the prerender, never scaled with the chart's width, so the
hand-off from SVG to canvas shows no change in text size (DEC-42). It renders the readouts as text, the link's notices, and every
control `disabled`, so a crawler and a no-script reader get a complete page. In the browser Blazor
replaces the prerendered DOM (no hydration and no `PersistentComponentState`: the same query
is parsed again, deterministically). The interactive render keeps the same SVG until
`LabStageInterop.ImportAsync` has loaded the stage module; the island then renders a hidden
`<canvas>` in the same box, registers itself as a stage and calls `start`. The module's
**first `draw`** sets `data-stage-live` on the stage box (`[data-lab-stage]`), and CSS hides
the SVG and shows the canvas. Controls stay disabled until the stage is live; if the module
cannot load or start, the SVG stays and a notice says so. Leaving the page disposes the
island, which calls `stop`.

**The island is keyed** (spec Q-053, DEC-427): each lab page gives it a constant key,
`<Lab11Lab @key="Lab11.Slug" ...>`. ASP.NET Core re-creates a root component without a key when
its parameters change and skips it when they are equal; a keyed one keeps its instance and always
gets the new parameters. So an enhanced navigation to the same page - the Labs menu's own lab
entry, Back, any link with another query - keeps the live island and reaches `OnParametersSet`,
which calls `Reopen(Query)` on every parameter set (no guard of its own). `Reopen` is a no-op
exactly when the query, parsed and adjusted as an opening would apply it (`AdjustLink`, the
progress clamp, no `t` without progress), formats to the current `CanonicalQuery`; otherwise it
re-opens - the bare path resets to the defaults - keeping the playback speed, with a cross-fade
and the sliced live fill. Every parameter set after the first also focuses the h1
(`LabStageInterop.FocusHeading`), because `FocusOnNavigate` acts on a path change only; the lab's
own `replaceUrl` is no navigation and moves no focus. The prerender is the same HTML for a crawler
and an enhanced navigation.

**The reading and focus order** (spec Q-047, F1, DEC-415: inputs before outputs, the DOM order
is the visual order): on LAB01-LAB15 the island's root elements are, in DOM order, Share (with
the tablet's "Parameters" toggle), the paper (see *The paper area*), the tab strip or surface selector
(LAB10, LAB11), notices, the stage, the dock (`quant-lab-dock`: the parameter panel, then the
playback bar where the lab has one), the readouts, and the explanation (What you see, Theory,
Try this). Tab therefore reaches the panel and the playback bar before the readouts. Grid
areas place every item. From 1200 px (spec Q-073, DEC-597) the grid has three tracks, the
middle one `calc()`-sized so the first track and the last two, with the gap between them, are
two equal halves of the frame: the playback bar stands directly under the stage and the readouts
directly under the playback bar (under the stage on a lab without one), as wide as the stage and
at their natural height; the panel stands in a 360 px track on the right and spans the notices,
stage, playback and readouts rows, taking their height (at least 24rem) and scrolling on its own;
the explanation spans the frame in two halves (What you see over Theory, Try this over Caveats),
its prose text capped at 75ch. Below 1200 px the playback bar, and without script the panel, sit
under the stage above the readouts. No CSS `order`, no
split dock; each `Lab*Lab.razor`'s header comment lists its order, and the host tests
`Get_EveryLab_DockPrecedesReadouts` and `Get_EveryLab_ReadoutsPrecedeExplanation` pin it.

### The paper area

Spec Q-029 (DEC-216), spec Q-048 (DEC-418, DEC-419), spec Q-049 (DEC-420..423) and spec Q-072
(DEC-596, which supersedes DEC-230's two views and DEC-417's columns). Every lab's island
(LAB01-LAB15) renders `Labs/LabPaper` over its `LabNNText.Paper`, a `LabPaperEntry(Year, Paragraphs, Citation, CitationLanguage)`,
as its second root after Share, prerendered and without script. `PaperParagraphs`, a virtual
member, is an essay of two to three paragraphs (70-130 words each, 220-330 in all), and `Paper`
builds the entry from it on each read. The root (`data-lab-paper`, `[grid-area:paper]`) is, from
1200 px, the grid row `"paper paper paper"` after the noscript row, across the frame; below, a
full-width item.

It holds one view at every width: a single native `<details>`, closed (no `open`), its state
neither kept nor linked, whose `<summary>` (`min-h-11`, muted label type, the native marker) reads
"{year} · About the paper"; the stage follows it directly. Inside, in order: the essay, each
paragraph its own `<p>` in one column of at most 75ch (`max-w-[75ch]`, DS-17); LAB10's equations
(below); the citation line. `app.css` holds no compact, wide or prose rule for the paper.

The citation line (`<p data-paper-link class="max-w-[75ch] ...">`) holds the citation with no
lead, plus " ({language})" when set (LAB08 "in French", LAB02 and LAB03 "in Latin"), as plain text:
the paper root holds no link, no URL and no DOI (DEC-418). The essay and the language note are the
lab's text, translated with it; the citation stays as published, in the work's language,
`CitationLanguage` (default `"en"`; `"la"` on LAB02 and LAB03, `"fr"` on LAB08), and `LabPaper`
wraps it in `<span lang="...">` whenever that differs from the page's language, on English pages
too (spec Q-060, R9; DEC-445). `LabPaper.IsBook` (DEC-422; LAB02 and LAB14) changes only the
summary noun: "{year} · About the book". On LAB01-LAB07 the citation is the const
`LabNNText.PaperCitation`, and no essay holds a formula symbol (DEC-423).
`QuantBffHostTests.Paper`'s `Get_EveryLab_PaperHeaderHasNoLink` and
`Get_EveryLab_PaperHeaderFollowsShare` pin this on every lab; `PaperViewsTests` checks that
`app.css` has no per-breakpoint paper rule.

**Equations** (spec Q-052, DEC-425): `LabPaper`'s optional `EquationsLead` and `Equations` render,
inside the `<details>` after the essay and before the citation, a `<div data-paper-equations>`
with the lead (at the 75ch measure of `.quant-lab-paper-equations > p`) and each formula in its
own `.quant-formula`. LAB10 is its only user; `Get_EveryLab_PaperEquationsOnlyOnLab10` pins that,
and the no-link check ignores the `<math>` elements, whose namespace URI is markup, not an address.

## Chart y titles

**Chart y titles** (spec Q-025, F08; DEC-190 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). A LAB01-LAB07 y title (LAB06 and LAB07 since spec Q-026) is
at `text-label`, never smaller, centred on its plot, shifted down only as far as its top meets
the plot's top, and may run down to the bottom of the x-tick row (its span S, the plot's height
plus the 1.5rem tick row) but never into a heading or caption row; when it is longer than S it
wraps at word breaks into the fewest lines that fit, **at most three**, and column 1 widens by
one title line per added line. It is never clipped, shrunk or shortened, and the prerender, the
no-script view and the canvas follow the same rule. A plot shorter than its title's longest
word gets a **least height**: LAB03's Source plot is at least `Lab03ChartModel.SourceMinPlotRem`
= 3rem ("Probability", phone widths only), as LAB04's stack is at least 250 px; only that plot
grows. A title that would need more than three lines at 320 px is a copy defect.
- **In the SVG** every chart frame - `Lab01StageSvg`, LAB02's and LAB03's two charts, LAB04's
  stack and two small charts, LAB05's test-statistic and power charts - renders its title with
  `Labs/ChartYTitle`: an absolute box over the plot row and the x-tick row (`Placement`, a
  literal grid class string) that never sizes a row, holding the vertical
  (`writing-mode: vertical-rl`, rotated) title and a 1.5rem spacer centred together with
  `justify-center-safe`, so a title longer than the plot falls back to start at the plot's top.
  CSS cannot measure text, so `Text/ChartTitleWidths` holds every y title's measured widths in
  em at `text-label` (Manrope 0.875rem, `ChartYTitle.TitleFontRem`), rounded up to 0.05em, as a
  `ChartTitleWidth(OneLineEm, TwoLineEm, ThreeLineEm)` - L, and W2 and W3 the longer line of the
  best two- and three-line break at spaces (L >= W2 >= W3 > 0). `ChartYTitle.LinesFor(width,
  yLabelRem, heightPerWidth, minPlotRem)` gives the column's width as a CSS expression in the
  chart wrapper's `@container` units - one line when L <= S1, two when W2 <= S2, else three, Sn
  being the span with an n-line column - and `ExtentFor(width)` the title span's `max-height` B,
  the widest line of the fewest-line break that fits (L, W2 or W3 against 100 %), so the
  centring places a wrapped title exactly; `LineCount` and `SpanRem` are the same rule in rem,
  for the tests. Charts sharing a title column (LAB02's and LAB03's two charts, LAB04's and
  LAB05's stacked small charts) take `ChartYTitle.Widest` of each chart's `LinesFor`, so their
  plots line up. The table is keyed by the title's text, so charts that share a text share one
  entry (LAB10 Hedging's "Price S" is LAB08's paths entry); an entry pinned to a browser
  measurement takes W2 as max(measured W2, L/2), rounded up to 0.05em (spec Q-050, G3).
  A new or changed y title is measured again; the ui-check verifies that no
  title is wider than its entry (see [08-Testing-Strategy.md](../08-Testing-Strategy.md)).
  `Lab01ChartModel.TitleLineRem` stays the one-line value for legend insets and LAB05's
  wide-layout sizer.
- **In every language** (spec Q-059, R19): a translated y title has its own measured entry,
  keyed by its text like every other. LAB01's titles are `Lab01ChartText` instance members, so
  the English keys read `Lab01ChartText` and the es and uk entries `Lab01ChartTextEs` and
  `Lab01ChartTextUk`, measured in the browser with ui-check's L/W2/W3 method.
  `ChartTitleWidthsTests.For_EveryLanguageLab01YTitle_HasMeasuredWidth` fails on a missing
  entry. A translated title that cannot fit the three-line cap at 320 px is fixed in that
  language's copy with the field's standard term, never by layout or an exception (DEC-443;
  LAB01's Frequency title is "Frecuencia relativa" in es and its standard counterpart in uk).
- **On the canvas** the stage module mirrors it: `yTitleLines(context, text, fonts, span)` takes
  the fewest k <= 3 whose least k-line break width fits the span and wraps with `wrapCaption` at
  that width (one line when the title fits), and every LAB01-LAB07 measure function
  (`measure`, `measureIntervals`, `measureSmallPair`, `measureTests`, `measureWalks`,
  `measureMonteCarlo`) lays its plots out with a
  one-line title column and steps it to two, then three lines while a title needs more
  (`yTitleColumns`), the lines kept on the metrics per chart and shared columns taking the
  larger count; `drawYTitle(context, metrics, plot, lines, left, alpha)` draws each line rotated
  -90 degrees, B the widest, the block's top at max(plot top, plot centre - B/2), the first line
  leftmost. `measure()`'s means branch mirrors the Source plot's 3rem least height
  (`SourceMinPlotRem`). `drawPlotAxes` takes `yTitle` as lines for every chart; the one-line
  `drawYTitleOneLine` is gone (spec Q-026).

## Axis ends

**Every numeric axis labels its ends** (DS-20; spec
`docs/Specs/archive/quant/Q-045-lab-axis-audit.md`, A1; LAB01-LAB10). A chart model gives each
axis an `<Axis>LabelTicks()` member, `ChartTicks.WithEnds(<Axis>Ticks(), min, max[, log: true])`:
the grid's ticks plus the exact min and max wherever no tick lies within 5 % of the axis length
of them. The StageSvg builds the labels with `Lab02StageSvg.AxisLabels.Of(grid,
model.<Axis>LabelTicks(), count)` and thins them through `axis.Visible(...)`; its y-label column
counts `AxisLabels.Texts`, end labels included. On the canvas the kind calls core's
`endLabels(grid, min, max, log, count)` and passes the result as `ends` to `drawPlotAxes`
(LAB01's `distributions.js` included); each y gutter is `labelColumnPx` of that axis's `ends`
texts (core's `yTickLabels`, `measureSmallPair` and every kind's own measure), so both views
reserve the same column (*The hand-off height*).
- **`count: true`** only on an axis of whole counts, so an end prints as the exact value
  (`count: false` prints 4228 as "4230"): LAB04 Coverage and Bias x [1, R], LAB06 paths x [0, K],
  LAB06 positions x and paths y, LAB07 convergence x (log, 1 to max(N, 10)), and LAB02's k axes.
  No y axis is a count axis: LAB01's Frequency is a share in (0, 1] and labels as a continuous
  axis.
- **A y axis from 0 labels its 0** (DEC-398, A2) as an end: the grid ticks keep
  `.Where(tick => tick > 0)` (JS `filter((tick) => tick > 0)`), so no grid line lands on the x
  axis, and `WithEnds(ticks, 0, max)` adds the 0 label. At a 0/0 corner both axes keep their 0.
- **A decided domain** keeps its fixed range and ticks and still gets its ends: LAB04's stack x
  [mu - 4 sigma, mu + 4 sigma], LAB04's bias y [0, 1.25 sigma^2], LAB07's convergence y [0, 4].

### Data-fitted and held tops

**`ChartTicks.FittedMax(contentMax, count = false)`** (DEC-399, A3) rounds every data-driven y
top: top = `Headroom` x contentMax; step = `NiceStepFor(0, top, 5)` (at least 1 on a count axis);
the next multiple of step at or above top when the content spans at least 80 % of it, else top
rounded up to a multiple of step / 10 (of 1 on a count axis), rounded to that unit's decimals as
`ChartTicks.For` rounds a tick. Never below top; 1 when the content is 0 or less. The `Headroom`
constants stay; call sites keep their floors (LAB06 `PositiveOrOne`, LAB05 and LAB07
`Math.Max(..., peak)`). No JS mirror: every kind reads its y max from the geometry header.

**Held tops** (A3b): `ChartTicks.HeldMax(held, contentMax, count = false)` returns `held` while it
is finite, positive and 0.8 x held <= contentMax <= held / `Headroom`, else `FittedMax` afresh, so
a top does not creep during a run; there is no extra re-fit at run end. Used by Lab01 `YMax`,
Lab03 `YMax` and `SourceYMax`, Lab05 `YMax`, Lab06 `PositionsYMax` and `TimeYMax`, Lab07
`SpreadYMax`; a top fixed by the parameters is not held.
- **State**: each such lab's StageFrame keeps `_tops`, a `readonly record struct LabNNTops`
  declared beside its ChartModel (`Lab01Tops(YMax)`, `Lab03Tops(Y, SourceY)`, `Lab05Tops(YMax)`,
  `Lab06Tops(PositionsYMax, TimeYMax)`, `Lab07Tops(SpreadY)`; `None` = NaN), passes it into the
  model update and reads the drawn tops back. `From`, `NotComputed` and a fresh reusable model
  use `None`.
- **Fresh** (None): a new frame instance (link open, prerender, card preview) and a reopen, seen
  through `LabSession.OpenCount` (incremented in `Open` before `OnOpened`; `Lab01Session.Reopen`
  likewise). A parameter or seed change while live keeps the held top, and so does a view toggle,
  except one that changes what the y axis measures (LAB01 `YAxis`: fresh). Prerender and the first
  live frame agree: both are `FittedMax` of the same content.
- **The refit morphs**: `LabStageFrame` asks `protected virtual bool Refitted(TModel model)`
  (false by default; a lab returns true when its last build re-fitted a held top). In `DrawShown`,
  after the catch-up block, a requested `Transition.None` becomes `Morph` when `Refitted` - never
  on a provisional draw, nor on the first final draw after one (`_afterProvisional`: a move's
  release swaps instantly, Q-009 rule 12); reduced motion still draws with none.
  `Lab01StageFrame`, with its own draw path, applies the same rule. The morph survives the play
  draws that follow through core's tween retarget (*Drawing, design tokens and stage flags*).

### Bar axes, bounds, unbounded references and tick bands

- **A discrete bar axis** (DEC-400, A4), bars centred on support values, runs over the slots
  [first - h, last + h], h the bar half-width (0.5 on integers, 1 on LAB06's parity lattice). Its
  end labels are the outermost support values in view (`WithEnds(ticks, first, last)`), never a
  half-slot value, and DS-18's 80 % fit is measured on [first, last]; an axis sharing such a range
  inherits it (LAB06's paths y). C# and JS derive (first, last, h) from the same header fields:
  LAB01 discrete x (`XMin + 0.5`, `XMax - 0.5`), LAB03 Source discrete and Show = Mean discrete,
  LAB06 positions x and paths y (the range's min + 1 and max - 1).
- **A band at a hard bound** ends there with its fill and no edge stroke along the bound: the SVG
  draws the polygon and its `data-band-edge` edges unclamped (the viewBox overflow clamp only)
  inside an exact-plot clipPath, `BandClip` (LAB02, LAB04's Coverage band, LAB07's convergence
  band); the canvas's `paintBand` clips to the exact plot rect.
- **An unbounded reference** (DEC-401, A6; DS-19 exception): a reference curve with a pole inside
  the axis domain (LAB06's arcsine density) leaves through the plot edge with no cue and never
  sets the range.
- **Tick bands** (A5): every `ChartTickBands.ClassesFor` call in a lab StageSvg (LAB01-LAB11)
  passes `ChartTickBands.StageBands` (the 15.625rem floor, then one band per rem from 16rem to
  63rem, every `Bands` entry among them; spec Q-056), so at any width the prerender keeps or
  drops a label within 1rem of where the canvas does.

## Lab-generic and per-lab types

**Lab-generic and per-lab types** (spec Q-011). What every lab page shares is in `Labs/`,
what one lab owns - its island and page-level components included - in `Labs/LabNN<Name>/` (see [01-Solution-Structure.md](../01-Solution-Structure.md),
*Quant frontend: lab-generic and per-lab types*). The lab-generic leaf components -
`LabSlider`, `LabSegmented`, `LabParameterSheet`, `LabPlaybackBar`, `LabHeader`,
`LabNotices`, `LabTryThis` - take plain
values (`ParameterValues`, `ControlSpec`, `Playback`, `Seed`), their strings and plain
delegates, never a session, so one lab's panel composes them without an interface. The key
and slider algorithms are the static `LabControls` over a `ControlSpec` (`NextValue`,
`DragValue`, `NextChoice`, `SplitRepeat`, `KeyTakesDragPath`, `UniformStop`, `ProductStop`,
`SliderPositions`, `SliderValue`, `PositionOf`, `LadderMove`); each lab keeps its own static
control class (`Lab01Controls`, `Lab02Controls`, `Lab03Controls`, `Lab04Controls`,
`Lab05Controls`, `Lab06Controls`, `Lab07Controls`), whose public
members forward, since spec Q-019, to a private `LabControlTable` over the lab's
`LabDefinition` and its `ControlSpec`s (`Spec`, `SliderPositions`, `SliderValue`, `PositionOf`,
`NextValue`, `DragValue`, static `RangeLabels`, `UniformStop` with the constraint lookup once,
`ProductStop` over the definition's `EffectiveMax`); the kind, ladders, band and `EffectiveMax`
stay per lab.
The bridge, the interop and the draw delegate are `LabStageBridge`, `LabStageInterop` and
`LabStageDraw` (its own file since spec Q-019), and the layout header every chart kind shares is
`StageLayout` (see *The stage module*). **The lab session and stage frame bases** (spec Q-019,
DEC-110, decided by tech-lead; supersedes Q-014's decision to keep the sessions per lab):
LAB02, LAB03 and LAB04 run on lab-generic bases in `Labs/`, with protected hooks for each lab's
own rules; LAB05 (spec Q-020) is the first lab built on them, LAB06 (spec Q-022) the second and
LAB07 (spec Q-024) the third.
- `ILabComputation<TParameters, TSnapshot>` (`Ready`, `Max`, `Retarget`, `Fill`, `Snapshot`,
  `Provisional`); `ILab02Computation`, `ILab03Computation`, `ILab04Computation`,
  `ILab05Computation`, `ILab06Computation` and `ILab07Computation` derive from it and add only
  their extras (LAB02's `Sequences` and `RunningMean`, LAB04's running coverage and variance
  means, LAB05's `FamilyHasRejection(b)` and `Test(replicate)`, LAB06's `Position(path, step)`,
  LAB07's `Point(i)` and `RunningEstimate(k)`).
- `LabSession<TParameters, TSnapshot, TResult, TComputation>` (`Labs/LabSession.cs`, with
  `LabFrameFill`, `LabDrawState` and `ILabFrameSession<TParameters, TResult>`, what the stage
  frame reads) holds the link, state, playback, key, failure, hold, DEC-54 and refresh machinery
  and the public members the three sessions shared (`ApplyParameter` - and since spec Q-066
  `ApplyParameters(firstId, first, secondId, second, drag)`, two values as one change: the second
  checked against the values with the first applied, one invalid refusing both, continuous only when
  both are, the move hook run once with `firstId` - `Refresh`, `Advance`,
  `CanonicalQuery`, `ShareUrl`, `Reopen`, `DrawState`, `DrawPendingReason`, `ShowsWorkWarning`,
  `ComputationErrorReason`, ...). The base constructor makes no virtual call; the derived one
  ends with `Initialise(link, appliedQuery)`. Its abstract hooks are `ParametersFrom`, `SizeOf`
  (the playback maximum), `UnitsPerSecond`, `ItemsPerUnit`, `LinkNotices`, `ResultOf`,
  `TransitionBetween`, `MessageFor` and `WorkTotal`; its virtual hooks, no-op by default, are
  `IsContinuous` (`Class == Model`), `OnMoveStarting` and `OnHeldDragStarting` (both called
  before the values change, at a continuous and at a held drag's start; LAB05 and LAB07 override
  `OnHeldDragStarting`, for their n drag), `ReleasesIntoAfterMove` (false; LAB02, LAB03 and LAB06
  release into AfterMove), `OnMoveEnded` (LAB04's held stack axis, LAB05's, LAB06's and LAB07's
  held axes; LAB02, LAB03 and LAB06 clear "the move began complete"), `OnDiscreteChange` and
  `OnOpened`. The DEC-54 strings are
  `LabText.AboveLevelCaption`, `AboveLevelReason` and `Computing`, which `Lab02Text` aliases.
- `LabStageFrame<TSession, TParameters, TResult, TModel>` (`Labs/LabStageFrame.cs`, with
  `LabStageFrameResult`) holds the frame step; a lab overrides `BuildModel` and
  `NotComputedModel`, LAB02 `RepackHeld` (its band while held), LAB07 `IsBehind` (its
  model still reading points within the per-frame budget; spec Q-024, a Q-019 amendment) and
  LAB15 `IsBehind` (its surface still drawn from the held one, undimmed), and
  LAB10 `OnFilled` (run once per frame after the fill and before the draw, no-op by default, so a
  lab can call `RequestDraw` and ask for a transition from what the fill changed - LAB10's prefix
  axes, spec Q-036). While
  `IsBehind` is true for the model built in a frame that takes Shown, the next such frame
  rebuilds it and `Step` reports `KeepRunning` until it catches up or the run fails. A change
  that asked for a transition (a seed change's cross-fade, an estimator morph) holds meanwhile
  (DEC-46): nothing is drawn, the last view and its readouts stay, the transition is kept, and
  the first caught-up frame draws once with it and without the tag. The hold lasts at most
  `FillPolicy.UpdatingAfterMs` (1 s), counted from the first stale frame - the fill's hold clock
  continued, not restarted; past it, and for a change without a transition (a scrub, playback),
  the frame draws what the model has with the Updating tag and no transition until it catches
  up, and the kept transition is dropped; a provisional or not-computed frame drops it too
  (review CR-1, tech-lead). LAB01-LAB06 keep the default (false). The derived constructor ends
  with `BuildHeldIfNotLive()`. `ILabChartModel` (`Pack`) is implemented by `Lab02ChartModel`,
  `Lab03ChartModel`, `Lab04ChartModel`, `Lab05ChartModel`, `Lab06ChartModel` and
  `Lab07ChartModel`.
- **LAB01 stays on its own session and frame** (DEC-112): `Lab01Session` and
  `Lab01StageFrame` have no work level or DEC-54 path, a non-null `Shown`, the `Lab01Compute`
  seam and a lazily built held model; LAB01 takes part only through `LabControlTable` and
  `LabStageDraw`.
- **A new lab's contract** (DEC-113): an `ILabNNComputation : ILabComputation<...>` and its run
  computation, a `LabNNResult` record, a sealed `LabNNSession : LabSession<...>` with its
  constants, static `Open`/`FromLink`, the abstract hooks and any virtual ones, a sealed
  `LabNNStageFrame : LabStageFrame<...>`, a chart model implementing `ILabChartModel` and a
  static `LabNNControls` over a private `LabControlTable`; a lab that needs a further hook adds
  it to the base in its own spec.
  A lab with a scaled control also overrides `ControlSpecOf` and uses `OutOfRangeMessage` (see
  *Display scale and unit*).

There is no generic island, panel, chart model or readout roll (DEC-111): each lab has its own
island, panel, stage, readouts, chart model, readout roll, link notices, stage SVG and card
preview.

### A lab without progress

A lab state may have no progress (doc 03, ENG-04 and ENG-40; DEC-269; spec Q-032): LAB11, LAB12
and LAB10's price tab. `LabDefinition.ProgressMaxOf(values)` gives the bound or `null`: the
always-applying Integer `SizeParameterId` (LAB01-LAB09), or the init function `ProgressBound`
(a static, pure lambda; at most one of the two), or neither. `LabLink.Format` writes no `t` for a
state without progress and throws on a non-zero progress; `Parse` returns progress 0 and drops `t`
from the rejected keys whatever its text. `LabDefinitionInvariants` checks that a Try this whose
state has no progress uses `ProgressDirective.Keep`.

On `LabSession` (LAB02-LAB15 run on it; LAB01's own `Lab01Session` is reached only through
`LabLink`):

- **`HasProgress`** is `ProgressMaxOf(Values) is not null`, held from the last open or change.
  Without progress the playback is **pinned** (`Playback.Pin(max)`: `Max = Progress = max`,
  `Completed`, failure reason cleared, timing reset), and `SizeOf` is the run's work-item count,
  so the key, the fill plan and the snapshot run at the run's maximum with no branch: `FillPolicy`
  slices the fill, a continuous move draws provisional frames, and `ItemsPerUnit` counts the items
  per work item. `Advance` adds nothing, a Try this ignores its directive and `CanonicalQuery` has
  no `t`.
- **The re-pin**: `Advance` and both `Refresh` overloads pin again first when a move from outside
  (a preview's `Restart`/`Play`, a stray bar) left `Progress != Max` or `Playing`, so it costs one
  frame and never reaches the key. `Playback` has no pinned flag.
- **The agreements** (lab defects, `InvalidOperationException` in every build, never ENG-04):
  with progress, `SizeOf(Parameters)` equals `ProgressMaxOf(Values)`, checked in `OpenFrom` and
  `ApplyValues` before any state changes; without progress, the run's `Max` after `Retarget`
  equals the playback's, checked between the `Refresh` tries (retarget in the first, plan, fill
  and view in the second).
- **A values change** calls `protected virtual int ProgressAfterChange(from, to, progress)`
  (`progress` null when `from` had no progress) on every change, so a lab can save and restore
  per-state progress (LAB10's per-tab memory). Into no progress: `Pin`, the return ignored. Else
  the return clamped to the size: when it equals today's clamped progress only `ClampTo` when the
  size changed (a failed playback stays failed), otherwise `ClampTo` then `Seek` (which leaves
  `Failed`). The base returns `progress ?? 0`: entering progress lands on 0, `ready` (DEC-266).
- **Opening** calls `protected virtual LinkParseResult AdjustLink(LinkParseResult link)` first in
  `OpenFrom` (spec Q-035), so `Open`, `FromLink` and `Reopen` all pass the parsed link through it
  before the size check, the notices and the first retarget. The base returns the link unchanged; a
  lab may override it to open a state its page cannot show yet as one it can, or to snap a linked
  value. Only LAB11 overrides it, to snap `tstar` to a quote maturity (spec Q-038).
- **Applying** calls `protected virtual ParameterValues Normalise(ParameterValues values)` (spec
  Q-038) only at the top of the private `ApplyValues`, before the size check and
  `TransitionBetween`, so `ApplyParameter` (after its raw range check), `ApplyTypedValue`, presets,
  Try this and `Reset` all apply the normalised values; the values, field, canonical query and
  view then hold them. The base returns the values unchanged; an override returns valid values
  and is idempotent. Only LAB11 overrides it (the `tstar` snap, as its `AdjustLink`); opening goes
  through `AdjustLink`, not `Normalise`.

A lab with states without progress (specs Q-033 onwards) also meets the consumer rules of spec
Q-032, *Requirements on consumers*: `SizeOf` a pure function with
`SizeOf_EqualsComputationMaxAfterRetarget` over `ReachableStates` in its session tests; Try this
`Keep` and progress memory cleared in `OnOpened`; `LabPlaybackBar` and the Space, ArrowRight,
Home and End shortcuts only while `HasProgress` (no bar in the prerender either); the card and
hero as the completed still, no play on hover or focus, no Play/Replay, no `t` in the hero link
(DEC-267); ENG-04's partial mark as an inline `LabNotice` above the stage (DEC-268; every lab since spec
Q-054, *Failure notices* under *Shared controls, readouts and feedback*).

## Shared controls, readouts and feedback

**Shared controls, readouts and feedback** (spec Q-025; DEC-181..187 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)).
- **Readout explanations** (F03, DEC-186). Every readout name and every undefined "—" in
  `Lab01Readouts`..`Lab07Readouts` (LAB06 and LAB07 since spec Q-026), in the full card and the phone strip, is a `Labs/LabTip`:
  a trigger (`data-tip`, `tabindex="0"`, a dotted `text-muted` underline and a help cursor)
  holding its tooltip, which shows on hover, on focus and on tap (a tap focuses it) and is named
  by the trigger's `aria-describedby`. The tooltip sits inside the trigger, so moving the
  pointer onto it keeps it shown, and is `aria-hidden`, so it is read once, as the description,
  not as part of the name (review UX-1). Escape hides it with focus kept: the stage module sets
  `data-tip-dismissed` (see *The stage module*), cleared on blur or pointer leave. `LabTip`
  takes strings only (`Id`, `Text`, `Tip`, the aria-hidden `Before`/`After` arrows, literal
  `TriggerClass`/`TipClass`), so a readouts render with nothing changed skips it; the full card
  anchors the tooltip on the trigger (`relative`), the phone strip on its `dl`, so a tooltip near
  the edge cannot widen the page. Ids are `labNN-readout-tip-<readout>` for "—" and
  `labNN-name-tip-<key>` for names, `-strip` in the phone strip, `<key>` independent of the
  name's text. In the phone strip a label naming a sample | theory pair carries both card tips,
  sample first (review UX-2). LAB03's range counts carry LAB01's "◂ " / " ▸" arrows (F17).
  LAB06's and LAB07's readouts use the same `LabTip` (spec Q-026).
- **The boundary cue** (F04, DEC-187). `LabSlider` renders an always-present, never hidden
  `<p id="{prefix}-{param}-cue" aria-live="polite">` - a live region not rendered when its text
  arrives is announced unreliably - which the range input names first in `aria-describedby`
  while it holds text, before `DescribedBy`. Its text comes from the slider's own
  `Labs/SliderCue`: `Stop(values, message)` records the stop (a drag pressing the same boundary
  sets no new text, so it is announced once per stop), `Text(values, message)` returns the
  message while the lab's values and message still equal the stop, else null, and
  `TypedApplied()` clears it; so the cue stays until that slider or a coupled parameter changes,
  however the change came, with no timeout and no clearing call from the island.
- **Secondary text** (spec Q-069). `LabSlider.SecondaryText`, an optional
  `Func<double, string>?`, null by default: when set, a `<span id="{prefix}-{param}-secondary"
  data-slider-secondary>` (mono, caption size, `text-muted`) follows the field with
  `SecondaryText(Value)`, re-rendered with every drag frame, and the field's `aria-describedby`
  gains its id after the allowed range and any message. `ControlSpec` is unchanged; a lab passes a
  cached delegate (DEC-452), as LAB15's v₀ and θ do for their approximate volatility.
- **The range inputs** (F05, F06; DEC-38). The sliders and the playback scrubber are
  `.quant-range` (`Styles/app.css`, `@layer components`): `appearance: none`, at least 24 px
  tall, an 8 px track with a 1px `--quant-control-boundary` edge, a 16 px `empirical` thumb with
  a `control-boundary` border, a `theory` focus ring, opacity 0.6 when disabled, and the
  browser's own control under `forced-colors`. The filled part is a track gradient to
  `--quant-range-fill`, which Blazor renders inline as (value - min) / (max - min) in % (0 when
  min == max) - never the stage module, because the scrubber also moves during playback with no
  input event; Firefox fills `::-moz-range-progress`. The stop sits at the value's share of the
  track, up to half a thumb off the thumb's centre near the ends (accepted). In the playback bar
  the progress `<output>` has a minimum inline size of its widest label for the current n
  (`Progress(n, n)` in `ch`), so the scrubber keeps its width while k grows, and below 768 px
  it takes its own row under the scrubber.
- **Typed values that do not parse** (F09, DEC-182). Both `ApplyTypedValue` paths
  (`LabSession`, `Lab01Session`) refuse such text keeping the last valid value: a real-valued
  parameter whose text parses with every comma read as a point gets
  `LabText.CommaDecimalMessage` ("Use a point for decimals, like 1.5."), other text for a real
  parameter `LabText.NumberMessage(symbol, min, max)`, any for a whole-number parameter the
  existing `WholeNumberMessage`. The symbol is the session's `Symbol(parameter)` (abstract on
  `LabSession`, implemented by `Lab02Session`..`Lab07Session`), as its `MessageFor` writes it.
- **Try this feedback** (F02, DEC-181). After a Try this applies, each island's
  `ApplyTryThis` (`Lab01Lab`..`Lab07Lab`), in the browser, calls
  `LabStageInterop.RevealStage(stageId)` and `ReadoutAnnouncer.Note(LabText.SetUp(title))`.
  Focus stays on the button; the note ("Set up: <title>.") goes out before any pending report
  under the announcer's interval, and the readouts' usual announcement follows once.
  `ReadoutAnnouncer.Note` is one-shot: a provisional report drops the pending report but never
  the note.
- **Focus after the last notice** (F10, amended by spec Q-054). Dismiss moves focus to
  `LabNotice.FocusAfterDismiss`: the next dismissible notice's Dismiss, else the nearest one
  before it; with none left, `LabStageInterop.FocusHeading()` after the render, so focus lands
  on the lab's h1 even while a failure notice stays.
- **Failure notices** (spec Q-054; ENG-04, DEC-268, DEC-428..430). Every lab page shows its
  notices as one `LabNotice.Shown(link, startFailed, stageStopped, partial, noResult)` call: the
  link notices, then `StartFailure`, then one failure notice without Dismiss - `StageStopped`
  ("The interactive view stopped working. Reload the page to try again.", after the frame's
  catch set the page's `_stageStopped`, kept while the island lives), else `Partial`
  (`IsPartial`), else `NoResult` (`LabSession.IsFailedWithoutResult`: failed with no complete
  result; `Lab01Session` never has it). The texts use DEC-268's fallback reason
  (`LabText.FailureFallbackReason`) until a lab classifies its failures. The `LabNotices`
  wrapper is always rendered as the one live region (`role="status"`, `aria-atomic="false"`,
  `mt-0` and zero height when empty); a notice has no role of its own, so an added notice is
  read once.
- `LabSegmented.DescribedById` renders `aria-describedby` on the radio group; LAB04's Method
  group names its helper line `lab04-method-helper` (F18).

### Display scale and unit

Since spec Q-044 (DEC-396) a `ControlSpec` can show a stored value in other units:
`ControlSpec(Step, PageStep, Decimals, Ladder, DisplayScale = 1, DisplayUnit = null)`, so a
fraction stored as 0.006 shows "0.6 %" at scale 100 with unit "%". `Step`, `PageStep` and
`Decimals` stay in stored units and `LabControls`' grid maths ignores the scale; the link and the
engine carry the stored value.
- **Scaling.** `ToDisplay` and `FromDisplay` multiply and divide in `decimal` (`new
  decimal(double)` rounds to 15 significant digits, so no float noise), with double maths for a
  non-finite argument or one outside [1e-20, 1e20] in magnitude, and the identity at scale 1;
  no rounding to `Decimals`. `DisplayText` is `NumberFormat.Plain` of the display value, then
  U+00A0 and the unit.
- **The slider.** `LabSlider` shows the field as a bare display number, `aria-valuetext`,
  the range labels and the hidden allowed range through its `Spec`; the native range input's
  `min`, `max`, `step`, value and `aria-valuemin`/`max` stay in stored units, as a ladder's rung
  index does. `LabControlTable.RangeLabels` uses `DisplayText` too. The field's value is bound
  on `change`, so Blazor knows the typed text: every applied commit (Enter, leaving the field)
  rewrites the field to the canonical text of the value - grouped, in display units - also when
  the value did not change ("4096" becomes "4 096", "25.0" in a percent field "25").
- **Typed text.** `ControlSpec.TryParseDisplay` strips one trailing unit (`StripDisplayUnit`,
  spaces around it allowed), parses with `NumberFormat.TryParse` and stores `FromDisplay`,
  unsnapped; other unit text fails. `ControlSpec.NumberMessage` and `RangeMessage` are `LabText`'s
  over the display bounds and unit (`LabText.RangeMessage`, `NumberMessage` and `AllowedRange`
  take an optional `unit`).
- **The session.** `LabSession.ControlSpecOf(parameter)` (virtual, null by default) is the spec
  `ApplyTypedValue` reads through: it parses with `TryParseDisplay`, retries commas on the
  stripped text and refuses with the spec's `NumberMessage`. A lab with a scaled control returns
  `LabNNControls.Spec(id)` for every non-choice parameter, and its `MessageFor` returns the base's
  `OutOfRangeMessage` (whole-number for an integer, else the display-unit range message).
- **Limits.** `ControlSpec`'s init accessors reject a scale that is not finite or outside
  [1e-6, 1e6] and an empty unit, so `with` cannot bypass them; the `LabControlTable` constructor
  rejects a scale with a ladder, and a scale or unit on an integer, a choice or a constraint end,
  so `WholeNumberMessage`, `GapMessage`, the Uniform stop and rung display stay in stored units.
- **Display ladder** (spec Q-040, DEC-376). An optional `ControlSpec.DisplayLadder`, opt-in, shows
  each rung of a ladder control as the value at the same index (LAB12's grid exponent n shows N =
  2^n): the field, range labels and `aria-valuetext` show that value; typed text is read as a shown
  value and must be one of its rungs, anything else does not parse; the link stores the rung. It
  needs a ladder of the same length (the init accessor throws otherwise) and takes no display scale.

### Tabs and the measure badge

**Tabs and the measure badge** (spec Q-042; DEC-296, DEC-313..315 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). Built for the finance
labs; LAB10 (spec Q-035) is the first page to render them.
- **`Labs/LabTabs`** renders only a `role="tablist"` (`aria-label`, `data-enhance-nav="false"`,
  grid area `tabs`): per `LabTab(Value, Label)` an `<a role="tab">` with id
  `{IdPrefix}-tab-{Value}`, `aria-controls` the panel, roving `tabindex` from
  `LabTabsModel.TabIndex` and `data-lab-param` the lab's tab parameter. Its `href` is the
  island's `Href(value)`: an absolute path (the page base is `/`, so a bare `?tab=` would open
  the home page) with `LabLink.Format(lab, values.With(tab), seed, 0)`, progress 0 because each
  tab has its own progress bound. Without script and before the island is live a tab is a plain
  enabled link and the server renders the linked state - a tab is never disabled (DEC-314).
  Live, a click is `@onclick:preventDefault` and reports the value through `Action<string>?
  OnSelect` (`IHandleEvent`, as `LabSegmented`), because a navigation would `Reopen` and reset
  playback; `data-enhance-nav="false"` keeps enhanced navigation from fetching the page first.
  A modified click selects in place; the href still serves the context menu and a middle click.
- **The tabpanel** is one real element, the stage's root `<figure>`: the island gives it the
  panel id, `role="tabpanel"` and `aria-labelledby` the active tab's id. The `>= 1200 px` grid
  has a `"tabs tabs ."` row after `"paper paper paper"` (nine rows, `1fr` last), zero height on a
  lab without tabs; below 1200 px the DOM order (after `LabPaper`) places the strip.
- **Keys** go through `SliderKey` (see *Key routing*); the island answers the tab parameter with
  `LabTabsModel.Key(active, count, key)`: ArrowLeft/ArrowRight by `LabControls.NextChoice` with
  wrap, Home and End to the ends, a `Repeat+` press handled without a move, anything else
  (ArrowUp/ArrowDown included) unhandled; then `LabTabs.FocusActive()` focuses the new tab after
  the next render, as `LabSegmented.FocusChecked`.
- **`Labs/LabMeasureBadge`** (FIN-03): `LabMeasure` P or Q as a pill (`role="img"`) with the
  letter in `measure-p` / `measure-q`, a 1px outline in the same colour, `aria-label` and
  `title` `LabText.MeasureP` "Measure P (real world)" / `LabText.MeasureQ` "Measure Q
  (risk-neutral)"; beside chart headings and readout labels, where a visible readout relies on
  it. The stage draws the same pill with `drawMeasurePill(context, x, y, letter, colour, tokens)`
  (`lab-stage/core.js`, top-left corner, returns the width; `tokens.measureP` / `measureQ`), and
  the SVG stand-in with `Labs/LabMeasurePillSvg` (aria-hidden); the kind decides where.
- **Text alternatives** (DEC-315): a measure-dependent chart's accessible name, summary sentence
  and readout-table caption begin `LabMeasureBadge.Lead(measure)` - `LabText.UnderQ` "Under Q
  (risk-neutral): " or `LabText.UnderP` "Under P (real world): "; a value of the other measure
  names it in its label; an announcement states the lead only when the measure changes.

## The stage module, `js/lab-stage.js`

**The stage module, `js/lab-stage.js`** (Quant.Web's `wwwroot/js/`), loaded once with
`JSHost.ImportAsync("lab-stage", "../js/lab-stage.js")` and served under `'self'` through the
import map's fingerprinted URL. It is a module graph (spec Q-041):
- **the entry** `js/lab-stage.js` statically imports `lab-stage/core.js` and every
  `lab-stage/kinds/<kind>.js`, calls `registerKind` once per kind and re-exports core's nine
  exports (see *The bridge*). No dynamic `import()`: `draw` is synchronous.
- **core** `lab-stage/core.js` holds everything shared - the stage registry, the loop, the
  observer and key listeners, tokens, the tweens' shared part, painting, y titles, the tag,
  glow, ticks, the generic `Layout` packing, the shared numbers and all nineteen `Kind*`
  constants (0..18) - and the **kind registry**. Every per-kind dispatch (`draw`'s check that the kind
  is registered, `sameShape`, `between`, `measure`, `mainYTitles`, `drawFrame`) asks it; an
  unregistered kind in `draw` still throws "the layout does not follow the layout table".
  The compact Monte Carlo square in `measure` is the one kind branch left in core.
- **a kind module** `lab-stage/kinds/<kind>.js` (`distributions` for LAB01's kinds 0 and 1,
  `paths`, `means`, `intervals`, `tests`, `walks`, `monte-carlo`, `brownian`, `capm`,
  `option-value`, `monte-carlo-pricing`, `hedge`, `local-volatility`, `fourier`, `joint`,
  `regression`, `smile`, `heston-paths`) has
  `export default { kinds, sameShape, between?, measure?, yTitles?, draw, pointer?, drag? }`: `kinds` lists
  core's `Kind*` constants, `sameShape` and `draw` are required; without `between` core's
  `betweenPlots` serves it, without `measure` core's generic measure, which alone reads
  `yTitles` (absent: no y titles).
- **the `pointer` hook** (optional, spec Q-038; only `local-volatility` has one):
  `pointer(stage, x, y)` hit-tests the box of the last paint and returns an overlay (a tooltip
  the kind draws) or null. Core adds canvas `pointermove` and `pointerleave` listeners in
  `start` for a stage started without `Compact` and removes them in `stop`; the overlay is
  drawn over a settled frame (never a tween frame) and repainted from `stage.shown`, with no
  .NET call; `pointerleave` removes it, and Escape too (see *Key routing*), after which the
  same overlay stays away until the pointer leaves it.
- **the `drag` hook** (optional, spec Q-066; only `regression` has one): see *The drag hook*.
- **`drawPlotTag(context, plot, text, opacity)`** (core's export, spec Q-069): paints a tag pill
  at a plot's top right. Core's `drawTag` draws the stage tag through it, with the output it had
  before the extraction; a kind that tags one of its own plots calls it (`smile`'s held panels,
  see *The smile kind's table*).
- **placement**: a helper or constant used by two or more kinds, or by core, lives in core;
  one used by a single kind lives in its kind file. Core imports no kind; a kind imports only
  `../core.js`, never another kind.
- **imports are relative** (`./`, `../`), never absolute or fingerprinted: Quant.Bff's
  `<ImportMap>` maps every `.js` under `wwwroot`, nested folders included, so each module
  resolves to one fingerprinted URL and one instance.
- **a new chart kind** is one kinds file, two lines in the entry (import, `registerKind`) and
  one `Kind*` constant in core.

### The drag hook

A kind module's `drag: { hit(stage, x, y), move(stage, handle, x0, y0, x, y) }` (spec Q-066, core.js
*Drag*) makes canvas marks draggable. `draw` adds the listeners lazily, on the first frame whose kind
has the hook, only for a stage not started `Compact` (`stage.dragListeners` null until then), and
`stop` removes them; every event asks `stage.shown`'s kind, as `pointerAt` does. `hit` takes CSS px
from `getBoundingClientRect` and returns a handle id or null; a pointerdown on nothing does nothing.
On a handle core records the pointerdown position, frame and metrics, takes pointer capture and sets
`grabbing`; `move` returns the handle's values at pointerdown plus the pointer delta in data units, so
a click without a move changes nothing. Pointermoves are coalesced to the latest and sent as one
`StageDrag(stageId, handle, a, b, false)` per animation frame; `pointerup`, `pointercancel` and
`lostpointercapture` send what is pending, then `final = true`, which applies no value. A hover-capable
pointer's pointermove without a drag sets `grab` over a handle. **Touch**: the canvas keeps the default
`touch-action`; a `touchstart` listener (`{ passive: false }`) calls `preventDefault` only when `hit`
finds a handle, so a touch on a handle drags and anywhere else scrolls; no drag-mode toggle. The
handles are not focusable: every drag target has its sliders (WCAG 2.5.7). The .NET side is
*The bridge*'s `StageDrag`.

**`data-plot-box`** (measurement only): a dragging kind writes its plot boxes to the canvas's
`data-plot-box` as JSON, in CSS px from the canvas's top-left corner, when they change - for the
regression kind `{ "scatter": { x, y, w, h, xMin, xMax, yMin, yMax }, "map": { ... } or null }`; a data
point (u, v) sits at (x + w (u - xMin) / (xMax - xMin), y + h (yMax - v) / (yMax - yMin)).
`test/Quant/perf/measure.mjs`'s `canvasDrag` scenario kind presses at such a point (`press: { box,
at, path }`), moves along a path (`vertical`, or `eight` in 2D) and, with `countDrags`, records
`StageDrag` calls per frame.

### Drawing, design tokens and stage flags

It draws on a **Canvas 2D** stage from the geometry .NET packs
(a layout table shared with the lab's chart model and commented in both, see *The layout
table* below), with the morph, cross-fade and grow transitions, and owns a stage registry
with **one** `requestAnimationFrame` loop over every started stage, **one** `MutationObserver` on `<html>`
(`data-theme`, `data-motion`) and **one** document `keydown` listener. What it draws with is
the **design tokens** of `Styles/app.css` (see *Quant design tokens*; spec Q-008): the colour
roles (`--quant-empirical`, `--quant-theory`, `--quant-highlight`, `--quant-text`,
`--quant-text-muted`, `--quant-border`), the bars' edge (`--quant-empirical-edge`), the
heatmap ramp `--quant-heat-1` .. `--quant-heat-9` (spec Q-038, DEC-352; the local volatility
kind interpolates linearly between the stops), the
fonts (`--quant-font-sans`, `--quant-font-mono`; `ctx.font` is built from them) and the axis
titles' size (`--quant-text-label`), the glow (`--quant-glow-line-*`, `--quant-glow-marker-*`,
`--quant-glow-bar-edge`), the strokes (`--quant-stroke-line`, `-theory`, `-axis`,
`-bar-edge`), LAB02's band fill (`--quant-band-fill-alpha`, 0.12 light / 0.14 dark), the
alpha of LAB02's other sequences (`--quant-others-alpha`, 1 light / 0.5 dark, spec Q-025,
DEC-184; 0.45 when absent), the grid (`--quant-grid-style` `none` | `dots` | `lines`, `--quant-grid-step`
and its alphas) and the morph and cross-fade durations. They are read with
`getComputedStyle(document.documentElement)`, trimmed and `parseFloat`ed, at load and again
when the observer sees the theme or the motion change and on `document.fonts`
`loadingdone` - canvas text does not re-render when a swapped face arrives; an absent token
falls back to the value the stage drew before Q-008 tokenised it. Glow is `ctx.shadowBlur`
scaled by `devicePixelRatio`, set once per path (the theory line, the current marker, the
bars' top edges), never per bar and never `ctx.filter`; glow and the grid style are the
canvas's only, and the SVG has no glow. **The SVG's grid** (spec Q-056, DEC-432) is the canvas's:
no `stroke-border` tick hairlines anywhere, Compact included; a plot whose kind calls `drawGrid`
outside compact (all but LAB11, LAB05's families plot and every card; `distributions.js` skips it
in compact) gets `Labs/ChartDotGrid.razor` as the first child of its `relative` wrapper, under a
`relative` plot `<svg>` - an HTML overlay whose `.quant-dot-grid` CSS background (`app.css`) paints
the 1.5 px dots every `--quant-grid-step` from the plot's bottom-left at `--quant-grid-alpha`, its
box widened 0.75 px (`ChartDotGrid.Style`) so dots centre one step inside the axes, since a
`<pattern>` in the scaled viewBox cannot hold CSS px. Where the kind passes rects to `drawGrid`,
the plot's first data fill is `<path data-grid-fade>` from `ChartDotGrid.FadePath` over the bars
taller than 0, `ChartDotGrid.FadeClass` (`fill-surface` at 1 - under-data/grid alpha), so a dot
under a bar ends at the under-data alpha. The SVG draws dots whatever `--quant-grid-style` says.
A theme switch or a
font load redraws
the last geometry without asking .NET to recompute (DS-02); a motion change also marks every
stage as wanting frames, so the C# side decides from the new environment. A stage is started
with flags (`Keyboard`, `Compact`, `WhenVisible`); a lab page passes `Keyboard` only,
the hero `WhenVisible`, a card `Compact | WhenVisible`. A `WhenVisible` stage gets an
`IntersectionObserver` of its own (thresholds 0 and 0.5) on its **stage box**
(`[data-lab-stage]`), not on the canvas - the canvas is `display: none` until the first
draw, and an element that is not rendered never intersects, so it would never get that
draw (spec Q-007). Such a stage gets frames only while the box intersects the viewport, and
is half visible from 50 %. The module also follows `matchMedia("(hover: hover)")` for the
hover capability.

**A running tween is retargeted, not dropped** (spec Q-045, A3b). In core.js `draw`, a frame that
asks for no transition while a tween runs, with motion not reduced, keeps the tween's kind,
`from`, `start` and `duration` and becomes its `to`: always for a cross-fade, for a morph while
`sameShape(tween.from, frame, true)`, for a grow while `sameShape(tween.from, frame, false)`;
otherwise, or under reduced motion, the tween is dropped and the frame drawn at once. A requested
transition still starts fresh from `stage.shown`. So a morph started while playing (a re-fitted
top, LAB10's prefix axes) survives the `Transition.None` draws that follow. No JS runner: checked
by hand.

### A paint reads no layout

**A paint reads no layout** (spec Q-012): each stage's `ResizeObserver` on
its canvas always stores `contentRect.width` as the stage's `observedWidth`, and `measure`
paints with it, falling back to `getBoundingClientRect().width` only before the first
observation - the first live paint, which runs synchronously in `draw` while the canvas is
still `display: none`. While live, a reported width that differs from the painted one marks
the stage dirty and schedules a frame, so a resize may paint one frame at the old width. The
observed width equals the bounding width only because the canvas has no padding or border.
The card previews share `measure`.

### The hand-off height

**The canvas takes the prerender's height** (spec Q-047), so the stage does not shift when it
goes live; the SVG is the reference and the canvas mirrors it:
- **y-label columns**: `labelColumnPx(texts)` (core) is the longest label's characters times
  `CharRem` (0.45, mirroring `Lab01ChartModel.CharRem`) times the root px - the column the SVG
  reserves - never a measured width and no `tabular-nums`. Every y-label column of every kind
  goes through it: `measure()`, `measureSmallPair` and every kind's own measure. The JetBrains
  Mono subset draws every label glyph at 0.6 em, under 0.45 rem at the 0.75 rem tick size;
  U+202F is not in the subset and falls back to a narrower glyph, so a label stays within its
  column in both views.
- **one `PadTop` per SVG frame**: each SVG chart frame with `pt-2` is one `PadTop` above that
  frame on the canvas - so a paired main chart places its second plot at `PadTop + plotHeight +
  under + ChartGapRem x rem + PadTop`, and a frame of several stacked plots (LAB10's hedge price
  row) gets one.
- **caption rows**: a caption row above a plot is the SVG's `h-5` (or `min-h-5`) row and its
  `mb-1` - at least `CaptionRowRem` (1.25 rem) high, the caption centred in it, then
  `CaptionGapRem` (0.25 rem) above what follows; a small chart's heading keeps its `mb-1`,
  `HeadingMarginRem` (0.25 rem), above the caption row (constants in `core.js`). A wrapping
  caption is as tall as its lines when they exceed the row.
- **which captions size a row** (spec Q-050, B1; DEC-426): a caption row is as tall as the most
  lines any caption reachable for the current parameters wraps to (a time-dependent text at its
  final value), at the SVG's wrap width: `max(CaptionRowRem x rem, lines x captionLine)`, then
  `CaptionGapRem x rem`. Without progress (LAB10 Price, LAB11, LAB12) that is the caption shown.
  Playback never resizes a row; a parameter change may, in that frame. During a cross-fade each
  frame draws its caption with `drawCaptionInRow`, clipped to the target's row. Each kind's table
  and lab file names the captions its rows reserve.
- **the small pair's options** (spec Q-050, A2-A4, B6): `measureSmallPair` keeps its positional
  arguments and takes one trailing options object. `xTitle: [left, right]` (default both true):
  a plot without an x title reserves no title line under it (LAB09's decomposition).
  `ownTitleColumns` (default off; on for LAB08 and LAB09): stacked, each plot steps its own y
  title lines and has its own gutter (`titleLine x lines + bothLabels + 2 x columnGap`), `x`, `w`
  and `h`; side by side, each title steps at a plot width computed from `bothLabels`, each gutter
  keeping its own labels. LAB04 (`ChartYTitle.Widest`) and LAB12 keep the shared rule. A caption
  argument may be a function of `(plotWidth, columnWidth)` - `columnWidth` the column side by
  side, the chart stacked - so a row wraps at its own frame's width (LAB12's error row).
- ui-check's `handoff-height` (finding `Q047`) compares the chart box, legend excluded - script
  off the SVG wrapper under `[data-lab-stage]`, script on the canvas after the first paint -
  within `HANDOFF_EPS` (1 px) on LAB01-LAB12 at 320, 360, 768 and 1280 px, at every state of
  `handoffStatesFor(lab)` (spec Q-050, G1, C1): the default, each `states` entry and each
  `handoffStates` entry (LAB08 `incr=on`, LAB09 `raw=on`), never the scrubber state; the case id
  carries the state and the heights are keyed by lab and state.
- `MEASURED_TITLES` (spec Q-050, G2) lists `{ id, states }`: LAB06 at its default, LAB07 also at
  `est=mean`, LAB08 also at `incr=on`, LAB09 also at `raw=on`. Each state gets a measuring visit
  of its own, script off at 360 px, that prints the `# ytitle-measured` lines whatever `dockOnly`
  says; those labs' `ChartTitleWidths` entries are pinned to them (*Chart y titles*).

### Page utilities

**Page utilities** (spec Q-025): on a lab page `start` finds
the stage grid's `.quant-lab-dock` and **one `ResizeObserver` per page** writes the dock's
border-box block size in px to `--quant-dock-height` on `<html>`; the grid's last `stop`
disconnects it and removes the property; previews and cards have no dock (F01, see *The LAB01
page*). `revealStage(stageId)` does nothing when the stage box is fully in view - its top at
least 12 px below the viewport top and its bottom above the dock - and otherwise scrolls its top
to 12 px below the viewport top, clamped to the scroll range: instantly under reduced motion or
a zero UI duration, else a `requestAnimationFrame` tween over `--quant-duration-ui` with an
ease-out cubic that a wheel, touchstart or keydown cancels; it never touches focus (F02).
`focusHeading()` focuses the page's `h1.quant-lab-title`, adding `tabindex="-1"` when it has
none (F10). A document `keydown` listener of its own, not gated on the stage keys, hides a
readout explanation on Escape: on a focused `[data-tip]` trigger it sets `data-tip-dismissed`
and `preventDefault`s; otherwise, only when no popover is open, it dismisses the last hovered
trigger without `preventDefault`, so the sheet's and the popovers' Escape still work;
`focusout` and a capture-phase `pointerleave` clear the attribute (F03).

### Canvas text

**Canvas text**: the
module-private `wrapCaption(context, text, maxWidth)` breaks only at U+0020, never inside a
grouped number, and gives a word wider than the width its own line; `drawPlotText(context,
metrics, rect, lines, alpha)` wraps each line to the rect's width and draws it centred in any
rect on a solid `surface` backing sized to the wrapped text, which may run over axes and ticks
without changing the canvas height (LAB02's Error message, DEC-191); `drawEndLabels` backs each
end label with a `surface` rectangle at 0.85 of the frame's alpha (its width + 4 px, one
caption line), as the tests kind's counters are, so a line under it does not strike it through
(F20; the SVG end labels take `bg-surface/85`); and a number substituted into a LAB01-LAB07
sans caption is grouped by `plainProse` with U+00A0, tick labels keeping `plain()` (F11,
DEC-183).

## The layout table

**The layout table** (`Labs/StageLayout`, version 18 since spec Q-070; 17 since spec Q-069; 16 since spec Q-066; 15 since spec Q-064; 14 since spec Q-040; 13 since spec Q-038; 12 since spec Q-036; 11 since spec Q-035; 10 since spec Q-031; 9 since spec Q-029; 8 since spec Q-024; 7 since spec Q-022).
Its JavaScript mirrors live where they are read (spec Q-041): `Layout`, `Lab01Layout`,
`PathsLayout`, `MeansLayout` and `TestsLayout` in `lab-stage/core.js` (core or more than one
kind reads them); `IntervalsLayout`, `WalksLayout`, `MonteCarloLayout`, `BrownianLayout`, `CapmLayout`,
`OptionValueLayout`, `MonteCarloPricingLayout`, `HedgeLayout`, the local volatility, Fourier, joint, regression, smile and Heston paths kinds' layouts and every kind's flag constants in that kind's file.
Every `draw` passes a geometry array and a 24-entry layout array; `StageLayout` holds the
header every chart kind shares - `[0] Version` (18), `[1] Kind` (0 continuous, 1 discrete,
2 paths, 3 means, 4 intervals, 5 tests, 6 walks, 7 Monte Carlo, 8 Brownian, 9 CAPM, 10 option value,
11 Monte Carlo pricing, 12 hedge, 13 local volatility, 14 Fourier, 15 joint, 16 regression, 17 smile, 18 Heston paths), `[6] Progress`,
`[10] TagKind`, `[11] Prefix` - so the version check and `drawTag` read them without knowing
the kind; every other entry is the kind's own, and each chart model writes the shared header
at `StageLayout`'s indices. LAB01's kinds (`Lab01ChartModel`) keep the meaning of `[2]..[5]`
and `[7]..[9]` they had in version 2 and leave `[12]..[23]` at 0; every kind's further
entries start at `ExtensionStart` (12); the paths kind's table is `Lab02ChartModel`'s (see
*The LAB02 page*), the means kind's `Lab03ChartModel`'s (see *The LAB03 page*) and the
intervals kind's `Lab04ChartModel`'s: `[2]` IntervalCount (0..100), `[3]` SeriesCount (=
Prefix), `[4]` BandCount (= R), `[5]` R, `[7]` IntervalsOffset, `[8]` CoverageOffset, `[9]`
BandOffset, `[12]` UnbiasedOffset, `[13]` BiasedOffset, `[14]`/`[15]` the coverage and bias plot
heights, `[16]` HasCaption, `[17]` n, `[18]` TickCount, `[19]` TickOffset, `[20]` Method; its
geometry header is **17 long** - the stack's ranges and μ, the coverage plot's ranges and the
theoretical coverage, the bias plot's ranges, σ² and (n - 1)σ²/n, and `[16]` 1 - α (in the
Float64 geometry, since the layout is an Int32Array) - followed by the intervals (Lower, Upper,
Covered, Replicate), the coverage, unbiased and biased series, the band and the stack's ticks,
each read through its offset; a compact model packs P = 0, B = 0 and both small-plot heights 0.

### The tests kind's table

The tests kind's table (LAB05, `StageLayout.KindTests`) is commented in `StageLayout` itself:
`[2]` BarCount (40), `[3]` TileCount T (0..100), `[4]` CompleteBlocks k, `[5]` R, `[7]`
BarsOffset, `[8]` CurvesOffset (H₀ then the true density, C points each), `[9]` PowerOffset,
`[12]` TilesOffset, `[13]`/`[14]` the power and families plot heights, `[15]` HasCaption, `[16]`
Below, `[17]` Above, `[18]` TickCount, `[19]` TickOffset, `[20]` C (401), `[21]` Q (401), `[22]` m,
`[23]` Flags (bit 0 NullTrue, bit 1 LatestRejected, bit 2 NoData); its geometry header is **19
long** (`TestsGeometryHeaderLength`) - the histogram's ranges, c, Δ and the latest Z, the power
plot's ranges, μ₀, μ, the power and the rejection rate, then α, the family rate, its expectation
and p - followed by the bars (x0, x1, density), both curves, the power points, the tiles (oldest
first) and the ticks. The module derives the latest triangle, the trailing tile and the family
caption from Prefix, k, R and m, each only when NoData is clear; `NotComputed` sets NoData. Its
tween (`sameShape`'s kind-5 branch, `betweenTests`) lerps the header, bars, curves and power
points block by block at each frame's own offsets and takes the tiles, ticks, counters, flags
and captions from the target.

### The walks kind's table

The walks kind's table (LAB06, `StageLayout.KindWalks`, spec
Q-022) is commented in `StageLayout` too: `[2]` DrawnPathCount D = min(M, 200), `[3]`
PointsPerPath P, `[4]` HighlightIndex (0, path 1), `[5]` M, `[7]` K, `[8]` GridCount G, `[9]`
GridOffset, `[12]` YOffset (positions, path-major, D x P), `[13]` BandOffset, `[14]` BarCount B,
`[15]` BarsOffset, `[16]` MassOffset, `[17]` TimeOffset (20 densities), `[18]` SmallPlotHeight
(400, both small plots), `[19]` HasCaption, `[20]` Below, `[21]` Above, `[22]` Flags (bit 0 Fair,
bit 1 NoData, bit 2 TimeEmpty), `[23]` 0; its geometry header is **12 long**
(`WalksGeometryHeaderLength`) - the three charts' ranges (the position chart's x range is the
paths chart's y range), the mean slope 2p - 1 and the mean at the prefix - followed by the grid,
the paths' positions, the band half widths, the bars (S, mass), the pmf values and the 20 time
densities; no ticks are packed. Its tween (`sameShape`'s kind-6 branch, `betweenWalks`) morphs
on the same K, G and D and grows on the same K and G, lerping the header, the positions of the
paths both frames hold and the band, and takes the bars, masses, time bars, counters and flags
from the target.

### The Monte Carlo kind's table

The Monte Carlo kind's table (LAB07, `StageLayout.KindMonteCarlo`, spec
Q-024) is commented in `StageLayout` too: `[2]` DotCount D = min(Prefix, 20 000), `[3]`
RasterSize G (100 past the dot limit, under either estimator; else 0), `[4]` TraceCount P (at
most 1 600), `[5]` R, `[7]` DotsOffset, `[8]` RasterOffset, `[9]` TraceOffset, `[12]`
BarsOffset, `[13]`/`[14]` the convergence and spread plot heights (400), `[15]` HasCaption,
`[16]` Below, `[17]` Above, `[18]` TickCount, `[19]` TickOffset, `[20]` C (401, the spread curve's
and the band's points), `[21]` CurveOffset, `[22]` BandOffset, `[23]` Flags (bit 0 HasMainMarker,
bit 1 HasSpread - R >= 2 and Prefix >= 1, gating the bars and Below/Above only -, bit 2 NoData,
bit 3 MeanValue); its geometry header is **14 long** (`MonteCarloGeometryHeaderLength`) - π, the
main run's π̂, the convergence y range (π ± 1) and x end (the held or current max(N, 10)), the
spread's x range and y maximum, the selected variance per point v, `SpreadScale`, the raster's
largest cell total, the band's z (1.96), `RasterAlpha` (1 under hit or miss, 0 under mean
value) and N - followed by the dots (x, y, hit; y is U₂, or √(1 − U₁²) under mean value), the
raster cells (hits, misses; row-major from the top-left), the trace (k, running estimate), the
40 bars (x0, x1, density), the spread curve, the band (k, half width) on its own log grid, and
the spread's ticks. Its tween (`sameShape`'s kind-7 branch, `betweenMonteCarlo`) tweens only
between frames of the same D, G and P - an estimator switch keeps all three, since the raster is packed under both
estimators - and lerps the header (so `RasterAlpha` fades the raster in or out), the dots' y,
the trace's y, the bars, the curve and the band, taking the cells, ticks, counters, flags and
captions from the target.

### The small plots

The two small plots under the main one are measured by
`measureSmallPair`, shared by kinds 4, 5, 6 and 7, which takes the left and the right caption
heights separately (spec Q-025, F22; side by side both rows take the larger, stacked each keeps
its own): kind 4 has no caption row and passes 0.25rem for each, the heading's `mb-1`
(`SmallHeadingMarginRem`), the SVG small chart's `pt-2` above its heading being the frame's
`PadTop` (spec Q-047, H3), so the plot sits where the prerender's does and the heading ends
0.25rem above it;
kind 5 one caption line for the power plot and, for the families plot, the caption line times
the largest wrap of the reachable notes (see *The LAB05 page*); kind 6 one caption line each;
kind 7 its `smallCaptionRow` for both (kind 7's wraps, see *The LAB07 page*; one line reserved
at every width, as the SVG); kind 8 its
increments and moments pair (see *The LAB08 page*); kind 14 its error and integrand pair. Its optional
last argument `minPlotPx` (default 0, spec Q-040) is a plot's least height: a shorter plot is
stretched to it; kind 14 passes 8rem, so the integrand's y title stays on its plot at 320 px.
Side by side (spec Q-047, H4c) each column is its SVG frame's content box, every frame with its
own `pr-3`: (chart + `PadRight` - `ChartGapRem` x rem) / 2 - `PadRight`; each plot takes its
height from its own width and the row is as tall as the taller frame. Caption rows follow
*The hand-off height*.

### The Brownian kind's table

The Brownian kind's table (LAB08, `StageLayout.KindBrownian`, spec Q-029) is commented in
`StageLayout`: `[2]` DrawnPathCount D = min(M, 200), `[3]` PointsPerPath P, `[4]` HighlightIndex
(0), `[5]` M, `[7]` K, `[8]` GridCount G, `[9]` GridOffset (the grid as integer steps), `[12]`
SumsOffset (the unscaled sums B, path-major), `[13]` BandOffset, `[14]` PriceBarsOffset (always 40
bars of x0, x1, density; a bar wholly outside the held axis packed with density 0), `[15]`
PriceCurveOffset (241 densities), `[16]` IncrementBarsOffset and `[17]` MomentsOffset (0 when `incr`
is off; an undefined moment is NaN, a gap), `[18]` SmallPlotHeight, `[19]`-`[22]` the price and
increment Below/Above, `[23]` Flags (NoData, StepZero, Gbm, GbmUndefined, Increments, ZeroInRange,
HasCaption); its geometry header is **14 long** (`BrownianGeometryHeaderLength`) - the axis
horizon (held), the paths' y range, S0, nu, sigma_abs, sigma_g and mu (0 when the GBM volatility is
undefined), the model T, the price and increment y maxima, and the distribution's own x range
(`[12]`/`[13]`, DEC-229). **The module transforms**: it computes `t`, `W = sqrt(T/K) B`, the price
and the GBM twin from the header (DEC-217), so a model drag repacks no path point; the SVG
prerender runs the same transform in C#. Its tween (`sameShape`'s kind-8 branch, `betweenBrownian`)
morphs on the same K, G and D and grows on the same K and G, lerping the header (so a T or sigma
morph rescales the same sums), B where both frames hold it, the band, the bars and the curve;
flags, counters and increments are the target's.
A change to the table changes `StageLayout.Version` and the module in the same commit.

### The CAPM kind's table

The CAPM kind's table (LAB09, `StageLayout.KindCapm`, spec Q-031, module `lab-stage/kinds/capm.js`)
is commented in `StageLayout`: `[2]` PointCount P (= Prefix; 0 under NoData), `[3]` n, `[4]`
PointsOutside (beyond the held scatter axes), `[5]` Flags (NoData, Raw, OlsLine, HasCaption,
SmlEstimates), `[7]` PointsOffset (= 16; 2P: x, y), `[8]` DecompositionOffset (4: theory and
sample systematic and idiosyncratic, NaN undefined), `[9]` SmlOffset (6 x 3: true beta, estimated
beta, mean excess return - the five SML assets in `SmlBetas` order, then the studied asset), `[12]`
SmallPlotHeight (400; 0 in compact mode), `[13]` SmlOutside. Its geometry header is **16 long**
(`CapmGeometryHeaderLength`), in data units (fractions; the module draws percent): the scatter's
held ranges `[0]`..`[3]`, the true line's intercept and slope `[4]`/`[5]`, the OLS line's `[6]`/`[7]`
(slope NaN when undefined), `[8]` DecompositionYMax, the SML's held ranges `[9]`..`[12]`, `[13]` the
SML slope m_x, `[14]` SmlShift (R_f when raw, else 0) and `[15]` RiskFree (R_f). **Points are
packed transformed** - the exception to DEC-217's module transform: `Lab09ChartModel` packs each
`(x_t, y_t)`, plus R_f each when raw is on, so the module draws them as they are; it shifts only the
SML (line `E = SmlShift + beta m_x`, its points and theory ticks) and draws both scatter lines over
their own state's market range, `[XMin + SmlShift, XMax - RiskFree + SmlShift]`. Its tween
(`sameShape` and `between` in `capm.js`) morphs on the same P and grows when P differs, lerping the
header, the points both frames hold, the decomposition and the SML values; flags and counters are
the target's.

### The option value kind's table

The option value kind's table (LAB10's Price tab, `StageLayout.KindOptionValue`, spec Q-035, module
`lab-stage/kinds/option-value.js`) is commented in `StageLayout`: `[2]` CurvePointCount C (241),
`[3]` Type (0 call, 1 put), `[9]` CurveOffset (= 8; C values), `[12]` PayoffOffset (= CurveOffset +
C; C values), `[13]` Flags (NoData, Expired - T = 0, the curve equals the payoff -, NoDiffusion -
σ = 0 -, HasCaption). Its geometry header is **8 long** (`OptionValueGeometryHeaderLength`), in data
units: `[0]`/`[1]` the spot axis `0.25 K` .. `2 K`, `[2]`/`[3]` the value axis 0 .. YMax (held during a
drag), `[4]` S0, `[5]` the value at S0, `[6]` K and `[7]` `K e^{−rT}`, the parity reference drawn as
an x-axis tick. The curve and the payoff are packed as y values only, at C spots evenly spaced over
the x range. Its `draw` puts the Q pill after the heading through `drawMeasurePill` (no entry: the
measure is always Q); under the heading and `HeadingMarginRem` its caption row at the chart width
follows B1 (*The hand-off height*) for the caption shown (Expired wins over NoDiffusion), which
`captionRowOf` agrees with and `drawCaptionInRow` draws (spec Q-050, B2); a compact stage draws
the curve, payoff and marker only. Its tween
morphs on the same C, lerping the header (so a K morph moves the axes, the strike line and the
tick), the curve and the payoff; flags are the target's.

### The Monte Carlo pricing kind's table

The Monte Carlo pricing kind's table (LAB10's Monte Carlo tab, `StageLayout.KindMonteCarloPricing`,
spec Q-035, module `lab-stage/kinds/monte-carlo-pricing.js`) is commented in `StageLayout`; the paths
so far are the shared Prefix: `[2]` TracePointCount P (0 at Prefix 0 or under NoData), `[3]`
BandPointCount B (241), `[4]` Measure (0 Q, 1 P), `[5]` N, `[7]` Type (0 call, 1 put: the side the
in-the-money tint takes), `[8]` TraceOffset (= 10; 2P: k on LAB02's log grid, `RunningEstimateAt(k)`,
NaN a gap), `[9]` BandOffset (3B: k, lower, upper), `[12]` BarsOffset (40 x 3: x0, x1, density),
`[13]` DensityOffset (241 lognormal densities over the terminal axis; 0 entries when undefined),
`[14]` HistogramPlotHeight (relative to its width, 800; 0 in compact mode), `[15]`/`[16]` the paths
below and above the terminal axis (the run's current `TerminalRange`, not a held axis), `[17]` Flags
(NoData, PathsZero, NoDiffusion - no density curve -, MeasureP, HasCaption). Its geometry header is
**10 long** (`MonteCarloPricingGeometryHeaderLength`): `[0]`/`[1]` the paths axis 1 .. `max(N, 10)`
(held), `[2]`/`[3]` the estimate axis, `[4]` the Black-Scholes price (Q), `[5]` Expected (the
measure's target, the band's centre), `[6]`/`[7]` the terminal axis, `[8]` K, `[9]` DensityYMax. Its
`measure` lays the convergence plot over the full-width histogram, the two sharing one gutter and
one y-title column, at least `ErrorLabelMinChars` (6) characters wide when the histogram is drawn,
since its DensityYMax rescales over playback (`Lab10MonteCarloChartModel.DensityLabelChars`, spec
Q-050, B9). Each heading keeps `HeadingMarginRem` above its caption row, which follows B1 for only
the caption the parameters show (convergence: the measure-P caption, the DEC-54 one or both joined;
distribution: the no-diffusion one when σ√T = 0; spec Q-050, B7). Its `draw` puts the measure's
pill after each heading through `drawMeasurePill`.
NoData and PathsZero draw no trace, bars or counters - the axes, band, price line and density stay;
a compact stage draws the convergence plot only. Its tween morphs and grows on the same B, lerping
the header, band, bars and density; the trace, flags and counters are the target's.

**A tab switch** changes the kind, so `sameShape` is false and the base cross-fade paints both
frames with the **target** kind's metrics (250 ms). Each of the two kinds therefore takes its plot
rectangles from its own `metrics` entries (`plot`, `secondPlot`; a plot the metrics lack is not
drawn) and clips everything to the stage box, so the outgoing frame never draws outside the stage.

### The hedge kind's table

The hedge kind's table (LAB10's Hedging tab, `StageLayout.KindHedge` = 12, spec Q-036, module
`lab-stage/kinds/hedge.js`, imported and registered in `lab-stage.js` with `kinds: [KindHedge]`) is
commented in `StageLayout` and mirrored by `HedgeLayout`: `[2]` Steps n, `[3]` PointsPerSeries P
(path 1's grid points up to the prefix, LAB06's `GridFor(n)`), `[4]` Rebalancing (0..3), `[5]` M,
`[7]` GridOffset (= 14), `[8]` PriceOffset, `[9]` ModelValueOffset, `[12]` PortfolioOffset, `[13]`
DeltaOffset (P each; delta a step line), `[14]` DatesOffset and `[15]` DateCount (the rebalancing
dates up to the prefix, as steps), `[16]` ErrorBarsOffset (40 x 3: x0, x1, density), `[17]`
SpreadOffset (4 x 2: rebalances, sd; NaN not drawn), `[18]` SmallPlotHeight (0 in compact mode),
`[19]`/`[20]` the paths below and above the error axis, `[21]` Type, `[23]` Flags (NoData,
StepZero, Disabled, HasCaption, Costs, OwnVolatility). Its geometry header is **14 long**
(`HedgeGeometryHeaderLength`): `[0]` T, `[1]`..`[4]` the price and value y ranges, `[5]`/`[6]` the
delta range ([0, 1] call, [−1, 0] put), `[7]` K, `[8]`/`[9]` the error axis, `[10]` the density y,
`[11]` the reference constant c (the module draws `c / √n`), `[12]`/`[13]` the spread y. Its
`measure` lays three rows on one time axis (price, value, delta; heights 3:3:2), then
`measureHedgePair` - the error histogram left, the spread chart right, side by side from a 768 px
viewport, each its own SVG frame with its own gutter and caption row (spec Q-050, B7); the error
histogram's label column is at least `ErrorLabelMinChars` (6) characters (B9). The caption rows
follow B1: the price row's DEC-54 caption when flagged, the error row's "before maturity" at T
and "at maturity" captions, the spread row's step-zero, so-far-at-T and at-maturity captions
(M >= 2) or the one-path caption (M = 1), each with its reference sentence. A compact stage draws
the price and value rows only. `sameShape` is the same n (P may
differ), so a rebalancing switch and a growing prefix morph; `betweenHedge` lerps the header, the
points both frames hold (the smaller P, as `betweenBrownian`), the bars and the spread points; the
grid, dates, counters and flags are the target's. A Disabled frame draws no charts and the copy's
reason centred in the charts' area, which keeps the box of the last frame that had charts
(`stage.hedgeYEnds`); on a stage with no earlier frame with charts `measureHedgeBox` returns the
SVG's `min-h-64` box, max(16rem, the disabled text's wrapped height), and the first frame with
charts resizes it, a parameter change (spec Q-050, B8). The option value and Monte Carlo pricing
kinds draw nothing into that box (`metrics.disabledBox`) during a tab switch's cross-fade.

### The local volatility kind's table

The local volatility kind's table (LAB11, `StageLayout.KindLocalVolatility` = 13, spec Q-038,
module `lab-stage/kinds/local-volatility.js`, imported and registered in `lab-stage.js` with
`kinds: [KindLocalVolatility]`) is commented in `StageLayout` and mirrored in the module: shared
`[6]` Progress and `[11]` Prefix are the work items (2 850), `[10]` the tag; `[2]` QuoteStrikeCount
Q (51), `[3]` QuoteMaturityCount M (50), `[4]` Surface (0 local, 1 price, 2 implied, 3 recovered,
4 error), `[5]` SliceRow m, `[7]` InvalidCount (the selected surface's hatched cells), `[8]`
SubstitutedCount, `[9]` CellsOffset (= 10; M x Q values, maturity-major, NaN hatched), `[12]`
StatusOffset (M x Q codes, `Lab11CellStatus` or `LocalVolatilityStatusUndefined` 255 for an
undefined implied cell, for the tooltip), `[13]` SliceOffset (Q x 3: true local, implied,
recovered; NaN a gap), `[14]` SliceCurveOffset (241 true local volatilities over the strike
axis), `[15]`/`[16]` ScaleTickCount and ScaleTickOffset (ascending), `[17]` SlicePlotHeight (0 in
compact mode), `[23]` Flags (NoData, MeasureQ, HasCaption, BelowScale, AboveScale - the last two
set by C# for the "at most" / "at least" end ticks). Its geometry header is **10 long**
(`LocalVolatilityGeometryHeaderLength`): `[0]`/`[1]` K 25..250, `[2]`/`[3]` T 0..2, `[4]`/`[5]` the
colour scale, `[6]` T\* (snapped), `[7]`/`[8]` the slice y, `[9]` reserved. Its `measure` puts the
heading row (`drawPilledHeading` at `PadTop`), `HeadingMarginRem` and B1's caption row for the
caption shown, drawn by `drawCaptionInRow` from x 0 across the chart width (spec Q-050, B3), over
the heatmap with the colour-scale bar to its right, its labels `ColumnGapRem` right of the bar (B5)
and their column `Lab11ChartModel.ScaleLabelColumnChars` wide (B4), then the slice chart at full
width under its heading and `HeadingMarginRem`; a compact stage draws the selected heatmap only.
`sameShape`
is the same surface and counts; `between` lerps the header, the cells both frames hold as numbers
and the slice; statuses, NaN cells and flags are the target's. It is the only kind with a
`pointer` hook (the cell tooltip, see *The stage module*). The held mask stays on the C# model.
Its heat ramp - `heatRamp()` (the nine `tokens.heat` stops) and `heatColor(colors, value, min, max)`,
over a private `parseHex` and ramp cache - lives in core since spec Q-066, shared with the regression
kind's SSE map.

### The Fourier kind's table

The Fourier kind's table (LAB12, `StageLayout.KindFourier` = 14, spec Q-040, module
`lab-stage/kinds/fourier.js`, registered in `lab-stage.js` with `kinds: [KindFourier]`; no `pointer`
hook) is commented in `StageLayout` and mirrored in the module: shared `[6]` Progress is the paths and
`[11]` Prefix the Monte Carlo paths used (the stage tag), `[10]` the tag; `[2]` DrawnNodeCount D (at
most 241), `[3]` McCount (7; 0 under NoData), `[4]` CurvePointCount (241), `[5]` GridExponent n, `[7]`
QuadratureNodeCount (0 above 400), `[8]` WindowNodeCount, `[9]` NodesOffset (D x 3: strike, FFT price,
absolute error; NaN a gap), `[12]` CurveOffset (241 x 3: strike, analytic price, interpolated error),
`[13]` McOffset (7 x 4: strike, price, 1.96 SE half width, SE), `[14]` IntegrandOffset
(`FourierIntegrandPointCount` = 481 values), `[15]` QuadratureOffset, `[16]` SmallPlotHeight (0 in
compact mode), `[17]` NodesOffChart, `[18]` ErrorsBelowFloor, `[19]`..`[22]` 0, `[23]` Flags (NoData,
Provisional Monte Carlo, TruncationBeyondAxis, NodesThinned, HasCaption). Its geometry header is **13
long** (`FourierGeometryHeaderLength`): `[0]`/`[1]` the strike window, `[2]` PriceMax, `[3]`/`[4]` the
error y as values, `[5]` IntegrandXMax, `[6]`/`[7]` the integrand y, `[8]` N eta, `[9]` K\*, `[10]` S0,
`[11]` ErrorFloor (1e-12), `[12]` eta (the quadrature dots sit at `j eta`). Its `measure` puts the
price chart under B1's caption row for `priceCaption(l, data, false)` over the error and integrand
pair (`measureSmallPair`, at least 8rem each): the error row is `HeadingMarginRem x rem` and B1's
row of the floor caption shown, wrapped at its column (the caption callback's `columnWidth`), the
integrand's `(HeadingMarginRem + CaptionGapRem) x rem` (spec Q-050, B6); compact draws the curve
and nodes only. `sameShape` needs
the same D, A, I, n and McCount; `between` lerps the header except the error y (the target's), the
nodes, curve, Monte Carlo marks and integrand, resampling the integrand onto the target's x range;
quadrature dots, flags and counters are the target's.

### The joint kind's table

The joint kind's table (LAB13, `StageLayout.KindJoint` = 15, spec Q-064, module
`lab-stage/kinds/joint.js`, registered in `lab-stage.js` with `kinds: [KindJoint]`; no `pointer`
hook) is commented in `StageLayout` and mirrored in the module's `JointLayout`. Its points are packed
transformed, as the CAPM kind's (the exception to DEC-217): the shown pair's (x, y) -
`(IndependentX, IndependentY)` in the independent view, else `(X, Y)` - and an in-slice flag, at most
5 000. Shared `[6]` Progress, `[10]` the tag and `[11]` Prefix; `[2]` PointCount P (= Prefix; 0 under
NoData), `[3]` SampleSize n, `[4]` PointsOutside (beyond the held axes), `[5]` Flags (bit 0 NoData, 1
Independent, 2 Ellipses - the normal family with `ellipse` on, 3 SliceTheory, 4 HasCaption (DEC-54), 5
SliceEmpty), `[7]` PointsOffset (= `JointGeometryHeaderLength`; P x 3: x, y, in-slice 0/1), `[8]`
MarginalXOffset (= PointsOffset + 3P; 36 densities, NaN undefined), `[9]` MarginalYOffset (36), `[12]`
SliceOffset (24 densities, then `JointSliceTheoryPointCount` = 41 theory densities under SliceTheory),
`[13]` SmallPlotHeight (the slice plot, in viewBox units relative to 800; 0 in compact mode), `[14]`
MarginalBinCount (36), `[15]` SliceBinCount (24), `[16]` SliceCount. Its geometry header is **16
long** (`JointGeometryHeaderLength`): `[0]`..`[3]` the held axes XMin, XMax, YMin, YMax (`± AxisRange
σ`); `[4]`/`[5]` the slice band's left and right edge in x, `σₓ(x₀ ∓ 0.25)`; `[6]`..`[8]` the theory
`L11`, `L21`, `L22` (σₓ, 0, σᵧ in the independent view; ellipse k at `L·(k cos t, k sin t)`); `[9]`
SliceYMax (1.1 x the largest slice bar or theory value, DEC-73); `[10]`/`[11]` SliceBinMin and
SliceBinMax, the slice histogram's current bin range (`± AxisRange σᵧ`); `[12]` MarginalXDensityMax;
`[13]`/`[14]` the marginals' current half-ranges `AxisRange σₓ`, `AxisRange σᵧ`, whose bars the module
maps onto the held axes and clips (a σ drag); `[15]` MarginalYDensityMax. Its `measure`: an
always-reserved caption row, the scatter frame at the other kinds' 2:1 height with the marginal strips
inside it (top for X, right for Y, 15 % of each side), then the slice plot at full width under its
heading and its own always-reserved caption row, both plots on one y gutter; it does not use
`measureSmallPair`. Compact draws the scatter, both strips and the ellipses only. `sameShape` needs the
same P for a morph, a grow lets P differ (CAPM's rule); `between` lerps the header, x and y of the
points both frames hold and the bars of the three histograms; the in-slice entries, the theory block
when SliceTheory differs, the flags and the counters are the target's.

### The regression kind's table

The regression kind's table (LAB14, `StageLayout.KindRegression` = 16, spec Q-066, module
`lab-stage/kinds/regression.js`, registered with `kinds: [KindRegression]`; the only kind with a
`drag` hook) is commented in `StageLayout`. Its points are packed as drawn, (x, y), at most 1 000.
Shared `[6]` Progress, `[10]` the tag and `[11]` Prefix; `[2]` PointCount P (= Prefix; 0 only under
NoData), `[3]` SampleSize n, `[4]` PointsOutside, `[5]` Flags (bit 0 NoData - no result, 1 OlsLine, 2
Extra, 3 WithoutExtraLine, 4 Squares, 5 Reverse, 6 HasCaption (DEC-54), 7 Heteroskedastic - no canvas
text, 8 MapNoData - m < 2: map and residuals empty, OLS marks off), `[7]` PointsOffset (=
`RegressionGeometryHeaderLength`; 2P), `[8]` MapOffset (G x G SSE values, slope-major, G 41), `[9]`
FitCount m, `[12]` SmallPlotHeight (400; 0 compact), `[13]` ResidualsOffset (= MapOffset + G^2; P + 1
residuals, the extra point's last, NaN undefined). Its geometry header is **22 long**: `[0]`..`[3]`
the held scatter axes; `[4]`/`[5]` the true line; `[6]`/`[7]` the OLS line, the contours' centre (NaN
undefined); `[8]`/`[9]` c0, c1; `[10]`/`[11]` the fit without the extra point (NaN off); `[12]`/`[13]`
x_o, y_o; `[14]`/`[15]` the reverse line in y-on-x form; `[16]` ResidualMax; `[17]`/`[18]` the map's
lowest and highest cell; `[19]` XMean; `[20]` Sxx; `[21]` the level base L (NaN without contours). The
module draws the contours as the exact ellipses SSE = k L about `[6]`, `[7]` from m, `[19]`, `[20]`.
Its `measure`: the scatter at 2:1 under a caption row, then the map and the residual plot as
`measureSmallPair` (side by side from 768 px), each under a heading and a caption row; it writes
`data-plot-box` (see *The drag hook*). Compact draws the points, the true and the OLS line. `sameShape`
needs the same P for a morph (CAPM's rule, flags left out); `between` lerps the header, the points
both frames hold, the map cells and the residuals, and fades the extra point by the tween's `e` when
bit 2 differs; flags and counters are the target's.

### The smile kind's table

The smile kind's table (LAB15, `StageLayout.KindSmile` = 17, spec Q-069, module
`lab-stage/kinds/smile.js`, registered with `kinds: [KindSmile]`; no `pointer` or `drag` hook) is
commented in `StageLayout` and mirrored in the module. Every volatility is packed as the engine's
fraction; the module shows percent. Shared `[6]` Progress is 41 (the run's items, `SizeOf`), `[10]`
the tag and `[11]` Prefix the items ready of the drawn snapshot (below 40 while the smile and term
structure are held, 40 while only the surface is, else 41); `[2]` SmileStrikeCount (57), `[3]`
SmileMaturityCount (3: T/4, T/2, T), `[4]` TermPointCount (40), `[5]` SurfaceStrikeCount (29), `[7]`
SurfaceMaturityCount (20), `[8]` UndefinedCount (the drawn `Lab15Surface.UndefinedCount`), `[9]`
SmileOffset (= `SmileGeometryHeaderLength`; 3 x 57, maturity-major, NaN undefined, a gap), `[12]`
TermOffset (40 x `SmileTermStride` 2: maturity, volatility), `[13]` SurfaceOffset (20 x 29,
maturity-major, NaN masked), `[14]` MarkersOffset (`SmileMarkerCount` 3: the at-the-money volatility
at T, the implied volatility at 0.9 and 1.1 at T), `[16]` SmallPlotHeight (400; 0 in compact mode),
`[15]` and `[17]`..`[22]` 0, `[23]` Flags: bit 0 NoData (`SmileFlagNoData` 1), 1 HasUndefined (2), 2
Compact (4), 3 SurfaceHeld (`SmileFlagSurfaceHeld` 8), 4 SmileHeld (`SmileFlagSmileHeld` 16). Surface
cell (j, i), j = 1..20, i = 0..28, covers K/S₀ = 0.7 + 0.025 i ± 0.0125 clipped to [0.7, 1.4] and T
from T(j − 1)/20 to T j/20. Its geometry header is **9 long** (`SmileGeometryHeaderLength`): `[0]`/`[1]`
MoneynessMin and MoneynessMax (0.7, 1.4), `[2]`/`[3]` VolatilityMin and VolatilityMax, `[4]`
MaturityMax (T), `[5]` √θ, `[6]` √v₀, `[7]`/`[8]` ScaleMin and ScaleMax (the surface's colour range,
equal to the volatility axis). The module imports `heatRamp` and `heatColor` from core and draws its
own cells, hatch and colour bar. Its `measure`: the smile chart as the main plot, then the term
structure and the surface as `measureSmallPair` (side by side from 768 px); compact draws the three
smiles only. With bit 3 it draws the surface's cells and hatch at `alpha x HeldSurfaceAlpha` (0.45),
with bit 4 the smile's and term structure's lines and markers, and tags each held plot with
`drawPlotTag` (the canvas's `data-tag-surface-held-wide`, `data-tag-smile-held-wide`,
`data-tag-term-held-wide`, below 768 px `data-tag-held-narrow`), never in compact mode. `sameShape`
needs the same counts; `between` lerps the header, the smiles, the term structure, the surface and
the markers, a NaN in either end taking the target's; flags and counters are the target's.

### The Heston paths kind's table

The Heston paths kind's table (LAB15's Paths tab, `StageLayout.KindHestonPaths` = 18, spec Q-070,
module `lab-stage/kinds/heston-paths.js`, registered with `kinds: [KindHestonPaths]`, built like
the Brownian and Monte Carlo pricing kinds; no compact mode) is commented in `StageLayout` and
mirrored in the module. Shared `[6]` Progress is the paths at the playback position and `[11]`
Prefix the paths the drawing covers (N under a preview). `[2]` DrawnPathCount D (the first
min(50, Prefix), 0 under NoData), `[3]` GridCount G (`Lab06ChartModel.GridFor(StepCount)`, at most
800, both ends), `[4]` BinCount (`HestonPathsBinCount` 40), `[5]` ZeroPathCount (drawn paths whose
variance reached 0), `[7]` SpotOffset (D x G, path-major), `[8]` VarianceOffset (D x G of v⁺),
`[9]` ZeroFlagsOffset (D), `[12]` BinsOffset (40 shares of the Prefix paths), `[13]` DensityOffset
(`HestonPathsDensityPointCount` 161), `[14]` GridOffset (= `HestonPathsGeometryHeaderLength` 9; G
integer steps), `[15]` StepCount (`Lab15.StepCount(T, steps)`), `[16]` SmallPlotHeight, `[17]`
BelowCount and `[18]` AboveCount (ln S_T outside the range, counted, never dropped), `[19]`..`[22]`
0, `[23]` Flags: bit 0 NoData (1), 1 Provisional (2, paths and bars at reduced alpha), 2 KStarBelow
(4), 3 KStarAbove (8; the strike pinned at the nearer edge with an outward chevron), 4 HasCaption
(16, the DEC-54 above-level caption on the spot plot, only with NoData). Its geometry header is **9
long**: `[0]`/`[1]` SpotMin and SpotMax, `[2]` VarianceMax, `[3]` T, `[4]`/`[5]` LogMin and LogMax,
`[6]` DensityMax, `[7]` θ (the variance chart's reference line), `[8]` ln K (the check strike).
Its `measure`: the spot paths as the main plot, then the variance paths full width, then the
terminal histogram. NoData draws the axes, the θ line, the density and the strike only. A morph or
a grow needs the same StepCount, D, G and bins; `between` lerps the header, the paths, the bins and
the density, a NaN in either end taking the target's, and the zero flags keep the source's until
the tween ends; otherwise it cross-fades.

## The bridge: `[JSImport]` and `[JSExport]`

`Labs/LabStageInterop` imports the module's
exports - the entry's, re-exported from `lab-stage/core.js` (spec Q-041) - (`start`, `stop`, `invalidate`, `draw` with two `MemoryView`s the module copies before
it returns, `replaceUrl`, `cancelUrl`, `copyText`, and since spec Q-025 `revealStage` and
`focusHeading`); `Labs/LabStageBridge` exports `Frame`, `Shortcut`,
`SliderKey`, `SliderKeyEnd`, since spec Q-055 `DismissDrawer` and since spec Q-066 `StageDrag`, which the module obtains with `getAssemblyExports`. Both are
`[SupportedOSPlatform("browser")]` and called only when interactive in the browser, because
the server prerender and the unit tests load the same assembly. The exports look the stage up
in `LabStageRegistry` (ids handed out by the registry, never reused) and delegate to its
`ILabStage`; an unknown id answers `false`. `Frame(stageId, timestamp, env)` runs once per
animation frame for each active stage, with a `StageEnvironment` (reduced motion, hover
capability, half visible); it advances playback, fills a slice of the run and draws through
the lab's stage frame (`Lab01StageFrame`; `Lab02StageFrame`, `Lab03StageFrame`,
`Lab04StageFrame`, `Lab05StageFrame`, `Lab06StageFrame` and `Lab07StageFrame` on the base `LabStageFrame`), and `false` idles that stage
until `invalidate`. Blazor events only change
the session and call `invalidate`, and no control renders the island (see *Progressive fill
and provisional frames*). Everything runs on the main thread, the fill sliced across
animation frames; there is no compute worker, a named deferral (see [status.md](status.md)).
`DismissDrawer(panelId)` is not per stage: it looks the panel id (`lab02-params`) up in
`ParameterDrawerRegistry`, where each `LabParameterSheet` registers a dismiss delegate after its
first interactive render and unregisters it on dispose (only when it is still the registered
one, so an island re-created under the same id keeps the new); the delegate answers `false`
while the sheet is closed, and otherwise raises `OnDismiss`, which each island wires to
`_sheet.Close()` without moving focus. `StageDrag(stageId, handle, a, b, final)` (spec Q-066) is the
`SliderKey` path for a canvas drag: `LabStageRegistry.StageDrag` -> `ILabStage.StageDrag`, a default
member answering `false`, so only a stage that drags (LAB14's `Lab14Lab`) overrides it; its `true`
asks the module for frames.

## Key routing

The module's one `keydown` listener serves the stages started with
`Keyboard`. On an element with `data-lab-param` (a native range slider, or a segmented
control's radio) the arrows, Page Up/Down, Home and End go to `SliderKey`, which moves to the
next grid value (`LabControls` over the lab's control table): the native range would
sanitise an off-grid value, and
Blazor cannot `preventDefault` per key. A key it leaves unhandled, and Space, ArrowRight,
Home and End anywhere else, go to `Shortcut` with the held modifiers, the repeat flag and the
focused element as `tag|type|role`; `ShortcutPolicy` excludes a key where the focused control
uses it itself (DEC-31 in [`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)).
A handled key is `preventDefault`ed. **Held slider keys** (spec Q-009): when `event.repeat` is
set the module prefixes the key it passes to `SliderKey` with `Repeat+`, as it does for
`Shortcut`, and `LabControls.SplitRepeat` splits it off. On a segmented control the flag is
ignored, every press is discrete; on a range slider a first press is a discrete change and a
`Repeat+` press takes the drag path - a continuous move for a Model-class parameter or bins,
a hold for n - rendering only that slider. A `keyup` or `focusout` on a `data-lab-param`
element, and a window `blur` while one has focus, call `SliderKeyEnd(stageId, parameterId)`
(through `LabStageRegistry` and `ILabStage.SliderKeyEnd`; the previews answer `false`), which
ends a held-key move as a drag end does and is ignored otherwise. **A lab's tabs** (spec Q-042)
carry `data-lab-param` too, so ArrowLeft, ArrowRight, Home and End on a tab reach `SliderKey`,
which the island answers with `LabTabsModel.Key` (see *Tabs and the measure badge*);
`ShortcutPolicy` treats role `tab` or `tablist` (`a||tab`) as using Space, ArrowRight, Home and
End itself, so they never fire playback there. **Escape** is the readout tips' own listener (not
gated on `Keyboard`): a focused `[data-tip]` not yet dismissed takes it; otherwise, when no popover
is open, it dismisses every stage's canvas overlay (spec Q-038, the `pointer` hook) and the last
hovered tip not yet dismissed, without `preventDefault`, and stops there when it dismissed
something or focus is in a `[role="dialog"]` (the copy fallback); only then it closes an open
tablet drawer with focus outside it (`DismissDrawer`, `preventDefault`). **The tablet drawer**
(spec Q-055, DEC-431): from 768 to 1199 px with `data-motion`, the module tracks the last input
(a capture `keydown` or `pointerdown`), and a capture `focusin` on any element outside the open
drawer - its toggle included - after a key closes it through `DismissDrawer`, focus staying where
it went; a pointer press outside leaves it open. Escape inside the drawer and its Close stay with
`LabParameterSheet` and return focus to the toggle. The drawer stays non-modal.

## Progressive fill and provisional frames

**Progressive fill and provisional frames** (spec Q-009; ENG-14, UX-43; DEC-44..46 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). A run is filled in
slices, one per animation frame, and a frame shows either a complete result, a stated prefix
of one during a continuous move, or the last complete view while it waits.

### The run

`Lab01Run` (engine) has the run members every progressive lab follows by name
(see [01-Solution-Structure.md](../01-Solution-Structure.md), *Quant lab engine*):
`Retarget(parameters, seed)` moves to new inputs without filling - it validates and builds
the new distribution and bins first, so nothing changes when it throws -, `Fill(target,
maxItems)` extends the ready prefix towards `min(target, Max)` by at most `maxItems` items
in index order and returns `Ready`, `Ready`, `StatisticsReady`, `Max` (the sample size),
`IsComplete`, `Snapshot(progress)` (only up to `Ready`, else `InvalidOperationException`)
and `Provisional(progress)`. `Update` is `Retarget` plus a complete `Fill`, and the
constructor fills completely. `Fill` folds each item as it computes it into two
accumulators - the **statistics** (Welford state, and below/above/total for the current
range) and the **bins** (the per-bin counts, with their own below/above/total) - and writes
a checkpoint of each every 1 000 items (a private `CheckpointInterval`). A snapshot at k
resumes from the accumulator itself, or from its checkpoint `floor(k / 1000) * 1000`, and
adds at most 999 items to an exact copy (internal `Copy()` on `RunningStatistics`,
`ContinuousHistogram`, `DiscreteHistogram`), so playback, Step, Restart, Run to end and the
scrubber cost O(1 000 + bins) for any k. A seed, model or distribution change resets the
observations, both accumulators and the checkpoints; a bins change keeps the observations
and the statistics and refolds only the bin counts, from 0, under the frame's cap (`Ready`
drops to 0, `StatisticsReady` stays; when the statistics are themselves incomplete it first
refolds up to `StatisticsReady`, then computes new items into both); a size change keeps
everything below the new size. `Provisional(k)` returns the histogram at `min(k, Ready)`,
consistent at its own prefix, the statistics and the range counts at `min(k,
StatisticsReady)`, `Progress = k`, and the sample strip (`Recent`) exact at k: the items
above `Ready` are computed through the same per-item path as the fill, into a scratch
buffer, never into the run's buffers. `Lab01Snapshot` carries `Prefix` (what its bin counts
cover), `StatisticsPrefix` (what its statistics and range counts cover), `IsProvisional`
(`Prefix < Progress`) and `RangeCounts` (`Lab01RangeCounts`, below/above/total with their
shares at `StatisticsPrefix`, which the readouts read instead of the histogram's own).
Every final value is bit-identical to a run filled at once; `EngineVersion` stays 1.

### `Labs/FillPolicy`

**`Labs/FillPolicy`** decides each frame over plain numbers - ready, max, progress, the
change kind (`FillChange`) and the frame timestamp, no engine type and no clock - so a later
lab's page reuses it. `Plan` (before the fill, no state change) fills up to the progress
first, then on towards `Max`; during a continuous move it fills nothing more once the ready
prefix reaches one preview cap, so a continuous move fills **one preview per input** (the
next input would discard more). `View` (after the fill) answers **Final** once the result
covers the progress, **Provisional** only during a continuous move, and otherwise **Hold**,
or **Updating** once the hold has lasted 1 000 ms by frame timestamps - measured from the
first stale frame, not restarted by a newer change, cleared by a final frame or by a
continuous move taking over. Its constructor takes **three caps per lab**, item counts per
frame; LAB01's are constants of `Lab01Session`: `PreviewItemsPerFrame` 5 000 (LAB01's
default n, so a change at the default size is never provisional), `HoldItemsPerFrame` 6 000
(the largest seed-change slice that fits one x6 frame with the frame's other work, at about
4.1 us per item at x6, and above playback's 800 items per frame) and `RefillItemsPerFrame`
15 000 (the fill after a continuous move that began on a complete result, from cached
uniforms and standard variates; measured at about 22 ms fixed plus 2.07 us per refill item
at x6). **Items per progress unit** (spec Q-011): `Plan(ready, max, progress, change,
itemsPerUnit = 1)` takes the items one progress unit holds - LAB01 1, LAB02 the current M,
since one observation index is one item in each of the M sequences, LAB03 n + 1 (spec Q-014:
a replicate costs up to its n observations plus one) - so the preview stop is
`ready * itemsPerUnit >= previewCap` and the item cap `min(cap, (target - ready) *
itemsPerUnit)`; `FillPlan.ItemCap` stays an item count, and a value below 1 throws
`ArgumentOutOfRangeException`. `LabSession.ProvisionalUnitLimit` (spec Q-070; null, no limit, by
default) caps the progress units a provisional frame fills; LAB15's Paths tab sets it to its
preview path count.

### `Lab01Session`

**`Lab01Session`** owns the run behind `ILab01Computation` (`Lab01RunComputation` by
default; the ENG-04 failure seam over retarget, fill and snapshot). `Refresh(policy,
timestamp)` retargets when the inputs changed, fills and takes the snapshot or the
provisional one inside one try, and never asks for a snapshot beyond `Ready`; a failure
keeps the last valid view and stops the fill loop. It keeps two `(snapshot, parameters)`
pairs (`Lab01Result`): `Complete`, the last complete result, and `Shown`, what the stage
shows - the complete result, a provisional one during a continuous move, and during a hold
the result shown before it. The readouts, the Theory block and the stage's legend read
`Shown`; the canonical query, Share and the live region read the inputs and complete
results only. Its `Change` is the newest change's kind: **Continuous** (a pointer drag or a
`Repeat+` key of a Model-class parameter or bins, until `DragEnd` or `SliderKeyEnd`),
**Held** (an n drag: the thumb and value follow the pointer, the view updates per ready
rung), **AfterMove** (from the end of a continuous move that began on a complete result
until its fill completes or another change takes over) and **Discrete** (any other change;
playback, Step, Restart, Run to end and the scrubber hold like it). Until the stage's first
frame the session is not live - the server prerender, a `Reopen` before the stage starts or
after a start failure, the hero and card previews - and a read fills completely and
synchronously, so the SVG and the no-script view are never stale or provisional. A same-page
navigation reaches the kept, live island (*The island and its prerender*), so its `Reopen` fills
by frames; `Lab01Session.Reopen` decides by the same canonical comparison as `LabSession.Reopen`.

### The stage frame

`Lab01StageFrame.Step` fills through the frame's own `FillPolicy` in
every motion mode (under reduced motion only the draw is throttled) and keeps the stage
running while the run is neither complete nor failed. A **provisional** frame draws the
prefix with `Transition.None` and the preview tag; a **hold** keeps the last view and takes
neither the pending transition nor the draw request, so the first complete frame draws once
with the newest change's transition (none after a continuous move's release, an instant
swap); an **updating** frame re-packs the held model with the Updating tag and draws it with
`Transition.None`, without recomputing. `Lab01ChartModel` caches the theory overlay per
(parameters, y-axis, bins) and writes the bars and packed arrays into buffers owned by each
`Lab01StageFrame` and reused across frames; `LabStageDraw` takes exact-length
`ReadOnlySpan`s, and a model handed to a Razor component is an immutable copy.

### Readouts

`Labs/ReadoutCadence` (plain C#, called once per frame by `Lab01Lab.Frame`)
decides when the readouts - the full card and the phone strip - and the playback bar's text
refresh and when they are announced: during a continuous move at most every
`Playback.ReadoutIntervalMs` (100 ms) in every motion mode, never announced; on release they
wait for the first complete frame, then refresh and announce at once, not delayed by the
cadence; while playing at most every 100 ms (under reduced motion with the stage's throttled
redraws); otherwise at once. `Lab01ReadoutRoll` marks a value provisional - `text-muted`
with "≈" - only when its own source is (`StatisticsPrefix < Progress`, so a bins preview
marks no readout), scales a range count as the prefix share times k, and never marks
Observations, a theory value or "—" (DEC-45); in the Readouts card the large values hang the
"≈" into the card's left padding, smaller ones reserve its width inline. The live region,
the text alternative and the canvas label carry final values only, with no `aria-busy`.
**One render per frame** (spec Q-012): the readouts' `Update` (LAB02 also `UpdatePending`),
`Tick` (a roll frame) and `Announce` only set state and a dirty flag and never render; each
island calls the readouts' `Flush()` once, at the end of its `Frame` after the cadence, roll
and announcement steps, and in the frame's `catch` after `Fail` and the bar's refresh and
before the rethrow; `Flush` renders (`InvokeAsync(StateHasChanged)`) only when dirty, and any
render of the readouts clears the flag (`OnAfterRender`), so a parameter render or the "All
readouts" toggle settles it too. The live region is its own lab-generic component,
`Labs/LabLiveRegion` (the same `sr-only` polite, atomic paragraph in the same place), and an
announcement renders only it, never the readouts. The cadence, `ReadoutAnnouncer` and the
roll's timing are unchanged by this: at x1 at most 10 refreshes a second during a drag and
playback, one render per roll frame.

### No control renders the island

Every control reaches it through a plain delegate
(`Action`/`Func`, not `EventCallback`) and renders only what shows its input: Play/Pause,
Step, Restart, Run to end, New seed and the typed seed only the playback bar; a distribution
or y-axis option, a preset and Reset only the panel (`Lab01Panel.Refresh`); a choice nothing
else in the panel reads only its own segmented control, through `LabSegmented.Check(selected)`
(LAB10's option type and rebalancing, spec Q-036); a range-slider key press only that slider; Try this neither itself nor the island (`IHandleEvent`), after
which the island calls `Refresh()` on the panel and the bar; the keyboard shortcuts only the
bar. The stage, the readouts, the text alternative and the Theory block follow on the first
complete frame. The speed is a plain `Action<double>?` too (spec Q-012): each island passes a
method that sets the speed and refreshes the bar, so a speed change renders the bar and not
the island. Copy keeps its `EventCallback`. **The bar renders on a changed view** (spec
Q-012): `Labs/PlaybackBarView` (`State`, `Progress`, `Max`, `Speed`, `Seed`, built by
`PlaybackBarView.Of(playback, seed)`) is everything `Refresh()` can change on the bar; every
render of the bar records it at the top of its markup, and `Refresh()` renders only when the
current view differs from it. What else the bar shows (`Loading`, `Live`, the seed feedback
and fallback, the draft, the message) arrives through parameter or event renders, which no
`ShouldRender` override blocks; during playback the progress moves, so the bar still renders
there, and drags and holds no longer render it. **The notices row renders on a changed failure
state** (spec Q-054): a page's `Frame` calls `LabNotices.Show(Notices)` only when `IsPartial`
or `IsFailedWithoutResult` differs from what the row's last render saw, and `Show` renders the
row alone only when `LabNotice.SameSequence` is false against its last list.

### The stage SVG is built once per chart model

**The stage SVG is built once per chart model** (spec Q-012). `Lab01StageSvg` and
`Lab02StageSvg` (and since spec Q-014 `Lab03StageSvg`) rebuild their strings in `OnParametersSet` only when `Model` is not the
reference they were built for (`_builtFor`); once the stage is live the islands never
reassign the model they pass, so later island renders reuse the hidden SVG's strings, a
failed start keeps them, and the card previews only gain. `Lab01StageSvg`'s `Compact` never
changes for an instance, so the model reference is the whole key. The first interactive
render still builds the SVG, so the stage box is never empty before the canvas's first draw.

### The stage tag

**The stage tag**, drawn by `lab-stage/core.js` on the canvas in the same paint as the frame it
describes. It reads the layout table's shared header (see *The layout table*):
`[10] TagKind` (`StageTagKind`: 0 none, 1 preview, 2 updating) and `[11] Prefix`
(N; k is `[6] Progress`). The words come from the canvas's `data-tag-preview-wide`,
`data-tag-preview-narrow` and `data-tag-updating` attributes, rendered from the bundle (the lab's
`PreviewTagWide`, naming its unit; `LabText`'s `PreviewTagNarrow` and `UpdatingTag`; see *Text in
every language*, *Conversion rules*), with
the numbers filled by the module's `plain()`: "Preview: first N of k observations" from
768 px, "Preview: N of k" below, or "Updating…". It sits at the top-right of the plot area
on a `--quant-surface` pill in `--quant-warning` text (at least 4.5:1, `TokenContrastTests`)
at the fixed chart caption size; under full motion it fades in over the UI motion token, it
goes instantly in the frame that draws a complete result, it is never painted during a
cross-fade or morph, and under reduced motion it appears and goes instantly. Compact (card)
stages never draw it, and it is outside the accessibility tree and absent from the
prerender, the SVG and the no-script view.

### The legend follows the shown result

The legend's kind (discrete markers or the dashed
curve) comes from the shown snapshot: `Lab01Lab` passes it to `Lab01Stage` and calls
`ShowDistribution` with each newly shown result, so the legend switches with the view.

## The address bar follows the state without history entries

`replaceUrl` calls
`history.replaceState(history.state, "", ...)`, keeping Blazor's own `history.state`, and
never `pushState`. When it writes is `UrlSyncPolicy`'s decision, by frame timestamp: once a
change has settled - during a drag 300 ms after the last change (a true debounce) and at once
on drag end - and while playing only on pause, completion or a settled parameter change.
**The write runs after the frame** (spec Q-012, DEC-66): `replaceUrl(query)` stores the newest
query with the address it was scheduled on (`location.pathname + location.search`) and
schedules one `setTimeout(..., 0)` if none is pending - a later call replaces the query and
keeps the first address; the timeout writes only if the address is still that one, so a
same-page navigation in between (a re-open, back/forward) is never overwritten. `cancelUrl()`
drops a pending write: the island calls it through `LabStageInterop.CancelUrl` when it
re-opens from a new query, and `stop` calls it when it removes the last stage. The island
never reads its state from `NavigationManager.Uri` (stale after `replaceState`) and
never calls `NavigationManager.NavigateTo`. Share copies the canonical link
(`NavigationManager.BaseUri` plus `LabLink.Format` of the current state) through `copyText`;
if the clipboard refuses, a popover offers the link to copy by hand.

## Formulas and text

Every formula is a complete MathML Core `<math>` element held as a
string in `Text/Formulas` and rendered as a `MarkupString`, never as Razor element markup
inside the island (the .NET 10 interactive renderer creates MathML elements in the HTML
namespace); no typesetting script runs. **`Formulas` is built per bundle** (spec Q-060, R5): a
sealed class whose constructor, `Formulas(FormulaText words)`, sets every formula and every
building block that holds a prose word (DEC-444) as a get-only property, once, each word
XML-escaped where it is inserted; a notation word (`SE`, `BS`, `loc`, `imp`, `old`/`new`,
`payoff(.)`, `vega`) stays a literal. `QuantText.Formulas` builds it lazily, once per bundle, from
the bundle's `Formula` (`FormulaText`), and every call site reads `Text.Formulas`;
`For(Lab01Distribution)` is an instance method. `All` lists every formula of every lab and
Methodology, so `FormulasTests` covers each in every language. `Text/` (`LabText` for what every
lab shares, `Lab01Text`..`Lab15Text` one per lab, `MethodologyText`, `FormulaText` the formulas'
prose words, `Lab01ChartText` LAB01's stage SVG, and for the shell `SiteText` - the name and the top
bar's and footer's labels - `SitePaths`, `HomeText`, `CatalogueText` (every lab's title and header
question too), `AboutText` and `NotFoundText`; see *Text in every language*)
is the one home of UI text, and `Formatting/NumberFormat` the one
number format: the fixed "en" profile - invariant digits, integer parts of four or more
digits grouped with a narrow no-break space (U+202F), the minus sign U+2212 - which never
reads the current culture, so the prerender and every browser agree. **The group separator
follows the face** (spec Q-025, F11; DEC-183): U+202F is 0.1em wide in Manrope, so a number
inside a sans sentence, message, tooltip, caption, summary or Try this text is written by the
nested `NumberFormat.Prose` (`Plain`, `Real`, `Integer`, `Progress`, `WorkTotal`), the same
formats grouped with `NumberFormat.ProseGroupSeparator`, U+00A0, while a number in a mono
place (readouts, tick labels, slider end labels, typed fields, the progress `<output>`, the
speed select, the seed) keeps `NumberFormat.*` and U+202F; strings read only by assistive
technology (`aria-valuetext`, the live region) are unchanged, and `TryParse` ignores both
spaces. **Formula text keeps the 0.75rem floor** (spec Q-025, F07; DEC-41, DEC-188): in
`@layer base` the positions where MathML Core's UA stylesheet raises `math-depth` - the scripts
of `msub`, `msup`, `msubsup` and `munderover`, the over-script of a non-accent `mover`, and a
fraction's parts where they are compact (inline math, inside an `mtable`, a fraction nested in a
script or in another fraction) - take `font-size: max(0.75rem, 0.71em)`, and a formula with a
second-level script writes it on the baseline as `exp(…)` (the Normal density
`1/(σ√(2π)) · exp(−(x − μ)²/(2σ²))`), one-level exponents keeping `e^`, one notation per
formula everywhere it appears. `Real`, the readouts'
format (four significant digits, trailing zeros kept), writes fixed notation when the first
digit after rounding is at 10^-4..10^6 (0.0001000 to 9 999 000) and E notation outside it -
"2.972e−6", "−1.234e7", lowercase `e`, U+2212 for a negative exponent, no `+` (DEC-57);
`Plain` (range labels, messages, typed fields, ticks) never writes an exponent. `RealSpoken`
and `EstimateSpoken` are the assistive reading ("2.972 times 10 to the power minus 6", the
same text as `Real` in fixed notation): a readout whose spoken form differs from its text
hides the text (`aria-hidden`) and carries the spoken form in an `sr-only` span, as a
rolling readout does with its final value, and the readouts' live announcements use the
spoken forms. The engine returns codes
and numbers; Quant.Web words them.

**Cases tables** (spec Q-045, A7): a piecewise formula (`Formulas.UniformDensity`,
`Formulas.Lab06Step`) is a `{` before an `<mtable class="quant-formula-cases">`, its cells
left-aligned by `app.css`'s `.quant-formula mtable.quant-formula-cases mtd { text-align: left; }`
beside the `quant-formula-lines` rule; never `columnalign`, which is not in MathML Core and renders
centred in Chromium.

**One size** (spec Q-052, DEC-424): every `mtable` the formulas emit (`BlockTwoLines`' lines table and
the cases tables) carries `displaystyle="true"`, so it is not compact and its fractions keep the
formula's size; `app.css`'s floor exempts it (`mtable:not([displaystyle="true" i]) mfrac > *`).
`FormulasTests.AllFormulas_EveryTable_IsDisplayStyle` pins it.

### Text in every language

Spec Q-059 (R11, R16; DEC-437, DEC-440) converted the shell's text classes - `SiteText`,
`HomeText`, `CatalogueText`, `AboutText`, `NotFoundText` and `Lab01ChartText` (every string
`Lab01StageSvg` renders: `ChartLabel` and the four axis titles, which the LAB01 page reads there
too) - from static to non-static classes. The class itself is English and its translatable
members are `public virtual`; a member that is the same in every language (a path, an id, a
URL, `SiteText.Name`, `SiteText.Separator`, `AboutText.References`, `AboutText.VideoTitle`)
stays `const` or `static`, so it is never translated by accident. A translation is a subclass
in the language's folder, `Text/Es/<Name>Es` and `Text/Uk/<Name>Uk`, that overrides every
virtual member - no partial translation (`QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`).
A subclass counts only when `Localisation/QuantText`'s explicit factory table lists it
(`() => new SiteTextEs()`, no reflection); a page is offered in a language only when every class
its `[PageText]` names has one there (see [frontend.md](frontend.md), *Languages*). Copy is
agent-written straight into the subclasses with the shared glossary,
`docs/Quant/spec/09-translation-glossary.md`, and notation, units, the product name, URLs and
cited titles stay untranslated (DEC-440). The shell's paths moved to
`Text/SitePaths`.

`LabText`, `Lab01Text`..`Lab15Text`, `MethodologyText` and `FormulaText` (the prose words of
`Formulas`, DEC-444) are translatable the same way (spec Q-060; `Lab13Text` since spec Q-064, `Lab14Text` since spec Q-066, `Lab15Text` since specs Q-069 and Q-070), each a property of the bundle, by
the *Conversion rules* below. A page is translated by the *Recipe*, one Tier 0 PR per page
(`CLAUDE.md`, *Spec-driven development*). Until its PR a page is English only, and an es/uk link
to it points at the English URL with the English tag.

#### Conversion rules

What makes a text class translatable (spec Q-060, R1, R2, R4):

- **Classes.** Every text class is a non-static English class. A member holding words (word-order
  punctuation included) is `public virtual`, a method with arguments a virtual instance method,
  the paper's language note (`PaperLanguage`) included. A member equal in every language - an id,
  a slug, a symbol, a year, a number such as `Lab12Text.DrawnNodeLimit`, a format such as
  `Lab08Text.Years` - stays `const` or `static`, so it is never translated by accident. A member
  that only selects or formats the class's own members and invariants, adding no word, is a
  non-virtual instance member.
- **Self-contained classes.** A class's instance members are built only from its own members,
  its literals and invariants (its const and static members, `NumberFormat`, engine ids and
  symbols, `AboutText.References`); it never reads another text class's instance member, builds
  one or reads a bundle, so a translation is only its own subclass. Words every lab shares live
  once in `LabText` (`PreviewTagNarrow`, `UpdatingTag`, `Computing`, `AboveLevelCaption`,
  `AboveLevelReason`, `ForUndefined`, `GapMessage`, `Seed`) and a lab's title and header
  question only in `CatalogueText`, and their readers read the owner; two labs that show the same
  words each hold a virtual copy. A sentence is one literal or method of the class that shows it,
  and a call site never joins fragments of different classes. `RejectedKeyLabel` answers
  parameter keys only; the link notices word `s`, `t` and `v` with `LabText`'s `Seed`,
  `ProgressKeyLabel` and `EngineVersionKeyLabel`.
- **Spoken numbers.** `Lab01Text`..`Lab15Text` each hold the virtual templates `PowerOfTenSpoken`
  and `NegativePowerOfTenSpoken` ({0} the mantissa, {1} the absolute exponent) and the non-virtual
  `Powers` (`Formatting/SpokenPowers`) built from them; `NumberFormat` holds no word, and
  `RealSpoken`/`EstimateSpoken` take the `SpokenPowers` of the lab whose readout or sentence speaks
  the value (a text class its own, a readout roll's `FormatSpoken` the `LabNNText` it is given),
  so E notation is read in the page's language (spec Q-061, DEC-446).
- **The preview tag.** `PreviewTagWide` is a virtual template of each lab that shows the tag,
  naming its unit (`{0}` N, `{1}` k); `PreviewTagNarrow` and `UpdatingTag` are `LabText`'s. The
  stage renders them as canvas attributes and the stage module fills the numbers (*The stage
  tag*); `Lab10HedgeChartModel.PreviewTag(Lab10Text, LabText, bool)` formats the one it picks,
  the only use in C#.
- **Readers.** An island component reads `[CascadingParameter] QuantText Text`, a Quant.Bff page
  `PageLanguage.Text`. Every lab session's `Open(...)` and `FromLink(...)` take the bundle first;
  `LabSession<...>` keeps it as `protected QuantText Text`, `Lab01Session` as a private field. A
  helper that is not a component - a readout roll, chart model, link notice, stage frame, control
  spec or notice helper - takes the text instances it needs as parameters. No static read of a
  translatable member remains.

#### Recipe

A translation adds classes and lines, never changes one (spec Q-060, R11, R13):

1. Read `docs/Quant/spec/09-translation-glossary.md` and use its terms and conventions.
2. For every class the page's `[PageText]` names that has no subclass yet, add
   `Text/Es/<Name>Es` and `Text/Uk/<Name>Uk`: `sealed`, overriding every virtual member, each
   with `/// <inheritdoc />`. A template keeps English's `{n}` placeholders; a string keeps
   English's numbers in English's order (DEC-439); a cited title is not quoted in a plain-text
   string, which cannot mark it `lang="en"`; a message opens with the parameter's symbol, or
   with a noun phrase for a parameter without one.
3. Add their factory lines to `Localisation/QuantText`'s table, so the page has the languages.
4. Measure every new y title with `test/Quant/ui-check` and add its `ChartTitleWidths` entries;
   a title that cannot fit is fixed in the copy with the field's standard term (DEC-443).
5. Add the new terms to the glossary; an existing term is never changed by a recipe PR.
6. Update the documentation lines that list the page's languages (`status.md`, *Languages*;
   the lab's file, *Current state*) and regenerate the index (RepoLint `index`).
7. Pass the *Gates* below and RepoLint `check`, editing no test.

The PR description lists the pages and URLs it made available, the terms it added, and the
brotli size of Quant.Web's published WebAssembly before and after (baseline: spec Q-060's PR). A fix the
owner sends after merge is a Tier 0 PR: the owner's wording wins, and a changed term updates the
glossary and every page using it in the same PR.

#### Gates

Generic, so that a recipe PR edits no test (spec Q-060, R12):

- `QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`: every subclass in the
  table overrides every virtual member of the bundle class it extends (the classes are the
  bundle's property types).
- `QuantTextTests.Translation_EveryVirtualMethod_RendersEveryArgument`: every virtual method with
  arguments runs on English and every translation with the samples of
  `Localisation/Samples/<Name>Samples.cs` in `Kmg.Lumini.Quant.Web.UnitTests`, keyed by class,
  method and parameter (ids from the lab definitions, engine records, every
  enum value); per sample the translation is null exactly when English is, a list compares item
  by item, and each string is empty exactly when English's is, else non-blank with English's run
  of digit groups.
- `QuantTextTests.Translation_SpokenPowers_AreInLanguageAndAgreeAcrossLabs`: over
  `QuantText.Translations`, every lab subclass of one language returns the same spoken-power
  templates, which differ from English and contain neither "times" nor "power" (spec Q-061).
- `QuantTextTests.Translation_EveryStringMember_KeepsEnglishPlaceholders`: a translated string
  property keeps English's `{n}`.
- `QuantTextTests.TextClasses_NoInstanceMember_ReadsAnotherTextClass`: a class is self-contained
  (*Conversion rules*): its IL, read by the test's `MemberReads`, calls no other text class's
  instance member or constructor and no bundle.
- `ChartTitleWidthsTests.ChartTitleWidths_EveryLanguageYTitle_HasWidth`: the y-title selectors
  (`Func<QuantText, string>`) of the test project's `Text/YTitles/<Lab>YTitles.cs`, on every language's bundle, each have a measured width.
- `ChartTitleWidthsTests.ChartTitleWidths_EveryYTitle_FitsInThreeLinesAt320` and
  `ChartTitleWidths_EveryYTitle_HasAChartRow`: each chart row names its title by a selector and
  runs in every language, so a translated title is checked against DEC-190's three-line cap at
  320 px on its chart's geometry, and every width entry has a row.
- `FormulasTests`: the structural assertions hold over `QuantLanguage.Supported`, a word equals
  the bundle's `FormulaText` member, a notation word is the same literal in every language, and
  every formula parses as XML.
- `QuantBffHostTests.Get_EsOfferedPage_ContainsNoEnglishLeak`: on each offered es/uk page, no
  English value of a virtual string or string-list member of the classes its `[PageText]` names
  shows outside `lang="en"` (the citation and card previews are marked), a keycap, a script or
  the viewport meta; at least Home, the catalogue, About, the 404 and LAB01 are checked.
- The language tests derive their expectation from `QuantText.PageLanguages`: a card, hero link
  or island `LinkLanguage` goes to the page's language when the target has it, else to English
  with the tag (`Get_UkCatalogue_LabLinksFollowPageLanguages`,
  `Get_EsHome_HeroLinkFollowsPageLanguages`, `Get_UkPage_IslandParametersCarryLanguage`). The
  redirect and no-switcher cases take a fake translations table and run a host enabling exactly
  `PageLanguages(page, table)` (`Get_EsPageNotOffered_Redirects302ToEnglishWithQuery`,
  `Get_Page_OneLanguageOffered_RendersNoSwitcher`), so they keep a subject when every page is
  translated.
