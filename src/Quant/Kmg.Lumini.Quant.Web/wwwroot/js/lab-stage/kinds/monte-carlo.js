// The lab stage module of the Monte Carlo kind (LAB07, spec Q-024, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindMonteCarlo, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading,
    ColumnGapRem, XLabelGapRem, ChartGapRem, PlotClipPx, tokens, wideQuery, titleSpans,
    yTitleColumns, yTitleColumn, yTitleOf, measureSmallPair, crisp, paintBars, clampView,
    strokeTheoryLine, paintBand, drawPlotAxes, drawPlotText, clampedMap, drawHeading,
    TestsTriangleHalf, TestsTriangleHeight, TestsChevronArm, strokeTestsCurve, traceChevron,
    walksBarRects, drawWalksCounters, wrapCaption, drawCaptionInRow, captionRowPx, CaptionRowRem,
    CaptionGapRem, HeadingMarginRem, PadRight, decades, drawGrid, glow,
    noGlow, withAlpha, EndTolerance, ticks, plain, endLabels, plainProse, labelColumnPx,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The Monte Carlo kind (LAB07, spec Q-024, Stage module, The square, The convergence chart, The
// spread chart, DEC-165..166, DEC-169), mirroring Labs/Lab07/Lab07StageSvg.razor. The unit square
// as the stage, under an always-reserved, wrapping caption row (measureMonteCarlo): the area under the quarter circle lightly
// filled in the theory role (--quant-band-fill-alpha), past the dot limit the density raster - the
// 100 x 100 cells as one ImageData scaled onto the square without smoothing, each cell in the
// positive role when its hits are at least its misses, else the negative role, at alpha 0.5 x total
// / RasterMaxCount x RasterAlpha (so an estimator switch fades it) -, the dots as filled circles of
// MonteCarloDotPx (inside the quarter circle positive, outside negative; under mean value, flag bit
// 3, every dot empirical on the curve), the quarter circle dashed theory over them, the frame (the
// axes left and below, a border hairline all round) with ticks at 0 and 1 only, the y title "U₂"
// or "Height √(1 − U₁²)" by the estimator, and the caption "First 20 000 of {k} points ..." when
// the prefix is past the dot limit (not under NoData). Under it, from a 768 px viewport side by
// side (measureSmallPair, convergence left), each under a heading row and one always-reserved
// caption row: the convergence chart - log x from 1 to ConvergenceXMax with decade ticks, y
// [0, 4] (the estimate's bound, DEC-405) with the fixed ticks, the band π ± 1.96·√(v/k) over its
// log grid as a theory fill with 1px edges (DEC-51), clipped to the exact plot (paintBand), the line π dashed theory labelled "π" at its right end on a surface
// backing, the trace (k, RunningEstimate(k)) in the highlight role, 2px, clipped at the plot's
// edge - and the spread chart - the 40 bars filled empirical and outlined (flag bit 1 only), the
// normal curve N(π, v/k) dashed theory (prefix at least 1, NoData kept) ending at the axis, which
// stays inside [0, 4] (spec Q-045, L7b), the packed round x ticks,
// the main run's highlight triangle under the baseline at its π̂ (flag bit 0; at the nearer edge
// with an outward chevron when outside the axis), the counters at the bottom corners (flag bit 1,
// each when above 0) and the caption "{R} replicates at {k} points each", "No points yet." at
// prefix 0 or "One replicate: the spread needs at least 2." at R = 1 (none under NoData). NoData
// (flag bit 2, the DEC-54 model) draws no dots, raster, trace, bars, counters or marker; the DEC-54
// caption (layout [15]) sits in the square only. A compact stage keeps the card's box and draws the
// unit square centred in it (measure): its frame, the quarter circle with its fill and the first
// MonteCarloCompactMaxDots dots only (DEC-169). The words are the canvas's data attributes
// (Text/Lab07Text): data-axis-x, data-axis-y-hit, data-axis-y-mean, data-convergence-axis-x,
// data-convergence-axis-y, data-spread-axis-x, data-spread-axis-y, data-convergence-heading,
// data-spread-heading, data-label-pi, data-counter-below, data-counter-above,
// data-square-caption-hit, data-square-caption-mean, data-spread-caption and
// data-spread-caption-one-point (k = 1) ({0} and {1} filled by
// plainProse()), data-no-points, data-one-replicate and data-caption, with the shared data-tag-updating
// template.

// The Monte Carlo kind's own entries (LAB07).
const MonteCarloLayout = Object.freeze({
    DotCountIndex: 2,
    RasterSizeIndex: 3,
    TraceCountIndex: 4,
    ReplicatesIndex: 5,
    DotsOffsetIndex: 7,
    RasterOffsetIndex: 8,
    TraceOffsetIndex: 9,
    BarsOffsetIndex: 12,
    ConvergencePlotHeightIndex: 13,
    SpreadPlotHeightIndex: 14,
    HasCaptionIndex: 15,
    BelowIndex: 16,
    AboveIndex: 17,
    TickCountIndex: 18,
    TickOffsetIndex: 19,
    CurvePointCountIndex: 20,
    CurveOffsetIndex: 21,
    BandOffsetIndex: 22,
    FlagsIndex: 23,
    PiIndex: 0,
    MainEstimateIndex: 1,
    ConvergenceYMinIndex: 2,
    ConvergenceYMaxIndex: 3,
    ConvergenceXMaxIndex: 4,
    SpreadXMinIndex: 5,
    SpreadXMaxIndex: 6,
    SpreadYMaxIndex: 7,
    VariancePerPointIndex: 8,
    SpreadScaleIndex: 9,
    RasterMaxCountIndex: 10,
    BandZIndex: 11,
    RasterAlphaIndex: 12,
    PointsIndex: 13,
    GeometryHeaderLength: 14,
    DotStride: 3,
    CellStride: 2,
    BarStride: 3,
    BarCount: 40,
    PointStride: 2,
});

// The Monte Carlo kind's Flags (layout [23]).
const MonteCarloFlagMainMarker = 1;
const MonteCarloFlagSpread = 2;
const MonteCarloFlagNoData = 4;
const MonteCarloFlagMeanValue = 8;

// The Monte Carlo kind (spec Q-024, Stage module, Tweens): the same dots D, raster side G
// and trace points P, for a morph and a grow alike (the 40 bars and C are fixed). An
// estimator switch keeps all three, since the raster is packed under both estimators; a
// frame with another D, G or P (playback, a size change) is drawn without a tween.
function sameShapeMonteCarlo(a, b) {
    return a.l[MonteCarloLayout.DotCountIndex] === b.l[MonteCarloLayout.DotCountIndex]
        && a.l[MonteCarloLayout.RasterSizeIndex] === b.l[MonteCarloLayout.RasterSizeIndex]
        && a.l[MonteCarloLayout.TraceCountIndex] === b.l[MonteCarloLayout.TraceCountIndex];
}

// The Monte Carlo frame between from and to (spec Q-024, Stage module, Tweens), for a morph and a
// grow alike (sameShape: the same D, G and P). At each frame's own offsets it moves the geometry
// header [0..13] - RasterAlpha included, so an estimator switch fades the raster in or out - the
// dots' y (U2 to the height on the curve and back; x and the hit flag are the same point's), the
// trace's y, the 40 bars, the spread curve and the band; the cells, ticks, counters, flags and
// captions are the target's, so offsets that shift with the tick count never blend one block into
// another.
function betweenMonteCarlo(from, to, e) {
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
    for (let i = 0; i < MonteCarloLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const count = (countIndex) => Math.min(fl[countIndex], tl[countIndex]);
    const dots = count(MonteCarloLayout.DotCountIndex);
    for (let d = 0; d < dots; d++) {
        const at = MonteCarloLayout.DotStride * d + 1;
        lerpAt(fl[MonteCarloLayout.DotsOffsetIndex] + at, tl[MonteCarloLayout.DotsOffsetIndex] + at);
    }
    const trace = count(MonteCarloLayout.TraceCountIndex);
    for (let p = 0; p < trace; p++) {
        const at = MonteCarloLayout.PointStride * p + 1;
        lerpAt(fl[MonteCarloLayout.TraceOffsetIndex] + at, tl[MonteCarloLayout.TraceOffsetIndex] + at);
    }
    block(MonteCarloLayout.BarsOffsetIndex, MonteCarloLayout.BarStride * MonteCarloLayout.BarCount);
    if (fl[MonteCarloLayout.CurvePointCountIndex] === tl[MonteCarloLayout.CurvePointCountIndex]) {
        const points = MonteCarloLayout.PointStride * tl[MonteCarloLayout.CurvePointCountIndex];
        block(MonteCarloLayout.CurveOffsetIndex, points);
        block(MonteCarloLayout.BandOffsetIndex, points);
    }
    return { g, l: tl };
}

// The square's ticks on each axis (no others), and the convergence chart's fixed y ticks over the
// estimate's bound [0, 4], above zero so no grid line lands on the x axis (Lab07ChartModel.ConvergenceYTicks;
// spec Q-045, L7a, A2); endLabels adds the 0 label.
const MonteCarloSquareTicks = [0, 1];
const MonteCarloConvergenceTicks = ticks(0, 4, 5).filter((tick) => tick > 0);

// The gap in rem between the square's caption row and the half tick row above its plot, into
// which the "1" y label (centred on the plot's top edge) reaches (the SVG's mb-3; review UI-4).
const MonteCarloSquareCaptionGapRem = 0.25;

// The Monte Carlo kind's box (spec Q-024, Stage module). Top to bottom: the caption row,
// MonteCarloSquareCaptionGapRem and half a tick row (so the "1" y label clears the caption; review
// UI-4), the square, then ChartGapRem and the convergence and spread plots (measureSmallPair, convergence
// left), each under a heading row and a caption row. A caption row runs from its chart's left
// edge across the chart's full width and its caption wraps in it (review UI-1): it reserves one
// caption line at every width, at least CaptionRowRem (spec Q-047, H4b, as Q-026's SVG), more when
// the target's caption wraps to more; side by side the small plots' rows are one height, the
// spread caption's. The square is
// a 1:1 plot with its x labels' row and title: from a 768 px viewport its gutter is the y title's
// line, its widest y label (0 and 1) and two column gaps, its side at most ViewBoxHeight · scale,
// the height of the other kinds' 2:1 main plot at that width; below it its gutter is the small
// pair's shared one and its side the rest of the chart, so it is exactly as wide as the
// convergence plot stacked under it (review UI-3).
function measureMonteCarlo(stage, width, chart, fonts) {
    const context = stage.context;
    const { l } = stage.target;
    const rem = tokens.rootPx;
    const columnGap = ColumnGapRem * rem;
    const chartGap = ChartGapRem * rem;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const wide = wideQuery.matches;
    const labels = monteCarloYEnds(stage.target);
    const data = stage.canvas.dataset;
    const meanValue = (l[MonteCarloLayout.FlagsIndex] & MonteCarloFlagMeanValue) !== 0;
    const squareTitle = meanValue ? data.axisYMean : data.axisYHit;

    // The caption rows (spec Q-026, as Q-025's F22): captionLine times the most lines any reachable
    // caption wraps to at its row's width, at the run's final values (monteCarloReachableCaptions),
    // never the current k's, so a row never grows during playback; at least one line, and at least
    // CaptionRowRem (the SVG's min-h-5, spec Q-047, H4b), at every width. A small plot's row also
    // holds its heading's mb-1 above and its gap below; the convergence row is empty, so below
    // 768 px it is CaptionRowRem and beside the spread the spread's (measureSmallPair takes the larger).
    const captions = monteCarloReachableCaptions(stage.target, data);
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const rowOf = (texts, rowWidth) =>
        captionRowPx(texts.reduce((most, text) => Math.max(most, wrapCaption(context, text, rowWidth).length), 1), captionLine);
    const margins = (HeadingMarginRem + CaptionGapRem) * rem;
    const squareCaptionRow = rowOf(captions.square, chart);
    const spreadCaptionRow = margins + rowOf(captions.spread, wide ? Math.max(0, (chart + PadRight - chartGap) / 2 - PadRight) : chart);
    const squareCaptionGap = MonteCarloSquareCaptionGapRem * rem + tickRow / 2;
    const top = PadTop + squareCaptionRow + squareCaptionGap;
    const pairOf = (pairTop) => measureSmallPair(
        context,
        chart,
        fonts,
        pairTop,
        labels.convergence.texts,
        labels.spread.texts,
        l[MonteCarloLayout.ConvergencePlotHeightIndex],
        l[MonteCarloLayout.SpreadPlotHeightIndex],
        margins + CaptionRowRem * rem,
        spreadCaptionRow,
        data.convergenceAxisY,
        data.spreadAxisY);

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const squareLabels = labelColumnPx(MonteCarloSquareTicks.map(plain));
    let plot;
    let scale;
    let squareColumn;
    if (wide) {
        // The square's own y-title column (spec Q-026, as Q-025's DEC-190), sized for both
        // estimators' titles so a switch does not move the square.
        const result = yTitleColumns(context, fonts, [1], ([lines]) => {
            const gutter = Math.min(titleLine * lines + squareLabels + 2 * columnGap, chart / 2);
            const scale = (chart - gutter) / ViewBoxWidth;
            const side = Math.max(0, Math.min(chart - gutter, ViewBoxHeight * scale));
            const plot = { x: gutter, y: top, w: side, h: side };
            return {
                scale,
                plot,
                titles: [titleSpans(data.axisYHit, side, tickSpan).concat(titleSpans(data.axisYMean, side, tickSpan))],
            };
        });
        plot = result.plot;
        scale = result.scale;
        squareColumn = yTitleColumn(context, fonts, squareTitle, plot.h + tickSpan, result.lines[0], 0);
    } else {
        // Below 768 px the square takes the small pair's shared gutter and title column, so it is
        // exactly as wide as the convergence plot stacked under it (review UI-3).
        const shared = pairOf(0);
        const gutter = Math.max(shared.secondPlot.x, Math.min(titleLine + squareLabels + 2 * columnGap, chart / 2));
        const side = Math.max(0, chart - gutter);
        plot = { x: gutter, y: top, w: side, h: side };
        scale = side / ViewBoxWidth;
        squareColumn = yTitleColumn(context, fonts, squareTitle, plot.h + tickSpan, shared.yTitles.secondPlot?.n ?? 1, 0);
    }

    const { secondPlot, thirdPlot, height, secondCaptionRow, thirdCaptionRow, yTitles } = pairOf(plot.y + plot.h + under + chartGap);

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
        chart,
        squareCaptionRow,
        secondCaptionRow,
        thirdCaptionRow,
        yTitles: { plot: squareColumn, ...yTitles },
    };
}

// The Monte Carlo kind's captions reachable in a run, filled with its final values (N points, R
// replicates): the square's past the dot limit for the current estimator (when N is past it), and
// the spread's - "No points yet.", and the one-replicate note at R = 1, else the k = 1 template and
// "{R} replicates at {N} points each". The caption rows are sized from these (measureMonteCarlo).
function monteCarloReachableCaptions(frame, data) {
    const { g, l } = frame;
    const points = g[MonteCarloLayout.PointsIndex];
    const replicates = l[MonteCarloLayout.ReplicatesIndex];
    const template = (l[MonteCarloLayout.FlagsIndex] & MonteCarloFlagMeanValue) !== 0 ? data.squareCaptionMean : data.squareCaptionHit;
    const square = points > MonteCarloDotLimit ? [(template ?? "").replace("{0}", plainProse(points))] : [];
    const spread = replicates === 1
        ? [data.noPoints, data.oneReplicate]
        : [
            data.noPoints,
            (data.spreadCaptionOnePoint ?? "").replace("{0}", plainProse(replicates)).replace("{1}", plainProse(1)),
            (data.spreadCaption ?? "").replace("{0}", plainProse(replicates)).replace("{1}", plainProse(points)),
        ];
    return { square, spread };
}

// The Monte Carlo kind's captions of a frame, as drawn (null when none): the square's past the
// dot limit (not under NoData) and the spread's - "No points yet." at prefix 0, the one-replicate
// note at R = 1, else "{R} replicates at {k} points each" ("... at 1 point each" at k = 1; none
// under NoData).
function monteCarloCaptions(frame, data) {
    const l = frame.l;
    const flags = l[MonteCarloLayout.FlagsIndex];
    const noData = (flags & MonteCarloFlagNoData) !== 0;
    const prefix = l[Layout.PrefixIndex];
    const replicates = l[MonteCarloLayout.ReplicatesIndex];
    const template = (flags & MonteCarloFlagMeanValue) !== 0 ? data.squareCaptionMean : data.squareCaptionHit;
    const spreadTemplate = prefix === 1 ? data.spreadCaptionOnePoint : data.spreadCaption;
    return {
        square: !noData && prefix > MonteCarloDotLimit ? (template ?? "").replace("{0}", plainProse(prefix)) : null,
        spread: noData ? null
            : prefix === 0 ? data.noPoints
                : replicates === 1 ? data.oneReplicate
                    : (spreadTemplate ?? "").replace("{0}", plainProse(replicates)).replace("{1}", plainProse(prefix)),
    };
}

// A small plot's heading in its row above the plot's caption row, which is captionRow high (the
// heading's mb-1, the caption row and its gap).
function drawMonteCarloHeading(context, metrics, plot, text, captionRow, alpha) {
    drawHeading(context, metrics, { left: plot.left, y: plot.y - captionRow }, text, alpha);
}

// The Monte Carlo kind's y label ticks (spec Q-045, A1, A2), as drawn: the convergence plot's
// fixed ticks and the spread plot's round ticks over [0, SpreadYMax] above 0, each through
// endLabels() (the spread's 0 and top added as ends). The small pair's gutters are sized from
// their texts (measureSmallPair, labelColumnPx).
function monteCarloYEnds(frame) {
    const g = frame.g;
    const yMin = g[MonteCarloLayout.ConvergenceYMinIndex];
    const yMax = g[MonteCarloLayout.ConvergenceYMaxIndex];
    const spreadYMax = g[MonteCarloLayout.SpreadYMaxIndex];
    return {
        convergence: endLabels(MonteCarloConvergenceTicks, yMin, yMax, false, false),
        spread: endLabels(ticks(0, spreadYMax, 5).filter((tick) => tick > 0), 0, spreadYMax, false, false),
    };
}

// The square's dots: a filled circle of this diameter in px, the SVG stand-in's round-cap stroke
// width (DEC-172); a compact stage draws the first MonteCarloCompactMaxDots of them (DEC-169,
// Lab07ChartModel.SvgMaxDots). The dot limit, past which the square's caption names k
// (Lab07ChartModel.DotLimit). The raster's alpha at the fullest cell (DEC-165). The raster's side
// in cells (Lab07Raster.GridSize).
const MonteCarloDotPx = 3;
const MonteCarloDotLimit = 20000;
const MonteCarloCompactMaxDots = 2000;
const MonteCarloRasterOpacity = 0.5;
const MonteCarloRasterSide = 100;

// One offscreen canvas for the raster's ImageData, scaled onto the square (drawImage); made once.
let monteCarloRasterCanvas = null;

function drawMonteCarloFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    if (!(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[MonteCarloLayout.FlagsIndex];
    const noData = (flags & MonteCarloFlagNoData) !== 0;
    const meanValue = (flags & MonteCarloFlagMeanValue) !== 0;
    const map = {
        plot,
        X: (u) => plot.x + u * plot.w,
        Y: (v) => plot.y + plot.h - v * plot.h,
    };

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, MonteCarloSquareTicks, MonteCarloSquareTicks, map.X, map.Y, [], alpha);
    }

    fillQuarterCircle(context, map, alpha);
    if (!compact && !noData) {
        drawMonteCarloRaster(context, frame, plot, alpha);
    }
    if (!noData) {
        drawMonteCarloDots(context, frame, map, meanValue, compact ? MonteCarloCompactMaxDots : Infinity, alpha);
    }
    strokeQuarterCircle(context, metrics, map, alpha);
    strokeSquareFrame(context, plot, alpha);

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", meanValue ? data.axisYMean : data.axisYHit);
        drawPlotAxes(context, metrics, map, MonteCarloSquareTicks, MonteCarloSquareTicks, data.axisX, yTitle.lines, alpha, yTitle.left);
        drawCaptionInRow(context, metrics, 0, PadTop, metrics.chart,
            monteCarloCaptions(frame, data).square, alpha);
        if (l[MonteCarloLayout.HasCaptionIndex] === 1) {
            drawPlotText(context, metrics, plot, [data.caption], alpha);
        }
        drawMonteCarloConvergence(context, metrics, frame, data, noData, alpha);
        drawMonteCarloSpread(context, metrics, frame, data, flags, alpha);
    }

    context.restore();
}

