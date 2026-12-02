// The lab stage module of the Heston paths kind (LAB15's Paths tab, spec Q-070).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    KindHestonPaths, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading, ColumnGapRem,
    XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns, yTitleColumn, yTitleOf,
    drawPlotAxes, clampedMap, linearMap, drawHeading, drawMeasurePill, paintBars, walksBarRects,
    drawWalksCounters, strokeLevel, drawEndLabels, drawGrid, glow, noGlow, crisp, ticks, endLabels,
    labelColumnPx, HeadingMarginRem, drawPlotText,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The Heston paths kind (LAB15, spec Q-070, Stage module: the Heston paths kind, The charts). Top
// to bottom, all three at the same width and sharing one gutter (the widest y label of any) and
// one y-title column: the spot chart at the other kinds' 2:1 height (ViewBoxHeight x scale) with
// its x labels' row and title; then, when layout [16] > 0, ChartGapRem, the variance chart's
// heading row (heading and FIN-03's Q pill) and its mb-1, the variance plot at full width (layout
// [16] x scale, at least SmallPlotMinRem) with its x labels' row and title; then ChartGapRem, the
// terminal chart's heading row (heading and the Q pill) and its mb-1, and the terminal plot at the
// same height with its row and title. The spot chart has no heading of its own: the page's
// shared-model line above the stage carries it. Compact mode is not used (the card is the smile
// kind's); a compact stage draws the spot paths only.
//
// The spot chart: x "Time t (years)" over [0, T]; y over [SpotMin, SpotMax] (parameters only, no
// headroom). The D drawn paths (every path whole, its points at the grid's steps, time = step T /
// StepCount) - those whose variance never reached 0 in one stroke in the empirical role at
// tokens.othersAlpha, 1px, then those that did in the highlight role, HighlightPx -, clipped at
// the plot's edge (inflated by PlotClipPx); a point that is not finite is a gap.
//
// The variance chart: x as the spot chart's; y over [0, VarianceMax]; the same D paths of v+
// drawn alike; a dashed theory horizontal at theta, labelled data-label-theta at its right end.
//
// The terminal chart: x ln S_T over [LogMin, LogMax]; y a density over [0, DensityMax], labels
// only (no title). The 40 bins, bin b over [LogMin + b w, LogMin + (b + 1) w] with w = (LogMax -
// LogMin) / 40, drawn at share / w, filled empirical and outlined; the normal density at the
// reference volatility dashed theory at the 161 packed points; LAB08's counters "below" and
// "above" (layout [17], [18]) at the bottom corners, each when above 0, on a surface backing only
// on a plot at least CounterBackingLines caption lines tall. The check strike: a 1px text-muted
// vertical at ln K labelled data-label-strike at its top; with flag bit 2 (bit 3) it is pinned at
// the plot's left (right) edge, labelled data-label-strike-below (data-label-strike-above), whose
// chevron points out of the plot - never hidden (DEC-584).
//
// NoData (flag bit 0) draws no path, bar or counter; the axes, the theta line, the density and
// the strike stay. The DEC-54 model (flag bit 4, only with NoData: nothing computed above the
// level, not a live run with no path ready yet) also centres data-caption over the spot plot
// (core's drawPlotText), never in a compact stage. Provisional (flag bit 1, a preview of the first N paths) draws the paths and
// the bars at alpha x ProvisionalAlpha; the stage tag (core's drawTag) names N.
//
// The kind draws only inside its own plot rectangles and clips everything to the stage box, so the
// cross-kind cross-fade of a tab switch, which paints both frames with the target kind's metrics,
// never draws outside the stage; the variance and terminal charts need this kind's metrics
// (metrics.hestonPaths), the spot chart any metrics' plot.
//
// The words are the canvas's data attributes (Text/Lab15Text): data-paths-axis-x (the spot and
// variance charts' x title), data-paths-axis-y, data-variance-heading, data-variance-axis-y,
// data-label-theta, data-terminal-heading, data-terminal-axis-x, data-label-strike,
// data-label-strike-below, data-label-strike-above, data-counter-below and data-counter-above ({0}
// filled by plainProse()), data-caption (the DEC-54 caption), with the shared data-tag-* templates (data-tag-preview-wide and
// -narrow: {0} N, {1} the paths; data-tag-updating).
//
// layout (Int32Array), mirroring the table in Labs/StageLayout.cs; its own entries avoid the
// shared header ([6] Progress the paths at the playback position, [11] Prefix the paths drawn
// from, [10] the tag); [19]..[22] are 0:
//   [2] DrawnPathCount   D (<= 50; 0 under NoData)   [3] GridCount G (GridFor(StepCount), <= 800)
//   [4] BinCount         40                          [5] ZeroPathCount the drawn paths flagged
//   [7] SpotOffset       (= GridOffset + G; D x G, path-major)
//   [8] VarianceOffset   (= SpotOffset + D x G; D x G, path-major)
//   [9] ZeroFlagsOffset  (= VarianceOffset + D x G; D values, 1 or 0)
//   [12] BinsOffset      (= ZeroFlagsOffset + D; 40 shares of the Prefix paths)
//   [13] DensityOffset   (= BinsOffset + 40; 161 points)
//   [14] GridOffset      (= GeometryHeaderLength, 9; G integer steps)
//   [15] StepCount       the total step count
//   [16] SmallPlotHeight both small plots' height in viewBox units (0 in compact mode)
//   [17] BelowCount      [18] AboveCount   the paths beyond the terminal axis
//   [23] Flags           bit 0 NoData, bit 1 Provisional, bit 2 KStarBelow, bit 3 KStarAbove,
//                        bit 4 HasCaption (the DEC-54 model, only with NoData)
// geometry (Float64Array), in data units:
//   [0] SpotMin [1] SpotMax [2] VarianceMax [3] T [4] LogMin [5] LogMax [6] DensityMax [7] theta
//   [8] ln K                                                    (GeometryHeaderLength = 9)
//   GridOffset + i: grid point i's step; SpotOffset + G j + i, VarianceOffset + G j + i: drawn path
//   j's S and v+ at grid point i (NaN a gap); ZeroFlagsOffset + j: 1 when path j's variance reached
//   0; BinsOffset + b: bin b's share; DensityOffset + c: the density at LogMin + (LogMax - LogMin)
//   c / 160 (NaN a gap).

