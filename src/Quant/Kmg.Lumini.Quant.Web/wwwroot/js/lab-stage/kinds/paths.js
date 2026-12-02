// The lab stage module of the paths kind (LAB02, spec Q-011, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    TransitionMorph, Layout, KindPaths, PathsLayout, ViewBoxWidth, ViewBoxHeight, XLabelGapRem,
    PlotClipPx, tokens, yTitleOf, crisp, clampView, strokeTheoryLine, paintBand, drawPlotAxes,
    drawPlotText, decades, drawGrid, glow, noGlow, ticks, logTicks, endLabels,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The paths kind (LAB02, spec Q-011, Charts, DEC-50/51/54): the Running means plot - the band,
// the other sequences, the E[X] line, sequence 1 on top - and under it the Error plot on log-log
// axes - every path's |x̄ₖ − E[X]| with a gap at an error of exactly 0, the reference line σ/√k,
// or the message instead (layout [17]). The DEC-54 frame (layout [22]) draws the axes, the line
// and the band with a caption in each plot. The words are the canvas's data attributes
// (Text/Lab02Text): data-axis-x, data-axis-y (Running means), data-error-axis-x,
// data-error-axis-y (Error), data-error-all-zero, data-error-undefined, data-error-too-few (the
// messages) and data-caption (DEC-54), with the shared data-tag-* templates. After the axes, a
// one-point path is a dot and at n = 1 the band is a whisker (spec Q-027 rules 7 and 8).

// Lab02XAxis (layout [5]) and Lab02ErrorMessage (layout [17]).
const XAxisLog = 0;
const ErrorMessageAllZero = 1;
const ErrorMessageUndefined = 2;

// LAB02's one-point dots across, sequence 1 and the others, and the n = 1 whisker's caps, in px
// (spec Q-027 rules 7 and 8; Lab02StageSvg's DotHighlightPx, DotOthersPx and WhiskerCap).
const DotHighlightPx = 6;
const DotOthersPx = 4;
const WhiskerCapPx = 8;
// An off-scale dot's open chevron (spec Q-027 rule 7, DEC-205): same as LAB07's (DEC-166,
// TestsChevronArm and drawMonteCarloMarker) - its arm, its stroke and its gap from the mark, in px
// (Lab02StageSvg's px chevron in the plot's HTML overlay: DotChevronArmPx, DotChevronStrokePx and
// the tip offsets DotChevronHighlightTipPx and DotChevronOthersTipPx, radius plus gap).
const DotChevronArmPx = 3;
const DotChevronStrokePx = 1.5;
const DotChevronGapPx = 2;

// The paths kind's sameShape.
function sameShapePaths(a, b, withRecent) {
    const sameGrid = a.l[PathsLayout.ObservationsIndex] === b.l[PathsLayout.ObservationsIndex]
        && a.l[PathsLayout.XAxisIndex] === b.l[PathsLayout.XAxisIndex]
        && a.l[PathsLayout.GridCountIndex] === b.l[PathsLayout.GridCountIndex];
    return sameGrid && (!withRecent || a.l[PathsLayout.PathCountIndex] === b.l[PathsLayout.PathCountIndex]);
}

// The paths frame between from and to (the same grid, sameShape). Both move the header (the
// axis ranges, E[X], σ). Morph also moves every point by index - path j's point i, the band's
// half-width i - where both frames have it, so a model change glides the paths over the shared
// grid. Grow carries the target's points and the frame it came from: drawPathsFrame reveals the
// target's paths from the old progress to the new one, fades the new paths in and the removed
// ones (drawn from the old frame) out. The old frame is kept as plain arrays, never a tween
// frame, so a chain of tweens never holds more than one frame behind it.
function betweenPaths(from, to, e, kind) {
    const g = to.g.slice();
    const lerpAt = (a, b) => {
        const x = from.g[a];
        const y = to.g[b];
        g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    };
    for (let i = 0; i < PathsLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }

    if (kind !== TransitionMorph) {
        return { g, l: to.l, grow: { from: { g: from.g, l: from.l }, e } };
    }

    const fl = from.l;
    const tl = to.l;
    const m = Math.min(fl[PathsLayout.PathCountIndex], tl[PathsLayout.PathCountIndex]);
    const block = (offsetIndex, countIndex) => {
        const fp = fl[countIndex];
        const tp = tl[countIndex];
        const count = Math.min(fp, tp);
        for (let j = 0; j < m; j++) {
            for (let i = 0; i < count; i++) {
                lerpAt(fl[offsetIndex] + j * fp + i, tl[offsetIndex] + j * tp + i);
            }
        }
    };
    block(PathsLayout.YOffsetIndex, PathsLayout.PointsPerPathIndex);
    if (tl[PathsLayout.ErrorYOffsetIndex] !== tl[PathsLayout.YOffsetIndex]
        && fl[PathsLayout.ErrorYOffsetIndex] !== fl[PathsLayout.YOffsetIndex]) {
        // x = Linear: the Error chart's own running means.
        block(PathsLayout.ErrorYOffsetIndex, PathsLayout.ErrorPointsPerPathIndex);
    }
    if (fl[PathsLayout.HasBandIndex] === 1 && tl[PathsLayout.HasBandIndex] === 1) {
        for (let i = 0; i < tl[PathsLayout.GridCountIndex]; i++) {
            lerpAt(fl[PathsLayout.BandOffsetIndex] + i, tl[PathsLayout.BandOffsetIndex] + i);
        }
    }
    return { g, l: to.l };
}

