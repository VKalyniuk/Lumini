// The lab stage module of the joint kind (LAB13, spec Q-064, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindJoint, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    drawPlotAxes, linearMap, clampedMap, drawHeading, drawCaptionRow, captionRowMiddle, drawPlotText,
    walksBarRects, drawGrid, glow, noGlow, ticks, endLabels, plainProse, labelColumnPx,
    CaptionRowRem, CaptionGapRem, HeadingMarginRem,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The joint kind (LAB13, spec Q-064, Stage module, The joint chart, The slice chart). The values
// are packed in data units and drawn as they are. The points are packed transformed, as the CAPM
// kind's (the exception to DEC-217): each is the shown pair's (x, y) - the independent pair under
// flag bit 1 - and an in-slice flag.
//
// The scatter as the stage, at the other kinds' 2:1 height, under one always-reserved caption row:
// its frame holds the marginal strips inside it - the X marginal's along the top, the Y marginal's
// down the right side, each JointStripFraction of the frame's side - and the points' plot is the
// frame minus the strips. On the points' plot: x round ticks over the held [XMin, XMax], y over the
// held [YMin, YMax] (header [0]..[3]); the slice band [BandLeft, BandRight] (header [4], [5]) as a
// highlight fill at bandFillAlpha behind the points, no edges; the first P points as JointDotPx dots,
// in-slice points in the highlight role, the others in the empirical role at JointDotAlpha; a point
// beyond the axes is not drawn, never clamped. Under flag bit 2, the 1 sigma and 2 sigma ellipses
// L (k cos t, k sin t) (header [6]..[8]) dashed theory. The marginals as empirical bars in their
// strips, each bin's edges -h + 2h [b, b + 1] / B mapped onto the held axis (h the header's current
// half-range, [13] or [14], so a sigma drag stretches them) and clipped to the strip, each bar's
// length its density over the marginal's own maximum (header [12] or [15]); no theory curve, no
// scale. The caption row joins with a middle dot "Showing the independent pair (Z1, Z2)" (flag bit
// 1), "{c} of {P} points beyond the chart's edges" (c = layout [4] > 0, not under NoData) and the
// DEC-54 caption (flag bit 4).
//
// Under it, ChartGapRem and the slice plot at the full width and layout [13] x scale high, under a
// heading row "Y for X near {xc}" (xc the band's centre, at 3 significant digits) and a caption row
// (CaptionRowRem and CaptionGapRem, always reserved, as the scatter's): x over the held
// [YMin, YMax], y over [0, SliceYMax] (header [9]); the slice bars over [SliceBinMin, SliceBinMax]
// (header [10], [11]) in the highlight role, clipped to the axis, not under NoData; under flag bit
// 3 the theory density at 41 points evenly spaced over the bin range as a dashed theory curve.
// Without flag bit 3 the caption row carries the note, clear of the bars (review round 1, V1); under
// flag bit 5 (not under NoData) the empty slice's message is centred on the plot (drawPlotText).
//
// A compact stage draws the scatter's points (no slice highlight), both marginal strips and the
// ellipses only: no band, grid, axes, labels, captions or slice plot.
//
// The words are the canvas's data attributes (Text/Lab13Text): data-axis-x, data-axis-y (the
// scatter's titles), data-outside ({0} c, {1} P), data-independent, data-caption,
// data-slice-heading ({0} xc), data-slice-axis-x, data-slice-axis-y, data-slice-note and
// data-slice-empty; numbers filled by plainProse().
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header:
//   [2] PointCount           P (= Prefix; 0 under NoData)
//   [3] SampleSize           n
//   [4] PointsOutside        the points beyond the held axes
//   [5] Flags                bit 0 NoData, bit 1 Independent, bit 2 Ellipses, bit 3 SliceTheory,
//                            bit 4 HasCaption, bit 5 SliceEmpty
//   [7] PointsOffset         (= GeometryHeaderLength, 16; 3P: x, y, in-slice 0/1)
//   [8] MarginalXOffset      (= PointsOffset + 3P; MarginalBinCount densities, NaN undefined)
//   [9] MarginalYOffset      (= MarginalXOffset + MarginalBinCount)
//   [12] SliceOffset         (= MarginalYOffset + MarginalBinCount; SliceBinCount densities, then
//                            41 theory densities under SliceTheory)
//   [13] SmallPlotHeight     the slice plot's height in viewBox units (relative to its width, 800;
//                            0 in compact mode)
//   [14] MarginalBinCount    36   [15] SliceBinCount 24   [16] SliceCount
// geometry (Float64Array), in data units:
//   [0] XMin [1] XMax [2] YMin [3] YMax                          the held axes
//   [4] BandLeft [5] BandRight                                    the slice band's edges in x
//   [6] L11 [7] L21 [8] L22                                       the theory Cholesky factor
//   [9] SliceYMax [10] SliceBinMin [11] SliceBinMax               the slice plot
//   [12] MarginalXDensityMax [13] MarginalXHalfRange [14] MarginalYHalfRange
//   [15] MarginalYDensityMax                                      (GeometryHeaderLength = 16)