// The Heston paths kind's own entries (LAB15, Paths).
const HestonPathsLayout = Object.freeze({
    DrawnPathCountIndex: 2,
    GridCountIndex: 3,
    BinCountIndex: 4,
    ZeroPathCountIndex: 5,
    SpotOffsetIndex: 7,
    VarianceOffsetIndex: 8,
    ZeroFlagsOffsetIndex: 9,
    BinsOffsetIndex: 12,
    DensityOffsetIndex: 13,
    GridOffsetIndex: 14,
    StepCountIndex: 15,
    SmallPlotHeightIndex: 16,
    BelowCountIndex: 17,
    AboveCountIndex: 18,
    FlagsIndex: 23,
    SpotMinIndex: 0,
    SpotMaxIndex: 1,
    VarianceMaxIndex: 2,
    MaturityIndex: 3,
    LogMinIndex: 4,
    LogMaxIndex: 5,
    DensityMaxIndex: 6,
    ThetaIndex: 7,
    LogStrikeIndex: 8,
    GeometryHeaderLength: 9,
    DensityPointCount: 161,
});

// The Heston paths kind's Flags (layout [23]).
const HestonPathsFlagNoData = 1;
const HestonPathsFlagProvisional = 2;
const HestonPathsFlagKStarBelow = 4;
const HestonPathsFlagKStarAbove = 8;
const HestonPathsFlagHasCaption = 16;

// FIN-03's letter on the small charts' pills: both are under Q.
const MeasureLetter = "Q";

// The preview's paths and bars alpha (as fourier.js ProvisionalAlpha).
const ProvisionalAlpha = 0.45;

// The flagged paths' width; the strike line's width; the theta line's dash; in px.
const HighlightPx = 1.5;
const StrikePx = 1;
const ThetaDash = [8, 5];

