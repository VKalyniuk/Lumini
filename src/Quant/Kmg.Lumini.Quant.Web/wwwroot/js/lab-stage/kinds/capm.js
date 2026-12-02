// The lab stage module of the CAPM kind (LAB09, spec Q-031, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindCapm, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    measureSmallPair, strokeTheoryLine, drawPlotAxes, linearMap, clampedMap, drawTestsHeading,
    drawCaptionRow, drawGrid, glow, noGlow, ticks, endLabels, plainProse, labelColumnPx,
    CaptionRowRem, CaptionGapRem, HeadingMarginRem, captionRowMiddle, wrapCaption,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The CAPM kind (LAB09, spec Q-031, Stage module, The scatter, The risk decomposition, The Security
// Market Line). The values are packed in data units - returns as fractions, variances as squared
// fractions - and drawn in percent ((% per month)^2 for the variances), so every tick is a round
// percent. The points are packed transformed (the exception to DEC-217): each is (x_t, y_t), plus
// R_f each when raw is on (flag bit 1), and the module draws them as they are; only the SML is
// shifted here, by SmlShift (header [14]: R_f when raw, else 0).
//
// The scatter as the stage, at the other kinds' 2:1 height, under one always-reserved caption row:
// x round ticks over [XMin, XMax], y over [YMin, YMax] (held during a drag; both hold the raw and
// the excess state, so the raw toggle translates and never rescales); the true line intercept +
// slope x (header [4], [5]) dashed theory and the OLS line (header [6], [7]) solid in the
// empirical role, 2px, only under flag bit 2, each over its own state's market range
// [XMin + SmlShift, XMax - RiskFree + SmlShift] (header [14], [15]; raw off [XMin, XMax - R_f],
// raw on [XMin + R_f, XMax]), clipped to the plot; the first P points as CapmDotPx dots in the
// empirical role at CapmDotAlpha, the newest (period P - 1) on top as a CapmNewestDotPx dot in the
// highlight role. A point beyond the axes is not drawn, never clamped; the caption row joins with
// a middle dot "{c} of {P} months beyond the chart's edges" (c = layout [4] > 0, not under
// NoData) and the DEC-54 caption (flag bit 3). Under it, ChartGapRem and the small pair (measureSmallPair; side by
// side from a 768 px viewport, stacked below), each under a heading row and one caption row: left
// the risk decomposition - the theory and the sample bar, each the systematic part at the bottom
// in the empirical role and the idiosyncratic part above it in a lighter fill, "R^2 = {0}" above
// each bar (the systematic share, two decimals), y over [0, DecompositionYMax]; an undefined
// sample part (NaN) draws no sample bar and the caption "Needs at least 2 months." -, right the
// Security Market Line - E = SmlShift + beta m_x dashed theory over [SmlXMin, SmlXMax], a faint
// theory tick at each SML asset's true (beta_i, SmlShift + beta_i m_x), the five SML assets as dots in
// the empirical role at (estimated beta, mean + SmlShift) under flag bit 4 and the studied asset
// as a highlight dot at its (Beta, AssetMean + SmlShift) when both are finite (not under NoData);
// an SML point beyond the axes is not drawn and the caption "{c} of 6 assets beyond the chart's
// edges" counts them (c = layout [13] > 0). A compact stage draws the scatter's points and both
// lines only: no grid, axes, labels, captions or small plots (DEC-147).
//
// The words are the canvas's data attributes (Text/Lab09Text): data-axis-x, data-axis-y,
// data-raw-axis-x, data-raw-axis-y (the scatter's titles, the raw pair under flag bit 1),
// data-outside ({0} c, {1} P), data-caption, data-decomposition-heading,
// data-decomposition-axis-y, data-label-theory, data-label-sample, data-share ({0} the share),
// data-needs-months, data-sml-heading, data-sml-axis-x, data-sml-axis-y, data-sml-raw-axis-y
// (under flag bit 1) and data-sml-outside ({0} c); numbers filled by plainProse().
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header:
//   [2] PointCount           P (= Prefix; 0 under NoData)
//   [3] Periods              n
//   [4] PointsOutside        the points beyond the held scatter axes
//   [5] Flags                bit 0 NoData, bit 1 Raw, bit 2 OlsLine, bit 3 HasCaption,
//                            bit 4 SmlEstimates
//   [7] PointsOffset         (= GeometryHeaderLength, 16)   [8] DecompositionOffset (= 16 + 2P)
//   [9] SmlOffset            (= DecompositionOffset + 4)
//   [12] SmallPlotHeight     both small plots' height in viewBox units (400; 0 in compact mode),
//                            relative to their own width (800)
//   [13] SmlOutside          the SML points beyond the held SML axes
// geometry (Float64Array), in data units:
//   [0] XMin [1] XMax [2] YMin [3] YMax                        the scatter (held during a drag)
//   [4] true intercept [5] true slope beta [6] OLS intercept [7] OLS slope Beta (NaN undefined)
//   [8] DecompositionYMax
//   [9] SmlXMin [10] SmlXMax [11] SmlYMin [12] SmlYMax          the SML (held during a drag)
//   [13] the SML line's slope m_x [14] SmlShift [15] RiskFree  (GeometryHeaderLength = 16)
//   PointsOffset + 2t: period t's x, y (t = 0..P-1); DecompositionOffset + 0..3: theory
//   systematic, theory idiosyncratic, sample systematic, sample idiosyncratic (NaN undefined);
//   SmlOffset + 3i: asset i's true beta, estimated beta, mean excess return (i = 0..5, the five
//   SML assets in SmlBetas order, then the studied asset; NaN undefined).

// The CAPM kind's own entries (LAB09).
const CapmLayout = Object.freeze({
    PointCountIndex: 2,
    PeriodsIndex: 3,
    PointsOutsideIndex: 4,
    FlagsIndex: 5,
    PointsOffsetIndex: 7,
    DecompositionOffsetIndex: 8,
    SmlOffsetIndex: 9,
    SmallPlotHeightIndex: 12,
    SmlOutsideIndex: 13,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    TrueInterceptIndex: 4,
    TrueSlopeIndex: 5,
    OlsInterceptIndex: 6,
    OlsSlopeIndex: 7,
    DecompositionYMaxIndex: 8,
    SmlXMinIndex: 9,
    SmlXMaxIndex: 10,
    SmlYMinIndex: 11,
    SmlYMaxIndex: 12,
    SmlSlopeIndex: 13,
    SmlShiftIndex: 14,
    RiskFreeIndex: 15,
    GeometryHeaderLength: 16,
    PointStride: 2,
    DecompositionLength: 4,
    SmlAssetCount: 6,
    SmlStride: 3,
});

// The CAPM kind's Flags (layout [5]).
const CapmFlagNoData = 1;
const CapmFlagRaw = 2;
const CapmFlagOlsLine = 4;
const CapmFlagHasCaption = 8;
const CapmFlagSmlEstimates = 16;

// Returns are drawn in percent, variances in (% per month)^2.
const CapmPercent = 100;
const CapmPercentSquared = CapmPercent * CapmPercent;

// The dots' diameters in px (the scatter's, the newest's, the SML's), the scatter dots' alpha, the
// SML theory ticks' half width in px and alpha. The decomposition's bars on its x range [0, 2]:
// theory centred at 0.5, sample at 1.5, each CapmBarWidth wide; the idiosyncratic part's fill
// alpha against the systematic part's 0.55 (paintBars'). The caption row's separator; the share's
// decimals.
const CapmDotPx = 3;
const CapmNewestDotPx = 5;
const CapmSmlDotPx = 5;
const CapmDotAlpha = 0.5;
const CapmSmlTickHalfPx = 6;
const CapmSmlTickAlpha = 0.5;
const CapmBarCentres = [0.5, 1.5];
const CapmBarWidth = 0.6;
const CapmSystematicAlpha = 0.55;
const CapmIdiosyncraticAlpha = 0.2;
const CapmCaptionSeparator = " · ";
const CapmShareDecimals = 2;

// The CAPM kind (spec Q-031, Stage module, Tweens): a morph needs the same point count P; a grow
// lets P differ.
function sameShapeCapm(a, b, withRecent) {
    return !withRecent || a.l[CapmLayout.PointCountIndex] === b.l[CapmLayout.PointCountIndex];
}

// The CAPM frame between from and to (spec Q-031, Stage module, Tweens), for a morph and a grow
// alike: at each frame's own offsets it moves the geometry header (so a raw toggle translates the
// scatter's held axes' contents and the SML's shift), the points both frames hold, the
// decomposition and the SML values; a value that is not finite in either frame takes the target's.
// The flags and counters are the target's.
function betweenCapm(from, to, e) {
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
    for (let i = 0; i < CapmLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const points = Math.min(fl[CapmLayout.PointCountIndex], tl[CapmLayout.PointCountIndex]);
    block(CapmLayout.PointsOffsetIndex, CapmLayout.PointStride * points);
    block(CapmLayout.DecompositionOffsetIndex, CapmLayout.DecompositionLength);
    block(CapmLayout.SmlOffsetIndex, CapmLayout.SmlStride * CapmLayout.SmlAssetCount);
    return { g, l: tl };
}

// A frame's ranges in display units: the scatter's and the SML's y in percent, the SML's x (beta)
// as it is, the decomposition's y in (% per month)^2.
function capmRanges(g) {
    return {
        xMin: CapmPercent * g[CapmLayout.XMinIndex],
        xMax: CapmPercent * g[CapmLayout.XMaxIndex],
        yMin: CapmPercent * g[CapmLayout.YMinIndex],
        yMax: CapmPercent * g[CapmLayout.YMaxIndex],
        decompositionYMax: CapmPercentSquared * g[CapmLayout.DecompositionYMaxIndex],
        smlXMin: g[CapmLayout.SmlXMinIndex],
        smlXMax: g[CapmLayout.SmlXMaxIndex],
        smlYMin: CapmPercent * g[CapmLayout.SmlYMinIndex],
        smlYMax: CapmPercent * g[CapmLayout.SmlYMaxIndex],
    };
}

// The y axes' label ticks (DS-20): the scatter's, the decomposition's and the SML's endLabels().
function capmYEnds(g) {
    const r = capmRanges(g);
    return {
        scatter: endLabels(ticks(r.yMin, r.yMax, 5), r.yMin, r.yMax, false, false),
        decomposition: endLabels(ticks(0, r.decompositionYMax, 5), 0, r.decompositionYMax, false, false),
        sml: endLabels(ticks(r.smlYMin, r.smlYMax, 5), r.smlYMin, r.smlYMax, false, false),
    };
}

// The scatter's and the SML's y titles of a frame: the raw ones under flag bit 1.
function capmTitles(frame, data) {
    const raw = (frame.l[CapmLayout.FlagsIndex] & CapmFlagRaw) !== 0;
    return {
        x: raw ? data.rawAxisX : data.axisX,
        y: raw ? data.rawAxisY : data.axisY,
        smlY: raw ? data.smlRawAxisY : data.smlAxisY,
    };
}

// The CAPM kind's box (spec Q-031, Stage module). Top to bottom: the caption row (CaptionRowRem and
// CaptionGapRem, always reserved; spec Q-050, A1), the scatter at the other kinds' 2:1 height
// (ViewBoxHeight x scale) with its x labels' row and its x title, which wraps at the plot's width
// as the SVG's text-center span in the plot's column (capmXTitleLines); then, when layout [12] > 0,
// ChartGapRem and the decomposition and the SML (measureSmallPair, decomposition left, each plot's
// own y-title column; the decomposition has no x title), each under a heading row and one
// always-reserved caption row (smallCaptionRow: the heading's mb-1, the caption row and its gap).
function measureCapm(stage, width, chart, fonts) {
    const context = stage.context;
    const { g, l } = stage.target;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const data = stage.canvas.dataset;
    const titles = capmTitles(stage.target, data);
    const smallCaptionRow = (HeadingMarginRem + CaptionRowRem + CaptionGapRem) * rem;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const yEnds = capmYEnds(g);
    const widest = labelColumnPx(yEnds.scatter.texts);
    const { lines: [lines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + (CaptionRowRem + CaptionGapRem) * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(titles.y, plot.h, tickSpan)] };
    });

    const units = l[CapmLayout.SmallPlotHeightIndex];
    let secondPlot = null;
    let thirdPlot = null;
    let height = plot.y + plot.h + tickSpan + titleLine * capmXTitleLines(context, fonts, titles.x, plot.w).length;
    let yTitles = {};
    if (units > 0) {
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            height + ChartGapRem * rem,
            yEnds.decomposition.texts,
            yEnds.sml.texts,
            units,
            units,
            smallCaptionRow,
            smallCaptionRow,
            data.decompositionAxisY,
            titles.smlY,
            0,
            { xTitle: [false, true], ownTitleColumns: true });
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
            plot: yTitleColumn(context, fonts, titles.y, plot.h + tickSpan, lines, 0),
            ...yTitles,
        },
    };
}

