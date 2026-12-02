// The lab stage module of the regression kind (LAB14, spec Q-066, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindRegression, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    measureSmallPair, strokeTheoryLine, drawPlotAxes, clampedMap, drawTestsHeading, drawCaptionRow,
    drawCaptionInRow, captionRowPx, drawGrid, glow, noGlow, ticks, endLabels, plainProse, labelColumnPx,
    CaptionRowRem, CaptionGapRem, HeadingMarginRem, captionRowMiddle, wrapCaption, heatRamp, heatColor,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The regression kind (LAB14, spec Q-066, Stage module, The scatter, The SSE map and the residual
// plot). Values are packed in data units and drawn as they are.
//
// The scatter as the stage, at the other kinds' 2:1 height, under one always-reserved caption row:
// x over [XMin, XMax] (header [0], [1]: [-3.3, 3.3], or [-6.6, 6.6] with the extra point, DEC-513), y over
// [YMin, YMax] (held during a drag; the trial line never sets it). Clipped to the plot: the true
// line (header [4], [5]) dashed theory; the trial line's errors - a 1px highlight segment from each
// drawn point (and the extra point) to the trial line at RegressionSegmentAlpha and, under flag
// bit 4, a true square on screen of side |e| in y-axis px against the segment, extending right and
// mirrored left where it would cross the plot's right edge, filled highlight at
// RegressionSquareFillAlpha with a 1px highlight edge; the first P points as RegressionDotPx dots
// in the empirical role at RegressionDotAlpha, the newest on top as a RegressionNewestDotPx
// highlight dot; the least-squares line (header [6], [7], flag bit 1) solid empirical 2px, the
// line without the extra point (header [10], [11], flag bit 3) dashed empirical, the regression of
// x on y (header [14], [15], flag bit 5) dotted empirical, and the trial line (header [8], [9]) in
// the highlight role, 2px. A point beyond the axes is not drawn, never clamped; the caption row
// joins with a middle dot "{c} of {P} points beyond the chart's edges" (c = layout [4] > 0, not
// under NoData) and the DEC-54 caption (flag bit 6). Over the plot, unclipped: the trial line's
// two handles at x = -2 and 2 (RegressionHandlePx highlight dots with a RegressionHandleOutlinePx
// surface outline; a handle whose y lies beyond the axis is drawn whole, centred on the nearest
// edge at its x, with LAB07's open chevron pointing out in the highlight role, DEC-511, DEC-166),
// then the extra point (flag bit 2) as a RegressionExtraDotPx highlight dot in a highlight ring.
// The handle a drag holds is drawn RegressionDraggedPx (metrics.dragging).
//
// Under it, ChartGapRem and the small pair (measureSmallPair; side by side from a 768 px viewport,
// stacked below), each under a heading row and one wrapping caption row. Left the SSE map: c0 over
// [-10, 10] (x), c1 over [-5, 5] (y), the trial sliders' ranges; the G x G cells (G =
// sqrt(ResidualsOffset - MapOffset)) coloured log10(1 + SSE / base) on the nine-stop heat ramp
// (tokens.heat) over the values of [17] and [18], base = max(Sse, 1e-12 m) - Sse the sum of the
// packed squared residuals - while [6] is finite, else max([17], 1e-12 m); with [6] finite the
// contours SSE = k L (L = [21], k in RegressionContourLevels), each the exact ellipse
// m (dc0 + XMean dc1)^2 + Sxx dc1^2 = k L - Sse about ([6], [7]) drawn through
// RegressionContourPoints points, 1px text-muted at RegressionContourAlpha, and the least-squares
// minimum as an empirical ring - outside the map drawn whole on the nearest edge point, clamped per
// axis, with the outward chevron in the empirical role; the trial point ([8], [9]) a filled
// highlight dot. Its caption: data-needs-points under MapNoData (flag bit 8), data-map-contours
// with contours, data-map-no-spread at Sxx = 0. Right the residual plot: x as the scatter's, y
// over +-ResidualMax ([16]); a 1px text-muted zero line; the residuals of the P points as empirical
// dots and the extra point's (the last) as a highlight dot. Its caption: data-needs-points under
// MapNoData, data-residuals-no-spread at Sxx = 0. NoData (flag bit 0) and MapNoData draw no cells,
// contours, ring or residuals. The heteroskedastic flag (bit 7) draws nothing.
//
// A compact stage (a card) draws the scatter's points, the true line and the least-squares line
// only: no grid, axes, labels, captions, handles, trial line or small plots, and no drag.
//
// The plot boxes: measure writes the canvas's data-plot-box (read by test/Quant/perf/measure.mjs
// only, to press at a data point) as JSON, in CSS px from the canvas's top-left corner, when it
// changes: { "scatter": { x, y, w, h, xMin, xMax, yMin, yMax }, "map": { x, y, w, h, xMin: -10,
// xMax: 10, yMin: -5, yMax: 5 } or null }; a data point (u, v) of a box sits at
// (x + w (u - xMin) / (xMax - xMin), y + h (yMax - v) / (yMax - yMin)).
//
// The drag hook (core.js, Drag): the handles are LineLeft 0, LineRight 1, Extra 2 and MapPoint 3
// (Lab14DragTarget). hit returns the handle whose RegressionHandleTargetPx square target holds
// the point and whose centre is nearest, ties going to Extra, then LineRight, then LineLeft (the
// reverse of the paint order); the extra point only with flag bit 2. move returns, from the frame
// and box at pointerdown: for a trial handle its new y - its y at pointerdown, c0 + c1 x (not the
// pinned one), plus the pointer's vertical delta in scatter data units - and 0; for the extra point
// (x_o, y_o) plus the delta; for the map point (c0, c1) plus the delta in map units.
//
// The words are the canvas's data attributes (Text/Lab14Text): data-axis-x, data-axis-y (the
// scatter's titles), data-outside ({0} c, {1} P), data-caption, data-map-heading,
// data-map-axis-x, data-map-axis-y, data-map-contours, data-map-no-spread, data-needs-points,
// data-residuals-heading, data-residuals-axis-x, data-residuals-axis-y and
// data-residuals-no-spread; numbers filled by plainProse().
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header:
//   [2] PointCount           P (= Prefix; 0 only under NoData)
//   [3] SampleSize           n
//   [4] PointsOutside        the points beyond the held scatter axes
//   [5] Flags                bit 0 NoData, 1 OlsLine, 2 Extra, 3 WithoutExtraLine, 4 Squares,
//                            5 Reverse, 6 HasCaption, 7 Heteroskedastic, 8 MapNoData
//   [7] PointsOffset         (= GeometryHeaderLength, 22)   [8] MapOffset (= 22 + 2P)
//   [9] FitCount             m
//   [12] SmallPlotHeight     both small plots' height in viewBox units (400; 0 in compact mode),
//                            relative to their own width (800)
//   [13] ResidualsOffset     (= MapOffset + G^2; P + 1 values)
// geometry (Float64Array), in data units:
//   [0] XMin [1] XMax [2] YMin [3] YMax   the scatter (held during a drag)
//   [4] true intercept [5] true slope [6] OLS intercept [7] OLS slope (NaN undefined)
//   [8] c0 [9] c1 [10] [11] the fit without the extra point (NaN when off) [12] x_o [13] y_o
//   [14] [15] the reverse line in y-on-x form (NaN when off or undefined) [16] ResidualMax
//   [17] MapSseMin [18] MapSseMax [19] XMean [20] Sxx [21] LevelBase L (GeometryHeaderLength = 22)
//   PointsOffset + 2t: point t's x, y (t = 0..P-1); MapOffset + jG + i: the SSE at
//   c0 = -10 + 20 (i + 0.5) / G, c1 = -5 + 10 (j + 0.5) / G; ResidualsOffset + t: point t's
//   residual (t = 0..P-1), the extra point's at t = P (NaN undefined).

// The regression kind's own entries (LAB14).
const RegressionLayout = Object.freeze({
    PointCountIndex: 2,
    SampleSizeIndex: 3,
    PointsOutsideIndex: 4,
    FlagsIndex: 5,
    PointsOffsetIndex: 7,
    MapOffsetIndex: 8,
    FitCountIndex: 9,
    SmallPlotHeightIndex: 12,
    ResidualsOffsetIndex: 13,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    TrueInterceptIndex: 4,
    TrueSlopeIndex: 5,
    OlsInterceptIndex: 6,
    OlsSlopeIndex: 7,
    TrialInterceptIndex: 8,
    TrialSlopeIndex: 9,
    WithoutExtraInterceptIndex: 10,
    WithoutExtraSlopeIndex: 11,
    ExtraXIndex: 12,
    ExtraYIndex: 13,
    ReverseInterceptIndex: 14,
    ReverseSlopeIndex: 15,
    ResidualMaxIndex: 16,
    MapSseMinIndex: 17,
    MapSseMaxIndex: 18,
    XMeanIndex: 19,
    SxxIndex: 20,
    LevelBaseIndex: 21,
    GeometryHeaderLength: 22,
    PointStride: 2,
});

// The regression kind's Flags (layout [5]).
const RegressionFlagNoData = 1;
const RegressionFlagOlsLine = 2;
const RegressionFlagExtra = 4;
const RegressionFlagWithoutExtraLine = 8;
const RegressionFlagSquares = 16;
const RegressionFlagReverse = 32;
const RegressionFlagHasCaption = 64;
const RegressionFlagMapNoData = 256;

// The drag handles (Lab14DragTarget), and hit's order for a tie.
const HandleLineLeft = 0;
const HandleLineRight = 1;
const HandleExtra = 2;
const HandleMapPoint = 3;
const HitOrder = [HandleExtra, HandleLineRight, HandleLineLeft, HandleMapPoint];

// The SSE map's fixed axes, the trial sliders' ranges (Q-065); the trial handles' x.
const MapC0Min = -10;
const MapC0Max = 10;
const MapC1Min = -5;
const MapC1Max = 5;
const HandleXs = [-2, 2];

// The contours: the levels as multiples of L, the points per ellipse, the floor of the colour
// base per observation (base = max(Sse, 1e-12 m)).
const RegressionContourLevels = [1.25, 1.5, 2, 3, 5, 9];
const RegressionContourPoints = 96;
const RegressionContourAlpha = 0.6;
const RegressionBaseFloor = 1e-12;

// Visual metrics (the copy's Visual metrics), px: the dots (the points', the newest's, the
// residuals', the extra point's and its ring), the dots' alpha, the trial errors' alpha, the
// squares' fill alpha, the handles (a trial handle, its outline, the map's trial point, a dragged
// handle, every handle's square target), the least-squares ring, and LAB07's chevron (arm, stroke,
// gap from the mark). The dotted line's dash; the caption row's separator.
const RegressionDotPx = 3;
const RegressionNewestDotPx = 5;
const RegressionResidualExtraPx = 5;
const RegressionExtraDotPx = 6;
const RegressionExtraRingPx = 12;
const RegressionExtraRingStrokePx = 1.5;
const RegressionDotAlpha = 0.5;
const RegressionSegmentAlpha = 0.5;
const RegressionSquareFillAlpha = 0.12;
const RegressionHandlePx = 8;
const RegressionHandleOutlinePx = 2;
const RegressionMapPointPx = 6;
const RegressionDraggedPx = 10;
const RegressionHandleTargetPx = 24;
const RegressionRingPx = 10;
const RegressionRingStrokePx = 2;
const RegressionChevronArmPx = 3;
const RegressionChevronStrokePx = 1.5;
const RegressionChevronGapPx = 2;
const RegressionDottedDash = [2, 4];
const RegressionDashedDash = [8, 5];
const RegressionCaptionSeparator = " · ";

// The regression kind (spec Q-066, Stage module, Tweens): a morph needs the same point count P; a
// grow lets P differ. The flags are left out.
function sameShapeRegression(a, b, withRecent) {
    return !withRecent || a.l[RegressionLayout.PointCountIndex] === b.l[RegressionLayout.PointCountIndex];
}

// The map's side G of a frame.
function mapSize(l) {
    return Math.round(Math.sqrt(Math.max(0, l[RegressionLayout.ResidualsOffsetIndex] - l[RegressionLayout.MapOffsetIndex])));
}

// Whether a frame has the extra point on (flag bit 2).
function extraOn(frame) {
    return (frame.l[RegressionLayout.FlagsIndex] & RegressionFlagExtra) !== 0;
}

// The regression frame between from and to (spec Q-066, Stage module, Tweens), for a morph and a
// grow alike: at each frame's own offsets it moves the geometry header (the x range and the
// lines), the points both frames hold, the map cells and the residuals both frames hold (the extra
// point's, the last, included); a value that is not finite in either frame takes the target's.
// When flag bit 2 differs the extra point fades by e (in) or 1 - e (out), at the position and
// residual of the frame it is on in (extraFade); else it is the target's. The flags and counters
// are the target's.
function betweenRegression(from, to, e) {
    const L = RegressionLayout;
    const g = to.g.slice();
    const fl = from.l;
    const tl = to.l;
    const lerpAt = (a, b) => {
        const x = from.g[a];
        const y = to.g[b];
        g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    };
    const block = (fromAt, toAt, length) => {
        for (let i = 0; i < length; i++) {
            lerpAt(fromAt + i, toAt + i);
        }
    };
    for (let i = 0; i < L.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const fromPoints = fl[L.PointCountIndex];
    const toPoints = tl[L.PointCountIndex];
    const points = Math.min(fromPoints, toPoints);
    block(fl[L.PointsOffsetIndex], tl[L.PointsOffsetIndex], L.PointStride * points);
    const size = mapSize(tl);
    if (mapSize(fl) === size) {
        block(fl[L.MapOffsetIndex], tl[L.MapOffsetIndex], size * size);
    }
    block(fl[L.ResidualsOffsetIndex], tl[L.ResidualsOffsetIndex], points);
    const fromExtra = fl[L.ResidualsOffsetIndex] + fromPoints;
    const toExtra = tl[L.ResidualsOffsetIndex] + toPoints;

    const fromOn = extraOn(from);
    const toOn = extraOn(to);
    let extraFade;
    if (fromOn === toOn) {
        lerpAt(fromExtra, toExtra);
    } else {
        // The extra point fades where the frame it is on in has it, its residual included.
        const on = toOn ? to : from;
        extraFade = toOn ? e : 1 - e;
        g[L.ExtraXIndex] = on.g[L.ExtraXIndex];
        g[L.ExtraYIndex] = on.g[L.ExtraYIndex];
        g[toExtra] = toOn ? to.g[toExtra] : from.g[fromExtra];
    }
    return extraFade === undefined ? { g, l: tl } : { g, l: tl, extraFade };
}

// The extra point's opacity in a frame: a fade's, else 1 with flag bit 2 and 0 without.
function extraAlphaOf(frame) {
    return frame.extraFade ?? (extraOn(frame) ? 1 : 0);
}

// A frame's scatter and residual ranges.
function regressionRanges(g) {
    const L = RegressionLayout;
    const residualMax = g[L.ResidualMaxIndex];
    return {
        xMin: g[L.XMinIndex],
        xMax: g[L.XMaxIndex],
        yMin: g[L.YMinIndex],
        yMax: g[L.YMaxIndex],
        residualMin: -residualMax,
        residualMax,
    };
}

// The y axes' label ticks (DS-20): the scatter's, the map's and the residuals' endLabels().
function regressionYEnds(g) {
    const r = regressionRanges(g);
    return {
        scatter: endLabels(ticks(r.yMin, r.yMax, 5), r.yMin, r.yMax, false, false),
        map: endLabels(ticks(MapC1Min, MapC1Max, 5), MapC1Min, MapC1Max, false, false),
        residuals: endLabels(ticks(r.residualMin, r.residualMax, 5), r.residualMin, r.residualMax, false, false),
    };
}

// The SSE map's caption: the needs-two caption under MapNoData, none without a result, the
// contours' caption while [6] is finite, else the no-spread caption (Sxx = 0).
function mapCaption(frame, data) {
    const flags = frame.l[RegressionLayout.FlagsIndex];
    if ((flags & RegressionFlagMapNoData) !== 0) {
        return data.needsPoints ?? "";
    }
    if ((flags & RegressionFlagNoData) !== 0) {
        return "";
    }
    return Number.isFinite(frame.g[RegressionLayout.OlsInterceptIndex]) ? data.mapContours ?? "" : data.mapNoSpread ?? "";
}

// The residual plot's caption: the needs-two caption under MapNoData, the no-spread caption at
// Sxx = 0, else none.
function residualsCaption(frame, data) {
    const flags = frame.l[RegressionLayout.FlagsIndex];
    if ((flags & RegressionFlagMapNoData) !== 0) {
        return data.needsPoints ?? "";
    }
    if ((flags & RegressionFlagNoData) !== 0 || Number.isFinite(frame.g[RegressionLayout.OlsInterceptIndex])) {
        return "";
    }
    return data.residualsNoSpread ?? "";
}

// The regression kind's box (spec Q-066, Stage module), as the CAPM kind's: the caption row
// (CaptionRowRem and CaptionGapRem, always reserved), the scatter at 2:1 with its x labels' row and
// its wrapped x title; then, when layout [12] > 0, ChartGapRem and the SSE map and the residual
// plot (measureSmallPair, the map left, each plot's own y-title column), each under a heading row
// and a wrapping caption row (the heading's mb-1, the caption's lines, at least CaptionRowRem, and
// its gap). Writes the plot boxes to data-plot-box.
function measureRegression(stage, width, chart, fonts) {
    const context = stage.context;
    const frame = stage.target;
    const { g, l } = frame;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const data = stage.canvas.dataset;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const yEnds = regressionYEnds(g);
    const widest = labelColumnPx(yEnds.scatter.texts);
    const { lines: [lines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + (CaptionRowRem + CaptionGapRem) * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(data.axisY, plot.h, tickSpan)] };
    });

    const units = l[RegressionLayout.SmallPlotHeightIndex];
    let secondPlot = null;
    let thirdPlot = null;
    let secondCaptionRow = 0;
    let thirdCaptionRow = 0;
    let height = plot.y + plot.h + tickSpan + titleLine * xTitleLines(context, fonts, data.axisX, plot.w).length;
    let yTitles = {};
    if (units > 0) {
        // A wrapping caption row at the plot's width: the heading's margin, the lines (at least
        // CaptionRowRem) and the gap.
        const captionRowOf = (text) => (plotWidth) => {
            context.font = `${captionSize}px ${tokens.fontSans}`;
            const count = wrapCaption(context, text, plotWidth).length;
            return (HeadingMarginRem + CaptionGapRem) * rem + captionRowPx(count, captionLine);
        };
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            height + ChartGapRem * rem,
            yEnds.map.texts,
            yEnds.residuals.texts,
            units,
            units,
            captionRowOf(mapCaption(frame, data)),
            captionRowOf(residualsCaption(frame, data)),
            data.mapAxisY,
            data.residualsAxisY,
            0,
            { ownTitleColumns: true });
        secondPlot = pair.secondPlot;
        thirdPlot = pair.thirdPlot;
        secondCaptionRow = pair.secondCaptionRow;
        thirdCaptionRow = pair.thirdCaptionRow;
        height = pair.height;
        yTitles = pair.yTitles;
    }

    writePlotBox(stage.canvas, plot, regressionRanges(g), secondPlot);
    return {
        compact: false,
        regression: true,
        width,
        height,
        plot,
        secondPlot,
        thirdPlot,
        secondCaptionRow,
        thirdCaptionRow,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, plot.h + tickSpan, lines, 0),
            ...yTitles,
        },
    };
}