// The x and y ticks' target counts.
const XTicks = 8;
const YTicks = 5;

// The small plots' least height in rem (as LAB12's and LAB15's smile).
const SmallPlotMinRem = 8;

// The counters' surface backing is drawn only on a plot at least this many caption lines tall
// (LAB08's UI-4).
const CounterBackingLines = 4;

// The Heston paths kind (spec Q-070, Tweens): a morph and a grow need the same grid (StepCount and
// G), the same drawn paths D and the same bins.
function sameShapeHestonPaths(a, b) {
    const L = HestonPathsLayout;
    return a.l[L.StepCountIndex] === b.l[L.StepCountIndex]
        && a.l[L.GridCountIndex] === b.l[L.GridCountIndex]
        && a.l[L.DrawnPathCountIndex] === b.l[L.DrawnPathCountIndex]
        && a.l[L.BinCountIndex] === b.l[L.BinCountIndex];
}

// The Heston paths frame between from and to (spec Q-070, Tweens), for a morph and a grow alike: at
// each frame's own offsets it lerps the geometry header, the spot and variance paths, the bins and
// the density; a value that is not finite in either frame takes the target's (no lerp through a
// gap). The zero flags keep the source's until the tween ends (rule 2: the highlight takes its new
// value at the end of a morph); the grid, the counters and the flags are the target's.
function betweenHestonPaths(from, to, e) {
    const L = HestonPathsLayout;
    const g = to.g.slice();
    const fl = from.l;
    const tl = to.l;
    const block = (offsetIndex, length) => {
        const a = fl[offsetIndex];
        const b = tl[offsetIndex];
        for (let i = 0; i < length; i++) {
            const x = from.g[a + i];
            const y = to.g[b + i];
            g[b + i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
        }
    };
    for (let i = 0; i < L.GeometryHeaderLength; i++) {
        const x = from.g[i];
        const y = to.g[i];
        g[i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    }
    const points = tl[L.DrawnPathCountIndex] * tl[L.GridCountIndex];
    block(L.SpotOffsetIndex, points);
    block(L.VarianceOffsetIndex, points);
    block(L.BinsOffsetIndex, tl[L.BinCountIndex]);
    block(L.DensityOffsetIndex, L.DensityPointCount);
    if (e < 1) {
        const a = fl[L.ZeroFlagsOffsetIndex];
        const b = tl[L.ZeroFlagsOffsetIndex];
        for (let j = 0; j < tl[L.DrawnPathCountIndex]; j++) {
            g[b + j] = from.g[a + j];
        }
    }
    return { g, l: tl };
}

// The y titles of the three charts, as drawn (the measure's y-title column); the terminal chart
// has none.
function yTitlesHestonPaths(frame, canvas) {
    const data = canvas.dataset;
    return {
        plot: data.pathsAxisY ?? null,
        secondPlot: data.varianceAxisY ?? null,
        thirdPlot: null,
    };
}

const NoEnds = Object.freeze({ ticks: [], texts: [], low: false, high: false });

// The axes of a frame, each with its grid ticks and its label ticks (DS-20: endLabels() over the
// grid ticks): time, spot, variance, ln S_T and the density (above 0).
function hestonAxes(g) {
    const L = HestonPathsLayout;
    const tMax = g[L.MaturityIndex];
    const spotMin = g[L.SpotMinIndex];
    const spotMax = g[L.SpotMaxIndex];
    const varianceMax = g[L.VarianceMaxIndex];
    const logMin = g[L.LogMinIndex];
    const logMax = g[L.LogMaxIndex];
    const densityMax = g[L.DensityMaxIndex];
    const tGrid = tMax > 0 ? ticks(0, tMax, XTicks) : [];
    const spotGrid = spotMax > spotMin ? ticks(spotMin, spotMax, YTicks) : [];
    const varianceGrid = varianceMax > 0 ? ticks(0, varianceMax, YTicks) : [];
    const logGrid = logMax > logMin ? ticks(logMin, logMax, XTicks) : [];
    const densityGrid = densityMax > 0 ? ticks(0, densityMax, YTicks).filter((tick) => tick > 0) : [];
    return {
        tMax, spotMin, spotMax, varianceMax, logMin, logMax, densityMax,
        tGrid, spotGrid, varianceGrid, logGrid, densityGrid,
        t: tMax > 0 ? endLabels(tGrid, 0, tMax, false, false) : NoEnds,
        spot: spotMax > spotMin ? endLabels(spotGrid, spotMin, spotMax, false, false) : NoEnds,
        variance: varianceMax > 0 ? endLabels(varianceGrid, 0, varianceMax, false, false) : NoEnds,
        log: logMax > logMin ? endLabels(logGrid, logMin, logMax, false, false) : NoEnds,
        density: densityMax > 0 ? endLabels(densityGrid, 0, densityMax, false, false) : NoEnds,
    };
}

// The Heston paths kind's box (spec Q-070, Stage module). Top to bottom: the spot plot
// (ViewBoxHeight x scale) under PadTop with its x labels' row and title; when layout [16] > 0, for
// the variance and then the terminal plot: ChartGapRem, PadTop, the heading row and its mb-1, and
// the plot (layout [16] x scale, at least SmallPlotMinRem) with its row and title. The three plots
// share one gutter, the widest y label of any, and one y-title column.
function measureHestonPaths(stage, width, chart, fonts) {
    const L = HestonPathsLayout;
    const { g, l } = stage.target;
    const context = stage.context;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const chartGap = ChartGapRem * rem;
    const headingRow = PadTop + titleLine + HeadingMarginRem * rem;
    const titles = yTitlesHestonPaths(stage.target, stage.canvas);
    const units = Math.max(0, l[L.SmallPlotHeightIndex]);
    const axes = hestonAxes(g);

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const labels = units > 0
        ? axes.spot.texts.concat(axes.variance.texts, axes.density.texts)
        : axes.spot.texts;
    const widest = labelColumnPx(labels);
    const { lines: [lines], scale, plot, secondPlot, thirdPlot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale, left: 0 };
        let secondPlot = null;
        let thirdPlot = null;
        if (units > 0) {
            const h = Math.max(units * scale, SmallPlotMinRem * rem);
            secondPlot = { x: gutter, y: plot.y + plot.h + under + chartGap + headingRow, w: plot.w, h, left: 0 };
            thirdPlot = { x: gutter, y: secondPlot.y + secondPlot.h + under + chartGap + headingRow, w: plot.w, h, left: 0 };
        }
        return {
            scale,
            plot,
            secondPlot,
            thirdPlot,
            titles: [titleSpans(titles.plot, plot.h, tickSpan)
                .concat(secondPlot ? titleSpans(titles.secondPlot, secondPlot.h, tickSpan) : [])],
        };
    });

    const last = thirdPlot ?? plot;
    return {
        compact: false,
        hestonPaths: true,
        width,
        height: last.y + last.h + under,
        plot,
        secondPlot,
        thirdPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        yTitles: {
            plot: yTitleColumn(context, fonts, titles.plot, plot.h + tickSpan, lines, 0),
            secondPlot: secondPlot ? yTitleColumn(context, fonts, titles.secondPlot, secondPlot.h + tickSpan, lines, 0) : null,
        },
    };
}

