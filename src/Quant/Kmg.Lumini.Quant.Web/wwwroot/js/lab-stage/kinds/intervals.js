// The lab stage module of the intervals kind (LAB04, spec Q-017, Q-041).
// Registered by the entry (../../lab-stage.js); it imports only ../core.js, never another kind.

import {
    TransitionMorph, Layout, KindIntervals, ViewBoxWidth, PadTop, TickLeading, TitleLeading,
    ColumnGapRem, XLabelGapRem, ChartGapRem, PlotClipPx, tokens, titleSpans, yTitleColumns,
    yTitleColumn, yTitleOf, measureSmallPair, strokeTheoryLine, paintBand, drawPlotAxes,
    drawPlotText, clampedMap, drawHeading, strokeLevel, drawEndLabels, drawGrid, glow, noGlow,
    EndTolerance, ticks, plainProse, endLabels,
} from "../core.js";

// ---------------------------------------------------------------------------------------------
// The intervals kind (LAB04, spec Q-017, Stage module, DEC-86/87/92): the interval stack as the
// stage - 100 row slots, the newest interval in the top row (row Prefix − 1 − Replicate), each a
// solid segment in the positive role when it covers mu and the negative role when not (R4: from
// the packed Covered flag only), clamped to the axis with an open chevron at an edge it passes (an
// interval wholly beyond an edge is that chevron alone), mu a dashed 2px theory line, a negative
// mark per missed row in the miss column right of the plot, and the caption row above it ("Last
// 100 of N intervals", "μ", "miss"); under it Running coverage (the band c ± half-width, the c
// line, under z the nominal 1 − α, the running coverage) and Estimator bias (σ² dashed, (n − 1)σ²/n
// dotted, the running means of s²ₙ₋₁ 2px and s²ₙ 1px), each with end labels kept apart by
// spread(). Every numeric axis labels both its ends (DS-20, spec Q-045 A1: endLabels(), the small
// plots' x [1, R] as counts), as Lab04StageSvg's. A compact stage draws the segments (1 px), the unlabelled mu line and the chevrons
// only. The DEC-54 frame (layout [16]) has no intervals or series and the caption in the stack.
// The words are the canvas's data attributes (Text/Lab04Text): data-axis-x, data-axis-y (the
// stack), data-coverage-axis-x, data-coverage-axis-y, data-bias-axis-x, data-bias-axis-y,
// data-coverage-heading, data-bias-heading, data-label-miss, data-label-mu, data-label-nominal,
// data-label-unbiased, data-label-biased, data-label-sigma-squared, data-label-biased-target,
// data-subset-note ({0} filled by plainProse()) and data-caption, with the shared data-tag-* templates.

// The intervals kind's own entries (LAB04).
const IntervalsLayout = Object.freeze({
    IntervalCountIndex: 2,
    SeriesCountIndex: 3,
    BandCountIndex: 4,
    ReplicatesIndex: 5,
    IntervalsOffsetIndex: 7,
    CoverageOffsetIndex: 8,
    BandOffsetIndex: 9,
    UnbiasedOffsetIndex: 12,
    BiasedOffsetIndex: 13,
    CoveragePlotHeightIndex: 14,
    BiasPlotHeightIndex: 15,
    HasCaptionIndex: 16,
    ObservationsIndex: 17,
    TickCountIndex: 18,
    TickOffsetIndex: 19,
    MethodIndex: 20,
    MuIndex: 4,
    CoverageXMinIndex: 5,
    CoverageXMaxIndex: 6,
    CoverageYMinIndex: 7,
    CoverageYMaxIndex: 8,
    TheoreticalCoverageIndex: 9,
    BiasXMinIndex: 10,
    BiasXMaxIndex: 11,
    BiasYMinIndex: 12,
    BiasYMaxIndex: 13,
    SigmaSquaredIndex: 14,
    BiasedTargetIndex: 15,
    NominalIndex: 16,
    GeometryHeaderLength: 17,
    IntervalStride: 4,
});

// The intervals kind's Method (layout [20]).
const MethodZ = 1;

