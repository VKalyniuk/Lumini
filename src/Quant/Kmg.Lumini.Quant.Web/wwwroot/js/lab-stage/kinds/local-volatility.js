// The lab stage module of the local volatility kind (LAB11, spec Q-038, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindLocalVolatility, ViewBoxWidth, ViewBoxHeight, PadTop, TickLength, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf, drawPlotAxes,
    linearMap, clampedMap, drawHeading, drawMeasurePill, drawEndLabels, glow, noGlow, crisp, ticks,
    plain, plainProse, labelColumnPx, wrapCaption, drawCaptionInRow, captionRowPx, CaptionGapRem, HeadingMarginRem,
    heatRamp, heatColor,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The local volatility kind (LAB11, spec Q-038, Stage module: layout v13, The heatmap, The slice
// chart). Top to bottom: the heading row - the selected surface's heading and, on Prices and
// Implied (flag bit 1), FIN-03's Q pill after it -, HeadingMarginRem, the caption row (spec Q-050,
// B1, B3; DEC-426: as tall as the lines the caption shown - the hatched cells' count when flag bit
// 2 is set - wraps to across the chart width, at least CaptionRowRem, then CaptionGapRem; no
// progress, so the shown caption is the only reachable one), the heatmap with its colour-scale bar
// to the right and its x labels' row and title, ChartGapRem, the slice chart's heading row (heading
// with T* and the Q pill) and HeadingMarginRem, the slice plot at layout [17] viewBox units with its
// x labels' row and title.
// The heatmap and the slice share one y-title column; the slice runs the full width.
//
// The heatmap: x "Strike K" over [KMin, KMax], ticks every 25; y "Maturity T (years)" over [TMin,
// TMax], upward, ticks every 0.5; one rectangle per quote cell (m, q) over K_q +- half a strike step
// (clipped to the axis) and T_m +- half a maturity step, coloured on the nine-stop heat ramp
// (tokens.heat, linear between stops) over [ScaleMin, ScaleMax], a value beyond taking the end
// colour. A cell that is not a number is hatched: surface under 45 degree text-muted lines, 1px
// every 4px, never coloured. The scale bar shows the ramp with the packed scale ticks; with flag
// bit 3 (bit 4) the low (top) end tick reads data-at-most (data-at-least). The T* marker is a 1.5px
// highlight line across the heatmap at geometry [6], labelled at its right. NoData (flag bit 0)
// draws no cells, no slice dots and no implied line.
//
// The slice: x "Strike K" over [KMin, KMax]; y "Volatility (%)" over [SliceYMin, SliceYMax]; the
// true local volatility dashed in the theory role over 241 points, the implied volatility as a
// solid highlight line through the defined quote strikes (gaps where not a number), the recovered
// local volatility as empirical dots at the quote strikes and, where it is not a number, a short
// text-muted tick on the x axis. Everything is cut at the plot edge; the end labels never overlap
// (drawEndLabels).
//
// A compact stage (a card) draws the selected heatmap's cells and hatch only: no scale, axes,
// headings, marker, slice or tooltip.
//
// Pointer (core's pointer hook): over a heatmap cell, a tooltip pinned above-right of the cell,
// corner to corner, flipped at the canvas edge, never over the cell or the pointer; the hit test
// prefers the tooltip, so it is hoverable and keeps its cell. Its first line is
// data-tip-position ({0} T_m to 2 decimals, {1} K_q to 1), its second data-tip-value-{surface} with
// the value ({0}: percent to 2 decimals, a price to 4) or, for a hatched cell,
// data-tip-status-{status} (1..5 an invalid recovered cell, 255 an undefined implied one).
//
// The units: every packed value is the engine's - volatilities and errors as fractions, prices as
// they are; the module shows volatilities and errors (surfaces 0, 2, 3, 4 and the slice) in
// percent and prices as they are.
//
// The words are the canvas's data attributes (Text/Lab11Text): data-heading-{surface},
// data-scale-title-{surface}, data-tip-value-{surface} and data-tip-status-{status} by number, and
// data-heatmap-axis-x, data-heatmap-axis-y, data-caption-invalid, data-caption-undefined ({0} the
// count), data-at-most, data-at-least ({0} the tick), data-marker ({0} T*), data-tip-position,
// data-slice-heading ({0} T*), data-slice-axis-x, data-slice-axis-y, data-slice-true-local,
// data-slice-implied and data-slice-recovered.
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header ([6] and [11] are the work items, [10] the tag):
//   [2] QuoteStrikeCount     Q (51)          [3] QuoteMaturityCount   M (50)
//   [4] Surface              0 local, 1 price, 2 implied, 3 recovered, 4 error
//   [5] SliceRow             m, the slice's quote maturity index
//   [7] InvalidCount         the selected surface's hatched cells   [8] SubstitutedCount
//   [9] CellsOffset          (= GeometryHeaderLength, 10; M x Q, maturity-major, NaN hatched)
//   [12] StatusOffset        (M x Q status codes)   [13] SliceOffset (Q x 3: true local, implied,
//                            recovered; NaN a gap)  [14] SliceCurveOffset (241)
//   [15] ScaleTickCount      [16] ScaleTickOffset   the colour scale's ticks, ascending
//   [17] SlicePlotHeight     viewBox units, relative to the slice's width (800); 0 in compact mode
//   [23] Flags               bit 0 NoData, bit 1 MeasureQ, bit 2 HasCaption, bit 3 BelowScale,
//                            bit 4 AboveScale
// geometry (Float64Array), in data units:
//   [0] KMin (25) [1] KMax (250) [2] TMin (0) [3] TMax (2) [4] ScaleMin [5] ScaleMax
//   [6] T* (snapped) [7] SliceYMin [8] SliceYMax [9] reserved      (GeometryHeaderLength = 10)
//   CellsOffset + mQ + q: cell (m, q); StatusOffset + mQ + q: its status (255 undefined implied);
//   SliceOffset + 3q + 0..2: strike q's true local, implied, recovered; SliceCurveOffset + j: the
//   true local volatility at KMin + j (KMax - KMin) / 240; ScaleTickOffset + t: scale tick t.
//   K_q = KMin + q (KMax - KMin) / (Q - 1); T_m = TMin + (m + 0.5) (TMax - TMin) / M.

// The local volatility kind's own entries (LAB11).
const LocalVolatilityLayout = Object.freeze({
    QuoteStrikeCountIndex: 2,
    QuoteMaturityCountIndex: 3,
    SurfaceIndex: 4,
    SliceRowIndex: 5,
    InvalidCountIndex: 7,
    SubstitutedCountIndex: 8,
    CellsOffsetIndex: 9,
    StatusOffsetIndex: 12,
    SliceOffsetIndex: 13,
    SliceCurveOffsetIndex: 14,
    ScaleTickCountIndex: 15,
    ScaleTickOffsetIndex: 16,
    SlicePlotHeightIndex: 17,
    FlagsIndex: 23,
    StrikeMinIndex: 0,
    StrikeMaxIndex: 1,
    MaturityMinIndex: 2,
    MaturityMaxIndex: 3,
    ScaleMinIndex: 4,
    ScaleMaxIndex: 5,
    SliceMaturityIndex: 6,
    SliceYMinIndex: 7,
    SliceYMaxIndex: 8,
    GeometryHeaderLength: 10,
    SliceStride: 3,
    SliceCurvePointCount: 241,
});

// The local volatility kind's Flags (layout [23]).
const LocalVolatilityFlagNoData = 1;
const LocalVolatilityFlagMeasureQ = 2;
const LocalVolatilityFlagHasCaption = 4;
const LocalVolatilityFlagBelowScale = 8;
const LocalVolatilityFlagAboveScale = 16;

// Lab11Surface (layout [4]): Prices are shown as they are, every other surface in percent; the
// implied surface's hatched cells are undefined, the others' invalid.
const SurfacePrice = 1;
const SurfaceImplied = 2;

// FIN-03's letter on the pills: the price and implied surfaces and the slice are under Q.
const MeasureLetter = "Q";

// The heatmap's tick steps, strike and maturity; its plot's least height in rem (so the scale's
// title fits beside it on a phone); the scale bar's width and the hatch's line width and period
// in px; the marker's width in px.
const StrikeTickStep = 25;
const MaturityTickStep = 0.5;
const HeatmapMinPlotRem = 8;
const ScaleBarPx = 12;
const HatchLinePx = 1;
const HatchPeriodPx = 4;
const MarkerPx = 1.5;

// The slice's recovered dots' diameter and surface outline, and the invalid strikes' tick length,
// in px.
const DotPx = 6;
const DotOutlinePx = 1.5;
const InvalidTickPx = 6;

// The tooltip's padding in rem and its cell outline in px.
const TooltipPadXRem = 0.5;
const TooltipPadYRem = 0.25;
const TooltipCellOutlinePx = 1.5;

// Decimals: T* and a cell's maturity, a cell's strike, a percent value, a price.
const MaturityDecimals = 2;
const StrikeDecimals = 1;
const PercentDecimals = 2;
const PriceDecimals = 4;

// The status of an undefined implied cell (StageLayout.LocalVolatilityStatusUndefined).
const StatusUndefined = 255;

// The local volatility kind (spec Q-038, Tweens): a morph needs the same surface and counts.
function sameShapeLocalVolatility(a, b) {
    const L = LocalVolatilityLayout;
    return a.l[L.SurfaceIndex] === b.l[L.SurfaceIndex]
        && a.l[L.QuoteStrikeCountIndex] === b.l[L.QuoteStrikeCountIndex]
        && a.l[L.QuoteMaturityCountIndex] === b.l[L.QuoteMaturityCountIndex];
}

// The frame between from and to (spec Q-038, Tweens): at each frame's own offsets it moves the
// geometry header, the cell values where both frames hold a number, the slice and its curve; the
// statuses, the cells that are not a number in either frame, the scale ticks (round values) and the
// flags are the target's.
function betweenLocalVolatility(from, to, e) {
    const L = LocalVolatilityLayout;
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
    for (let i = 0; i < L.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const strikes = tl[L.QuoteStrikeCountIndex];
    block(L.CellsOffsetIndex, strikes * tl[L.QuoteMaturityCountIndex]);
    block(L.SliceOffsetIndex, L.SliceStride * strikes);
    block(L.SliceCurveOffsetIndex, L.SliceCurvePointCount);
    return { g, l: tl };
}

// The factor from a surface's packed values to the values shown: 1 for prices, 100 (percent) else.
function displayFactor(surface) {
    return surface === SurfacePrice ? 1 : 100;
}

// template with {0}, {1}, ... replaced by values; "" for no template.
function fill(template, ...values) {
    return (template ?? "").replace(/\{(\d)\}/g, (match, i) => values[Number(i)] ?? match);
}

// value to decimals in fixed notation, the minus sign U+2212.
function fixed(value, decimals) {
    const text = Math.abs(value).toFixed(decimals);
    return value < 0 && Number(text) !== 0 ? "−" + text : text;
}

// Whether v lies in [min, max].
function within(v, min, max) {
    return Number.isFinite(v) && v >= min && v <= max;
}

// The multiples of step inside [min, max], ascending.
function stepTicks(min, max, step) {
    if (!(max > min) || !(step > 0)) {
        return [];
    }
    const values = [];
    for (let i = Math.ceil(min / step - 1e-9); i * step <= max + 1e-9; i++) {
        values.push(Number((i * step).toFixed(6)));
    }
    return values;
}

// The heatmap's axes from a frame's header and layout: the ranges, the counts and the half cells.
function heatAxes(frame) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const kMin = g[L.StrikeMinIndex];
    const kMax = g[L.StrikeMaxIndex];
    const tMin = g[L.MaturityMinIndex];
    const tMax = g[L.MaturityMaxIndex];
    const strikes = l[L.QuoteStrikeCountIndex];
    const maturities = l[L.QuoteMaturityCountIndex];
    return {
        kMin,
        kMax,
        tMin,
        tMax,
        strikes,
        maturities,
        strikeAt: (q) => kMin + (q * (kMax - kMin)) / Math.max(1, strikes - 1),
        maturityAt: (m) => tMin + ((m + 0.5) * (tMax - tMin)) / Math.max(1, maturities),
        halfStrike: (kMax - kMin) / Math.max(1, strikes - 1) / 2,
        halfMaturity: (tMax - tMin) / Math.max(1, maturities) / 2,
    };
}

// The slice's y labels: ticks over the range in percent, at their fraction positions.
function sliceYAxis(g) {
    const L = LocalVolatilityLayout;
    const yMin = g[L.SliceYMinIndex];
    const yMax = g[L.SliceYMaxIndex];
    const percents = ticks(yMin * 100, yMax * 100, 5);
    return { ticks: percents.map((v) => v / 100), texts: percents.map(plain), low: false, high: false };
}

// The colour scale's ticks and their labels; the end labels in their "at most" / "at least" form
// when flagged, or both forms (always) for measuring (spec Q-050, B4). One label takes the "at
// least" form only when it has not taken the "at most" one, as the SVG's else-if
// (Lab11ChartModel.ScaleLabelColumnChars).
function scaleTicks(frame, data, both) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const count = Math.max(0, l[L.ScaleTickCountIndex]);
    const at = l[L.ScaleTickOffsetIndex];
    const factor = displayFactor(l[L.SurfaceIndex]);
    const flags = l[L.FlagsIndex];
    const values = [];
    const texts = [];
    for (let t = 0; t < count; t++) {
        const value = g[at + t];
        if (!Number.isFinite(value)) {
            continue;
        }
        values.push(value);
        texts.push(plain(Number((value * factor).toPrecision(12))));
    }
    const last = texts.length - 1;
    const low = both || (flags & LocalVolatilityFlagBelowScale) !== 0;
    if (last >= 0 && low) {
        texts[0] = fill(data.atMost, texts[0]) || texts[0];
    }
    if ((last > 0 || (last === 0 && !low)) && (both || (flags & LocalVolatilityFlagAboveScale) !== 0)) {
        texts[last] = fill(data.atLeast, texts[last]) || texts[last];
    }
    return { values, texts };
}