// The scatter's x title's lines: wrapped at spaces within the plot's width w at the title font, as
// the SVG's text-label span in the plot's column wraps (at least one line).
function capmXTitleLines(context, fonts, text, w) {
    context.font = `${fonts.title}px ${tokens.fontSans}`;
    const lines = wrapCaption(context, text, w);
    return lines.length > 0 ? lines : [""];
}

// A filled dot of diameter px at (x, y), added to the current path.
function traceDot(context, x, y, px) {
    const radius = px / 2;
    context.moveTo(x + radius, y);
    context.arc(x, y, radius, 0, Math.PI * 2);
}

// Whether v lies in [min, max] (a point beyond the axes is not drawn, never clamped).
function within(v, min, max) {
    return Number.isFinite(v) && v >= min && v <= max;
}

function drawCapmFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const r = capmRanges(g);
    if (!(r.xMax > r.xMin) || !(r.yMax > r.yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[CapmLayout.FlagsIndex];
    const lineMap = clampedMap(plot, r.xMin, r.xMax, r.yMin, r.yMax);
    const xTicks = ticks(r.xMin, r.xMax, 8);
    const yTicks = ticks(r.yMin, r.yMax, 5);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, lineMap.X, lineMap.Y, [], alpha);
    }

    // The two lines and the points, clipped to the plot (inflated by PlotClipPx).
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    const lineAt = (intercept, slope, x) => CapmPercent * intercept + slope * x;
    // Both lines span their own state's market range, [XMin + SmlShift, XMax - RiskFree + SmlShift]:
    // the header is lerped whole, so the span slides with the dots on a raw toggle.
    const shift = CapmPercent * g[CapmLayout.SmlShiftIndex];
    const lineFrom = r.xMin + shift;
    const lineTo = r.xMax - CapmPercent * g[CapmLayout.RiskFreeIndex] + shift;
    const trueIntercept = g[CapmLayout.TrueInterceptIndex];
    const trueSlope = g[CapmLayout.TrueSlopeIndex];
    if (Number.isFinite(trueIntercept) && Number.isFinite(trueSlope)) {
        strokeTheoryLine(context, metrics, [
            lineMap.X(lineFrom), lineMap.Y(lineAt(trueIntercept, trueSlope, lineFrom)),
            lineMap.X(lineTo), lineMap.Y(lineAt(trueIntercept, trueSlope, lineTo)),
        ], alpha);
    }
    drawCapmPoints(context, frame, linearMap(plot, r.xMin, r.xMax, r.yMin, r.yMax), r, alpha);
    const olsIntercept = g[CapmLayout.OlsInterceptIndex];
    const olsSlope = g[CapmLayout.OlsSlopeIndex];
    if ((flags & CapmFlagOlsLine) !== 0 && Number.isFinite(olsIntercept) && Number.isFinite(olsSlope)) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.empirical;
        context.lineWidth = tokens.strokeLine;
        context.setLineDash([]);
        const glowing = glow(context, metrics, tokens.empirical, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.beginPath();
        context.moveTo(lineMap.X(lineFrom), lineMap.Y(lineAt(olsIntercept, olsSlope, lineFrom)));
        context.lineTo(lineMap.X(lineTo), lineMap.Y(lineAt(olsIntercept, olsSlope, lineTo)));
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
    }
    context.restore();

    if (!compact) {
        const titles = capmTitles(frame, data);
        const yTitle = yTitleOf(context, metrics, "plot", titles.y);
        const ends = { x: endLabels(xTicks, r.xMin, r.xMax, false, false), y: endLabels(yTicks, r.yMin, r.yMax, false, false) };
        drawPlotAxes(context, metrics, lineMap, ends.x.ticks, ends.y.ticks, null, yTitle.lines, alpha, yTitle.left, ends);
        drawCapmXTitle(context, metrics, plot, titles.x, alpha);
        drawCaptionRow(context, metrics, plot, capmCaption(frame, data), alpha, captionRowMiddle(plot));
        drawCapmDecomposition(context, metrics, frame, data, flags, alpha);
        drawCapmSml(context, metrics, frame, data, flags, titles, alpha);
    }

    context.restore();
}