// LAB04's small plots mirror the SVG small chart (Lab04StageSvg.razor, DEC-55): its pt-2 above the
// heading is measureSmallPair's PadTop, and the heading's mb-1 below it stands in its caption rows,
// as LAB04's small charts have no caption row; the heading's line box ends SmallHeadingMarginRem
// (the mb-1) above its plot (spec Q-025, review UI-1; spec Q-047, H3).
const SmallHeadingMarginRem = 0.25;
// The stack's caption row (spec Q-047, H4), the SVG's h-5 row and its mb-1 below it, in rem: the
// caption is centred in StackCaptionRowRem above the StackCaptionGapRem gap over the plot.
const StackCaptionRowRem = 1.25;
const StackCaptionGapRem = 0.25;

// The intervals kind's stage (LAB04, spec Q-017, Stage module, DEC-86/87/92): the stack's 100 row
// slots at every width, its plot at least MinRowPx per row (max(w / 2, 250 px) tall); the miss
// column's mark width in px; a chevron's arm in px, clamped to [ChevronMinPx, ChevronMaxPx] around
// the row pitch.
const StackRows = 100;
const MinRowPx = 2.5;
const MissMarkPx = 8;
const ChevronMinPx = 2;
const ChevronMaxPx = 4;

// The intervals kind (spec Q-017, Transitions): a morph needs the same intervals, series
// points and band points; a grow only the same kind.
function sameShapeIntervals(a, b, withRecent) {
    return !withRecent
        || (a.l[IntervalsLayout.IntervalCountIndex] === b.l[IntervalsLayout.IntervalCountIndex]
            && a.l[IntervalsLayout.SeriesCountIndex] === b.l[IntervalsLayout.SeriesCountIndex]
            && a.l[IntervalsLayout.BandCountIndex] === b.l[IntervalsLayout.BandCountIndex]);
}

// The intervals frame between from and to (spec Q-017, Transitions). Both move the header (the
// three plots' ranges and theory values). Morph (the same I, P and B, sameShape) also moves, by
// index at each frame's own offsets, every interval's Lower and Upper, the three running series and
// the band; Covered and Replicate are the target's, so a colour switches at the start, and the
// stack's x ticks are the target's (round values, drawn where they fall on the moving axis). Grow
// draws the target's stack and carries the old prefix: drawIntervalsFrame reveals the target's
// series from it to the new one.
function betweenIntervals(from, to, e, kind) {
    const g = to.g.slice();
    const lerpAt = (a, b) => {
        const x = from.g[a];
        const y = to.g[b];
        g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
    };
    for (let i = 0; i < IntervalsLayout.GeometryHeaderLength; i++) {
        lerpAt(i, i);
    }

    const fl = from.l;
    const tl = to.l;
    if (kind !== TransitionMorph) {
        return { g, l: tl, grow: { fromPrefix: fl[Layout.PrefixIndex], e } };
    }

    const stride = IntervalsLayout.IntervalStride;
    for (let i = 0; i < tl[IntervalsLayout.IntervalCountIndex]; i++) {
        const a = fl[IntervalsLayout.IntervalsOffsetIndex] + stride * i;
        const b = tl[IntervalsLayout.IntervalsOffsetIndex] + stride * i;
        lerpAt(a, b);
        lerpAt(a + 1, b + 1);
    }
    const block = (offsetIndex, count) => {
        for (let i = 0; i < count; i++) {
            lerpAt(fl[offsetIndex] + i, tl[offsetIndex] + i);
        }
    };
    const points = tl[IntervalsLayout.SeriesCountIndex];
    block(IntervalsLayout.CoverageOffsetIndex, points);
    block(IntervalsLayout.UnbiasedOffsetIndex, points);
    block(IntervalsLayout.BiasedOffsetIndex, points);
    block(IntervalsLayout.BandOffsetIndex, tl[IntervalsLayout.BandCountIndex]);
    return { g, l: tl };
}