// The local volatility kind's box (spec Q-038, Stage module), reused while the target frame, the
// width, the fonts and the canvas's words are unchanged - every hover repaint and every frame of a
// tween after its first.
function measureLocalVolatility(stage, width, chart, fonts) {
    const key = [width, chart, fonts.tick, fonts.title, tokens.rootPx, tokens.captionRem, tokens.fontSans, tokens.fontMono]
        .concat(Object.values(stage.canvas.dataset)).join("\u0001");
    const last = stage.localVolatilityBox;
    if (last && last.target === stage.target && last.key === key) {
        return last.metrics;
    }

    const metrics = measureLocalVolatilityBox(stage, width, chart, fonts);
    stage.localVolatilityBox = { target: stage.target, key, metrics };
    return metrics;
}

function measureLocalVolatilityBox(stage, width, chart, fonts) {
    const L = LocalVolatilityLayout;
    const context = stage.context;
    const frame = stage.target;
    const { g, l } = frame;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const gap = ColumnGapRem * rem;
    const data = stage.canvas.dataset;
    const axes = heatAxes(frame);
    const units = Math.max(0, l[L.SlicePlotHeightIndex]);

    // The caption row (spec Q-050, B1, B3): the lines the caption shown wraps to across the chart
    // width, as the SVG's col-span-5 min-h-5 row; an empty row is CaptionRowRem.
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const caption = captionOf(frame, data);
    const captionTop = PadTop + titleLine + HeadingMarginRem * rem;
    const captionRow = captionRowPx(caption ? wrapCaption(context, caption, chart).length : 0, captionLine);

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const yLabels = stepTicks(axes.tMin, axes.tMax, MaturityTickStep).map(plain).concat(units > 0 ? sliceYAxis(g).texts : []);
    const widest = labelColumnPx(yLabels);
    const scaleWidest = labelColumnPx(scaleTicks(frame, data, true).texts);
    // The scale column right of the heatmap: a gap, the bar, a gap (the SVG's gap-2; the ticks
    // inside it), the labels, a gap and the scale's title, one line read upwards (spec Q-050, B5).
    const scaleColumn = gap + ScaleBarPx + gap + scaleWidest + gap + titleLine;

    const { lines: [lines], heat, slice } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * gap, chart / 2);
        const heatWidth = Math.max(0, chart - gutter - scaleColumn);
        const heatHeight = Math.max(ViewBoxHeight * heatWidth / ViewBoxWidth, HeatmapMinPlotRem * rem);
        const heat = { x: gutter, y: captionTop + captionRow + CaptionGapRem * rem, w: heatWidth, h: heatHeight, left: 0 };
        const sliceWidth = Math.max(0, chart - gutter);
        const sliceTop = heat.y + heat.h + under + ChartGapRem * rem + PadTop + titleLine + HeadingMarginRem * rem;
        const slice = { x: gutter, y: sliceTop, w: sliceWidth, h: units * sliceWidth / ViewBoxWidth, left: 0 };
        return {
            heat,
            slice,
            titles: [titleSpans(data.heatmapAxisY, heat.h, tickSpan).concat(titleSpans(data.sliceAxisY, slice.h, tickSpan))],
        };
    });

    return {
        compact: false,
        localVolatility: true,
        width,
        height: slice.h > 0 ? slice.y + slice.h + under : heat.y + heat.h + under,
        plot: heat,
        slicePlot: slice.h > 0 ? slice : null,
        scaleBar: { x: heat.x + heat.w + gap, y: heat.y, w: ScaleBarPx, h: heat.h },
        scaleTitleX: heat.x + heat.w + scaleColumn - titleLine / 2,
        scale: heat.w / ViewBoxWidth,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        chart,
        captionTop,
        captionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.heatmapAxisY, heat.h + tickSpan, lines, 0),
            slicePlot: slice.h > 0 ? yTitleColumn(context, fonts, data.sliceAxisY, slice.h + tickSpan, lines, 0) : null,
        },
    };
}