// The paths kind's mainYTitles: Running means and Error.
function yTitlesPaths(frame, canvas) {
    const data = canvas.dataset;
    return { plot: data.axisY ?? "", secondPlot: data.errorAxisY ?? "" };
}

// The two charts' mappings from data units to canvas px, as Lab02ChartModel's ViewX/ViewY and
// ErrorViewX/ErrorViewY: in viewBox units, clamped, then scaled onto the plot. Null when a range
// is empty.
function pathsMaps(frame, metrics) {
    const { g, l } = frame;
    const { plot, secondPlot: errorPlot, scale } = metrics;
    const xMin = g[0];
    const xMax = g[1];
    const yMin = g[2];
    const yMax = g[3];
    if (!(xMax > xMin) || !(yMax > yMin)) {
        return null;
    }

    const log = l[PathsLayout.XAxisIndex] === XAxisLog;
    const logXMax = Math.log10(xMax);
    const running = {
        plot,
        X: (k) => plot.x + clampView(log
            ? Math.log10(k) / logXMax * ViewBoxWidth
            : (k - xMin) / (xMax - xMin) * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (y) => plot.y + clampView(ViewBoxHeight - (y - yMin) / (yMax - yMin) * ViewBoxHeight, ViewBoxHeight) * scale,
    };

    let error = null;
    const errorHeight = l[PathsLayout.ErrorPlotHeightIndex];
    const errorLogXMax = Math.log10(g[5]);
    const low = Math.log10(g[6]);
    const high = Math.log10(g[7]);
    if (errorPlot && errorHeight > 0 && errorLogXMax > 0 && high > low) {
        error = {
            plot: errorPlot,
            X: (k) => errorPlot.x + clampView(Math.log10(k) / errorLogXMax * ViewBoxWidth, ViewBoxWidth) * scale,
            Y: (value) => errorPlot.y + clampView(errorHeight - (Math.log10(value) - low) / (high - low) * errorHeight, errorHeight) * scale,
        };
    }
    return { running, error };
}

// One path of src as a canvas path: the running means, or with error the Error points
// |y - E[X]| over the Error grid, broken at an error of exactly 0 (and at a value that is not
// finite). Point i sits at grid[i], the last at the prefix.
function tracePath(context, src, j, map, error) {
    const { g, l } = src;
    const count = l[error ? PathsLayout.ErrorPointsPerPathIndex : PathsLayout.PointsPerPathIndex];
    const gridAt = l[error ? PathsLayout.ErrorGridOffsetIndex : PathsLayout.GridOffsetIndex];
    const yAt = l[error ? PathsLayout.ErrorYOffsetIndex : PathsLayout.YOffsetIndex] + j * count;
    const prefix = l[Layout.PrefixIndex];
    const mean = g[PathsLayout.MeanIndex];
    let open = false;
    for (let i = 0; i < count; i++) {
        const value = error ? Math.abs(g[yAt + i] - mean) : g[yAt + i];
        if (!Number.isFinite(value) || (error && value === 0)) {
            open = false;
            continue;
        }
        const x = map.X(i === count - 1 ? prefix : g[gridAt + i]);
        const y = map.Y(value);
        if (open) {
            context.lineTo(x, y);
        } else {
            context.moveTo(x, y);
            open = true;
        }
    }
}

// Path j of src: sequence 1 in the highlight role, 2px, with the line glow (dark only, the
// light theme's glow tokens are 0); the others in the empirical role at tokens.othersAlpha, 1px.
function strokePath(context, metrics, src, j, map, error, highlight, alpha) {
    if (!(alpha > 0) || j >= src.l[PathsLayout.PathCountIndex]) {
        return;
    }

    context.beginPath();
    tracePath(context, src, j, map, error);
    context.setLineDash([]);
    if (highlight) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = tokens.strokeLine;
        const glowing = glow(context, metrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
    } else {
        context.globalAlpha = alpha * tokens.othersAlpha;
        context.strokeStyle = tokens.empirical;
        context.lineWidth = 1;
        context.stroke();
    }
}

// Every path of frame on one chart, the highlight last; under a grow the target's paths are
// revealed up to the eased progress, the new ones fade in and the removed ones, from the old
// frame, fade out. between draws after the others, before the highlight (the E[X] or the
// reference line).
function drawPaths(context, metrics, frame, map, error, alpha, between) {
    const { l } = frame;
    const grow = frame.grow;
    const count = l[PathsLayout.PathCountIndex];
    const highlight = l[PathsLayout.HighlightIndexIndex];
    const { plot } = map;

    // The plot, inflated so a line on an edge keeps its width; the paths also stop at the reveal.
    let right = plot.x + plot.w + PlotClipPx;
    if (grow) {
        const fromK = grow.from.l[Layout.PrefixIndex];
        const toK = l[Layout.PrefixIndex];
        if (toK > fromK && fromK > 0) {
            const fromX = map.X(fromK);
            right = Math.min(right, fromX + (map.X(toK) - fromX) * grow.e + PlotClipPx);
        }
    }
    const clipTo = (x1) => {
        context.beginPath();
        context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, x1 - plot.x + PlotClipPx, plot.h + 2 * PlotClipPx);
        context.clip();
    };

    context.save();
    clipTo(plot.x + plot.w + PlotClipPx);
    context.save();
    clipTo(right);
    const fromCount = grow ? grow.from.l[PathsLayout.PathCountIndex] : count;
    for (let j = 0; j < count; j++) {
        if (j !== highlight) {
            strokePath(context, metrics, frame, j, map, error, false, alpha * (grow && j >= fromCount ? grow.e : 1));
        }
    }
    for (let j = count; j < fromCount; j++) {
        if (j !== highlight) {
            strokePath(context, metrics, grow.from, j, map, error, false, alpha * (1 - grow.e));
        }
    }
    context.restore();

    between?.();

    if (highlight < count) {
        context.save();
        clipTo(right);
        strokePath(context, metrics, frame, highlight, map, error, true, alpha);
        context.restore();
    }
    context.restore();
}

