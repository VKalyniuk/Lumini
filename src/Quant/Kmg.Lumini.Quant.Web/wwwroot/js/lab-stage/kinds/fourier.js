// The lab stage module of the Fourier kind (LAB12, spec Q-040).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindFourier, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem, XLabelGapRem,
    ChartGapRem, PlotClipPx, TestsTriangleHalf, TestsTriangleHeight, tokens, titleSpans, yTitleColumns, yTitleColumn,
    yTitleOf, measureSmallPair, drawPlotAxes, clampedMap, clampView, drawHeading, drawMeasurePill, wrapCaption,
    drawCaptionInRow, captionRowPx, CaptionGapRem, HeadingMarginRem, drawGrid, glow, noGlow, withAlpha, crisp, ticks, endLabels, decades, plainProse, labelColumnPx,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The Fourier kind (LAB12, spec Q-040, Stage module: layout v14 and the Fourier kind, The price
// chart, The error chart, The integrand chart). Top to bottom: the caption row (as tall as the
// caption shown wraps to, at least CaptionRowRem; spec Q-050, B1, DEC-426; its captions joined
// with a middle dot), the price chart at the other kinds' 2:1 height
// (ViewBoxHeight x scale) with its x labels' row and title; then, when layout [16] > 0, ChartGapRem
// and the small pair (measureSmallPair; side by side from a 768 px viewport, stacked below; each
// plot at least SmallPlotMinRem tall, stretched, as the SVG's): left
// the error chart under its heading row (heading and FIN-03's Q pill) and its caption row (B1),
// right the integrand chart under its heading row (heading with K* and the Q pill). The price chart
// has no heading of its own: the page's shared-model line above the stage carries it.
//
// The price chart: x "Strike K" over [StrikeMin, StrikeMax], y "Call price" over [0, PriceMax]. The
// K* marker is a 1px dashed text-muted vertical line at geometry [9], labelled data-label-kstar at
// its top. The analytic curve is dashed theory through its A points (gaps where not a number); the
// FFT nodes are dots (r = 2.5) in the empirical role; a node priced above PriceMax or below -1e-3
// PriceMax is a small triangle on the top or bottom edge pointing out of the plot, one in
// [-1e-3 PriceMax, 0) a dot at 0. The Monte Carlo marks are diamonds with their 1.96 SE bars in the
// highlight role (never the nodes' colour); none under NoData (flag bit 0); at reduced alpha under
// Provisional (flag bit 1). The caption row: "Showing {D} of {count} grid nodes" under NodesThinned
// (flag bit 3), "{n} nodes off the chart" when layout [17] > 0 (singular at 1) and the DEC-54
// caption under HasCaption (flag bit 4).
//
// The error chart: x as the price chart, y log over [ErrorYMin, ErrorYMax] (values) with a tick at
// every decade (decades()), labelled as powers of ten ("10" with a superscript exponent; 1 and 10
// as they are). The accuracy window [0.7 S0, 1.4 S0] is a light band labelled data-label-accuracy;
// the interpolated error is a 1px empirical line (gaps where not a number), the node errors empirical
// dots, the Monte Carlo standard errors highlight diamonds (none under NoData; reduced alpha under
// Provisional). An error at or below ErrorFloor sits on the floor; its caption counts them (layout
// [18]): data-caption-floor ({0} the count), data-caption-floor-one at 1, none at 0.
//
// The integrand chart: x "Frequency v" over [0, IntegrandXMax], y over [IntegrandYMin,
// IntegrandYMax]; the integrand's 481 values as a 1.5px dashed theory line, the Q quadrature values at
// v_j = j eta as empirical dots, the truncation point N eta as a 1.5px warning vertical line
// labelled data-label-truncation, or, under TruncationBeyondAxis (flag bit 2), the end label
// data-label-truncation-beyond ({0} N eta) at the plot's top right instead.
//
// A compact stage (a card) draws the price chart's analytic curve and nodes (with their off-chart
// triangles) only: no grid, axes,
// marker, Monte Carlo marks, captions or small plots. The kind has no pointer hook (no tooltip).
// Everything is cut at its plot's edge (inflated by PlotClipPx); a strike beyond the held x axis is
// clipped, never counted.
//
// The words are the canvas's data attributes (Text/Lab12Text): data-strike-axis-x (both strike
// charts' x title), data-price-axis-y, data-label-kstar, data-caption-thinned ({0} D, {1} the
// window's node count), data-caption-off-chart ({0} the count), data-caption-off-chart-one (at 1),
// data-caption (DEC-54),
// data-error-heading, data-error-axis-y, data-label-accuracy, data-caption-floor ({0} the count),
// data-caption-floor-one, data-integrand-heading ({0} K*), data-integrand-axis-x,
// data-integrand-axis-y, data-label-truncation and data-label-truncation-beyond ({0} N eta). K* and
// N eta are written to 2 decimals, trailing zeros dropped; counts and values by plainProse().
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header ([6] Progress the paths, [11] Prefix the Monte Carlo paths used, [10] the tag),
// [19]..[22] are 0:
//   [2] DrawnNodeCount       D (<= 241)       [3] McCount          7 (0 under NoData)
//   [4] CurvePointCount      A (241)          [5] GridExponent     n (N = 2^n)
//   [7] QuadratureNodeCount  Q (0 above 400)  [8] WindowNodeCount  nodes in [0.5 S0, 2 S0]
//   [9] NodesOffset          (= GeometryHeaderLength, 13; D x 3)
//   [12] CurveOffset         (= NodesOffset + 3D; A x 3)
//   [13] McOffset            (= CurveOffset + 3A; McCount x 4)
//   [14] IntegrandOffset     (= McOffset + 4 McCount; 481)
//   [15] QuadratureOffset    (= IntegrandOffset + 481; Q)
//   [16] SmallPlotHeight     both small plots' height in viewBox units (400; 0 in compact mode),
//                            relative to their own width (800)
//   [17] NodesOffChart       [18] ErrorsBelowFloor
//   [23] Flags               bit 0 NoData, bit 1 Provisional, bit 2 TruncationBeyondAxis,
//                            bit 3 NodesThinned, bit 4 HasCaption
// geometry (Float64Array), in data units (strikes, prices, errors and SEs as prices are):
//   [0] StrikeMin [1] StrikeMax [2] PriceMax [3] ErrorYMin [4] ErrorYMax (values, not exponents)
//   [5] IntegrandXMax [6] IntegrandYMin [7] IntegrandYMax [8] TruncationPoint N eta [9] K*
//   [10] S0 [11] ErrorFloor (1e-12) [12] FrequencyStep eta          (GeometryHeaderLength = 13)
//   NodesOffset + 3d: node d's strike, FFT price, absolute error (NaN = no price, not drawn);
//   CurveOffset + 3a: curve point a's strike, analytic price, interpolated error (NaN = a gap);
//   McOffset + 4m: mark m's strike, price, 1.96 SE half width, SE (NaN = undefined, not drawn);
//   IntegrandOffset + i: the integrand at v = i IntegrandXMax / 480 (i = 0..480);
//   QuadratureOffset + j: the integrand at v_j = j eta (j = 0..Q-1).

// The Fourier kind's own entries (LAB12).
const FourierLayout = Object.freeze({
    DrawnNodeCountIndex: 2,
    McCountIndex: 3,
    CurvePointCountIndex: 4,
    GridExponentIndex: 5,
    QuadratureNodeCountIndex: 7,
    WindowNodeCountIndex: 8,
    NodesOffsetIndex: 9,
    CurveOffsetIndex: 12,
    McOffsetIndex: 13,
    IntegrandOffsetIndex: 14,
    QuadratureOffsetIndex: 15,
    SmallPlotHeightIndex: 16,
    NodesOffChartIndex: 17,
    ErrorsBelowFloorIndex: 18,
    FlagsIndex: 23,
    StrikeMinIndex: 0,
    StrikeMaxIndex: 1,
    PriceMaxIndex: 2,
    ErrorYMinIndex: 3,
    ErrorYMaxIndex: 4,
    IntegrandXMaxIndex: 5,
    IntegrandYMinIndex: 6,
    IntegrandYMaxIndex: 7,
    TruncationPointIndex: 8,
    IntegrandStrikeIndex: 9,
    SpotIndex: 10,
    ErrorFloorIndex: 11,
    FrequencyStepIndex: 12,
    GeometryHeaderLength: 13,
    NodeStride: 3,
    CurveStride: 3,
    McStride: 4,
});

// Mirrors StageLayout.FourierIntegrandPointCount: the integrand's values over [0, IntegrandXMax].
const FourierIntegrandPointCount = 481;

// The Fourier kind's Flags (layout [23]).
const FourierFlagNoData = 1;
const FourierFlagProvisional = 2;
const FourierFlagTruncationBeyondAxis = 4;
const FourierFlagNodesThinned = 8;
const FourierFlagHasCaption = 16;

// FIN-03's letter on the error and integrand headings' pills (LabMeasureBadge.Letter).
const FourierLetterQ = "Q";

// The accuracy window as multiples of S0; a node off the chart below -OffChartShare PriceMax.
const AccuracyLow = 0.7;
const AccuracyHigh = 1.4;
const OffChartShare = 1e-3;

// The marks in px: a node's and a quadrature dot's radius, a diamond's half diagonal, the Monte
// Carlo bars' width and cap half width, the K* marker's width and dash, the integrand's and the
// truncation line's width, the interpolated error line's width; the integrand's dash, the analytic
// curve's (DS-10). The Provisional marks' alpha; the
// accuracy band's fill alpha of text-muted.
const NodeRadiusPx = 2.5;
const QuadratureRadiusPx = 2;
const DiamondHalfPx = 4.5;
const McBarPx = 1.5;
const McCapHalfPx = 3;
const KStarPx = 1;
const KStarDash = [4, 3];
const IntegrandPx = 1.5;
const TheoryDash = [8, 5];
const TruncationPx = 1.5;
const ErrorLinePx = 1;
const ProvisionalAlpha = 0.45;
const AccuracyBandAlpha = 0.1;

// The small plots' least height in rem (Lab12ChartModel.SmallPlotMinRem, as LAB11's heatmap): on a
// phone a plot half as tall as wide is shorter than the integrand's y title (review round 1, D5).
const SmallPlotMinRem = 8;

// The y ticks' target counts; the decimals of K* and N eta in the words; the caption separator.
const YTicks = 5;
const StrikeXTicks = 8;
const IntegrandXTicks = 6;
const ValueDecimals = 2;
const CaptionSeparator = " \u00B7 ";

// The superscript digits and minus of a decade's label.
const SuperscriptDigits = "\u2070\u00B9\u00B2\u00B3\u2074\u2075\u2076\u2077\u2078\u2079";
const SuperscriptMinus = "\u207B";

// The Fourier kind (spec Q-040, Tweens): a morph needs the same D, A, I, n and Monte Carlo count;
// the quadrature count Q moves with the integrand axis and may differ.
function sameShapeFourier(a, b) {
    const L = FourierLayout;
    const integrandCount = (l) => l[L.QuadratureOffsetIndex] - l[L.IntegrandOffsetIndex];
    return a.l[L.DrawnNodeCountIndex] === b.l[L.DrawnNodeCountIndex]
        && a.l[L.CurvePointCountIndex] === b.l[L.CurvePointCountIndex]
        && integrandCount(a.l) === integrandCount(b.l)
        && a.l[L.GridExponentIndex] === b.l[L.GridExponentIndex]
        && a.l[L.McCountIndex] === b.l[L.McCountIndex];
}

// The Fourier frame between from and to (spec Q-040, Tweens), for a morph and a grow alike: at each
// frame's own offsets it moves the geometry header but the error axis's ends [3], [4] (the target's:
// no lerp of a log range), the node strikes and prices, the curve, the Monte Carlo marks and the
// integrand's values; the node errors, the quadrature dots, the flags and the counters are the
// target's. A value that is not finite in either frame takes the target's. The integrand moves by
// frequency, not by index: each frame samples its own [0, IntegrandXMax], so point i of the frame
// between, at v = i x / (I - 1) on the moved axis x, takes each frame's value at that v and lerps
// them, or the one frame's whose axis reaches v; the curve and the quadrature dots, drawn at v_j on
// the same axis, then share one v scale in every frame.
function betweenFourier(from, to, e) {
    const L = FourierLayout;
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
        if (i !== L.ErrorYMinIndex && i !== L.ErrorYMaxIndex) {
            lerpAt(i, i);
        }
    }
    const nodes = Math.min(fl[L.DrawnNodeCountIndex], tl[L.DrawnNodeCountIndex]);
    for (let d = 0; d < nodes; d++) {
        const a = fl[L.NodesOffsetIndex] + L.NodeStride * d;
        const b = tl[L.NodesOffsetIndex] + L.NodeStride * d;
        lerpAt(a, b);
        lerpAt(a + 1, b + 1);
    }
    block(L.CurveOffsetIndex, L.CurveStride * Math.min(fl[L.CurvePointCountIndex], tl[L.CurvePointCountIndex]));
    block(L.McOffsetIndex, L.McStride * Math.min(fl[L.McCountIndex], tl[L.McCountIndex]));
    const last = FourierIntegrandPointCount - 1;
    const xMax = g[L.IntegrandXMaxIndex];
    for (let i = 0; i <= last; i++) {
        const v = i * xMax / last;
        const a = integrandAt(from, v);
        const b = integrandAt(to, v);
        g[tl[L.IntegrandOffsetIndex] + i] = b === undefined ? (a ?? NaN)
            : a === undefined ? b
            : Number.isFinite(a) && Number.isFinite(b) ? a + (b - a) * e : b;
    }
    return { g, l: tl };
}

