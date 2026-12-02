// The lab stage module of the smile kind (LAB15, spec Q-069).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindSmile, ViewBoxWidth, ViewBoxHeight, PadTop, TickLength, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    measureSmallPair, drawPlotAxes, clampedMap, drawHeading, drawMeasurePill, wrapCaption, drawCaptionInRow,
    captionRowPx, CaptionGapRem, HeadingMarginRem, drawGrid, glow, noGlow, crisp, ticks, endLabels, plain,
    plainProse, labelColumnPx, heatRamp, heatColor, wideQuery, drawPlotTag, spread,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The smile kind (LAB15, spec Q-069, Stage module: the smile kind, The charts). Top to bottom: the
// smile chart at the other kinds' 2:1 height (ViewBoxHeight x scale) with its x labels' row and
// title; then, when layout [16] > 0, ChartGapRem and the small pair (measureSmallPair; side by side
// from a 768 px viewport, stacked below; each plot at least SmallPlotMinRem tall, as LAB12's): left
// the term structure under its heading row (heading and FIN-03's Q pill), right the surface under
// its heading row (heading and the Q pill) and its caption row, with its colour bar at its right.
// The smile chart has no heading of its own: the page's shared-model line above the stage carries
// it.
//
// The smile: x "Strike / spot" over [MoneynessMin, MoneynessMax], ticks every 0.1; y the implied
// volatility in percent over [VolatilityMin, VolatilityMax]. Three theory-role lines, T solid, T/2
// dashed, T/4 dotted, each labelled data-label-maturity ({0} its maturity) at its last defined
// point (drawMaturityLabels; no colour-only distinction); gaps where not a number. A 1px dashed text-muted vertical at K/S0 = 1,
// labelled data-label-atm at its top; dots on the T line at 0.9 and 1.1 (the skew readout's
// points, markers [1] and [2]).
//
// The term structure: x "Maturity T" over [0, MaturityMax]; y as the smile's; the 40-point line in
// the theory role (gaps where not a number); a dashed text-muted horizontal at sqrt(theta) labelled
// data-label-root-theta; a theory dot at (0, sqrt(v0)) labelled data-label-root-v0.
//
// The surface: x as the smile; y "Maturity T" over [0, MaturityMax], upward; one rectangle per cell
// (j, i) over K/S0 = MoneynessMin + i step +- step / 2 (clipped to the axis) and T from
// MaturityMax (j - 1) / 20 to MaturityMax j / 20, coloured on the nine-stop heat ramp (tokens.heat)
// over [ScaleMin, ScaleMax], a value beyond taking the end colour. A cell that is not a number is
// masked: surface under 45 degree text-muted lines, 1px every 4px. The colour bar right of the plot
// shows the ramp with the volatility ticks in percent. The caption row reads data-caption-undefined
// ({0} layout [8]), data-caption-undefined-one at 1, nothing at 0.
//
// Held panels (spec Q-069, A1, DEC-531 as amended): with flag bit 3 the surface's cells and hatch
// are drawn at alpha x HeldSurfaceAlpha (not its axes, heading, colour bar or caption), and
// drawPlotTag draws data-tag-surface-held-wide (below 768 px, wideQuery, data-tag-held-narrow) at
// the surface plot's top right at full opacity, no fade. With bit 4 the smile's and the term
// structure's lines and markers are dimmed the same way and each plot is tagged alike:
// data-tag-smile-held-wide, data-tag-term-held-wide, narrow data-tag-held-narrow. Nothing is
// announced; a compact stage never draws a tag.
//
// A compact stage (a card), or flag bit 2, draws the three smiles only: no grid, axes, labels,
// markers, small plots or tags. The kind has no pointer hook (no tooltip). Everything is cut at its
// plot's edge (inflated by PlotClipPx), so a curve beyond held axes is clipped. NoData (flag bit 0)
// draws the axes and nothing on them.
//
// The words are the canvas's data attributes (Text/Lab15Text): data-axis-strike (both strike axes'
// x title), data-axis-volatility (the smile's and the term structure's y title), data-axis-maturity
// (the term structure's x title, the surface's y title), data-term-heading, data-surface-heading,
// data-label-atm, data-label-maturity ({0} T), data-label-root-theta, data-label-root-v0,
// data-caption-undefined ({0} n), data-caption-undefined-one, data-tag-surface-held-wide,
// data-tag-smile-held-wide, data-tag-term-held-wide and data-tag-held-narrow. A maturity in a label
// is written as the legend writes it (rowMaturity), numbers and counts by plainProse().
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header ([6] Progress 41, [11] Prefix the items ready, [10] the tag); [15] and [17]..[22]
// are 0:
//   [2] SmileStrikeCount      57        [3] SmileMaturityCount    3 (T/4, T/2, T)
//   [4] TermPointCount        40        [5] SurfaceStrikeCount    29
//   [7] SurfaceMaturityCount  20        [8] UndefinedCount        the drawn surface's masked cells
//   [9] SmileOffset           (= GeometryHeaderLength, 9; 3 x 57, maturity-major)
//   [12] TermOffset           (= SmileOffset + 3 x 57; 40 x 2: maturity, volatility)
//   [13] SurfaceOffset        (= TermOffset + 80; 20 x 29, maturity-major)
//   [14] MarkersOffset        (= SurfaceOffset + 580; 3: ATM at T, IV at 0.9 and at 1.1 at T)
//   [16] SmallPlotHeight      both small plots' height in viewBox units (400; 0 in compact mode)
//   [23] Flags                bit 0 NoData, bit 1 HasUndefined, bit 2 Compact, bit 3 SurfaceHeld,
//                             bit 4 SmileHeld
// geometry (Float64Array), volatilities as fractions (the module shows percent):
//   [0] MoneynessMin (0.7) [1] MoneynessMax (1.4) [2] VolatilityMin [3] VolatilityMax
//   [4] MaturityMax T [5] sqrt(theta) [6] sqrt(v0) [7] ScaleMin [8] ScaleMax
//                                                              (GeometryHeaderLength = 9)
//   SmileOffset + 57 m + i: the volatility at maturity m (0 T/4, 1 T/2, 2 T), strike i (NaN a gap);
//   TermOffset + 2 (j - 1): term point j's maturity and volatility (NaN a gap);
//   SurfaceOffset + 29 (j - 1) + i: cell (j, i)'s volatility (NaN masked);
//   MarkersOffset + 0..2: the at-the-money volatility at T, the volatility at 0.9 and at 1.1 at T.