function drawLocalVolatilityFrame(context, metrics, frame, alpha, canvas) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const axes = heatAxes(frame);
    if (!plot || !(axes.kMax > axes.kMin) || !(axes.tMax > axes.tMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[L.FlagsIndex];
    const noData = (flags & LocalVolatilityFlagNoData) !== 0;
    const surface = l[L.SurfaceIndex];
    const map = linearMap(plot, axes.kMin, axes.kMax, axes.tMin, axes.tMax);

    // The stage box: nothing of this frame is drawn outside it.
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!noData) {
        drawCells(context, frame, axes, map, alpha);
    }

    if (!compact && metrics.localVolatility) {
        const yTitle = yTitleOf(context, metrics, "plot", data.heatmapAxisY);
        drawPlotAxes(context, metrics, map, stepTicks(axes.kMin, axes.kMax, StrikeTickStep),
            stepTicks(axes.tMin, axes.tMax, MaturityTickStep), data.heatmapAxisX, yTitle.lines, alpha, yTitle.left);
        drawMarker(context, metrics, map, g[L.SliceMaturityIndex], axes, data, alpha);
        drawPilledHeading(context, metrics, PadTop + metrics.titleLine, canvas.getAttribute(`data-heading-${surface}`),
            (flags & LocalVolatilityFlagMeasureQ) !== 0, alpha);
        drawCaption(context, metrics, captionOf(frame, data), alpha);
        drawScale(context, metrics, frame, data, canvas.getAttribute(`data-scale-title-${surface}`), alpha);
        if (metrics.slicePlot) {
            drawSlice(context, metrics, frame, axes, noData, data, alpha);
        }
    }

    context.restore();
}