// Frame's integrand at frequency v, linear between its two samples around v (not a number when
// either is not); undefined beyond its axis [0, IntegrandXMax].
function integrandAt(frame, v) {
    const L = FourierLayout;
    const { g, l } = frame;
    const xMax = g[L.IntegrandXMaxIndex];
    const last = FourierIntegrandPointCount - 1;
    if (!(xMax > 0) || !(v >= 0) || v > xMax * (1 + 1e-12)) {
        return undefined;
    }
    const at = l[L.IntegrandOffsetIndex];
    const f = Math.min(last, v / xMax * last);
    const i = Math.min(last - 1, Math.floor(f));
    const t = f - i;
    const y0 = g[at + i];
    const y1 = g[at + i + 1];
    return t === 0 ? y0 : t === 1 ? y1 : Number.isFinite(y0) && Number.isFinite(y1) ? y0 + (y1 - y0) * t : NaN;
}

// The y titles of the three charts, as drawn (the measure's y-title columns).
function yTitlesFourier(frame, canvas) {
    const data = canvas.dataset;
    return {
        plot: data.priceAxisY ?? null,
        secondPlot: data.errorAxisY ?? null,
        thirdPlot: data.integrandAxisY ?? null,
    };
}

// A decade's label: "10" with a superscript exponent, 1 and 10 as they are.
function decadeLabel(value) {
    const exponent = Math.round(Math.log10(value));
    if (exponent === 0) {
        return "1";
    }
    if (exponent === 1) {
        return "10";
    }
    const digits = Array.from(String(Math.abs(exponent)), (digit) => SuperscriptDigits[Number(digit)]).join("");
    return "10" + (exponent < 0 ? SuperscriptMinus : "") + digits;
}