// The intervals kind's box (spec Q-017, Three plots, one canvas). Top to bottom: the caption
// row (1.5 rem, always reserved: the SVG's h-5 and mb-1), the stack plot - its gutter the y title's line and two
// column gaps (no labels), the miss column right of it outside the viewBox, its height
// max(w / 2, StackRows · MinRowPx) - and its x labels' row and title; then ChartGapRem and the two
// small plots, each under a heading row of one title line. From a 768 px viewport (wideQuery,
// never the stage width) they sit side by side, coverage left, each column its SVG frame's content
// box with its own gutter, each plot sized by its own width (spec Q-047, H4c); below it they stack
// at full width with one shared gutter (the widest of both label sets), so their x axes line up
// (measureSmallPair, the SVG's pt-2 and mb-1 around the heading (0.75rem), no caption row; the
// heading's line box ends SmallHeadingMarginRem above its plot).
function measureIntervals(stage, width, chart, fonts) {
    const context = stage.context;
    const frame = stage.target;
    const l = frame.l;
    const rem = tokens.rootPx;
    const columnGap = ColumnGapRem * rem;
    const chartGap = ChartGapRem * rem;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const captionSize = tokens.captionRem * rem;
    const captionLine = captionSize * TitleLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const under = tickSpan + titleLine;
    const data = stage.canvas.dataset;

    context.font = `${captionSize}px ${tokens.fontSans}`;
    // The miss column and the one column gap before it, as the SVG's grid (spec Q-047, H4c).
    const missWidth = Math.max(context.measureText(data.labelMiss ?? "").width, MissMarkPx) + columnGap;
    // The stack's own y-title column (spec Q-025, DEC-190).
    const { lines: [stackLines], plot } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const stackGutter = Math.min(titleLine * lines + 2 * columnGap, chart / 2);
        const stackWidth = Math.max(0, chart - stackGutter - missWidth);
        const stackHeight = Math.max(stackWidth / 2, StackRows * MinRowPx);
        const plot = { x: stackGutter, y: PadTop + (StackCaptionRowRem + StackCaptionGapRem) * rem, w: stackWidth, h: stackHeight };
        return { plot, titles: [titleSpans(data.axisY, plot.h, tickSpan)] };
    });

    // Each small plot's gutter from its y label texts, added ends included (labelColumnPx in
    // measureSmallPair; spec Q-045, A1).
    const yEnds = intervalsYEnds(frame);
    const { secondPlot, thirdPlot, height, yTitles } = measureSmallPair(
        context,
        chart,
        fonts,
        plot.y + plot.h + under + chartGap,
        yEnds.coverage.texts,
        yEnds.bias.texts,
        l[IntervalsLayout.CoveragePlotHeightIndex],
        l[IntervalsLayout.BiasPlotHeightIndex],
        SmallHeadingMarginRem * rem,
        SmallHeadingMarginRem * rem,
        data.coverageAxisY,
        data.biasAxisY);

    return {
        compact: false,
        width,
        height,
        plot,
        secondPlot,
        thirdPlot,
        scale: plot.w / ViewBoxWidth,
        fonts,
        titleLine,
        tickRow,
        captionSize,
        captionLine,
        missWidth,
        yTitles: {
            plot: yTitleColumn(context, fonts, data.axisY, plot.h + tickSpan, stackLines, 0),
            ...yTitles,
        },
    };
}

// The intervals kind's y label ticks (spec Q-017; Q-045, A1): the coverage plot's (0, 0.2 .. 1) and
// the bias plot's (round ticks over [0, 1.25 sigma^2]), each endLabels() with both ends, as drawn
// and as Lab04StageSvg's; the stack has none.
function intervalsYEnds(frame) {
    const g = frame.g;
    return {
        coverage: yEndsOf(g[IntervalsLayout.CoverageYMinIndex], g[IntervalsLayout.CoverageYMaxIndex]),
        bias: yEndsOf(g[IntervalsLayout.BiasYMinIndex], g[IntervalsLayout.BiasYMaxIndex]),
    };
}

// A small plot's y label ticks: ticks(min, max, 5) with both ends (spec Q-045, A1).
function yEndsOf(min, max) {
    return endLabels(ticks(min, max, 5), min, max, false, false);
}

// The stack's axes' label ticks (spec Q-045, A1): x the packed ticks with both ends; no y labels.
function stackEnds(xTicks, xMin, xMax) {
    return { x: endLabels(xTicks, xMin, xMax, false, false), y: { ticks: [], texts: [], low: false, high: false } };
}