function drawHestonPathsFrame(context, metrics, frame, alpha, canvas) {
    if (!metrics.plot) {
        return;
    }

    const data = canvas.dataset;
    const axes = hestonAxes(frame.g);

    // The stage box: nothing of this frame is drawn outside it (the cross-kind cross-fade).
    context.save();
    context.beginPath();
    context.rect(0, 0, metrics.width, metrics.height);
    context.clip();
    context.lineCap = "butt";
    context.lineJoin = "round";

    drawSpot(context, metrics, frame, axes, data, alpha);
    if (!metrics.compact && metrics.hestonPaths) {
        drawVariance(context, metrics, frame, axes, data, alpha);
        drawTerminal(context, metrics, frame, axes, data, alpha);
    }

    context.restore();
}

// Clips to a plot inflated by PlotClipPx: data beyond the axes is cut at the plot's edge.
function clipToPlot(context, plot) {
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
}

// The alpha of the paths and the bars: reduced under a preview.
function dataAlpha(flags, alpha) {
    return (flags & HestonPathsFlagProvisional) !== 0 ? alpha * ProvisionalAlpha : alpha;
}

// The drawn paths of the series at offsetIndex (the spot or the variance) on map, unclamped and
// cut by the caller's clip: the paths whose variance never reached 0 in one stroke, 1px in the
// empirical role at tokens.othersAlpha, then the flagged ones in the highlight role, HighlightPx,
// with the line glow (dark only). Point i sits at time grid[i] T / StepCount; a point that is not
// finite starts a new run.
function strokePaths(context, metrics, frame, map, offsetIndex, alpha) {
    const L = HestonPathsLayout;
    const { g, l } = frame;
    const drawn = l[L.DrawnPathCountIndex];
    const count = l[L.GridCountIndex];
    const steps = l[L.StepCountIndex];
    const tMax = g[L.MaturityIndex];
    if (drawn < 1 || count < 2 || !(steps > 0) || !(tMax > 0) || !(alpha > 0)) {
        return;
    }

    const gridAt = l[L.GridOffsetIndex];
    const xs = new Array(count);
    for (let i = 0; i < count; i++) {
        xs[i] = map.X(g[gridAt + i] * tMax / steps);
    }
    const at = l[offsetIndex];
    const flagsAt = l[L.ZeroFlagsOffsetIndex];
    const trace = (j) => {
        const row = at + j * count;
        let open = false;
        for (let i = 0; i < count; i++) {
            const value = g[row + i];
            if (!Number.isFinite(value) || !Number.isFinite(xs[i])) {
                open = false;
                continue;
            }
            const y = map.Y(value);
            if (open) {
                context.lineTo(xs[i], y);
            } else {
                context.moveTo(xs[i], y);
                open = true;
            }
        }
    };

    context.setLineDash([]);
    context.beginPath();
    let flagged = 0;
    for (let j = 0; j < drawn; j++) {
        if (g[flagsAt + j] > 0) {
            flagged++;
        } else {
            trace(j);
        }
    }
    context.globalAlpha = alpha * tokens.othersAlpha;
    context.strokeStyle = tokens.empirical;
    context.lineWidth = 1;
    context.stroke();

    if (flagged > 0) {
        context.beginPath();
        for (let j = 0; j < drawn; j++) {
            if (g[flagsAt + j] > 0) {
                trace(j);
            }
        }
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        context.lineWidth = HighlightPx;
        const glowing = glow(context, metrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
        context.stroke();
        if (glowing) {
            noGlow(context);
        }
    }
}

// The spot chart: grid, the paths, the axes and the DEC-54 caption. A compact stage draws the
// paths only.
function drawSpot(context, metrics, frame, axes, data, alpha) {
    const { plot, compact } = metrics;
    const { tMax, spotMin, spotMax } = axes;
    if (!(plot.w > 0) || !(plot.h > 0) || !(tMax > 0) || !(spotMax > spotMin)) {
        return;
    }

    const flags = frame.l[HestonPathsLayout.FlagsIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, tMax, spotMin, spotMax);
    if (!compact) {
        drawGrid(context, plot, axes.tGrid, axes.spotGrid, map.X, map.Y, [], alpha);
    }

    if ((flags & HestonPathsFlagNoData) === 0) {
        context.save();
        clipToPlot(context, plot);
        strokePaths(context, plotMetrics, frame, linearMap(plot, 0, tMax, spotMin, spotMax),
            HestonPathsLayout.SpotOffsetIndex, dataAlpha(flags, alpha));
        context.restore();
    }
    if (compact) {
        return;
    }

    const yTitle = yTitleOf(context, metrics, "plot", data.pathsAxisY);
    drawPlotAxes(context, plotMetrics, map, axes.t.ticks, axes.spot.ticks, data.pathsAxisX, yTitle.lines, alpha, yTitle.left,
        { x: axes.t, y: axes.spot });
    if ((flags & HestonPathsFlagNoData) !== 0 && (flags & HestonPathsFlagHasCaption) !== 0) {
        drawPlotText(context, metrics, plot, [data.caption], alpha);
    }
}

// The variance chart: heading and Q pill, grid, the theta line, the paths of v+, the axes and the
// theta line's label.
function drawVariance(context, metrics, frame, axes, data, alpha) {
    const L = HestonPathsLayout;
    const plot = metrics.secondPlot;
    const { tMax, varianceMax } = axes;
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(tMax > 0) || !(varianceMax > 0)) {
        return;
    }

    const { g, l } = frame;
    const flags = l[L.FlagsIndex];
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, tMax, 0, varianceMax);
    drawPilledHeading(context, metrics, plot, data.varianceHeading, alpha);
    drawGrid(context, plot, axes.tGrid, axes.varianceGrid, map.X, map.Y, [], alpha);

    const theta = g[L.ThetaIndex];
    const thetaShown = Number.isFinite(theta) && theta >= 0 && theta <= varianceMax;
    context.save();
    clipToPlot(context, plot);
    if ((flags & HestonPathsFlagNoData) === 0) {
        strokePaths(context, plotMetrics, frame, linearMap(plot, 0, tMax, 0, varianceMax), L.VarianceOffsetIndex,
            dataAlpha(flags, alpha));
    }
    if (thetaShown) {
        strokeLevel(context, plotMetrics, map, theta, tokens.theory, tokens.strokeTheory, ThetaDash, "butt", alpha, true);
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.varianceAxisY);
    drawPlotAxes(context, plotMetrics, map, axes.t.ticks, axes.variance.ticks, data.pathsAxisX, yTitle.lines, alpha, yTitle.left,
        { x: axes.t, y: axes.variance });
    if (thetaShown) {
        drawEndLabels(context, metrics, map, [{ text: data.labelTheta, y: theta, color: tokens.theory }], alpha);
    }
}