const NoEnds = Object.freeze({ ticks: [], texts: [], low: false, high: false });

// The y axes' label ticks (DS-20): the price chart's endLabels() over [0, PriceMax], the error
// chart's decades with their power-of-ten labels (no added ends) and the integrand's endLabels().
function fourierYEnds(g) {
    const L = FourierLayout;
    const linear = (min, max) => max > min ? endLabels(ticks(min, max, YTicks), min, max, false, false) : NoEnds;
    const errorMin = g[L.ErrorYMinIndex];
    const errorMax = g[L.ErrorYMaxIndex];
    const errorTicks = decades(errorMin, errorMax);
    return {
        price: linear(0, g[L.PriceMaxIndex]),
        error: { ticks: errorTicks, texts: errorTicks.map(decadeLabel), low: false, high: false },
        integrand: linear(g[L.IntegrandYMinIndex], g[L.IntegrandYMaxIndex]),
    };
}

// A template's {0}, {1}, ... filled with values through plainProse().
function fill(template, ...values) {
    return values.reduce((text, value, i) => text.replace(`{${i}}`, plainProse(value)), template ?? "");
}

// A value to ValueDecimals, trailing zeros dropped (K*, N eta).
function fixed(value) {
    return Number.isFinite(value) ? Number(value.toFixed(ValueDecimals)) : NaN;
}

