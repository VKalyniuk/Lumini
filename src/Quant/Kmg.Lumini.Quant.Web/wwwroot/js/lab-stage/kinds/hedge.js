// The lab stage module of the hedge kind (LAB10's Hedging tab, spec Q-036, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindHedge, ViewBoxWidth, PadTop, PadRight, TickLeading, TitleLeading, ColumnGapRem, XLabelGapRem,
    ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    drawPlotAxes, drawPlotText, clampedMap, clampView, drawHeading, drawMeasurePill, drawEndLabels,
    wrapCaption, drawCaptionInRow, paintBars, walksBarRects, drawWalksCounters, strokeLevel,
    strokeTheoryLine, drawGrid, glow, noGlow, crisp, ticks, logTicks, endLabels, spread, labelColumnPx,
    CharRem, wideQuery, CaptionGapRem, HeadingMarginRem, captionRowPx,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The hedge kind (LAB10, spec Q-036, Stage module: layout v12 and the hedge kind, The Hedging
// charts, DEC-318). Top to bottom: the price row's heading row - "Price S" and FIN-03's P pill
// after it - and the caption row (the DEC-54 caption, flag bit 3; wrapping, as tall as the caption
// the parameters show, at least CaptionRowRem; spec Q-050, B1, B7), then three aligned rows sharing
// the time axis [0, T], heights 3:3:2 (HedgeRowUnits), each under its own heading row and its mb-1
// (HeadingMarginRem): the price row (path 1's S in the highlight role, 2px; the strike line at K in
// text-muted, labelled with data-label-strike; the rebalancing dates up to the prefix as 1px ticks
// on its time axis), the value row (the selected frequency's hedge value Pi in the empirical role,
// 2px, labelled with a P pill, and the model value C(t, S_t) at sigma_h dashed theory, labelled with
// a Q pill; at k = n the gap at T, path 1's hedge error, as a vertical line labelled
// data-hedge-label-error) and the delta row (the selected frequency's delta as a step line in the
// empirical role over [DeltaYMin, DeltaYMax]). Only the delta row carries the time axis's labels and
// title. The three rows share one gutter, the widest y label of any, and one y-title column.
//
// Under them, when layout [18] > 0, ChartGapRem and the small pair (measureHedgePair; side by side
// from a 768 px viewport, stacked below), each its own frame with its own gutter, under a heading row, its mb-1 and a wrapping caption
// row as tall as the tallest caption reachable for the current parameters (the time at its final
// value T; spec Q-050, B1, B7, DEC-426), so playback never resizes it: left the hedge error histogram (the P pill; 40 bars over
// [ErrorXMin, ErrorXMax] filled empirical and outlined, a 1px line at 0 in text-muted, the counters
// "below" and "above" from layout [19], [20]; its caption "before maturity" with t, or "at
// maturity" at k = n), right the spread against rebalances on log-log axes - x the rebalances over
// [1, n], y the spread over [SpreadYMin, SpreadYMax] -, the reference c / sqrt(x) dashed theory over
// [1, n] at every step (k = 0 included), labelled with data-hedge-label-reference, and the four
// frequencies' markers (the selected one, layout [4], in the highlight role, the others empirical); a
// spread that is NaN is not drawn; a marker beyond the y axis is drawn whole on the nearest edge with
// LAB07's open chevron (DEC-166) pointing out of the plot, the off-scale cue. Its caption is chosen
// by state - M = 1, k = 0, k = n, else so far with t - and is followed by the reference sentence.
// Here k is the shared Prefix: a preview draws path 1, the rows and the histogram at its prefix.
//
// NoData (flag bit 0, the DEC-54 model above the work level) draws no series, bars, counters, gap or
// markers; the axes, the strike line, the reference line and the empty histogram stay. Disabled (flag
// bit 2) draws no chart at all: the disabled text sits centred in the charts' area, which keeps the
// box of the last frame that had charts (the same labels and captions measure the same gutter and
// rows), so reaching it during a drag shifts nothing; on a stage with no earlier frame with charts
// (opened Disabled) the box is the SVG's min-h-64, 16rem or the text's wrapped height if taller, the
// text centred in it, and the first frame with charts resizes it, a parameter change (spec Q-050, B8,
// DEC-426). A compact stage draws the price and value rows only - strike
// line and series, the value row's two lines -, with no grid, axes, headings, pills or text.
//
// The kind draws only inside its own plot rectangles and clips everything to the stage box, so the
// cross-kind cross-fade of a tab switch, which paints both frames with the target kind's metrics,
// never draws outside the stage; the value and delta rows and the small pair need this kind's
// metrics (metrics.hedge), the price row any metrics' plot.
//
// The words are the canvas's data attributes (Text/Lab10Text): data-hedge-price-heading,
// data-hedge-time-axis-x, data-hedge-price-axis-y, data-label-strike, data-hedge-value-heading,
// data-hedge-value-axis-y, data-hedge-label-portfolio, data-hedge-label-model-value,
// data-hedge-label-error, data-hedge-delta-heading, data-hedge-delta-axis-y,
// data-hedge-error-heading, data-hedge-error-axis-x, data-hedge-error-axis-y,
// data-hedge-error-caption-before ({0} the time t), data-hedge-error-caption-at, data-counter-below,
// data-counter-above, data-hedge-spread-heading, data-hedge-spread-axis-x,
// data-hedge-spread-axis-y, data-hedge-spread-caption-step-zero, data-hedge-spread-caption-so-far
// ({0} the time t), data-hedge-spread-caption-at-maturity, data-hedge-spread-caption-one-path,
// data-hedge-spread-caption-reference, data-hedge-label-reference, data-hedge-disabled and
// data-caption.
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header ([6], [10], [11]), [22] unused:
//   [2] Steps                n          [3] PointsPerSeries   P (0 under NoData)
//   [4] Rebalancing          0 daily, 1 weekly, 2 monthly, 3 quarterly   [5] M
//   [7] GridOffset           (= GeometryHeaderLength, 14)   [8] PriceOffset   [9] ModelValueOffset
//   [12] PortfolioOffset     [13] DeltaOffset   [14] DatesOffset   [15] DateCount
//   [16] ErrorBarsOffset     (40 x 3)   [17] SpreadOffset (4 x 2)
//   [18] SmallPlotHeight     both small plots' height in viewBox units (0 in compact mode),
//                            relative to their own width (800)
//   [19] ErrorBelow          [20] ErrorAbove   the paths beyond the error axis
//   [21] Type                0 call, 1 put
//   [23] Flags               bit 0 NoData, bit 1 StepZero, bit 2 Disabled, bit 3 HasCaption,
//                            bit 4 Costs, bit 5 OwnVolatility
// geometry (Float64Array), in data units:
//   [0] T [1] PriceYMin [2] PriceYMax [3] ValueYMin [4] ValueYMax [5] DeltaYMin [6] DeltaYMax [7] K
//   [8] ErrorXMin [9] ErrorXMax [10] ErrorYMax [11] c, the reference constant (c / sqrt(n) drawn)
//   [12] SpreadYMin [13] SpreadYMax                              (GeometryHeaderLength = 14)
//   GridOffset + i: point i's step (i = 0..P-1, the last the Prefix; time = step T / n);
//   PriceOffset, ModelValueOffset, PortfolioOffset, DeltaOffset + i: the series at point i;
//   DatesOffset + d: rebalancing date d's step (d = 0..DateCount-1); ErrorBarsOffset + 3b: bar b's
//   x0, x1, density (b = 0..39); SpreadOffset + 2f: frequency f's rebalances, sd (NaN = not drawn).

// The hedge kind's own entries (LAB10, Hedging).
const HedgeLayout = Object.freeze({
    StepsIndex: 2,
    PointsPerSeriesIndex: 3,
    RebalancingIndex: 4,
    PathsIndex: 5,
    GridOffsetIndex: 7,
    PriceOffsetIndex: 8,
    ModelValueOffsetIndex: 9,
    PortfolioOffsetIndex: 12,
    DeltaOffsetIndex: 13,
    DatesOffsetIndex: 14,
    DateCountIndex: 15,
    ErrorBarsOffsetIndex: 16,
    SpreadOffsetIndex: 17,
    SmallPlotHeightIndex: 18,
    ErrorBelowIndex: 19,
    ErrorAboveIndex: 20,
    TypeIndex: 21,
    FlagsIndex: 23,
    MaturityIndex: 0,
    PriceYMinIndex: 1,
    PriceYMaxIndex: 2,
    ValueYMinIndex: 3,
    ValueYMaxIndex: 4,
    DeltaYMinIndex: 5,
    DeltaYMaxIndex: 6,
    StrikeIndex: 7,
    ErrorXMinIndex: 8,
    ErrorXMaxIndex: 9,
    ErrorYMaxIndex: 10,
    ReferenceConstantIndex: 11,
    SpreadYMinIndex: 12,
    SpreadYMaxIndex: 13,
    GeometryHeaderLength: 14,
    BarCount: 40,
    BarStride: 3,
    SpreadPointCount: 4,
    SpreadStride: 2,
});

// The hedge kind's Flags (layout [23]).
const HedgeFlagNoData = 1;
const HedgeFlagStepZero = 2;
const HedgeFlagDisabled = 4;
const HedgeFlagHasCaption = 8;

// FIN-03's letters on the pills (LabMeasureBadge.Letter).
const HedgeLetterP = "P";
const HedgeLetterQ = "Q";

// The three rows' heights in viewBox units relative to their width (800), price, value and delta
// (3:3:2); the gap between two rows in rem; in compact mode the gap between the price and the value
// row as a share of the stage's plot height.
const HedgeRowUnits = [300, 300, 200];
const HedgeRowGapRem = 0.75;
// The box of a stage opened Disabled (spec Q-050, B8): the SVG's min-h-64, in rem.
const HedgeDisabledRem = 16;
const HedgeCompactGapShare = 0.06;
// The error histogram's least y label column in characters (spec Q-050, B9, DEC-426), so its
// rescaling y axis (DEC-73) keeps the gutter over playback.
const ErrorLabelMinChars = 6; // mirrors Lab10HedgeChartModel.ErrorLabelMinChars

// The strike line's, a date tick's and the gap line's width in px; a date tick's length in px. The
// spread markers' diameters in px (the selected one, the others); the off-scale chevron's arm,
// stroke and gap from the marker in px (LAB02's, DEC-205). The decimals of t in the captions, as the
// Time readout's ("0.500"). The y ticks' target counts.
const HedgeStrikePx = 1;
const HedgeDateTickPx = 1;
const HedgeDateTickLengthPx = 6;
const HedgeGapPx = 1.5;
const HedgeMarkerSelectedPx = 8;
const HedgeMarkerPx = 6;
const HedgeChevronArmPx = 3;
const HedgeChevronStrokePx = 1.5;
const HedgeChevronGapPx = 2;
const HedgeTimeDecimals = 3;
const HedgeRowYTicks = 5;
const HedgeDeltaYTicks = 4;

// The hedge kind (spec Q-036, Stage module): the same n, so the same grid (LAB06's GridFor(n));
// P may differ, for a morph and a grow alike, so a rebalancing switch morphs.
function sameShapeHedge(a, b) {
    return a.l[HedgeLayout.StepsIndex] === b.l[HedgeLayout.StepsIndex];
}

// The hedge frame between from and to (spec Q-036, Stage module), for a morph and a grow alike: at
// each frame's own offsets it moves the geometry header, the points of the four series both frames
// hold (the smaller P, as betweenBrownian), the 40 bars and the four spread points; the grid, the
// dates, the counters and the flags are the target's. A value that is not finite in either frame
// takes the target's.
function betweenHedge(from, to, e) {
    const g = to.g.slice();
    const fl = from.l;
    const tl = to.l;
    const lerpAt = (a, b) => {
        const x = from.g[a];
        const y = to.g[b];
        g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    };
    const block = (offsetIndex, length) => {
        for (let i = 0; i < length; i++) {
            lerpAt(fl[offsetIndex] + i, tl[offsetIndex] + i);
        }
    };
    for (let i = 0; i < HedgeLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const points = Math.min(fl[HedgeLayout.PointsPerSeriesIndex], tl[HedgeLayout.PointsPerSeriesIndex]);
    block(HedgeLayout.PriceOffsetIndex, points);
    block(HedgeLayout.ModelValueOffsetIndex, points);
    block(HedgeLayout.PortfolioOffsetIndex, points);
    block(HedgeLayout.DeltaOffsetIndex, points);
    block(HedgeLayout.ErrorBarsOffsetIndex, HedgeLayout.BarStride * HedgeLayout.BarCount);
    block(HedgeLayout.SpreadOffsetIndex, HedgeLayout.SpreadStride * HedgeLayout.SpreadPointCount);
    return { g, l: tl };
}

// The y axes' label ticks (DS-20): the three rows' endLabels() over their header ranges, the
// histogram's over [0, ErrorYMax] above 0 and the spread chart's log endLabels() over [SpreadYMin,
// SpreadYMax].
function hedgeYEnds(g) {
    const linear = (min, max, target) => endLabels(ticks(min, max, target), min, max, false, false);
    const errorYMax = g[HedgeLayout.ErrorYMaxIndex];
    const spreadYMin = g[HedgeLayout.SpreadYMinIndex];
    const spreadYMax = g[HedgeLayout.SpreadYMaxIndex];
    return {
        price: linear(g[HedgeLayout.PriceYMinIndex], g[HedgeLayout.PriceYMaxIndex], HedgeRowYTicks),
        value: linear(g[HedgeLayout.ValueYMinIndex], g[HedgeLayout.ValueYMaxIndex], HedgeRowYTicks),
        delta: linear(g[HedgeLayout.DeltaYMinIndex], g[HedgeLayout.DeltaYMaxIndex], HedgeDeltaYTicks),
        error: endLabels(ticks(0, errorYMax, 5).filter((tick) => tick > 0), 0, errorYMax, false, false),
        spread: endLabels(logTicks(spreadYMin, spreadYMax), spreadYMin, spreadYMax, true, false),
    };
}

// The time t of step k as the captions write it.
function hedgeTime(g, l, k) {
    const steps = l[HedgeLayout.StepsIndex];
    const t = steps > 0 ? k * g[HedgeLayout.MaturityIndex] / steps : NaN;
    return Number.isFinite(t) ? t.toFixed(HedgeTimeDecimals) : "";
}

// The hedge error chart's caption: at maturity at k = n, else before maturity at t.
function hedgeErrorCaption(data, atMaturity, time) {
    return atMaturity ? data.hedgeErrorCaptionAt : (data.hedgeErrorCaptionBefore ?? "").replace("{0}", time);
}

// The spread chart's caption by state - M = 1, k = 0, k = n, else so far at t -, followed by the
// reference sentence.
function hedgeSpreadCaption(data, state, time) {
    const first = state === "onePath" ? data.hedgeSpreadCaptionOnePath
        : state === "stepZero" ? data.hedgeSpreadCaptionStepZero
            : state === "atMaturity" ? data.hedgeSpreadCaptionAtMaturity
                : (data.hedgeSpreadCaptionSoFar ?? "").replace("{0}", time);
    return [first, data.hedgeSpreadCaptionReference].filter((text) => text).join(" ");
}

// A frame's state as the captions read it: k the shared Prefix.
function hedgeState(frame) {
    const { l } = frame;
    const k = l[Layout.PrefixIndex];
    const steps = l[HedgeLayout.StepsIndex];
    const stepZero = k === 0 || (l[HedgeLayout.FlagsIndex] & HedgeFlagStepZero) !== 0;
    const atMaturity = !stepZero && k >= steps;
    const spreadState = l[HedgeLayout.PathsIndex] < 2 ? "onePath"
        : stepZero ? "stepZero"
            : atMaturity ? "atMaturity"
                : "soFar";
    return { k, atMaturity, spreadState, time: hedgeTime(frame.g, l, k) };
}

// The hedge kind's box (spec Q-036, Stage module). Top to bottom: the price heading row, its mb-1
// (HeadingMarginRem), the caption row (captionRowPx of the lines the caption shown wraps to) and its
// gap (CaptionGapRem), the price, value and delta rows (HedgeRowUnits x scale) each under a heading
// row and its mb-1 and HedgeRowGapRem apart, the delta row's x labels' row and title; when layout
// [18] > 0, ChartGapRem and the error histogram and the spread chart (measureHedgePair, histogram
// left), each under a heading row, its mb-1, a caption row as tall as the most lines any of its
// captions reachable for the parameters wraps to at its SVG frame's content width, and its gap
// (spec Q-050, B1, B7). A Disabled frame keeps the labels and captions of the last frame measured
// with charts, so the box keeps its height; with none, it is the disabled box (B8).
//
// The box depends only on the target frame, the width, the fonts and the canvas's captions, so a
// paint with all of them unchanged - every frame of a morph or a cross-fade after its first -
// reuses the last box instead of wrapping every caption and measuring every label again (spec
// Q-036, review round 1, P2).
function measureHedge(stage, width, chart, fonts) {
    const key = [width, chart, fonts.tick, fonts.title, tokens.rootPx, tokens.captionRem, tokens.fontSans, tokens.fontMono]
        .concat(Object.values(stage.canvas.dataset)).join("\u0001");
    const last = stage.hedgeBox;
    if (last && last.target === stage.target && last.key === key) {
        return last.metrics;
    }

    const metrics = measureHedgeBox(stage, width, chart, fonts);
    stage.hedgeBox = { target: stage.target, key, metrics };
    return metrics;
}

function measureHedgeBox(stage, width, chart, fonts) {
    const context = stage.context;
    const { g, l } = stage.target;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const rowGap = HedgeRowGapRem * rem;
    const data = stage.canvas.dataset;
    const units = Math.max(0, l[HedgeLayout.SmallPlotHeightIndex]);

    const captionFont = `${captionSize}px ${tokens.fontSans}`;
    const disabled = (l[HedgeLayout.FlagsIndex] & HedgeFlagDisabled) !== 0;
    if (disabled && !stage.hedgeYEnds) {
        // Opened Disabled (spec Q-050, B8): the SVG's min-h-64 box, or the disabled text's wrapped
        // height (its px-4 off both sides) when taller.
        // Its plot is the whole box, for the stage tag only: no kind draws a chart into it.
        context.font = captionFont;
        const lines = data.hedgeDisabled ? wrapCaption(context, data.hedgeDisabled, Math.max(0, width - 2 * rem)).length : 0;
        const height = Math.max(HedgeDisabledRem * rem, lines * captionLine);
        return {
            compact: false,
            hedge: true,
            disabledBox: true,
            width,
            chart,
            height,
            plot: { x: 0, y: 0, w: chart, h: height, left: 0 },
            fonts,
            titleLine,
            tickRow,
            captionSize,
            captionLine,
        };
    }

    // The captions each row reserves, reachable for the current parameters (spec Q-050, B7): the
    // DEC-54 caption when flagged; the error row's before maturity at T and at maturity; the
    // spread row's step-zero, so far at T and at-maturity captions (M >= 2) or the one-path one.
    let yEnds = hedgeYEnds(g);
    let captions;
    if (!disabled) {
        const time = hedgeTime(g, l, l[HedgeLayout.StepsIndex]);
        captions = {
            price: (l[HedgeLayout.FlagsIndex] & HedgeFlagHasCaption) !== 0 ? [data.caption] : [],
            error: [hedgeErrorCaption(data, false, time), hedgeErrorCaption(data, true, time)],
            spread: (l[HedgeLayout.PathsIndex] < 2 ? ["onePath"] : ["stepZero", "soFar", "atMaturity"])
                .map((state) => hedgeSpreadCaption(data, state, time)),
        };
        stage.hedgeYEnds = yEnds;
        stage.hedgeCaptions = captions;
    } else {
        yEnds = stage.hedgeYEnds;
        captions = stage.hedgeCaptions;
    }

    const rowOf = (texts, maxWidth) => {
        context.font = captionFont;
        return captionRowPx(texts.reduce((most, text) => Math.max(most, text ? wrapCaption(context, text, maxWidth).length : 1), 1), captionLine);
    };
    const headingMargin = HeadingMarginRem * rem;
    const margins = (HeadingMarginRem + CaptionGapRem) * rem;
    const captionRow = rowOf(captions.price, chart);
    // A small chart's caption wraps in its SVG frame's content box (col-span-3): side by side the
    // column, stacked the chart.
    const column = wideQuery.matches ? Math.max(0, (chart + PadRight - ChartGapRem * rem) / 2 - PadRight) : chart;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const labels = yEnds.price.texts.concat(yEnds.value.texts, yEnds.delta.texts);
    const widest = labelColumnPx(labels);
    const titles = [data.hedgePriceAxisY, data.hedgeValueAxisY, data.hedgeDeltaAxisY];
    const last = HedgeRowUnits.length - 1;
    const { lines: [lines], scale, rows } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const rows = [];
        let top = PadTop + titleLine + margins + captionRow;
        HedgeRowUnits.forEach((rowUnits, i) => {
            if (i > 0) {
                top += rowGap + titleLine + headingMargin;
            }
            rows.push({ x: gutter, y: top, w: ViewBoxWidth * scale, h: rowUnits * scale, left: 0 });
            top += rowUnits * scale;
        });
        return {
            scale,
            rows,
            titles: [rows.flatMap((row, i) => titleSpans(titles[i], row.h, i === last ? tickSpan : 0))],
        };
    });

    let height = rows[last].y + rows[last].h + under;
    let secondPlot = null;
    let thirdPlot = null;
    let secondCaptionRow = 0;
    let thirdCaptionRow = 0;
    let pairTitles = {};
    if (units > 0) {
        const pair = measureHedgePair(context, chart, fonts, height + ChartGapRem * rem, units, [
            { labels: yEnds.error.texts, minChars: ErrorLabelMinChars, captionRow: margins + rowOf(captions.error, column), title: data.hedgeErrorAxisY },
            { labels: yEnds.spread.texts, captionRow: margins + rowOf(captions.spread, column), title: data.hedgeSpreadAxisY },
        ]);
        secondPlot = pair.secondPlot;
        thirdPlot = pair.thirdPlot;
        secondCaptionRow = pair.secondCaptionRow;
        thirdCaptionRow = pair.thirdCaptionRow;
        height = pair.height;
        pairTitles = pair.yTitles;
    }

    return {
        compact: false,
        hedge: true,
        width,
        chart,
        height,
        plot: rows[0],
        valuePlot: rows[1],
        deltaPlot: rows[2],
        secondPlot,
        thirdPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        captionRow,
        secondCaptionRow,
        thirdCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, titles[0], rows[0].h, lines, 0),
            valuePlot: yTitleColumn(context, fonts, titles[1], rows[1].h, lines, 0),
            deltaPlot: yTitleColumn(context, fonts, titles[2], rows[2].h + tickSpan, lines, 0),
            ...pairTitles,
        },
    };
}