// The smile kind's own entries (LAB15).
const SmileLayout = Object.freeze({
    StrikeCountIndex: 2,
    MaturityCountIndex: 3,
    TermPointCountIndex: 4,
    SurfaceStrikeCountIndex: 5,
    SurfaceMaturityCountIndex: 7,
    UndefinedCountIndex: 8,
    SmileOffsetIndex: 9,
    TermOffsetIndex: 12,
    SurfaceOffsetIndex: 13,
    MarkersOffsetIndex: 14,
    SmallPlotHeightIndex: 16,
    FlagsIndex: 23,
    MoneynessMinIndex: 0,
    MoneynessMaxIndex: 1,
    VolatilityMinIndex: 2,
    VolatilityMaxIndex: 3,
    MaturityMaxIndex: 4,
    RootThetaIndex: 5,
    RootV0Index: 6,
    ScaleMinIndex: 7,
    ScaleMaxIndex: 8,
    GeometryHeaderLength: 9,
    TermStride: 2,
    MarkerCount: 3,
});

// The smile kind's Flags (layout [23]).
const SmileFlagNoData = 1;
const SmileFlagCompact = 4;
const SmileFlagSurfaceHeld = 8;
const SmileFlagSmileHeld = 16;

// FIN-03's letter on the small charts' pills: both are under Q.
const MeasureLetter = "Q";

// The held panels' alpha (as fourier.js ProvisionalAlpha).
const HeldSurfaceAlpha = 0.45;

// The strikes of the at-the-money line and the skew dots, K/S0.
const AtmMoneyness = 1;
const SkewLow = 0.9;
const SkewHigh = 1.1;

// The smile's dashes by maturity row (T/4 dotted, T/2 dashed, T solid); the reference lines' dash
// and width; the dots' radius and outline; the term line's width; in px.
const SmileDashes = [[2, 4], [8, 5], []];
const ReferenceDash = [4, 3];
const ReferencePx = 1;
const DotRadiusPx = 3.5;
const DotOutlinePx = 1.5;
const TermLinePx = 1.5;

// The smile's x tick step; the y and maturity ticks' target counts.
const MoneynessTickStep = 0.1;
const YTicks = 5;
const MaturityTicks = 6;

// The significant digits of a maturity before it is halved (C#'s decimal of a double).
const MaturityDigits = 15;

// The small plots' least height in rem (as LAB12's).
const SmallPlotMinRem = 8;

