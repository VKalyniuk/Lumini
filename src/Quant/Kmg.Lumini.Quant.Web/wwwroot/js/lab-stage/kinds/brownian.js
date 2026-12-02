// The lab stage module of the Brownian kind (LAB08, spec Q-029, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    Layout, KindBrownian, ViewBoxWidth, ViewBoxHeight, PadTop, TickLeading, TitleLeading,
    ColumnGapRem, XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns,
    yTitleColumn, yTitleOf, measureSmallPair, paintBars, strokeTheoryLine, paintBand, drawPlotAxes,
    clampedMap, strokeLevel, drawEndLabels, InverseRootTwoPi, drawTestsHeading, drawCaptionRow,
    walksBarRects, drawWalksCounters, drawGrid, glow, noGlow, ticks, plain, endLabels, plainProse, labelColumnPx,
    CaptionRowRem, CaptionGapRem, HeadingMarginRem, captionRowMiddle,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The Brownian kind (LAB08, spec Q-029, Stage module, The paths chart, The distribution chart, The
// increments row, DEC-217..220). The packed values are the unscaled sums B (DEC-217): every frame
// the module computes t = k T / K, W = sqrt(T / K) B and the price S = S0 + nu t + sigma_abs W from
// the header's model values and model T (brownianModel, brownianPrice), so a model drag re-reads no
// path point in .NET. The paths chart as the stage, under one always-reserved caption row: x round
// ticks over [0, XMax] (the axis horizon, held during a drag), y round ticks over [YMin, YMax]; the
// band S0 + nu t ± 2 sigma_abs sqrt(t) over the grid as a theory fill with 1px theory edges (DEC-51);
// when 0 is in the y range (flag bit 5) the zero line, BrownianZeroLinePx in text-muted, labelled
// "0" at its right end; under flag bit 2 every drawn path's GBM twin S0 exp((mu - sigma_g^2 / 2) t +
// sigma_g W) dashed under the paths - the others' 1px in text-muted at tokens.twinsAlpha, then path
// 1's BrownianTwinHighlightPx in the highlight role -; the other paths in one stroke in the
// empirical role at tokens.othersAlpha, 1px; the mean S0 + nu t dashed theory over [0, T]; path 1 on
// top in the highlight role, 2px, with the line glow (dark only); points that are not finite are
// skipped and the data clipped to the plot (inflated by PlotClipPx). The caption row joins with
// " · " "Showing 200 of {M} paths" (M > D, not under NoData), the GBM caption (flag bit 3) and the
// DEC-54 caption (flag bit 6). Under it at full width, after a heading row and a caption row
// ("At t = {t} years, step {k} of {K}", t to BrownianTimeDecimals decimals as the Time readout, k the
// prefix), the distribution of Sₜ, BrownianDistributionPlotHeight viewBox units tall: x round ticks
// over [DistributionXMin, DistributionXMax] (the engine's price range, DEC-229), y over [0,
// PriceYMax]; the y axes and the distribution's x axis label both ends (spec Q-027 rule 9, DS-20,
// endLabels() as LAB02's); the plot region below 0 tinted in the negative role at
// BrownianNegativeRegionAlpha; the 40 bars at their own edges filled empirical and outlined, the
// part of each below 0 tinted negative at BrownianNegativeBarAlpha (not under NoData); the price
// density dashed theory (not at prefix 0, flag bit 1); the counters "◂ {k} below" / "above {k} ▸"
// (not under NoData), on a surface backing only on a plot at least BrownianCounterBackingLines
// caption lines tall (UI-4). With the increments on (layout [18] > 0), from a 768 px viewport
// side by side (measureSmallPair, increments left), each under a heading row and one
// always-reserved caption row: the increments chart - x [-4, 4] with ticks -4..4, the 40 density
// bars of 0.2 (not at prefix 0 nor under NoData), N(0, 1) dashed theory labelled in the plot's top
// right corner, the counters, the caption "No steps yet." at prefix 0 - and the moments of W - x [0, XMax], y [-0.1 XMax, 1.1 XMax],
// the dashed theory lines t and 0, Var(Wₜ) as an empirical line (2px) and the mean of Wₜ thinner in
// text-muted at the paths' points, NaN as a gap, labels at the right end kept apart by spread(). A
// compact stage draws the paths, the band and the mean line only: no grid, axes, labels, zero line,
// twins, captions, counters, distribution, small plots or legend (DEC-147). The words are the
// canvas's data attributes (Text/Lab08Text): data-axis-x, data-axis-y, data-distribution-axis-x,
// data-distribution-axis-y, data-distribution-heading, data-distribution-caption ({0} t, {1} k, {2}
// K), data-increments-axis-x, data-increments-axis-y, data-increments-heading, data-moments-axis-x,
// data-moments-axis-y, data-moments-heading, data-showing ({0} M), data-gbm-undefined, data-caption,
// data-counter-below, data-counter-above ({0} filled by plainProse()), data-no-steps,
// data-label-normal, data-label-variance, data-label-t and data-label-mean, with the shared
// data-tag-* templates.

// The Brownian kind's own entries (LAB08).
const BrownianLayout = Object.freeze({
    DrawnPathCountIndex: 2,
    PointsPerPathIndex: 3,
    HighlightIndexIndex: 4,
    PathCountIndex: 5,
    StepsIndex: 7,
    GridCountIndex: 8,
    GridOffsetIndex: 9,
    SumsOffsetIndex: 12,
    BandOffsetIndex: 13,
    PriceBarsOffsetIndex: 14,
    PriceCurveOffsetIndex: 15,
    IncrementBarsOffsetIndex: 16,
    MomentsOffsetIndex: 17,
    SmallPlotHeightIndex: 18,
    PriceBelowIndex: 19,
    PriceAboveIndex: 20,
    IncrementBelowIndex: 21,
    IncrementAboveIndex: 22,
    FlagsIndex: 23,
    XMinIndex: 0,
    XMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    InitialPriceIndex: 4,
    DriftIndex: 5,
    VolatilityIndex: 6,
    GbmVolatilityIndex: 7,
    GbmDriftIndex: 8,
    HorizonIndex: 9,
    PriceYMaxIndex: 10,
    IncrementYMaxIndex: 11,
    DistributionXMinIndex: 12,
    DistributionXMaxIndex: 13,
    GeometryHeaderLength: 14,
    BarCount: 40,
    BarStride: 3,
    MomentStride: 2,
    CurvePointCount: 241,
});

// The Brownian kind's Flags (layout [23]).
const BrownianFlagNoData = 1;
const BrownianFlagStepZero = 2;
const BrownianFlagGbm = 4;
const BrownianFlagGbmUndefined = 8;
const BrownianFlagIncrements = 16;
const BrownianFlagZeroInRange = 32;
const BrownianFlagHasCaption = 64;

// The Brownian kind (spec Q-029, Stage module, Tweens): the grid's identity - K and G - for
// both; a morph also needs the same drawn path count D, a grow lets D differ. A changed K
// cross-fades.
function sameShapeBrownian(a, b, withRecent) {
    const sameGrid = a.l[BrownianLayout.StepsIndex] === b.l[BrownianLayout.StepsIndex]
        && a.l[BrownianLayout.GridCountIndex] === b.l[BrownianLayout.GridCountIndex];
    return sameGrid
        && (!withRecent || a.l[BrownianLayout.DrawnPathCountIndex] === b.l[BrownianLayout.DrawnPathCountIndex]);
}

// The Brownian frame between from and to (spec Q-029, Stage module, Tweens), for a morph and a
// grow alike (sameShape: the same K and G, so the same grid). At each frame's own offsets it moves
// the geometry header [0..11] - so a T or sigma morph rescales the same sums, and from an undefined
// GBM volatility to a defined one S0, sigma_g and mu rise from 0 -, the sums B of the paths both
// frames hold (path j's point i where both have it), the band, the 40 price bars (x0, x1, density)
// and the price curve; the flags, counters, increments and moments are the target's, so the twins
// are drawn only under the target's Gbm flag.
function betweenBrownian(from, to, e) {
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
    for (let i = 0; i < BrownianLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }
    const paths = Math.min(fl[BrownianLayout.DrawnPathCountIndex], tl[BrownianLayout.DrawnPathCountIndex]);
    const fp = fl[BrownianLayout.PointsPerPathIndex];
    const tp = tl[BrownianLayout.PointsPerPathIndex];
    const points = Math.min(fp, tp);
    for (let j = 0; j < paths; j++) {
        for (let i = 0; i < points; i++) {
            lerpAt(fl[BrownianLayout.SumsOffsetIndex] + j * fp + i, tl[BrownianLayout.SumsOffsetIndex] + j * tp + i);
        }
    }
    block(BrownianLayout.BandOffsetIndex, Math.min(fl[BrownianLayout.GridCountIndex], tl[BrownianLayout.GridCountIndex]));
    block(BrownianLayout.PriceBarsOffsetIndex, BrownianLayout.BarStride * BrownianLayout.BarCount);
    block(BrownianLayout.PriceCurveOffsetIndex, BrownianLayout.CurvePointCount);
    return { g, l: tl };
}

// The distribution chart's height in viewBox units relative to its width (800), as LAB02's Error
// chart at full width. The zero line's and path 1's twin's widths in px; the twins' dash. The
// increments axis, its bin width and its ticks. The mean of W's width in px. The tints below 0
// (DEC-219: low opacity). The caption row's separator; the decimals of t in the distribution's
// caption, as the Time readout's ("0.500").
const BrownianDistributionPlotHeight = 200;
const BrownianZeroLinePx = 1.5;
const BrownianTwinHighlightPx = 1.5;
const BrownianTwinDash = [6, 4];
const BrownianIncrementMin = -4;
const BrownianIncrementMax = 4;
const BrownianIncrementBinWidth = 0.2;
const BrownianIncrementTicks = [-4, -3, -2, -1, 0, 1, 2, 3, 4];
const BrownianMeanOfWPx = 1;
const BrownianNegativeRegionAlpha = 0.08;
const BrownianNegativeBarAlpha = 0.3;
const BrownianCaptionSeparator = " · ";
const BrownianTimeDecimals = 3;

// The counters' surface backing is drawn only on a plot at least this many caption lines tall
// (UI-4): on a phone's short distribution plot it would cover the bars.
const BrownianCounterBackingLines = 4;

// An axis's ticks as endLabels() returns them, with no end added: every label plain().
function plainLabels(ticks) {
    return { ticks, texts: ticks.map(plain), low: false, high: false };
}

// The y axes' label ticks (DS-20): the paths chart's, the distribution's, the increments' and the
// moments' endLabels(), from the header (the moments' range from the held horizon, DEC-220).
function brownianYEnds(g) {
    const horizon = g[BrownianLayout.XMaxIndex];
    const yMin = g[BrownianLayout.YMinIndex];
    const yMax = g[BrownianLayout.YMaxIndex];
    const priceYMax = g[BrownianLayout.PriceYMaxIndex];
    const incrementYMax = g[BrownianLayout.IncrementYMaxIndex];
    const momentsMin = -0.1 * horizon;
    const momentsMax = 1.1 * horizon;
    return {
        paths: endLabels(ticks(yMin, yMax, 5), yMin, yMax, false, false),
        distribution: endLabels(ticks(0, priceYMax, 5).filter((tick) => tick > 0), 0, priceYMax, false, false),
        increments: endLabels(ticks(0, incrementYMax, 5).filter((tick) => tick > 0), 0, incrementYMax, false, false),
        moments: endLabels(ticks(momentsMin, momentsMax, 5), momentsMin, momentsMax, false, false),
    };
}

// The Brownian kind's box (spec Q-029, Stage module). Top to bottom: the caption row (CaptionRowRem
// and CaptionGapRem, always reserved; spec Q-050, A1), the paths plot the KindPaths way
// (ViewBoxHeight · scale) with its x labels' row and title; ChartGapRem, PadTop, a heading row and
// smallCaptionRow (the heading's mb-1, the caption row and its gap), the distribution plot at the
// same width (BrownianDistributionPlotHeight · scale) with its row and title - both plots share
// one gutter, the widest of both label sets and one y-title column, as LAB02's pair; then, with
// the increments on (layout [18] > 0), ChartGapRem and the increments and moments plots
// (measureSmallPair, increments left, each plot's own y-title column), each under a heading row
// and smallCaptionRow.
function measureBrownian(stage, width, chart, fonts) {
    const context = stage.context;
    const { g, l } = stage.target;
    const rem = tokens.rootPx;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const chartGap = ChartGapRem * rem;
    const data = stage.canvas.dataset;
    const smallCaptionRow = (HeadingMarginRem + CaptionRowRem + CaptionGapRem) * rem;

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    // The shared gutter fits the widest label of both, added ends included (DEC-202).
    const yEnds = brownianYEnds(g);
    const labels = yEnds.paths.texts.concat(yEnds.distribution.texts);
    const widest = labelColumnPx(labels);
    const { lines: [lines], scale, plot, secondPlot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plot = { x: gutter, y: PadTop + (CaptionRowRem + CaptionGapRem) * rem, w: ViewBoxWidth * scale, h: ViewBoxHeight * scale };
        const secondTop = plot.y + plot.h + under + chartGap + PadTop + titleLine + smallCaptionRow;
        const secondPlot = { x: gutter, y: secondTop, w: plot.w, h: BrownianDistributionPlotHeight * scale, left: 0 };
        return {
            scale,
            plot,
            secondPlot,
            titles: [titleSpans(data.axisY, plot.h, tickSpan).concat(titleSpans(data.distributionAxisY, secondPlot.h, tickSpan))],
        };
    });

    const units = l[BrownianLayout.SmallPlotHeightIndex];
    let thirdPlot = null;
    let fourthPlot = null;
    let height = secondPlot.y + secondPlot.h + under;
    let yTitles = {};
    if (units > 0) {
        const pair = measureSmallPair(
            context,
            chart,
            fonts,
            height + chartGap,
            yEnds.increments.texts,
            yEnds.moments.texts,
            units,
            units,
            smallCaptionRow,
            smallCaptionRow,
            data.incrementsAxisY,
            data.momentsAxisY,
            0,
            { ownTitleColumns: true });
        thirdPlot = pair.secondPlot;
        fourthPlot = pair.thirdPlot;
        height = pair.height;
        yTitles = { thirdPlot: pair.yTitles.secondPlot, fourthPlot: pair.yTitles.thirdPlot };
    }

    return {
        compact: false,
        width,
        height,
        plot,
        secondPlot,
        thirdPlot,
        fourthPlot,
        scale,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        smallCaptionRow,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, plot.h + tickSpan, lines, 0),
            secondPlot: yTitleColumn(context, fonts, data.distributionAxisY, secondPlot.h + tickSpan, lines, 0),
            ...yTitles,
        },
    };
}