// The scatter's x title under its x labels' row, one centred line per wrapped line
// (capmXTitleLines), each titleLine high.
function drawCapmXTitle(context, metrics, plot, text, alpha) {
    const top = plot.y + plot.h + XLabelGapRem * tokens.rootPx + metrics.tickRow;
    const lines = capmXTitleLines(context, metrics.fonts, text, plot.w);
    context.globalAlpha = alpha;
    context.fillStyle = tokens.text;
    context.textAlign = "center";
    context.textBaseline = "middle";
    lines.forEach((line, i) => context.fillText(line, plot.x + plot.w / 2, top + (i + 0.5) * metrics.titleLine));
    context.textBaseline = "alphabetic";
}

// The scatter's points in percent on map: every one but the newest as a CapmDotPx dot in the
// empirical role at CapmDotAlpha, in one path; the newest (period P - 1) on top as a
// CapmNewestDotPx dot in the highlight role. A point beyond the axes is skipped.
function drawCapmPoints(context, frame, map, r, alpha) {
    const { g, l } = frame;
    const count = (l[CapmLayout.FlagsIndex] & CapmFlagNoData) !== 0 ? 0 : l[CapmLayout.PointCountIndex];
    if (count < 1 || !(alpha > 0)) {
        return;
    }

    const at = l[CapmLayout.PointsOffsetIndex];
    const pointAt = (t) => {
        const x = CapmPercent * g[at + CapmLayout.PointStride * t];
        const y = CapmPercent * g[at + CapmLayout.PointStride * t + 1];
        return within(x, r.xMin, r.xMax) && within(y, r.yMin, r.yMax) ? [map.X(x), map.Y(y)] : null;
    };

    context.beginPath();
    for (let t = 0; t < count - 1; t++) {
        const point = pointAt(t);
        if (point) {
            traceDot(context, point[0], point[1], CapmDotPx);
        }
    }
    context.globalAlpha = alpha * CapmDotAlpha;
    context.fillStyle = tokens.empirical;
    context.fill();

    const newest = pointAt(count - 1);
    if (newest) {
        context.beginPath();
        traceDot(context, newest[0], newest[1], CapmNewestDotPx);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.highlight;
        context.fill();
    }
}