// The band E[X] ∓ 1.96·σ/√k over the grid: the theory role as a fill at --quant-band-fill-alpha,
// no glow, with 1px full-colour theory edges (DEC-51).
function drawBand(context, frame, map, alpha) {
    const { g, l } = frame;
    const count = l[PathsLayout.GridCountIndex];
    // At n = 1 the band is the whisker, drawn after the axes (drawWhisker, spec Q-027 rule 8).
    if (l[PathsLayout.HasBandIndex] !== 1 || count < 1 || l[PathsLayout.ObservationsIndex] === 1) {
        return;
    }

    const gridAt = l[PathsLayout.GridOffsetIndex];
    const bandAt = l[PathsLayout.BandOffsetIndex];
    const mean = g[PathsLayout.MeanIndex];
    const xs = new Array(count);
    const centres = new Array(count);
    const halves = new Array(count);
    for (let i = 0; i < count; i++) {
        xs[i] = g[gridAt + i];
        centres[i] = mean;
        halves[i] = g[bandAt + i];
    }
    paintBand(context, map, xs, centres, halves, alpha);
}

// The n = 1 band (spec Q-027 rule 8, DEC-199): an I-shaped whisker in the theory role at k = 1,
// E[X] ∓ the half-width at grid point 0, clamped to the y range, 1px, with WhiskerCapPx caps except
// on an end clamped to a support bound (the y range holds the band at k = 1 with headroom unless
// the support cuts it). After the axes, as Lab02StageSvg.
function drawWhisker(context, frame, map, alpha) {
    const { g, l } = frame;
    if (l[PathsLayout.HasBandIndex] !== 1 || l[PathsLayout.GridCountIndex] < 1 || l[PathsLayout.ObservationsIndex] !== 1) {
        return;
    }

    const mean = g[PathsLayout.MeanIndex];
    const half = g[l[PathsLayout.BandOffsetIndex]];
    const low = mean - half;
    const high = mean + half;
    // None at all when the half-width is not above 0 (σ = 0, DEC-205 after review CR-2).
    if (!(half > 0) || !Number.isFinite(low) || !Number.isFinite(high)) {
        return;
    }

    const yMin = g[2];
    const yMax = g[3];
    const x = crisp(map.X(1));
    const top = map.Y(Math.min(high, yMax));
    const bottom = map.Y(Math.max(low, yMin));
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(x, top);
    context.lineTo(x, bottom);
    if (high < yMax) {
        context.moveTo(x - WhiskerCapPx / 2, crisp(top));
        context.lineTo(x + WhiskerCapPx / 2, crisp(top));
    }
    if (low > yMin) {
        context.moveTo(x - WhiskerCapPx / 2, crisp(bottom));
        context.lineTo(x + WhiskerCapPx / 2, crisp(bottom));
    }
    context.stroke();
}

