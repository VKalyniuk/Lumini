// The lab stage module of the Monte Carlo pricing kind (LAB10's Monte Carlo tab, spec Q-035, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindMonteCarloPricing, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading,
    ColumnGapRem, XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns,
    yTitleColumn, yTitleOf, drawPlotAxes, clampedMap, clampView, drawHeading, drawMeasurePill,
    wrapCaption, drawCaptionInRow, paintBand, paintBars, walksBarRects, drawWalksCounters,
    strokeTheoryLine, decades, drawGrid, glow, noGlow, crisp, ticks, endLabels, plain, spread, labelColumnPx,
    CharRem, CaptionGapRem, HeadingMarginRem, captionRowPx,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The Monte Carlo pricing kind (LAB10, spec Q-035, Stage module: layout v11, The Monte Carlo
// charts). Top to bottom: the convergence chart's heading row - "Monte Carlo estimate" and FIN-03's
// pill of the measure (layout [4]: Q, or P) after it (drawMeasurePill) - and its caption row, the
// convergence plot at the other kinds' 2:1 height with its x labels' row and title; then, when
// layout [14] > 0, ChartGapRem, the distribution's heading row - "Distribution of S_T" and the same
// pill - and caption row, and the histogram at full width (layout [14] x scale) with its row and
// title. Both plots share one gutter, the widest label of either, and one y-title column. Each
// heading keeps its mb-1 and each caption row wraps and its gap follows it; a row is as tall as the
// caption the parameters show (the flags), at least CaptionRowRem, so playback never resizes it and
// a parameter change may, in that frame (spec Q-050, B1, B7, DEC-426).
//
// The convergence chart (LAB07's, DEC-166, DEC-205, DEC-210): x the paths n on a log axis over
// [XMin, XMax] = [1, max(N, 10)] (held during a drag) with decade ticks, y over [YMin, YMax]; the
// band (k, lower, upper) over its own grid as a theory fill with 1px edges (DEC-51, DEC-277); the
// price line at Price dashed theory, always drawn, labelled with data-label-price and a Q pill;
// under P (flag bit 3) a second dashed line at Expected in measure-p, labelled with
// data-label-expected; the trace (k, RunningEstimateAt(k)) in the highlight role, 2px, a NaN
// estimate a gap, clipped at the plot's edge. Its caption row joins with a middle dot the P caption
// (flag bit 3) and the DEC-54 caption (flag bit 4).
//
// The distribution of S_T (DEC-275): x over [TerminalXMin, TerminalXMax], y the density over [0,
// DensityYMax]; the in-the-money region (above K for a call, below K for a put, layout [7]) tinted
// positive at alpha 0.08 and a vertical 1px strike line in text-muted labelled with
// data-label-strike, both only when K lies in the range; the 40 bars filled empirical and outlined;
// the lognormal density dashed theory at D points evenly spaced over the axis (none under
// NoDiffusion, flag bit 2, whose caption the caption row then holds); the counters "below" and
// "above" (layout [15], [16]) at the bottom corners, each when above 0.
//
// NoData (flag bit 0, the DEC-54 model above the work level) and PathsZero (flag bit 1, n = 0)
// draw no trace, no bars and no counters; the axes, band, price line and density stay. A compact
// stage draws the convergence plot only - band, price line (and the Expected line under P) and
// trace -, with no grid, axes, headings, pills or text.
//
// The kind draws only inside its own plot rectangles (metrics.plot, metrics.secondPlot; a plot the
// metrics do not have is not drawn) and clips everything to the stage box (metrics), so the
// cross-kind cross-fade of a tab switch, which paints both frames with the target kind's metrics,
// never draws outside the stage (spec Q-035, Tab switch); into the hedge kind's box of a stage
// opened Disabled (metrics.disabledBox, spec Q-050, B8) it draws nothing.
//
// The words are the canvas's data attributes (Text/Lab10Text): data-convergence-heading,
// data-convergence-axis-x, data-convergence-axis-y, data-label-price, data-label-expected,
// data-caption-measure-p, data-caption, data-distribution-heading, data-distribution-axis-x,
// data-distribution-axis-y, data-distribution-caption-no-diffusion, data-label-strike,
// data-counter-below and data-counter-above ({0} the count, filled by plainProse()).
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header, and the paths so far are the shared Prefix:
//   [2] TracePointCount      P (0 at Prefix 0 or under NoData)
//   [3] BandPointCount       B (241)
//   [4] Measure              0 Q, 1 P
//   [5] N                    the paths
//   [7] Type                 0 call, 1 put
//   [8] TraceOffset          (= GeometryHeaderLength, 10)   [9] BandOffset   [12] BarsOffset
//   [13] DensityOffset       (241 densities; 0 entries when undefined)
//   [14] HistogramPlotHeight the histogram's height in viewBox units (0 in compact mode), relative
//                            to its own width (800)
//   [15] TerminalBelow       [16] TerminalAbove   the paths beyond the terminal axis
//   [17] Flags               bit 0 NoData, bit 1 PathsZero, bit 2 NoDiffusion, bit 3 MeasureP,
//                            bit 4 HasCaption
// geometry (Float64Array), in data units:
//   [0] XMin (1) [1] XMax (max(N, 10), held) [2] YMin [3] YMax   the convergence chart
//   [4] Price (Q) [5] Expected (the measure's target) [6] TerminalXMin [7] TerminalXMax [8] K
//   [9] DensityYMax                                               (GeometryHeaderLength = 10)
//   TraceOffset + 2p: point p's k, estimate (NaN = a gap; p = 0..P-1); BandOffset + 3j: point j's
//   k, lower, upper (j = 0..B-1); BarsOffset + 3b: bar b's x0, x1, density (b = 0..39);
//   DensityOffset + c: the density at TerminalXMin + c (TerminalXMax - TerminalXMin) / (D - 1)
//   (c = 0..D-1, D = 241).

// The Monte Carlo pricing kind's own entries (LAB10, Monte Carlo).
const MonteCarloPricingLayout = Object.freeze({
    TracePointCountIndex: 2,
    BandPointCountIndex: 3,
    MeasureIndex: 4,
    PathsIndex: 5,
    TypeIndex: 7,
    TraceOffsetIndex: 8,
    BandOffsetIndex: 9,
    BarsOffsetIndex: 12,
    DensityOffsetIndex: 13,
    HistogramPlotHeightIndex: 14,
    TerminalBelowIndex: 15,
    TerminalAboveIndex: 16,
    FlagsIndex: 17,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    PriceIndex: 4,
    ExpectedIndex: 5,
    TerminalXMinIndex: 6,
    TerminalXMaxIndex: 7,
    StrikeIndex: 8,
    DensityYMaxIndex: 9,
    GeometryHeaderLength: 10,
    TraceStride: 2,
    BandStride: 3,
    BarCount: 40,
    BarStride: 3,
    DensityPointCount: 241,
});

// The Monte Carlo pricing kind's Flags (layout [17]).
const MonteCarloPricingFlagNoData = 1;
const MonteCarloPricingFlagPathsZero = 2;
const MonteCarloPricingFlagNoDiffusion = 4;
const MonteCarloPricingFlagMeasureP = 8;
const MonteCarloPricingFlagHasCaption = 16;

// Measure (layout [4]) and FIN-03's letters on the pills (LabMeasureBadge.Letter).
const MonteCarloPricingMeasureP = 1;
const MonteCarloPricingLetterQ = "Q";
const MonteCarloPricingLetterP = "P";

// Type (layout [7]).
const MonteCarloPricingTypePut = 1;

// The in-the-money tint's alpha (DEC-275); the strike line's width in px; the caption row's
// separator.
const MonteCarloPricingTintAlpha = 0.08;
const MonteCarloPricingStrikePx = 1;
const MonteCarloPricingCaptionSeparator = " · ";

// The shared y label column is never narrower than this many characters while the distribution is
// drawn: its DensityYMax rescales over playback (DEC-73), so the gutter holds still (spec Q-050, B9).
const DensityLabelMinChars = 6; // mirrors Lab10HedgeChartModel.ErrorLabelMinChars

// The Monte Carlo pricing kind (spec Q-035, Stage module): the same band point count B; the
// trace is the target's in every tween, so its count may differ.
function sameShapeMonteCarloPricing(a, b) {
    return a.l[MonteCarloPricingLayout.BandPointCountIndex] === b.l[MonteCarloPricingLayout.BandPointCountIndex];
}

// The Monte Carlo pricing frame between from and to (spec Q-035, Stage module), for a morph and a
// grow alike: at each frame's own offsets it moves the geometry header, the band, the 40 bars and
// the density (when both frames have one); the trace, flags and counters are the target's. A value
// that is not finite in either frame takes the target's.
function betweenMonteCarloPricing(from, to, e) {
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
    for (let i = 0; i < MonteCarloPricingLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const band = Math.min(fl[MonteCarloPricingLayout.BandPointCountIndex], tl[MonteCarloPricingLayout.BandPointCountIndex]);
    block(MonteCarloPricingLayout.BandOffsetIndex, MonteCarloPricingLayout.BandStride * band);
    block(MonteCarloPricingLayout.BarsOffsetIndex, MonteCarloPricingLayout.BarStride * MonteCarloPricingLayout.BarCount);
    if (hasDensity(fl) && hasDensity(tl)) {
        block(MonteCarloPricingLayout.DensityOffsetIndex, MonteCarloPricingLayout.DensityPointCount);
    }
    return { g, l: tl };
}

// Whether a frame's layout has the density curve (not under NoDiffusion).
function hasDensity(l) {
    return (l[MonteCarloPricingLayout.FlagsIndex] & MonteCarloPricingFlagNoDiffusion) === 0;
}

// The y axes' label ticks (DS-20): the convergence chart's endLabels() over [YMin, YMax] and the
// histogram's over [0, DensityYMax] above 0.
function monteCarloPricingYEnds(g) {
    const yMin = g[MonteCarloPricingLayout.YMinIndex];
    const yMax = g[MonteCarloPricingLayout.YMaxIndex];
    const densityYMax = g[MonteCarloPricingLayout.DensityYMaxIndex];
    return {
        convergence: endLabels(ticks(yMin, yMax, 5), yMin, yMax, false, false),
        distribution: endLabels(ticks(0, densityYMax, 5).filter((tick) => tick > 0), 0, densityYMax, false, false),
    };
}

// The Monte Carlo pricing kind's box (spec Q-035, Stage module). Top to bottom: the convergence
// heading row, its mb-1 (HeadingMarginRem), caption row and gap (CaptionGapRem), the convergence
// plot (ViewBoxHeight x scale) with its x labels' row and title; when layout [14] > 0, ChartGapRem,
// the distribution's heading row, mb-1, caption row and gap and the histogram (layout [14] x scale)
// at the same width with its row and title. A caption row is captionRowPx of the lines the caption
// the parameters show wraps to at the chart's width (spec Q-050, B1, B7): the convergence row the
// measure-P caption, the DEC-54 one or both joined, the distribution row the no-diffusion caption
// when sigma sqrt(T) = 0.
function measureMonteCarloPricing(stage, width, chart, fonts) {
    const context = stage.context;
    const { g, l } = stage.target;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const chartGap = ChartGapRem * rem;
    const data = stage.canvas.dataset;
    const units = Math.max(0, l[MonteCarloPricingLayout.HistogramPlotHeightIndex]);

    // Each row also holds its heading's mb-1 above and its gap below.
    const flags = l[MonteCarloPricingLayout.FlagsIndex];
    const margins = (HeadingMarginRem + CaptionGapRem) * rem;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const rowOf = (text) => captionRowPx(text ? Math.max(1, wrapCaption(context, text, chart).length) : 1, captionLine);
    const convergenceCaptionRow = margins + rowOf(convergenceCaption(flags, data));
    const distributionCaptionRow = margins + rowOf(distributionCaption(flags, data));

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const yEnds = monteCarloPricingYEnds(g);
    const labels = units > 0 ? yEnds.convergence.texts.concat(yEnds.distribution.texts) : yEnds.convergence.texts;
    const widest = units > 0 ? Math.max(labelColumnPx(labels), DensityLabelMinChars * CharRem * rem) : labelColumnPx(labels);
    const { lines: [lines], scale, plot, secondPlot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + titleLine + convergenceCaptionRow, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale, left: 0 };
        const secondTop = plot.y + plot.h + under + chartGap + PadTop + titleLine + distributionCaptionRow;
        const secondPlot = units > 0 ? { x: gutter, y: secondTop, w: plot.w, h: units * scale, left: 0 } : null;
        return {
            scale,
            plot,
            secondPlot,
            titles: [titleSpans(data.convergenceAxisY, plot.h, tickSpan)
                .concat(secondPlot ? titleSpans(data.distributionAxisY, secondPlot.h, tickSpan) : [])],
        };
    });

    return {
        compact: false,
        width,
        chart,
        height: (secondPlot ?? plot).y + (secondPlot ?? plot).h + under,
        plot,
        secondPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        distributionCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.convergenceAxisY, plot.h + tickSpan, lines, 0),
            secondPlot: secondPlot ? yTitleColumn(context, fonts, data.distributionAxisY, secondPlot.h + tickSpan, lines, 0) : null,
        },
    };
}