// The error and the spread chart from top (spec Q-050, B1, B7), as their SVG frames
// (Lab10StageSvg.razor's HedgeErrorChart and HedgeSpreadChart): each its own pt-2 pr-3 frame with
// its own grid, so unlike measureSmallPair's pair each has its own gutter (its y title's column,
// its own widest label and two column gaps) and its own caption row (captionRow px: the heading's
// mb-1, the row and its gap) even side by side, its plot units high at its own width. From a 768 px
// viewport (wideQuery) the two sit side by side from top, each in its column (the frame's content
// box, (chart + PadRight - ChartGapRem) / 2 - PadRight); below it they stack at the chart width,
// ChartGapRem apart. The box ends at the lower frame's x title. A frame's minChars, if set, is its
// least label column in characters (the error histogram's, B9).
function measureHedgePair(context, chart, fonts, top, units, frames) {
    const rem = tokens.rootPx;
    const columnGap = ColumnGapRem * rem;
    const chartGap = ChartGapRem * rem;
    const titleLine = fonts.title * TitleLeading;
    const tickSpan = XLabelGapRem * rem + fonts.tick * TickLeading;
    const wide = wideQuery.matches;
    const width = wide ? Math.max(0, (chart + PadRight - chartGap) / 2 - PadRight) : chart;
    let frameTop = top;
    const measured = frames.map(({ labels, minChars = 0, captionRow, title }, i) => {
        const left = wide && i > 0 ? width + PadRight + chartGap : 0;
        context.font = `${fonts.tick}px ${tokens.fontMono}`;
        const widest = Math.max(labelColumnPx(labels), minChars * CharRem * rem);
        const { lines: [lines], gutter, w, h } = yTitleColumns(context, fonts, [1], ([lines]) => {
            const gutter = Math.min(titleLine * lines + widest + 2 * columnGap, width / 2);
            const w = width - gutter;
            const h = units * w / ViewBoxWidth;
            return { gutter, w, h, titles: [titleSpans(title, h, tickSpan)] };
        });
        const plot = { x: left + gutter, y: frameTop + PadTop + titleLine + captionRow, w, h, left };
        const bottom = plot.y + h + tickSpan + titleLine;
        if (!wide) {
            frameTop = bottom + chartGap;
        }
        return { plot, captionRow, bottom, yTitle: yTitleColumn(context, fonts, title, h + tickSpan, lines, left) };
    });
    const [second, third] = measured;
    return {
        secondPlot: second.plot,
        thirdPlot: third.plot,
        secondCaptionRow: second.captionRow,
        thirdCaptionRow: third.captionRow,
        height: Math.max(second.bottom, third.bottom),
        yTitles: { secondPlot: second.yTitle, thirdPlot: third.yTitle },
    };
}