// One-point paths (spec Q-027 rule 7, DEC-199): where a chart's paths have one drawn point (P = 1,
// or P_e = 1 with error), each is a filled dot after the axes, over them - the others DotOthersPx
// across in the empirical role at tokens.othersAlpha, then sequence 1 DotHighlightPx across in the
// highlight role with the marker glow (dark only). A value off the y range is drawn whole with its
// centre on the nearest y edge and LAB07's open chevron (DEC-166) pointing out of the plot on the
// plot side of the dot, in its role colour and alpha, no glow; an error of exactly 0 stays a gap
// (DEC-205), as Lab02StageSvg.
function drawDots(context, metrics, frame, map, error, alpha) {
    const { g, l } = frame;
    if (!(alpha > 0) || l[error ? PathsLayout.ErrorPointsPerPathIndex : PathsLayout.PointsPerPathIndex] !== 1) {
        return;
    }

    const count = l[PathsLayout.PathCountIndex];
    const highlight = l[PathsLayout.HighlightIndexIndex];
    const yAt = l[error ? PathsLayout.ErrorYOffsetIndex : PathsLayout.YOffsetIndex];
    const mean = g[PathsLayout.MeanIndex];
    const lo = error ? g[6] : g[2];
    const hi = error ? g[7] : g[3];
    const x = map.X(l[Layout.PrefixIndex]);
    // The dot of path j, across px; its chevron's place when off the y range (side −1 at the top,
    // pointing up; +1 at the bottom, pointing down), else null.
    const dot = (j, across) => {
        const value = error ? Math.abs(g[yAt + j] - mean) : g[yAt + j];
        if (Number.isNaN(value) || (error && value === 0)) {
            return null;
        }
        const side = value > hi ? -1 : value < lo ? 1 : 0;
        const y = map.Y(Math.min(Math.max(value, lo), hi));
        context.beginPath();
        context.arc(x, y, across / 2, 0, 2 * Math.PI);
        context.fill();
        return side === 0 ? null : { y: y - side * (across / 2 + DotChevronGapPx), side };
    };
    const chevron = (mark, colour) => {
        if (mark === null) {
            return;
        }
        context.strokeStyle = colour;
        context.lineWidth = DotChevronStrokePx;
        context.setLineDash([]);
        context.beginPath();
        traceChevronVertical(context, x, mark.y, mark.side, DotChevronArmPx);
        context.stroke();
    };

    context.globalAlpha = alpha * tokens.othersAlpha;
    context.fillStyle = tokens.empirical;
    for (let j = 0; j < count; j++) {
        if (j !== highlight) {
            chevron(dot(j, DotOthersPx), tokens.empirical);
        }
    }
    if (highlight < count) {
        context.globalAlpha = alpha;
        context.fillStyle = tokens.highlight;
        const glowing = glow(context, metrics, tokens.highlight, tokens.glowMarkerBlur, tokens.glowMarkerAlpha);
        const mark = dot(highlight, DotHighlightPx);
        if (glowing) {
            noGlow(context);
        }
        chevron(mark, tokens.highlight);
    }
}