function drawIntervalsFrame(context, metrics, frame, alpha, canvas) {
    const { g, l } = frame;
    const { plot, compact } = metrics;
    const xMin = g[0];
    const xMax = g[1];
    if (!(xMax > xMin) || !(plot.w > 0) || !(plot.h > 0)) {
        return;
    }

    const data = canvas.dataset;
    const stack = clampedMap(plot, xMin, xMax, 0, StackRows);
    const tolerance = (xMax - xMin) * EndTolerance;
    const xTicks = [];
    const tickAt = l[IntervalsLayout.TickOffsetIndex];
    for (let t = 0; t < l[IntervalsLayout.TickCountIndex]; t++) {
        const tick = g[tickAt + t];
        // Inside the axis: a morph draws the target's ticks on the moving range.
        if (Number.isFinite(tick) && tick >= xMin - tolerance && tick <= xMax + tolerance) {
            xTicks.push(tick);
        }
    }

    context.save();
    context.lineCap = "butt";
    context.lineJoin = "miter";
    if (!compact) {
        drawGrid(context, plot, xTicks, [], stack.X, stack.Y, [], alpha);
    }

    const pitch = plot.h / StackRows;
    const thickness = compact ? 1 : Math.min(2, Math.max(1, pitch - 0.5));
    const missed = drawStack(context, frame, stack, pitch, thickness, alpha);

    // mu: the dashed theory line across the stack, not drawn outside the (held) range.
    const mu = g[IntervalsLayout.MuIndex];
    const muX = Number.isFinite(mu) ? stack.X(mu) : NaN;
    const muInside = muX >= plot.x - 0.5 && muX <= plot.x + plot.w + 0.5;
    if (muInside) {
        strokeTheoryLine(context, metrics, [muX, plot.y, muX, plot.y + plot.h], alpha);
    }

    if (!compact) {
        const stackTitle = yTitleOf(context, metrics, "plot", data.axisY);
        const ends = stackEnds(xTicks, xMin, xMax);
        drawPlotAxes(context, metrics, stack, ends.x.ticks, ends.y.ticks, data.axisX, stackTitle.lines, alpha, stackTitle.left, ends);
        drawMissColumn(context, metrics, missed, pitch, thickness, alpha);
        drawStackCaption(context, metrics, frame, data, muInside ? muX : NaN, alpha);
        if (l[IntervalsLayout.HasCaptionIndex] === 1) {
            drawPlotText(context, metrics, plot, [data.caption], alpha);
        }
        drawCoveragePlot(context, metrics, frame, data, alpha);
        drawBiasPlot(context, metrics, frame, data, alpha);
    }

    context.restore();
}

// The stack's segments and chevrons, one path per colour; the rows that missed (a boolean per row
// slot) for the miss column.
function drawStack(context, frame, map, pitch, thickness, alpha) {
    const { g, l } = frame;
    const { plot } = map;
    const xMin = g[0];
    const xMax = g[1];
    const left = plot.x;
    const right = plot.x + plot.w;
    const at = l[IntervalsLayout.IntervalsOffsetIndex];
    const count = l[IntervalsLayout.IntervalCountIndex];
    const prefix = l[Layout.PrefixIndex];
    const arm = Math.min(ChevronMaxPx, Math.max(ChevronMinPx, pitch));
    const missed = new Array(StackRows).fill(false);
    // An open chevron with its tip at the edge, pointing out of the plot (side −1 left, +1 right).
    const chevron = (x, y, side) => {
        context.moveTo(x - side * arm, y - arm);
        context.lineTo(x, y);
        context.lineTo(x - side * arm, y + arm);
    };

    context.globalAlpha = alpha;
    context.lineWidth = thickness;
    context.setLineDash([]);
    for (const covered of [true, false]) {
        context.beginPath();
        let any = false;
        for (let i = 0; i < count; i++) {
            const k = at + IntervalsLayout.IntervalStride * i;
            const lower = g[k];
            const upper = g[k + 1];
            if ((g[k + 2] === 1) !== covered) {
                continue;
            }
            const row = prefix - 1 - g[k + 3];
            if (!(row >= 0 && row < StackRows) || Number.isNaN(lower) || Number.isNaN(upper)) {
                continue;
            }

            const slot = Math.floor(row);
            if (!covered) {
                missed[slot] = true;
            }
            const y = plot.y + (slot + 0.5) * pitch;
            any = true;
            if (upper < xMin) {
                chevron(left, y, -1);
                continue;
            }
            if (lower > xMax) {
                chevron(right, y, 1);
                continue;
            }
            context.moveTo(map.X(Math.max(lower, xMin)), y);
            context.lineTo(map.X(Math.min(upper, xMax)), y);
            if (lower < xMin) {
                chevron(left, y, -1);
            }
            if (upper > xMax) {
                chevron(right, y, 1);
            }
        }
        if (any) {
            context.strokeStyle = covered ? tokens.positive : tokens.negative;
            context.stroke();
        }
    }
    return missed;
}