// The price chart's caption row: the thinned nodes, the nodes off the chart and the DEC-54 caption,
// joined with a middle dot; with all, every one of them (the measure's reserved row, with the
// window's node count for the off-chart count).
function priceCaption(l, data, all) {
    const L = FourierLayout;
    const flags = l[L.FlagsIndex];
    const window = l[L.WindowNodeCountIndex];
    const offChart = l[L.NodesOffChartIndex];
    const captions = [];
    if (all || (flags & FourierFlagNodesThinned) !== 0) {
        captions.push(fill(data.captionThinned, l[L.DrawnNodeCountIndex], window));
    }
    if (all || offChart > 0) {
        captions.push(!all && offChart === 1
            ? data.captionOffChartOne
            : fill(data.captionOffChart, all ? Math.max(offChart, window) : offChart));
    }
    if (all || (flags & FourierFlagHasCaption) !== 0) {
        captions.push(data.caption);
    }
    return captions.filter((caption) => caption).join(CaptionSeparator);
}

// A caption in its row from top, row high (spec Q-050, B1): drawn with drawCaptionInRow and clipped
// to the row, so during a cross-fade each frame's caption stays in the target's row.
function drawCaptionClipped(context, metrics, left, top, maxWidth, row, text, alpha) {
    if (!text) {
        return;
    }
    context.save();
    context.beginPath();
    context.rect(left, top, maxWidth, row);
    context.clip();
    drawCaptionInRow(context, metrics, left, top, maxWidth, text, alpha);
    context.restore();
}

// The error chart's caption: the errors drawn on the floor, singular at 1, none at 0.
function floorCaption(data, count) {
    if (!(count > 0)) {
        return null;
    }
    return count === 1 ? data.captionFloorOne : fill(data.captionFloor, count);
}