// The frame's caption: the hatched cells' count with flag bit 2 (data-caption-undefined on
// Implied, data-caption-invalid otherwise); null without.
function captionOf(frame, data) {
    const L = LocalVolatilityLayout;
    const { l } = frame;
    if ((l[L.FlagsIndex] & LocalVolatilityFlagHasCaption) === 0) {
        return null;
    }
    const template = l[L.SurfaceIndex] === SurfaceImplied ? data.captionUndefined : data.captionInvalid;
    return fill(template, plainProse(l[L.InvalidCountIndex]));
}

// The caption in its row from x 0 across the chart width (spec Q-050, B1, B3), clipped to the
// row the metrics hold - the target's -, so a cross-fade's outgoing caption never leaves it.
function drawCaption(context, metrics, text, alpha) {
    if (!text) {
        return;
    }
    context.save();
    context.beginPath();
    context.rect(0, metrics.captionTop, metrics.width, metrics.captionRow);
    context.clip();
    drawCaptionInRow(context, metrics, 0, metrics.captionTop, metrics.chart, text, alpha);
    context.restore();
}

// The cells on map: a rectangle per cell in its ramp colour, edges rounded to whole px so
// neighbours meet without a seam; the cells that are not a number hatched (surface, then the
// text-muted lines clipped to them).
function drawCells(context, frame, axes, map, alpha) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const { strikes, maturities } = axes;
    const cells = l[L.CellsOffsetIndex];
    const min = g[L.ScaleMinIndex];
    const max = g[L.ScaleMaxIndex];
    const colors = heatRamp();
    const lefts = new Array(strikes);
    const rights = new Array(strikes);
    for (let q = 0; q < strikes; q++) {
        const k = axes.strikeAt(q);
        lefts[q] = Math.round(map.X(Math.max(axes.kMin, k - axes.halfStrike)));
        rights[q] = Math.round(map.X(Math.min(axes.kMax, k + axes.halfStrike)));
    }

    const hatch = new Path2D();
    let hatched = false;
    context.globalAlpha = alpha;
    for (let m = 0; m < maturities; m++) {
        const t = axes.maturityAt(m);
        const top = Math.round(map.Y(Math.min(axes.tMax, t + axes.halfMaturity)));
        const bottom = Math.round(map.Y(Math.max(axes.tMin, t - axes.halfMaturity)));
        for (let q = 0; q < strikes; q++) {
            const value = g[cells + m * strikes + q];
            if (Number.isFinite(value)) {
                context.fillStyle = heatColor(colors, value, min, max);
                context.fillRect(lefts[q], top, rights[q] - lefts[q], bottom - top);
            } else {
                hatch.rect(lefts[q], top, rights[q] - lefts[q], bottom - top);
                hatched = true;
            }
        }
    }

    if (!hatched) {
        return;
    }
    const { plot } = map;
    context.save();
    context.fillStyle = tokens.surface;
    context.fill(hatch);
    context.clip(hatch);
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = HatchLinePx;
    context.setLineDash([]);
    context.beginPath();
    const bottom = plot.y + plot.h;
    for (let x = plot.x - plot.h; x <= plot.x + plot.w; x += HatchPeriodPx) {
        context.moveTo(x, bottom);
        context.lineTo(x + plot.h, plot.y);
    }
    context.stroke();
    context.restore();
}