// Captions joined with a middle dot, the empty ones left out; null for none.
function joinCaptions(captions) {
    const shown = captions.filter((caption) => caption);
    return shown.length > 0 ? shown.join(MonteCarloPricingCaptionSeparator) : null;
}

// The convergence chart's caption by the flags: the P caption (flag bit 3) and the DEC-54 caption
// (flag bit 4), joined; null for none.
function convergenceCaption(flags, data) {
    return joinCaptions([
        (flags & MonteCarloPricingFlagMeasureP) !== 0 ? data.captionMeasureP : null,
        (flags & MonteCarloPricingFlagHasCaption) !== 0 ? data.caption : null,
    ]);
}

// The distribution's caption by the flags: the no-diffusion caption (flag bit 2); null for none.
function distributionCaption(flags, data) {
    return (flags & MonteCarloPricingFlagNoDiffusion) !== 0 ? data.distributionCaptionNoDiffusion : null;
}

// A caption in its row from top, rowHeight high (drawCaptionInRow), wrapped at the chart's width
// and clipped to the row: during a cross-fade each frame draws its own caption in the target's row
// (spec Q-050, B1).
function drawMonteCarloPricingCaption(context, metrics, top, rowHeight, text, alpha) {
    if (!text) {
        return;
    }
    context.save();
    context.beginPath();
    context.rect(0, top, metrics.width, Math.max(0, rowHeight));
    context.clip();
    drawCaptionInRow(context, metrics, 0, top, metrics.chart ?? metrics.width, text, alpha);
    context.restore();
}

