// The lab stage module of the tests kind (LAB05, spec Q-020, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindTests, TestsLayout, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading,
    ColumnGapRem, XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns,
    yTitleColumn, yTitleOf, measureSmallPair, crisp, drawPlotAxes, drawPlotText, clampedMap,
    strokeLevel, drawEndLabels, TestsTriangleHalf, TestsTriangleHeight, TestsChevronArm,
    InverseRootTwoPi, strokeTestsCurve, traceChevron, drawTestsHeading, wrapCaption,
    drawCaptionInRow, drawGrid, withAlpha, EndTolerance, ticks, spread, plain, plainProse, labelColumnPx, endLabels,
    CaptionRowRem, CaptionGapRem, HeadingMarginRem, captionRowPx, captionRowMiddle,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The tests kind (LAB05, spec Q-020, The stage drawing, The power curve, The families chart,
// DEC-115..118), mirroring Labs/Lab05/Lab05StageSvg.razor. The histogram of the test statistics
// as the stage: the rejection regions as the area under the H₀ density beyond ±c, filled negative
// at low opacity; the 40 bars on their W edges moved by Delta (R4), each clipped to the Z axis and
// filled empirical, the part beyond a critical value filled negative and split at the line
// (drawing only: every count is packed); the dashed H₀ curve and the dotted true curve (not under
// H₀, flag bit 0); the critical values as 1px negative lines; the caption row above the plot
// ("Reject H₀" at both edges, where the regions always reach, and "{k} tests beyond the axis"
// centred when k > 0 - a region label that would touch it is left out); the curve labels in the
// label row at the plot's top, kept apart by spread() ("true μ" at the nearer edge with an outward
// chevron, reading "true: Δ = {Δ}", when Δ is beyond the axis); the counters at the bottom corners; the latest test's
// highlight triangle under the baseline (at the edge with a chevron when outside). Under it the
// power curve (the α line labelled "α", the dashed power curve, the theory ring and the empirical
// dot, at the nearer edge with chevrons when μ is outside the axis) and the families of tests (the
// 10 x 10 grid, oldest first in reading order, filled negative, outlined in control-boundary or
// the dashed in-progress tile; the share bar with its empirical fill, the dashed theory tick and
// the thin rate tick labelled "α" or "power"; the family caption in its caption row). NoData
// (flag bit 2, the DEC-54 model) draws no latest triangle, empirical dot, trailing tile, family
// caption or counters. A compact stage draws the bars with their split fill, the unlabelled H₀
// curve, the regions and the critical lines only. The words are the canvas's data attributes
// (Text/Lab05Text): data-axis-x, data-axis-y, data-power-axis-x, data-power-axis-y,
// data-share-label, data-power-heading, data-families-heading, data-label-null,
// data-label-null-true, data-label-true, data-label-true-beyond, data-label-reject, data-label-alpha, data-label-power,
// data-beyond, data-beyond-one, data-counter-below, data-counter-above, data-families-last,
// data-families-all, data-families-none-possible, data-families-none-yet ({0} and {1} filled by
// plainProse()) and data-caption, with the shared data-tag-* templates.

// The tests kind's Flags (layout [23]).
const TestsFlagNullTrue = 1;
const TestsFlagLatestRejected = 2;
const TestsFlagNoData = 4;

// The histogram's y labels (spec Q-045, A1, A2): the round ticks above 0 with the 0 and the top
// as ends, from the header, as Lab05ChartModel.YLabelTicks.
function testsYEnds(g) {
    const yMax = g[TestsLayout.YMaxIndex];
    return endLabels(ticks(g[TestsLayout.YMinIndex], yMax, 5).filter((tick) => tick > 0), 0, yMax, false, false);
}

// An axis's ticks as endLabels() returns them, with no end added: every label plain() (the power
// y, spec Q-045, L5b).
function plainLabels(axisTicks) {
    return { ticks: axisTicks, texts: axisTicks.map(plain), low: false, high: false };
}

// Mirrors NumberFormat.Prose.Real at 4 significant digits (Delta in the true label beyond the
// axis, spec Q-045, L5a): the shortest round-trip digits rounded half away from zero, trailing
// zeros kept; fixed notation from 1e-4 to below 1e7, the integer part grouped with U+00A0 from
// four digits, else E notation; U+2212 for a minus.
function proseReal(value) {
    if (Number.isNaN(value)) {
        return "—";
    }
    if (!Number.isFinite(value)) {
        return value > 0 ? "∞" : "−∞";
    }
    if (value === 0) {
        return "0.000";
    }

    const significant = 4;
    const [mantissa, power] = Math.abs(value).toExponential().split("e");
    let digits = mantissa.replace(".", "");
    let exponent = Number(power);
    if (digits.length > significant) {
        const roundUp = digits[significant] >= "5";
        digits = digits.slice(0, significant);
        if (roundUp) {
            const next = String(Number(digits) + 1);
            if (next.length > significant) {
                exponent++;
            }
            digits = next.slice(0, significant);
        }
    } else {
        digits = digits.padEnd(significant, "0");
    }

    const minus = value < 0 ? "−" : "";
    if (exponent < -4 || exponent > 6) {
        return minus + digits[0] + "." + digits.slice(1) + "e" + (exponent < 0 ? "−" : "") + Math.abs(exponent);
    }

    let integerPart;
    let fractionPart;
    if (exponent >= 0) {
        integerPart = digits.slice(0, exponent + 1).padEnd(exponent + 1, "0");
        fractionPart = digits.slice(exponent + 1);
    } else {
        integerPart = "0";
        fractionPart = "0".repeat(-exponent - 1) + digits;
    }
    const grouped = integerPart.length < 4 ? integerPart : integerPart.replace(/\B(?=(\d{3})+(?!\d))/g, " ");
    return minus + grouped + (fractionPart ? "." + fractionPart : "");
}

// The tests kind (spec Q-020, Stage module): always 40 bars and C = Q = 401 points, so the
// same kind is the same shape, for a morph and a grow alike.
function sameShapeTests() {
    return true;
}

// The tests frame between from and to (spec Q-020, Stage module), for a morph and a grow alike
// (sameShape: the same kind). Block by block at each frame's own offsets, it moves the geometry
// header [0..18], the bars (x0, x1, density), both density curves and the power points; the
// tiles, ticks, counters, flags and captions are the target's (a tile is 0 or 1, a tick a round
// value, never a lerp of two), so offsets that shift with the tile or tick counts never blend one
// block into another.
function betweenTests(from, to, e) {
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
    for (let i = 0; i < TestsLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const count = (countIndex) => Math.min(fl[countIndex], tl[countIndex]);
    block(TestsLayout.BarsOffsetIndex, TestsLayout.BarStride * count(TestsLayout.BarCountIndex));
    const curvePoints = count(TestsLayout.CurvePointCountIndex);
    if (fl[TestsLayout.CurvePointCountIndex] === tl[TestsLayout.CurvePointCountIndex]) {
        // The H0 curve and the true curve after it, one block.
        block(TestsLayout.CurvesOffsetIndex, 2 * TestsLayout.PointStride * curvePoints);
    }
    block(TestsLayout.PowerOffsetIndex, TestsLayout.PointStride * count(TestsLayout.PowerPointCountIndex));
    return { g, l: tl };
}

// The tests kind's box (spec Q-020, Stage module, DEC-115). Top to bottom: the caption row
// (CaptionRowRem and CaptionGapRem, always reserved; spec Q-047, H4b), the histogram the KindMeans
// way - its gutter the y title's line, its widest y label and two column gaps, its height
// ViewBoxHeight · scale - with its x labels' row and title; then ChartGapRem and the power and
// families plots (measureSmallPair, power left), each under a heading row, its mb-1
// (HeadingMarginRem) and an always-reserved caption row and its gap: CaptionRowRem for the power
// plot, the families note's widest reachable wrap (at least CaptionRowRem) for the families plot
// (spec Q-025, F22), the larger for both side by side; the families plot has no y labels and no y title, so its own
// gutter is one title line and two column gaps. The y-title columns step as DEC-190 sets.
function measureTests(stage, width, chart, fonts) {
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

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    // The y labels' column counts the end labels too (spec Q-045, A1), as the SVG's.
    const widest = labelColumnPx(testsYEnds(g).texts);
    // The histogram's own y-title column (spec Q-025, DEC-190).
    const { lines: [histogramLines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + (CaptionRowRem + CaptionGapRem) * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(data.axisY, plot.h, tickSpan)] };
    });

    // The families caption row (spec Q-025, F22): captionLine times the most lines any reachable
    // note wraps to at the families plot's width, at the run's final values, never the current k,
    // and at least CaptionRowRem (spec Q-047, H4b); each small plot's row also holds its heading's
    // mb-1 above and its own gap below.
    const notes = familiesNotes(data, l[TestsLayout.ReplicatesIndex], l[TestsLayout.FamilySizeIndex]);
    const margins = (HeadingMarginRem + CaptionGapRem) * rem;
    const familiesRow = (plotWidth) => {
        context.font = `${captionSize}px ${tokens.fontSans}`;
        return margins + captionRowPx(notes.reduce((most, note) => Math.max(most, wrapCaption(context, note, plotWidth).length), 1), captionLine);
    };

    const powerLabels = plainLabels(ticks(g[TestsLayout.PowerYMinIndex], g[TestsLayout.PowerYMaxIndex], 5)).texts;
    const { secondPlot, thirdPlot, height, secondCaptionRow, thirdCaptionRow, yTitles } = measureSmallPair(
        context,
        chart,
        fonts,
        plot.y + plot.h + under + ChartGapRem * rem,
        powerLabels,
        [],
        l[TestsLayout.PowerPlotHeightIndex],
        l[TestsLayout.FamiliesPlotHeightIndex],
        margins + CaptionRowRem * rem,
        familiesRow,
        data.powerAxisY,
        null);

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
        secondCaptionRow,
        thirdCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, plot.h + tickSpan, histogramLines, 0),
            ...yTitles,
        },
    };
}