// The colour bar's width and the hatch's line width and period, in px (as LAB11's).
const ScaleBarPx = 12;
const HatchLinePx = 1;
const HatchPeriodPx = 4;

// Fractions shown in percent.
const Percent = 100;

// The smile kind (spec Q-069, Tweens): a morph needs the same counts.
function sameShapeSmile(a, b) {
    const L = SmileLayout;
    return a.l[L.StrikeCountIndex] === b.l[L.StrikeCountIndex]
        && a.l[L.MaturityCountIndex] === b.l[L.MaturityCountIndex]
        && a.l[L.TermPointCountIndex] === b.l[L.TermPointCountIndex]
        && a.l[L.SurfaceStrikeCountIndex] === b.l[L.SurfaceStrikeCountIndex]
        && a.l[L.SurfaceMaturityCountIndex] === b.l[L.SurfaceMaturityCountIndex];
}

// The smile frame between from and to (spec Q-069, Tweens): it lerps the geometry header, the
// smiles, the term structure, the surface and the markers at each frame's own offsets; a value
// that is not finite in either frame takes the target's (no lerp through a gap); the flags and the
// counters are the target's.
function betweenSmile(from, to, e) {
    const L = SmileLayout;
    const g = to.g.slice();
    const fl = from.l;
    const tl = to.l;
    const block = (offsetIndex, length) => {
        const a = fl[offsetIndex];
        const b = tl[offsetIndex];
        for (let i = 0; i < length; i++) {
            const x = from.g[a + i];
            const y = to.g[b + i];
            g[b + i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
        }
    };
    for (let i = 0; i < L.GeometryHeaderLength; i++) {
        const x = from.g[i];
        const y = to.g[i];
        g[i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    }
    block(L.SmileOffsetIndex, tl[L.StrikeCountIndex] * tl[L.MaturityCountIndex]);
    block(L.TermOffsetIndex, L.TermStride * tl[L.TermPointCountIndex]);
    block(L.SurfaceOffsetIndex, tl[L.SurfaceStrikeCountIndex] * tl[L.SurfaceMaturityCountIndex]);
    block(L.MarkersOffsetIndex, L.MarkerCount);
    return { g, l: tl };
}

// The y titles of the three charts, as drawn (the measure's y-title columns).
function yTitlesSmile(frame, canvas) {
    const data = canvas.dataset;
    return {
        plot: data.axisVolatility ?? null,
        secondPlot: data.axisVolatility ?? null,
        thirdPlot: data.axisMaturity ?? null,
    };
}

// A template's {0}, {1}, ... filled with values through plainProse().
function fill(template, ...values) {
    return values.reduce((text, value, i) => text.replace(`{${i}}`, plainProse(value)), template ?? "");
}

// Smile row m's maturity T / 2^(count - 1 - m) as the legend writes it (Lab15Text.Fraction): T
// itself for the T row, else T to MaturityDigits halved exactly, so 0.1 / 4 is 0.025 and 0.15 / 4
// is 0.0375.
function rowMaturity(tMax, m, count) {
    const divisor = 2 ** (count - 1 - m);
    return divisor === 1 ? tMax : Number(tMax.toPrecision(MaturityDigits)) / divisor;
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

const NoEnds = Object.freeze({ ticks: [], texts: [], low: false, high: false });

// The axes of a frame, in the units drawn: K/S0, the volatility in percent, the maturity in years,
// each with its label ticks (DS-20: endLabels() over the grid ticks).
function smileAxes(g) {
    const L = SmileLayout;
    const xMin = g[L.MoneynessMinIndex];
    const xMax = g[L.MoneynessMaxIndex];
    const yMin = g[L.VolatilityMinIndex] * Percent;
    const yMax = g[L.VolatilityMaxIndex] * Percent;
    const tMax = g[L.MaturityMaxIndex];
    const xGrid = stepTicks(xMin, xMax, MoneynessTickStep);
    const yGrid = yMax > yMin ? ticks(yMin, yMax, YTicks) : [];
    const tGrid = tMax > 0 ? ticks(0, tMax, MaturityTicks) : [];
    return {
        xMin, xMax, yMin, yMax, tMax,
        xGrid,
        yGrid,
        tGrid,
        x: xMax > xMin ? endLabels(xGrid, xMin, xMax, false, false) : NoEnds,
        y: yMax > yMin ? endLabels(yGrid, yMin, yMax, false, false) : NoEnds,
        t: tMax > 0 ? endLabels(tGrid, 0, tMax, false, false) : NoEnds,
    };
}

// The colour bar's ticks: the volatility axis's, in percent.
function scaleTicks(g) {
    const L = SmileLayout;
    const min = g[L.ScaleMinIndex] * Percent;
    const max = g[L.ScaleMaxIndex] * Percent;
    if (!(max > min)) {
        return { min, max, values: [], texts: [] };
    }
    const values = ticks(min, max, YTicks).filter((value) => value >= min - 1e-9 && value <= max + 1e-9);
    return { min, max, values, texts: values.map(plain) };
}

// The surface's caption: the masked cells, singular at 1, none at 0.
function undefinedCaption(data, count) {
    if (!(count > 0)) {
        return null;
    }
    return count === 1 ? data.captionUndefinedOne : fill(data.captionUndefined, count);
}

// A held panel's tag: the wide text from 768 px (wideQuery), else data-tag-held-narrow.
function heldTag(data, wide) {
    return wideQuery.matches ? wide : data.tagHeldNarrow;
}

// The compact box (a card): the smile plot over the whole box at 2:1, as core's.
function compactMetrics(width) {
    return { compact: true, width, height: width / 2, plot: { x: 0, y: 0, w: width, h: width / 2 }, scale: width / ViewBoxWidth };
}

// The smile kind's box (spec Q-069, Stage module). Top to bottom: the smile chart (ViewBoxHeight x
// scale) under PadTop with its x labels' row and title; when layout [16] > 0, ChartGapRem and the
// term structure and the surface (measureSmallPair, term structure left), each under a heading row:
// the term structure's the heading's mb-1 and an empty row's mb-1; the surface's the heading's mb-1,
// the caption shown wrapped at its column and CaptionGapRem. The surface's colour bar column (a
// gap, the bar, a gap, the labels) is taken from its plot's right.
function measureSmile(stage, width, chart, fonts) {
    const L = SmileLayout;
    const { g, l } = stage.target;
    if ((l[L.FlagsIndex] & SmileFlagCompact) !== 0) {
        return compactMetrics(width);
    }

    const context = stage.context;
    const rem = tokens.rootPx;
    const gap = ColumnGapRem * rem;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const data = stage.canvas.dataset;
    const titles = yTitlesSmile(stage.target, stage.canvas);
    const axes = smileAxes(g);

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const widest = labelColumnPx(axes.y.texts);
    const { lines: [lines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * gap, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(titles.plot, plot.h, tickSpan)] };
    });

    const units = Math.max(0, l[L.SmallPlotHeightIndex]);
    let height = plot.y + plot.h + under;
    let secondPlot = null;
    let thirdPlot = null;
    let scaleBar = null;
    let secondCaptionRow = 0;
    let thirdCaptionRow = 0;
    let pairTitles = {};
    if (units > 0) {
        const caption = undefinedCaption(data, l[L.UndefinedCountIndex]);
        const rowOf = (text, maxWidth) => {
            context.font = `${captionSize}px ${tokens.fontSans}`;
            return captionRowPx(text ? wrapCaption(context, text, maxWidth).length : 0, captionLine);
        };
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            height + ChartGapRem * rem,
            axes.y.texts,
            axes.t.texts,
            units,
            units,
            (HeadingMarginRem + CaptionGapRem) * rem,
            (plotWidth, columnWidth) => (HeadingMarginRem + CaptionGapRem) * rem + rowOf(caption, columnWidth),
            titles.secondPlot,
            titles.thirdPlot,
            SmallPlotMinRem * rem);
        secondPlot = pair.secondPlot;
        secondCaptionRow = pair.secondCaptionRow;
        thirdCaptionRow = pair.thirdCaptionRow;
        height = pair.height;
        pairTitles = pair.yTitles;

        // The colour bar's column at the surface plot's right: a gap, the bar, a gap, the labels.
        context.font = `${fonts.tick}px ${tokens.fontMono}`;
        const scaleColumn = gap + ScaleBarPx + gap + labelColumnPx(scaleTicks(g).texts);
        const surface = pair.thirdPlot;
        if (surface && surface.w > scaleColumn) {
            thirdPlot = { ...surface, w: surface.w - scaleColumn };
            scaleBar = { x: thirdPlot.x + thirdPlot.w + gap, y: thirdPlot.y, w: ScaleBarPx, h: thirdPlot.h };
        } else {
            thirdPlot = surface;
        }
    }

    return {
        compact: false,
        smile: true,
        width,
        height,
        plot,
        secondPlot,
        thirdPlot,
        scaleBar,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        secondCaptionRow,
        thirdCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, titles.plot, plot.h + tickSpan, lines, 0),
            ...pairTitles,
        },
    };
}