// The Fourier kind's box (spec Q-040, Stage module). Top to bottom: the caption row (spec Q-050, B1,
// DEC-426: as many caption lines as the caption shown wraps to at the chart's width, at least
// CaptionRowRem) and CaptionGapRem, the price chart (ViewBoxHeight x scale) with its x labels' row
// and title; when layout [16] > 0, ChartGapRem and the error and integrand charts
// (measureSmallPair, error left), each under a heading row: the error chart's row the heading's
// mb-1 (HeadingMarginRem), the floor caption shown wrapped at its column (B1) and CaptionGapRem
// (B6); the integrand's the heading's mb-1 and an empty row's mb-1.
function measureFourier(stage, width, chart, fonts) {
    const L = FourierLayout;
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
    const titles = yTitlesFourier(stage.target, stage.canvas);
    const yEnds = fourierYEnds(g);

    // A caption row (spec Q-050, B1): the lines the caption shown wraps to at maxWidth, at least
    // CaptionRowRem (the SVG's min-h-5).
    const rowOf = (text, maxWidth) => {
        context.font = `${captionSize}px ${tokens.fontSans}`;
        return captionRowPx(wrapCaption(context, text, maxWidth).length, captionLine);
    };
    const captionRow = rowOf(priceCaption(l, data, false), chart);

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const widest = labelColumnPx(yEnds.price.texts);
    const { lines: [lines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + captionRow + CaptionGapRem * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        return { scale, plot, titles: [titleSpans(titles.plot, plot.h, tickSpan)] };
    });

    const units = Math.max(0, l[L.SmallPlotHeightIndex]);
    let height = plot.y + plot.h + under;
    let secondPlot = null;
    let thirdPlot = null;
    let secondCaptionRow = 0;
    let thirdCaptionRow = 0;
    let pairTitles = {};
    if (units > 0) {
        // The error row: the heading's mb-1, the floor caption shown wrapped at its column (the
        // SVG's col-span-3) and its gap; the integrand's the heading's mb-1 and an empty row's mb-1.
        const floorShown = floorCaption(data, l[L.ErrorsBelowFloorIndex]);
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            height + ChartGapRem * rem,
            yEnds.error.texts,
            yEnds.integrand.texts,
            units,
            units,
            (plotWidth, columnWidth) => (HeadingMarginRem + CaptionGapRem) * rem + rowOf(floorShown, columnWidth),
            (HeadingMarginRem + CaptionGapRem) * rem,
            titles.secondPlot,
            titles.thirdPlot,
            SmallPlotMinRem * rem);
        secondPlot = pair.secondPlot;
        thirdPlot = pair.thirdPlot;
        secondCaptionRow = pair.secondCaptionRow;
        thirdCaptionRow = pair.thirdCaptionRow;
        height = pair.height;
        pairTitles = pair.yTitles;
    }

    return {
        compact: false,
        fourier: true,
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
        captionRow,
        secondCaptionRow,
        thirdCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, titles.plot, plot.h + tickSpan, lines, 0),
            ...pairTitles,
        },
    };
}

function drawFourierFrame(context, metrics, frame, alpha, canvas) {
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

    drawPrice(context, metrics, frame, data, alpha);
    if (!metrics.compact) {
        const { plot } = metrics;
        drawCaptionClipped(context, metrics, 0, PadTop, plot.x + plot.w, metrics.captionRow,
            priceCaption(frame.l, data, false), alpha);
        if (metrics.fourier) {
            drawError(context, metrics, frame, data, alpha);
            drawIntegrand(context, metrics, frame, data, alpha);
        }
    }

    context.restore();
}

// Clips to a plot inflated by PlotClipPx: data beyond the axes is cut at the plot's edge.
function clipToPlot(context, plot) {
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
}

// The Monte Carlo marks' alpha: reduced under Provisional.
function mcAlpha(flags, alpha) {
    return (flags & FourierFlagProvisional) !== 0 ? alpha * ProvisionalAlpha : alpha;
}

// A line through count points at geometry offset at, stride entries apart, x the entry xEntry and
// y the entry yEntry, on map: colour, width in px, dash, with the line glow (dark only). A point
// whose x or y is not finite starts a new run (a gap).
function strokeSeries(context, metrics, g, at, count, stride, xEntry, yEntry, map, colour, width, dash, alpha) {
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
        const x = g[at + stride * i + xEntry];
        const y = g[at + stride * i + yEntry];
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

// Filled dots of radius px at the points, one path, in colour with the marker glow (dark only).
function fillDots(context, metrics, points, radius, colour, alpha) {
    if (points.length === 0 || !(alpha > 0)) {
        return;
    }
    context.beginPath();
    for (const [x, y] of points) {
        context.moveTo(x + radius, y);
        context.arc(x, y, radius, 0, Math.PI * 2);
    }
    context.globalAlpha = alpha;
    context.fillStyle = colour;
    const glowing = glow(context, metrics, colour, tokens.glowMarkerBlur, tokens.glowMarkerAlpha);
    context.fill();
    if (glowing) {
        noGlow(context);
    }
}

// A diamond centred at (x, y) in the highlight role with a 1px surface outline.
function drawDiamond(context, x, y, alpha) {
    context.globalAlpha = alpha;
    context.fillStyle = tokens.highlight;
    context.strokeStyle = tokens.surface;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(x, y - DiamondHalfPx);
    context.lineTo(x + DiamondHalfPx, y);
    context.lineTo(x, y + DiamondHalfPx);
    context.lineTo(x - DiamondHalfPx, y);
    context.closePath();
    context.fill();
    context.stroke();
}

// A label beside the vertical line at x, at the top of the plot: right of the line, or left of it
// when it would run past the plot's right edge; caption size, in colour, on a surface backing.
function drawLineLabel(context, metrics, plot, x, text, colour, alpha) {
    if (!text) {
        return;
    }
    const gap = ColumnGapRem * tokens.rootPx / 2;
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    const left = x + gap + width <= plot.x + plot.w ? x + gap : x - gap - width;
    const top = plot.y + 2;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(left - 2, top, width + 4, metrics.captionLine);
    context.globalAlpha = alpha;
    context.fillStyle = colour;
    context.textAlign = "start";
    context.textBaseline = "middle";
    context.fillText(text, left, top + metrics.captionLine / 2);
    context.textBaseline = "alphabetic";
}

// A small chart's heading in its row, whose bottom is rowBottom, from left, with FIN-03's Q pill one
// column gap after it, centred on the row.
function drawFourierHeading(context, metrics, left, rowBottom, text, alpha) {
    if (!text) {
        return;
    }
    drawHeading(context, metrics, { left, y: rowBottom }, text, alpha);
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = left + context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - (metrics.titleLine + metrics.captionLine) / 2, FourierLetterQ, tokens.measureQ, tokens);
}