function drawMonteCarloPricingFrame(context, metrics, frame, alpha, canvas) {
    const { l } = frame;
    if (!metrics.plot || metrics.disabledBox) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[MonteCarloPricingLayout.FlagsIndex];
    const measureP = l[MonteCarloPricingLayout.MeasureIndex] === MonteCarloPricingMeasureP;
    const pill = {
        letter: measureP ? MonteCarloPricingLetterP : MonteCarloPricingLetterQ,
        colour: measureP ? tokens.measureP : tokens.measureQ,
    };

    // The stage box: nothing of this frame is drawn outside it (the cross-kind cross-fade).
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";
    drawMonteCarloPricingConvergence(context, metrics, frame, data, flags, pill, alpha);
    if (!metrics.compact && metrics.secondPlot) {
        drawMonteCarloPricingDistribution(context, metrics, frame, data, flags, pill, alpha);
    }
    context.restore();
}

// The convergence chart: heading and pill, caption row, grid, band, price line (and the Expected
// line under P), trace, axes and the lines' labels.
function drawMonteCarloPricingConvergence(context, metrics, frame, data, flags, pill, alpha) {
    const plot = metrics.plot;
    const { g, l } = frame;
    const { compact } = metrics;
    const xMin = g[MonteCarloPricingLayout.XMinIndex];
    const xMax = g[MonteCarloPricingLayout.XMaxIndex];
    const yMin = g[MonteCarloPricingLayout.YMinIndex];
    const yMax = g[MonteCarloPricingLayout.YMaxIndex];
    if (!(plot.w > 0) || !(plot.h > 0) || !(xMin > 0) || !(xMax > xMin) || !(yMax > yMin)) {
        return;
    }

    const scale = plot.w / ViewBoxWidth;
    const plotMetrics = { ...metrics, scale };
    const height = plot.h / scale;
    const logMin = Math.log10(xMin);
    const logSpan = Math.log10(xMax) - logMin;
    const map = {
        plot,
        X: (k) => plot.x + clampView((Math.log10(k) - logMin) / logSpan * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (v) => plot.y + clampView(height - (v - yMin) / (yMax - yMin) * height, height) * scale,
    };
    const xTicks = decades(xMin, xMax);
    const yTicks = ticks(yMin, yMax, 5);
    const measureP = (flags & MonteCarloPricingFlagMeasureP) !== 0;
    const empty = (flags & (MonteCarloPricingFlagNoData | MonteCarloPricingFlagPathsZero)) !== 0;
    if (!compact) {
        // The caption row runs from under the heading's mb-1 to the gap above the plot, in this
        // kind's metrics and in the option value and hedge kinds' alike (a tab switch's cross-fade).
        const rem = tokens.rootPx;
        const headingBottom = PadTop + metrics.titleLine;
        const captionTop = headingBottom + HeadingMarginRem * rem;
        drawMonteCarloPricingHeading(context, metrics, headingBottom, data.convergenceHeading, pill, alpha);
        drawMonteCarloPricingCaption(context, metrics, captionTop, plot.y - CaptionGapRem * rem - captionTop,
            convergenceCaption(flags, data), alpha);
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    // The band (k, lower, upper) over its own grid.
    const bandCount = l[MonteCarloPricingLayout.BandPointCountIndex];
    const bandAt = l[MonteCarloPricingLayout.BandOffsetIndex];
    const xs = [];
    const centres = [];
    const halves = [];
    for (let j = 0; j < bandCount; j++) {
        const point = bandAt + MonteCarloPricingLayout.BandStride * j;
        const k = g[point];
        const lower = g[point + 1];
        const upper = g[point + 2];
        if (k > 0 && Number.isFinite(lower) && Number.isFinite(upper)) {
            xs.push(k);
            centres.push((lower + upper) / 2);
            halves.push((upper - lower) / 2);
        }
    }
    paintBand(context, map, xs, centres, halves, alpha);

    // The price line, the Expected line under P and the trace, clipped to the plot (inflated by
    // PlotClipPx): a value outside the axis stops at its edge.
    const price = g[MonteCarloPricingLayout.PriceIndex];
    const expected = g[MonteCarloPricingLayout.ExpectedIndex];
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (Number.isFinite(price)) {
        strokeTheoryLine(context, plotMetrics, [plot.x, map.Y(price), plot.x + plot.w, map.Y(price)], alpha);
    }
    if (measureP && Number.isFinite(expected)) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.measureP;
        context.lineWidth = tokens.strokeLine;
        context.setLineDash([8, 5]);
        context.beginPath();
        context.moveTo(plot.x, map.Y(expected));
        context.lineTo(plot.x + plot.w, map.Y(expected));
        context.stroke();
        context.setLineDash([]);
    }
    const traceCount = l[MonteCarloPricingLayout.TracePointCountIndex];
    if (!empty && traceCount > 0) {
        strokeMonteCarloPricingTrace(context, plotMetrics, g, l[MonteCarloPricingLayout.TraceOffsetIndex], traceCount, map, alpha);
    }
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.convergenceAxisY);
        const yEnds = endLabels(yTicks, yMin, yMax, false, false);
        drawPlotAxes(context, plotMetrics, map, xTicks, yEnds.ticks, data.convergenceAxisX, yTitle.lines, alpha, yTitle.left,
            { x: { ticks: xTicks, texts: xTicks.map(plain), low: false, high: false }, y: yEnds });
        drawMonteCarloPricingLineLabels(context, metrics, map, [
            Number.isFinite(price) ? { text: data.labelPrice, y: price, color: tokens.theory, pill: { letter: MonteCarloPricingLetterQ, colour: tokens.measureQ } } : null,
            measureP && Number.isFinite(expected) ? { text: data.labelExpected, y: expected, color: tokens.measureP, pill: null } : null,
        ], alpha);
    }
}