function drawPathsFrame(context, metrics, frame, alpha, canvas) {
    const maps = pathsMaps(frame, metrics);
    if (!maps) {
        return;
    }

    const { g, l } = frame;
    const data = canvas.dataset;
    const caption = l[PathsLayout.HasCaptionIndex] === 1 ? data.caption : null;
    const mean = g[PathsLayout.MeanIndex];
    const sigma = g[PathsLayout.SigmaIndex];
    const hasLine = l[PathsLayout.HasLineIndex] === 1 && Number.isFinite(mean);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";

    // Running means.
    const running = maps.running;
    const log = l[PathsLayout.XAxisIndex] === XAxisLog;
    // Grid lines at the grid ticks; tick marks and labels at the label ticks, which add each
    // unlabelled end (spec Q-027 rule 9, as Lab02StageSvg).
    const xTicks = log ? decades(g[0], g[1]) : ticks(g[0], g[1], 8, 1);
    const yTicks = ticks(g[2], g[3], 5);
    const runningEnds = {
        x: endLabels(xTicks, g[0], g[1], log, true),
        y: endLabels(yTicks, g[2], g[3], false, false),
    };
    drawGrid(context, running.plot, xTicks, yTicks, running.X, running.Y, [], alpha);
    drawBand(context, frame, running, alpha);
    drawPaths(context, metrics, frame, running, false, alpha, hasLine ? () => {
        const y = running.Y(mean);
        strokeTheoryLine(context, metrics, [running.plot.x, y, running.plot.x + running.plot.w, y], alpha);
    } : null);
    const runningTitle = yTitleOf(context, metrics, "plot", data.axisY);
    drawPlotAxes(context, metrics, running, runningEnds.x.ticks, runningEnds.y.ticks, data.axisX, runningTitle.lines, alpha,
        runningTitle.left, runningEnds);
    drawWhisker(context, frame, running, alpha);
    drawDots(context, metrics, frame, running, false, alpha);
    drawPlotText(context, metrics, running.plot, [caption], alpha);

    // Error, under it (not on a compact stage).
    const error = maps.error;
    if (error && !metrics.compact) {
        const errorXTicks = decades(g[4], g[5]);
        const errorYTicks = logTicks(g[6], g[7]);
        const errorEnds = {
            x: endLabels(errorXTicks, g[4], g[5], true, true),
            y: endLabels(errorYTicks, g[6], g[7], true, false),
        };
        drawGrid(context, error.plot, errorXTicks, errorYTicks, error.X, error.Y, [], alpha);
        // At n = 1 the Error chart draws no paths, dots or reference (spec Q-027 rule 8).
        const tooFew = hasLine && l[PathsLayout.ObservationsIndex] === 1;
        const reference = hasLine && Number.isFinite(sigma) && sigma > 0 && !tooFew;
        drawPaths(context, metrics, frame, error, true, alpha, reference ? () => {
            const kMin = g[4];
            const kMax = g[5];
            strokeTheoryLine(context, metrics, [
                error.X(kMin), error.Y(sigma / Math.sqrt(kMin)),
                error.X(kMax), error.Y(sigma / Math.sqrt(kMax)),
            ], alpha);
        } : null);
        const errorTitle = yTitleOf(context, metrics, "secondPlot", data.errorAxisY);
        drawPlotAxes(context, metrics, error, errorEnds.x.ticks, errorEnds.y.ticks, data.errorAxisX, errorTitle.lines, alpha,
            errorTitle.left, errorEnds);
        drawDots(context, metrics, frame, error, true, alpha);
        // The message over the whole Error chart area - the y title, the y labels, the plot and
        // the x-tick row, not the x title (spec Q-025, F13, DEC-191); with no message in the slot
        // at n = 1, the too-few message (DEC-203).
        const message = l[PathsLayout.ErrorMessageIndex];
        const area = {
            x: 0,
            y: error.plot.y,
            w: error.plot.x + error.plot.w,
            h: error.plot.h + XLabelGapRem * tokens.rootPx + metrics.tickRow,
        };
        drawPlotText(context, metrics, area, [
            message === ErrorMessageAllZero ? data.errorAllZero
                : message === ErrorMessageUndefined ? data.errorUndefined
                    : tooFew ? data.errorTooFew : null,
            caption,
        ], alpha);
    }

    context.restore();
}

// The same chevron turned upright (LAB02's off-scale dots, DEC-205): its tip at (x, y), pointing
// out of a plot (side −1 up, +1 down), arm px long.
function traceChevronVertical(context, x, y, side, arm) {
    context.moveTo(x - arm, y - side * arm);
    context.lineTo(x, y);
    context.lineTo(x + arm, y - side * arm);
}

export default {
    kinds: [KindPaths],
    sameShape: sameShapePaths,
    between: betweenPaths,
    yTitles: yTitlesPaths,
    draw: drawPathsFrame,
};