// The terminal chart: heading and Q pill, grid, the bars, the density, the strike, the axes, the
// strike's label and the counters.
function drawTerminal(context, metrics, frame, axes, data, alpha) {
    const L = HestonPathsLayout;
    const plot = metrics.thirdPlot;
    const { logMin, logMax, densityMax } = axes;
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(logMax > logMin) || !(densityMax > 0)) {
        return;
    }

    const { g, l } = frame;
    const flags = l[L.FlagsIndex];
    const noData = (flags & HestonPathsFlagNoData) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, logMin, logMax, 0, densityMax);
    drawPilledHeading(context, metrics, plot, data.terminalHeading, alpha);

    // Bin b over [LogMin + b w, LogMin + (b + 1) w] at its share / w, a density.
    const bars = [];
    const binCount = l[L.BinCountIndex];
    if (!noData && binCount > 0) {
        const binsAt = l[L.BinsOffsetIndex];
        const w = (logMax - logMin) / binCount;
        for (let b = 0; b < binCount; b++) {
            bars.push([logMin + b * w, logMin + (b + 1) * w, g[binsAt + b] / w]);
        }
    }
    const rects = walksBarRects(bars, map, logMin, logMax);
    drawGrid(context, plot, axes.logGrid, axes.densityGrid, map.X, map.Y, rects, alpha);

    const strike = strikeOf(g, flags, logMin, logMax, data);
    context.save();
    clipToPlot(context, plot);
    paintBars(context, plotMetrics, rects, dataAlpha(flags, alpha));
    strokeDensity(context, plotMetrics, g, l[L.DensityOffsetIndex], map, logMin, logMax, alpha);
    if (strike) {
        // A pinned strike sits just inside its edge, clear of the axis line.
        const x = strike.side < 0 ? plot.x + StrikePx : strike.side > 0 ? plot.x + plot.w - StrikePx : map.X(strike.value);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.textMuted;
        context.lineWidth = StrikePx;
        context.setLineDash([]);
        context.beginPath();
        context.moveTo(crisp(x), plot.y);
        context.lineTo(crisp(x), plot.y + plot.h);
        context.stroke();
        strike.x = x;
    }
    context.restore();

    drawPlotAxes(context, plotMetrics, map, axes.log.ticks, axes.density.ticks, data.terminalAxisX, [], alpha, 0,
        { x: axes.log, y: axes.density });
    if (strike && strike.text) {
        // The label at the line's top: right of it, or left of it when pinned at the right edge.
        const gap = ColumnGapRem * tokens.rootPx / 2;
        const right = strike.side > 0;
        drawBackedLabel(context, metrics, right ? strike.x - gap : strike.x + gap, plot.y + metrics.captionLine / 2 + 2,
            right ? "end" : "start", strike.text, tokens.textMuted, alpha);
    }
    if (!noData) {
        drawWalksCounters(context, metrics, plot, l[L.BelowCountIndex], l[L.AboveCountIndex], data, alpha,
            plot.h >= CounterBackingLines * metrics.captionLine);
    }
}