// The trace (k, estimate) in the highlight role, 2px with the line glow; a point whose k is below
// 1 or whose estimate is not finite starts a new run.
function strokeMonteCarloPricingTrace(context, metrics, g, at, count, map, alpha) {
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.highlight;
    context.lineWidth = tokens.strokeLine;
    context.setLineDash([]);
    const glowing = glow(context, metrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.beginPath();
    let started = false;
    for (let p = 0; p < count; p++) {
        const point = at + MonteCarloPricingLayout.TraceStride * p;
        const k = g[point];
        const value = g[point + 1];
        if (!(k >= 1) || !Number.isFinite(value)) {
            started = false;
            continue;
        }
        if (started) {
            context.lineTo(map.X(k), map.Y(value));
        } else {
            context.moveTo(map.X(k), map.Y(value));
            started = true;
        }
    }
    context.stroke();
    if (glowing) {
        noGlow(context);
    }
}

// The lines' labels inside the plot at its right edge minus one column gap, each just above its
// line and kept apart by spread() (drawEndLabels' rule), on a surface backing; a label with a pill
// has it after the text. labels: { text, y, color, pill } or null; one whose text or y is missing,
// or whose line is off the axis, is not drawn.
function drawMonteCarloPricingLineLabels(context, metrics, map, labels, alpha) {
    const { plot } = map;
    const shown = labels.filter((label) => label && label.text && Number.isFinite(label.y)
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
        const pillWidth = label.pill ? Math.max(captionLine, context.measureText(label.pill.letter).width + gap / 2) : 0;
        const textRight = label.pill ? right - pillWidth - gap / 2 : right;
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
        if (label.pill) {
            drawMeasurePill(context, textRight + gap / 2, top, label.pill.letter, label.pill.colour, tokens);
        }
    });
}

