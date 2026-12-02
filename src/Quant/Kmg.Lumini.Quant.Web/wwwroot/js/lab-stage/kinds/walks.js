// The lab stage module of the walks kind (LAB06, spec Q-022, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindWalks, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn,
    yTitleOf, measureSmallPair, paintBars, strokeTheoryLine, paintBand, drawPlotAxes, drawPlotText,
    clampedMap, drawTestsHeading, drawCaptionRow, walksBarRects, drawWalksCounters, drawGrid, glow,
    noGlow, ticks, endLabels, plainProse, labelColumnPx, CaptionRowRem, CaptionGapRem, HeadingMarginRem,
    captionRowMiddle,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The walks kind (LAB06, spec Q-022, Stage module, The paths chart, The position chart, The
// time-above-zero chart, DEC-140..143), mirroring Labs/Lab06/Lab06StageSvg.razor. The paths chart
// as the stage: the band k(2p − 1) ± 2·√(4kp(1 − p)) over the k grid as a theory fill at
// --quant-band-fill-alpha with 1px theory edges (DEC-51), the other drawn paths in one stroke in the
// empirical role at tokens.othersAlpha, 1px, the dashed mean line k(2p − 1), then path 1 on top in the
// highlight role, 2px, with the line glow (dark only); the data clipped to the plot (inflated by
// PlotClipPx); x round ticks over [0, K], y round ticks over the held range's lattice positions,
// every axis's ends labelled (walksEnds, spec Q-045, A1-A4); the caption row above
// the plot, always reserved: "Showing 200 of {M} paths" when M > D (not under NoData). Under it,
// from a 768 px viewport side by side (measureSmallPair, positions left): the position chart - the
// bars at S = 2j − k, 2 wide, filled empirical and outlined, the binomial masses as outlined theory
// markers (DEC-72), the counters "◂ {k} below" / "above {k} ▸" at the bottom corners when any walk
// is beyond the axis, its caption "Step {k} of {K}" - and the time-above-zero chart - the 20 density
// bars on [0, 1] (none at prefix 0), at p = 0.5 (flag bit 0) the arcsine density dashed theory
// clipped at the top and labelled "arcsine (large k)" above its middle, its caption "No steps yet."
// at prefix 0 (flag bit 2) or, off p = 0.5, "The arcsine curve applies only at p = 0.5.". NoData
// (flag bit 1, the DEC-54 model) draws no paths, bars or counters; the DEC-54 caption (layout [19])
// sits in the paths chart only. A compact stage draws the paths, the band and the mean line only:
// no grid, axes, labels, captions, counters, small plots or legend (DEC-147). The words are the
// canvas's data attributes (Text/Lab06Text): data-axis-x, data-axis-y, data-positions-axis-x,
// data-positions-axis-y, data-time-axis-x, data-time-axis-y, data-positions-heading,
// data-time-heading, data-showing, data-counter-below, data-counter-above, data-step-of ({0} and
// {1} filled by plainProse()), data-label-arcsine, data-arcsine-only, data-no-steps and data-caption,
// with the shared data-tag-* templates.

// The walks kind's own entries (LAB06).
const WalksLayout = Object.freeze({
    DrawnPathCountIndex: 2,
    PointsPerPathIndex: 3,
    HighlightIndexIndex: 4,
    PathCountIndex: 5,
    StepsIndex: 7,
    GridCountIndex: 8,
    GridOffsetIndex: 9,
    YOffsetIndex: 12,
    BandOffsetIndex: 13,
    BarCountIndex: 14,
    BarsOffsetIndex: 15,
    MassOffsetIndex: 16,
    TimeOffsetIndex: 17,
    SmallPlotHeightIndex: 18,
    HasCaptionIndex: 19,
    BelowIndex: 20,
    AboveIndex: 21,
    FlagsIndex: 22,
    PathsXMinIndex: 0,
    PathsXMaxIndex: 1,
    PathsYMinIndex: 2,
    PathsYMaxIndex: 3,
    PositionsXMinIndex: 4,
    PositionsXMaxIndex: 5,
    PositionsYMinIndex: 6,
    PositionsYMaxIndex: 7,
    TimeYMinIndex: 8,
    TimeYMaxIndex: 9,
    MeanSlopeIndex: 10,
    MeanAtPrefixIndex: 11,
    GeometryHeaderLength: 12,
    BarStride: 2,
    TimeBinCount: 20,
});

// The walks kind's Flags (layout [22]).
const WalksFlagFair = 1;
const WalksFlagNoData = 2;
const WalksFlagTimeEmpty = 4;

// The walks kind (spec Q-022, Stage module, Tweens): the grid's identity - K and G - for
// both; a morph also needs the same drawn path count D, a grow lets D differ. A changed K
// cross-fades.
function sameShapeWalks(a, b, withRecent) {
    const sameGrid = a.l[WalksLayout.StepsIndex] === b.l[WalksLayout.StepsIndex]
        && a.l[WalksLayout.GridCountIndex] === b.l[WalksLayout.GridCountIndex];
    return sameGrid
        && (!withRecent || a.l[WalksLayout.DrawnPathCountIndex] === b.l[WalksLayout.DrawnPathCountIndex]);
}

// The walks frame between from and to (spec Q-022, Stage module, Tweens), for a morph and a grow
// alike (sameShape: the same K and G, so the same grid). At each frame's own offsets it moves the
// geometry header [0..11], the positions of the paths both frames hold (path j's point i where
// both have it) and the band; the bars, masses, time bars, counters and flags are the target's
// (the bar count follows the binomial range and may differ between frames), so offsets that shift
// with the bar or path counts never blend one block into another.
function betweenWalks(from, to, e) {
    const g = to.g.slice();
    const fl = from.l;
    const tl = to.l;
    const lerpAt = (a, b) => {
        const x = from.g[a];
        const y = to.g[b];
        g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    };
    for (let i = 0; i < WalksLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const paths = Math.min(fl[WalksLayout.DrawnPathCountIndex], tl[WalksLayout.DrawnPathCountIndex]);
    const fp = fl[WalksLayout.PointsPerPathIndex];
    const tp = tl[WalksLayout.PointsPerPathIndex];
    const points = Math.min(fp, tp);
    for (let j = 0; j < paths; j++) {
        for (let i = 0; i < points; i++) {
            lerpAt(fl[WalksLayout.YOffsetIndex] + j * fp + i, tl[WalksLayout.YOffsetIndex] + j * tp + i);
        }
    }
    const band = Math.min(fl[WalksLayout.GridCountIndex], tl[WalksLayout.GridCountIndex]);
    for (let i = 0; i < band; i++) {
        lerpAt(fl[WalksLayout.BandOffsetIndex] + i, tl[WalksLayout.BandOffsetIndex] + i);
    }
    return { g, l: tl };
}

// The arcsine curve (Lab06ChartModel's): its points and x range, and the x its label sits above.
const WalksArcsinePoints = 401;
const WalksArcsineXMin = 0.0025;
const WalksArcsineXMax = 0.9975;
const WalksArcsineLabelX = 0.5;
// The time chart's x ticks and its bin width; the position bars' half width (one lattice step);
// the pmf markers' radius in viewBox units (LAB01's).
const WalksTimeTicks = [0, 0.25, 0.5, 0.75, 1];
const WalksTimeBinWidth = 0.05;
const WalksBarHalfWidth = 1;
const WalksMarkerRadius = 5;
// The paths y range's padding beyond its outermost lattice positions, half a bar (mirrors
// Lab06ChartModel.RangePadding): its ticks and end labels stay inside (spec Q-045, A4).
const WalksRangePadding = 1;

// Every axis's grid ticks and label ticks (spec Q-045, A1-A4; Lab06ChartModel's *LabelTicks): the
// paths x over [0, K] (a count axis), the paths y and the position x over the held range's lattice
// positions (count axes too: an end prints the exact support value), the small plots' y from 0 with their 0 labelled, the time x's fixed ticks.
function walksEnds(g) {
    const kMin = g[WalksLayout.PathsXMinIndex];
    const kMax = g[WalksLayout.PathsXMaxIndex];
    const first = g[WalksLayout.PathsYMinIndex] + WalksRangePadding;
    const last = g[WalksLayout.PathsYMaxIndex] - WalksRangePadding;
    const positionsYMin = g[WalksLayout.PositionsYMinIndex];
    const positionsYMax = g[WalksLayout.PositionsYMaxIndex];
    const timeYMin = g[WalksLayout.TimeYMinIndex];
    const timeYMax = g[WalksLayout.TimeYMaxIndex];
    const pathsXGrid = ticks(kMin, kMax, 8, 1);
    const pathsYGrid = ticks(first, last, 5);
    const positionsYGrid = ticks(positionsYMin, positionsYMax, 5).filter((tick) => tick > 0);
    const timeYGrid = ticks(timeYMin, timeYMax, 5).filter((tick) => tick > 0);
    return {
        pathsXGrid,
        pathsYGrid,
        positionsYGrid,
        timeYGrid,
        pathsX: endLabels(pathsXGrid, kMin, kMax, false, true),
        pathsY: endLabels(pathsYGrid, first, last, false, true),
        positionsY: endLabels(positionsYGrid, positionsYMin, positionsYMax, false, false),
        timeX: endLabels(WalksTimeTicks, 0, 1, false, false),
        timeY: endLabels(timeYGrid, timeYMin, timeYMax, false, false),
    };
}

// The walks kind's box (spec Q-022, Stage module). Top to bottom: the caption row (CaptionRowRem
// and CaptionGapRem, always reserved; spec Q-047, H4b), the paths plot the KindPaths way - its gutter the y title's line, its
// widest y label and two column gaps, its height ViewBoxHeight · scale - with its x labels' row and
// title; then ChartGapRem and the position and time plots (measureSmallPair, positions left), each
// under a heading row and one always-reserved caption row (smallCaptionRow: the heading's mb-1, the
// caption row and its gap). A model with no small
// plots (layout [18] 0) ends under the paths plot.
function measureWalks(stage, width, chart, fonts) {
    const context = stage.context;
    const { g, l } = stage.target;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const data = stage.canvas.dataset;
    const smallCaptionRow = (HeadingMarginRem + CaptionRowRem + CaptionGapRem) * rem;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    // Each gutter from its axis's label texts, added ends included, as the SVG's (spec Q-045, A1).
    const ends = walksEnds(g);
    const widest = labelColumnPx(ends.pathsY.texts);
    // The paths plot's own y-title column (spec Q-026, as Q-025's DEC-190).
    const { lines: [pathsLines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + (CaptionRowRem + CaptionGapRem) * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(data.axisY, plot.h, tickSpan)] };
    });

    const units = l[WalksLayout.SmallPlotHeightIndex];
    let secondPlot = null;
    let thirdPlot = null;
    let height = plot.y + plot.h + under;
    let yTitles = {};
    if (units > 0) {
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            plot.y + plot.h + under + ChartGapRem * rem,
            ends.positionsY.texts,
            ends.timeY.texts,
            units,
            units,
            smallCaptionRow,
            smallCaptionRow,
            data.positionsAxisY,
            data.timeAxisY);
        secondPlot = pair.secondPlot;
        thirdPlot = pair.thirdPlot;
        height = pair.height;
        yTitles = pair.yTitles;
    }

    return {
        compact: false,
        width,
        height,
        plot,
        secondPlot,
        thirdPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        smallCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, plot.h + tickSpan, pathsLines, 0),
            ...yTitles,
        },
    };
}

function drawWalksFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const kMin = g[WalksLayout.PathsXMinIndex];
    const kMax = g[WalksLayout.PathsXMaxIndex];
    const yMin = g[WalksLayout.PathsYMinIndex];
    const yMax = g[WalksLayout.PathsYMaxIndex];
    if (!(kMax > kMin) || !(yMax > yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[WalksLayout.FlagsIndex];
    const noData = (flags & WalksFlagNoData) !== 0;
    const map = clampedMap(plot, kMin, kMax, yMin, yMax);
    const ends = walksEnds(g);
    const xTicks = ends.pathsXGrid;
    const yTicks = ends.pathsYGrid;
    const slope = g[WalksLayout.MeanSlopeIndex];

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    // The band over the grid points.
    const gridCount = l[WalksLayout.GridCountIndex];
    const gridAt = l[WalksLayout.GridOffsetIndex];
    const bandAt = l[WalksLayout.BandOffsetIndex];
    const xs = new Array(gridCount);
    const centres = new Array(gridCount);
    const halves = new Array(gridCount);
    for (let i = 0; i < gridCount; i++) {
        xs[i] = g[gridAt + i];
        centres[i] = slope * xs[i];
        halves[i] = g[bandAt + i];
    }
    paintBand(context, map, xs, centres, halves, alpha);

    // The paths, the mean line between the others and path 1, clipped to the plot.
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    strokeWalks(context, metrics, frame, map, false, alpha);
    if (Number.isFinite(slope)) {
        strokeTheoryLine(context, metrics, [map.X(kMin), map.Y(slope * kMin), map.X(kMax), map.Y(slope * kMax)], alpha);
    }
    strokeWalks(context, metrics, frame, map, true, alpha);
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const axes = { x: ends.pathsX, y: ends.pathsY };
        drawPlotAxes(context, metrics, map, axes.x.ticks, axes.y.ticks, data.axisX, yTitle.lines, alpha, yTitle.left, axes);
        const paths = l[WalksLayout.PathCountIndex];
        if (!noData && paths > l[WalksLayout.DrawnPathCountIndex]) {
            drawCaptionRow(context, metrics, plot, (data.showing ?? "").replace("{0}", plainProse(paths)), alpha, captionRowMiddle(plot));
        }
        if (l[WalksLayout.HasCaptionIndex] === 1) {
            drawPlotText(context, metrics, plot, [data.caption], alpha);
        }
        drawWalksPositions(context, metrics, frame, ends, data, noData, alpha);
        drawWalksTime(context, metrics, frame, ends, data, flags, noData, alpha);
    }

    context.restore();
}