// The price chart: grid, the K* marker, the analytic curve, the FFT nodes (dots, or triangles on
// the edge for the nodes off the chart), the Monte Carlo diamonds and bars, the axes and the K*
// label. A compact stage draws the curve and the nodes only.
function drawPrice(context, metrics, frame, data, alpha) {
    const L = FourierLayout;
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[L.StrikeMinIndex];
    const xMax = g[L.StrikeMaxIndex];
    const yMax = g[L.PriceMaxIndex];
    if (!(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > 0)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, xMax, 0, yMax);
    const xTicks = ticks(xMin, xMax, StrikeXTicks);
    const yEnds = fourierYEnds(g).price;
    const kStar = g[L.IntegrandStrikeIndex];
    const kStarShown = !compact && Number.isFinite(kStar) && kStar >= xMin && kStar <= xMax;
    if (!compact) {
        drawGrid(context, plot, xTicks, yEnds.ticks, map.X, map.Y, [], alpha);
    }

    context.save();
    clipToPlot(context, plot);
    if (kStarShown) {
        const x = crisp(map.X(kStar));
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = KStarPx;
        context.setLineDash(KStarDash);
        context.beginPath();
        context.moveTo(x, plot.y);
        context.lineTo(x, plot.y + plot.h);
        context.stroke();
        context.setLineDash([]);
    }

    strokeSeries(context, plotMetrics, g, l[L.CurveOffsetIndex], l[L.CurvePointCountIndex], L.CurveStride, 0, 1, map,
        tokens.theory, tokens.strokeTheory, TheoryDash, alpha);

    // The nodes: dots inside the axis, triangles on the edge beyond it; strikes off the x axis skipped.
    const nodesAt = l[L.NodesOffsetIndex];
    const dots = [];
    const above = [];
    const below = [];
    for (let d = 0; d < l[L.DrawnNodeCountIndex]; d++) {
        const strike = g[nodesAt + L.NodeStride * d];
        const price = g[nodesAt + L.NodeStride * d + 1];
        if (!Number.isFinite(strike) || !Number.isFinite(price) || strike < xMin || strike > xMax) {
            continue;
        }
        const x = map.X(strike);
        if (price > yMax) {
            above.push(x);
        } else if (price < -OffChartShare * yMax) {
            below.push(x);
        } else {
            dots.push([x, map.Y(Math.max(price, 0))]);
        }
    }
    fillDots(context, plotMetrics, dots, NodeRadiusPx, tokens.empirical, alpha);
    if (above.length + below.length > 0) {
        context.beginPath();
        const top = plot.y;
        const bottom = plot.y + plot.h;
        for (const x of above) {
            context.moveTo(x, top);
            context.lineTo(x + TestsTriangleHalf, top + TestsTriangleHeight);
            context.lineTo(x - TestsTriangleHalf, top + TestsTriangleHeight);
            context.closePath();
        }
        for (const x of below) {
            context.moveTo(x, bottom);
            context.lineTo(x - TestsTriangleHalf, bottom - TestsTriangleHeight);
            context.lineTo(x + TestsTriangleHalf, bottom - TestsTriangleHeight);
            context.closePath();
        }
        context.globalAlpha = alpha;
        context.fillStyle = tokens.empirical;
        context.fill();
    }

    if (!compact && (flags & FourierFlagNoData) === 0) {
        drawMcPrices(context, frame, map, mcAlpha(flags, alpha));
    }
    context.restore();
    if (compact) {
        return;
    }

    const yTitle = yTitleOf(context, metrics, "plot", data.priceAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: yEnds };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.strikeAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (kStarShown) {
        drawLineLabel(context, metrics, plot, map.X(kStar), data.labelKstar, tokens.textMuted, alpha);
    }
}

