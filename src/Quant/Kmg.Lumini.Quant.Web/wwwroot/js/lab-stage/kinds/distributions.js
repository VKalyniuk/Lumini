// The lab stage module of LAB01's continuous and discrete kinds (spec Q-006, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindContinuous, KindDiscrete, Lab01Layout, yTitleOf, crisp, linearMap, barRects, paintBars,
    strokeMarkers, strokeCurve, yAxisTitle, drawGrid, drawPlotAxes, glow, noGlow, ticks, endLabels,
    tokens,
} from "../core.js";

// LAB01's kinds' sameShape.
function sameShapeLab01(a, b, withRecent) {
    return a.l[Lab01Layout.BarCountIndex] === b.l[Lab01Layout.BarCountIndex]
        && a.l[Lab01Layout.OverlayCountIndex] === b.l[Lab01Layout.OverlayCountIndex]
        && (!withRecent || a.l[Lab01Layout.RecentCountIndex] === b.l[Lab01Layout.RecentCountIndex]);
}

// LAB01's kinds' mainYTitles: by its y axis.
function yTitlesLab01(frame, canvas) {
    const l = frame.l;
    return { plot: yAxisTitle(canvas, l[Lab01Layout.YAxisIndex]), secondPlot: null };
}

// LAB01's axes' label ticks and texts (spec Q-045, A1, A2, A4): endLabels() over the grid ticks,
// the y axis from its 0 to its top, a discrete x axis between its outermost support values (half a
// bar inside the axis ends), never a count axis (a Frequency bar is a share, A3). core.js
// yTickLabels sizes the y gutter from the same y texts (labelColumnPx), as Lab01StageSvg's.
function endsLab01(g, discrete, xTicks, yTicks) {
    return {
        x: discrete
            ? endLabels(xTicks, g[0] + 0.5, g[1] - 0.5, false, false)
            : endLabels(xTicks, g[0], g[1], false, false),
        y: endLabels(yTicks, g[2], g[3], false, false),
    };
}

// LAB01's chart: bars, the theory overlay, axes and the sample strip.
function drawLab01Frame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[0];
    const xMax = g[1];
    const yMin = g[2];
    const yMax = g[3];
    if (!(xMax > xMin) || !(yMax > yMin)) {
        return;
    }

    const map = linearMap(plot, xMin, xMax, yMin, yMax);
    const { X, Y } = map;
    const discrete = l[Layout.KindIndex] === KindDiscrete;
    const xTicks = ticks(xMin, xMax, 8, discrete ? 1 : 0);
    const yTicks = ticks(yMin, yMax, 5).filter((tick) => tick > 0);

    context.save();
    context.lineCap = "butt";

    // The sample's bars as rectangles: the grid fades under them, then they are drawn. A compact
    // card draws no grid, as its SVG (spec Q-056, rule 6).
    const bars = barRects(g, l[Lab01Layout.BarsOffsetIndex], l[Lab01Layout.BarCountIndex], map);
    if (!compact) {
        drawGrid(context, plot, xTicks, yTicks, X, Y, bars, alpha);
    }
    paintBars(context, metrics, bars, alpha);

    // The theory: a dashed curve, or outlined markers.
    const overlayAt = l[Lab01Layout.OverlayOffsetIndex];
    const overlayCount = l[Lab01Layout.OverlayCountIndex];
    if (discrete) {
        strokeMarkers(context, metrics, g, overlayAt, overlayCount, map, alpha);
    } else {
        strokeCurve(context, metrics, g, overlayAt, overlayCount, map, alpha);
    }

    // Axes, tick marks and labels, both ends labelled (spec Q-045, A1): an added end gets a tick
    // mark and its end label, never a grid line; the compact plot keeps its grid ticks, no text.
    // Axis titles, never thinned; the words come from the canvas's data attributes (Text/Lab01Text).
    if (compact) {
        drawPlotAxes(context, metrics, map, xTicks, yTicks, "", [], alpha);
    } else {
        const ends = endsLab01(g, discrete, xTicks, yTicks);
        const yTitle = yTitleOf(context, metrics, "plot", yAxisTitle(canvas, l[Lab01Layout.YAxisIndex]));
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, canvas.dataset.axisX ?? "", yTitle.lines, alpha, yTitle.left, ends);
        drawStrip(context, metrics, frame, alpha, X);
    }

    context.restore();
}

// The sample strip: the last observations on the x scale, newest highlighted - also longer and
// thicker, so not by colour alone.
function drawStrip(context, metrics, frame, alpha, X) {
    const { g, l } = frame;
    const { plot, scale, stripTop } = metrics;
    const left = plot.x;
    const right = plot.x + plot.w;
    const at = l[Lab01Layout.RecentOffsetIndex];
    const count = l[Lab01Layout.RecentCountIndex];

    context.globalAlpha = alpha;
    context.strokeStyle = tokens.border;
    context.lineWidth = 1;
    context.beginPath();
    context.moveTo(left, crisp(stripTop + 12 * scale));
    context.lineTo(right, crisp(stripTop + 12 * scale));
    context.stroke();

    context.strokeStyle = tokens.empirical;
    context.globalAlpha = alpha * 0.7;
    context.beginPath();
    for (let r = 0; r < count - 1; r++) {
        const x = crisp(Math.min(right, Math.max(left, X(g[at + r]))));
        context.moveTo(x, stripTop + 5 * scale);
        context.lineTo(x, stripTop + 19 * scale);
    }
    context.stroke();

    if (count > 0) {
        const x = Math.min(right, Math.max(left, X(g[at + count - 1])));
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = 3;
        const glowing = glow(context, metrics, tokens.highlight, tokens.glowMarkerBlur, tokens.glowMarkerAlpha);
        context.beginPath();
        context.moveTo(x, stripTop);
        context.lineTo(x, stripTop + 24 * scale);
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
    }
}

export default {
    kinds: [KindContinuous, KindDiscrete],
    sameShape: sameShapeLab01,
    yTitles: yTitlesLab01,
    draw: drawLab01Frame,
};