// The drawn paths of frame on map: with highlight path 1 alone, 2px in the highlight role with the
// line glow (dark only); else every other drawn path in one stroke, 1px in the empirical role at
// tokens.othersAlpha (--quant-others-alpha, spec Q-026). Point i of a path sits at grid[i], its last at the prefix.
function strokeWalks(context, metrics, frame, map, highlight, alpha) {
    const { g, l } = frame;
    const drawn = l[WalksLayout.DrawnPathCountIndex];
    const count = l[WalksLayout.PointsPerPathIndex];
    const first = l[WalksLayout.HighlightIndexIndex];
    if (count < 1 || drawn < 1 || !(alpha > 0) || (highlight && first >= drawn)) {
        return;
    }

    const gridAt = l[WalksLayout.GridOffsetIndex];
    const prefix = l[Layout.PrefixIndex];
    const xs = new Array(count);
    for (let i = 0; i < count; i++) {
        xs[i] = map.X(i === count - 1 ? prefix : g[gridAt + i]);
    }
    const trace = (j) => {
        const yAt = l[WalksLayout.YOffsetIndex] + j * count;
        let open = false;
        for (let i = 0; i < count; i++) {
            const value = g[yAt + i];
            if (!Number.isFinite(value)) {
                open = false;
                continue;
            }
            const y = map.Y(value);
            if (open) {
                context.lineTo(xs[i], y);
            } else {
                context.moveTo(xs[i], y);
                open = true;
            }
        }
    };

    context.setLineDash([]);
    context.beginPath();
    if (highlight) {
        trace(first);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = tokens.strokeLine;
        const glowing = glow(context, metrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
        return;
    }

    for (let j = 0; j < drawn; j++) {
        if (j !== first) {
            trace(j);
        }
    }
    context.globalAlpha = alpha * tokens.othersAlpha;
    context.strokeStyle = tokens.empirical;
    context.lineWidth = 1;
    context.stroke();
}

// The position chart (DEC-142): its heading and caption ("Step {k} of {K}", k the prefix), the
// bars (not under NoData), the outlined binomial markers, the axes and the counters.
function drawWalksPositions(context, metrics, frame, ends, data, noData, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[WalksLayout.PositionsXMinIndex];
    const xMax = g[WalksLayout.PositionsXMaxIndex];
    const yMin = g[WalksLayout.PositionsYMinIndex];
    const yMax = g[WalksLayout.PositionsYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > yMin)) {
        return;
    }

    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, yMin, yMax);
    // The x axis is the paths chart's y range (DEC-142): its grid and label ticks.
    const xTicks = ends.pathsYGrid;
    const yTicks = ends.positionsYGrid;
    drawTestsHeading(context, metrics, plot, data.positionsHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot,
        (data.stepOf ?? "").replace("{0}", plainProse(l[Layout.PrefixIndex])).replace("{1}", plainProse(l[WalksLayout.StepsIndex])), alpha,
        captionRowMiddle(plot));

    const count = l[WalksLayout.BarCountIndex];
    const barsAt = l[WalksLayout.BarsOffsetIndex];
    const massAt = l[WalksLayout.MassOffsetIndex];
    const bars = [];
    if (!noData) {
        for (let b = 0; b < count; b++) {
            const s = g[barsAt + WalksLayout.BarStride * b];
            bars.push([s - WalksBarHalfWidth, s + WalksBarHalfWidth, g[barsAt + WalksLayout.BarStride * b + 1]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    paintBars(context, plotMetrics, rects, alpha);
    const radius = WalksMarkerRadius * plotMetrics.scale;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeTheory;
    context.setLineDash([]);
    context.beginPath();
    for (let b = 0; b < count; b++) {
        const s = g[barsAt + WalksLayout.BarStride * b];
        const mass = g[massAt + b];
        if (!Number.isFinite(s) || !Number.isFinite(mass)) {
            continue;
        }
        const x = map.X(s);
        const y = map.Y(mass);
        context.moveTo(x + radius, y);
        context.arc(x, y, radius, 0, Math.PI * 2);
    }
    const glowing = glow(context, plotMetrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.stroke();
    if (glowing) {
        noGlow(context);
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.positionsAxisY);
    const axes = { x: ends.pathsY, y: ends.positionsY };
    drawPlotAxes(context, plotMetrics, map, axes.x.ticks, axes.y.ticks, data.positionsAxisX, yTitle.lines, alpha, yTitle.left, axes);
    if (!noData) {
        drawWalksCounters(context, metrics, plot, l[WalksLayout.BelowIndex], l[WalksLayout.AboveIndex], data, alpha);
    }
}

// The time-above-zero chart (DEC-143): its heading and caption, the 20 density bars (not at
// prefix 0, not under NoData), at p = 0.5 the dashed arcsine curve clipped at the top with its
// label on a surface backing above the curve's middle, and the axes.
function drawWalksTime(context, metrics, frame, ends, data, flags, noData, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const yMin = g[WalksLayout.TimeYMinIndex];
    const yMax = g[WalksLayout.TimeYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(yMax > yMin)) {
        return;
    }

    const fair = (flags & WalksFlagFair) !== 0;
    const empty = (flags & WalksFlagTimeEmpty) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, 1, yMin, yMax);
    const yTicks = ends.timeYGrid;
    drawTestsHeading(context, metrics, plot, data.timeHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot, empty ? data.noSteps : fair ? null : data.arcsineOnly, alpha, captionRowMiddle(plot));

    const bars = [];
    if (!noData && !empty) {
        const timeAt = l[WalksLayout.TimeOffsetIndex];
        for (let t = 0; t < WalksLayout.TimeBinCount; t++) {
            bars.push([t * WalksTimeBinWidth, (t + 1) * WalksTimeBinWidth, g[timeAt + t]]);
        }
    }
    const rects = walksBarRects(bars, map, 0, 1);
    drawGrid(context, plot, WalksTimeTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    paintBars(context, plotMetrics, rects, alpha);
    if (fair) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.theory;
        context.lineWidth = tokens.strokeLine;
        const glowing = glow(context, plotMetrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.setLineDash([8, 5]);
        context.beginPath();
        const steps = WalksArcsinePoints - 1;
        for (let q = 0; q <= steps; q++) {
            const x = q === steps ? WalksArcsineXMax : WalksArcsineXMin + (WalksArcsineXMax - WalksArcsineXMin) * q / steps;
            const px = map.X(x);
            const py = map.Y(arcsineDensity(x));
            if (q === 0) {
                context.moveTo(px, py);
            } else {
                context.lineTo(px, py);
            }
        }
        context.stroke();
        context.setLineDash([]);
        if (glowing) {
            noGlow(context);
        }
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.timeAxisY);
    const axes = { x: ends.timeX, y: ends.timeY };
    drawPlotAxes(context, plotMetrics, map, axes.x.ticks, axes.y.ticks, data.timeAxisX, yTitle.lines, alpha, yTitle.left, axes);

    if (fair && data.labelArcsine) {
        const x = map.X(WalksArcsineLabelX);
        const y = Math.max(plot.y + metrics.captionLine, map.Y(arcsineDensity(WalksArcsineLabelX)) - 0.25 * tokens.rootPx);
        context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
        // On a surface backing, as the counters' (drawWalksCounters), so it reads over the bars.
        const width = context.measureText(data.labelArcsine).width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(x - width / 2 - 2, y - metrics.captionLine, width + 4, metrics.captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.theory;
        context.textAlign = "center";
        context.textBaseline = "bottom";
        context.fillText(data.labelArcsine, x, y);
        context.textBaseline = "alphabetic";
    }
}

// The arcsine density 1 / (π √(x (1 − x))) (Lab06ChartModel.ArcsineCurve's).
function arcsineDensity(x) {
    return 1 / (Math.PI * Math.sqrt(x * (1 - x)));
}

export default {
    kinds: [KindWalks],
    sameShape: sameShapeWalks,
    between: betweenWalks,
    measure: measureWalks,
    draw: drawWalksFrame,
};