// The miss column right of the stack plot (outside its viewBox): a MissMarkPx wide negative mark,
// the row's thickness, at each missed row's centre; adjacent marks join into one.
function drawMissColumn(context, metrics, missed, pitch, thickness, alpha) {
    const { plot, missWidth } = metrics;
    const columnGap = ColumnGapRem * tokens.rootPx;
    const centre = plot.x + plot.w + columnGap + (missWidth - columnGap) / 2;
    context.globalAlpha = alpha;
    context.fillStyle = tokens.negative;
    let row = 0;
    while (row < StackRows) {
        if (!missed[row]) {
            row++;
            continue;
        }
        const first = row;
        while (row < StackRows && missed[row]) {
            row++;
        }
        const top = plot.y + (first + 0.5) * pitch - thickness / 2;
        const bottom = plot.y + (row - 0.5) * pitch + thickness / 2;
        context.fillRect(centre - MissMarkPx / 2, top, MissMarkPx, bottom - top);
    }
}

// The caption row above the stack plot, at the chart caption size in text-muted (DEC-92): the
// subset note at the plot's left (only above 100 completed), "μ" centred above the mu line (to
// the right of the line where it would overlap the note, the note keeping its place), "miss"
// centred above the miss column.
function drawStackCaption(context, metrics, frame, data, muX, alpha) {
    const { plot, captionSize, missWidth } = metrics;
    const { l } = frame;
    const rem = tokens.rootPx;
    const columnGap = ColumnGapRem * rem;
    const y = plot.y - (StackCaptionGapRem + StackCaptionRowRem / 2) * rem;
    const prefix = l[Layout.PrefixIndex];
    context.globalAlpha = alpha;
    context.fillStyle = tokens.textMuted;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    context.textBaseline = "middle";

    let noteRight = -Infinity;
    if (l[IntervalsLayout.HasCaptionIndex] !== 1 && prefix > StackRows && data.subsetNote) {
        const note = data.subsetNote.replace("{0}", plainProse(prefix));
        context.textAlign = "start";
        context.fillText(note, plot.x, y);
        noteRight = plot.x + context.measureText(note).width;
    }

    const muLabel = data.labelMu;
    if (muLabel && Number.isFinite(muX)) {
        const half = context.measureText(muLabel).width / 2;
        if (muX - half < noteRight + columnGap && muX + half > plot.x - columnGap) {
            context.textAlign = "start";
            context.fillText(muLabel, Math.max(muX + columnGap / 2, noteRight + columnGap), y);
        } else {
            context.textAlign = "center";
            context.fillText(muLabel, Math.min(Math.max(muX, half + 2), metrics.width - half - 2), y);
        }
    }

    if (data.labelMiss) {
        context.textAlign = "center";
        context.fillText(data.labelMiss, plot.x + plot.w + columnGap + (missWidth - columnGap) / 2, y);
    }
    context.textBaseline = "alphabetic";
}

// A small plot's x range: [1, R], widened to [1, 2] for R = 1 so the single replicate maps.
function replicateRange(xMin, xMax) {
    return xMax > xMin ? xMax : xMin + 1;
}

// A small plot's x ticks: LAB02's linear ticks over [1, R]; the single tick 1 for R = 1.
function replicateTicks(xMin, xMax) {
    return xMax > xMin ? ticks(xMin, xMax, 8, 1) : Number.isFinite(xMin) ? [xMin] : [];
}

// A small plot's label ticks (spec Q-045, A1, L4d): x the replicate ticks with both ends of
// [1, R], counts; y the grid ticks with both ends.
function smallPlotEnds(xTicks, xMin, xMax, yEnds) {
    return { x: endLabels(xTicks, xMin, xMax, false, true), y: yEnds };
}