// The area under the quarter circle x² + y² = 1, lightly filled in the theory role at the band's
// alpha, no glow.
function fillQuarterCircle(context, map, alpha) {
    const { plot } = map;
    const fill = withAlpha(tokens.theory, tokens.bandFillAlpha);
    context.globalAlpha = fill ? alpha : alpha * tokens.bandFillAlpha;
    context.fillStyle = fill ?? tokens.theory;
    context.beginPath();
    context.moveTo(plot.x, plot.y + plot.h);
    context.lineTo(plot.x, plot.y);
    context.arc(plot.x, plot.y + plot.h, plot.w, -Math.PI / 2, 0);
    context.closePath();
    context.fill();
}

// The quarter circle as the theory curve: 2px dashed, the line glow (dark only).
function strokeQuarterCircle(context, metrics, map, alpha) {
    const { plot } = map;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    context.moveTo(plot.x, plot.y);
    context.arc(plot.x, plot.y + plot.h, plot.w, -Math.PI / 2, 0);
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// The square's frame: a hairline in the border colour all round (the axes draw over its left and
// bottom edges).
function strokeSquareFrame(context, plot, alpha) {
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.border;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.strokeRect(crisp(plot.x), crisp(plot.y), Math.round(plot.w), Math.round(plot.h));
}

// The dots, oldest first (at most max): filled circles of MonteCarloDotPx, one path per role -
// under hit or miss the hits positive and the misses negative by the packed flag (R3); under mean
// value all empirical.
function drawMonteCarloDots(context, frame, map, meanValue, max, alpha) {
    const { g, l } = frame;
    const count = Math.min(l[MonteCarloLayout.DotCountIndex], max);
    if (count < 1 || !(alpha > 0)) {
        return;
    }

    const at = l[MonteCarloLayout.DotsOffsetIndex];
    const radius = MonteCarloDotPx / 2;
    const roles = meanValue
        ? [{ color: tokens.empirical, hit: null }]
        : [{ color: tokens.positive, hit: 1 }, { color: tokens.negative, hit: 0 }];
    context.globalAlpha = alpha;
    for (const role of roles) {
        context.fillStyle = role.color;
        context.beginPath();
        for (let d = 0; d < count; d++) {
            const dot = at + MonteCarloLayout.DotStride * d;
            if (role.hit !== null && (g[dot + 2] === 1 ? 1 : 0) !== role.hit) {
                continue;
            }
            const x = map.X(g[dot]);
            const y = map.Y(g[dot + 1]);
            if (!Number.isFinite(x) || !Number.isFinite(y)) {
                continue;
            }
            context.moveTo(x + radius, y);
            context.arc(x, y, radius, 0, Math.PI * 2);
        }
        context.fill();
    }
}

// The density raster past the dot limit (DEC-165): one ImageData of G x G cells, row-major from
// the top-left, each cell in the positive role when its hits are at least its misses, else the
// negative role, at alpha 0.5 x total / RasterMaxCount x RasterAlpha; scaled onto the square with
// no smoothing, so each cell is a crisp block.
function drawMonteCarloRaster(context, frame, plot, alpha) {
    const { g, l } = frame;
    const side = l[MonteCarloLayout.RasterSizeIndex];
    const max = g[MonteCarloLayout.RasterMaxCountIndex];
    const rasterAlpha = g[MonteCarloLayout.RasterAlphaIndex] * alpha;
    if (side !== MonteCarloRasterSide || !(max > 0) || !(rasterAlpha > 0)) {
        return;
    }

    const positive = rgbOf(tokens.positive) ?? [15, 159, 110];
    const negative = rgbOf(tokens.negative) ?? [214, 58, 84];
    monteCarloRasterCanvas ??= document.createElement("canvas");
    const raster = monteCarloRasterCanvas;
    if (raster.width !== side || raster.height !== side) {
        raster.width = side;
        raster.height = side;
    }
    const rasterContext = raster.getContext("2d");
    if (!rasterContext) {
        return;
    }

    const image = rasterContext.createImageData(side, side);
    const pixels = image.data;
    const at = l[MonteCarloLayout.RasterOffsetIndex];
    for (let c = 0; c < side * side; c++) {
        const hits = g[at + MonteCarloLayout.CellStride * c];
        const misses = g[at + MonteCarloLayout.CellStride * c + 1];
        const total = hits + misses;
        if (!(total > 0)) {
            continue;
        }
        const rgb = hits >= misses ? positive : negative;
        const p = 4 * c;
        pixels[p] = rgb[0];
        pixels[p + 1] = rgb[1];
        pixels[p + 2] = rgb[2];
        pixels[p + 3] = Math.round(255 * Math.min(1, MonteCarloRasterOpacity * total / max));
    }
    rasterContext.putImageData(image, 0, 0);

    context.save();
    context.globalAlpha = rasterAlpha;
    context.imageSmoothingEnabled = false;
    context.drawImage(raster, plot.x, plot.y, plot.w, plot.h);
    context.restore();
}

// The red, green and blue of a literal colour (as withAlpha reads it); null for anything else.
function rgbOf(color) {
    const rgba = withAlpha(color, 1);
    const match = rgba && /^rgba\(([\d.]+), ([\d.]+), ([\d.]+),/.exec(rgba);
    return match ? [parseFloat(match[1]), parseFloat(match[2]), parseFloat(match[3])] : null;
}

// The convergence chart (DEC-166): its heading, the band on its log grid, the line π labelled at
// its right end, the trace (none under NoData) and the axes. Its caption row stays empty.
function drawMonteCarloConvergence(context, metrics, frame, data, noData, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMax = g[MonteCarloLayout.ConvergenceXMaxIndex];
    const yMin = g[MonteCarloLayout.ConvergenceYMinIndex];
    const yMax = g[MonteCarloLayout.ConvergenceYMaxIndex];
    const pi = g[MonteCarloLayout.PiIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > 1) || !(yMax > yMin)) {
        return;
    }

    const scale = plot.w / ViewBoxWidth;
    const plotMetrics = { ...metrics, scale };
    const height = plot.h / scale;
    const logMax = Math.log10(xMax);
    const map = {
        plot,
        X: (k) => plot.x + clampView(Math.log10(k) / logMax * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (v) => plot.y + clampView(height - (v - yMin) / (yMax - yMin) * height, height) * scale,
    };
    const xTicks = decades(1, xMax);
    drawMonteCarloHeading(context, metrics, plot, data.convergenceHeading, metrics.secondCaptionRow, alpha);
    drawGrid(context, plot, xTicks, MonteCarloConvergenceTicks, map.X, map.Y, [], alpha);

    // The band pi ± 1.96 sqrt(v / k) over its own log grid.
    const count = l[MonteCarloLayout.CurvePointCountIndex];
    const bandAt = l[MonteCarloLayout.BandOffsetIndex];
    const xs = [];
    const centres = [];
    const halves = [];
    for (let j = 0; j < count; j++) {
        const point = bandAt + MonteCarloLayout.PointStride * j;
        if (Number.isFinite(g[point]) && Number.isFinite(g[point + 1])) {
            xs.push(g[point]);
            centres.push(pi);
            halves.push(g[point + 1]);
        }
    }
    paintBand(context, map, xs, centres, halves, alpha);
    const piY = map.Y(pi);
    strokeTheoryLine(context, plotMetrics, [plot.x, piY, plot.x + plot.w, piY], alpha);

    // The trace, clipped to the plot (inflated by PlotClipPx): a value outside the axis stops at
    // its edge.
    const traceCount = l[MonteCarloLayout.TraceCountIndex];
    if (!noData && traceCount > 0) {
        const traceAt = l[MonteCarloLayout.TraceOffsetIndex];
        context.save();
        context.beginPath();
        context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
        context.clip();
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = tokens.strokeLine;
        context.setLineDash([]);
        const glowing = glow(context, plotMetrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.beginPath();
        let started = false;
        for (let p = 0; p < traceCount; p++) {
            const point = traceAt + MonteCarloLayout.PointStride * p;
            const k = g[point];
            const value = g[point + 1];
            if (!(k >= 1) || !Number.isFinite(value)) {
                started = false;
                continue;
            }
            const x = map.X(k);
            const y = map.Y(value);
            if (started) {
                context.lineTo(x, y);
            } else {
                context.moveTo(x, y);
                started = true;
            }
        }
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
        context.restore();
    }

    // Both axes label their ends (spec Q-045, A1, L7c): the log x axis's 1 and N (k counts).
    const yTitle = yTitleOf(context, metrics, "secondPlot", data.convergenceAxisY);
    const ends = {
        x: endLabels(xTicks, 1, xMax, true, true),
        y: endLabels(MonteCarloConvergenceTicks, yMin, yMax, false, false),
    };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks,
        data.convergenceAxisX, yTitle.lines, alpha, yTitle.left, ends);
    drawMonteCarloPiLabel(context, metrics, plot, piY, data.labelPi, alpha);
}

// The line π's label at its right end, just above it, in the theory role on a surface backing
// (the counters' and the arcsine label's), so it reads over the band and the trace.
function drawMonteCarloPiLabel(context, metrics, plot, y, text, alpha) {
    if (!text) {
        return;
    }
    const gap = ColumnGapRem * tokens.rootPx;
    const x = plot.x + plot.w - gap / 2;
    const bottom = y - 2;
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(x - width - 2, bottom - metrics.captionLine, width + 4, metrics.captionLine);
    context.globalAlpha = alpha;
    context.fillStyle = tokens.theory;
    context.textAlign = "end";
    context.textBaseline = "bottom";
    context.fillText(text, x, bottom);
    context.textBaseline = "alphabetic";
}

// The spread chart (DEC-166, DEC-171): its heading and caption, the bars (flag bit 1), the normal
// curve (prefix at least 1), the axes with the packed x ticks, the main run's triangle (flag bit
// 0) and the counters (flag bit 1).
function drawMonteCarloSpread(context, metrics, frame, data, flags, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const xMin = g[MonteCarloLayout.SpreadXMinIndex];
    const xMax = g[MonteCarloLayout.SpreadXMaxIndex];
    const yMax = g[MonteCarloLayout.SpreadYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > 0)) {
        return;
    }

    const prefix = l[Layout.PrefixIndex];
    const hasSpread = (flags & MonteCarloFlagSpread) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, yMax);
    const tolerance = (xMax - xMin) * EndTolerance;
    const xTicks = [];
    const tickAt = l[MonteCarloLayout.TickOffsetIndex];
    for (let t = 0; t < l[MonteCarloLayout.TickCountIndex]; t++) {
        const tick = g[tickAt + t];
        // Inside the axis: a morph draws the target's ticks on the moving range.
        if (Number.isFinite(tick) && tick >= xMin - tolerance && tick <= xMax + tolerance) {
            xTicks.push(tick);
        }
    }
    const yTicks = ticks(0, yMax, 5).filter((tick) => tick > 0);
    drawMonteCarloHeading(context, metrics, plot, data.spreadHeading, metrics.thirdCaptionRow, alpha);
    drawCaptionInRow(context, metrics, plot.left, plot.y - metrics.thirdCaptionRow + HeadingMarginRem * tokens.rootPx,
        plot.x + plot.w - plot.left,
        monteCarloCaptions(frame, data).spread, alpha);

    const bars = [];
    if (hasSpread) {
        const barsAt = l[MonteCarloLayout.BarsOffsetIndex];
        for (let b = 0; b < MonteCarloLayout.BarCount; b++) {
            const bar = barsAt + MonteCarloLayout.BarStride * b;
            bars.push([g[bar], g[bar + 1], g[bar + 2]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    paintBars(context, plotMetrics, rects, alpha);
    if (prefix >= 1) {
        strokeTestsCurve(context, plotMetrics, g, l[MonteCarloLayout.CurveOffsetIndex],
            l[MonteCarloLayout.CurvePointCountIndex], map, [8, 5], "butt", alpha);
    }
    context.restore();

    // Both axes label their ends, the y its 0 (spec Q-045, A1, A2).
    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.spreadAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, 0, yMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.spreadAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if ((flags & MonteCarloFlagMainMarker) !== 0) {
        drawMonteCarloMarker(context, map, g[MonteCarloLayout.MainEstimateIndex], xMin, xMax, alpha);
    }
    if (hasSpread) {
        drawWalksCounters(context, metrics, plot, l[MonteCarloLayout.BelowIndex], l[MonteCarloLayout.AboveIndex], data, alpha);
    }
}

// The main run's π̂ (DEC-166): a highlight triangle under the baseline, its tip on the axis, as
// LAB05's latest test; clamped to the nearer edge with an outward chevron when outside the axis.
function drawMonteCarloMarker(context, map, estimate, xMin, xMax, alpha) {
    if (!Number.isFinite(estimate)) {
        return;
    }
    const side = estimate < xMin ? -1 : estimate > xMax ? 1 : 0;
    const x = map.X(Math.min(Math.max(estimate, xMin), xMax));
    const bottom = map.plot.y + map.plot.h;
    context.globalAlpha = alpha;
    context.fillStyle = tokens.highlight;
    context.beginPath();
    context.moveTo(x, bottom + 1);
    context.lineTo(x + TestsTriangleHalf, bottom + 1 + TestsTriangleHeight);
    context.lineTo(x - TestsTriangleHalf, bottom + 1 + TestsTriangleHeight);
    context.closePath();
    context.fill();
    if (side !== 0) {
        context.strokeStyle = tokens.highlight;
        context.lineWidth = 1.5;
        context.setLineDash([]);
        context.beginPath();
        traceChevron(context, x + side * (TestsTriangleHalf + 2 + TestsChevronArm), bottom + 1 + TestsTriangleHeight / 2, side, TestsChevronArm);
        context.stroke();
    }
}

export default {
    kinds: [KindMonteCarlo],
    sameShape: sameShapeMonteCarlo,
    between: betweenMonteCarlo,
    measure: measureMonteCarlo,
    draw: drawMonteCarloFrame,
};