// The joint kind's own entries (LAB13).
const JointLayout = Object.freeze({
    PointCountIndex: 2,
    SampleSizeIndex: 3,
    PointsOutsideIndex: 4,
    FlagsIndex: 5,
    PointsOffsetIndex: 7,
    MarginalXOffsetIndex: 8,
    MarginalYOffsetIndex: 9,
    SliceOffsetIndex: 12,
    SmallPlotHeightIndex: 13,
    MarginalBinCountIndex: 14,
    SliceBinCountIndex: 15,
    SliceCountIndex: 16,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    BandLeftIndex: 4,
    BandRightIndex: 5,
    L11Index: 6,
    L21Index: 7,
    L22Index: 8,
    SliceYMaxIndex: 9,
    SliceBinMinIndex: 10,
    SliceBinMaxIndex: 11,
    MarginalXDensityMaxIndex: 12,
    MarginalXHalfRangeIndex: 13,
    MarginalYHalfRangeIndex: 14,
    MarginalYDensityMaxIndex: 15,
    GeometryHeaderLength: 16,
    PointStride: 3,
    SliceTheoryPointCount: 41,
});

// The joint kind's Flags (layout [5]).
const JointFlagNoData = 1;
const JointFlagIndependent = 2;
const JointFlagEllipses = 4;
const JointFlagSliceTheory = 8;
const JointFlagHasCaption = 16;
const JointFlagSliceEmpty = 32;

// Each marginal strip's share of the scatter frame's side; the dots' diameter in px, the in-slice
// dots' surface ring in px and the out-of-slice dots' alpha; the bars' fill alpha; the ellipses' radii in sigma and their segments;
// the caption row's separator; the slice heading's significant digits.
const JointStripFraction = 0.15;
const JointDotPx = 3;
const JointDotRingPx = 1;
const JointDotAlpha = 0.5;
const JointBarAlpha = 0.55;
const JointEllipseRadii = [1, 2];
const JointEllipseSegments = 96;
const JointCaptionSeparator = " · ";
const JointHeadingDigits = 3;

// The joint kind (spec Q-064, Stage module, Tweens): a morph needs the same point count P; a grow
// lets P differ (CAPM's rule).
function sameShapeJoint(a, b, withRecent) {
    return !withRecent || a.l[JointLayout.PointCountIndex] === b.l[JointLayout.PointCountIndex];
}