// The distribution of S_T: heading and pill, caption row, the in-the-money tint and the strike
// line (K in range), the bars, the density, the axes and the counters.
function drawMonteCarloPricingDistribution(context, metrics, frame, data, flags, pill, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[MonteCarloPricingLayout.TerminalXMinIndex];
    const xMax = g[MonteCarloPricingLayout.TerminalXMaxIndex];
    const yMax = g[MonteCarloPricingLayout.DensityYMaxIndex];
    if (!(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > 0)) {
        return;
    }

    const empty = (flags & (MonteCarloPricingFlagNoData | MonteCarloPricingFlagPathsZero)) !== 0;
    const noDiffusion = (flags & MonteCarloPricingFlagNoDiffusion) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(0, yMax, 5).filter((tick) => tick > 0);
    const strike = g[MonteCarloPricingLayout.StrikeIndex];
    const strikeShown = Number.isFinite(strike) && strike >= xMin && strike <= xMax;
    // The caption row holds its heading's mb-1 above and its gap below.
    const headingBottom = plot.y - metrics.distributionCaptionRow;
    drawMonteCarloPricingHeading(context, metrics, headingBottom, data.distributionHeading, pill, alpha);
    drawMonteCarloPricingCaption(context, metrics, headingBottom + HeadingMarginRem * tokens.rootPx,
        metrics.distributionCaptionRow - (HeadingMarginRem + CaptionGapRem) * tokens.rootPx,
        distributionCaption(flags, data), alpha);

    const bars = [];
    if (!empty) {
        const barsAt = l[MonteCarloPricingLayout.BarsOffsetIndex];
        for (let b = 0; b < MonteCarloPricingLayout.BarCount; b++) {
            const bar = barsAt + MonteCarloPricingLayout.BarStride * b;
            bars.push([g[bar], g[bar + 1], g[bar + 2]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (strikeShown) {
        const put = l[MonteCarloPricingLayout.TypeIndex] === MonteCarloPricingTypePut;
        const x = map.X(strike);
        context.globalAlpha = alpha * MonteCarloPricingTintAlpha;
        context.fillStyle = tokens.positive;
        if (put) {
            context.fillRect(plot.x, plot.y, x - plot.x, plot.h);
        } else {
            context.fillRect(x, plot.y, plot.x + plot.w - x, plot.h);
        }
    }
    paintBars(context, plotMetrics, rects, alpha);
    if (!noDiffusion) {
        strokeMonteCarloPricingDensity(context, plotMetrics, g, l[MonteCarloPricingLayout.DensityOffsetIndex], map, xMin, xMax, alpha);
    }
    if (strikeShown) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = MonteCarloPricingStrikePx;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(crisp(map.X(strike)), plot.y);
        context.lineTo(crisp(map.X(strike)), plot.y + plot.h);
        context.stroke();
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.distributionAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, 0, yMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.distributionAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (strikeShown && data.labelStrike) {
        const x = map.X(strike) + ColumnGapRem * tokens.rootPx / 2;
        const y = plot.y + metrics.captionLine / 2;
        context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
        const width = context.measureText(data.labelStrike).width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(x - 2, y - metrics.captionLine / 2, width + 4, metrics.captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.textMuted;
        context.textAlign = "start";
        context.textBaseline = "middle";
        context.fillText(data.labelStrike, x, y);
        context.textBaseline = "alphabetic";
    }
    if (!empty) {
        drawWalksCounters(context, metrics, plot, l[MonteCarloPricingLayout.TerminalBelowIndex],
            l[MonteCarloPricingLayout.TerminalAboveIndex], data, alpha);
    }
}

// The lognormal density dashed theory, 2px with the line glow, at DensityPointCount points evenly
// spaced over [xMin, xMax]; a value that is not finite starts a new run.
function strokeMonteCarloPricingDensity(context, metrics, g, at, map, xMin, xMax, alpha) {
    const count = MonteCarloPricingLayout.DensityPointCount;
    const last = count - 1;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    let started = false;
    for (let c = 0; c < count; c++) {
        const y = g[at + c];
        if (!Number.isFinite(y)) {
            started = false;
            continue;
        }
        const x = map.X(xMin + (xMax - xMin) * c / last);
        if (started) {
            context.lineTo(x, map.Y(y));
        } else {
            context.moveTo(x, map.Y(y));
            started = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// A chart's heading in its row, whose bottom is rowBottom (the top of the chart's caption row),
// at the stage's left edge, and FIN-03's pill one column gap after it, centred on the row.
function drawMonteCarloPricingHeading(context, metrics, rowBottom, text, pill, alpha) {
    if (!text) {
        return;
    }
    drawHeading(context, metrics, { left: 0, y: rowBottom }, text, alpha);
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - (metrics.titleLine + metrics.captionLine) / 2, pill.letter, pill.colour, tokens);
}

export default {
    kinds: [KindMonteCarloPricing],
    sameShape: sameShapeMonteCarloPricing,
    between: betweenMonteCarloPricing,
    measure: measureMonteCarloPricing,
    draw: drawMonteCarloPricingFrame,
};
