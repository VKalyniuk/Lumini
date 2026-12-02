// The lab stage module of the option value kind (LAB10's Price tab, spec Q-035, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindOptionValue, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf, drawPlotAxes,
    clampedMap, drawHeading, drawMeasurePill, wrapCaption, drawCaptionInRow, drawGrid, glow, noGlow,
    crisp, ticks, endLabels, plain, labelColumnPx, CaptionGapRem, HeadingMarginRem, captionRowPx,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The option value kind (LAB10, spec Q-035, Stage module: layout v11, The Price chart). Top to
// bottom: the heading row - "Option value" and FIN-03's Q pill after it (drawMeasurePill; no
// entry: the measure is always Q) - and its mb-1, the caption row (wrapping, as tall as the caption
// the parameters show, at least CaptionRowRem: this tab has no progress, so a row resizes only on a
// parameter change, in that frame; spec Q-050, B1, B2, DEC-426) and its gap, the plot at the other kinds' 2:1 height with
// its x labels' row and title. On the plot: x over [XMin, XMax] = [0.25 K, 2 K], y over [YMin,
// YMax] (held during a drag); the payoff at expiry dashed text-muted, the value curve solid theory
// over it (both at C spots evenly spaced over the x range), a vertical 1px strike line in
// text-muted labelled "K" at its top, a short tick on the x axis at K e^(-rT) in theory labelled
// with data-label-discounted-strike just above it, and the highlight marker at (S0, value) labelled with the value in two
// decimals. A line, the marker and the labels are drawn only where they fall on the axes. NoData
// (flag bit 0) draws no curve and no marker. The caption row (flag bit 3) holds the Price chart's
// caption: Expired (flag bit 1) wins over NoDiffusion (flag bit 2). A compact stage draws the
// curve, the payoff and the marker only: no grid, axes, heading, pill or text.
//
// The kind draws only inside its own plot rectangles (metrics.plot) and clips everything to the
// stage box (metrics), so the cross-kind cross-fade of a tab switch, which paints both frames with
// the target kind's metrics, never draws outside the stage (spec Q-035, Tab switch); into the hedge
// kind's box of a stage opened Disabled (metrics.disabledBox, spec Q-050, B8) it draws nothing.
//
// The words are the canvas's data attributes (Text/Lab10Text): data-price-heading,
// data-price-axis-x, data-price-axis-y, data-label-strike, data-label-discounted-strike,
// data-price-caption-expired and data-price-caption-no-diffusion.
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header:
//   [2] CurvePointCount      C (241)
//   [3] Type                 0 call, 1 put
//   [9] CurveOffset          (= GeometryHeaderLength, 8)   [12] PayoffOffset (= CurveOffset + C)
//   [13] Flags               bit 0 NoData, bit 1 Expired, bit 2 NoDiffusion, bit 3 HasCaption
// geometry (Float64Array), in data units:
//   [0] XMin (0.25 K) [1] XMax (2 K) [2] YMin (0) [3] YMax (held during a drag)
//   [4] S0 [5] the value at S0 [6] K [7] K e^(-rT)               (GeometryHeaderLength = 8)
//   CurveOffset + j: the value at XMin + j (XMax - XMin) / (C - 1); PayoffOffset + j: the payoff at
//   the same spot (j = 0..C-1).

// The option value kind's own entries (LAB10, Price).
const OptionValueLayout = Object.freeze({
    CurvePointCountIndex: 2,
    TypeIndex: 3,
    CurveOffsetIndex: 9,
    PayoffOffsetIndex: 12,
    FlagsIndex: 13,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    SpotIndex: 4,
    ValueIndex: 5,
    StrikeIndex: 6,
    DiscountedStrikeIndex: 7,
    GeometryHeaderLength: 8,
});

// The option value kind's Flags (layout [13]).
const OptionValueFlagNoData = 1;
const OptionValueFlagExpired = 2;
const OptionValueFlagNoDiffusion = 4;
const OptionValueFlagHasCaption = 8;

// FIN-03's letter on the pill (LabMeasureBadge.Letter): the Price tab is always under Q.
const OptionValueMeasureLetter = "Q";

// The marker's diameter and its surface outline in px; the strike line's width in px; the
// parity tick's length in px; the value label's decimals.
const OptionValueMarkerPx = 8;
const OptionValueMarkerOutlinePx = 1.5;
const OptionValueStrikePx = 1;
const OptionValueParityTickPx = 8;
const OptionValueValueDecimals = 2;

// The option value kind (spec Q-035, Stage module): a morph needs the same curve point count C
// (241 in every frame); there is no grow on the Price tab.
function sameShapeOptionValue(a, b) {
    return a.l[OptionValueLayout.CurvePointCountIndex] === b.l[OptionValueLayout.CurvePointCountIndex];
}