// The joint frame between from and to (spec Q-064, Stage module, Tweens), for a morph and a grow
// alike: at each frame's own offsets it moves the geometry header, x and y of the points both
// frames hold, the bars of both marginals and of the slice, and the theory block when both frames
// have one; a value that is not finite in either frame takes the target's. The in-slice entries,
// the theory block when SliceTheory differs, the flags and the counters are the target's.
function betweenJoint(from, to, e) {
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
    for (let i = 0; i < JointLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const points = Math.min(fl[JointLayout.PointCountIndex], tl[JointLayout.PointCountIndex]);
    const fromPoints = fl[JointLayout.PointsOffsetIndex];
    const toPoints = tl[JointLayout.PointsOffsetIndex];
    for (let t = 0; t < points; t++) {
        block(fromPoints + JointLayout.PointStride * t, toPoints + JointLayout.PointStride * t, 2);
    }
    const marginalBins = Math.min(fl[JointLayout.MarginalBinCountIndex], tl[JointLayout.MarginalBinCountIndex]);
    block(fl[JointLayout.MarginalXOffsetIndex], tl[JointLayout.MarginalXOffsetIndex], marginalBins);
    block(fl[JointLayout.MarginalYOffsetIndex], tl[JointLayout.MarginalYOffsetIndex], marginalBins);
    const sliceBins = Math.min(fl[JointLayout.SliceBinCountIndex], tl[JointLayout.SliceBinCountIndex]);
    block(fl[JointLayout.SliceOffsetIndex], tl[JointLayout.SliceOffsetIndex], sliceBins);
    if (hasSliceTheory(fl) && hasSliceTheory(tl)) {
        block(
            fl[JointLayout.SliceOffsetIndex] + fl[JointLayout.SliceBinCountIndex],
            tl[JointLayout.SliceOffsetIndex] + tl[JointLayout.SliceBinCountIndex],
            JointLayout.SliceTheoryPointCount);
    }
    return { g, l: tl };
}

// Whether a frame's layout carries the slice's theory block (flag bit 3).
function hasSliceTheory(l) {
    return (l[JointLayout.FlagsIndex] & JointFlagSliceTheory) !== 0;
}

// The y axes' label ticks (DS-20): the scatter's endLabels() over [YMin, YMax] and the slice
// plot's over [0, SliceYMax] above 0 (none while SliceYMax is not above 0).
function jointYEnds(g) {
    const yMin = g[JointLayout.YMinIndex];
    const yMax = g[JointLayout.YMaxIndex];
    const sliceYMax = g[JointLayout.SliceYMaxIndex];
    return {
        scatter: yMax > yMin ? endLabels(ticks(yMin, yMax, 5), yMin, yMax, false, false) : { ticks: [], texts: [] },
        slice: sliceYMax > 0
            ? endLabels(ticks(0, sliceYMax, 5).filter((tick) => tick > 0), 0, sliceYMax, false, false)
            : { ticks: [], texts: [] },
    };
}

// The scatter frame's parts (spec Q-064, Stage module: measure): the X strip along its top and
// the Y strip down its right side, each JointStripFraction of the frame's side, and the points'
// plot, the frame minus both strips.
function jointRects(frame) {
    const stripHeight = frame.h * JointStripFraction;
    const stripWidth = frame.w * JointStripFraction;
    const plot = { x: frame.x, y: frame.y + stripHeight, w: frame.w - stripWidth, h: frame.h - stripHeight, left: frame.left };
    return {
        frame,
        plot,
        xStrip: { x: plot.x, y: frame.y, w: plot.w, h: stripHeight },
        yStrip: { x: plot.x + plot.w, y: plot.y, w: stripWidth, h: plot.h },
    };
}

// The joint kind's box (spec Q-064, Stage module). Top to bottom: the caption row (CaptionRowRem
// and CaptionGapRem, always reserved), the scatter frame at the other kinds' 2:1 height
// (ViewBoxHeight x scale) holding the strips and the points' plot, with the points' x labels' row
// and x title; then, when layout [13] > 0, ChartGapRem, the slice plot's own SVG frame (PadTop),
// its heading row and mb-1 (HeadingMarginRem), its caption row (CaptionRowRem and CaptionGapRem,
// always reserved), and the slice plot (layout [13] x scale) at the same width with its row and
// title. Both plots share one gutter, so their y labels line up.
function measureJoint(stage, width, chart, fonts) {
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
    const units = Math.max(0, l[JointLayout.SmallPlotHeightIndex]);
    const headingRow = titleLine + HeadingMarginRem * rem;
    const captionRow = (CaptionRowRem + CaptionGapRem) * rem;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const yEnds = jointYEnds(g);
    const widest = labelColumnPx(units > 0 ? yEnds.scatter.texts.concat(yEnds.slice.texts) : yEnds.scatter.texts);
    const { lines: [lines], scale, rects, secondPlot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const frame = { x: gutter, y: PadTop + captionRow, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale, left: 0 };
        const rects = jointRects(frame);
        const secondTop = frame.y + frame.h + under + ChartGapRem * rem + PadTop + headingRow + captionRow;
        const secondPlot = units > 0 ? { x: gutter, y: secondTop, w: frame.w, h: units * scale, left: 0 } : null;
        return {
            scale,
            rects,
            secondPlot,
            titles: [titleSpans(data.axisY, rects.plot.h, tickSpan)
                .concat(secondPlot ? titleSpans(data.sliceAxisY, secondPlot.h, tickSpan) : [])],
        };
    });

    const bottom = secondPlot ?? rects.frame;
    return {
        compact: false,
        width,
        height: bottom.y + bottom.h + under,
        plot: rects.plot,
        frame: rects.frame,
        xStrip: rects.xStrip,
        yStrip: rects.yStrip,
        secondPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, rects.plot.h + tickSpan, lines, 0),
            secondPlot: secondPlot ? yTitleColumn(context, fonts, data.sliceAxisY, secondPlot.h + tickSpan, lines, 0) : null,
        },
    };
}