// The families notes reachable for a run of R replicates in families of m, filled with its final
// values (spec Q-025, F21/F22): "none possible" only when R < m; else "none yet", "all" and "last"
// at K = floor(R / m) complete families and min(100, K) tiles.
function familiesNotes(data, replicates, m) {
    if (replicates < m) {
        return [familiesNote(data, replicates, m, 0, 0)];
    }
    const k = m > 0 ? Math.floor(replicates / m) : 0;
    const tiles = Math.min(TestsTileSlots, k);
    return [
        (data.familiesNoneYet ?? "").replace("{0}", plainProse(m)),
        (data.familiesAll ?? "").replace("{0}", plainProse(k)),
        (data.familiesLast ?? "").replace("{0}", plainProse(tiles)).replace("{1}", plainProse(k)),
    ];
}

// The families note of a frame: "none possible" when R < m, "none yet" at k = 0, "all" when every
// complete family has a tile, else "last".
function familiesNote(data, replicates, m, k, tileCount) {
    return replicates < m
        ? (data.familiesNonePossible ?? "").replace("{0}", plainProse(replicates)).replace("{1}", plainProse(m))
        : k === 0
            ? (data.familiesNoneYet ?? "").replace("{0}", plainProse(m))
            : tileCount === k
                ? (data.familiesAll ?? "").replace("{0}", plainProse(k))
                : (data.familiesLast ?? "").replace("{0}", plainProse(tileCount)).replace("{1}", plainProse(k));
}