// The option value frame between from and to (spec Q-035, Stage module): at each frame's own
// offsets it moves the geometry header - so a K morph moves the axes, the strike line and the
// parity tick, and a held y axis morphs on release -, the curve and the payoff (a T drag sinks the
// curve onto the payoff); a value that is not finite in either frame takes the target's. The
// flags and counts are the target's.
function betweenOptionValue(from, to, e) {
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
    for (let i = 0; i < OptionValueLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const count = Math.min(fl[OptionValueLayout.CurvePointCountIndex], tl[OptionValueLayout.CurvePointCountIndex]);
    block(OptionValueLayout.CurveOffsetIndex, count);
    block(OptionValueLayout.PayoffOffsetIndex, count);
    return { g, l: tl };
}

// The y axis's label ticks (DS-20): endLabels() over [YMin, YMax].
function optionValueYEnds(g) {
    const yMin = g[OptionValueLayout.YMinIndex];
    const yMax = g[OptionValueLayout.YMaxIndex];
    return endLabels(ticks(yMin, yMax, 5), yMin, yMax, false, false);
}

// The option value kind's box (spec Q-035, Stage module). Top to bottom: the heading row (one
// title line) and its mb-1 (HeadingMarginRem), the caption row (captionRowPx of the lines the
// caption shown wraps to at the chart's width, the SVG's min-h-5; spec Q-050, B1, B2) and its gap
// (CaptionGapRem), the plot at ViewBoxHeight x scale with its x labels' row and title.
function measureOptionValue(stage, width, chart, fonts) {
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

    context.font = `${captionSize}px ${tokens.fontSans}`;
    const caption = optionValueCaption(l[OptionValueLayout.FlagsIndex], data);
    const captionRow = captionRowPx(caption ? Math.max(1, wrapCaption(context, caption, chart).length) : 1, captionLine);
    const captionTop = PadTop + titleLine + HeadingMarginRem * rem;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const widest = labelColumnPx(optionValueYEnds(g).texts);
    const { lines: [lines], scale, plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: captionTop + captionRow + CaptionGapRem * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale, left: 0 };
        return { scale, plot, titles: [titleSpans(data.priceAxisY, plot.h, tickSpan)] };
    });

    return {
        compact: false,
        width,
        chart,
        height: plot.y + plot.h + under,
        plot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        yTitles: { plot: yTitleColumn(context, fonts, data.priceAxisY, plot.h + tickSpan, lines, 0) },
    };
}

function drawOptionValueFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[OptionValueLayout.XMinIndex];
    const xMax = g[OptionValueLayout.XMaxIndex];
    const yMin = g[OptionValueLayout.YMinIndex];
    const yMax = g[OptionValueLayout.YMaxIndex];
    if (!plot || metrics.disabledBox || !(xMax > xMin) || !(yMax > yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[OptionValueLayout.FlagsIndex];
    const noData = (flags & OptionValueFlagNoData) !== 0;
    const map = clampedMap(plot, xMin, xMax, yMin, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(yMin, yMax, 5);
    const strike = g[OptionValueLayout.StrikeIndex];
    const strikeShown = within(strike, xMin, xMax);
    const spot = g[OptionValueLayout.SpotIndex];
    const value = g[OptionValueLayout.ValueIndex];
    const markerShown = !noData && within(spot, xMin, xMax) && within(value, yMin, yMax);

    // The stage box: nothing of this frame is drawn outside it (the cross-kind cross-fade).
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    // The strike line, the payoff, the curve and the marker, clipped to the plot (inflated by
    // PlotClipPx).
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (!compact && strikeShown) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = OptionValueStrikePx;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(crisp(map.X(strike)), plot.y);
        context.lineTo(crisp(map.X(strike)), plot.y + plot.h);
        context.stroke();
    }
    const count = l[OptionValueLayout.CurvePointCountIndex];
    const xAt = (j) => xMin + (xMax - xMin) * j / (count - 1);
    strokeOptionValueCurve(context, metrics, g, l[OptionValueLayout.PayoffOffsetIndex], count, xAt, map,
        tokens.textMuted, [8, 5], false, alpha);
    if (!noData) {
        strokeOptionValueCurve(context, metrics, g, l[OptionValueLayout.CurveOffsetIndex], count, xAt, map,
            tokens.theory, [], true, alpha);
    }
    if (markerShown) {
        context.globalAlpha = alpha;
        context.beginPath();
        context.arc(map.X(spot), map.Y(value), OptionValueMarkerPx / 2, 0, Math.PI * 2);
        context.fillStyle = tokens.highlight;
        context.fill();
        context.strokeStyle = tokens.surface;
        context.lineWidth = OptionValueMarkerOutlinePx;
        context.stroke();
    }
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.priceAxisY);
        const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, yMin, yMax, false, false) };
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, data.priceAxisX, yTitle.lines, alpha, yTitle.left, ends);
        drawOptionValueHeading(context, metrics, data.priceHeading, alpha);
        drawOptionValueCaption(context, metrics, optionValueCaption(flags, data), alpha);
        drawParityTick(context, metrics, map, g[OptionValueLayout.DiscountedStrikeIndex], xMin, xMax, data.labelDiscountedStrike, alpha);
        if (strikeShown) {
            drawPlotLabel(context, metrics, map.X(strike) + ColumnGapRem * tokens.rootPx / 2, plot.y + metrics.captionLine / 2,
                "start", data.labelStrike, tokens.textMuted, alpha);
        }
        if (markerShown) {
            drawPlotLabel(context, metrics, map.X(spot) - OptionValueMarkerPx, map.Y(value) - OptionValueMarkerPx - metrics.captionLine / 2,
                "end", plain(Number(value.toFixed(OptionValueValueDecimals))), tokens.text, alpha);
        }
    }

    context.restore();
}