// Whether v lies in [min, max] (a point beyond the axes is not drawn, never clamped).
function within(v, min, max) {
    return Number.isFinite(v) && v >= min && v <= max;
}

function drawJointFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const compact = metrics.compact;
    // A compact stage's plot is the whole card (core's measure): the strips are cut from it here.
    const { plot, frame: box, xStrip, yStrip } = compact ? jointRects(metrics.plot) : metrics;
    const xMin = g[JointLayout.XMinIndex];
    const xMax = g[JointLayout.XMaxIndex];
    const yMin = g[JointLayout.YMinIndex];
    const yMax = g[JointLayout.YMaxIndex];
    if (!plot || !(xMax > xMin) || !(yMax > yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[JointLayout.FlagsIndex];
    const map = linearMap(plot, xMin, xMax, yMin, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(yMin, yMax, 5);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    drawJointMarginals(context, frame, map, xStrip, yStrip, alpha);

    // The band, the points and the ellipses, clipped to the points' plot (inflated by PlotClipPx).
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (!compact) {
        drawJointBand(context, frame, map, alpha);
    }
    drawJointPoints(context, frame, map, compact, alpha);
    if ((flags & JointFlagEllipses) !== 0) {
        strokeJointEllipses(context, metrics, frame, map, alpha);
    }
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, yMin, yMax, false, false) };
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, data.axisX, yTitle.lines, alpha, yTitle.left, ends);
        drawCaptionRow(context, metrics, box, jointCaption(frame, data), alpha, captionRowMiddle(box));
        if (metrics.secondPlot) {
            drawJointSlice(context, metrics, frame, data, flags, alpha);
        }
    }

    context.restore();
}

// The slice band [BandLeft, BandRight] over the plot's height: a highlight fill at bandFillAlpha,
// no edges.
function drawJointBand(context, frame, map, alpha) {
    const { g } = frame;
    const left = g[JointLayout.BandLeftIndex];
    const right = g[JointLayout.BandRightIndex];
    if (!Number.isFinite(left) || !Number.isFinite(right) || !(right > left)) {
        return;
    }
    const plot = map.plot;
    const x0 = Math.max(plot.x, map.X(left));
    const x1 = Math.min(plot.x + plot.w, map.X(right));
    if (!(x1 > x0)) {
        return;
    }
    context.globalAlpha = alpha * tokens.bandFillAlpha;
    context.fillStyle = tokens.highlight;
    context.fillRect(x0, plot.y, x1 - x0, plot.h);
}

// A filled dot of diameter px at (x, y), added to the current path.
function traceDot(context, x, y, px) {
    const radius = px / 2;
    context.moveTo(x + radius, y);
    context.arc(x, y, radius, 0, Math.PI * 2);
}

// The first P points on map, a point beyond the axes skipped: the out-of-slice ones (every one on
// a compact stage) as JointDotPx dots in the empirical role at JointDotAlpha in one path, then the
// in-slice ones on top in the highlight role in another, each ringed by JointDotRingPx in the
// surface colour so it reads on the band in both themes (review round 1, V3).
function drawJointPoints(context, frame, map, compact, alpha) {
    const { g, l } = frame;
    const count = (l[JointLayout.FlagsIndex] & JointFlagNoData) !== 0 ? 0 : l[JointLayout.PointCountIndex];
    if (count < 1 || !(alpha > 0)) {
        return;
    }

    const at = l[JointLayout.PointsOffsetIndex];
    const xMin = g[JointLayout.XMinIndex];
    const xMax = g[JointLayout.XMaxIndex];
    const yMin = g[JointLayout.YMinIndex];
    const yMax = g[JointLayout.YMaxIndex];
    const trace = (inSlice) => {
        context.beginPath();
        let any = false;
        for (let t = 0; t < count; t++) {
            const point = at + JointLayout.PointStride * t;
            if (!compact && (g[point + 2] === 1) !== inSlice) {
                continue;
            }
            const x = g[point];
            const y = g[point + 1];
            if (within(x, xMin, xMax) && within(y, yMin, yMax)) {
                traceDot(context, map.X(x), map.Y(y), JointDotPx);
                any = true;
            }
        }
        return any;
    };

    if (trace(false)) {
        context.globalAlpha = alpha * JointDotAlpha;
        context.fillStyle = tokens.empirical;
        context.fill();
    }
    if (!compact && trace(true)) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.surface;
        context.lineWidth = 2 * JointDotRingPx;
        context.setLineDash([]);
        context.stroke();
        context.fillStyle = tokens.highlight;
        context.fill();
    }
}