// The families plot in its viewBox units (Lab05StageSvg's): the tile grid fills the plot height
// less one share-bar row; the share bar's track and its ticks' reach; a tile's inset in its slot.
const TestsShareRowUnits = 64;
const TestsShareTopUnits = 356;
const TestsShareHeightUnits = 20;
const TestsShareTickReachUnits = 8;
const TestsTileInset = 0.12;
const TestsTileSlots = 100;
const TestsTileColumns = 10;
// The regions' outline steps under the H₀ density; the alpha of their fill (and of the bars').
const TestsRegionSteps = 48;
const TestsRegionAlpha = 0.15;
const TestsBarAlpha = 0.55;

const TestsRingRadius = 5;
const TestsDotRadius = 3.5;

function drawTestsFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const zMin = g[TestsLayout.ZMinIndex];
    const zMax = g[TestsLayout.ZMaxIndex];
    const yMin = g[TestsLayout.YMinIndex];
    const yMax = g[TestsLayout.YMaxIndex];
    if (!(zMax > zMin) || !(yMax > yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[TestsLayout.FlagsIndex];
    const nullTrue = (flags & TestsFlagNullTrue) !== 0;
    const noData = (flags & TestsFlagNoData) !== 0;
    const map = clampedMap(plot, zMin, zMax, yMin, yMax);
    const c = g[TestsLayout.CriticalValueIndex];
    const tolerance = (zMax - zMin) * EndTolerance;
    const xTicks = [];
    const tickAt = l[TestsLayout.TickOffsetIndex];
    for (let t = 0; t < l[TestsLayout.TickCountIndex]; t++) {
        const tick = g[tickAt + t];
        // Inside the axis: a morph draws the target's ticks on the moving range.
        if (Number.isFinite(tick) && tick >= zMin - tolerance && tick <= zMax + tolerance) {
            xTicks.push(tick);
        }
    }
    const yTicks = ticks(yMin, yMax, 5).filter((tick) => tick > 0);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";

    const bars = testsBars(g, l, map, zMin, zMax, c);
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, bars, alpha);
    }

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    paintTestsRegions(context, map, zMin, zMax, c, alpha);
    paintTestsBars(context, bars, alpha);
    const curves = l[TestsLayout.CurvesOffsetIndex];
    const curvePoints = l[TestsLayout.CurvePointCountIndex];
    strokeTestsCurve(context, metrics, g, curves, curvePoints, map, [8, 5], "butt", alpha);
    if (!compact && !nullTrue) {
        strokeTestsCurve(context, metrics, g, curves + TestsLayout.PointStride * curvePoints, curvePoints, map, [0, 5], "round", alpha);
    }
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.negative;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    for (const z of [-c, c]) {
        const x = crisp(map.X(z));
        context.moveTo(x, plot.y);
        context.lineTo(x, plot.y + plot.h);
    }
    context.stroke();
    context.restore();

    if (!compact) {
        // A1: the labels and tick marks with the axis ends added, the grid at the round ticks.
        const yTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const ends = { x: endLabels(xTicks, zMin, zMax, false, false), y: testsYEnds(g) };
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, data.axisX, yTitle.lines, alpha, yTitle.left, ends);
        drawTestsCaptions(context, metrics, frame, data, noData, alpha);
        drawCurveLabels(context, metrics, frame, map, data, nullTrue, alpha);
        if (!noData) {
            drawTestsCounters(context, metrics, frame, data, alpha);
            drawLatestTest(context, metrics, frame, map, alpha);
        }
        if (l[TestsLayout.HasCaptionIndex] === 1) {
            drawPlotText(context, metrics, plot, [data.caption], alpha);
        }
        drawPowerPlot(context, metrics, frame, data, noData, alpha);
        drawFamiliesPlot(context, metrics, frame, data, nullTrue, noData, alpha);
    }

    context.restore();
}