// Whether v lies in [min, max].
function within(v, min, max) {
    return Number.isFinite(v) && v >= min && v <= max;
}

// The caption row's top in the measured metrics: under the heading row and its mb-1.
function captionTopOf(metrics) {
    return PadTop + metrics.titleLine + HeadingMarginRem * tokens.rootPx;
}

// The caption row's height in the measured metrics: from under the heading's mb-1 to the gap above
// the plot (spec Q-050, B2), in this kind's metrics and in the Monte Carlo and hedge kinds' alike
// (a tab switch's cross-fade).
function captionRowOf(metrics) {
    return metrics.plot.y - CaptionGapRem * tokens.rootPx - captionTopOf(metrics);
}

// The caption in its row (drawCaptionInRow), wrapped at the chart's width and clipped to the
// metrics' row: during a cross-fade each frame draws its own caption in the target's row (spec
// Q-050, B1).
function drawOptionValueCaption(context, metrics, text, alpha) {
    if (!text) {
        return;
    }
    const top = captionTopOf(metrics);
    const row = captionRowOf(metrics);
    context.save();
    context.beginPath();
    context.rect(0, top, metrics.width, Math.max(0, row));
    context.clip();
    drawCaptionInRow(context, metrics, 0, top, metrics.chart ?? metrics.width, text, alpha);
    context.restore();
}

// The Price chart's caption (flag bit 3): Expired wins over NoDiffusion; null for none.
function optionValueCaption(flags, data) {
    if ((flags & OptionValueFlagHasCaption) === 0) {
        return null;
    }
    if ((flags & OptionValueFlagExpired) !== 0) {
        return data.priceCaptionExpired;
    }
    return (flags & OptionValueFlagNoDiffusion) !== 0 ? data.priceCaptionNoDiffusion : null;
}

// The values packed at g[at + j] (j = 0..count-1) at the spots xAt(j) on map, as one path; a value
// that is not finite starts a new run. Dashed or solid, 2px, the line glow when glowing.
function strokeOptionValueCurve(context, metrics, g, at, count, xAt, map, color, dash, glowing, alpha) {
    if (count < 2) {
        return;
    }
    context.globalAlpha = alpha;
    context.strokeStyle = color;
    context.lineWidth = tokens.strokeLine;
    const glowed = glowing && glow(context, metrics, color, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash(dash);
    context.beginPath();
    let started = false;
    for (let j = 0; j < count; j++) {
        const y = g[at + j];
        if (!Number.isFinite(y)) {
            started = false;
            continue;
        }
        if (started) {
            context.lineTo(map.X(xAt(j)), map.Y(y));
        } else {
            context.moveTo(map.X(xAt(j)), map.Y(y));
            started = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowed) {
        noGlow(context);
    }
}

// The heading in its row at the top of the stage, and FIN-03's Q pill one column gap after it,
// centred on the row.
function drawOptionValueHeading(context, metrics, text, alpha) {
    if (!text) {
        return;
    }
    const top = PadTop;
    drawHeading(context, metrics, { left: 0, y: top + metrics.titleLine }, text, alpha);
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, top + (metrics.titleLine - metrics.captionLine) / 2, OptionValueMeasureLetter, tokens.measureQ, tokens);
}

// The parity reference K e^(-rT): a short tick up from the x axis in theory and its label just
// above it on a surface backing, only where it falls on the axis.
function drawParityTick(context, metrics, map, x, xMin, xMax, text, alpha) {
    if (!within(x, xMin, xMax)) {
        return;
    }
    const { plot } = map;
    const bottom = plot.y + plot.h;
    const px = crisp(map.X(x));
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeAxis;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(px, bottom);
    context.lineTo(px, bottom - OptionValueParityTickPx);
    context.stroke();
    drawPlotLabel(context, metrics, px, bottom - OptionValueParityTickPx - metrics.captionLine / 2 - 2, "center", text, tokens.theory, alpha);
}

// A label at the chart caption size centred vertically on y, aligned at x, in colour on a surface
// backing at 0.85 of alpha (drawEndLabels' backing).
function drawPlotLabel(context, metrics, x, y, align, text, color, alpha) {
    if (!text) {
        return;
    }
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    const left = align === "start" ? x : align === "end" ? x - width : x - width / 2;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(left - 2, y - metrics.captionLine / 2, width + 4, metrics.captionLine);
    context.globalAlpha = alpha;
    context.fillStyle = color;
    context.textAlign = align;
    context.textBaseline = "middle";
    context.fillText(text, x, y);
    context.textBaseline = "alphabetic";
}

export default {
    kinds: [KindOptionValue],
    sameShape: sameShapeOptionValue,
    between: betweenOptionValue,
    measure: measureOptionValue,
    draw: drawOptionValueFrame,
};