// The rows a frame draws into: this kind's three, or in compact mode the stage's plot split into
// the price and the value row; another kind's metrics (a cross-fade) give the price row only.
function hedgeRows(metrics) {
    const { plot } = metrics;
    if (metrics.compact) {
        const gap = plot.h * HedgeCompactGapShare;
        const h = (plot.h - gap) / 2;
        return {
            price: { x: plot.x, y: plot.y, w: plot.w, h },
            value: { x: plot.x, y: plot.y + h + gap, w: plot.w, h },
            delta: null,
        };
    }
    return {
        price: plot,
        value: metrics.hedge ? metrics.valuePlot : null,
        delta: metrics.hedge ? metrics.deltaPlot : null,
    };
}

function drawHedgeFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    if (!metrics.plot) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[HedgeLayout.FlagsIndex];
    if (metrics.disabledBox) {
        // The box of a stage opened Disabled (spec Q-050, B8): only a Disabled frame draws, its
        // text centred in the box.
        if ((flags & HedgeFlagDisabled) !== 0) {
            drawPlotText(context, metrics, { x: 0, y: 0, w: metrics.width, h: metrics.height }, [data.hedgeDisabled], alpha);
        }
        return;
    }

    // The stage box: nothing of this frame is drawn outside it (the cross-kind cross-fade).
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";

    if ((flags & HedgeFlagDisabled) !== 0) {
        // No charts: the disabled text in their place, the box unchanged.
        if (!metrics.compact) {
            drawPlotText(context, metrics, { x: 0, y: PadTop, w: metrics.width, h: Math.max(0, metrics.height - PadTop) },
                [data.hedgeDisabled], alpha);
        }
        context.restore();
        return;
    }

    const maturity = g[HedgeLayout.MaturityIndex];
    const steps = l[HedgeLayout.StepsIndex];
    if (maturity > 0 && steps > 0) {
        const series = hedgeSeries(frame, maturity / steps);
        const rows = hedgeRows(metrics);
        const state = hedgeState(frame);
        drawHedgePrice(context, metrics, rows.price, frame, series, data, alpha);
        if (rows.value) {
            drawHedgeValue(context, metrics, rows.value, frame, series, state, data, alpha);
        }
        if (rows.delta) {
            drawHedgeDelta(context, metrics, rows.delta, frame, series, data, alpha);
        }
        if (!metrics.compact) {
            // The caption row runs from under the heading's mb-1 to the gap above the price row, in
            // this kind's metrics and in the option value and Monte Carlo kinds' alike (a tab
            // switch's cross-fade).
            const rem = tokens.rootPx;
            const captionTop = PadTop + metrics.titleLine + HeadingMarginRem * rem;
            drawHedgeCaption(context, metrics, 0, captionTop, metrics.plot.y - CaptionGapRem * rem - captionTop,
                metrics.chart ?? metrics.width, (flags & HedgeFlagHasCaption) !== 0 ? data.caption : null, alpha);
        }
        if (!metrics.compact && metrics.hedge) {
            drawHedgeError(context, metrics, frame, state, data, alpha);
            drawHedgeSpread(context, metrics, frame, state, data, alpha);
        }
    }

    context.restore();
}