// The bars as rectangle parts on map, each bar clipped to [zMin, zMax] and split at ±c: parts
// { x0, top, width, height, rejected }, those beyond a critical value rejected (drawing only).
function testsBars(g, l, map, zMin, zMax, c) {
    const { Y, plot } = map;
    const bottom = plot.y + plot.h;
    const at = l[TestsLayout.BarsOffsetIndex];
    const parts = [];
    const piece = (from, to, top, rejected) => {
        if (to > from) {
            const x0 = map.X(from);
            const x1 = map.X(to);
            parts.push({ x0, top, width: Math.max(0, x1 - x0), height: Math.max(0, bottom - top), rejected });
        }
    };
    for (let i = 0; i < l[TestsLayout.BarCountIndex]; i++) {
        const bar = at + TestsLayout.BarStride * i;
        const height = g[bar + 2];
        if (!(height > 0) || !Number.isFinite(g[bar]) || !Number.isFinite(g[bar + 1])) {
            continue;
        }
        const a = Math.max(g[bar], zMin);
        const b = Math.min(g[bar + 1], zMax);
        if (!(b > a)) {
            continue;
        }
        const top = Y(height);
        if (!(bottom - top > 0)) {
            continue;
        }
        piece(a, Math.min(b, -c), top, true);
        piece(Math.max(a, -c), Math.min(b, c), top, false);
        piece(Math.max(a, c), b, top, true);
    }
    return parts;
}

// The bar parts, filled and outlined: empirical, the rejected parts negative.
function paintTestsBars(context, bars, alpha) {
    context.lineWidth = tokens.strokeBarEdge;
    context.setLineDash([]);
    for (const bar of bars) {
        context.fillStyle = bar.rejected ? tokens.negative : tokens.empirical;
        context.strokeStyle = bar.rejected ? tokens.negative : tokens.empiricalEdge;
        context.globalAlpha = alpha * TestsBarAlpha;
        context.fillRect(bar.x0, bar.top, bar.width, bar.height);
        context.globalAlpha = alpha;
        context.strokeRect(bar.x0 + 0.5, bar.top + 0.5, Math.max(0, bar.width - 1), Math.max(0, bar.height - 1));
    }
}