// The canvas's data-plot-box (measure.mjs's canvasDrag), written only when it changes.
function writePlotBox(canvas, plot, r, map) {
    const round = (v) => Math.round(v * 100) / 100;
    const box = (rect, xMin, xMax, yMin, yMax) => ({
        x: round(rect.x), y: round(rect.y), w: round(rect.w), h: round(rect.h), xMin, xMax, yMin, yMax,
    });
    const text = JSON.stringify({
        scatter: box(plot, r.xMin, r.xMax, r.yMin, r.yMax),
        map: map ? box(map, MapC0Min, MapC0Max, MapC1Min, MapC1Max) : null,
    });
    if (canvas.dataset.plotBox !== text) {
        canvas.dataset.plotBox = text;
    }
}

// The scatter's x title's lines: wrapped at spaces within the plot's width w at the title font
// (at least one line), as the CAPM kind's.
function xTitleLines(context, fonts, text, w) {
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

// LAB07's open chevron (DEC-166) beside a mark of radius at (x, y), pointing out: dx, dy the
// direction (-1, 0, 1 each).
function strokeChevron(context, x, y, radius, dx, dy, colour, alpha) {
    const reach = radius + RegressionChevronGapPx + RegressionChevronArmPx;
    const tipX = x + dx * reach;
    const tipY = y + dy * reach;
    const arm = RegressionChevronArmPx;
    context.globalAlpha = alpha;
    context.strokeStyle = colour;
    context.lineWidth = RegressionChevronStrokePx;
    context.setLineDash([]);
    context.beginPath();
    if (dy !== 0) {
        context.moveTo(tipX - arm, tipY - dy * arm);
        context.lineTo(tipX, tipY);
        context.lineTo(tipX + arm, tipY - dy * arm);
    }
    if (dx !== 0) {
        context.moveTo(x + dx * reach - dx * arm, y - arm);
        context.lineTo(x + dx * reach, y);
        context.lineTo(x + dx * reach - dx * arm, y + arm);
    }
    context.stroke();
}

// The handles' centres in canvas px from a frame and its box: the trial handles pinned to the
// nearest edge (side -1 above, 1 below, 0 inside), the extra point with flag bit 2 (or fading),
// the map's trial point when the map is drawn.
function handleCentres(frame, metrics) {
    const L = RegressionLayout;
    const { g } = frame;
    const { plot } = metrics;
    const r = regressionRanges(g);
    const c0 = g[L.TrialInterceptIndex];
    const c1 = g[L.TrialSlopeIndex];
    const X = (v) => plot.x + ((v - r.xMin) / (r.xMax - r.xMin)) * plot.w;
    const Y = (v) => plot.y + ((r.yMax - v) / (r.yMax - r.yMin)) * plot.h;
    const handles = [];
    HandleXs.forEach((hx, i) => {
        const y = Y(c0 + c1 * hx);
        if (!Number.isFinite(y)) {
            return;
        }
        const side = y < plot.y ? -1 : y > plot.y + plot.h ? 1 : 0;
        handles.push({
            id: i === 0 ? HandleLineLeft : HandleLineRight,
            x: X(hx),
            y: side < 0 ? plot.y : side > 0 ? plot.y + plot.h : y,
            side,
        });
    });
    if (extraAlphaOf(frame) > 0) {
        const x = X(g[L.ExtraXIndex]);
        const y = Y(g[L.ExtraYIndex]);
        if (Number.isFinite(x) && Number.isFinite(y)) {
            handles.push({
                id: HandleExtra,
                x: Math.min(Math.max(x, plot.x), plot.x + plot.w),
                y: Math.min(Math.max(y, plot.y), plot.y + plot.h),
                side: 0,
            });
        }
    }
    const map = metrics.secondPlot;
    if (map && map.w > 0 && map.h > 0 && Number.isFinite(c0) && Number.isFinite(c1)) {
        handles.push({
            id: HandleMapPoint,
            x: map.x + ((c0 - MapC0Min) / (MapC0Max - MapC0Min)) * map.w,
            y: map.y + ((MapC1Max - c1) / (MapC1Max - MapC1Min)) * map.h,
            side: 0,
        });
    }
    return handles;
}

function drawRegressionFrame(context, metrics, frame, alpha, canvas) {
    const L = RegressionLayout;
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const r = regressionRanges(g);
    if (!(r.xMax > r.xMin) || !(r.yMax > r.yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[L.FlagsIndex];
    const map = clampedMap(plot, r.xMin, r.xMax, r.yMin, r.yMax);
    const xTicks = ticks(r.xMin, r.xMax, 8);
    const yTicks = ticks(r.yMin, r.yMax, 5);
    const extraAlpha = extraAlphaOf(frame);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    // The lines, the trial errors and the points, clipped to the plot (inflated by PlotClipPx).
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    const lineEnds = (intercept, slope) => [
        map.X(r.xMin), map.Y(intercept + slope * r.xMin), map.X(r.xMax), map.Y(intercept + slope * r.xMax),
    ];
    const defined = (intercept, slope) => Number.isFinite(intercept) && Number.isFinite(slope);
    const trueIntercept = g[L.TrueInterceptIndex];
    const trueSlope = g[L.TrueSlopeIndex];
    if (defined(trueIntercept, trueSlope)) {
        strokeTheoryLine(context, metrics, lineEnds(trueIntercept, trueSlope), alpha);
    }
    if (!compact) {
        drawTrialErrors(context, frame, map, r, alpha, extraAlpha);
    }
    drawRegressionPoints(context, frame, map, r, alpha);
    const strokeLine = (intercept, slope, colour, dash, glowing) => {
        if (!defined(intercept, slope)) {
            return;
        }
        context.globalAlpha = alpha;
        context.strokeStyle = colour;
        context.lineWidth = tokens.strokeLine;
        context.setLineDash(dash);
        const glowed = glowing && glow(context, metrics, colour, tokens.glowLineBlur, tokens.glowLineAlpha);
        const ends = lineEnds(intercept, slope);
        context.beginPath();
        context.moveTo(ends[0], ends[1]);
        context.lineTo(ends[2], ends[3]);
        context.stroke();
        context.setLineDash([]);
        if (glowed) {
            noGlow(context);
        }
    };
    if (!compact && (flags & RegressionFlagWithoutExtraLine) !== 0) {
        strokeLine(g[L.WithoutExtraInterceptIndex], g[L.WithoutExtraSlopeIndex], tokens.empirical, RegressionDashedDash, false);
    }
    if (!compact && (flags & RegressionFlagReverse) !== 0) {
        strokeLine(g[L.ReverseInterceptIndex], g[L.ReverseSlopeIndex], tokens.empirical, RegressionDottedDash, false);
    }
    if ((flags & RegressionFlagOlsLine) !== 0) {
        strokeLine(g[L.OlsInterceptIndex], g[L.OlsSlopeIndex], tokens.empirical, [], true);
    }
    if (!compact) {
        strokeLine(g[L.TrialInterceptIndex], g[L.TrialSlopeIndex], tokens.highlight, [], true);
    }
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const ends = { x: endLabels(xTicks, r.xMin, r.xMax, false, false), y: endLabels(yTicks, r.yMin, r.yMax, false, false) };
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, null, yTitle.lines, alpha, yTitle.left, ends);
        drawXTitle(context, metrics, plot, data.axisX, alpha);
        drawCaptionRow(context, metrics, plot, scatterCaption(frame, data), alpha, captionRowMiddle(plot));
        drawSseMap(context, metrics, frame, data, flags, alpha);
        drawResiduals(context, metrics, frame, data, flags, r, alpha, extraAlpha);
        drawHandles(context, metrics, frame, alpha, extraAlpha);
    }

    context.restore();
}

// The scatter's x title under its x labels' row, one centred line per wrapped line.
function drawXTitle(context, metrics, plot, text, alpha) {
    const top = plot.y + plot.h + XLabelGapRem * tokens.rootPx + metrics.tickRow;
    const lines = xTitleLines(context, metrics.fonts, text, plot.w);
    context.globalAlpha = alpha;
    context.fillStyle = tokens.text;
    context.textAlign = "center";
    context.textBaseline = "middle";
    lines.forEach((line, i) => context.fillText(line, plot.x + plot.w / 2, top + (i + 0.5) * metrics.titleLine));
    context.textBaseline = "alphabetic";
}

// The drawn points' count: P, none under NoData.
function pointCountOf(l) {
    return (l[RegressionLayout.FlagsIndex] & RegressionFlagNoData) !== 0 ? 0 : l[RegressionLayout.PointCountIndex];
}

// The trial line's errors: a segment from each drawn point (and the extra point, at its fade) to
// the trial line, and under flag bit 4 the squares of side |e| in y-axis px beside it.
function drawTrialErrors(context, frame, map, r, alpha, extraAlpha) {
    const L = RegressionLayout;
    const { g, l } = frame;
    const c0 = g[L.TrialInterceptIndex];
    const c1 = g[L.TrialSlopeIndex];
    if (!Number.isFinite(c0) || !Number.isFinite(c1)) {
        return;
    }
    const squares = (l[L.FlagsIndex] & RegressionFlagSquares) !== 0;
    const { plot } = map;
    const right = plot.x + plot.w;
    const segments = new Path2D();
    const boxes = new Path2D();
    const add = (x, y, segmentPath, boxPath) => {
        const px = map.X(x);
        const py = map.Y(y);
        const ly = map.Y(c0 + c1 * x);
        segmentPath.moveTo(px, py);
        segmentPath.lineTo(px, ly);
        if (squares) {
            const side = Math.abs(ly - py);
            const left = px + side > right ? px - side : px;
            boxPath.rect(left, Math.min(py, ly), side, side);
        }
    };
    const count = pointCountOf(l);
    const at = l[L.PointsOffsetIndex];
    for (let t = 0; t < count; t++) {
        const x = g[at + L.PointStride * t];
        const y = g[at + L.PointStride * t + 1];
        if (within(x, r.xMin, r.xMax) && within(y, r.yMin, r.yMax)) {
            add(x, y, segments, boxes);
        }
    }
    const stroke = (segmentPath, boxPath, a) => {
        if (squares) {
            context.globalAlpha = a * RegressionSquareFillAlpha;
            context.fillStyle = tokens.highlight;
            context.fill(boxPath);
            context.globalAlpha = a;
            context.strokeStyle = tokens.highlight;
            context.lineWidth = 1;
            context.setLineDash([]);
            context.stroke(boxPath);
        }
        context.globalAlpha = a * RegressionSegmentAlpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = 1;
        context.setLineDash([]);
        context.stroke(segmentPath);
    };
    stroke(segments, boxes, alpha);

    const xo = g[L.ExtraXIndex];
    const yo = g[L.ExtraYIndex];
    if (extraAlpha > 0 && Number.isFinite(xo) && Number.isFinite(yo)) {
        const segment = new Path2D();
        const box = new Path2D();
        add(xo, yo, segment, box);
        stroke(segment, box, alpha * extraAlpha);
    }
}

// The scatter's points on map: every one but the newest as a RegressionDotPx dot in the empirical
// role at RegressionDotAlpha, in one path; the newest (P - 1) on top as a RegressionNewestDotPx
// highlight dot. A point beyond the axes is skipped.
function drawRegressionPoints(context, frame, map, r, alpha) {
    const L = RegressionLayout;
    const { g, l } = frame;
    const count = pointCountOf(l);
    if (count < 1 || !(alpha > 0)) {
        return;
    }

    const at = l[L.PointsOffsetIndex];
    const pointAt = (t) => {
        const x = g[at + L.PointStride * t];
        const y = g[at + L.PointStride * t + 1];
        return within(x, r.xMin, r.xMax) && within(y, r.yMin, r.yMax) ? [map.X(x), map.Y(y)] : null;
    };

    context.beginPath();
    for (let t = 0; t < count - 1; t++) {
        const point = pointAt(t);
        if (point) {
            traceDot(context, point[0], point[1], RegressionDotPx);
        }
    }
    context.globalAlpha = alpha * RegressionDotAlpha;
    context.fillStyle = tokens.empirical;
    context.fill();

    const newest = pointAt(count - 1);
    if (newest) {
        context.beginPath();
        traceDot(context, newest[0], newest[1], RegressionNewestDotPx);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.highlight;
        context.fill();
    }
}

// The scatter's caption row: "{c} of {P} points beyond the chart's edges" when c > 0 (not under
// NoData) and the DEC-54 caption (flag bit 6), joined with a middle dot; empty for none.
function scatterCaption(frame, data) {
    const l = frame.l;
    const flags = l[RegressionLayout.FlagsIndex];
    const outside = l[RegressionLayout.PointsOutsideIndex];
    const captions = [];
    if ((flags & RegressionFlagNoData) === 0 && outside > 0) {
        captions.push((data.outside ?? "")
            .replace("{0}", plainProse(outside))
            .replace("{1}", plainProse(l[RegressionLayout.PointCountIndex])));
    }
    if ((flags & RegressionFlagHasCaption) !== 0) {
        captions.push(data.caption);
    }
    return captions.filter((caption) => caption).join(RegressionCaptionSeparator);
}

// A small plot's heading and its wrapping caption, in the rows measure reserved above it.
function drawSmallRows(context, metrics, plot, captionRow, heading, caption, alpha) {
    drawTestsHeading(context, metrics, plot, heading, alpha, captionRow);
    const top = plot.y - captionRow + HeadingMarginRem * tokens.rootPx;
    drawCaptionInRow(context, metrics, plot.x, top, plot.w, caption, alpha);
}

// The sum of the packed squared residuals of a frame (the fit's SSE while it is defined): the P
// points' and, with flag bit 2, the extra point's.
function residualSse(frame) {
    const L = RegressionLayout;
    const { g, l } = frame;
    const at = l[L.ResidualsOffsetIndex];
    // The extra point's residual is the last, at t = P.
    const count = l[L.PointCountIndex] + (extraOn(frame) ? 1 : 0);
    let sum = 0;
    for (let t = 0; t < count; t++) {
        const e = g[at + t];
        if (Number.isFinite(e)) {
            sum += e * e;
        }
    }
    return sum;
}

// The SSE map (spec Q-066, The SSE map): its heading and caption, the cells on the heat ramp, the
// contours and the least-squares ring while [6] is finite, the trial point, the axes.
function drawSseMap(context, metrics, frame, data, flags, alpha) {
    const L = RegressionLayout;
    const plot = metrics.secondPlot;
    if (!plot || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }
    const { g, l } = frame;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, MapC0Min, MapC0Max, MapC1Min, MapC1Max);
    const xTicks = ticks(MapC0Min, MapC0Max, 5);
    const yTicks = ticks(MapC1Min, MapC1Max, 5);
    drawSmallRows(context, metrics, plot, metrics.secondCaptionRow, data.mapHeading, mapCaption(frame, data), alpha);

    const empty = (flags & (RegressionFlagNoData | RegressionFlagMapNoData)) !== 0;
    const m = l[L.FitCountIndex];
    const b0 = g[L.OlsInterceptIndex];
    const b1 = g[L.OlsSlopeIndex];
    const centred = Number.isFinite(b0) && Number.isFinite(b1);
    const sse = centred ? residualSse(frame) : NaN;
    if (!empty) {
        const floor = RegressionBaseFloor * Math.max(1, m);
        const base = Math.max(centred ? sse : g[L.MapSseMinIndex], floor);
        drawMapCells(context, frame, map, base, alpha);
    } else {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (!empty && centred) {
        drawContours(context, map, b0, b1, m, g[L.XMeanIndex], g[L.SxxIndex], g[L.LevelBaseIndex], sse, alpha);
    }
    context.restore();

    if (!empty && centred) {
        // The least-squares minimum, an empirical ring; outside the map whole on its nearest edge
        // point, clamped per axis, with the outward chevron.
        const radius = RegressionRingPx / 2;
        const rawX = plot.x + ((b0 - MapC0Min) / (MapC0Max - MapC0Min)) * plot.w;
        const rawY = plot.y + ((MapC1Max - b1) / (MapC1Max - MapC1Min)) * plot.h;
        const x = Math.min(Math.max(rawX, plot.x), plot.x + plot.w);
        const y = Math.min(Math.max(rawY, plot.y), plot.y + plot.h);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.empirical;
        context.lineWidth = RegressionRingStrokePx;
        context.setLineDash([]);
        context.beginPath();
        context.arc(x, y, radius, 0, Math.PI * 2);
        context.stroke();
        const dx = rawX < plot.x ? -1 : rawX > plot.x + plot.w ? 1 : 0;
        const dy = rawY < plot.y ? -1 : rawY > plot.y + plot.h ? 1 : 0;
        if (dx !== 0 || dy !== 0) {
            strokeChevron(context, x, y, radius, dx, dy, tokens.empirical, alpha);
        }
    }

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.mapAxisY);
    const ends = { x: endLabels(xTicks, MapC0Min, MapC0Max, false, false), y: endLabels(yTicks, MapC1Min, MapC1Max, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.mapAxisX, yTitle.lines, alpha, yTitle.left, ends);
}

// The map's cells: one rectangle per cell in its ramp colour, log10(1 + SSE / base) over the
// values of the lowest and highest cell, edges rounded to whole px so neighbours meet without a
// seam; a cell that is not a number is left empty.
function drawMapCells(context, frame, map, base, alpha) {
    const L = RegressionLayout;
    const { g, l } = frame;
    const size = mapSize(l);
    if (size < 1 || !(base > 0)) {
        return;
    }
    const at = l[L.MapOffsetIndex];
    const value = (sse) => Math.log10(1 + sse / base);
    const min = value(g[L.MapSseMinIndex]);
    const max = value(g[L.MapSseMaxIndex]);
    const colors = heatRamp();
    const edgesX = new Array(size + 1);
    const edgesY = new Array(size + 1);
    for (let i = 0; i <= size; i++) {
        edgesX[i] = Math.round(map.X(MapC0Min + ((MapC0Max - MapC0Min) * i) / size));
        edgesY[i] = Math.round(map.Y(MapC1Min + ((MapC1Max - MapC1Min) * i) / size));
    }
    context.globalAlpha = alpha;
    for (let j = 0; j < size; j++) {
        const top = edgesY[j + 1];
        const bottom = edgesY[j];
        for (let i = 0; i < size; i++) {
            const sse = g[at + j * size + i];
            if (Number.isFinite(sse)) {
                context.fillStyle = heatColor(colors, value(sse), min, max);
                context.fillRect(edgesX[i], top, edgesX[i + 1] - edgesX[i], bottom - top);
            }
        }
    }
}

// The contours SSE = k L about (b0, b1): with dc1 = sqrt(D / Sxx) sin t and w = sqrt(D / m) cos t,
// D = k L - Sse, the ellipse m (dc0 + XMean dc1)^2 + Sxx dc1^2 = D at dc0 = w - XMean dc1, one
// closed path per level.
function drawContours(context, map, b0, b1, m, xMean, sxx, level, sse, alpha) {
    if (!(m > 0) || !(sxx > 0) || !(level > 0) || !Number.isFinite(xMean)) {
        return;
    }
    context.beginPath();
    for (const k of RegressionContourLevels) {
        const d = k * level - sse;
        if (!(d > 0)) {
            continue;
        }
        const du = Math.sqrt(d / sxx);
        const dw = Math.sqrt(d / m);
        for (let p = 0; p <= RegressionContourPoints; p++) {
            const t = (2 * Math.PI * p) / RegressionContourPoints;
            const dc1 = du * Math.sin(t);
            const dc0 = dw * Math.cos(t) - xMean * dc1;
            const x = map.X(b0 + dc0);
            const y = map.Y(b1 + dc1);
            if (p === 0) {
                context.moveTo(x, y);
            } else {
                context.lineTo(x, y);
            }
        }
        context.closePath();
    }
    context.globalAlpha = alpha * RegressionContourAlpha;
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.stroke();
}

// The residual plot (spec Q-066, The SSE map and the residual plot): its heading and caption, the
// zero line, the P points' residuals as empirical dots and the extra point's as a highlight dot,
// residuals beyond the axis skipped, the axes.
function drawResiduals(context, metrics, frame, data, flags, r, alpha, extraAlpha) {
    const L = RegressionLayout;
    const plot = metrics.thirdPlot;
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(r.residualMax > 0)) {
        return;
    }
    const { g, l } = frame;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, r.xMin, r.xMax, r.residualMin, r.residualMax);
    const xTicks = ticks(r.xMin, r.xMax, 8);
    const yTicks = ticks(r.residualMin, r.residualMax, 5);
    drawSmallRows(context, metrics, plot, metrics.thirdCaptionRow, data.residualsHeading, residualsCaption(frame, data), alpha);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    const zero = map.Y(0);
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(plot.x, Math.round(zero) + 0.5);
    context.lineTo(plot.x + plot.w, Math.round(zero) + 0.5);
    context.stroke();

    if ((flags & (RegressionFlagNoData | RegressionFlagMapNoData)) === 0) {
        const points = l[L.PointsOffsetIndex];
        const residuals = l[L.ResidualsOffsetIndex];
        const count = pointCountOf(l);
        const dotAt = (x, e) => within(x, r.xMin, r.xMax) && within(e, r.residualMin, r.residualMax) ? [map.X(x), map.Y(e)] : null;
        context.beginPath();
        for (let t = 0; t < count; t++) {
            const dot = dotAt(g[points + L.PointStride * t], g[residuals + t]);
            if (dot) {
                traceDot(context, dot[0], dot[1], RegressionDotPx);
            }
        }
        context.globalAlpha = alpha * RegressionDotAlpha;
        context.fillStyle = tokens.empirical;
        context.fill();

        const extra = extraAlpha > 0 ? dotAt(g[L.ExtraXIndex], g[residuals + l[L.PointCountIndex]]) : null;
        if (extra) {
            context.beginPath();
            traceDot(context, extra[0], extra[1], RegressionResidualExtraPx);
            context.globalAlpha = alpha * extraAlpha;
            context.fillStyle = tokens.highlight;
            context.fill();
        }
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.residualsAxisY);
    const ends = { x: endLabels(xTicks, r.xMin, r.xMax, false, false), y: endLabels(yTicks, r.residualMin, r.residualMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.residualsAxisX, yTitle.lines, alpha, yTitle.left, ends);
}