// A frame's path-1 series as drawn: the times of its P points (the grid's steps times dt) and the
// geometry offsets of its four series; none under NoData.
function hedgeSeries(frame, dt) {
    const { g, l } = frame;
    const noData = (l[HedgeLayout.FlagsIndex] & HedgeFlagNoData) !== 0;
    const count = noData ? 0 : Math.max(0, l[HedgeLayout.PointsPerSeriesIndex]);
    const gridAt = l[HedgeLayout.GridOffsetIndex];
    const times = new Array(count);
    for (let i = 0; i < count; i++) {
        times[i] = g[gridAt + i] * dt;
    }
    return {
        count,
        times,
        price: l[HedgeLayout.PriceOffsetIndex],
        modelValue: l[HedgeLayout.ModelValueOffsetIndex],
        portfolio: l[HedgeLayout.PortfolioOffsetIndex],
        delta: l[HedgeLayout.DeltaOffsetIndex],
    };
}

// One series at geometry offset at over the times on map: colour, width in px, dash, with the line
// glow (dark only); with step, a step line that holds each value until the next point. A value that
// is not finite starts a new run.
function strokeHedgeSeries(context, metrics, g, at, times, map, colour, width, dash, step, alpha) {
    const count = times.length;
    if (count < 1 || !(alpha > 0)) {
        return;
    }
    context.globalAlpha = alpha;
    context.strokeStyle = colour;
    context.lineWidth = width;
    context.setLineDash(dash);
    const glowing = glow(context, metrics, colour, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.beginPath();
    let open = false;
    let previous = NaN;
    for (let i = 0; i < count; i++) {
        const value = g[at + i];
        if (!Number.isFinite(value) || !Number.isFinite(times[i])) {
            open = false;
            continue;
        }
        const x = map.X(times[i]);
        const y = map.Y(value);
        if (!open) {
            context.moveTo(x, y);
            open = true;
        } else {
            if (step) {
                context.lineTo(x, previous);
            }
            context.lineTo(x, y);
        }
        previous = y;
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// A row's map over [0, T] and [yMin, yMax], or null when either range is empty.
function hedgeRowMap(row, maturity, yMin, yMax) {
    return row && row.w > 0 && row.h > 0 && maturity > 0 && yMax > yMin ? clampedMap(row, 0, maturity, yMin, yMax) : null;
}

// Clips to a plot inflated by PlotClipPx: data beyond the axes is cut at the plot's edge.
function clipToPlot(context, plot) {
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
}

// A row's grid, axes and y title: x ticks over the time axis, with labels and the x title only when
// labelled (the delta row), y the row's end labels.
function drawHedgeRowAxes(context, metrics, map, yEnds, yTicks, key, yText, xTitle, labelled, maturity, alpha) {
    const xTicks = ticks(0, maturity, 8);
    const yTitle = yTitleOf(context, metrics, key, yText);
    const xEnds = labelled ? endLabels(xTicks, 0, maturity, false, false) : { ticks: [], texts: [], low: false, high: false };
    drawPlotAxes(context, metrics, map, xEnds.ticks, yEnds.ticks, labelled ? xTitle : "", yTitle.lines, alpha, yTitle.left,
        { x: xEnds, y: yEnds });
}

// The price row: heading and P pill, grid, strike line, path 1, date ticks, axes and the strike's
// label. Its heading row sits above the caption row.
function drawHedgePrice(context, metrics, row, frame, series, data, alpha) {
    const { g, l } = frame;
    const maturity = g[HedgeLayout.MaturityIndex];
    const yMin = g[HedgeLayout.PriceYMinIndex];
    const yMax = g[HedgeLayout.PriceYMaxIndex];
    const map = hedgeRowMap(row, maturity, yMin, yMax);
    if (!map) {
        return;
    }
    const { compact } = metrics;
    const plotMetrics = { ...metrics, scale: row.w / ViewBoxWidth };
    const yTicks = ticks(yMin, yMax, HedgeRowYTicks);
    if (!compact) {
        drawHedgeHeading(context, metrics, 0, PadTop + metrics.titleLine, data.hedgePriceHeading,
            { letter: HedgeLetterP, colour: tokens.measureP }, alpha);
        drawGrid(context, row, ticks(0, maturity, 8), yTicks, map.X, map.Y, [], alpha);
    }

    const strike = g[HedgeLayout.StrikeIndex];
    context.save();
    clipToPlot(context, row);
    if (Number.isFinite(strike)) {
        strokeLevel(context, plotMetrics, map, strike, tokens.textMuted, HedgeStrikePx, [], "butt", alpha, false);
    }
    strokeHedgeSeries(context, plotMetrics, g, series.price, series.times, map, tokens.highlight, tokens.strokeLine, [], false, alpha);
    context.restore();
    if (compact) {
        return;
    }

    // The rebalancing dates up to the prefix, 1px ticks rising from the time axis.
    const dateCount = (l[HedgeLayout.FlagsIndex] & HedgeFlagNoData) !== 0 ? 0 : l[HedgeLayout.DateCountIndex];
    if (dateCount > 0) {
        const datesAt = l[HedgeLayout.DatesOffsetIndex];
        const dt = maturity / l[HedgeLayout.StepsIndex];
        const bottom = row.y + row.h;
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = HedgeDateTickPx;
        context.setLineDash([]);
        context.beginPath();
        for (let d = 0; d < dateCount; d++) {
            const t = g[datesAt + d] * dt;
            if (!(t >= 0 && t <= maturity)) {
                continue;
            }
            const x = crisp(map.X(t));
            context.moveTo(x, bottom);
            context.lineTo(x, bottom - HedgeDateTickLengthPx);
        }
        context.stroke();
    }

    const yEnds = endLabels(yTicks, yMin, yMax, false, false);
    drawHedgeRowAxes(context, plotMetrics, map, yEnds, yTicks, "plot", data.hedgePriceAxisY, null, false, maturity, alpha);
    if (Number.isFinite(strike) && strike >= yMin && strike <= yMax) {
        drawEndLabels(context, metrics, map, [{ text: data.labelStrike, y: strike, color: tokens.textMuted }], alpha);
    }
}

// The value row: heading, grid, the model value dashed theory and the hedge value in the empirical
// role, at k = n the gap at T labelled "e", axes and the two lines' labels with their pills.
function drawHedgeValue(context, metrics, row, frame, series, state, data, alpha) {
    const { g } = frame;
    const maturity = g[HedgeLayout.MaturityIndex];
    const yMin = g[HedgeLayout.ValueYMinIndex];
    const yMax = g[HedgeLayout.ValueYMaxIndex];
    const map = hedgeRowMap(row, maturity, yMin, yMax);
    if (!map) {
        return;
    }
    const { compact } = metrics;
    const plotMetrics = { ...metrics, scale: row.w / ViewBoxWidth };
    const yTicks = ticks(yMin, yMax, HedgeRowYTicks);
    if (!compact) {
        drawHedgeHeading(context, metrics, 0, row.y - HeadingMarginRem * tokens.rootPx, data.hedgeValueHeading, null, alpha);
        drawGrid(context, row, ticks(0, maturity, 8), yTicks, map.X, map.Y, [], alpha);
    }

    const lastAt = series.count - 1;
    const portfolio = lastAt >= 0 ? g[series.portfolio + lastAt] : NaN;
    const modelValue = lastAt >= 0 ? g[series.modelValue + lastAt] : NaN;
    context.save();
    clipToPlot(context, row);
    strokeHedgeSeries(context, plotMetrics, g, series.modelValue, series.times, map, tokens.theory, tokens.strokeLine, [8, 5], false, alpha);
    strokeHedgeSeries(context, plotMetrics, g, series.portfolio, series.times, map, tokens.empirical, tokens.strokeLine, [], false, alpha);
    const gapShown = !compact && state.atMaturity && Number.isFinite(portfolio) && Number.isFinite(modelValue);
    if (gapShown) {
        const x = map.X(maturity) - HedgeGapPx;
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.text;
        context.lineWidth = HedgeGapPx;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(x, map.Y(portfolio));
        context.lineTo(x, map.Y(modelValue));
        context.stroke();
    }
    context.restore();
    if (compact) {
        return;
    }

    const yEnds = endLabels(yTicks, yMin, yMax, false, false);
    drawHedgeRowAxes(context, plotMetrics, map, yEnds, yTicks, "valuePlot", data.hedgeValueAxisY, null, false, maturity, alpha);
    drawHedgeLineLabels(context, metrics, map, [
        { text: data.hedgeLabelPortfolio, y: portfolio, color: tokens.empirical, pill: { letter: HedgeLetterP, colour: tokens.measureP } },
        { text: data.hedgeLabelModelValue, y: modelValue, color: tokens.theory, pill: { letter: HedgeLetterQ, colour: tokens.measureQ } },
    ], alpha);
    if (gapShown && data.hedgeLabelError) {
        // The gap's label left of it, at its middle, on a surface backing.
        const y = map.Y((portfolio + modelValue) / 2);
        if (y >= row.y && y <= row.y + row.h) {
            const gap = ColumnGapRem * tokens.rootPx;
            const right = map.X(maturity) - HedgeGapPx - gap / 2;
            context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
            const width = context.measureText(data.hedgeLabelError).width;
            context.globalAlpha = alpha * 0.85;
            context.fillStyle = tokens.surface;
            context.fillRect(right - width - 2, y - metrics.captionLine / 2, width + 4, metrics.captionLine);
            context.globalAlpha = alpha;
            context.fillStyle = tokens.text;
            context.textAlign = "end";
            context.textBaseline = "middle";
            context.fillText(data.hedgeLabelError, right, y);
            context.textBaseline = "alphabetic";
        }
    }
}

// The delta row: heading, grid, the delta step line and the axes with the time axis's labels and
// title.
function drawHedgeDelta(context, metrics, row, frame, series, data, alpha) {
    const { g } = frame;
    const maturity = g[HedgeLayout.MaturityIndex];
    const yMin = g[HedgeLayout.DeltaYMinIndex];
    const yMax = g[HedgeLayout.DeltaYMaxIndex];
    const map = hedgeRowMap(row, maturity, yMin, yMax);
    if (!map) {
        return;
    }
    const plotMetrics = { ...metrics, scale: row.w / ViewBoxWidth };
    const yTicks = ticks(yMin, yMax, HedgeDeltaYTicks);
    drawHedgeHeading(context, metrics, 0, row.y - HeadingMarginRem * tokens.rootPx, data.hedgeDeltaHeading, null, alpha);
    drawGrid(context, row, ticks(0, maturity, 8), yTicks, map.X, map.Y, [], alpha);

    context.save();
    clipToPlot(context, row);
    strokeHedgeSeries(context, plotMetrics, g, series.delta, series.times, map, tokens.empirical, tokens.strokeLine, [], true, alpha);
    context.restore();

    const yEnds = endLabels(yTicks, yMin, yMax, false, false);
    drawHedgeRowAxes(context, plotMetrics, map, yEnds, yTicks, "deltaPlot", data.hedgeDeltaAxisY, data.hedgeTimeAxisX, true, maturity, alpha);
}

// The hedge error histogram: heading and P pill, caption, the 40 bars (not under NoData), the line
// at 0, the axes and the counters.
function drawHedgeError(context, metrics, frame, state, data, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[HedgeLayout.ErrorXMinIndex];
    const xMax = g[HedgeLayout.ErrorXMaxIndex];
    const yMax = g[HedgeLayout.ErrorYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > 0)) {
        return;
    }

    const noData = (l[HedgeLayout.FlagsIndex] & HedgeFlagNoData) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(0, yMax, 5).filter((tick) => tick > 0);
    const headingBottom = plot.y - metrics.secondCaptionRow;
    drawHedgeHeading(context, metrics, plot.left ?? 0, headingBottom, data.hedgeErrorHeading,
        { letter: HedgeLetterP, colour: tokens.measureP }, alpha);
    drawSmallCaption(context, metrics, plot, metrics.secondCaptionRow, hedgeErrorCaption(data, state.atMaturity, state.time), alpha);

    const bars = [];
    if (!noData) {
        const barsAt = l[HedgeLayout.ErrorBarsOffsetIndex];
        for (let b = 0; b < HedgeLayout.BarCount; b++) {
            const bar = barsAt + HedgeLayout.BarStride * b;
            bars.push([g[bar], g[bar + 1], g[bar + 2]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    clipToPlot(context, plot);
    paintBars(context, plotMetrics, rects, alpha);
    if (xMin <= 0 && xMax >= 0) {
        const x = crisp(map.X(0));
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = 1;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(x, plot.y);
        context.lineTo(x, plot.y + plot.h);
        context.stroke();
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.hedgeErrorAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, 0, yMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.hedgeErrorAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (!noData) {
        drawWalksCounters(context, metrics, plot, l[HedgeLayout.ErrorBelowIndex], l[HedgeLayout.ErrorAboveIndex], data, alpha);
    }
}

// The spread against rebalances on log-log axes: heading, caption by state, grid, the reference
// c / sqrt(x) over [1, n] dashed theory and its label, the four markers (not under NoData; a NaN or
// non-positive spread not drawn, one beyond the y axis on the edge with the off-scale chevron), axes.
function drawHedgeSpread(context, metrics, frame, state, data, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const xMin = 1;
    const xMax = l[HedgeLayout.StepsIndex];
    const yMin = g[HedgeLayout.SpreadYMinIndex];
    const yMax = g[HedgeLayout.SpreadYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMin > 0) || !(yMax > yMin)) {
        return;
    }

    const noData = (l[HedgeLayout.FlagsIndex] & HedgeFlagNoData) !== 0;
    const scale = plot.w / ViewBoxWidth;
    const plotMetrics = { ...metrics, scale };
    const height = plot.h / scale;
    const logXMin = Math.log10(xMin);
    const logXSpan = Math.log10(xMax) - logXMin;
    const logYMin = Math.log10(yMin);
    const logYSpan = Math.log10(yMax) - logYMin;
    const map = {
        plot,
        X: (x) => plot.x + clampView((Math.log10(x) - logXMin) / logXSpan * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (y) => plot.y + clampView(height - (Math.log10(y) - logYMin) / logYSpan * height, height) * scale,
    };
    const xTicks = logTicks(xMin, xMax);
    const yTicks = logTicks(yMin, yMax);
    drawHedgeHeading(context, metrics, plot.left ?? 0, plot.y - metrics.thirdCaptionRow, data.hedgeSpreadHeading, null, alpha);
    drawSmallCaption(context, metrics, plot, metrics.thirdCaptionRow, hedgeSpreadCaption(data, state.spreadState, state.time), alpha);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    const c = g[HedgeLayout.ReferenceConstantIndex];
    const referenceShown = c > 0;
    context.save();
    clipToPlot(context, plot);
    if (referenceShown) {
        strokeTheoryLine(context, plotMetrics, [map.X(xMin), map.Y(c / Math.sqrt(xMin)), map.X(xMax), map.Y(c / Math.sqrt(xMax))], alpha);
    }
    context.restore();
    if (!noData) {
        drawHedgeSpreadMarkers(context, frame, map, xMin, xMax, yMin, yMax, alpha);
    }

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.hedgeSpreadAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, true, true), y: endLabels(yTicks, yMin, yMax, true, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.hedgeSpreadAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (referenceShown) {
        drawEndLabels(context, metrics, map, [{ text: data.hedgeLabelReference, y: c / Math.sqrt(xMax), color: tokens.theory }], alpha);
    }
}

// The four frequencies' markers, the others first in the empirical role, then the selected one
// (layout [4]) larger in the highlight role on top. The rebalances are kept inside [xMin, xMax]; a
// spread beyond [yMin, yMax] puts the marker whole on the nearest edge with LAB07's open chevron
// (DEC-166) pointing out of the plot.
function drawHedgeSpreadMarkers(context, frame, map, xMin, xMax, yMin, yMax, alpha) {
    const { g, l } = frame;
    const at = l[HedgeLayout.SpreadOffsetIndex];
    const selected = l[HedgeLayout.RebalancingIndex];
    const { plot } = map;
    const order = [];
    for (let f = 0; f < HedgeLayout.SpreadPointCount; f++) {
        if (f !== selected) {
            order.push(f);
        }
    }
    if (selected >= 0 && selected < HedgeLayout.SpreadPointCount) {
        order.push(selected);
    }

    for (const f of order) {
        const rebalances = g[at + HedgeLayout.SpreadStride * f];
        const sd = g[at + HedgeLayout.SpreadStride * f + 1];
        if (!(rebalances > 0) || !(sd > 0) || !Number.isFinite(sd)) {
            continue;
        }
        const highlight = f === selected;
        const px = highlight ? HedgeMarkerSelectedPx : HedgeMarkerPx;
        const colour = highlight ? tokens.highlight : tokens.empirical;
        const radius = px / 2;
        const x = map.X(Math.min(Math.max(rebalances, xMin), xMax));
        const side = sd > yMax ? -1 : sd < yMin ? 1 : 0;
        const y = side === -1 ? plot.y + radius : side === 1 ? plot.y + plot.h - radius : map.Y(sd);
        context.globalAlpha = alpha;
        context.fillStyle = colour;
        context.strokeStyle = tokens.surface;
        context.lineWidth = 1;
        context.beginPath();
        context.arc(x, y, radius, 0, Math.PI * 2);
        context.fill();
        context.stroke();
        if (side !== 0) {
            const tip = y - side * (radius + HedgeChevronGapPx);
            context.strokeStyle = colour;
            context.lineWidth = HedgeChevronStrokePx;
            context.setLineDash([]);
            context.beginPath();
            context.moveTo(x - HedgeChevronArmPx, tip + side * HedgeChevronArmPx);
            context.lineTo(x, tip);
            context.lineTo(x + HedgeChevronArmPx, tip + side * HedgeChevronArmPx);
            context.stroke();
        }
    }
}

// The lines' labels inside a row at its right edge minus one column gap, each just above its line
// and kept apart by spread() (drawEndLabels' rule), on a surface backing, each with its pill after
// the text. labels: { text, y, color, pill }; one whose text or y is missing, or whose line is off
// the axis, is not drawn.
function drawHedgeLineLabels(context, metrics, map, labels, alpha) {
    const { plot } = map;
    const shown = labels.filter((label) => label.text && Number.isFinite(label.y)
        && map.Y(label.y) >= plot.y - 0.5 && map.Y(label.y) <= plot.y + plot.h + 0.5);
    if (shown.length === 0) {
        return;
    }
    const { captionSize, captionLine } = metrics;
    const gap = ColumnGapRem * tokens.rootPx;
    const tops = spread(shown.map((label) => map.Y(label.y) - plot.y - captionLine), Math.max(0, plot.h - captionLine), captionLine);
    const right = plot.x + plot.w - gap;
    shown.forEach((label, i) => {
        const top = plot.y + tops[i];
        context.font = `500 ${captionSize}px ${tokens.fontSans}`;
        const pillWidth = Math.max(captionLine, context.measureText(label.pill.letter).width + gap / 2);
        const textRight = right - pillWidth - gap / 2;
        context.font = `${captionSize}px ${tokens.fontSans}`;
        const width = context.measureText(label.text).width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(textRight - width - 2, top, right - textRight + width + 4, captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = label.color;
        context.textAlign = "end";
        context.textBaseline = "middle";
        context.fillText(label.text, textRight, top + captionLine / 2);
        context.textBaseline = "alphabetic";
        drawMeasurePill(context, textRight + gap / 2, top, label.pill.letter, label.pill.colour, tokens);
    });
}

// A caption in its row from (left, top), rowHeight high (drawCaptionInRow), wrapped at maxWidth and
// clipped to the row: during a cross-fade each frame draws its own caption in the target's row
// (spec Q-050, B1).
function drawHedgeCaption(context, metrics, left, top, rowHeight, maxWidth, text, alpha) {
    if (!text) {
        return;
    }
    context.save();
    context.beginPath();
    context.rect(left, top, maxWidth, Math.max(0, rowHeight));
    context.clip();
    drawCaptionInRow(context, metrics, left, top, maxWidth, text, alpha);
    context.restore();
}

// A small chart's caption in its row: under its heading's mb-1, above its gap, captionRow being the
// three (measureHedgePair's caption row), wrapped at its SVG frame's content width.
function drawSmallCaption(context, metrics, plot, captionRow, text, alpha) {
    const rem = tokens.rootPx;
    const left = plot.left ?? 0;
    drawHedgeCaption(context, metrics, left, plot.y - captionRow + HeadingMarginRem * rem,
        captionRow - (HeadingMarginRem + CaptionGapRem) * rem, plot.x + plot.w - left, text, alpha);
}

// A chart's heading in its row, whose bottom is rowBottom, from left, and, when given, FIN-03's
// pill one column gap after it, centred on the row.
function drawHedgeHeading(context, metrics, left, rowBottom, text, pill, alpha) {
    if (!text) {
        return;
    }
    drawHeading(context, metrics, { left, y: rowBottom }, text, alpha);
    if (!pill) {
        return;
    }
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = left + context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - (metrics.titleLine + metrics.captionLine) / 2, pill.letter, pill.colour, tokens);
}

export default {
    kinds: [KindHedge],
    sameShape: sameShapeHedge,
    between: betweenHedge,
    measure: measureHedge,
    draw: drawHedgeFrame,
};