function drawSmileFrame(context, metrics, frame, alpha, canvas) {
    if (!metrics.plot) {
        return;
    }

    const data = canvas.dataset;

    // The stage box: nothing of this frame is drawn outside it.
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";

    drawSmile(context, metrics, frame, data, alpha);
    if (!metrics.compact && metrics.smile) {
        drawTerm(context, metrics, frame, data, alpha);
        drawSurface(context, metrics, frame, data, alpha);
    }

    context.restore();
}

// Clips to a plot inflated by PlotClipPx: data beyond the axes is cut at the plot's edge.
function clipToPlot(context, plot) {
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
}

// The alpha of a panel's data: reduced while it is held.
function heldAlpha(flags, bit, alpha) {
    return (flags & bit) !== 0 ? alpha * HeldSurfaceAlpha : alpha;
}

// A line through count points, point i at (xAt(i), yAt(i)) on map: colour, width in px, dash, with
// the line glow (dark only). A point whose x or y is not finite starts a new run (a gap).
function strokeRun(context, metrics, map, count, xAt, yAt, colour, width, dash, alpha) {
    if (count < 2 || !(alpha > 0)) {
        return;
    }
    context.globalAlpha = alpha;
    context.strokeStyle = colour;
    context.lineWidth = width;
    context.setLineDash(dash);
    const glowing = glow(context, metrics, colour, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.beginPath();
    let open = false;
    for (let i = 0; i < count; i++) {
        const x = xAt(i);
        const y = yAt(i);
        if (!Number.isFinite(x) || !Number.isFinite(y)) {
            open = false;
            continue;
        }
        if (open) {
            context.lineTo(map.X(x), map.Y(y));
        } else {
            context.moveTo(map.X(x), map.Y(y));
            open = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// A filled dot of DotRadiusPx at (x, y) in colour with a surface outline and the marker glow.
function drawDot(context, metrics, x, y, colour, alpha) {
    context.globalAlpha = alpha;
    context.beginPath();
    context.arc(x, y, DotRadiusPx, 0, Math.PI * 2);
    context.fillStyle = colour;
    const glowing = glow(context, metrics, colour, tokens.glowMarkerBlur, tokens.glowMarkerAlpha);
    context.fill();
    if (glowing) {
        noGlow(context);
    }
    context.strokeStyle = tokens.surface;
    context.lineWidth = DotOutlinePx;
    context.setLineDash([]);
    context.stroke();
}

// A label at the chart caption size centred vertically on y, aligned at x, in colour on a surface
// backing at 0.85 of alpha.
function drawBackedLabel(context, metrics, x, y, align, text, colour, alpha) {
    if (!text) {
        return;
    }
    const { captionSize, captionLine } = metrics;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    const left = align === "end" ? x - width : x;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(left - 2, y - captionLine / 2, width + 4, captionLine);
    context.globalAlpha = alpha;
    context.fillStyle = colour;
    context.textAlign = align;
    context.textBaseline = "middle";
    context.fillText(text, x, y);
    context.textBaseline = "alphabetic";
}

// A small chart's heading in its row, whose bottom is rowBottom, from left, with FIN-03's Q pill one
// column gap after it, centred on the row.
function drawPilledHeading(context, metrics, left, rowBottom, text, alpha) {
    if (!text) {
        return;
    }
    drawHeading(context, metrics, { left, y: rowBottom }, text, alpha);
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = left + context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - (metrics.titleLine + metrics.captionLine) / 2, MeasureLetter, tokens.measureQ, tokens);
}

// The smile's maturity labels at the lines' ends (ends: { x, y, last, text }, x and y in px, last
// the end's strike index): each right-aligned half a column gap left of its line's last defined
// point, just above the highest end among the lines that end at the same strike, kept a caption
// line apart by spread() upwards (on the label tops measured from the plot's bottom: a label is
// pushed above its neighbour below, the lowest end lowest on a tie) and inside the plot
// (Lab15StageSvg's MaturityLabels).
function drawMaturityLabels(context, metrics, plot, ends, alpha) {
    if (ends.length === 0) {
        return;
    }
    const line = metrics.captionLine;
    const length = Math.max(0, plot.h - line);
    const placed = ends
        .map((end) => ({ ...end, bottom: Math.min(...ends.filter((other) => other.last === end.last).map((other) => other.y)) - 2 }))
        .sort((a, b) => b.y - a.y);
    const fromBottom = spread(placed.map((label) => length - (label.bottom - line - plot.y)), length, line);
    const gap = ColumnGapRem * tokens.rootPx / 2;
    placed.forEach((label, i) => {
        const top = plot.y + length - fromBottom[i];
        drawBackedLabel(context, metrics, label.x - gap, top + line / 2, "end", label.text, tokens.theory, alpha);
    });
}

// The smile chart: grid, the at-the-money line, the three smiles, the skew dots, the axes, the
// labels and, with flag bit 4, the held tag. A compact stage draws the three smiles only.
function drawSmile(context, metrics, frame, data, alpha) {
    const L = SmileLayout;
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const axes = smileAxes(g);
    const { xMin, xMax, yMin, yMax } = axes;
    if (!(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > yMin)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const noData = (flags & SmileFlagNoData) !== 0;
    const lineAlpha = compact ? alpha : heldAlpha(flags, SmileFlagSmileHeld, alpha);
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, yMin, yMax);
    const atmShown = !compact && AtmMoneyness >= xMin && AtmMoneyness <= xMax;
    if (!compact) {
        drawGrid(context, plot, axes.xGrid, axes.yGrid, map.X, map.Y, [], alpha);
    }

    const strikes = l[L.StrikeCountIndex];
    const maturities = l[L.MaturityCountIndex];
    const at = l[L.SmileOffsetIndex];
    const strikeAt = (i) => strikes > 1 ? xMin + (xMax - xMin) * i / (strikes - 1) : NaN;
    const ends = [];

    context.save();
    clipToPlot(context, plot);
    if (atmShown) {
        const x = crisp(map.X(AtmMoneyness));
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = ReferencePx;
        context.setLineDash(ReferenceDash);
        context.beginPath();
        context.moveTo(x, plot.y);
        context.lineTo(x, plot.y + plot.h);
        context.stroke();
        context.setLineDash([]);
    }

    if (!noData) {
        const tMax = g[L.MaturityMaxIndex];
        for (let m = 0; m < maturities; m++) {
            const row = at + m * strikes;
            strokeRun(context, plotMetrics, map, strikes, strikeAt, (i) => g[row + i] * Percent,
                tokens.theory, tokens.strokeTheory, SmileDashes[Math.min(m, SmileDashes.length - 1)], lineAlpha);
            let last = strikes - 1;
            while (last >= 0 && !Number.isFinite(g[row + last])) {
                last--;
            }
            if (last >= 0) {
                // Row m is the maturity T / 2^(maturities - 1 - m): T/4, T/2, T.
                ends.push({
                    x: map.X(strikeAt(last)),
                    y: map.Y(g[row + last] * Percent),
                    last,
                    text: fill(data.labelMaturity, rowMaturity(tMax, m, maturities)),
                });
            }
        }

        if (!compact) {
            // The skew readout's points on the T line, markers [1] and [2].
            const markers = l[L.MarkersOffsetIndex];
            for (const [strike, value] of [[SkewLow, g[markers + 1]], [SkewHigh, g[markers + 2]]]) {
                if (Number.isFinite(value) && strike >= xMin && strike <= xMax) {
                    drawDot(context, plotMetrics, map.X(strike), map.Y(value * Percent), tokens.theory, lineAlpha);
                }
            }
        }
    }
    context.restore();
    if (compact) {
        return;
    }

    const yTitle = yTitleOf(context, metrics, "plot", data.axisVolatility);
    drawPlotAxes(context, plotMetrics, map, axes.x.ticks, axes.y.ticks, data.axisStrike, yTitle.lines, alpha, yTitle.left,
        { x: axes.x, y: axes.y });
    if (atmShown) {
        drawBackedLabel(context, metrics, map.X(AtmMoneyness) + ColumnGapRem * tokens.rootPx / 2,
            plot.y + metrics.captionLine / 2 + 2, "start", data.labelAtm, tokens.textMuted, alpha);
    }
    drawMaturityLabels(context, metrics, plot, ends, lineAlpha);
    if ((flags & SmileFlagSmileHeld) !== 0) {
        drawPlotTag(context, plot, heldTag(data, data.tagSmileHeldWide), 1);
    }
}

// The term structure: heading and Q pill, grid, the sqrt(theta) line, the 40-point line, the
// sqrt(v0) dot, the axes, the labels and, with flag bit 4, the held tag.
function drawTerm(context, metrics, frame, data, alpha) {
    const L = SmileLayout;
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const axes = smileAxes(g);
    const { yMin, yMax, tMax } = axes;
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(tMax > 0) || !(yMax > yMin)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const noData = (flags & SmileFlagNoData) !== 0;
    const lineAlpha = heldAlpha(flags, SmileFlagSmileHeld, alpha);
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, tMax, yMin, yMax);
    const left = plot.left ?? 0;
    drawPilledHeading(context, metrics, left, plot.y - metrics.secondCaptionRow, data.termHeading, alpha);
    drawGrid(context, plot, axes.tGrid, axes.yGrid, map.X, map.Y, [], alpha);

    const rootTheta = g[L.RootThetaIndex] * Percent;
    const rootV0 = g[L.RootV0Index] * Percent;
    const thetaShown = !noData && Number.isFinite(rootTheta) && rootTheta >= yMin && rootTheta <= yMax;
    const v0Shown = !noData && Number.isFinite(rootV0) && rootV0 >= yMin && rootV0 <= yMax;

    context.save();
    clipToPlot(context, plot);
    if (thetaShown) {
        const y = crisp(map.Y(rootTheta));
        context.globalAlpha = lineAlpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = ReferencePx;
        context.setLineDash(ReferenceDash);
        context.beginPath();
        context.moveTo(plot.x, y);
        context.lineTo(plot.x + plot.w, y);
        context.stroke();
        context.setLineDash([]);
    }
    if (!noData) {
        const at = l[L.TermOffsetIndex];
        strokeRun(context, plotMetrics, map, l[L.TermPointCountIndex],
            (j) => g[at + L.TermStride * j], (j) => g[at + L.TermStride * j + 1] * Percent,
            tokens.theory, TermLinePx, [], lineAlpha);
    }
    if (v0Shown) {
        drawDot(context, plotMetrics, map.X(0), map.Y(rootV0), tokens.theory, lineAlpha);
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.axisVolatility);
    drawPlotAxes(context, plotMetrics, map, axes.t.ticks, axes.y.ticks, data.axisMaturity, yTitle.lines, alpha, yTitle.left,
        { x: axes.t, y: axes.y });
    const gap = ColumnGapRem * tokens.rootPx / 2;
    const line = metrics.captionLine;
    if (thetaShown) {
        // Above the line at the plot's right, below it near the top.
        const y = map.Y(rootTheta);
        const labelY = y - line / 2 - 2 >= plot.y ? y - line / 2 - 2 : y + line / 2 + 2;
        drawBackedLabel(context, metrics, plot.x + plot.w - gap, labelY, "end", data.labelRootTheta, tokens.textMuted, lineAlpha);
    }
    if (v0Shown) {
        const y = map.Y(rootV0);
        const labelY = y - line / 2 - DotRadiusPx >= plot.y ? y - line / 2 - DotRadiusPx : y + line / 2 + DotRadiusPx;
        drawBackedLabel(context, metrics, plot.x + DotRadiusPx + gap, labelY, "start", data.labelRootV0, tokens.theory, lineAlpha);
    }
    if ((flags & SmileFlagSmileHeld) !== 0) {
        drawPlotTag(context, plot, heldTag(data, data.tagTermHeldWide), 1);
    }
}

// The surface: heading and Q pill, the caption, the cells on the heat ramp and the masked cells'
// hatch, the axes, the colour bar and, with flag bit 3, the held tag.
function drawSurface(context, metrics, frame, data, alpha) {
    const L = SmileLayout;
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const axes = smileAxes(g);
    const { xMin, xMax, tMax } = axes;
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(tMax > 0)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, tMax);
    const left = plot.left ?? 0;
    const headingBottom = plot.y - metrics.thirdCaptionRow;
    const rem = tokens.rootPx;
    const margins = (HeadingMarginRem + CaptionGapRem) * rem;
    drawPilledHeading(context, metrics, left, headingBottom, data.surfaceHeading, alpha);
    const caption = undefinedCaption(data, l[L.UndefinedCountIndex]);
    if (caption) {
        const top = headingBottom + HeadingMarginRem * rem;
        const row = metrics.thirdCaptionRow - margins;
        context.save();
        context.beginPath();
        context.rect(left, top, plot.x + plot.w - left, row);
        context.clip();
        drawCaptionInRow(context, metrics, left, top, plot.x + plot.w - left, caption, alpha);
        context.restore();
    }

    if ((flags & SmileFlagNoData) === 0) {
        context.save();
        clipToPlot(context, plot);
        drawCells(context, frame, map, axes, heldAlpha(flags, SmileFlagSurfaceHeld, alpha));
        context.restore();
    } else {
        drawGrid(context, plot, axes.xGrid, axes.tGrid, map.X, map.Y, [], alpha);
    }

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.axisMaturity);
    drawPlotAxes(context, plotMetrics, map, axes.x.ticks, axes.t.ticks, data.axisStrike, yTitle.lines, alpha, yTitle.left,
        { x: axes.x, y: axes.t });
    drawScale(context, metrics, g, alpha);
    if ((flags & SmileFlagSurfaceHeld) !== 0) {
        drawPlotTag(context, plot, heldTag(data, data.tagSurfaceHeldWide), 1);
    }
}