// The T* marker: a MarkerPx highlight line across the heatmap at t, labelled data-marker at its
// right end just above it (below it near the top), on a surface backing.
function drawMarker(context, metrics, map, t, axes, data, alpha) {
    if (!within(t, axes.tMin, axes.tMax)) {
        return;
    }
    const { plot } = map;
    const y = map.Y(t);
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.highlight;
    context.lineWidth = MarkerPx;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(plot.x, y);
    context.lineTo(plot.x + plot.w, y);
    context.stroke();

    const text = fill(data.marker, fixed(t, MaturityDecimals));
    if (!text) {
        return;
    }
    const { captionSize, captionLine } = metrics;
    const labelY = y - captionLine / 2 - MarkerPx >= plot.y ? y - captionLine / 2 - MarkerPx : y + captionLine / 2 + MarkerPx;
    drawBackedLabel(context, metrics, plot.x + plot.w - ColumnGapRem * tokens.rootPx / 2, labelY, "end", text,
        tokens.highlight, alpha, captionSize, captionLine);
}

// A label at the chart caption size centred vertically on y, aligned at x, in colour on a surface
// backing at 0.85 of alpha.
function drawBackedLabel(context, metrics, x, y, align, text, color, alpha, size, line) {
    context.font = `${size}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    const left = align === "end" ? x - width : x;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(left - 2, y - line / 2, width + 4, line);
    context.globalAlpha = alpha;
    context.fillStyle = color;
    context.textAlign = align;
    context.textBaseline = "middle";
    context.fillText(text, x, y);
    context.textBaseline = "alphabetic";
}

// A heading in its row ending at rowBottom, at the stage's left edge, and FIN-03's Q pill one
// column gap after it when pilled.
function drawPilledHeading(context, metrics, rowBottom, text, pilled, alpha) {
    if (!text) {
        return;
    }
    drawHeading(context, metrics, { left: 0, y: rowBottom }, text, alpha);
    if (!pilled) {
        return;
    }
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - metrics.titleLine + (metrics.titleLine - metrics.captionLine) / 2, MeasureLetter,
        tokens.measureQ, tokens);
}

// The colour-scale bar right of the heatmap: the ramp bottom (ScaleMin) to top (ScaleMax), the
// scale's ticks with their labels at its right, and its title read upwards at the column's right.
function drawScale(context, metrics, frame, data, title, alpha) {
    const L = LocalVolatilityLayout;
    const { g } = frame;
    const bar = metrics.scaleBar;
    const min = g[L.ScaleMinIndex];
    const max = g[L.ScaleMaxIndex];
    if (!bar || !(bar.h > 0) || !(max > min)) {
        return;
    }

    const gradient = context.createLinearGradient(0, bar.y + bar.h, 0, bar.y);
    tokens.heat.forEach((color, i) => gradient.addColorStop(i / (tokens.heat.length - 1), color));
    context.globalAlpha = alpha;
    context.fillStyle = gradient;
    context.fillRect(bar.x, bar.y, bar.w, bar.h);

    const { values, texts } = scaleTicks(frame, data, false);
    const rem = tokens.rootPx;
    const right = bar.x + bar.w;
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = tokens.strokeAxis;
    context.setLineDash([]);
    context.beginPath();
    const ys = values.map((value) => bar.y + bar.h - ((Math.min(max, Math.max(min, value)) - min) / (max - min)) * bar.h);
    for (const y of ys) {
        context.moveTo(right, crisp(y));
        context.lineTo(right + TickLength, crisp(y));
    }
    context.stroke();

    context.fillStyle = tokens.textMuted;
    context.font = `${metrics.fonts.tick}px ${tokens.fontMono}`;
    context.textAlign = "start";
    context.textBaseline = "middle";
    ys.forEach((y, i) => context.fillText(texts[i], right + ColumnGapRem * rem, y));

    if (title) {
        context.fillStyle = tokens.text;
        context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
        context.textAlign = "center";
        context.save();
        context.translate(metrics.scaleTitleX, bar.y + bar.h / 2);
        context.rotate(-Math.PI / 2);
        context.fillText(title, 0, 0);
        context.restore();
    }
    context.textBaseline = "alphabetic";
}

// The slice chart under the heatmap: its heading with T* and the Q pill, its axes, the true local
// curve, the implied line, the recovered dots and the invalid strikes' ticks, and the end labels.
function drawSlice(context, metrics, frame, axes, noData, data, alpha) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const plot = metrics.slicePlot;
    const yMin = g[L.SliceYMinIndex];
    const yMax = g[L.SliceYMaxIndex];
    if (!(plot.w > 0) || !(plot.h > 0) || !(yMax > yMin)) {
        return;
    }

    const map = clampedMap(plot, axes.kMin, axes.kMax, yMin, yMax);
    const xTicks = stepTicks(axes.kMin, axes.kMax, StrikeTickStep);
    const yAxis = sliceYAxis(g);
    const slice = l[L.SliceOffsetIndex];
    const curve = l[L.SliceCurveOffsetIndex];
    const count = L.SliceCurvePointCount;
    const curveX = (j) => axes.kMin + ((axes.kMax - axes.kMin) * j) / (count - 1);
    const strikes = axes.strikes;

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    strokeSeries(context, metrics, map, count, (j) => curveX(j), (j) => g[curve + j], tokens.theory, tokens.strokeTheory, [8, 5], alpha);
    if (!noData) {
        strokeSeries(context, metrics, map, strikes, axes.strikeAt, (q) => g[slice + L.SliceStride * q + 1], tokens.highlight,
            tokens.strokeLine, [], alpha);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.empirical;
        context.strokeStyle = tokens.surface;
        context.lineWidth = DotOutlinePx;
        for (let q = 0; q < strikes; q++) {
            const value = g[slice + L.SliceStride * q + 2];
            if (!Number.isFinite(value)) {
                continue;
            }
            context.beginPath();
            context.arc(map.X(axes.strikeAt(q)), map.Y(value), DotPx / 2, 0, Math.PI * 2);
            context.fill();
            context.stroke();
        }
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "slicePlot", data.sliceAxisY);
    drawPlotAxes(context, metrics, map, xTicks, yAxis.ticks, data.sliceAxisX, yTitle.lines, alpha, yTitle.left,
        { x: { ticks: xTicks, texts: xTicks.map(plain), low: false, high: false }, y: yAxis });

    if (!noData) {
        // The invalid recovered strikes: a short text-muted tick up from the x axis.
        const bottom = plot.y + plot.h;
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = tokens.strokeAxis;
        context.beginPath();
        for (let q = 0; q < strikes; q++) {
            if (!Number.isFinite(g[slice + L.SliceStride * q + 2])) {
                const x = crisp(map.X(axes.strikeAt(q)));
                context.moveTo(x, bottom);
                context.lineTo(x, bottom - InvalidTickPx);
            }
        }
        context.stroke();
    }

    const lastOf = (value, n) => {
        for (let i = n - 1; i >= 0; i--) {
            if (Number.isFinite(value(i))) {
                return value(i);
            }
        }
        return NaN;
    };
    drawEndLabels(context, metrics, map, [
        { text: data.sliceTrueLocal, y: lastOf((j) => g[curve + j], count), color: tokens.theory },
        ...(noData ? [] : [
            { text: data.sliceImplied, y: lastOf((q) => g[slice + L.SliceStride * q + 1], strikes), color: tokens.highlight },
            { text: data.sliceRecovered, y: lastOf((q) => g[slice + L.SliceStride * q + 2], strikes), color: tokens.empirical },
        ]),
    ], alpha);

    drawPilledHeading(context, metrics, plot.y - HeadingMarginRem * tokens.rootPx, fill(data.sliceHeading, fixed(g[L.SliceMaturityIndex], MaturityDecimals)), true, alpha);
}

// A line through n points (xAt(i), yAt(i)) on map, a value that is not a number starting a new run;
// colour, width and dash, the line glow.
function strokeSeries(context, metrics, map, n, xAt, yAt, color, width, dash, alpha) {
    context.globalAlpha = alpha;
    context.strokeStyle = color;
    context.lineWidth = width;
    const glowed = glow(context, metrics, color, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash(dash);
    context.beginPath();
    let started = false;
    for (let i = 0; i < n; i++) {
        const y = yAt(i);
        if (!Number.isFinite(y)) {
            started = false;
            continue;
        }
        if (started) {
            context.lineTo(map.X(xAt(i)), map.Y(y));
        } else {
            context.moveTo(map.X(xAt(i)), map.Y(y));
            started = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowed) {
        noGlow(context);
    }
}

// The pointer hook (spec Q-038, Pointer): the tooltip of the heatmap cell under (x, y), the shown
// tooltip while the point is on it, or null - in compact mode, under NoData and off the heatmap.
function pointerLocalVolatility(stage, x, y) {
    const L = LocalVolatilityLayout;
    const metrics = stage.metrics;
    const frame = stage.shown;
    if (!metrics || metrics.compact || !metrics.localVolatility || !frame
        || (frame.l[L.FlagsIndex] & LocalVolatilityFlagNoData) !== 0) {
        return null;
    }
    const current = stage.overlay;
    if (current?.rect && inside(current.rect, x, y)) {
        return current;
    }

    const { plot } = metrics;
    const axes = heatAxes(frame);
    if (!inside(plot, x, y) || !(axes.strikes > 0) || !(axes.maturities > 0)) {
        return null;
    }
    const k = axes.kMin + ((x - plot.x) / plot.w) * (axes.kMax - axes.kMin);
    const t = axes.tMax - ((y - plot.y) / plot.h) * (axes.tMax - axes.tMin);
    const q = Math.min(axes.strikes - 1, Math.max(0, Math.round((k - axes.kMin) / (2 * axes.halfStrike))));
    const m = Math.min(axes.maturities - 1, Math.max(0, Math.floor((t - axes.tMin) / (2 * axes.halfMaturity))));
    return tooltip(m, q);
}

// Whether (x, y) lies in the rect { x, y, w, h }.
function inside(rect, x, y) {
    return x >= rect.x && x <= rect.x + rect.w && y >= rect.y && y <= rect.y + rect.h;
}

// The tooltip overlay of cell (m, q): its words from the frame it is drawn over, its rect kept for
// the hit test.
function tooltip(m, q) {
    const overlay = {
        key: `${m},${q}`,
        rect: null,
        draw(context, metrics, frame, canvas) {
            overlay.rect = drawTooltip(context, metrics, frame, canvas, m, q);
        },
    };
    return overlay;
}

// Draws cell (m, q)'s outline and its tooltip, pinned above-right of the cell corner to corner and
// flipped at the canvas edge; returns the tooltip's rect, or null when nothing is drawn.
function drawTooltip(context, metrics, frame, canvas, m, q) {
    const L = LocalVolatilityLayout;
    const { g, l } = frame;
    const { plot } = metrics;
    const axes = heatAxes(frame);
    if (!metrics.localVolatility || m >= axes.maturities || q >= axes.strikes || !(plot.w > 0) || !(plot.h > 0)) {
        return null;
    }

    const map = linearMap(plot, axes.kMin, axes.kMax, axes.tMin, axes.tMax);
    const strike = axes.strikeAt(q);
    const maturity = axes.maturityAt(m);
    const cell = {
        left: map.X(Math.max(axes.kMin, strike - axes.halfStrike)),
        right: map.X(Math.min(axes.kMax, strike + axes.halfStrike)),
        top: map.Y(Math.min(axes.tMax, maturity + axes.halfMaturity)),
        bottom: map.Y(Math.max(axes.tMin, maturity - axes.halfMaturity)),
    };

    const surface = l[L.SurfaceIndex];
    const index = m * axes.strikes + q;
    const value = g[l[L.CellsOffsetIndex] + index];
    const position = fill(canvas.dataset.tipPosition, fixed(maturity, MaturityDecimals), fixed(strike, StrikeDecimals));
    const line = Number.isFinite(value)
        ? fill(canvas.getAttribute(`data-tip-value-${surface}`),
            fixed(value * displayFactor(surface), surface === SurfacePrice ? PriceDecimals : PercentDecimals))
        : canvas.getAttribute(`data-tip-status-${g[l[L.StatusOffsetIndex] + index]}`)
            ?? canvas.getAttribute(`data-tip-status-${StatusUndefined}`) ?? "";
    const lines = [position, line].filter((text) => text);

    context.globalAlpha = 1;
    context.strokeStyle = tokens.text;
    context.lineWidth = TooltipCellOutlinePx;
    context.setLineDash([]);
    context.strokeRect(cell.left, cell.top, cell.right - cell.left, cell.bottom - cell.top);
    if (lines.length === 0) {
        return null;
    }

    const rem = tokens.rootPx;
    const { captionSize, captionLine } = metrics;
    const padX = TooltipPadXRem * rem;
    const padY = TooltipPadYRem * rem;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const w = Math.max(...lines.map((text) => context.measureText(text).width)) + 2 * padX;
    const h = lines.length * captionLine + 2 * padY;
    let x = cell.right;
    let y = cell.top - h;
    if (x + w > metrics.width) {
        x = cell.left - w;
    }
    if (y < 0) {
        y = cell.bottom;
    }
    x = Math.max(0, x);

    context.fillStyle = tokens.surface;
    context.fillRect(x, y, w, h);
    context.strokeStyle = tokens.controlBoundary;
    context.lineWidth = 1;
    context.strokeRect(crisp(x), crisp(y), Math.round(w), Math.round(h));
    context.textAlign = "start";
    context.textBaseline = "middle";
    lines.forEach((text, i) => {
        context.fillStyle = i === 0 ? tokens.textMuted : tokens.text;
        context.fillText(text, x + padX, y + padY + captionLine * (i + 0.5));
    });
    context.textBaseline = "alphabetic";
    return { x, y, w, h };
}

export default {
    kinds: [KindLocalVolatility],
    sameShape: sameShapeLocalVolatility,
    between: betweenLocalVolatility,
    measure: measureLocalVolatility,
    draw: drawLocalVolatilityFrame,
    pointer: pointerLocalVolatility,
};