// A running series packed at g[at + i] for r = i + 1 (i < count), solid in the empirical role at
// width, clipped to the plot and, under a grow, to the reveal (right).
function strokeSeries(context, metrics, g, at, count, map, width, right, alpha, glowing) {
    if (count < 1) {
        return;
    }
    const { plot } = map;
    context.save();
    context.beginPath();
    context.rect(plot.x - PlotClipPx, plot.y - PlotClipPx, right - plot.x + PlotClipPx, plot.h + 2 * PlotClipPx);
    context.clip();
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.empirical;
    context.lineWidth = width;
    context.setLineDash([]);
    context.lineJoin = "round";
    const glow_ = glowing && glow(context, metrics, tokens.empirical, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.beginPath();
    let open = false;
    for (let i = 0; i < count; i++) {
        const value = g[at + i];
        if (!Number.isFinite(value)) {
            open = false;
            continue;
        }
        const x = map.X(i + 1);
        const y = map.Y(value);
        if (open) {
            context.lineTo(x, y);
        } else {
            context.moveTo(x, y);
            open = true;
        }
    }
    if (count === 1 && open) {
        // One replicate: a dot's worth of line, so the point shows.
        const x = map.X(1);
        const y = map.Y(g[at]);
        context.lineTo(x + width, y);
    }
    context.stroke();
    if (glow_) {
        noGlow(context);
    }
    context.restore();
}

// The reveal edge of a small plot under a grow (the target's series from the old prefix to the
// new one), or the plot's inflated right edge.
function revealRight(frame, map) {
    const { plot } = map;
    let right = plot.x + plot.w + PlotClipPx;
    const grow = frame.grow;
    if (grow) {
        const fromK = grow.fromPrefix;
        const toK = frame.l[Layout.PrefixIndex];
        if (toK > fromK && fromK > 0) {
            const fromX = map.X(fromK);
            right = Math.min(right, fromX + (map.X(toK) - fromX) * grow.e + PlotClipPx);
        }
    }
    return right;
}

// Running coverage (DEC-86): the band c ± 1.96 sqrt(c (1 − c) / r) clipped to [0, 1], the dashed
// c line, under naive z the 1px nominal 1 − α in text-muted labelled at its right end, the
// running coverage 2px solid from r = 1.
function drawCoveragePlot(context, metrics, frame, data, alpha) {
    const plot = metrics.secondPlot;
    const { g, l } = frame;
    const xMin = g[IntervalsLayout.CoverageXMinIndex];
    const xMax = g[IntervalsLayout.CoverageXMaxIndex];
    const yMin = g[IntervalsLayout.CoverageYMinIndex];
    const yMax = g[IntervalsLayout.CoverageYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !Number.isFinite(xMin) || !(yMax > yMin)) {
        return;
    }

    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, replicateRange(xMin, xMax), yMin, yMax);
    const xTicks = replicateTicks(xMin, xMax);
    const yTicks = ticks(yMin, yMax, 5);
    const ends = smallPlotEnds(xTicks, xMin, xMax, yEndsOf(yMin, yMax));
    drawHeading(context, metrics, { left: plot.left, y: plot.y - SmallHeadingMarginRem * tokens.rootPx }, data.coverageHeading, alpha);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    const c = g[IntervalsLayout.TheoreticalCoverageIndex];
    const bandCount = l[IntervalsLayout.BandCountIndex];
    const bandAt = l[IntervalsLayout.BandOffsetIndex];
    if (Number.isFinite(c) && bandCount > 0) {
        const xs = new Array(bandCount);
        const centres = new Array(bandCount).fill(c);
        const halves = new Array(bandCount);
        for (let i = 0; i < bandCount; i++) {
            xs[i] = i + 1;
            halves[i] = g[bandAt + i];
        }
        paintBand(context, map, xs, centres, halves, alpha);
    }
    if (Number.isFinite(c)) {
        strokeLevel(context, plotMetrics, map, c, tokens.theory, tokens.strokeLine, [8, 5], "butt", alpha, true);
    }

    const nominal = g[IntervalsLayout.NominalIndex];
    const naive = l[IntervalsLayout.MethodIndex] === MethodZ && Number.isFinite(nominal);
    if (naive) {
        strokeLevel(context, plotMetrics, map, nominal, tokens.textMuted, 1, [], "butt", alpha, false);
    }

    strokeSeries(context, plotMetrics, g, l[IntervalsLayout.CoverageOffsetIndex], l[IntervalsLayout.SeriesCountIndex],
        map, tokens.strokeLine, revealRight(frame, map), alpha, true);
    const yTitle = yTitleOf(context, metrics, "secondPlot", data.coverageAxisY);
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.coverageAxisX, yTitle.lines, alpha, yTitle.left, ends);
    if (naive) {
        drawEndLabels(context, metrics, map, [{ text: data.labelNominal, y: nominal, color: tokens.textMuted }], alpha);
    }
}