// The 1 sigma and 2 sigma ellipses L (k cos t, k sin t), dashed theory, 2px with the line glow, one
// path of JointEllipseSegments segments each.
function strokeJointEllipses(context, metrics, frame, map, alpha) {
    const { g } = frame;
    const l11 = g[JointLayout.L11Index];
    const l21 = g[JointLayout.L21Index];
    const l22 = g[JointLayout.L22Index];
    if (!Number.isFinite(l11) || !Number.isFinite(l21) || !Number.isFinite(l22)) {
        return;
    }

    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    for (const k of JointEllipseRadii) {
        for (let i = 0; i <= JointEllipseSegments; i++) {
            const t = (2 * Math.PI * i) / JointEllipseSegments;
            const u = k * Math.cos(t);
            const v = k * Math.sin(t);
            const x = map.X(l11 * u);
            const y = map.Y(l21 * u + l22 * v);
            if (i === 0) {
                context.moveTo(x, y);
            } else {
                context.lineTo(x, y);
            }
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// The marginals in their strips (not under NoData): bin b of B on -h + 2h [b, b + 1] / B mapped
// onto the held axis by map and clipped to the strip, its length its density over the marginal's
// maximum times the strip's depth; the X bars rise from the strip's bottom, the Y bars reach right
// from its left. Empirical bars, filled at JointBarAlpha and outlined, each strip one path.
function drawJointMarginals(context, frame, map, xStrip, yStrip, alpha) {
    const { g, l } = frame;
    if ((l[JointLayout.FlagsIndex] & JointFlagNoData) !== 0 || !(alpha > 0)) {
        return;
    }

    const bins = l[JointLayout.MarginalBinCountIndex];
    const strip = (rect, offset, halfRange, densityMax, vertical) => {
        if (!rect || !(rect.w > 0) || !(rect.h > 0) || !(halfRange > 0) || !(densityMax > 0) || bins < 1) {
            return;
        }
        context.save();
        context.beginPath();
        context.rect(rect.x, rect.y, rect.w, rect.h);
        context.clip();
        context.beginPath();
        const width = (2 * halfRange) / bins;
        for (let b = 0; b < bins; b++) {
            const density = g[offset + b];
            if (!(density > 0)) {
                continue;
            }
            const from = -halfRange + b * width;
            const to = from + width;
            const share = Math.min(1, density / densityMax);
            if (vertical) {
                const x0 = map.X(from);
                const x1 = map.X(to);
                const length = share * rect.h;
                context.rect(x0, rect.y + rect.h - length, x1 - x0, length);
            } else {
                const y0 = map.Y(to);
                const y1 = map.Y(from);
                context.rect(rect.x, y0, share * rect.w, y1 - y0);
            }
        }
        context.globalAlpha = alpha * JointBarAlpha;
        context.fillStyle = tokens.empirical;
        context.fill();
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.empiricalEdge;
        context.lineWidth = tokens.strokeBarEdge;
        context.stroke();
        context.restore();
    };

    strip(xStrip, l[JointLayout.MarginalXOffsetIndex], g[JointLayout.MarginalXHalfRangeIndex],
        g[JointLayout.MarginalXDensityMaxIndex], true);
    strip(yStrip, l[JointLayout.MarginalYOffsetIndex], g[JointLayout.MarginalYHalfRangeIndex],
        g[JointLayout.MarginalYDensityMaxIndex], false);
}

// The scatter's caption row: "Showing the independent pair (Z1, Z2)" (flag bit 1), "{c} of {P}
// points beyond the chart's edges" when c > 0 (not under NoData) and the DEC-54 caption (flag bit
// 4), joined with a middle dot in that order; empty for none.
function jointCaption(frame, data) {
    const l = frame.l;
    const flags = l[JointLayout.FlagsIndex];
    const outside = l[JointLayout.PointsOutsideIndex];
    const captions = [];
    if ((flags & JointFlagIndependent) !== 0) {
        captions.push(data.independent);
    }
    if ((flags & JointFlagNoData) === 0 && outside > 0) {
        captions.push((data.outside ?? "")
            .replace("{0}", plainProse(outside))
            .replace("{1}", plainProse(l[JointLayout.PointCountIndex])));
    }
    if ((flags & JointFlagHasCaption) !== 0) {
        captions.push(data.caption);
    }
    return captions.filter((caption) => caption).join(JointCaptionSeparator);
}

// The slice plot's heading: data-slice-heading with xc, the band's centre, at JointHeadingDigits
// significant digits.
function jointSliceHeading(g, data) {
    const template = data.sliceHeading ?? "";
    let centre = (g[JointLayout.BandLeftIndex] + g[JointLayout.BandRightIndex]) / 2;
    if (!Number.isFinite(centre)) {
        return template.replace("{0}", "");
    }
    centre = Number(centre.toPrecision(JointHeadingDigits));
    return template.replace("{0}", plainProse(centre === 0 ? 0 : centre));
}

// The slice plot: its heading, the note in its caption row without flag bit 3, the slice bars in
// the highlight role (not under NoData), the theory density dashed under flag bit 3, the empty
// slice's message under flag bit 5, and the axes, x over the held [YMin, YMax].
function drawJointSlice(context, metrics, frame, data, flags, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[JointLayout.YMinIndex];
    const xMax = g[JointLayout.YMaxIndex];
    const yMax = g[JointLayout.SliceYMaxIndex];
    if (!(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin)) {
        return;
    }

    const captionRow = (CaptionRowRem + CaptionGapRem) * tokens.rootPx;
    drawHeading(context, metrics, { left: plot.left, y: plot.y - captionRow - HeadingMarginRem * tokens.rootPx },
        jointSliceHeading(g, data), alpha);

    const noData = (flags & JointFlagNoData) !== 0;
    const theory = hasSliceTheory(l);
    drawCaptionRow(context, metrics, plot, theory ? null : data.sliceNote, alpha, captionRowMiddle(plot));
    const hasRange = yMax > 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, hasRange ? yMax : 1);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = hasRange ? ticks(0, yMax, 5).filter((tick) => tick > 0) : [];
    const binMin = g[JointLayout.SliceBinMinIndex];
    const binMax = g[JointLayout.SliceBinMaxIndex];
    const bins = l[JointLayout.SliceBinCountIndex];
    const at = l[JointLayout.SliceOffsetIndex];

    const bars = [];
    if (!noData && hasRange && binMax > binMin && bins > 0) {
        const width = (binMax - binMin) / bins;
        for (let j = 0; j < bins; j++) {
            const from = binMin + j * width;
            bars.push([from, from + width, g[at + j]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (rects.length > 0) {
        context.beginPath();
        for (const rect of rects) {
            context.rect(rect.x0, rect.top, rect.width, rect.height);
        }
        context.globalAlpha = alpha * JointBarAlpha;
        context.fillStyle = tokens.highlight;
        context.fill();
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = tokens.strokeBarEdge;
        context.stroke();
    }
    if (theory && hasRange && binMax > binMin) {
        strokeJointSliceTheory(context, plotMetrics, g, at + bins, map, binMin, binMax, alpha);
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.sliceAxisY);
    const ends = {
        x: endLabels(xTicks, xMin, xMax, false, false),
        y: hasRange ? endLabels(yTicks, 0, yMax, false, false) : { ticks: [], texts: [], low: false, high: false },
    };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.sliceAxisX, yTitle.lines, alpha, yTitle.left, ends);
    drawPlotText(context, metrics, plot, [
        !noData && (flags & JointFlagSliceEmpty) !== 0 ? data.sliceEmpty : null,
    ], alpha);
}

// The slice's theory density dashed theory, 2px with the line glow, at SliceTheoryPointCount
// points evenly spaced over [from, to]; a value that is not finite starts a new run.
function strokeJointSliceTheory(context, metrics, g, at, map, from, to, alpha) {
    const count = JointLayout.SliceTheoryPointCount;
    const last = count - 1;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    let started = false;
    for (let i = 0; i < count; i++) {
        const y = g[at + i];
        if (!Number.isFinite(y)) {
            started = false;
            continue;
        }
        const x = map.X(from + ((to - from) * i) / last);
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

export default {
    kinds: [KindJoint],
    sameShape: sameShapeJoint,
    between: betweenJoint,
    measure: measureJoint,
    draw: drawJointFrame,
};