// The cells on map: a rectangle per cell in its ramp colour, edges rounded to whole px so
// neighbours meet without a seam; the cells that are not a number hatched (surface, then the
// text-muted lines clipped to them).
function drawCells(context, frame, map, axes, alpha) {
    const L = SmileLayout;
    const { g, l } = frame;
    const strikes = l[L.SurfaceStrikeCountIndex];
    const maturities = l[L.SurfaceMaturityCountIndex];
    if (strikes < 2 || maturities < 1 || !(alpha > 0)) {
        return;
    }
    const { xMin, xMax, tMax } = axes;
    const at = l[L.SurfaceOffsetIndex];
    const min = g[L.ScaleMinIndex];
    const max = g[L.ScaleMaxIndex];
    const colors = heatRamp();
    const step = (xMax - xMin) / (strikes - 1);
    const lefts = new Array(strikes);
    const rights = new Array(strikes);
    for (let i = 0; i < strikes; i++) {
        const k = xMin + step * i;
        lefts[i] = Math.round(map.X(Math.max(xMin, k - step / 2)));
        rights[i] = Math.round(map.X(Math.min(xMax, k + step / 2)));
    }

    const hatch = new Path2D();
    let hatched = false;
    context.globalAlpha = alpha;
    for (let j = 1; j <= maturities; j++) {
        const top = Math.round(map.Y(tMax * j / maturities));
        const bottom = Math.round(map.Y(tMax * (j - 1) / maturities));
        const row = at + (j - 1) * strikes;
        for (let i = 0; i < strikes; i++) {
            const value = g[row + i];
            if (Number.isFinite(value)) {
                context.fillStyle = heatColor(colors, value, min, max);
                context.fillRect(lefts[i], top, rights[i] - lefts[i], bottom - top);
            } else {
                hatch.rect(lefts[i], top, rights[i] - lefts[i], bottom - top);
                hatched = true;
            }
        }
    }

    if (!hatched) {
        return;
    }
    const { plot } = map;
    context.save();
    context.globalAlpha = alpha;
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

// The colour bar right of the surface: the ramp bottom (ScaleMin) to top (ScaleMax) and the
// volatility ticks in percent with their labels at its right.
function drawScale(context, metrics, g, alpha) {
    const bar = metrics.scaleBar;
    const { min, max, values, texts } = scaleTicks(g);
    if (!bar || !(bar.h > 0) || !(max > min)) {
        return;
    }

    const gradient = context.createLinearGradient(0, bar.y + bar.h, 0, bar.y);
    tokens.heat.forEach((color, i) => gradient.addColorStop(i / (tokens.heat.length - 1), color));
    context.globalAlpha = alpha;
    context.fillStyle = gradient;
    context.fillRect(bar.x, bar.y, bar.w, bar.h);

    const right = bar.x + bar.w;
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = tokens.strokeAxis;
    context.setLineDash([]);
    context.beginPath();
    const ys = values.map((value) => bar.y + bar.h - ((value - min) / (max - min)) * bar.h);
    for (const y of ys) {
        context.moveTo(right, crisp(y));
        context.lineTo(right + TickLength, crisp(y));
    }
    context.stroke();

    context.fillStyle = tokens.textMuted;
    context.font = `${metrics.fonts.tick}px ${tokens.fontMono}`;
    context.textAlign = "start";
    context.textBaseline = "middle";
    ys.forEach((y, i) => context.fillText(texts[i], right + ColumnGapRem * tokens.rootPx, y));
    context.textBaseline = "alphabetic";
}

export default {
    kinds: [KindSmile],
    sameShape: sameShapeSmile,
    between: betweenSmile,
    measure: measureSmile,
    draw: drawSmileFrame,
    yTitles: yTitlesSmile,
};