// The Monte Carlo prices: each mark's 1.96 SE bar (with caps) and its diamond on top; a mark whose
// strike or price is not finite is not drawn, a bar whose half width is not finite neither.
function drawMcPrices(context, frame, map, alpha) {
    const L = FourierLayout;
    const { g, l } = frame;
    const at = l[L.McOffsetIndex];
    const count = l[L.McCountIndex];
    const marks = [];
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.highlight;
    context.lineWidth = McBarPx;
    context.setLineDash([]);
    context.beginPath();
    for (let m = 0; m < count; m++) {
        const strike = g[at + L.McStride * m];
        const price = g[at + L.McStride * m + 1];
        const half = g[at + L.McStride * m + 2];
        if (!Number.isFinite(strike) || !Number.isFinite(price)) {
            continue;
        }
        const x = map.X(strike);
        marks.push([x, map.Y(price)]);
        if (Number.isFinite(half) && half > 0) {
            const top = map.Y(price + half);
            const bottom = map.Y(price - half);
            context.moveTo(x, top);
            context.lineTo(x, bottom);
            context.moveTo(x - McCapHalfPx, top);
            context.lineTo(x + McCapHalfPx, top);
            context.moveTo(x - McCapHalfPx, bottom);
            context.lineTo(x + McCapHalfPx, bottom);
        }
    }
    context.stroke();
    for (const [x, y] of marks) {
        drawDiamond(context, x, y, alpha);
    }
}

// The error chart (question 11): heading and Q pill, the floor caption, grid, the accuracy band and
// its label, the interpolated error line, the node errors, the Monte Carlo standard errors, axes.
// An error at or below the floor is drawn on it.
function drawError(context, metrics, frame, data, alpha) {
    const L = FourierLayout;
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[L.StrikeMinIndex];
    const xMax = g[L.StrikeMaxIndex];
    const yMin = g[L.ErrorYMinIndex];
    const yMax = g[L.ErrorYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMin > 0) || !(yMax > yMin)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const scale = plot.w / ViewBoxWidth;
    const plotMetrics = { ...metrics, scale };
    const height = plot.h / scale;
    const floor = g[L.ErrorFloorIndex] > 0 ? g[L.ErrorFloorIndex] : yMin;
    const logMin = Math.log10(yMin);
    const logSpan = Math.log10(yMax) - logMin;
    const map = {
        plot,
        X: (k) => plot.x + clampView((k - xMin) / (xMax - xMin) * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (v) => plot.y + clampView(height - (Math.log10(Math.max(v, floor)) - logMin) / logSpan * height, height) * scale,
    };
    const xTicks = ticks(xMin, xMax, StrikeXTicks);
    const yEnds = fourierYEnds(g).error;
    const headingBottom = plot.y - metrics.secondCaptionRow;
    const left = plot.left ?? 0;
    const margins = (HeadingMarginRem + CaptionGapRem) * tokens.rootPx;
    drawFourierHeading(context, metrics, left, headingBottom, data.errorHeading, alpha);
    drawCaptionClipped(context, metrics, left, headingBottom + HeadingMarginRem * tokens.rootPx, plot.x + plot.w - left,
        metrics.secondCaptionRow - margins, floorCaption(data, l[L.ErrorsBelowFloorIndex]), alpha);
    drawGrid(context, plot, xTicks, yEnds.ticks, map.X, map.Y, [], alpha);

    context.save();
    clipToPlot(context, plot);

    // The accuracy window, a light text-muted band over the plot's height, labelled at its top.
    const spot = g[L.SpotIndex];
    let bandLeft = NaN;
    if (spot > 0) {
        bandLeft = Math.max(plot.x, map.X(AccuracyLow * spot));
        const bandRight = Math.min(plot.x + plot.w, map.X(AccuracyHigh * spot));
        if (bandRight > bandLeft) {
            const fillColour = withAlpha(tokens.textMuted, AccuracyBandAlpha);
            context.globalAlpha = fillColour ? alpha : alpha * AccuracyBandAlpha;
            context.fillStyle = fillColour ?? tokens.textMuted;
            context.fillRect(bandLeft, plot.y, bandRight - bandLeft, plot.h);
        } else {
            bandLeft = NaN;
        }
    }

    strokeSeries(context, plotMetrics, g, l[L.CurveOffsetIndex], l[L.CurvePointCountIndex], L.CurveStride, 0, 2, map,
        tokens.empirical, ErrorLinePx, [], alpha);

    const nodesAt = l[L.NodesOffsetIndex];
    const dots = [];
    for (let d = 0; d < l[L.DrawnNodeCountIndex]; d++) {
        const strike = g[nodesAt + L.NodeStride * d];
        const error = g[nodesAt + L.NodeStride * d + 2];
        if (Number.isFinite(strike) && Number.isFinite(error) && strike >= xMin && strike <= xMax) {
            dots.push([map.X(strike), map.Y(error)]);
        }
    }
    fillDots(context, plotMetrics, dots, NodeRadiusPx, tokens.empirical, alpha);

    if ((flags & FourierFlagNoData) === 0) {
        const at = l[L.McOffsetIndex];
        const marksAlpha = mcAlpha(flags, alpha);
        for (let m = 0; m < l[L.McCountIndex]; m++) {
            const strike = g[at + L.McStride * m];
            const standardError = g[at + L.McStride * m + 3];
            if (Number.isFinite(strike) && Number.isFinite(standardError)) {
                drawDiamond(context, map.X(strike), map.Y(standardError), marksAlpha);
            }
        }
    }

    if (Number.isFinite(bandLeft) && data.labelAccuracy) {
        context.globalAlpha = alpha;
        context.fillStyle = tokens.textMuted;
        context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
        context.textAlign = "start";
        context.textBaseline = "middle";
        context.fillText(data.labelAccuracy, bandLeft + ColumnGapRem * tokens.rootPx / 2, plot.y + metrics.captionLine / 2 + 2);
        context.textBaseline = "alphabetic";
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.errorAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: yEnds };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.strikeAxisX, yTitle.lines, alpha, yTitle.left, ends);
}