// The rejection regions: the area under the H₀ density from the axis edge to −c and from +c to
// the other edge, filled negative at TestsRegionAlpha.
function paintTestsRegions(context, map, zMin, zMax, c, alpha) {
    const bottom = map.plot.y + map.plot.h;
    const fill = withAlpha(tokens.negative, TestsRegionAlpha);
    context.globalAlpha = fill ? alpha : alpha * TestsRegionAlpha;
    context.fillStyle = fill ?? tokens.negative;
    for (const [from, to] of [[zMin, Math.min(Math.max(-c, zMin), zMax)], [Math.min(Math.max(c, zMin), zMax), zMax]]) {
        if (!(to > from)) {
            continue;
        }
        context.beginPath();
        context.moveTo(map.X(from), bottom);
        for (let i = 0; i <= TestsRegionSteps; i++) {
            const z = i === TestsRegionSteps ? to : from + (to - from) * i / TestsRegionSteps;
            context.lineTo(map.X(z), map.Y(InverseRootTwoPi * Math.exp(-0.5 * z * z)));
        }
        context.lineTo(map.X(to), bottom);
        context.closePath();
        context.fill();
    }
}

// The caption row above the histogram, at the chart caption size in text-muted: "{k} tests beyond
// the axis" centred when k > 0 (not under NoData), "Reject H₀" at each edge of the plot unless it
// would touch that caption.
function drawTestsCaptions(context, metrics, frame, data, noData, alpha) {
    const { plot, captionSize } = metrics;
    const { l } = frame;
    const gap = ColumnGapRem * tokens.rootPx;
    const y = captionRowMiddle(plot);
    context.globalAlpha = alpha;
    context.fillStyle = tokens.textMuted;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    context.textBaseline = "middle";

    let taken = null;
    const beyond = l[TestsLayout.BelowIndex] + l[TestsLayout.AboveIndex];
    if (!noData && beyond > 0) {
        const text = beyond === 1 ? data.beyondOne : (data.beyond ?? "").replace("{0}", plainProse(beyond));
        if (text) {
            const width = context.measureText(text).width;
            const centre = Math.min(Math.max(plot.x + plot.w / 2, width / 2 + 2), metrics.width - width / 2 - 2);
            context.textAlign = "center";
            context.fillText(text, centre, y);
            taken = [centre - width / 2 - gap, centre + width / 2 + gap];
        }
    }

    const reject = data.labelReject;
    if (reject) {
        const width = context.measureText(reject).width;
        const left = [plot.x, plot.x + width];
        const right = [plot.x + plot.w - width, plot.x + plot.w];
        const free = (span) => !taken || span[1] < taken[0] || span[0] > taken[1];
        if (free(left)) {
            context.textAlign = "start";
            context.fillText(reject, plot.x, y);
        }
        if (free(right)) {
            context.textAlign = "end";
            context.fillText(reject, plot.x + plot.w, y);
        }
    }
    context.textBaseline = "alphabetic";
}

// The curve labels in the label row at the top of the histogram, in the theory role at the chart
// caption size: "H₀" (or "H₀ (true)" under H₀) above 0, "true μ" above Δ, at least the wider label
// plus one column gap apart (spread()); with Δ beyond the axis the true label sits at the nearer edge,
// inset, with an open chevron pointing out of the plot.
function drawCurveLabels(context, metrics, frame, map, data, nullTrue, alpha) {
    const { plot, captionSize, captionLine } = metrics;
    const { g } = frame;
    const gap = ColumnGapRem * tokens.rootPx;
    const arm = TestsChevronArm;
    const zMin = g[TestsLayout.ZMinIndex];
    const zMax = g[TestsLayout.ZMaxIndex];
    const delta = g[TestsLayout.DeltaIndex];
    context.globalAlpha = alpha;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const labels = [{ text: nullTrue ? data.labelNullTrue : data.labelNull, centre: map.X(0), side: 0 }];
    if (!nullTrue && data.labelTrue && Number.isFinite(delta)) {
        // Beyond the axis the label reads "true: Δ = {Δ}" (spec Q-045, L5a(b)).
        const side = delta < zMin ? -1 : delta > zMax ? 1 : 0;
        const text = side !== 0 && data.labelTrueBeyond ? data.labelTrueBeyond.replace("{0}", proseReal(delta)) : data.labelTrue;
        labels.push({ text, centre: map.X(Math.min(Math.max(delta, zMin), zMax)), side });
    }
    const shown = labels.filter((label) => label.text);
    if (shown.length === 0) {
        return;
    }

    // A beyond label's box holds its chevron too, inset by one gap from the edge it points at.
    const widths = shown.map((label) => context.measureText(label.text).width + (label.side !== 0 ? 2 * arm + gap / 2 : 0));
    shown.forEach((label, i) => {
        if (label.side < 0) {
            label.centre = plot.x + gap / 2 + widths[i] / 2;
        } else if (label.side > 0) {
            label.centre = plot.x + plot.w - gap / 2 - widths[i] / 2;
        }
    });
    const minGap = Math.max(...widths) + gap;
    const spreadCentres = spread(shown.map((label) => label.centre - plot.x), plot.w, minGap);
    const y = plot.y + captionLine / 2;
    context.fillStyle = tokens.theory;
    context.strokeStyle = tokens.theory;
    context.lineWidth = 1.5;
    context.setLineDash([]);
    context.textBaseline = "middle";
    shown.forEach((label, i) => {
        const half = widths[i] / 2;
        // A beyond label keeps its edge; the other moves to its spread place, inside the plot.
        const centre = label.side !== 0 ? label.centre
            : plot.x + Math.min(Math.max(spreadCentres[i], half), Math.max(half, plot.w - half));
        if (label.side < 0) {
            context.beginPath();
            traceChevron(context, centre - half, y, -1, arm);
            context.stroke();
            context.textAlign = "end";
            context.fillText(label.text, centre + half, y);
        } else if (label.side > 0) {
            context.beginPath();
            traceChevron(context, centre + half, y, 1, arm);
            context.stroke();
            context.textAlign = "start";
            context.fillText(label.text, centre - half, y);
        } else {
            context.textAlign = "center";
            context.fillText(label.text, centre, y);
        }
    });
    context.textBaseline = "alphabetic";
}