// The check strike as drawn: its ln K, the side it is pinned to (-1 left, +1 right, 0 inside, by
// flag bits 2 and 3) and its label; null when ln K is not a number.
function strikeOf(g, flags, logMin, logMax, data) {
    const value = g[HestonPathsLayout.LogStrikeIndex];
    if (!Number.isFinite(value)) {
        return null;
    }
    if ((flags & HestonPathsFlagKStarBelow) !== 0) {
        return { value: logMin, side: -1, text: data.labelStrikeBelow };
    }
    if ((flags & HestonPathsFlagKStarAbove) !== 0) {
        return { value: logMax, side: 1, text: data.labelStrikeAbove };
    }
    return { value, side: 0, text: data.labelStrike };
}

// The normal density dashed theory, 2px with the line glow, at DensityPointCount points evenly
// spaced over [xMin, xMax]; a value that is not finite starts a new run.
function strokeDensity(context, metrics, g, at, map, xMin, xMax, alpha) {
    const count = HestonPathsLayout.DensityPointCount;
    const last = count - 1;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    let started = false;
    for (let c = 0; c < count; c++) {
        const y = g[at + c];
        if (!Number.isFinite(y)) {
            started = false;
            continue;
        }
        const x = map.X(xMin + (xMax - xMin) * c / last);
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

// A label at the chart caption size centred vertically on y, aligned at x, in colour on a surface
// backing at 0.85 of alpha.
function drawBackedLabel(context, metrics, x, y, align, text, colour, alpha) {
    const { captionSize, captionLine } = metrics;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    const width = context.measureText(text).width;
    const left = align === "end" ? x - width : x;
    context.globalAlpha = alpha * 0.85;
    context.fillStyle = tokens.surface;
    context.fillRect(left - 2, y - captionLine / 2, width + 4, captionLine);
    context.globalAlpha = alpha;
    context.fillStyle = colour;
    context.textAlign = align;
    context.textBaseline = "middle";
    context.fillText(text, x, y);
    context.textBaseline = "alphabetic";
}

// A small chart's heading in its row above the plot's mb-1, at the stage's left edge, with FIN-03's
// Q pill one column gap after it, centred on the row.
function drawPilledHeading(context, metrics, plot, text, alpha) {
    if (!text) {
        return;
    }
    const rowBottom = plot.y - HeadingMarginRem * tokens.rootPx;
    const left = plot.left ?? 0;
    drawHeading(context, metrics, { left, y: rowBottom }, text, alpha);
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    const x = left + context.measureText(text).width + ColumnGapRem * tokens.rootPx;
    context.globalAlpha = alpha;
    drawMeasurePill(context, x, rowBottom - (metrics.titleLine + metrics.captionLine) / 2, MeasureLetter, tokens.measureQ, tokens);
}

export default {
    kinds: [KindHestonPaths],
    sameShape: sameShapeHestonPaths,
    between: betweenHestonPaths,
    measure: measureHestonPaths,
    draw: drawHestonPathsFrame,
    yTitles: yTitlesHestonPaths,
};