// The integrand chart (question 12): heading with K* and the Q pill, grid, the integrand line, the
// quadrature dots, the truncation line (or, beyond the axis, its end label), axes.
function drawIntegrand(context, metrics, frame, data, alpha) {
    const L = FourierLayout;
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const xMax = g[L.IntegrandXMaxIndex];
    const yMin = g[L.IntegrandYMinIndex];
    const yMax = g[L.IntegrandYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > 0) || !(yMax > yMin)) {
        return;
    }

    const flags = l[L.FlagsIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, xMax, yMin, yMax);
    const xTicks = ticks(0, xMax, IntegrandXTicks);
    const yEnds = fourierYEnds(g).integrand;
    const left = plot.left ?? 0;
    drawFourierHeading(context, metrics, left, plot.y - metrics.thirdCaptionRow,
        fill(data.integrandHeading, fixed(g[L.IntegrandStrikeIndex])), alpha);
    drawGrid(context, plot, xTicks, yEnds.ticks, map.X, map.Y, [], alpha);

    const truncation = g[L.TruncationPointIndex];
    const beyond = (flags & FourierFlagTruncationBeyondAxis) !== 0;
    const truncationShown = !beyond && Number.isFinite(truncation) && truncation >= 0 && truncation <= xMax;
    context.save();
    clipToPlot(context, plot);

    // The integrand at v = i xMax / (I - 1), a gap where not a number.
    const at = l[L.IntegrandOffsetIndex];
    const last = FourierIntegrandPointCount - 1;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = IntegrandPx;
    context.setLineDash(TheoryDash);
    const glowing = glow(context, plotMetrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.beginPath();
    let open = false;
    for (let i = 0; i <= last; i++) {
        const value = g[at + i];
        if (!Number.isFinite(value)) {
            open = false;
            continue;
        }
        const x = map.X(i * xMax / last);
        if (open) {
            context.lineTo(x, map.Y(value));
        } else {
            context.moveTo(x, map.Y(value));
            open = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }

    // The quadrature nodes v_j = j eta inside the axis.
    const eta = g[L.FrequencyStepIndex];
    const quadratureAt = l[L.QuadratureOffsetIndex];
    const dots = [];
    if (eta > 0) {
        for (let j = 0; j < l[L.QuadratureNodeCountIndex]; j++) {
            const v = j * eta;
            const value = g[quadratureAt + j];
            if (v <= xMax && Number.isFinite(value)) {
                dots.push([map.X(v), map.Y(value)]);
            }
        }
    }
    fillDots(context, plotMetrics, dots, QuadratureRadiusPx, tokens.empirical, alpha);

    if (truncationShown) {
        const x = map.X(truncation);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.warning;
        context.lineWidth = TruncationPx;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(x, plot.y);
        context.lineTo(x, plot.y + plot.h);
        context.stroke();
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.integrandAxisY);
    const ends = { x: endLabels(xTicks, 0, xMax, false, false), y: yEnds };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.integrandAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (truncationShown) {
        drawLineLabel(context, metrics, plot, map.X(truncation), data.labelTruncation, tokens.warning, alpha);
    } else if (beyond) {
        // The end label at the plot's top right: N eta lies beyond the axis.
        drawLineLabel(context, metrics, plot, plot.x + plot.w, fill(data.labelTruncationBeyond, fixed(truncation)),
            tokens.warning, alpha);
    }
}

export default {
    kinds: [KindFourier],
    sameShape: sameShapeFourier,
    between: betweenFourier,
    measure: measureFourier,
    draw: drawFourierFrame,
    yTitles: yTitlesFourier,
};