// The counters "◂ {k} below" and "above {k} ▸" at the histogram's bottom corners, at the chart
// caption size in text-muted on a surface backing.
function drawTestsCounters(context, metrics, frame, data, alpha) {
    const { plot, captionSize, captionLine } = metrics;
    const { l } = frame;
    const gap = ColumnGapRem * tokens.rootPx;
    const y = plot.y + plot.h - captionLine / 2 - 2;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    context.textBaseline = "middle";
    const counters = [
        { text: (data.counterBelow ?? "").replace("{0}", plainProse(l[TestsLayout.BelowIndex])), x: plot.x + gap / 2, align: "start" },
        { text: (data.counterAbove ?? "").replace("{0}", plainProse(l[TestsLayout.AboveIndex])), x: plot.x + plot.w - gap / 2, align: "end" },
    ];
    for (const counter of counters) {
        if (!counter.text) {
            continue;
        }
        const width = context.measureText(counter.text).width;
        const left = counter.align === "start" ? counter.x : counter.x - width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(left - 2, y - captionLine / 2, width + 4, captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.textMuted;
        context.textAlign = counter.align;
        context.fillText(counter.text, counter.x, y);
    }
    context.textBaseline = "alphabetic";
}

// The latest test (Test(Prefix − 1), its Z at geometry [6]): a highlight triangle under the
// baseline, its tip on the axis; clamped to the nearer edge with an outward chevron when its Z is
// outside the axis; none at prefix 0.
function drawLatestTest(context, metrics, frame, map, alpha) {
    const { g, l } = frame;
    if (!(l[Layout.PrefixIndex] > 0)) {
        return;
    }
    const z = g[TestsLayout.LatestZIndex];
    if (!Number.isFinite(z)) {
        return;
    }
    const zMin = g[TestsLayout.ZMinIndex];
    const zMax = g[TestsLayout.ZMaxIndex];
    const side = z < zMin ? -1 : z > zMax ? 1 : 0;
    const x = map.X(Math.min(Math.max(z, zMin), zMax));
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

// The power curve (DEC-117): the α line 1px text-muted labelled "α" at its right end, the power
// curve 2px dashed theory, the open theory ring at (μ, power) and the filled empirical dot at
// (μ, rate) - not at prefix 0 nor under NoData -, both at the nearer edge with an outward chevron
// in its colour when μ is outside the axis: right of the right edge, or inside the plot right of
// the ring past the left edge (F24).
function drawPowerPlot(context, metrics, frame, data, noData, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const muMin = g[TestsLayout.PowerXMinIndex];
    const muMax = g[TestsLayout.PowerXMaxIndex];
    const yMin = g[TestsLayout.PowerYMinIndex];
    const yMax = g[TestsLayout.PowerYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(muMax > muMin) || !(yMax > yMin)) {
        return;
    }

    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, muMin, muMax, yMin, yMax);
    const xTicks = ticks(muMin, muMax, 5);
    const yTicks = ticks(yMin, yMax, 5);
    drawTestsHeading(context, metrics, plot, data.powerHeading, alpha, metrics.secondCaptionRow);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    const level = g[TestsLayout.AlphaIndex];
    if (Number.isFinite(level)) {
        strokeLevel(context, plotMetrics, map, level, tokens.textMuted, 1, [], "butt", alpha, false);
    }

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    strokeTestsCurve(context, plotMetrics, g, l[TestsLayout.PowerOffsetIndex], l[TestsLayout.PowerPointCountIndex], map, [8, 5], "butt", alpha);
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.powerAxisY);
    // The power x labels its ends (spec Q-045, A1); the power y keeps its ticks (L5b).
    const ends = { x: endLabels(xTicks, muMin, muMax, false, false), y: plainLabels(yTicks) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.powerAxisX, yTitle.lines, alpha, yTitle.left, ends);
    drawEndLabels(context, metrics, map, [{ text: data.labelAlpha, y: level, color: tokens.textMuted }], alpha);

    const mu = g[TestsLayout.MuIndex];
    if (!Number.isFinite(mu)) {
        return;
    }
    const side = mu < muMin ? -1 : mu > muMax ? 1 : 0;
    const x = map.X(Math.min(Math.max(mu, muMin), muMax));
    const markers = [];
    const rate = g[TestsLayout.RejectionRateIndex];
    if (l[Layout.PrefixIndex] >= 1 && !noData && Number.isFinite(rate)) {
        markers.push({ y: map.Y(rate), color: tokens.empirical, dot: true });
    }
    const power = g[TestsLayout.PowerIndex];
    if (Number.isFinite(power)) {
        markers.push({ y: map.Y(power), color: tokens.theory, dot: false });
    }

    context.globalAlpha = alpha;
    context.setLineDash([]);
    for (const marker of markers) {
        context.beginPath();
        if (marker.dot) {
            context.fillStyle = marker.color;
            context.arc(x, marker.y, TestsDotRadius, 0, Math.PI * 2);
            context.fill();
        } else {
            context.strokeStyle = marker.color;
            context.lineWidth = tokens.strokeTheory;
            context.arc(x, marker.y, TestsRingRadius, 0, Math.PI * 2);
            context.stroke();
        }
        if (side !== 0) {
            // Past the right edge the chevron sits outside the plot; past the left edge it sits
            // inside, right of the ring, so it stays out of the y labels' gutter (F24).
            const tip = side < 0 ? x + TestsRingRadius + 3 : x + TestsRingRadius + 3 + TestsChevronArm;
            context.strokeStyle = marker.color;
            context.lineWidth = 1.5;
            context.beginPath();
            traceChevron(context, tip, marker.y, side, TestsChevronArm);
            context.stroke();
        }
    }
}