// A Brownian frame's model as the module transforms the sums with it (DEC-217): the time step
// dt = T / K, scale = sqrt(dt) and the header's model values.
function brownianModel(frame) {
    const { g, l } = frame;
    const steps = l[BrownianLayout.StepsIndex];
    const dt = steps > 0 ? g[BrownianLayout.HorizonIndex] / steps : NaN;
    return {
        dt,
        scale: Math.sqrt(dt),
        s0: g[BrownianLayout.InitialPriceIndex],
        nu: g[BrownianLayout.DriftIndex],
        sigma: g[BrownianLayout.VolatilityIndex],
        sigmaG: g[BrownianLayout.GbmVolatilityIndex],
        mu: g[BrownianLayout.GbmDriftIndex],
    };
}

// The price at time t on the Brownian motion's value w: Bachelier's S0 + nu t + sigma_abs w, or
// with twin the GBM twin S0 exp((mu - sigma_g^2 / 2) t + sigma_g w).
function brownianPrice(model, t, w, twin) {
    return twin
        ? model.s0 * Math.exp((model.mu - 0.5 * model.sigmaG * model.sigmaG) * t + model.sigmaG * w)
        : model.s0 + model.nu * t + model.sigma * w;
}

// The times of a frame's drawn points: point i at grid step k_i, the last at the prefix, times dt.
function brownianTimes(frame, dt) {
    const { g, l } = frame;
    const count = l[BrownianLayout.PointsPerPathIndex];
    const gridAt = l[BrownianLayout.GridOffsetIndex];
    const prefix = l[Layout.PrefixIndex];
    const times = new Array(count);
    for (let i = 0; i < count; i++) {
        times[i] = (i === count - 1 ? prefix : g[gridAt + i]) * dt;
    }
    return times;
}

function drawBrownianFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[BrownianLayout.XMinIndex];
    const xMax = g[BrownianLayout.XMaxIndex];
    const yMin = g[BrownianLayout.YMinIndex];
    const yMax = g[BrownianLayout.YMaxIndex];
    if (!(xMax > xMin) || !(yMax > yMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const flags = l[BrownianLayout.FlagsIndex];
    const model = brownianModel(frame);
    const map = clampedMap(plot, xMin, xMax, yMin, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(yMin, yMax, 5);

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "round";
    if (!compact) {
        // Grid lines at the grid ticks; tick marks and labels at the label ticks (DS-20).
        drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);
    }

    // The band over the grid points, at the model's times.
    if (model.dt > 0) {
        const gridCount = l[BrownianLayout.GridCountIndex];
        const gridAt = l[BrownianLayout.GridOffsetIndex];
        const bandAt = l[BrownianLayout.BandOffsetIndex];
        const xs = new Array(gridCount);
        const centres = new Array(gridCount);
        const halves = new Array(gridCount);
        for (let i = 0; i < gridCount; i++) {
            xs[i] = g[gridAt + i] * model.dt;
            centres[i] = model.s0 + model.nu * xs[i];
            halves[i] = g[bandAt + i];
        }
        paintBand(context, map, xs, centres, halves, alpha);
    }

    // The zero line, the twins, the other paths, the mean line and path 1, clipped to the plot.
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    if (!compact && (flags & BrownianFlagZeroInRange) !== 0) {
        strokeLevel(context, metrics, map, 0, tokens.textMuted, BrownianZeroLinePx, [], "butt", alpha, false);
    }
    if (!compact && (flags & BrownianFlagGbm) !== 0) {
        strokeBrownian(context, metrics, frame, map, model, false, true, alpha);
        strokeBrownian(context, metrics, frame, map, model, true, true, alpha);
    }
    strokeBrownian(context, metrics, frame, map, model, false, false, alpha);
    const horizon = g[BrownianLayout.HorizonIndex];
    const meanEnd = model.s0 + model.nu * horizon;
    if (horizon > 0 && Number.isFinite(model.s0) && Number.isFinite(meanEnd)) {
        strokeTheoryLine(context, metrics, [map.X(0), map.Y(model.s0), map.X(horizon), map.Y(meanEnd)], alpha);
    }
    strokeBrownian(context, metrics, frame, map, model, true, false, alpha);
    context.restore();

    if (!compact) {
        const yTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, yMin, yMax, false, false) };
        drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, data.axisX, yTitle.lines, alpha, yTitle.left, ends);
        if ((flags & BrownianFlagZeroInRange) !== 0) {
            drawEndLabels(context, metrics, map, [{ text: plain(0), y: 0, color: tokens.textMuted }], alpha);
        }
        drawCaptionRow(context, metrics, plot, brownianCaption(frame, data), alpha, captionRowMiddle(plot));
        drawBrownianDistribution(context, metrics, frame, data, flags, alpha);
        drawBrownianIncrements(context, metrics, frame, data, flags, alpha);
        drawBrownianMoments(context, metrics, frame, data, flags, model, alpha);
    }

    context.restore();
}