// The scatter's caption row: "{c} of {P} months beyond the chart's edges" when c > 0 (not under
// NoData) and the DEC-54 caption (flag bit 3), joined with a middle dot; empty for none.
function capmCaption(frame, data) {
    const l = frame.l;
    const flags = l[CapmLayout.FlagsIndex];
    const outside = l[CapmLayout.PointsOutsideIndex];
    const captions = [];
    if ((flags & CapmFlagNoData) === 0 && outside > 0) {
        captions.push((data.outside ?? "")
            .replace("{0}", plainProse(outside))
            .replace("{1}", plainProse(l[CapmLayout.PointCountIndex])));
    }
    if ((flags & CapmFlagHasCaption) !== 0) {
        captions.push(data.caption);
    }
    return captions.filter((caption) => caption).join(CapmCaptionSeparator);
}

// The risk decomposition (question 5): its heading, the theory and the sample bar (systematic at
// the bottom, idiosyncratic above in a lighter fill; the sample bar not when a part is undefined
// or under NoData, with the caption then), the share above each bar, the axes with the bars'
// names as the x labels.
function drawCapmDecomposition(context, metrics, frame, data, flags, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const yMax = CapmPercentSquared * g[CapmLayout.DecompositionYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(yMax > 0)) {
        return;
    }

    const noData = (flags & CapmFlagNoData) !== 0;
    const at = l[CapmLayout.DecompositionOffsetIndex];
    const parts = [0, 1, 2, 3].map((i) => CapmPercentSquared * g[at + i]);
    const bars = [
        { systematic: parts[0], idiosyncratic: parts[1] },
        noData ? null : { systematic: parts[2], idiosyncratic: parts[3] },
    ];
    const sampleUndefined = !noData && !(Number.isFinite(parts[2]) && Number.isFinite(parts[3]));
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, 2, 0, yMax);
    const yTicks = ticks(0, yMax, 5);
    drawTestsHeading(context, metrics, plot, data.decompositionHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot, sampleUndefined ? data.needsMonths : null, alpha, captionRowMiddle(plot));
    drawGrid(context, plot, [], yTicks, map.X, map.Y, [], alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    const bottom = plot.y + plot.h;
    const shares = [];
    bars.forEach((bar, i) => {
        if (!bar || !Number.isFinite(bar.systematic) || !Number.isFinite(bar.idiosyncratic)) {
            shares.push(null);
            return;
        }
        const x0 = map.X(CapmBarCentres[i] - CapmBarWidth / 2);
        const x1 = map.X(CapmBarCentres[i] + CapmBarWidth / 2);
        const total = bar.systematic + bar.idiosyncratic;
        const middle = map.Y(bar.systematic);
        const top = map.Y(total);
        context.fillStyle = tokens.empirical;
        context.globalAlpha = alpha * CapmSystematicAlpha;
        context.fillRect(x0, middle, x1 - x0, bottom - middle);
        context.globalAlpha = alpha * CapmIdiosyncraticAlpha;
        context.fillRect(x0, top, x1 - x0, middle - top);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.empiricalEdge;
        context.lineWidth = tokens.strokeBarEdge;
        context.strokeRect(x0 + 0.5, top + 0.5, Math.max(0, x1 - x0 - 1), Math.max(0, bottom - top - 1));
        shares.push(total > 0 ? { x: (x0 + x1) / 2, top, share: bar.systematic / total } : null);
    });
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.decompositionAxisY);
    const ends = {
        x: { ticks: CapmBarCentres, texts: [data.labelTheory ?? "", data.labelSample ?? ""], low: false, high: false },
        y: endLabels(yTicks, 0, yMax, false, false),
    };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, "", yTitle.lines, alpha, yTitle.left, ends);

    // "R^2 = {0}" above each bar, at the chart caption size in text-muted.
    context.globalAlpha = alpha;
    context.fillStyle = tokens.textMuted;
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    context.textAlign = "center";
    context.textBaseline = "middle";
    for (const share of shares) {
        if (share && data.share) {
            const y = Math.max(plot.y + metrics.captionLine / 2, share.top - metrics.captionLine / 2);
            context.fillText(data.share.replace("{0}", plainProse(Number(share.share.toFixed(CapmShareDecimals)))), share.x, y);
        }
    }
    context.textBaseline = "alphabetic";
}