// The drag targets over everything, in paint order LineLeft, LineRight, Extra, MapPoint: the trial
// handles (pinned ones with the outward chevron), the extra point in its ring, the map's trial
// point; the one a drag holds grown to RegressionDraggedPx.
function drawHandles(context, metrics, frame, alpha, extraAlpha) {
    const order = [HandleLineLeft, HandleLineRight, HandleExtra, HandleMapPoint];
    const handles = handleCentres(frame, metrics);
    context.setLineDash([]);
    for (const id of order) {
        const handle = handles.find((h) => h.id === id);
        if (!handle) {
            continue;
        }
        const dragged = metrics.dragging === id;
        if (id === HandleLineLeft || id === HandleLineRight) {
            const radius = (dragged ? RegressionDraggedPx : RegressionHandlePx) / 2;
            context.globalAlpha = alpha;
            context.beginPath();
            context.arc(handle.x, handle.y, radius, 0, Math.PI * 2);
            // The outline outside the dot: twice as wide, half of it under the fill.
            context.strokeStyle = tokens.surface;
            context.lineWidth = 2 * RegressionHandleOutlinePx;
            context.stroke();
            context.fillStyle = tokens.highlight;
            context.fill();
            if (handle.side !== 0) {
                strokeChevron(context, handle.x, handle.y, radius + RegressionHandleOutlinePx, 0, handle.side, tokens.highlight, alpha);
            }
        } else if (id === HandleExtra) {
            const a = alpha * extraAlpha;
            context.globalAlpha = a;
            context.beginPath();
            context.arc(handle.x, handle.y, (dragged ? RegressionDraggedPx : RegressionExtraDotPx) / 2, 0, Math.PI * 2);
            context.fillStyle = tokens.highlight;
            context.fill();
            context.beginPath();
            context.arc(handle.x, handle.y, RegressionExtraRingPx / 2, 0, Math.PI * 2);
            context.strokeStyle = tokens.highlight;
            context.lineWidth = RegressionExtraRingStrokePx;
            context.stroke();
        } else {
            context.globalAlpha = alpha;
            context.beginPath();
            context.arc(handle.x, handle.y, (dragged ? RegressionDraggedPx : RegressionMapPointPx) / 2, 0, Math.PI * 2);
            context.fillStyle = tokens.highlight;
            context.fill();
        }
    }
}