// The families of tests (DEC-118): the caption in its row ("Last {n} of {k} families", "{k}
// families" or a no-family caption; none under NoData), the 10 x 10 grid of T tiles oldest first
// in reading order - a family with a rejection filled negative, one without a 1px control-boundary
// outline - and the dashed text-muted tile of the family in progress (Prefix > k m, not under
// NoData); under it the share bar on [0, 1]: its 1px control-boundary track, the empirical fill to
// the family share at TestsBarAlpha with a 1px full empirical edge (k > 0, not under NoData;
// DEC-189), the dashed theory tick at 1 − (1 − p)ᵐ and the thin text-muted
// rate tick at p labelled "α" or "power" in the labels' row, "Share of families" under it.
function drawFamiliesPlot(context, metrics, frame, data, nullTrue, noData, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const units = l[TestsLayout.FamiliesPlotHeightIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(units > 0)) {
        return;
    }

    const rem = tokens.rootPx;
    const { captionSize, fonts, titleLine, tickRow } = metrics;
    const unit = plot.h / units;
    const bottom = plot.y + plot.h;
    drawTestsHeading(context, metrics, plot, data.familiesHeading, alpha, metrics.thirdCaptionRow);

    const k = l[TestsLayout.CompleteBlocksIndex];
    const tileCount = Math.min(l[TestsLayout.TileCountIndex], TestsTileSlots);
    const replicates = l[TestsLayout.ReplicatesIndex];
    const m = l[TestsLayout.FamilySizeIndex];
    const prefix = l[Layout.PrefixIndex];
    context.globalAlpha = alpha;
    if (!noData) {
        // Wrapped into its caption row from the row's top, under the heading's mb-1 (spec Q-025,
        // F22; spec Q-047, H4b).
        drawCaptionInRow(context, metrics, plot.x, plot.y - metrics.thirdCaptionRow + HeadingMarginRem * rem, plot.w,
            familiesNote(data, replicates, m, k, tileCount), alpha);
    }

    // The grid: the slot side min(w / 10, grid height / 10), left-aligned.
    const gridHeight = (units - TestsShareRowUnits) * unit;
    const side = Math.min(plot.w / TestsTileColumns, gridHeight / TestsTileColumns);
    const inset = side * TestsTileInset;
    const slot = (i) => ({
        x: plot.x + (i % TestsTileColumns) * side + inset,
        y: plot.y + Math.floor(i / TestsTileColumns) * side + inset,
        s: Math.max(0, side - 2 * inset),
    });
    const tilesAt = l[TestsLayout.TilesOffsetIndex];
    context.setLineDash([]);
    context.lineWidth = 1;
    for (let t = 0; t < tileCount; t++) {
        const { x, y, s } = slot(t);
        if (g[tilesAt + t] === 1) {
            context.fillStyle = tokens.negative;
            context.fillRect(x, y, s, s);
        } else {
            context.strokeStyle = tokens.controlBoundary;
            context.strokeRect(Math.round(x) + 0.5, Math.round(y) + 0.5, Math.max(0, Math.round(s) - 1), Math.max(0, Math.round(s) - 1));
        }
    }
    if (!noData && prefix > k * m && tileCount < TestsTileSlots) {
        const { x, y, s } = slot(tileCount);
        context.strokeStyle = tokens.textMuted;
        context.setLineDash([4, 3]);
        context.strokeRect(Math.round(x) + 0.5, Math.round(y) + 0.5, Math.max(0, Math.round(s) - 1), Math.max(0, Math.round(s) - 1));
        context.setLineDash([]);
    }

    // The share bar on [0, 1] across the plot's width.
    const top = plot.y + TestsShareTopUnits * unit;
    const height = TestsShareHeightUnits * unit;
    const reach = TestsShareTickReachUnits * unit;
    const X = (share) => plot.x + Math.min(Math.max(share, 0), 1) * plot.w;
    context.strokeStyle = tokens.controlBoundary;
    context.strokeRect(crisp(plot.x), crisp(top), Math.max(0, Math.round(plot.w) - 1), Math.max(0, Math.round(height) - 1));
    const share = g[TestsLayout.FamilyRateIndex];
    if (!noData && k > 0 && Number.isFinite(share)) {
        const width = X(share) - plot.x;
        context.globalAlpha = alpha * TestsBarAlpha;
        context.fillStyle = tokens.empirical;
        context.fillRect(plot.x, top, width, height);
        context.globalAlpha = alpha;
        if (Math.round(width) >= 1) {
            context.strokeStyle = tokens.empirical;
            context.strokeRect(crisp(plot.x), crisp(top), Math.max(0, Math.round(width) - 1), Math.max(0, Math.round(height) - 1));
        }
    }
    const expected = g[TestsLayout.ExpectedFamilyRateIndex];
    if (Number.isFinite(expected)) {
        context.strokeStyle = tokens.theory;
        context.lineWidth = tokens.strokeLine;
        context.setLineDash([4, 3]);
        context.beginPath();
        context.moveTo(X(expected), top - reach);
        context.lineTo(X(expected), top + height + reach);
        context.stroke();
        context.setLineDash([]);
    }
    const p = g[TestsLayout.ExpectedRejectionRateIndex];
    if (Number.isFinite(p)) {
        const x = crisp(X(p));
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = 1;
        context.beginPath();
        context.moveTo(x, top - reach);
        context.lineTo(x, top + height + reach);
        context.stroke();

        const label = nullTrue ? data.labelAlpha : data.labelPower;
        if (label) {
            context.fillStyle = tokens.textMuted;
            context.font = `${captionSize}px ${tokens.fontSans}`;
            context.textBaseline = "middle";
            const half = context.measureText(label).width / 2 + 2;
            context.textAlign = "center";
            context.fillText(label, Math.min(Math.max(X(p), plot.x + half), plot.x + plot.w - half), bottom + XLabelGapRem * rem + tickRow / 2);
            context.textBaseline = "alphabetic";
        }
    }

    if (data.shareLabel) {
        context.fillStyle = tokens.text;
        context.font = `${fonts.title}px ${tokens.fontSans}`;
        context.textAlign = "center";
        context.textBaseline = "middle";
        context.fillText(data.shareLabel, plot.x + plot.w / 2, bottom + XLabelGapRem * rem + tickRow + titleLine / 2);
        context.textBaseline = "alphabetic";
    }
}

export default {
    kinds: [KindTests],
    sameShape: sameShapeTests,
    between: betweenTests,
    measure: measureTests,
    draw: drawTestsFrame,
};