// Estimator bias (DEC-86): σ² dashed and (n − 1)σ²/n dotted in the theory role, the running means
// of s²ₙ₋₁ 2px and s²ₙ 1px solid in the empirical role (a value above 1.25σ² leaves the plot), each
// labelled at its right end in text-muted, as the SVG is - the theory lines at their value, the
// series at their last point.
function drawBiasPlot(context, metrics, frame, data, alpha) {
    const plot = metrics.thirdPlot;
    const { g, l } = frame;
    const xMin = g[IntervalsLayout.BiasXMinIndex];
    const xMax = g[IntervalsLayout.BiasXMaxIndex];
    const yMin = g[IntervalsLayout.BiasYMinIndex];
    const yMax = g[IntervalsLayout.BiasYMaxIndex];
    if (!plot || !(plot.w > 0) || !(plot.h > 0) || !Number.isFinite(xMin) || !(yMax > yMin)) {
        return;
    }

    const plotMetrics = { ...metrics, scale: plot.w / ViewBoxWidth };
    const map = clampedMap(plot, xMin, replicateRange(xMin, xMax), yMin, yMax);
    const xTicks = replicateTicks(xMin, xMax);
    const yTicks = ticks(yMin, yMax, 5);
    const ends = smallPlotEnds(xTicks, xMin, xMax, yEndsOf(yMin, yMax));
    drawHeading(context, metrics, { left: plot.left, y: plot.y - SmallHeadingMarginRem * tokens.rootPx }, data.biasHeading, alpha);
    drawGrid(context, plot, xTicks, yTicks, map.X, map.Y, [], alpha);

    const sigmaSquared = g[IntervalsLayout.SigmaSquaredIndex];
    const biasedTarget = g[IntervalsLayout.BiasedTargetIndex];
    if (Number.isFinite(sigmaSquared)) {
        strokeLevel(context, plotMetrics, map, sigmaSquared, tokens.theory, tokens.strokeLine, [8, 5], "butt", alpha, true);
    }
    if (Number.isFinite(biasedTarget)) {
        strokeLevel(context, plotMetrics, map, biasedTarget, tokens.theory, tokens.strokeLine, [0, 5], "round", alpha, true);
    }

    const points = l[IntervalsLayout.SeriesCountIndex];
    const unbiasedAt = l[IntervalsLayout.UnbiasedOffsetIndex];
    const biasedAt = l[IntervalsLayout.BiasedOffsetIndex];
    const right = revealRight(frame, map);
    strokeSeries(context, plotMetrics, g, biasedAt, points, map, 1, right, alpha, false);
    strokeSeries(context, plotMetrics, g, unbiasedAt, points, map, tokens.strokeLine, right, alpha, true);
    const yTitle = yTitleOf(context, metrics, "thirdPlot", data.biasAxisY);
    drawPlotAxes(context, plotMetrics, map, ends.x.ticks, ends.y.ticks, data.biasAxisX, yTitle.lines, alpha, yTitle.left, ends);

    const last = points > 0 ? points - 1 : -1;
    drawEndLabels(context, metrics, map, [
        { text: data.labelUnbiased, y: last >= 0 ? g[unbiasedAt + last] : NaN, color: tokens.textMuted },
        { text: data.labelBiased, y: last >= 0 ? g[biasedAt + last] : NaN, color: tokens.textMuted },
        { text: data.labelSigmaSquared, y: sigmaSquared, color: tokens.textMuted },
        { text: data.labelBiasedTarget, y: biasedTarget, color: tokens.textMuted },
    ], alpha);
}

export default {
    kinds: [KindIntervals],
    sameShape: sameShapeIntervals,
    between: betweenIntervals,
    measure: measureIntervals,
    draw: drawIntervalsFrame,
};