// The drag hook's hit (spec Q-066, drag): the handle whose square target holds (x, y) with the
// nearest centre, ties by HitOrder; null in compact mode, before a paint of this kind, and off
// every target. The extra point only with flag bit 2.
function hitRegression(stage, x, y) {
    const frame = stage.shown;
    const metrics = stage.metrics;
    if (!frame || !metrics || metrics.compact || !metrics.regression) {
        return null;
    }
    const half = RegressionHandleTargetPx / 2;
    const handles = handleCentres(frame, metrics);
    let best = null;
    let bestDistance = Infinity;
    for (const id of HitOrder) {
        const handle = handles.find((h) => h.id === id);
        if (!handle || (id === HandleExtra && !extraOn(frame))) {
            continue;
        }
        const dx = x - handle.x;
        const dy = y - handle.y;
        if (Math.abs(dx) > half || Math.abs(dy) > half) {
            continue;
        }
        const distance = Math.hypot(dx, dy);
        if (distance < bestDistance) {
            best = id;
            bestDistance = distance;
        }
    }
    return best;
}

// The drag hook's move (spec Q-066, drag): the handle's values at pointerdown (the drag's frame
// and box) plus the pointer's delta from (x0, y0) to (x, y) in data units; null when the box is
// gone.
function moveRegression(stage, handle, x0, y0, x, y) {
    const L = RegressionLayout;
    const frame = stage.drag?.frame ?? stage.shown;
    const metrics = stage.drag?.metrics ?? stage.metrics;
    if (!frame || !metrics || !metrics.regression) {
        return null;
    }
    const { g } = frame;
    const { plot } = metrics;
    const r = regressionRanges(g);
    const dataX = (x - x0) / plot.w * (r.xMax - r.xMin);
    const dataY = -(y - y0) / plot.h * (r.yMax - r.yMin);
    const c0 = g[L.TrialInterceptIndex];
    const c1 = g[L.TrialSlopeIndex];
    switch (handle) {
        case HandleLineLeft:
        case HandleLineRight: {
            const hx = HandleXs[handle === HandleLineLeft ? 0 : 1];
            return [c0 + c1 * hx + dataY, 0];
        }
        case HandleExtra:
            return [g[L.ExtraXIndex] + dataX, g[L.ExtraYIndex] + dataY];
        case HandleMapPoint: {
            const map = metrics.secondPlot;
            if (!map || !(map.w > 0) || !(map.h > 0)) {
                return null;
            }
            return [
                c0 + (x - x0) / map.w * (MapC0Max - MapC0Min),
                c1 - (y - y0) / map.h * (MapC1Max - MapC1Min),
            ];
        }
        default:
            return null;
    }
}

export default {
    kinds: [KindRegression],
    sameShape: sameShapeRegression,
    between: betweenRegression,
    measure: measureRegression,
    draw: drawRegressionFrame,
    drag: { hit: hitRegression, move: moveRegression },
};
