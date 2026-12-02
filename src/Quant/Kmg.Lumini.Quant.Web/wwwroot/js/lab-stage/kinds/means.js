// The lab stage module of the means kind (LAB03, spec Q-014, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindMeans, Lab01Layout, MeansLayout, tokens, yTitleOf, crisp, linearMap, barRects, paintBars,
    strokeMarkers, strokeCurve, drawPlotAxes, drawPlotText, yAxisTitle, drawGrid, EndTolerance,
    ticks, endLabels,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The means kind (LAB03, spec Q-014, rules 6 and 7, DEC-70/72/73): the histogram of the
// replicate means - filled bars at explicit edges, the normal curve dashed in the theory role, x
// ticks from the packed values, y ticks as LAB01's - and under it the Source chart, theory only:
// the source's pdf as the dashed curve or its pmf as outlined markers, and mu as a solid 1 px
// theory-role line across the plot. Both plots share the left gutter (yTickLabels). A compact
// stage draws the histogram alone, with no text; the DEC-54 caption (layout [17]) sits in the
// histogram only. Every axis labels both ends (spec Q-045, A1, A2: endLabels() as
// Lab03ChartModel's *LabelTicks): the y axes 0 and their top, the x axes their ends, or on a
// discrete axis its outermost support values in view (A4) - under raw means the multiples of 1 / n
// (n layout [18]) inside the axis, on the Source chart the pmf's values half a slot inside.
// The words are the canvas's data attributes: data-axis-x (Z) or data-axis-x-raw
// (raw means) and data-axis-density on the histogram; data-source-axis-x and data-axis-density or
// data-axis-mass on the Source chart; data-caption; with the shared data-tag-* templates.

// The means kind's SourceKind (layout [12]) and Show (layout [16]).
const SourcePmf = 1;
const ShowRaw = 1;

// Half a bar's slot on the Source chart's whole support values (Lab03ChartModel.SlotHalfWidth).
const SlotHalfWidth = 0.5;

// The support values of a mean of n whole draws at or above and at or below value, as
// Lab03ChartModel.SupportAtOrAbove/SupportAtOrBelow (spec Q-045, A4); a signed zero becomes 0.
function supportAtOrAbove(value, n) {
    return Math.ceil(value * n - EndTolerance) / n + 0;
}

function supportAtOrBelow(value, n) {
    return Math.floor(value * n + EndTolerance) / n + 0;
}

// The means kind (spec Q-014): the same bars, overlay points and Source points, for a
// morph and a grow alike (it has no strip).
function sameShapeMeans(a, b) {
    return a.l[Lab01Layout.BarCountIndex] === b.l[Lab01Layout.BarCountIndex]
        && a.l[Lab01Layout.OverlayCountIndex] === b.l[Lab01Layout.OverlayCountIndex]
        && a.l[MeansLayout.SourcePointCountIndex] === b.l[MeansLayout.SourcePointCountIndex];
}

// The means kind's mainYTitles: the histogram and its Source chart's (density, or mass for a pmf).
function yTitlesMeans(frame, canvas) {
    const l = frame.l;
    return {
        plot: yAxisTitle(canvas, l[Lab01Layout.YAxisIndex]),
        secondPlot: yAxisTitle(canvas, l[MeansLayout.SourceKindIndex] === SourcePmf ? 2 : 0),
    };
}

function drawMeansFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[0];
    const xMax = g[1];
    const yMin = g[2];
    const yMax = g[3];
    if (!(xMax > xMin) || !(yMax > yMin)) {
        return;
    }

    const data = canvas.dataset;
    const map = linearMap(plot, xMin, xMax, yMin, yMax);
    const tolerance = (xMax - xMin) * EndTolerance;
    const xTicks = [];
    const tickAt = l[MeansLayout.TickOffsetIndex];
    for (let t = 0; t < l[MeansLayout.TickCountIndex]; t++) {
        const tick = g[tickAt + t];
        // Inside the axis: a morph draws the target's ticks on the moving range.
        if (Number.isFinite(tick) && tick >= xMin - tolerance && tick <= xMax + tolerance) {
            xTicks.push(tick);
        }
    }
    const yTicks = ticks(yMin, yMax, 5).filter((tick) => tick > 0);
    const pmf = l[MeansLayout.SourceKindIndex] === SourcePmf;
    const n = l[MeansLayout.ObservationsIndex];
    const lattice = pmf && l[MeansLayout.ShowIndex] === ShowRaw && n > 0;
    const ends = {
        x: endLabels(xTicks, lattice ? supportAtOrAbove(xMin, n) : xMin, lattice ? supportAtOrBelow(xMax, n) : xMax, false, false),
        y: endLabels(yTicks, yMin, yMax, false, false),
    };

    context.save();
    context.lineCap = "butt";

    // The histogram.
    const bars = barRects(g, l[Lab01Layout.BarsOffsetIndex], l[Lab01Layout.BarCountIndex], map);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, bars, alpha);
    paintBars(context, metrics, bars, alpha);
    strokeCurve(context, metrics, g, l[Lab01Layout.OverlayOffsetIndex], l[Lab01Layout.OverlayCountIndex], map, alpha);
    const xTitle = l[MeansLayout.ShowIndex] === ShowRaw ? data.axisXRaw : data.axisX;
    const yTitle = yTitleOf(context, metrics, "plot", yAxisTitle(canvas, l[Lab01Layout.YAxisIndex]));
    drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, xTitle, yTitle.lines, alpha, yTitle.left, ends);
    if (l[MeansLayout.HasCaptionIndex] === 1) {
        drawPlotText(context, metrics, plot, [data.caption], alpha);
    }

    // The Source chart, under it (not on a compact stage).
    const sourcePlot = metrics.secondPlot;
    const sXMin = g[4];
    const sXMax = g[5];
    const sYMin = g[6];
    const sYMax = g[7];
    if (!compact && sourcePlot && sourcePlot.h > 0 && sXMax > sXMin && sYMax > sYMin) {
        const source = linearMap(sourcePlot, sXMin, sXMax, sYMin, sYMax);
        const sXTicks = ticks(sXMin, sXMax, 8, pmf ? 1 : 0);
        const sYTicks = ticks(sYMin, sYMax, 5).filter((tick) => tick > 0);
        const inset = pmf ? SlotHalfWidth : 0;
        const sourceEnds = {
            x: endLabels(sXTicks, sXMin + inset, sXMax - inset, false, false),
            y: endLabels(sYTicks, sYMin, sYMax, false, false),
        };
        drawGrid(context, sourcePlot, sXTicks, sYTicks, source.X, source.Y, [], alpha);
        const sourceAt = l[MeansLayout.SourceOffsetIndex];
        const sourceCount = l[MeansLayout.SourcePointCountIndex];
        drawMeanMarker(context, source, g[sourceAt + Lab01Layout.PointStride * sourceCount], alpha);
        if (pmf) {
            strokeMarkers(context, metrics, g, sourceAt, sourceCount, source, alpha);
        } else {
            strokeCurve(context, metrics, g, sourceAt, sourceCount, source, alpha);
        }
        const sourceTitle = yTitleOf(context, metrics, "secondPlot", yAxisTitle(canvas, pmf ? 2 : 0));
        drawPlotAxes(context, metrics, source, sourceEnds.x.ticks, sourceEnds.y.ticks, data.sourceAxisX, sourceTitle.lines, alpha, sourceTitle.left, sourceEnds);
    }

    context.restore();
}

// mu on a plot map: a solid 1 px theory-role line across the plot's height; nothing when mu is
// not finite or outside the x range.
function drawMeanMarker(context, map, mu, alpha) {
    const { plot } = map;
    if (!Number.isFinite(mu)) {
        return;
    }
    const x = map.X(mu);
    if (!(x >= plot.x - 0.5 && x <= plot.x + plot.w + 0.5)) {
        return;
    }

    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(crisp(x), plot.y);
    context.lineTo(crisp(x), plot.y + plot.h);
    context.stroke();
}

export default {
    kinds: [KindMeans],
    sameShape: sameShapeMeans,
    yTitles: yTitlesMeans,
    draw: drawMeansFrame,
};