// The paths chart's caption row: "Showing 200 of {M} paths" when M > D (not under NoData), the
// GBM caption (flag bit 3) and the DEC-54 caption (flag bit 6), joined with " · "; empty for none.
function brownianCaption(frame, data) {
    const l = frame.l;
    const flags = l[BrownianLayout.FlagsIndex];
    const paths = l[BrownianLayout.PathCountIndex];
    const captions = [];
    if ((flags & BrownianFlagNoData) === 0 && paths > l[BrownianLayout.DrawnPathCountIndex]) {
        captions.push((data.showing ?? "").replace("{0}", plainProse(paths)));
    }
    if ((flags & BrownianFlagGbmUndefined) !== 0) {
        captions.push(data.gbmUndefined);
    }
    if ((flags & BrownianFlagHasCaption) !== 0) {
        captions.push(data.caption);
    }
    return captions.filter((caption) => caption).join(BrownianCaptionSeparator);
}

// The drawn paths of frame on map, each point's price computed from its sum B (brownianPrice).
// With highlight path 1 alone - Bachelier's 2px in the highlight role with the line glow (dark
// only), its twin BrownianTwinHighlightPx dashed in the highlight role -; else every other drawn path
// in one stroke - Bachelier's 1px in the empirical role at tokens.othersAlpha, the twins 1px dashed
// in text-muted at tokens.twinsAlpha. A point whose price is not finite breaks the line.
function strokeBrownian(context, metrics, frame, map, model, highlight, twin, alpha) {
    const { g, l } = frame;
    const drawn = l[BrownianLayout.DrawnPathCountIndex];
    const count = l[BrownianLayout.PointsPerPathIndex];
    const first = l[BrownianLayout.HighlightIndexIndex];
    if (count < 1 || drawn < 1 || !(alpha > 0) || !(model.dt > 0) || (highlight && first >= drawn)) {
        return;
    }

    const times = brownianTimes(frame, model.dt);
    const xs = times.map((t) => map.X(t));
    const sumsAt = l[BrownianLayout.SumsOffsetIndex];
    const trace = (j) => {
        const at = sumsAt + j * count;
        let open = false;
        for (let i = 0; i < count; i++) {
            const value = brownianPrice(model, times[i], model.scale * g[at + i], twin);
            if (!Number.isFinite(value)) {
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

    context.setLineDash(twin ? BrownianTwinDash : []);
    context.beginPath();
    if (highlight) {
        trace(first);
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.highlight;
        if (twin) {
            context.lineWidth = BrownianTwinHighlightPx;
            context.stroke();
        } else {
            context.lineWidth = tokens.strokeLine;
            const glowing = glow(context, metrics, tokens.highlight, tokens.glowLineBlur, tokens.glowLineAlpha);
            context.stroke();
            if (glowing) {
                noGlow(context);
            }
        }
        context.setLineDash([]);
        return;
    }

    for (let j = 0; j < drawn; j++) {
        if (j !== first) {
            trace(j);
        }
    }
    context.globalAlpha = alpha * (twin ? tokens.twinsAlpha : tokens.othersAlpha);
    context.strokeStyle = twin ? tokens.textMuted : tokens.empirical;
    context.lineWidth = 1;
    context.stroke();
    context.setLineDash([]);
}

// A density curve dashed in the theory role, 2px with the line glow (dark only), through count
// points (xAt(c), yAt(c)) on map; a point that is not finite is skipped.
function strokeBrownianDensity(context, metrics, count, xAt, yAt, map, alpha) {
    if (count < 2) {
        return;
    }
    context.save();
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    context.lineCap = "butt";
    context.lineJoin = "round";
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    let started = false;
    for (let c = 0; c < count; c++) {
        const x = xAt(c);
        const y = yAt(c);
        if (!Number.isFinite(x) || !Number.isFinite(y)) {
            continue;
        }
        if (started) {
            context.lineTo(map.X(x), map.Y(y));
        } else {
            context.moveTo(map.X(x), map.Y(y));
            started = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
    context.restore();
}

// The distribution chart's caption, "At t = {t} years, step {k} of {K}" (k the prefix), or null
// when the time is not finite.
function brownianDistributionCaption(frame, data) {
    const { g, l } = frame;
    const steps = l[BrownianLayout.StepsIndex];
    const prefix = l[Layout.PrefixIndex];
    const t = steps > 0 ? prefix * g[BrownianLayout.HorizonIndex] / steps : NaN;
    if (!Number.isFinite(t)) {
        return null;
    }
    return (data.distributionCaption ?? "")
        .replace("{0}", t.toFixed(BrownianTimeDecimals))
        .replace("{1}", plainProse(prefix))
        .replace("{2}", plainProse(steps));
}

// The distribution of Sₜ (DEC-219): its heading and caption, the region below 0 tinted, the 40
// bars at their own edges with their part below 0 tinted (not under NoData), the price density
// (not at prefix 0), the axes and the counters (not under NoData).
function drawBrownianDistribution(context, metrics, frame, data, flags, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[BrownianLayout.DistributionXMinIndex];
    const xMax = g[BrownianLayout.DistributionXMaxIndex];
    const yMax = g[BrownianLayout.PriceYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > xMin) || !(yMax > 0)) {
        return;
    }

    const noData = (flags & BrownianFlagNoData) !== 0;
    const map = clampedMap(plot, xMin, xMax, 0, yMax);
    const xTicks = ticks(xMin, xMax, 8);
    const yTicks = ticks(0, yMax, 5).filter((tick) => tick > 0);
    drawTestsHeading(context, metrics, plot, data.distributionHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot, brownianDistributionCaption(frame, data), alpha, captionRowMiddle(plot));

    const bars = [];
    if (!noData) {
        const barsAt = l[BrownianLayout.PriceBarsOffsetIndex];
        for (let b = 0; b < BrownianLayout.BarCount; b++) {
            const bar = barsAt + BrownianLayout.BarStride * b;
            bars.push([g[bar], g[bar + 1], g[bar + 2]]);
        }
    }
    const rects = walksBarRects(bars, map, xMin, xMax);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    const belowZero = xMin < 0;
    if (belowZero) {
        context.globalAlpha = alpha * BrownianNegativeRegionAlpha;
        context.fillStyle = tokens.negative;
        context.fillRect(plot.x, plot.y, map.X(Math.min(0, xMax)) - plot.x, plot.h);
    }
    paintBars(context, metrics, rects, alpha);
    if (belowZero) {
        context.globalAlpha = alpha * BrownianNegativeBarAlpha;
        context.fillStyle = tokens.negative;
        for (const rect of walksBarRects(bars, map, xMin, Math.min(0, xMax))) {
            context.fillRect(rect.x0, rect.top, rect.width, rect.height);
        }
    }
    if ((flags & BrownianFlagStepZero) === 0) {
        const curveAt = l[BrownianLayout.PriceCurveOffsetIndex];
        const last = BrownianLayout.CurvePointCount - 1;
        strokeBrownianDensity(context, metrics, BrownianLayout.CurvePointCount,
            (c) => xMin + (xMax - xMin) * c / last, (c) => g[curveAt + c], map, alpha);
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "secondPlot", data.distributionAxisY);
    const ends = { x: endLabels(xTicks, xMin, xMax, false, false), y: endLabels(yTicks, 0, yMax, false, false) };
    drawPlotAxes(context, metrics, map, ends.x.ticks, ends.y.ticks, data.distributionAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (!noData) {
        drawWalksCounters(context, metrics, plot, l[BrownianLayout.PriceBelowIndex], l[BrownianLayout.PriceAboveIndex], data, alpha,
            plot.h >= BrownianCounterBackingLines * metrics.captionLine);
    }
}

// The increments chart (DEC-220): its heading and caption ("No steps yet." at prefix 0), the 40
// density bars (not at prefix 0 nor under NoData), N(0, 1) dashed theory with its label above the
// peak, the axes and the counters (not under NoData).
function drawBrownianIncrements(context, metrics, frame, data, flags, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const yMax = g[BrownianLayout.IncrementYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(yMax > 0)) {
        return;
    }

    const noData = (flags & BrownianFlagNoData) !== 0;
    const stepZero = (flags & BrownianFlagStepZero) !== 0;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, BrownianIncrementMin, BrownianIncrementMax, 0, yMax);
    const yTicks = ticks(0, yMax, 5).filter((tick) => tick > 0);
    drawTestsHeading(context, metrics, plot, data.incrementsHeading, alpha, metrics.smallCaptionRow);
    drawCaptionRow(context, metrics, plot, stepZero ? data.noSteps : null, alpha, captionRowMiddle(plot));

    const bars = [];
    const barsAt = l[BrownianLayout.IncrementBarsOffsetIndex];
    if (!noData && !stepZero && barsAt > 0) {
        for (let b = 0; b < BrownianLayout.BarCount; b++) {
            const x0 = BrownianIncrementMin + BrownianIncrementBinWidth * b;
            bars.push([x0, x0 + BrownianIncrementBinWidth, g[barsAt + b]]);
        }
    }
    const rects = walksBarRects(bars, map, BrownianIncrementMin, BrownianIncrementMax);
    drawGrid(context, plot, BrownianIncrementTicks, yTicks, map.X, map.Y, rects, alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    paintBars(context, plotMetrics, rects, alpha);
    const last = BrownianLayout.CurvePointCount - 1;
    const zAt = (c) => BrownianIncrementMin + (BrownianIncrementMax - BrownianIncrementMin) * c / last;
    strokeBrownianDensity(context, plotMetrics, BrownianLayout.CurvePointCount,
        zAt, (c) => InverseRootTwoPi * Math.exp(-0.5 * zAt(c) * zAt(c)), map, alpha);
    context.restore();

    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.incrementsAxisY);
    const ends = { x: plainLabels(BrownianIncrementTicks), y: endLabels(yTicks, 0, yMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.incrementsAxisX, yTitle.lines, alpha, yTitle.left, ends);

    if (data.labelNormal) {
        // In the plot's top right corner on a surface backing, where the curve and the bars are
        // lowest, so its box never covers them (UI-4); as the SVG's top-1 right-1.
        const inset = 0.25 * tokens.rootPx;
        const x = plot.x + plot.w - inset;
        const y = plot.y + inset;
        context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
        const width = context.measureText(data.labelNormal).width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(x - width - 4, y, width + 4, metrics.captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = tokens.theory;
        context.textAlign = "end";
        context.textBaseline = "middle";
        context.fillText(data.labelNormal, x - 2, y + metrics.captionLine / 2);
        context.textBaseline = "alphabetic";
    }
    if (!noData) {
        drawWalksCounters(context, metrics, plot, l[BrownianLayout.IncrementBelowIndex], l[BrownianLayout.IncrementAboveIndex], data, alpha,
            plot.h >= BrownianCounterBackingLines * metrics.captionLine);
    }
}

// The moments of W (DEC-220): its heading, the dashed theory lines t and 0, Var(Wₜ) 2px in the
// empirical role and the mean of Wₜ thinner in text-muted at the paths' points (scaled back from
// the packed moments of B; NaN a gap; not under NoData), clipped to the plot, the axes and the
// labels at the right end, kept apart by spread().
function drawBrownianMoments(context, metrics, frame, data, flags, model, alpha) {
    const plot = metrics.fourthPlot;
    const { g, l } = frame;
    const xMax = g[BrownianLayout.XMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !(xMax > 0)) {
        return;
    }

    const yMin = -0.1 * xMax;
    const yMax = 1.1 * xMax;
    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, 0, xMax, yMin, yMax);
    const xTicks = ticks(0, xMax, 5);
    const yTicks = ticks(yMin, yMax, 5);
    drawTestsHeading(context, metrics, plot, data.momentsHeading, alpha, metrics.smallCaptionRow);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, plot.w + 2 * PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    strokeTheoryLine(context, plotMetrics, [map.X(0), map.Y(0), map.X(xMax), map.Y(xMax)], alpha);
    strokeTheoryLine(context, plotMetrics, [plot.x, map.Y(0), plot.x + plot.w, map.Y(0)], alpha);

    let lastMean = NaN;
    let lastVariance = NaN;
    const count = l[BrownianLayout.PointsPerPathIndex];
    const momentsAt = l[BrownianLayout.MomentsOffsetIndex];
    if ((flags & BrownianFlagNoData) === 0 && count > 0 && momentsAt > 0 && model.dt > 0) {
        const times = brownianTimes(frame, model.dt);
        const series = (component, factor) => times.map((_, i) => g[momentsAt + BrownianLayout.MomentStride * i + component] * factor);
        const means = series(0, model.scale);
        const variances = series(1, model.dt);
        const stroke = (values, color, width, glowing) => {
            context.globalAlpha = alpha;
            context.strokeStyle = color;
            context.lineWidth = width;
            context.setLineDash([]);
            const glow_ = glowing && glow(context, plotMetrics, color, tokens.glowLineBlur, tokens.glowLineAlpha);
            context.beginPath();
            let open = false;
            for (let i = 0; i < values.length; i++) {
                if (!Number.isFinite(values[i])) {
                    open = false;
                    continue;
                }
                const x = map.X(times[i]);
                const y = map.Y(values[i]);
                if (open) {
                    context.lineTo(x, y);
                } else {
                    context.moveTo(x, y);
                    open = true;
                }
            }
            context.stroke();
            if (glow_) {
                noGlow(context);
            }
        };
        stroke(means, tokens.textMuted, BrownianMeanOfWPx, false);
        stroke(variances, tokens.empirical, tokens.strokeLine, true);
        for (let i = times.length - 1; i >= 0 && !(Number.isFinite(lastMean) && Number.isFinite(lastVariance)); i--) {
            if (!Number.isFinite(lastMean) && Number.isFinite(means[i])) {
                lastMean = means[i];
            }
            if (!Number.isFinite(lastVariance) && Number.isFinite(variances[i])) {
                lastVariance = variances[i];
            }
        }
    }
    context.restore();

    const yTitle = yTitleOf(context, metrics, "fourthPlot", data.momentsAxisY);
    const ends = { x: endLabels(xTicks, 0, xMax, false, false), y: endLabels(yTicks, yMin, yMax, false, false) };
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.momentsAxisX, yTitle.lines, alpha, yTitle.left, ends);
    drawEndLabels(context, metrics, map, [
        { text: data.labelVariance, y: lastVariance, color: tokens.empirical },
        { text: data.labelT, y: xMax, color: tokens.theory },
        { text: data.labelMean, y: lastMean, color: tokens.textMuted },
        { text: plain(0), y: 0, color: tokens.theory },
    ], alpha);
}

export default {
    kinds: [KindBrownian],
    sameShape: sameShapeBrownian,
    between: betweenBrownian,
    measure: measureBrownian,
    draw: drawBrownianFrame,
};