// The Security Market Line (question 5): its heading and caption, the line E = SmlShift + beta m_x
// dashed theory, a faint theory tick at each asset's true point, the five SML assets' dots (flag
// bit 4) and the studied asset's highlight dot (not under NoData), points beyond the axes skipped,
// and the axes.
function drawCapmSml(context, metrics, frame, data, flags, titles, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const r = capmRanges(g);
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(r.smlXMax > r.smlXMin) || !(r.smlYMax > r.smlYMin)) {
        return;
    }

    const noData = (flags & CapmFlagNoData) !== 0;
    const slope = CapmPercent * g[CapmLayout.SmlSlopeIndex];
    const shift = CapmPercent * g[CapmLayout.SmlShiftIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, r.smlXMin, r.smlXMax, r.smlYMin, r.smlYMax);
    const xTicks = ticks(r.smlXMin, r.smlXMax, 5);
    const yTicks = ticks(r.smlYMin, r.smlYMax, 5);
    const outside = l[CapmLayout.SmlOutsideIndex];
    drawTestsHeading(context, metrics, plot, data.smlHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot,
        !noData && outside > 0 ? (data.smlOutside ?? "").replace("{0}", plainProse(outside)) : null, alpha,
        captionRowMiddle(plot));
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (Number.isFinite(slope) && Number.isFinite(shift)) {
        strokeTheoryLine(context, plotMetrics, [
            map.X(r.smlXMin), map.Y(shift + slope * r.smlXMin),
            map.X(r.smlXMax), map.Y(shift + slope * r.smlXMax),
        ], alpha);
    }

    const at = l[CapmLayout.SmlOffsetIndex];
    const last = CapmLayout.SmlAssetCount - 1;
    const point = (x, y) => within(x, r.smlXMin, r.smlXMax) && within(y, r.smlYMin, r.smlYMax) ? [map.X(x), map.Y(y)] : null;

    // The five SML assets' theory ticks, one path.
    context.beginPath();
    for (let i = 0; i < last; i++) {
        const beta = g[at + CapmLayout.SmlStride * i];
        const tick = point(beta, shift + slope * beta);
        if (tick) {
            context.moveTo(tick[0] - CapmSmlTickHalfPx, tick[1]);
            context.lineTo(tick[0] + CapmSmlTickHalfPx, tick[1]);
        }
    }
    context.globalAlpha = alpha * CapmSmlTickAlpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.stroke();

    if (!noData) {
        const estimateAt = (i) => point(
            g[at + CapmLayout.SmlStride * i + 1],
            CapmPercent * g[at + CapmLayout.SmlStride * i + 2] + shift);
        if ((flags & CapmFlagSmlEstimates) !== 0) {
            context.beginPath();
            for (let i = 0; i < last; i++) {
                const dot = estimateAt(i);
                if (dot) {
                    traceDot(context, dot[0], dot[1], CapmSmlDotPx);
                }
            }
            context.globalAlpha = alpha;
            context.fillStyle = tokens.empirical;
            context.fill();
        }
        const studied = estimateAt(last);
        if (studied) {
            context.beginPath();
            traceDot(context, studied[0], studied[1], CapmSmlDotPx);
            context.globalAlpha = alpha;
            context.fillStyle = tokens.highlight;
            context.fill();
        }
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "thirdPlot", titles.smlY);
    const ends = { x: endLabels(xTicks, r.smlXMin, r.smlXMax, false, false), y: endLabels(yTicks, r.smlYMin, r.smlYMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.smlAxisX, yTitle.lines, alpha, yTitle.left, ends);
}

export default {
    kinds: [KindCapm],
    sameShape: sameShapeCapm,
    between: betweenCapm,
    measure: measureCapm,
    draw: drawCapmFrame,
};
