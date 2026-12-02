// The lab stage module's core (spec Q-041): what every chart kind shares - the stage registry,
// the one requestAnimationFrame loop, the observers and key listeners, the readout explanations,
// the tablet drawer's dismissal, the tokens, the tweens' shared part, painting, the y titles, the
// tag, glow and ticks, the shared numbers and the layout header - and the kind registry, which the
// entry (../lab-stage.js) fills with one kinds/*.js module per chart kind; every per-kind dispatch
// asks it. Core imports no kind; a kind imports only this file. The exports and the bridge:
// ../lab-stage.js.

const { getAssemblyExports } = await globalThis.getDotnetRuntime(0);
const assemblyExports = await getAssemblyExports("Kmg.Lumini.Quant.Web.dll");
const bridge = assemblyExports.Kmg.Lumini.Quant.Web.Labs.LabStageBridge;

// ---------------------------------------------------------------------------------------------
// Shared numbers. Kept in step with the C# enums named.

// StageStartFlags.
const Keyboard = 1;
const Compact = 2;
const WhenVisible = 4;

// StageEnvironment.
const EnvReducedMotion = 1;
const EnvCanHover = 2;
const EnvHalfVisible = 4;

// Transition.
const TransitionNone = 0;
export const TransitionMorph = 1;
const TransitionCrossFade = 2;
const TransitionGrow = 3;

// Transition lengths (spec Q-006: 200 ms morph and grow, ease-out cubic; 250 ms cross-fade).
const MorphMs = 200;
const CrossFadeMs = 250;
const GrowMs = 200;

// The stage tag's fade-in when --quant-duration-ui is absent (spec Q-009: the UI motion token).
const TagFadeMs = 180;

// TagKind (layout [10]).
const TagNone = 0;
const TagPreview = 1;
const TagUpdating = 2;

// The heatmap ramp's stops when the --quant-heat-* tokens are absent (spec Q-038, DEC-352): the
// light theme's viridis, low to high.
const HeatFallbacks = Object.freeze([
    "#440154", "#472D7B", "#3B528B", "#2C728E", "#21918C", "#28AE80", "#5EC962", "#ADDC30", "#FDE725",
]);

// ---------------------------------------------------------------------------------------------
// The packing of draw(stageId, geometry: Float64 MemoryView, layout: Int32 MemoryView, ...),
// layout version 18 (spec Q-011, Q-014, Q-017, Q-020, Q-022, Q-024, Q-029, Q-031, Q-035, Q-036, Q-038, Q-040, Q-064, Q-066, Q-069, Q-070, Stage module). The shared header
// mirrors Labs/StageLayout.cs and sits at the same indices for every kind; the other entries are the
// kind's own. A change there changes StageLayout.Version and this module in the same commit.
//
// layout (Int32Array), LayoutLength = 24 entries for every kind:
//   [0] Version              = 18                                              shared
//   [1] Kind                 0 continuous, 1 discrete (LAB01), 2 paths (LAB02), 3 means (LAB03),
//                            4 intervals (LAB04), 5 tests (LAB05), 6 walks (LAB06),
//                            7 Monte Carlo (LAB07), 8 Brownian (LAB08), 9 CAPM (LAB09),
//                            10 option value, 11 Monte Carlo pricing, 12 hedge (LAB10),
//                            13 local volatility (LAB11), 14 Fourier (LAB12),
//                            15 joint (LAB13), 16 regression (LAB14),
//                            17 smile, 18 Heston paths (LAB15)                 shared
//   [6] Progress             k, observations shown                             shared
//   [10] TagKind             the stage tag (spec Q-009): 0 none, 1 preview, 2 updating
//                                                                              shared
//   [11] Prefix              N, the observations the drawing covers (= k unless provisional)
//                                                                              shared
//   [2]..[5], [7]..[9], [12]..[23]   the kind's own entries
// The tag entries are drawn by drawTag(), with the frame they come with, whatever the kind.
//
// LAB01's kinds (continuous, discrete), mirroring the table in Labs/Lab01/Lab01ChartModel.cs;
// [12]..[23] are 0:
//   [2] YAxis                0 density, 1 frequency, 2 probability mass
//   [3] BarCount             B
//   [4] OverlayCount         P  (pdf points, or pmf markers)
//   [5] RecentCount          R  (0..60)
//   [7] BarsOffset           index of the first bar in geometry   (= GeometryHeaderLength)
//   [8] OverlayOffset        index of the first overlay point     (= BarsOffset + 3B)
//   [9] RecentOffset         index of the first recent value      (= OverlayOffset + 2P)
//
// geometry (Float64Array), RecentOffset + R entries, all in data units:
//   [0] XMin   [1] XMax   [2] YMin (always 0)   [3] YMax         (GeometryHeaderLength = 4)
//   BarsOffset    + 3i + 0..2 : bar i     x0, x1, height          (i = 0..B-1, left to right)
//   OverlayOffset + 2j + 0..1 : point j   x, y                    (j = 0..P-1, left to right)
//   RecentOffset  + r         : recent r  observation value       (r = 0..R-1, oldest first;
//                                                                  the newest is last)
//
// The paths kind (LAB02), mirroring the table in Labs/Lab02/Lab02ChartModel.cs (spec Q-011):
//   [2] PathCount            M, the sequences (every one drawn)
//   [3] PointsPerPath        P, points of each running-means path (0 = no paths)
//   [4] HighlightIndex       the highlighted path (sequence 1)
//   [5] XAxis                the Running means x axis: 0 log, 1 linear
//   [7] Observations         n: with [5] the grid's identity (sameShape)
//   [8] HasLine              1 when E[X] is drawn
//   [9] HasBand              1 when the band is drawn
//   [12] GridCount           G        [13] GridOffset   [14] YOffset   [15] BandOffset
//   [16] ErrorPlotHeight     the Error plot's height in viewBox units (width 800)
//   [17] ErrorMessage        0 none, 1 every error is 0, 2 undefined (Cauchy)
//   [18] ErrorGridCount      G_log    [19] ErrorGridOffset   [20] ErrorYOffset
//   [21] ErrorPointsPerPath  P_e
//   [22] HasCaption          1 for the DEC-54 above-level model (no paths, a caption per chart)
//   [5] is 1 whenever n = 1; [21] is 0 at n = 1 (spec Q-027 rule 8)
// geometry, in data units:
//   [0] XMin [1] XMax [2] YMin [3] YMax  [4] ErrorXMin [5] ErrorXMax [6] ErrorYMin [7] ErrorYMax
//   [8] E[X]  [9] σ (NaN under Cauchy)                              (GeometryHeaderLength = 10)
//   GridOffset + i: k of grid point i; YOffset + j*P + i: running mean of path j at point i;
//   BandOffset + i: band half-width at grid point i (HasBand only); the Error grid and running
//   means at ErrorGridOffset / ErrorYOffset (the shared blocks under x = Log).
// A path's point i sits at k = grid[i] for i < P - 1 and at k = Prefix for i = P - 1 (the same
// for the Error paths over their grid). An Error point is |y - E[X]|, a gap at exactly 0; the
// reference line is σ/√k.
//
// The means kind (LAB03, spec Q-014), mirroring the table in Labs/StageLayout.cs. LAB01's
// meaning for [2] YAxis (always 0, density), [3] BarCount, [4] OverlayCount, [7] BarsOffset and
// [8] OverlayOffset; [5] and [9] are 0 (no sample strip). Then:
//   [12] SourceKind          0 pdf curve, 1 pmf markers
//   [13] SourcePointCount    S        [14] SourceOffset
//   [15] SourcePlotHeight    the Source plot's height in viewBox units (width 800)
//   [16] Show                0 Z, 1 raw means
//   [17] HasCaption          1 for the DEC-54 above-level model (no bars, a caption)
//   [18] Observations        n        [19] TickCount   T        [20] TickOffset
// geometry, in data units:
//   [0] XMin [1] XMax [2] YMin [3] YMax  the histogram's ranges
//   [4] SourceXMin [5] SourceXMax [6] SourceYMin [7] SourceYMax          (GeometryHeaderLength = 8)
//   BarsOffset + 3i: bar i x0, x1, height; OverlayOffset + 2j: point j x, y (as LAB01's);
//   SourceOffset + 2s: Source point s x, y; SourceOffset + 2S: mu, the Source chart's mean marker;
//   TickOffset + t: the histogram's x tick t (rule 6: the SVG and the module draw the same ticks).
//
// The intervals kind (LAB04, spec Q-017), mirroring the table in Labs/StageLayout.cs; its own
// entries throughout:
//   [2] IntervalCount        I (0..100)   [3] SeriesCount   P (= Prefix)
//   [4] BandCount            B (= R)      [5] Replicates    R
//   [7] IntervalsOffset      [8] CoverageOffset   [9] BandOffset
//   [12] UnbiasedOffset      [13] BiasedOffset
//   [14] CoveragePlotHeight  [15] BiasPlotHeight  each small plot's height in viewBox units,
//                            relative to its own width (800)
//   [16] HasCaption          1 for the DEC-54 above-level model
//   [17] Observations        n        [18] TickCount   T        [19] TickOffset
//   [20] Method              0 t, 1 z         [21]..[23] 0
// geometry, in data units:
//   [0] XMin [1] XMax [2] YMin (0) [3] YMax (100, rows) [4] mu                 the stack
//   [5] XMin (1) [6] XMax (R) [7] YMin (0) [8] YMax (1) [9] c                  the coverage plot
//   [10] XMin (1) [11] XMax (R) [12] YMin (0) [13] YMax (1.25 sigma^2) [14] sigma^2
//   [15] (n - 1) sigma^2 / n                                                   the bias plot
//   [16] the nominal 1 - alpha (read only under z)                (GeometryHeaderLength = 17)
//   IntervalsOffset + 4i: interval i Lower, Upper, Covered (0/1), Replicate (oldest first; drawn
//   on row Prefix - 1 - Replicate, so the newest is at the top); CoverageOffset + i,
//   UnbiasedOffset + i, BiasedOffset + i: the running coverage, mean s^2_(n-1) and mean s^2_n at
//   r = i + 1 (i = 0..P-1); BandOffset + i: 1.96 sqrt(c (1 - c) / (i + 1)) (i = 0..R-1);
//   TickOffset + t: the stack's x tick t.
//
// The tests kind (LAB05, spec Q-020), mirroring the table in Labs/StageLayout.cs; its own
// entries throughout (every real value is in the geometry):
//   [2] BarCount             40           [3] TileCount     T (0..100, complete tiles shown)
//   [4] CompleteBlocks       k            [5] Replicates    R
//   [7] BarsOffset           [8] CurvesOffset (H0 then true, C points each)   [9] PowerOffset
//   [12] TilesOffset
//   [13] PowerPlotHeight     [14] FamiliesPlotHeight  each small plot's height in viewBox units,
//                            relative to its own width (800)
//   [15] HasCaption          1 for the DEC-54 above-level model
//   [16] Below               [17] Above   the tests beyond the Z axis on each side
//   [18] TickCount           [19] TickOffset
//   [20] CurvePointCount     C (401)      [21] PowerPointCount  Q (401)
//   [22] FamilySize          m
//   [23] Flags               bit 0 NullTrue, bit 1 LatestRejected, bit 2 NoData
// HasLatest = Prefix > 0, the trailing tile = Prefix > k m and the family caption from k, R and m,
// each only when NoData is clear.
// geometry, in data units:
//   [0] ZMin [1] ZMax [2] YMin (0) [3] YMax [4] c [5] Delta [6] LatestZ       the histogram
//   [7] MuMin [8] MuMax [9] YMin (0) [10] YMax (1) [11] mu0 [12] mu [13] Power
//   [14] RejectionRate                                                        the power plot
//   [15] alpha [16] FamilyRate [17] ExpectedFamilyRate [18] p    (GeometryHeaderLength = 19)
//   BarsOffset + 3i: bar i x0, x1, density (i = 0..39); CurvesOffset + 2j: H0 point j x, y, then
//   CurvesOffset + 2C + 2j: true point j; PowerOffset + 2q: power point q mu, PowerAt(mu);
//   TilesOffset + t: tile t, 1 when the family holds a rejection (oldest first); TickOffset + t:
//   the histogram's x tick t. No series and no band, so no decimation.
//
// The walks kind (LAB06, spec Q-022), mirroring the table in Labs/StageLayout.cs; its own entries
// throughout (every real value is in the geometry):
//   [2] DrawnPathCount       D = min(M, 200) (0 under NoData)
//   [3] PointsPerPath        P (0 at Prefix 0 or under NoData)
//   [4] HighlightIndex       always 0 (path 1)
//   [5] PathCount            M (the caption "Showing 200 of M paths" when M > 200)
//   [7] Steps                K            [8] GridCount   G         [9] GridOffset
//   [12] YOffset             [13] BandOffset
//   [14] BarCount            B, the position bars inside the axis
//   [15] BarsOffset          [16] MassOffset   [17] TimeOffset
//   [18] SmallPlotHeight     both small plots' height in viewBox units (400), relative to their
//                            own width (800)
//   [19] HasCaption          1 for the DEC-54 above-level model
//   [20] Below               [21] Above   the positions below / above the axis or the engine's range
//   [22] Flags               bit 0 Fair (p = 0.5), bit 1 NoData, bit 2 TimeEmpty (Prefix 0)
//   [23] 0
// geometry, in data units:
//   [0] XMin (0) [1] XMax (K) [2] YMin [3] YMax                                the paths chart
//   [4] XMin (= YMin) [5] XMax (= YMax) [6] YMin (0) [7] YMax                  the position chart
//   [8] YMin (0) [9] YMax                                                      the time chart
//   [10] the mean slope 2p - 1 [11] the mean at the prefix   (GeometryHeaderLength = 12)
//   GridOffset + i: grid point k_i (i = 0..G-1); YOffset + j*P + i: path j's position at point i
//   (point i at grid[i] for i < P - 1 and at Prefix for i = P - 1, as the paths kind);
//   BandOffset + i: 2 sqrt(4 k_i p (1 - p)) (i = 0..G-1); BarsOffset + 2b: bar b S, empirical
//   mass; MassOffset + b: bar b's pmf value (b = 0..B-1); TimeOffset + t: time bin t's density
//   (t = 0..19). No ticks are packed: the module computes round ticks as for the paths kind.
//
// The Monte Carlo kind (LAB07, spec Q-024), mirroring the table in Labs/StageLayout.cs; its own
// entries throughout (every real value is in the geometry):
//   [2] DotCount             D = min(Prefix, 20 000), the main run's points drawn as dots
//   [3] RasterSize           G, 100 when Prefix > 20 000 (under either estimator), else 0
//   [4] TraceCount           P, the convergence trace's grid points (at most 1 600)
//   [5] Replicates           R
//   [7] DotsOffset           [8] RasterOffset   [9] TraceOffset   [12] BarsOffset
//   [13] ConvergencePlotHeight  [14] SpreadPlotHeight   both 400 viewBox units, relative to their
//                            own width (800)
//   [15] HasCaption          1 for the DEC-54 above-level model
//   [16] Below               [17] Above   the replicates left / right of the spread axis
//   [18] TickCount           [19] TickOffset   the spread's x ticks
//   [20] CurvePointCount     C (401), the spread curve's and the band's points
//   [21] CurveOffset         [22] BandOffset
//   [23] Flags               bit 0 HasMainMarker, bit 1 HasSpread (R >= 2 and Prefix >= 1; the
//                            bars and Below/Above only, never the curve), bit 2 NoData, bit 3
//                            MeanValue (the estimator)
// geometry, in data units:
//   [0] pi [1] the main run's pi-hat (0 at Prefix 0) [2] ConvergenceYMin (0)
//   [3] ConvergenceYMax (4) [4] ConvergenceXMax (the held or current max(N, 10)) [5] SpreadXMin
//   [6] SpreadXMax (the hit-or-miss scale under either estimator, inside [0, 4]) [7] SpreadYMax [8] VariancePerPoint (selected) [9] SpreadScale
//   [10] RasterMaxCount (the largest cell total, 0 when none) [11] the band's z (1.96)
//   [12] RasterAlpha (1 under hit or miss, 0 under mean value) [13] N   (GeometryHeaderLength = 14)
//   DotsOffset + 3d: dot d x (U1), y (U2, or sqrt(1 - U1^2) under mean value), hit 0/1 (d =
//   0..D-1, oldest first); RasterOffset + 2c: cell c hits, misses (c = 0..G^2-1, row-major from the
//   top-left); TraceOffset + 2p: point p k, RunningEstimate(k) (p = 0..P-1); BarsOffset + 3b: bar
//   b x0, x1, density (b = 0..39); CurveOffset + 2j: the spread curve's point j x, y; BandOffset +
//   2j: the band's point j k, 1.96 sqrt(v / k) on a log grid from 1 to ConvergenceXMax (j =
//   0..C-1); TickOffset + t: the spread's x tick t (ascending).
//
// The Brownian kind (LAB08, spec Q-029), mirroring the table in Labs/StageLayout.cs; its own
// entries throughout (every real value is in the geometry; DEC-217):
//   [2] DrawnPathCount       D = min(M, 200) (0 under NoData)
//   [3] PointsPerPath        P (0 at Prefix 0 or under NoData)
//   [4] HighlightIndex       always 0 (path 1)
//   [5] PathCount            M (the caption "Showing 200 of M paths" when M > 200)
//   [7] Steps                K            [8] GridCount   G         [9] GridOffset
//   [12] SumsOffset          [13] BandOffset   [14] PriceBarsOffset   [15] PriceCurveOffset
//   [16] IncrementBarsOffset [17] MomentsOffset   (both 0 when the increments are off)
//   [18] SmallPlotHeight     both small plots' height in viewBox units (400, 0 when the increments
//                            are off), relative to their own width (800)
//   [19] PriceBelow          [20] PriceAbove       the prices beyond the distribution's axis
//   [21] IncrementBelow      [22] IncrementAbove   the increments beyond [-4, 4]
//   [23] Flags               bit 0 NoData, bit 1 StepZero, bit 2 Gbm, bit 3 GbmUndefined,
//                            bit 4 Increments, bit 5 ZeroInRange, bit 6 HasCaption
// geometry, in data units:
//   [0] XMin (0) [1] XMax (the axis horizon, held during a drag) [2] YMin [3] YMax   the paths chart
//   (YMin..YMax is also the distribution's x range) [4] S0 [5] nu [6] sigma_abs [7] sigma_g [8] mu
//   (sigma_g and mu 0 when the GBM volatility is undefined) [9] T, the model horizon
//   [10] PriceYMax [11] IncrementYMax                           (GeometryHeaderLength = 12)
//   GridOffset + i: grid step k_i (i = 0..G-1); SumsOffset + j*P + i: path j's sum B at point i
//   (point i at grid[i] for i < P - 1 and at Prefix for i = P - 1, as the walks kind); BandOffset
//   + i: 2 sigma_abs sqrt(t_i) (i = 0..G-1); PriceBarsOffset + 3b: bar b x0, x1, density (b =
//   0..39; density 0 for a bar wholly outside the axis); PriceCurveOffset + c: the price density at
//   YMin + c (YMax - YMin) / (C - 1) (c = 0..C-1, C = 241); IncrementBarsOffset + b: the density of
//   increment bin b on [-4 + 0.2 b, -4 + 0.2 (b + 1)] (b = 0..39); MomentsOffset + 2i: point i's
//   mean B and variance B (NaN = a gap). The module computes scale = sqrt(T / K), t = k T / K,
//   W = scale B, S = S0 + nu t + sigma_abs W and, under Gbm, the twin S0 exp((mu - sigma_g^2 / 2) t
//   + sigma_g W), skipping points that are not finite; the moments of W are the packed moments times
//   scale (mean) and scale^2 (variance).
//
// The CAPM kind (LAB09, spec Q-031): its table, mirroring Labs/StageLayout.cs, is in
// kinds/capm.js, the module that reads it. The option value and Monte Carlo pricing kinds (LAB10,
// spec Q-035): theirs are in kinds/option-value.js and kinds/monte-carlo-pricing.js. The hedge kind
// (LAB10, spec Q-036): its table is in kinds/hedge.js. The local volatility kind (LAB11, spec Q-038):
// its table is in kinds/local-volatility.js. The Fourier kind (LAB12, spec Q-040): its table is in
// kinds/fourier.js. The joint kind (LAB13, spec Q-064): its table is in kinds/joint.js. The
// regression kind (LAB14, spec Q-066): its table is in kinds/regression.js. The smile kind (LAB15,
// spec Q-069): its table is in kinds/smile.js. The Heston paths kind (LAB15, spec Q-070): its
// table is in kinds/heston-paths.js.
// ---------------------------------------------------------------------------------------------
export const Layout = Object.freeze({
    Version: 18,
    Length: 24,
    VersionIndex: 0,
    KindIndex: 1,
    ProgressIndex: 6,
    TagKindIndex: 10,
    PrefixIndex: 11,
});

// Kind (layout [1]).
export const KindContinuous = 0;
export const KindDiscrete = 1;
export const KindPaths = 2;
export const KindMeans = 3;
export const KindIntervals = 4;
export const KindTests = 5;
export const KindWalks = 6;
export const KindMonteCarlo = 7;
export const KindBrownian = 8;
export const KindCapm = 9;
export const KindOptionValue = 10;
export const KindMonteCarloPricing = 11;
export const KindHedge = 12;
export const KindLocalVolatility = 13;
export const KindFourier = 14;
export const KindJoint = 15;
export const KindRegression = 16;
export const KindSmile = 17;
export const KindHestonPaths = 18;

// LAB01's own entries (kinds continuous and discrete).
export const Lab01Layout = Object.freeze({
    YAxisIndex: 2,
    BarCountIndex: 3,
    OverlayCountIndex: 4,
    RecentCountIndex: 5,
    BarsOffsetIndex: 7,
    OverlayOffsetIndex: 8,
    RecentOffsetIndex: 9,
    GeometryHeaderLength: 4,
    BarStride: 3,
    PointStride: 2,
});

// The paths kind's own entries (LAB02).
export const PathsLayout = Object.freeze({
    PathCountIndex: 2,
    PointsPerPathIndex: 3,
    HighlightIndexIndex: 4,
    XAxisIndex: 5,
    ObservationsIndex: 7,
    HasLineIndex: 8,
    HasBandIndex: 9,
    GridCountIndex: 12,
    GridOffsetIndex: 13,
    YOffsetIndex: 14,
    BandOffsetIndex: 15,
    ErrorPlotHeightIndex: 16,
    ErrorMessageIndex: 17,
    ErrorGridCountIndex: 18,
    ErrorGridOffsetIndex: 19,
    ErrorYOffsetIndex: 20,
    ErrorPointsPerPathIndex: 21,
    HasCaptionIndex: 22,
    MeanIndex: 8,
    SigmaIndex: 9,
    GeometryHeaderLength: 10,
});

// The means kind's own entries (LAB03) past LAB01's [2]..[4], [7], [8].
export const MeansLayout = Object.freeze({
    SourceKindIndex: 12,
    SourcePointCountIndex: 13,
    SourceOffsetIndex: 14,
    SourcePlotHeightIndex: 15,
    ShowIndex: 16,
    HasCaptionIndex: 17,
    ObservationsIndex: 18,
    TickCountIndex: 19,
    TickOffsetIndex: 20,
    GeometryHeaderLength: 8,
});

// The tests kind's own entries (LAB05).
export const TestsLayout = Object.freeze({
    BarCountIndex: 2,
    TileCountIndex: 3,
    CompleteBlocksIndex: 4,
    ReplicatesIndex: 5,
    BarsOffsetIndex: 7,
    CurvesOffsetIndex: 8,
    PowerOffsetIndex: 9,
    TilesOffsetIndex: 12,
    PowerPlotHeightIndex: 13,
    FamiliesPlotHeightIndex: 14,
    HasCaptionIndex: 15,
    BelowIndex: 16,
    AboveIndex: 17,
    TickCountIndex: 18,
    TickOffsetIndex: 19,
    CurvePointCountIndex: 20,
    PowerPointCountIndex: 21,
    FamilySizeIndex: 22,
    FlagsIndex: 23,
    ZMinIndex: 0,
    ZMaxIndex: 1,
    YMinIndex: 2,
    YMaxIndex: 3,
    CriticalValueIndex: 4,
    DeltaIndex: 5,
    LatestZIndex: 6,
    PowerXMinIndex: 7,
    PowerXMaxIndex: 8,
    PowerYMinIndex: 9,
    PowerYMaxIndex: 10,
    Mu0Index: 11,
    MuIndex: 12,
    PowerIndex: 13,
    RejectionRateIndex: 14,
    AlphaIndex: 15,
    FamilyRateIndex: 16,
    ExpectedFamilyRateIndex: 17,
    ExpectedRejectionRateIndex: 18,
    GeometryHeaderLength: 19,
    BarStride: 3,
    PointStride: 2,
});

// The stage's geometry, mirroring the table in Labs/Lab01/Lab01ChartModel.cs, so the canvas takes
// the SVG prerender's box (Labs/Lab01/Lab01StageSvg.razor). In px: 8 above the plot, 12 right of
// it. The plot and the strip in viewBox units, which scale with the plot's width:
//   plot                    x 0..800, y 0..400
//   StripHeight      = 24   the sample strip, on the plot's x scale
//   TickLength       = 6    tick marks, outside the plot
// Chart text has fixed sizes at every width, as the prerender's (DEC-42): the tick font is
// TickRem (0.75rem), the title font the --quant-text-label size. Around the plot, as the SVG's grid:
// left, the y title's line (TitleLeading x its font), ColumnGapRem, the y labels' column and
// ColumnGapRem; below, XLabelGapRem, the x labels' row (TickLeading x the tick font), the x
// title's line and StripGapRem, then the strip. Labels that do not fit are thinned (thin(),
// mirroring ChartTicks.Thin) at the canvas's own width with measured widths, never shrunk.
// The canvas takes the prerender's height at the hand-off (spec Q-047): every y-label column of
// every kind is labelColumnPx of its labels (characters x CharRem, as the SVG reserves them,
// never measured), and every SVG chart frame's pt-2 is one PadTop above that frame on the canvas -
// one per frame, so a frame of several stacked plots (LAB10's hedge price row) gets one.
export const ViewBoxWidth = 800;
export const ViewBoxHeight = 400;
export const PadTop = 8;
export const PadRight = 12;
const StripHeight = 24;
export const TickLength = 6;
const TickRem = 0.75;
export const TickLeading = 4 / 3;
export const TitleLeading = 1.4;
export const ColumnGapRem = 0.5;
export const XLabelGapRem = 0.5;
const StripGapRem = 0.25;
export const ThinGapRem = 0.5;
export const YThinGapRem = 0.25;
// A LAB01-LAB05 y title's most lines (spec Q-025, DEC-190 as amended): its column widens one title
// line per added line, from one to at most three (yTitleLines, yTitleColumns).
const YTitleMaxLines = 3;
// The stage tag: the fixed chart caption size (DEC-40/DEC-42), its pill's padding and its inset
// from the plot's top-right corner, in rem.
const TagRem = 0.8;
const TagPadXRem = 0.5;
const TagPadYRem = 0.25;
const TagInsetRem = 0.5;
// The measure pill's horizontal padding, in rem (LabMeasureBadge's px-1).
const MeasurePillPadXRem = 0.25;
// A caption row of the walks, tests and Monte Carlo kinds (LAB05-LAB07, spec Q-047, H4b), as the
// SVG's h-5 (or min-h-5) row and its mb-1 below it, in rem: at least CaptionRowRem high, its caption
// centred in it, then CaptionGapRem above what follows. A small chart's heading keeps its mb-1,
// HeadingMarginRem, between the heading row and the caption row.
export const CaptionRowRem = 1.25;
export const CaptionGapRem = 0.25;
export const HeadingMarginRem = 0.25;

// The paths kind's stage (LAB02, spec Q-011, Charts): the Running means plot (800 x 400 viewBox
// units) with its x labels' row and title under it as above, then ChartGapRem, then the Error
// plot (800 x layout [16], 200) with its own x labels' row and title. Both plots share the left
// gutter, sized by the longest y label of either chart, so their x scales line up. A compact
// stage draws the Running means plot alone, with no text. Mapped coordinates are clamped to
// MaxOverflow viewBox units past the plot (Lab02ChartModel.MaxOverflow) and the data are clipped
// to the plot (inflated by PlotClipPx, so a line on an edge keeps its width). The other
// sequences are drawn at tokens.othersAlpha of the empirical role (DEC-51, DEC-184). The means
// kind (LAB03, spec Q-014) takes the same arrangement: the histogram as the first plot, the Source
// plot (800 x layout [15]) as the second; a compact stage draws the histogram alone.
export const ChartGapRem = 1.5;

// The least height of LAB03's Source plot in rem, so the longest word of either Source y title
// fits its span; mirrors Lab03ChartModel.SourceMinPlotRem, as MinRowPx mirrors LAB04's stack
// (spec Q-025, open question 24).
const SourceMinPlotRem = 3;
const MaxOverflow = 1e5;
export const PlotClipPx = 3;

// ---------------------------------------------------------------------------------------------
// State.

/** @type {Map<number, object>} */
const stages = new Map();
let frameRequest = 0;
let frameTimestamp = undefined;
export let tokens = readTokens();

// The kind modules by kind (spec Q-041): the entry registers each kinds/*.js module once, at load,
// before any stage starts; every per-kind dispatch below asks this registry.
const kindModules = new Map();

export function registerKind(definition) {
    for (const kind of definition.kinds) {
        kindModules.set(kind, definition);
    }
}

function kindModule(kind) {
    const definition = kindModules.get(kind);
    if (!definition) {
        throw new Error(`lab-stage: no kind module for kind ${kind}`);
    }
    return definition;
}

const hoverQuery = window.matchMedia("(hover: hover)");
let canHover = hoverQuery.matches;
hoverQuery.addEventListener("change", (event) => {
    canHover = event.matches;
    for (const stage of stages.values()) {
        stage.wantsFrames = true;
    }
    schedule();
});

// The stage tag's wording: wide from 768 px (spec Q-009, rule 18).
export const wideQuery = window.matchMedia("(width >= 768px)");
wideQuery.addEventListener("change", () => {
    for (const stage of stages.values()) {
        stage.dirty = true;
    }
    schedule();
});

const rootObserver = new MutationObserver((records) => {
    let motionChanged = false;
    for (const record of records) {
        if (record.attributeName === "data-motion") {
            motionChanged = true;
        }
    }

    tokens = readTokens();
    for (const stage of stages.values()) {
        stage.dirty = true;
        if (motionChanged) {
            // C# decides from env; a running tween ends at its target under reduced motion.
            stage.wantsFrames = true;
            if (reducedMotion()) {
                stage.tween = null;
            }
        }
    }
    schedule();
});
let rootObserved = false;

// The pinned dock's height (spec Q-025, F01): the lab page's dock (.quant-lab-dock, a child of the
// stage's .quant-lab-grid) is observed by one ResizeObserver per page, which writes its border-box
// block size in px to --quant-dock-height on <html>; CSS reserves that space after the footer below
// 768 px. The grid's last stage to stop disconnects it and removes the property. Previews and home
// cards have no dock and do nothing. Null, or { grid, observer, stageIds }.
const DockHeightProperty = "--quant-dock-height";
let dock = null;

function observeDock(stage) {
    const grid = stage.box?.closest(".quant-lab-grid");
    const element = grid?.querySelector(":scope > .quant-lab-dock");
    if (!element) {
        return;
    }

    if (dock && dock.grid !== grid) {
        releaseDock(null);
    }

    if (!dock) {
        const observer = new ResizeObserver((entries) => {
            const entry = entries[entries.length - 1];
            const size = entry.borderBoxSize?.[0]?.blockSize ?? entry.target.getBoundingClientRect().height;
            document.documentElement.style.setProperty(DockHeightProperty, `${size}px`);
        });
        observer.observe(element, { box: "border-box" });
        dock = { grid, observer, stageIds: new Set() };
    }

    dock.stageIds.add(stage.id);
}

// Drops stage stageId from the dock's stages; the last one (or null, for a grid replaced by
// another) disconnects the observer and removes the property.
function releaseDock(stageId) {
    if (!dock) {
        return;
    }

    if (stageId !== null) {
        dock.stageIds.delete(stageId);
        if (dock.stageIds.size > 0) {
            return;
        }
    }

    dock.observer.disconnect();
    dock = null;
    document.documentElement.style.removeProperty(DockHeightProperty);
}

// The dock's height as last written; 0 when unset (no dock, or before its first report).
function dockHeight() {
    const value = parseFloat(document.documentElement.style.getPropertyValue(DockHeightProperty));
    return Number.isFinite(value) ? value : 0;
}

// A face that arrives after the first draw (font-display: swap) changes the canvas text metrics:
// re-read the tokens and redraw, without recomputing.
document.fonts?.addEventListener?.("loadingdone", () => {
    tokens = readTokens();
    for (const stage of stages.values()) {
        stage.dirty = true;
    }
    schedule();
});

function observeRoot(on) {
    if (on && !rootObserved) {
        rootObserver.observe(document.documentElement, { attributes: true, attributeFilter: ["data-theme", "data-motion"] });
        rootObserved = true;
    } else if (!on && rootObserved) {
        rootObserver.disconnect();
        rootObserved = false;
    }
}

function reducedMotion() {
    return document.documentElement.getAttribute("data-motion") === "reduce";
}

// The fallbacks are the stage's values before Q-008 tokenised them, so an absent token draws
// exactly as before.
function readTokens() {
    const style = getComputedStyle(document.documentElement);
    const read = (name, fallback) => style.getPropertyValue(name).trim() || fallback;
    const number = (name, fallback) => {
        const value = parseFloat(style.getPropertyValue(name).trim());
        return Number.isFinite(value) ? value : fallback;
    };
    // A CSS time in ms: "200ms" or "0.2s" (the built CSS minifies 200ms to ".2s").
    const milliseconds = (name, fallback) => {
        const match = /^(-?[\d.]+)(ms|s)$/i.exec(style.getPropertyValue(name).trim());
        const value = match ? parseFloat(match[1]) * (match[2].toLowerCase() === "s" ? 1000 : 1) : NaN;
        return Number.isFinite(value) && value >= 0 ? value : fallback;
    };
    const empirical = read("--quant-empirical", "#0E8FAE");
    return {
        empirical,
        empiricalEdge: read("--quant-empirical-edge", empirical),
        theory: read("--quant-theory", "#6D3FE0"),
        highlight: read("--quant-highlight", "#C0267A"),
        // LAB04's intervals: one that covers mu, one that misses it (spec Q-017).
        positive: read("--quant-positive", "#0F9F6E"),
        negative: read("--quant-negative", "#D63A54"),
        // LAB05's families grid: a family with no rejection, outlined (spec Q-020, DEC-118).
        controlBoundary: read("--quant-control-boundary", "#7C8799"),
        text:read("--quant-text", "#0B1220"),
        textMuted: read("--quant-text-muted", "#5A667A"),
        border: read("--quant-border", "rgba(11, 18, 32, 0.10)"),
        // The stage tag: warning text on a surface pill.
        surface: read("--quant-surface", "#FFFFFF"),
        warning: read("--quant-warning", "#97641A"),
        // FIN-03's P and Q pills (spec Q-042, DEC-296): the light theme's final values.
        measureP: read("--quant-measure-p", "#0D6C65"),
        measureQ: read("--quant-measure-q", "#B3520F"),
        // LAB11's heatmap ramp (spec Q-038, DEC-352): the nine stops low to high; the light
        // theme's values.
        heat: HeatFallbacks.map((fallback, i) => read(`--quant-heat-${i + 1}`, fallback)),
        fontSans: read("--quant-font-sans", read("--font-sans", "system-ui, sans-serif")),
        fontMono: read("--quant-font-mono", read("--font-mono", "ui-monospace, monospace")),
        // The root font size in px (rem), and the axis titles' size in rem (--quant-text-label).
        rootPx: parseFloat(getComputedStyle(document.documentElement).fontSize) || 16,
        titleRem: number("--quant-text-label", 0.875),
        // The chart caption size in rem (LAB02's Error messages and the DEC-54 caption).
        captionRem: number("--quant-text-caption", TagRem),
        // The band's fill: alpha of the theory role (DEC-51: 0.12 light, 0.14 dark).
        bandFillAlpha: number("--quant-band-fill-alpha", 0.12),
        // LAB02's other sequences: alpha of the empirical role (DEC-184: 1 light, 0.5 dark).
        othersAlpha: number("--quant-others-alpha", 0.45),
        // LAB08's other GBM twins: alpha of the text-muted role (spec Q-029, DEC-218, by DEC-184's
        // rule); full colour when the token is absent.
        twinsAlpha: number("--quant-twins-alpha", 1),
        // Glow: px of blur and alpha of the role colour; 0 draws none (the light theme).
        glowLineBlur: number("--quant-glow-line-blur", 0),
        glowLineAlpha: number("--quant-glow-line-alpha", 0),
        glowMarkerBlur: number("--quant-glow-marker-blur", 0),
        glowMarkerAlpha: number("--quant-glow-marker-alpha", 0),
        glowBarEdge: number("--quant-glow-bar-edge", 0),
        // Stroke widths, px.
        strokeLine: number("--quant-stroke-line", 2),
        strokeTheory: number("--quant-stroke-theory", 2),
        strokeAxis: number("--quant-stroke-axis", 1),
        strokeBarEdge: number("--quant-stroke-bar-edge", 1),
        // The stage grid: none (the hairlines at the y ticks), dots or lines every step px.
        gridStyle: read("--quant-grid-style", "none"),
        gridStep: number("--quant-grid-step", 24),
        gridAlpha: number("--quant-grid-alpha", 0),
        gridMajorAlpha: number("--quant-grid-major-alpha", 0),
        gridUnderDataAlpha: number("--quant-grid-under-data-alpha", 0),
        // Tween durations, ms (the grow tween keeps GrowMs).
        morphMs: milliseconds("--quant-duration-morph", MorphMs),
        crossFadeMs: milliseconds("--quant-duration-crossfade", CrossFadeMs),
        // The UI motion token: the stage tag's fade-in (0 under reduced motion).
        uiMs: milliseconds("--quant-duration-ui", TagFadeMs),
    };
}

// The heatmap ramp (spec Q-038, DEC-352; shared since spec Q-066 by LAB11's heatmap and LAB14's
// SSE map): the nine tokens.heat stops as 256 CSS colours, linear in sRGB between the stops;
// rebuilt when the tokens change (a theme switch).
let rampKey = null;
let ramp = [];

export function heatRamp() {
    const key = tokens.heat.join(",");
    if (key !== rampKey) {
        const stops = tokens.heat.map(parseHex);
        ramp = [];
        for (let i = 0; i < 256; i++) {
            const p = (i / 255) * (stops.length - 1);
            const k = Math.min(stops.length - 2, Math.floor(p));
            const f = p - k;
            const rgb = stops[k].map((c, j) => Math.round(c + (stops[k + 1][j] - c) * f));
            ramp.push(`rgb(${rgb[0]}, ${rgb[1]}, ${rgb[2]})`);
        }
        rampKey = key;
    }
    return ramp;
}

// "#RRGGBB" or "#RGB" as [r, g, b]; mid grey for anything else.
function parseHex(text) {
    const hex = /^#([\da-f]{3}|[\da-f]{6})$/i.exec(text.trim())?.[1];
    if (!hex) {
        return [128, 128, 128];
    }
    const full = hex.length === 3 ? hex.replace(/./g, "$&$&") : hex;
    return [0, 2, 4].map((i) => parseInt(full.slice(i, i + 2), 16));
}

// The ramp's colour of value on [min, max], an end colour beyond it.
export function heatColor(colors, value, min, max) {
    const share = max > min ? (value - min) / (max - min) : 0;
    return colors[Math.round(Math.min(1, Math.max(0, share)) * (colors.length - 1))];
}

// ---------------------------------------------------------------------------------------------
// Exports.

export function start(stageId, canvasId, flags) {
    stop(stageId);

    const canvas = document.getElementById(canvasId);
    if (!(canvas instanceof HTMLCanvasElement)) {
        throw new Error(`lab-stage: no canvas with id '${canvasId}'.`);
    }

    const context = canvas.getContext("2d");
    if (!context) {
        throw new Error("lab-stage: the browser has no 2D canvas context.");
    }

    const stage = {
        id: stageId,
        canvas,
        context,
        box: canvas.closest("[data-lab-stage]") ?? canvas.parentElement,
        flags,
        wantsFrames: true,
        visible: (flags & WhenVisible) === 0,
        halfVisible: false,
        live: false,
        dirty: false,
        cssWidth: 0,
        cssHeight: 0,
        // The canvas's width as the ResizeObserver last reported it; 0 before the first report.
        observedWidth: 0,
        pixelRatio: 0,
        target: null,
        shown: null,
        tween: null,
        // The stage tag: the timestamp its fade-in started (null when no tag is on), and whether
        // that fade is still running, so the loop keeps painting until it is opaque.
        tagSince: null,
        tagFading: false,
        resizeObserver: null,
        intersectionObserver: null,
        // The box of the last paint, which a kind's pointer hook hit-tests against; the overlay
        // its pointer hook returned (null for none), with the key Escape last dismissed; and the
        // canvas pointer listeners (spec Q-038, Pointer).
        metrics: null,
        overlay: null,
        dismissedKey: null,
        pointerListeners: null,
        // The canvas drag listeners, added by draw on the first frame whose kind has a drag hook
        // (null until then, and always for a stage started Compact), and the drag in progress:
        // null, or the handle held, its pointer, where it went down, the frame and box it went
        // down on, the newest values not yet sent and their animation frame (spec Q-066, drag).
        dragListeners: null,
        drag: null,
    };

    stage.resizeObserver = new ResizeObserver((entries) => {
        const width = entries[entries.length - 1].contentRect.width;
        // Always kept, live or not: measure paints with it instead of forcing a layout per paint
        // (spec Q-012). contentRect equals the bounding width only because the canvas has no
        // padding or border.
        stage.observedWidth = width;
        if (stage.live && width > 0 && Math.abs(width - stage.cssWidth) >= 0.5) {
            stage.dirty = true;
            schedule();
        }
    });
    stage.resizeObserver.observe(canvas);

    if (flags & WhenVisible) {
        stage.intersectionObserver = new IntersectionObserver((entries) => {
            const entry = entries[entries.length - 1];
            const wasVisible = stage.visible;
            const wasHalf = stage.halfVisible;
            stage.visible = entry.isIntersecting;
            stage.halfVisible = entry.isIntersecting && entry.intersectionRatio >= 0.5;
            if ((stage.visible && !wasVisible) || stage.halfVisible !== wasHalf) {
                stage.wantsFrames = true;
                schedule();
            }
        }, { threshold: [0, 0.5] });
        // The stage box, not the canvas: the canvas is display: none until the first draw, and
        // a box that is not rendered never intersects, so it would never get that draw.
        stage.intersectionObserver.observe(stage.box ?? canvas);
    }

    if ((flags & Compact) === 0) {
        stage.pointerListeners = {
            pointermove: (event) => pointerAt(stage, event),
            pointerleave: () => setOverlay(stage, null),
        };
        for (const [type, listener] of Object.entries(stage.pointerListeners)) {
            canvas.addEventListener(type, listener);
        }
    }

    stages.set(stageId, stage);
    observeRoot(true);
    observeDock(stage);
    schedule();
}

export function stop(stageId) {
    const stage = stages.get(stageId);
    if (!stage) {
        return;
    }

    stage.resizeObserver?.disconnect();
    stage.intersectionObserver?.disconnect();
    for (const [type, listener] of Object.entries(stage.pointerListeners ?? {})) {
        stage.canvas.removeEventListener(type, listener);
    }
    stage.pointerListeners = null;
    stage.overlay = null;
    for (const [type, listener] of Object.entries(stage.dragListeners ?? {})) {
        stage.canvas.removeEventListener(type, listener);
    }
    stage.dragListeners = null;
    if (stage.drag?.request) {
        cancelAnimationFrame(stage.drag.request);
    }
    stage.drag = null;
    stages.delete(stageId);
    releaseDock(stageId);

    if (stages.size === 0) {
        if (frameRequest) {
            cancelAnimationFrame(frameRequest);
            frameRequest = 0;
        }
        observeRoot(false);
        cancelUrl();
    }
}

export function invalidate(stageId) {
    const stage = stages.get(stageId);
    if (stage) {
        stage.wantsFrames = true;
        schedule();
    }
}

export function draw(stageId, geometryView, layoutView, transition) {
    // Copy first: the views point into .NET memory, valid only during this call.
    const frame = { g: geometryView.slice(), l: layoutView.slice() };
    const stage = stages.get(stageId);
    if (!stage) {
        return;
    }

    const frameKind = frame.l[Layout.KindIndex];
    if (frame.l.length !== Layout.Length || frame.l[Layout.VersionIndex] !== Layout.Version
        || !kindModules.has(frameKind)
        || frame.l[Layout.TagKindIndex] < 0 || frame.l[Layout.TagKindIndex] > 2) {
        throw new Error("lab-stage: the layout does not follow the layout table.");
    }

    // The drag listeners, once, on the first frame of a kind that drags (spec Q-066, drag).
    if (stage.dragListeners === null && (stage.flags & Compact) === 0 && kindModules.get(frameKind).drag) {
        listenDrag(stage);
    }

    const now = frameTimestamp ?? performance.now();
    const from = stage.shown;
    // A tag turning on starts its fade; a frame without one removes it at once (DEC-44).
    if (frame.l[Layout.TagKindIndex] === TagNone) {
        stage.tagSince = null;
        stage.tagFading = false;
    } else if (stage.tagSince === null) {
        stage.tagSince = now;
    }
    stage.target = frame;
    const running = stage.tween;
    stage.tween = null;
    if (from && transition === TransitionNone && running && !reducedMotion()) {
        // A frame without a transition retargets a running tween (spec Q-045, A3b): its kind,
        // from, start and duration kept, so a morph started while playing survives the next
        // draws. Only while the tween's from still has the frame's shape; else it is dropped.
        const keeps = running.kind === TransitionCrossFade
            || (running.kind === TransitionMorph && sameShape(running.from, frame, true))
            || (running.kind === TransitionGrow && sameShape(running.from, frame, false));
        if (keeps) {
            stage.tween = { ...running, to: frame };
        }
    } else if (from && transition !== TransitionNone && !reducedMotion()) {
        let kind = transition;
        if ((kind === TransitionMorph && !sameShape(from, frame, true))
            || (kind === TransitionGrow && !sameShape(from, frame, false))) {
            // Nothing to tween between different shapes (another bin count, distribution kind or
            // strip length): cross-fade instead.
            kind = TransitionCrossFade;
        }

        const duration = kind === TransitionCrossFade ? tokens.crossFadeMs : kind === TransitionGrow ? GrowMs : tokens.morphMs;
        // A zero duration (the motion tokens under reduced motion) is no tween: instant.
        if (duration > 0) {
            stage.tween = { kind, from, to: frame, start: now, duration };
        }
    }

    if (!stage.live) {
        // The first draw: hide the SVG, show the canvas (CSS on data-stage-live).
        stage.live = true;
        stage.box?.setAttribute("data-stage-live", "");
    }

    paint(stage, now);
    if (stage.tween || stage.tagFading) {
        schedule();
    }
}

// The URL is written on a task after the frame, never inside it (spec Q-012, DEC-66): the newest
// query and the address it was first scheduled on, and the pending timeout. The write happens only
// if the address is still the stored one, so a navigation in between (a re-open, back/forward)
// is never overwritten.
let urlQuery = null;
let urlAddress = null;
let urlTimer = 0;

export function replaceUrl(query) {
    urlQuery = query;
    if (urlTimer) {
        return;
    }

    urlAddress = location.pathname + location.search;
    urlTimer = setTimeout(() => {
        const pending = urlQuery;
        const address = urlAddress;
        cancelUrl();
        if (location.pathname + location.search === address) {
            history.replaceState(history.state, "", location.pathname + (pending ? "?" + pending : ""));
        }
    }, 0);
}

export function cancelUrl() {
    if (urlTimer) {
        clearTimeout(urlTimer);
    }

    urlTimer = 0;
    urlQuery = null;
    urlAddress = null;
}

export async function copyText(text) {
    try {
        if (!navigator.clipboard?.writeText) {
            return false;
        }

        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false;
    }
}

// Try this feedback (spec Q-025, F02, DEC-181): the stage box is brought into view when it is not
// fully visible - its top at least RevealTopPx below the viewport top and its bottom above the
// pinned dock - by scrolling its top to RevealTopPx (the control spacing, DEC-41) below the
// viewport top, clamped to the scroll range. Instant under reduced motion or a zero UI duration,
// else a requestAnimationFrame tween over --quant-duration-ui with an ease-out cubic, which a wheel,
// touchstart or keydown cancels. Focus is never touched.
const RevealTopPx = 12;
const RevealCancelEvents = ["wheel", "touchstart", "keydown"];
let revealFrame = 0;

export function revealStage(stageId) {
    const box = stages.get(stageId)?.box;
    if (!box) {
        return;
    }

    const rect = box.getBoundingClientRect();
    if (rect.top >= RevealTopPx && rect.bottom <= window.innerHeight - dockHeight()) {
        return;
    }

    cancelReveal();
    const scroller = document.scrollingElement ?? document.documentElement;
    const from = window.scrollY;
    const to = Math.min(Math.max(0, scroller.scrollHeight - scroller.clientHeight), Math.max(0, from + rect.top - RevealTopPx));
    if (Math.abs(to - from) < 0.5) {
        return;
    }

    const duration = tokens.uiMs;
    if (reducedMotion() || !(duration > 0)) {
        window.scrollTo({ top: to, behavior: "instant" });
        return;
    }

    const begin = performance.now();
    const step = (now) => {
        const t = Math.min(1, Math.max(0, (now - begin) / duration));
        window.scrollTo({ top: from + (to - from) * easeOutCubic(t), behavior: "instant" });
        if (t < 1) {
            revealFrame = requestAnimationFrame(step);
        } else {
            cancelReveal();
        }
    };
    revealFrame = requestAnimationFrame(step);
    for (const type of RevealCancelEvents) {
        window.addEventListener(type, cancelReveal, { capture: true, passive: true });
    }
}

function cancelReveal() {
    if (revealFrame) {
        cancelAnimationFrame(revealFrame);
        revealFrame = 0;
    }

    for (const type of RevealCancelEvents) {
        window.removeEventListener(type, cancelReveal, { capture: true });
    }
}

// Focus after the last link notice is dismissed (spec Q-025, F10): the lab page's h1, made
// focusable by script only (tabindex -1; the markup has none until FocusOnNavigate adds it).
export function focusHeading() {
    const heading = document.querySelector("h1.quant-lab-title");
    if (!(heading instanceof HTMLElement)) {
        return;
    }

    if (!heading.hasAttribute("tabindex")) {
        heading.setAttribute("tabindex", "-1");
    }
    heading.focus();
}

// ---------------------------------------------------------------------------------------------
// The loop.

function schedule() {
    if (!frameRequest && stages.size > 0) {
        frameRequest = requestAnimationFrame(tick);
    }
}

function environment(stage) {
    let env = 0;
    if (reducedMotion()) {
        env |= EnvReducedMotion;
    }
    if (canHover) {
        env |= EnvCanHover;
    }
    if ((stage.flags & WhenVisible) && stage.halfVisible) {
        env |= EnvHalfVisible;
    }
    return env;
}

function tick(timestamp) {
    frameRequest = 0;
    frameTimestamp = timestamp;
    let again = false;
    try {
        for (const stage of Array.from(stages.values())) {
            if (stages.get(stage.id) !== stage) {
                continue;
            }

            if (stage.wantsFrames && stage.visible) {
                let more;
                try {
                    more = bridge.Frame(stage.id, timestamp, environment(stage));
                } catch (error) {
                    // .NET has set the session to Failed; this stage stops, the others go on.
                    console.error("lab-stage: a frame failed; the stage stops.", error);
                    stop(stage.id);
                    continue;
                }

                stage.wantsFrames = Boolean(more);
            }

            if (stages.get(stage.id) !== stage) {
                continue;
            }

            if (stage.live && (stage.tween || stage.dirty || stage.tagFading)) {
                paint(stage, timestamp);
            }

            if ((stage.wantsFrames && stage.visible) || stage.tween || stage.tagFading) {
                again = true;
            }
        }
    } finally {
        frameTimestamp = undefined;
    }

    if (again) {
        schedule();
    }
}

// ---------------------------------------------------------------------------------------------
// Keys: one listener for every stage started with Keyboard.

const sliderKeys = new Set(["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "PageUp", "PageDown", "Home", "End"]);
const shortcutKeys = new Map([[" ", "Space"], ["ArrowRight", "ArrowRight"], ["Home", "Home"], ["End", "End"]]);

document.addEventListener("keydown", (event) => {
    if (event.defaultPrevented) {
        return;
    }

    const keyboardStages = Array.from(stages.values()).filter((stage) => stage.flags & Keyboard);
    if (keyboardStages.length === 0) {
        return;
    }

    const target = event.target instanceof Element ? event.target : null;
    // A slider or a segmented control's radio (data-lab-param): its keys go to SliderKey; a key
    // it does not handle (Home and End on a radio, Space, ...) goes on to the shortcuts, which
    // ShortcutPolicy filters by the focused element. A held key (event.repeat) is passed as
    // "Repeat+<key>", as for Shortcut; its end comes through SliderKeyEnd below.
    const parameterId = target?.getAttribute("data-lab-param");
    if (parameterId && sliderKeys.has(event.key) && !event.ctrlKey && !event.altKey && !event.metaKey) {
        const sliderKey = (event.repeat ? "Repeat+" : "") + event.key;
        for (const stage of keyboardStages) {
            if (call(() => bridge.SliderKey(stage.id, parameterId, sliderKey))) {
                event.preventDefault();
                return;
            }
        }
    }

    const name = shortcutKeys.get(event.key);
    if (!name) {
        return;
    }

    const key = (event.ctrlKey ? "Ctrl+" : "") + (event.altKey ? "Alt+" : "") + (event.metaKey ? "Meta+" : "")
        + (event.repeat ? "Repeat+" : "") + name;
    const kind = focusKind(document.activeElement);
    for (const stage of keyboardStages) {
        if (call(() => bridge.Shortcut(stage.id, key, kind))) {
            event.preventDefault();
            return;
        }
    }
});

// The end of a held slider key (spec Q-009, held keys): the slider key goes up, focus leaves the
// [data-lab-param] element, or the window loses focus while one is focused (a keyup after that
// never arrives). Each stage started with Keyboard is told; a stage with no held-key move ignores it.
document.addEventListener("keyup", (event) => {
    const target = event.target instanceof Element ? event.target : null;
    const parameterId = target?.getAttribute("data-lab-param");
    if (parameterId && sliderKeys.has(event.key)) {
        sliderKeyEnd(parameterId);
    }
});

document.addEventListener("focusout", (event) => {
    const target = event.target instanceof Element ? event.target : null;
    const parameterId = target?.getAttribute("data-lab-param");
    if (parameterId) {
        sliderKeyEnd(parameterId);
    }
});

window.addEventListener("blur", () => {
    const active = document.activeElement instanceof Element ? document.activeElement : null;
    const parameterId = active?.getAttribute("data-lab-param");
    if (parameterId) {
        sliderKeyEnd(parameterId);
    }
});

function sliderKeyEnd(parameterId) {
    for (const stage of stages.values()) {
        if (stage.flags & Keyboard) {
            call(() => bridge.SliderKeyEnd(stage.id, parameterId));
        }
    }
}

function call(action) {
    try {
        return Boolean(action());
    } catch (error) {
        console.error("lab-stage: a key handler failed.", error);
        return false;
    }
}

// The focused element as "tag|type|role" (ShortcutPolicy's focus kind), lowercase.
function focusKind(element) {
    if (!(element instanceof Element) || element === document.body || element === document.documentElement) {
        return "body||";
    }

    const tag = element.tagName.toLowerCase();
    const type = (element.getAttribute("type") ?? "").toLowerCase();
    let role = (element.getAttribute("role") ?? "").toLowerCase();
    if (!role && element instanceof HTMLElement && element.isContentEditable) {
        role = "textbox";
    }
    return `${tag}|${type}|${role}`;
}

// A read-only field marked data-select-on-focus (the copy fallback popover) selects its text
// when it receives focus, so the reader can copy it at once.
document.addEventListener("focusin", (event) => {
    const target = event.target;
    if (target instanceof HTMLInputElement && target.hasAttribute("data-select-on-focus")) {
        target.select();
    }
});

// ---------------------------------------------------------------------------------------------
// Readout explanations (spec Q-025, F03, DEC-186): a [data-tip] trigger shows its tooltip on hover
// and focus by CSS; Escape hides it by setting data-tip-dismissed, which leaving it - focusout, or
// the pointer leaving it - removes. Its own keydown listener, not gated on the stages' keys, which
// takes Escape in this order (spec Q-055, rule 6): a focused trigger not yet dismissed takes it
// (preventDefault); an open popover keeps it; otherwise the canvas overlays and the last hovered
// trigger not yet dismissed are dismissed without taking it; focus inside a [role="dialog"] (the
// copy fallback, which closes itself on Escape) keeps it (review CR-1); and when an overlay or a
// tip was dismissed, nothing more happens. Only then an open tablet drawer (below) with focus
// outside it is closed through DismissDrawer (preventDefault), focus staying where it is. So a
// second Escape on a dismissed tip reaches the drawer; Escape inside the drawer stays with
// LabParameterSheet's own handler.
document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") {
        return;
    }

    const active = document.activeElement instanceof Element ? document.activeElement : null;
    const focused = active?.closest("[data-tip]");
    if (focused && !focused.hasAttribute("data-tip-dismissed")) {
        focused.setAttribute("data-tip-dismissed", "");
        event.preventDefault();
        return;
    }

    if (popoverOpen()) {
        return;
    }

    // A canvas overlay (spec Q-038, Pointer) goes too, and stays away until the pointer leaves
    // what it describes.
    let dismissed = false;
    for (const stage of stages.values()) {
        if (stage.overlay) {
            stage.dismissedKey = stage.overlay.key;
            stage.overlay = null;
            stage.dirty = true;
            schedule();
            dismissed = true;
        }
    }

    const hovered = document.querySelectorAll("[data-tip]:hover:not([data-tip-dismissed])");
    const tip = hovered[hovered.length - 1];
    if (tip) {
        tip.setAttribute("data-tip-dismissed", "");
        dismissed = true;
    }

    if (active?.closest('[role="dialog"]')) {
        return;
    }

    if (dismissed) {
        return;
    }

    const panel = openDrawer();
    if (panel && !panel.contains(active)) {
        call(() => bridge.DismissDrawer(panel.id));
        event.preventDefault();
    }
});

document.addEventListener("focusout", (event) => undismissTip(event.target));
document.addEventListener("pointerleave", (event) => undismissTip(event.target), true);

function undismissTip(target) {
    if (target instanceof Element && target.hasAttribute("data-tip-dismissed") && target.matches("[data-tip]")) {
        target.removeAttribute("data-tip-dismissed");
    }
}

function popoverOpen() {
    try {
        return document.querySelector(":popover-open") !== null;
    } catch {
        // A browser without the Popover API has no open popover.
        return false;
    }
}

// ---------------------------------------------------------------------------------------------
// The tablet drawer (spec Q-055, DEC-431): from 768 to 1199 px, once the boot script ran
// (data-motion on <html>, the CSS condition of the drawer), an open parameter panel is a
// non-modal drawer that can cover the page. It closes, through the bridge's DismissDrawer, when
// keyboard focus lands on any element outside it - its toggle included, and also after a pointer
// press outside left it open (review UX-1) - and on Escape outside it (above), focus staying where
// it went. Focus moving into or inside it keeps it open. A mouse click or touch tap outside never
// closes it, even when the browser focuses what was clicked (the last input was a pointer), and a
// focus change with no new focused element - the window losing focus, a removed element - fires
// no focusin and keeps it open.
const drawerQuery = window.matchMedia("(768px <= width < 1200px)");
let lastInputKeyboard = false;

document.addEventListener("keydown", () => { lastInputKeyboard = true; }, true);
document.addEventListener("pointerdown", () => { lastInputKeyboard = false; }, true);

document.addEventListener("focusin", (event) => {
    const panel = openDrawer();
    if (!panel || !lastInputKeyboard || !(event.target instanceof Element) || panel.contains(event.target)) {
        return;
    }

    call(() => bridge.DismissDrawer(panel.id));
}, true);

// The open panel while it is a tablet drawer, or null.
function openDrawer() {
    if (!drawerQuery.matches || !document.documentElement.hasAttribute("data-motion")) {
        return null;
    }

    return document.querySelector('.quant-lab-dock:not([data-sheet="closed"]) .quant-lab-params');
}

// ---------------------------------------------------------------------------------------------
// Pointer (spec Q-038, Pointer): a kind module may export pointer(stage, x, y), which hit-tests
// the canvas point (x, y), in CSS px, against stage.shown and stage.metrics (the last paint's box)
// and returns an overlay - { key, draw(context, metrics, frame, canvas) }, key naming what it
// describes - or null. A stage started without Compact listens for pointermove and pointerleave on
// its canvas; a changed overlay repaints from stage.shown on the next frame, with no .NET call, and
// the overlay is drawn over a settled frame (never a tween frame). pointerleave and Escape (above)
// remove it; after an Escape the same key stays away until the pointer leaves it.

function pointerAt(stage, event) {
    const frame = stage.shown;
    const pointer = frame && stage.metrics ? kindModules.get(frame.l[Layout.KindIndex])?.pointer : undefined;
    setOverlay(stage, pointer ? pointer(stage, event.offsetX, event.offsetY) : null);
}

function setOverlay(stage, overlay) {
    const key = overlay?.key ?? null;
    if (key !== stage.dismissedKey) {
        stage.dismissedKey = null;
    }
    const shown = key !== null && key === stage.dismissedKey ? null : overlay;
    if ((shown?.key ?? null) === (stage.overlay?.key ?? null)) {
        return;
    }
    stage.overlay = shown;
    stage.dirty = true;
    schedule();
}

// The stage's overlay over the frame just painted, when that frame's kind still has a pointer hook.
function drawOverlay(stage, metrics) {
    const overlay = stage.overlay;
    if (!overlay || !stage.shown) {
        return;
    }
    if (!kindModules.get(stage.shown.l[Layout.KindIndex])?.pointer) {
        stage.overlay = null;
        return;
    }
    stage.context.save();
    overlay.draw(stage.context, metrics, stage.shown, stage.canvas);
    stage.context.restore();
}

// ---------------------------------------------------------------------------------------------
// Drag (spec Q-066, Stage module: the drag hook): a kind module may export drag: { hit(stage, x, y),
// move(stage, handle, x0, y0, x, y) }. hit returns the handle under the canvas point (x, y), in CSS
// px from getBoundingClientRect, or null; move returns the handle's values [a, b] for the pointer
// moved from (x0, y0) to (x, y): its values at pointerdown (stage.drag.frame, stage.drag.metrics)
// plus the pointer delta in data units. draw adds the listeners on the first frame whose kind has
// the hook, for a stage not started Compact; stop removes them; every event asks stage.shown's
// kind, as pointerAt does. A pointerdown on a handle takes pointer capture and the grabbing
// cursor; the pointermoves are coalesced to one StageDrag(stageId, handle, a, b, false) per
// animation frame; pointerup, pointercancel and lostpointercapture send what is pending, then
// final = true (which applies no value). A pointerdown on nothing does nothing. A hover-capable
// pointer's pointermove with no drag shows the grab cursor over a handle. Touch keeps the default
// touch-action: a touchstart ({ passive: false }) on a handle calls preventDefault, so the page
// does not scroll; anywhere else the page scrolls as usual.

function dragHook(stage) {
    const frame = stage.shown;
    return frame && stage.metrics ? kindModules.get(frame.l[Layout.KindIndex])?.drag : undefined;
}

function listenDrag(stage) {
    stage.dragListeners = {
        pointerdown: (event) => dragStart(stage, event),
        pointermove: (event) => dragMove(stage, event),
        pointerup: (event) => dragEnd(stage, event),
        pointercancel: (event) => dragEnd(stage, event),
        lostpointercapture: (event) => dragEnd(stage, event),
        pointerleave: () => {
            if (!stage.drag) {
                stage.canvas.style.cursor = "";
            }
        },
        touchstart: (event) => dragTouch(stage, event),
    };
    for (const [type, listener] of Object.entries(stage.dragListeners)) {
        stage.canvas.addEventListener(type, listener, type === "touchstart" ? { passive: false } : undefined);
    }
}

// The client point (clientX, clientY) in the canvas's CSS px.
function canvasPoint(stage, clientX, clientY) {
    const rect = stage.canvas.getBoundingClientRect();
    return [clientX - rect.left, clientY - rect.top];
}

function dragStart(stage, event) {
    if (stage.drag || event.button !== 0) {
        return;
    }
    const hook = dragHook(stage);
    if (!hook) {
        return;
    }
    const [x, y] = canvasPoint(stage, event.clientX, event.clientY);
    const handle = hook.hit(stage, x, y);
    if (handle === null || handle === undefined) {
        return;
    }
    stage.drag = {
        handle,
        pointerId: event.pointerId,
        x0: x,
        y0: y,
        frame: stage.shown,
        metrics: stage.metrics,
        pending: null,
        request: 0,
    };
    try {
        stage.canvas.setPointerCapture(event.pointerId);
    } catch {
        // A pointer that is no longer active: the drag still ends on its pointerup.
    }
    stage.canvas.style.cursor = "grabbing";
    event.preventDefault();
    stage.dirty = true;
    schedule();
}

function dragMove(stage, event) {
    const drag = stage.drag;
    if (!drag) {
        if (canHover && event.pointerType !== "touch") {
            const hook = dragHook(stage);
            const [x, y] = canvasPoint(stage, event.clientX, event.clientY);
            const handle = hook ? hook.hit(stage, x, y) : null;
            stage.canvas.style.cursor = handle === null || handle === undefined ? "" : "grab";
        }
        return;
    }
    if (event.pointerId !== drag.pointerId) {
        return;
    }
    const hook = dragHook(stage);
    if (!hook) {
        return;
    }
    const [x, y] = canvasPoint(stage, event.clientX, event.clientY);
    const values = hook.move(stage, drag.handle, drag.x0, drag.y0, x, y);
    if (!values) {
        return;
    }
    drag.pending = values;
    if (!drag.request) {
        drag.request = requestAnimationFrame(() => {
            drag.request = 0;
            sendPending(stage, drag);
        });
    }
}

function dragEnd(stage, event) {
    const drag = stage.drag;
    if (!drag || event.pointerId !== drag.pointerId) {
        return;
    }
    if (drag.request) {
        cancelAnimationFrame(drag.request);
        drag.request = 0;
    }
    sendPending(stage, drag);
    stage.drag = null;
    try {
        if (stage.canvas.hasPointerCapture(drag.pointerId)) {
            stage.canvas.releasePointerCapture(drag.pointerId);
        }
    } catch {
        // Already released.
    }
    stage.canvas.style.cursor = "";
    sendDrag(stage, drag.handle, 0, 0, true);
    stage.dirty = true;
    schedule();
}

function sendPending(stage, drag) {
    const values = drag.pending;
    if (values && stages.get(stage.id) === stage) {
        drag.pending = null;
        sendDrag(stage, drag.handle, values[0], values[1], false);
    }
}

function sendDrag(stage, handle, a, b, final) {
    let handled = false;
    try {
        handled = Boolean(bridge.StageDrag(stage.id, handle, a, b, final));
    } catch (error) {
        console.error("lab-stage: a drag failed.", error);
    }
    if (handled) {
        stage.wantsFrames = true;
        schedule();
    }
}

function dragTouch(stage, event) {
    const hook = dragHook(stage);
    if (!hook || event.touches.length !== 1) {
        return;
    }
    const touch = event.touches[0];
    const [x, y] = canvasPoint(stage, touch.clientX, touch.clientY);
    const handle = hook.hit(stage, x, y);
    if (handle !== null && handle !== undefined) {
        event.preventDefault();
    }
}

// ---------------------------------------------------------------------------------------------
// Tweens.

function easeOutCubic(t) {
    return 1 - Math.pow(1 - t, 3);
}

// Whether two frames can tween index by index: the same kind, and per kind the same shape. LAB01's
// kinds: the same bars and overlay points, and for a morph the same strip length too (grow lets
// the strip append or remove). The paths kind (spec Q-011, Stage module) compares the grid's
// identity - n and the x axis - not only counts: a morph needs the same grid and the same path
// count; a grow needs the same grid, the path count may differ. A changed grid cross-fades.
function sameShape(a, b, withRecent) {
    const kind = a.l[Layout.KindIndex];
    if (kind !== b.l[Layout.KindIndex]) {
        return false;
    }
    return kindModule(kind).sameShape(a, b, withRecent);
}

// The frame between from and to at eased fraction e. Morph moves every number, the axis range
// included (DS-12); grow moves the y range, bar heights and overlay heights, and takes the
// strip of the target. The means kind (spec Q-014) tweens as LAB01's kinds: a grow leaves the
// Source chart at the target's (it does not change with R), and a morph keeps the target's x tick
// values (a tick is a round value, never a lerp of two), drawn where they fall on the moving axis.
function between(from, to, e, kind) {
    const kindBetween = kindModule(to.l[Layout.KindIndex]).between ?? betweenPlots;
    return kindBetween(from, to, e, kind);
}

// The between of a kind module that has none: LAB01's kinds and the means kind.
function betweenPlots(from, to, e, kind) {
    const g = to.g.slice();
    const lerp = (i) => {
        const a = from.g[i];
        const b = to.g[i];
        g[i] = Number.isFinite(a) && Number.isFinite(b) ? a + (b - a) * e : b;
    };

    if (kind === TransitionMorph && to.l[Layout.KindIndex] === KindMeans) {
        // Block by block at each frame's own offsets (sameShape: the same counts), so the tick
        // count may differ; the ticks are the target's.
        const lerpAt = (a, b) => {
            const x = from.g[a];
            const y = to.g[b];
            g[b] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;
        };
        const block = (offsetIndex, length) => {
            for (let i = 0; i < length; i++) {
                lerpAt(from.l[offsetIndex] + i, to.l[offsetIndex] + i);
            }
        };
        for (let i = 0; i < MeansLayout.GeometryHeaderLength; i++) {
            lerpAt(i, i);
        }
        block(Lab01Layout.BarsOffsetIndex, Lab01Layout.BarStride * to.l[Lab01Layout.BarCountIndex]);
        block(Lab01Layout.OverlayOffsetIndex, Lab01Layout.PointStride * to.l[Lab01Layout.OverlayCountIndex]);
        // The Source points and mu after them.
        block(MeansLayout.SourceOffsetIndex, Lab01Layout.PointStride * to.l[MeansLayout.SourcePointCountIndex] + 1);
    } else if (kind === TransitionMorph) {
        for (let i = 0; i < g.length; i++) {
            lerp(i);
        }
    } else {
        lerp(3);
        const bars = to.l[Lab01Layout.BarsOffsetIndex];
        for (let i = 0; i < to.l[Lab01Layout.BarCountIndex]; i++) {
            lerp(bars + Lab01Layout.BarStride * i + 2);
        }
        const overlay = to.l[Lab01Layout.OverlayOffsetIndex];
        for (let j = 0; j < to.l[Lab01Layout.OverlayCountIndex]; j++) {
            lerp(overlay + Lab01Layout.PointStride * j + 1);
        }
    }

    return { g, l: to.l };
}

// ---------------------------------------------------------------------------------------------
// Painting.

function measure(stage) {
    const compact = (stage.flags & Compact) !== 0;
    // The observed width when there is one; the bounding width (a forced layout) only before the
    // first observation, as on the first live paint, which runs while the canvas is display: none.
    const width = stage.observedWidth > 0
        ? stage.observedWidth
        : stage.canvas.getBoundingClientRect().width || stage.box?.clientWidth || 0;
    if (compact) {
        if (stage.target?.l[Layout.KindIndex] === KindMonteCarlo) {
            // The Monte Carlo card (spec Q-024, DEC-169): the same box, the unit square at equal
            // scales - its side the box height, centred horizontally; the side bands stay empty.
            const side = width / 2;
            return { compact, width, height: side, plot: { x: (width - side) / 2, y: 0, w: side, h: side }, scale: width / ViewBoxWidth };
        }
        return { compact, width, height: width / 2, plot: { x: 0, y: 0, w: width, h: width / 2 }, scale: width / ViewBoxWidth };
    }

    // The box mirrors the SVG's grid: the gutters hold text at fixed rem sizes (DEC-42), so they
    // do not scale with the plot.
    const chart = Math.max(0, width - PadRight);
    const rem = tokens.rootPx;
    const fonts = { tick: TickRem * rem, title: tokens.titleRem * rem };
    const context = stage.context;
    const kindMeasure = stage.target ? kindModule(stage.target.l[Layout.KindIndex]).measure : undefined;
    if (kindMeasure) {
        return kindMeasure(stage, width, chart, fonts);
    }

    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const widest = labelColumnPx(yTickLabels(stage.target));

    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const kind = stage.target?.l[Layout.KindIndex];
    const paired = kind === KindPaths || kind === KindMeans;
    const titles = mainYTitles(stage.target, stage.canvas);
    const heightIndex = kind === KindPaths ? PathsLayout.ErrorPlotHeightIndex : MeansLayout.SourcePlotHeightIndex;
    // The plots share one y-title column of n lines (spec Q-025, DEC-190), the larger count of
    // their titles'.
    const { lines: [n], gutter, scale, plotHeight, secondHeight } = yTitleColumns(context, fonts, [1], ([lines]) => {
        const gutter = Math.min(titleLine * lines + widest + 2 * ColumnGapRem * rem, chart / 2);
        const scale = (chart - gutter) / ViewBoxWidth;
        const plotHeight = ViewBoxHeight * scale;
        const secondUnits = paired ? Math.max(0, stage.target.l[heightIndex]) : 0;
        // LAB03's Source plot is at least SourceMinPlotRem tall, stretched as the SVG's.
        const secondHeight = kind === KindMeans && secondUnits > 0
            ? Math.max(secondUnits * scale, SourceMinPlotRem * rem)
            : secondUnits * scale;
        return {
            gutter,
            scale,
            plotHeight,
            secondHeight,
            titles: [titleSpans(titles.plot, plotHeight, tickSpan).concat(titleSpans(titles.secondPlot, secondHeight, tickSpan))],
        };
    });
    const yTitles = {
        plot: yTitleColumn(context, fonts, titles.plot, plotHeight + tickSpan, n, 0),
        secondPlot: paired ? yTitleColumn(context, fonts, titles.secondPlot, secondHeight + tickSpan, n, 0) : null,
    };
    if (paired) {
        // The primary plot (Running means; the histogram of means), its labels' row and title,
        // the gap, the second plot (Error; Source), its row and title - each in its own SVG
        // frame, so each under its own PadTop.
        const under = tickSpan + titleLine;
        const secondTop = PadTop + plotHeight + under + ChartGapRem * rem + PadTop;
        return {
            compact,
            width,
            height: secondTop + secondHeight + under,
            plot: { x: gutter, y: PadTop, w: ViewBoxWidth * scale, h: plotHeight },
            secondPlot: { x: gutter, y: secondTop, w: ViewBoxWidth * scale, h: secondHeight },
            scale,
            fonts,
            titleLine,
            tickRow,
            yTitles,
        };
    }

    const stripTop = PadTop + plotHeight + (XLabelGapRem + StripGapRem) * rem + tickRow + titleLine;
    return {
        compact,
        width,
        height: stripTop + StripHeight * scale,
        plot: { x: gutter, y: PadTop, w: ViewBoxWidth * scale, h: plotHeight },
        stripTop,
        scale,
        fonts,
        titleLine,
        tickRow,
        yTitles,
    };
}

// The y titles of the LAB01-LAB03 kinds' plots, as drawn: LAB01's by its y axis; LAB02's Running
// means and Error; LAB03's histogram and its Source chart's (density, or mass for a pmf).
function mainYTitles(frame, canvas) {
    const yTitles = frame ? kindModule(frame.l[Layout.KindIndex]).yTitles : undefined;
    return yTitles ? yTitles(frame, canvas) : { plot: null, secondPlot: null };
}

// ---------------------------------------------------------------------------------------------
// Y titles (spec Q-025, F08, DEC-190 as amended). A LAB01-LAB05 y title is centred on its plot,
// shifted down only as far as its top meets the plot's top, and may run down to the bottom of the
// x-tick row: its span S is the plot's height plus XLabelGapRem and the tick row. It wraps at word
// breaks (wrapCaption) only when it is longer than S, into at most YTitleMaxLines lines, and its
// column widens one title line per line. LAB06 and LAB07 follow it too (spec Q-026).

// A y title's lines at the title font (spec Q-025, Open questions 23): the fewest k in
// 1..YTitleMaxLines whose least width B_k fits span - B_1 the one-line width, B_k the longer line
// of the best k-line break at spaces, the least width at which wrapCaption gives at most k lines -
// wrapped by wrapCaption at B_k; when none fits, the YTitleMaxLines lines at their B (never cut);
// none for no text.
function yTitleLines(context, text, fonts, span) {
    if (!text) {
        return [];
    }
    context.font = `${fonts.title}px ${tokens.fontSans}`;
    const words = text.split(" ");
    let least = Infinity;
    for (let k = 1; k <= YTitleMaxLines; k++) {
        least = leastBreakWidth(context, words, k);
        if (least <= span) {
            break;
        }
    }
    return least === context.measureText(text).width ? [text] : wrapCaption(context, text, least);
}

// The least width at which words, joined by spaces, break into at most k lines (k <= 3): the
// least, over every break into at most k runs of words, of the widest run.
function leastBreakWidth(context, words, k) {
    const widths = new Map();
    const width = (from, to) => {
        const key = from * 1000 + to;
        if (!widths.has(key)) {
            widths.set(key, context.measureText(words.slice(from, to).join(" ")).width);
        }
        return widths.get(key);
    };
    const n = words.length;
    let least = width(0, n);
    if (k >= 2) {
        for (let i = 1; i < n; i++) {
            least = Math.min(least, Math.max(width(0, i), width(i, n)));
            if (k >= 3) {
                for (let j = i + 1; j < n; j++) {
                    least = Math.min(least, Math.max(width(0, i), width(i, j), width(j, n)));
                }
            }
        }
    }
    return least;
}

// A title and its span as yTitleColumns takes them; none for no title or no plot.
export function titleSpans(text, plotHeight, tickSpan) {
    return text && plotHeight > 0 ? [{ text, span: plotHeight + tickSpan }] : [];
}

// The line counts of a layout's y-title columns. layout(lines) lays the plots out with each
// column lines[c] title lines wide and returns its geometry with titles[c], the { text, span } of
// every title column c serves. Every column starts at one line and steps by one, to at most
// YTitleMaxLines, while one of its titles wraps to more lines than it has at the spans of that
// layout: from one to two when a title is longer than S1, from two to three when one wraps to more
// than two lines at S2 (the canvas's equivalent of W2 > S2). Returns the last layout with lines.
export function yTitleColumns(context, fonts, start, layout) {
    const lines = start.slice();
    for (;;) {
        const result = layout(lines);
        let stepped = false;
        result.titles.forEach((titles, c) => {
            const need = titles.reduce((most, title) => Math.max(most, yTitleLines(context, title.text, fonts, title.span).length), 1);
            if (need > lines[c] && lines[c] < YTitleMaxLines) {
                lines[c] += 1;
                stepped = true;
            }
        });
        if (!stepped) {
            return { ...result, lines };
        }
    }
}

// A chart's y-title column as the metrics keep it: the measured title, its lines at span, the
// column's line count n and its left edge; null for no title.
export function yTitleColumn(context, fonts, text, span, n, left) {
    return text ? { text, span, n, left, lines: yTitleLines(context, text, fonts, span) } : null;
}

// A chart's y title as drawYTitle takes it: the metrics' lines when the text is the measured one,
// else the text wrapped at the chart's span (a cross-fade's other frame), and the left edge that
// centres the lines in the chart's column. key names the chart's plot on the metrics.
export function yTitleOf(context, metrics, key, text) {
    const column = metrics.yTitles?.[key];
    if (!column) {
        return { lines: text ? [text] : [], left: 0 };
    }
    const lines = text === column.text ? column.lines : yTitleLines(context, text, metrics.fonts, column.span);
    return { lines, left: column.left + Math.max(0, column.n - lines.length) * metrics.titleLine / 2 };
}

// A y title's lines, each rotated -90 degrees to read upwards: B the widest line, its top at
// max(plot.y, plot.y + plot.h / 2 - B / 2), each line centred within B along the rotated axis and
// at left + titleLine · (i + 0.5) across it, the first line leftmost, as ChartYTitle's text-center
// (DEC-190).
export function drawYTitle(context, metrics, plot, lines, left, alpha) {
    if (lines.length === 0) {
        return;
    }
    const { fonts, titleLine } = metrics;
    context.globalAlpha = alpha;
    context.fillStyle = tokens.text;
    context.font = `${fonts.title}px ${tokens.fontSans}`;
    context.textAlign = "center";
    context.textBaseline = "middle";
    const widest = Math.max(...lines.map((line) => context.measureText(line).width));
    const centre = Math.max(plot.y, plot.y + plot.h / 2 - widest / 2) + widest / 2;
    lines.forEach((line, i) => {
        context.save();
        context.translate(left + titleLine * (i + 0.5), centre);
        context.rotate(-Math.PI / 2);
        context.fillText(line, 0, 0);
        context.restore();
    });
}

// The y tick labels of a frame, as drawn.
function yTickLabels(frame) {
    const kind = frame?.l[Layout.KindIndex];
    const g = frame?.g;
    if (kind === KindPaths) {
        // Both charts' labels, added ends included (spec Q-027 rule 9): the plots share the
        // gutter, sized as Lab02StageSvg's from the same texts.
        return endLabels(ticks(g[2], g[3], 5), g[2], g[3], false, false).texts
            .concat(endLabels(logTicks(g[6], g[7]), g[6], g[7], true, false).texts);
    }
    if (kind === KindMeans) {
        // The histogram's labels and the Source chart's, added ends included (spec Q-045, A1):
        // the plots share the gutter.
        return endLabels(ticks(g[2], g[3], 5).filter((tick) => tick > 0), g[2], g[3], false, false).texts
            .concat(endLabels(ticks(g[6], g[7], 5).filter((tick) => tick > 0), g[6], g[7], false, false).texts);
    }
    if (kind !== KindContinuous && kind !== KindDiscrete) {
        return [];
    }
    // LAB01's labels, added ends included (spec Q-045, A1, F5), as distributions.js draws them:
    // no y axis counts (a Frequency bar is a share, A3).
    return endLabels(ticks(g[2], g[3], 5).filter((tick) => tick > 0), g[2], g[3], false, false).texts;
}

// The two small plots under a main plot (spec Q-017, Q-020, Q-022, Stage module), shared by the
// intervals kind (coverage left, bias right), the tests kind (power left, families right) and the
// walks kind (positions left, time above 0 right). From top, the top of their area (the main
// plot's labels, title and the chart gap above it), each plot sits under PadTop (its SVG frame's
// pt-2, spec Q-047, H3; side by side one for the row), a heading row of one title line and then
// its caption row: captionLeft and captionRight high (for the intervals kind the heading's mb-1
// (0.25rem), no caption row; for the walks, tests and Monte Carlo kinds the heading's mb-1, the
// caption row and its gap, spec Q-047, H4b - the tests kind's families row and the Monte Carlo
// kind's rows their wrap, spec Q-025, F22), each a height in px or a function
// (plotWidth, columnWidth) giving one: its plot's width and the width its caption wraps at, the
// column side by side and the chart stacked (spec Q-050, B6). From a 768 px viewport (wideQuery,
// never the stage width) they sit side by side, each column its SVG frame's content box
// ((chart + PadRight − ChartGapRem) / 2 − PadRight, each frame with its own pr-3) with its own
// gutter (the y title's column, its widest label and two column gaps), each plot its height in
// units at its own width (viewBox units relative to a width of 800; spec Q-047, H4c) and both
// caption rows the larger; below it they stack at full width with one shared gutter (the widest
// of both label sets, the larger title column), so their x axes line up, each with its own
// caption row. titleLeft and titleRight, when given (LAB04, LAB05), are the plots' y titles: their
// columns step as yTitleColumns does and yTitles holds them (spec Q-025, DEC-190; LAB06 and LAB07
// spec Q-026); without them a column is one title line. minPlotPx, when given (LAB12), is a plot's
// least height: a shorter plot is stretched to it. The trailing options (spec Q-050, A2-A4):
// xTitle [left, right] (default both true) - a plot without an x title reserves no title line
// under its x labels (LAB09's decomposition); ownTitleColumns (default off; LAB08, LAB09) - each
// plot's y-title column steps on its own, as the SVG's ChartYTitle.LinesFor per chart at the
// shared label width: stacked, each plot has its own gutter (its title lines, the widest of both
// label sets and two column gaps), x, width and height; side by side, each title steps at the plot
// width a gutter with the widest of both label sets leaves, each gutter keeping its own labels.
export function measureSmallPair(context, chart, fonts, top, labelsLeft, labelsRight, unitsLeft, unitsRight,
    captionLeft, captionRight, titleLeft = null, titleRight = null, minPlotPx = 0,
    { xTitle = [true, true], ownTitleColumns = false } = {}) {
    const rem = tokens.rootPx;
    const columnGap = ColumnGapRem * rem;
    const chartGap = ChartGapRem * rem;
    const titleLine = fonts.title * TitleLeading;
    const tickRow = fonts.tick * TickLeading;
    const tickSpan = XLabelGapRem * rem + tickRow;
    const leftUnder = tickSpan + (xTitle[0] ? titleLine : 0);
    const rightUnder = tickSpan + (xTitle[1] ? titleLine : 0);
    const leftUnits = Math.max(0, unitsLeft);
    const rightUnits = Math.max(0, unitsRight);
    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    const leftLabels = labelColumnPx(labelsLeft);
    const rightLabels = labelColumnPx(labelsRight);
    const bothLabels = labelColumnPx(labelsLeft.concat(labelsRight));
    const rowOf = (caption, plotWidth, columnWidth) =>
        typeof caption === "function" ? caption(plotWidth, columnWidth) : caption;
    const plotHeight = (units, unit) => units > 0 ? Math.max(units * unit, minPlotPx) : 0;
    let secondPlot;
    let thirdPlot;
    let height;
    let secondCaptionRow;
    let thirdCaptionRow;
    let yTitles;
    if (wideQuery.matches) {
        // Each column is its SVG frame's content box: chart plus the stage's PadRight is both frames
        // and the gap, and each frame keeps its own pr-3 (PadRight) (spec Q-047, H4c).
        const column = Math.max(0, (chart + PadRight - chartGap) / 2 - PadRight);
        const rightLeft = column + PadRight + chartGap;
        // The plot width a title steps at: its own gutter's, or under ownTitleColumns the one a
        // gutter with the widest of both label sets leaves (spec Q-050, A4).
        const stepWidth = (lines, ownWidth) => ownTitleColumns
            ? column - Math.min(titleLine * lines + bothLabels + 2 * columnGap, column / 2)
            : ownWidth;
        const { lines: [leftLines, rightLines], leftGutter, rightGutter, leftWidth, rightWidth } =
            yTitleColumns(context, fonts, [1, 1], ([leftLines, rightLines]) => {
                const leftGutter = Math.min(titleLine * leftLines + leftLabels + 2 * columnGap, column / 2);
                const rightGutter = Math.min(titleLine * rightLines + rightLabels + 2 * columnGap, column / 2);
                const leftWidth = column - leftGutter;
                const rightWidth = column - rightGutter;
                return {
                    leftGutter,
                    rightGutter,
                    leftWidth,
                    rightWidth,
                    titles: [
                        titleSpans(titleLeft, plotHeight(leftUnits, stepWidth(leftLines, leftWidth) / ViewBoxWidth), tickSpan),
                        titleSpans(titleRight, plotHeight(rightUnits, stepWidth(rightLines, rightWidth) / ViewBoxWidth), tickSpan),
                    ],
                };
            });
        const captionRow = Math.max(rowOf(captionLeft, leftWidth, column), rowOf(captionRight, rightWidth, column));
        const smallTop = top + PadTop + titleLine + captionRow;
        // Each plot is sized by its own width, as its SVG frame's (spec Q-047, H4c).
        secondPlot = { x: leftGutter, y: smallTop, w: leftWidth, h: plotHeight(leftUnits, leftWidth / ViewBoxWidth), left: 0 };
        thirdPlot = { x: rightLeft + rightGutter, y: smallTop, w: rightWidth, h: plotHeight(rightUnits, rightWidth / ViewBoxWidth), left: rightLeft };
        height = smallTop + Math.max(secondPlot.h + leftUnder, thirdPlot.h + rightUnder);
        secondCaptionRow = captionRow;
        thirdCaptionRow = captionRow;
        yTitles = {
            secondPlot: yTitleColumn(context, fonts, titleLeft, secondPlot.h + tickSpan, leftLines, 0),
            thirdPlot: yTitleColumn(context, fonts, titleRight, thirdPlot.h + tickSpan, rightLines, rightLeft),
        };
    } else if (ownTitleColumns) {
        // Each plot its own title column and gutter over the widest of both label sets, as the
        // SVG's per-chart ChartYTitle.LinesFor (spec Q-050, A4).
        const { lines: [leftLines, rightLines], leftGutter, rightGutter, leftWidth, rightWidth } =
            yTitleColumns(context, fonts, [1, 1], ([leftLines, rightLines]) => {
                const leftGutter = Math.min(titleLine * leftLines + bothLabels + 2 * columnGap, chart / 2);
                const rightGutter = Math.min(titleLine * rightLines + bothLabels + 2 * columnGap, chart / 2);
                const leftWidth = chart - leftGutter;
                const rightWidth = chart - rightGutter;
                return {
                    leftGutter,
                    rightGutter,
                    leftWidth,
                    rightWidth,
                    titles: [
                        titleSpans(titleLeft, plotHeight(leftUnits, leftWidth / ViewBoxWidth), tickSpan),
                        titleSpans(titleRight, plotHeight(rightUnits, rightWidth / ViewBoxWidth), tickSpan),
                    ],
                };
            });
        secondCaptionRow = rowOf(captionLeft, leftWidth, chart);
        thirdCaptionRow = rowOf(captionRight, rightWidth, chart);
        secondPlot = { x: leftGutter, y: top + PadTop + titleLine + secondCaptionRow, w: leftWidth, h: plotHeight(leftUnits, leftWidth / ViewBoxWidth), left: 0 };
        const rightTop = secondPlot.y + secondPlot.h + leftUnder + chartGap + PadTop + titleLine + thirdCaptionRow;
        thirdPlot = { x: rightGutter, y: rightTop, w: rightWidth, h: plotHeight(rightUnits, rightWidth / ViewBoxWidth), left: 0 };
        height = rightTop + thirdPlot.h + rightUnder;
        yTitles = {
            secondPlot: yTitleColumn(context, fonts, titleLeft, secondPlot.h + tickSpan, leftLines, 0),
            thirdPlot: yTitleColumn(context, fonts, titleRight, thirdPlot.h + tickSpan, rightLines, 0),
        };
    } else {
        const { lines: [lines], gutter, plotWidth, unit } = yTitleColumns(context, fonts, [1], ([lines]) => {
            const gutter = Math.min(titleLine * lines + bothLabels + 2 * columnGap, chart / 2);
            const plotWidth = chart - gutter;
            const unit = plotWidth / ViewBoxWidth;
            return {
                gutter,
                plotWidth,
                unit,
                titles: [titleSpans(titleLeft, plotHeight(leftUnits, unit), tickSpan).concat(titleSpans(titleRight, plotHeight(rightUnits, unit), tickSpan))],
            };
        });
        secondCaptionRow = rowOf(captionLeft, plotWidth, chart);
        thirdCaptionRow = rowOf(captionRight, plotWidth, chart);
        secondPlot = { x: gutter, y: top + PadTop + titleLine + secondCaptionRow, w: plotWidth, h: plotHeight(leftUnits, unit), left: 0 };
        const rightTop = secondPlot.y + secondPlot.h + leftUnder + chartGap + PadTop + titleLine + thirdCaptionRow;
        thirdPlot = { x: gutter, y: rightTop, w: plotWidth, h: plotHeight(rightUnits, unit), left: 0 };
        height = rightTop + thirdPlot.h + rightUnder;
        yTitles = {
            secondPlot: yTitleColumn(context, fonts, titleLeft, secondPlot.h + tickSpan, lines, 0),
            thirdPlot: yTitleColumn(context, fonts, titleRight, thirdPlot.h + tickSpan, lines, 0),
        };
    }
    return { secondPlot, thirdPlot, height, secondCaptionRow, thirdCaptionRow, yTitles };
}

function paint(stage, now) {
    stage.dirty = false;
    if (!stage.target) {
        return;
    }

    const metrics = measure(stage);
    const ratio = window.devicePixelRatio || 1;
    metrics.ratio = ratio;
    if (metrics.width <= 0) {
        return;
    }
    stage.metrics = metrics;
    // The handle a drag holds, which a kind draws grown (spec Q-066, drag); null for none.
    metrics.dragging = stage.drag ? stage.drag.handle : null;

    const canvas = stage.canvas;
    // The height follows the gutter (the widest y label), so a frame with other labels resizes too.
    if (Math.abs(metrics.width - stage.cssWidth) >= 0.5 || Math.abs(metrics.height - (stage.cssHeight ?? 0)) >= 0.5
        || ratio !== stage.pixelRatio) {
        stage.cssWidth = metrics.width;
        stage.cssHeight = metrics.height;
        stage.pixelRatio = ratio;
        canvas.style.height = `${metrics.height}px`;
        canvas.width = Math.round(metrics.width * ratio);
        canvas.height = Math.round(metrics.height * ratio);
    }

    const context = stage.context;
    context.setTransform(ratio, 0, 0, ratio, 0, 0);
    context.clearRect(0, 0, metrics.width, metrics.height);

    const tween = stage.tween;
    if (!tween) {
        stage.shown = stage.target;
        drawFrame(context, metrics, stage.target, 1, stage.canvas);
        drawTag(stage, metrics, now);
        drawOverlay(stage, metrics);
        return;
    }

    const t = Math.min(1, Math.max(0, (now - tween.start) / tween.duration));
    const e = easeOutCubic(t);
    if (t >= 1) {
        stage.tween = null;
        stage.shown = stage.target;
        drawFrame(context, metrics, stage.target, 1, stage.canvas);
        drawTag(stage, metrics, now);
        drawOverlay(stage, metrics);
        return;
    }

    // No tween frame paints the tag (DEC-44); a tag that came with the tween's target starts
    // its fade once the tween is over.
    stage.tagFading = false;
    if (stage.tagSince !== null) {
        stage.tagSince = now;
    }

    if (tween.kind === TransitionCrossFade) {
        stage.shown = e < 0.5 ? tween.from : tween.to;
        drawFrame(context, metrics, tween.from, 1 - e, stage.canvas);
        drawFrame(context, metrics, tween.to, e, stage.canvas);
        return;
    }

    stage.shown = between(tween.from, tween.to, e, tween.kind);
    drawFrame(context, metrics, stage.shown, 1, stage.canvas);
}

export function crisp(value) {
    return Math.round(value) + 0.5;
}

// One frame of whatever kind, at alpha: the dispatch on layout [1].
function drawFrame(context, metrics, frame, alpha, canvas) {
    kindModule(frame.l[Layout.KindIndex]).draw(context, metrics, frame, alpha, canvas);
}

// A plot map (spec Q-014): the plot and its linear mappings from data units to canvas px.
export function linearMap(plot, xMin, xMax, yMin, yMax) {
    return {
        plot,
        X: (v) => plot.x + ((v - xMin) / (xMax - xMin)) * plot.w,
        Y: (v) => plot.y + plot.h - ((v - yMin) / (yMax - yMin)) * plot.h,
    };
}

// count bars packed at g[at + 3i + 0..2] as x0, x1, height, mapped onto map's plot: the
// rectangles that have a height, as drawGrid and paintBars take them.
export function barRects(g, at, count, map) {
    const { X, Y, plot } = map;
    const bottom = plot.y + plot.h;
    const bars = [];
    for (let i = 0; i < count; i++) {
        const bar = at + Lab01Layout.BarStride * i;
        const x0 = X(g[bar]);
        const x1 = X(g[bar + 1]);
        const top = Y(g[bar + 2]);
        const width = Math.max(0, x1 - x0);
        const height = Math.max(0, bottom - top);
        if (height > 0) {
            bars.push({ x0, top, width, height });
        }
    }
    return bars;
}

// The sample: one bar each, filled (55 %) and outlined; with a bar-edge glow, the top edges glow
// as one path.
export function paintBars(context, metrics, bars, alpha) {
    context.fillStyle = tokens.empirical;
    context.strokeStyle = tokens.empiricalEdge;
    context.lineWidth = tokens.strokeBarEdge;
    for (const bar of bars) {
        context.globalAlpha = alpha * 0.55;
        context.fillRect(bar.x0, bar.top, bar.width, bar.height);
        context.globalAlpha = alpha;
        context.strokeRect(bar.x0 + 0.5, bar.top + 0.5, Math.max(0, bar.width - 1), Math.max(0, bar.height - 1));
    }
    if (bars.length > 0 && glow(context, metrics, tokens.empirical, tokens.glowBarEdge, tokens.glowLineAlpha)) {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.empirical;
        context.beginPath();
        for (const bar of bars) {
            context.moveTo(bar.x0, bar.top + 0.5);
            context.lineTo(bar.x0 + bar.width, bar.top + 0.5);
        }
        context.stroke();
        noGlow(context);
    }
}

// Theory as outlined markers (a pmf): count points packed at g[at + 2j + 0..1] as x, y on map,
// a point whose y is not finite skipped.
export function strokeMarkers(context, metrics, g, at, count, map, alpha) {
    const { X, Y } = map;
    const radius = 5 * metrics.scale;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeTheory;
    if (glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha)) {
        // One path, so the halo is drawn once for all markers.
        context.beginPath();
        for (let j = 0; j < count; j++) {
            const point = at + Lab01Layout.PointStride * j;
            if (!Number.isFinite(g[point + 1])) {
                continue;
            }
            const x = X(g[point]);
            const y = Y(g[point + 1]);
            context.moveTo(x + radius, y);
            context.arc(x, y, radius, 0, Math.PI * 2);
        }
        context.stroke();
        noGlow(context);
    } else {
        for (let j = 0; j < count; j++) {
            const point = at + Lab01Layout.PointStride * j;
            if (!Number.isFinite(g[point + 1])) {
                continue;
            }
            context.beginPath();
            context.arc(X(g[point]), Y(g[point + 1]), radius, 0, Math.PI * 2);
            context.stroke();
        }
    }
}

// Theory as the dashed curve (a pdf): count points packed at g[at + 2j + 0..1] as x, y on map,
// a point whose y is not finite skipped.
export function strokeCurve(context, metrics, g, at, count, map, alpha) {
    const { X, Y } = map;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.lineJoin = "round";
    context.beginPath();
    let started = false;
    for (let j = 0; j < count; j++) {
        const point = at + Lab01Layout.PointStride * j;
        if (!Number.isFinite(g[point + 1])) {
            continue;
        }
        const x = X(g[point]);
        const y = Y(g[point + 1]);
        if (started) {
            context.lineTo(x, y);
        } else {
            context.moveTo(x, y);
            started = true;
        }
    }
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// The stage tag (spec Q-009, rule 18) over the target frame, from its layout's shared header
// (layout v3 and on: the same indices for every kind, so one drawTag serves them all): nothing for
// TagNone, for a preview whose prefix is not below k, or on a compact stage. Its opacity is the
// fade-in's progress over the UI motion token, 1 under reduced motion.
function drawTag(stage, metrics, now) {
    stage.tagFading = false;
    const l = stage.target.l;
    const kind = l[Layout.TagKindIndex];
    const progress = l[Layout.ProgressIndex];
    const prefix = l[Layout.PrefixIndex];
    if (metrics.compact || kind === TagNone || stage.tagSince === null
        || (kind === TagPreview && !(prefix < progress))) {
        return;
    }

    const data = stage.canvas.dataset;
    const template = kind === TagUpdating ? data.tagUpdating
        : wideQuery.matches ? data.tagPreviewWide : data.tagPreviewNarrow;
    if (!template) {
        return;
    }
    // Sans text: grouped with U+00A0 (plainProse, spec Q-025, F11; LAB06 and LAB07 spec Q-026).
    const text = template.replace("{0}", plainProse(prefix)).replace("{1}", plainProse(progress));

    let opacity = 1;
    if (!reducedMotion() && tokens.uiMs > 0) {
        opacity = Math.min(1, Math.max(0, (now - stage.tagSince) / tokens.uiMs));
        stage.tagFading = opacity < 1;
    }
    if (opacity <= 0) {
        return;
    }

    drawPlotTag(stage.context, metrics.plot, text, opacity);
}

// A tag's pill at plot's top right (spec Q-069, A1; drawTag's since spec Q-009): text in the
// warning colour at TagRem on a solid surface pill with a hairline in the border colour, inset
// TagInsetRem from the plot's top and right edges (never left of its left edge), at opacity. A kind
// draws its own held-panel tags with it.
export function drawPlotTag(context, plot, text, opacity) {
    if (!text || !(opacity > 0)) {
        return;
    }
    const rem = tokens.rootPx;
    const size = TagRem * rem;
    const padX = TagPadXRem * rem;
    const padY = TagPadYRem * rem;
    const inset = TagInsetRem * rem;
    context.save();
    context.globalAlpha = opacity;
    context.font = `${size}px ${tokens.fontSans}`;
    const width = context.measureText(text).width + 2 * padX;
    const height = size * TitleLeading + 2 * padY;
    const x = Math.max(plot.x, plot.x + plot.w - inset - width);
    const y = plot.y + inset;

    // The pill: solid surface, a hairline in the border colour so it reads over the stage's own
    // surface where no bar is behind it.
    context.beginPath();
    if (typeof context.roundRect === "function") {
        context.roundRect(x, y, width, height, height / 2);
    } else {
        context.rect(x, y, width, height);
    }
    context.fillStyle = tokens.surface;
    context.fill();
    context.strokeStyle = tokens.border;
    context.lineWidth = 1;
    context.stroke();

    context.fillStyle = tokens.warning;
    context.textAlign = "center";
    context.textBaseline = "middle";
    context.fillText(text, x + width / 2, y + height / 2);
    context.restore();
}

export function clampView(value, size) {
    return Math.min(Math.max(value, -MaxOverflow), size + MaxOverflow);
}

// A dashed theory line through the points (the E[X] line, the reference line): 2px, the line
// glow (dark only).
export function strokeTheoryLine(context, metrics, points, alpha) {
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash([8, 5]);
    context.beginPath();
    context.moveTo(points[0], points[1]);
    context.lineTo(points[2], points[3]);
    context.stroke();
    context.setLineDash([]);
    if (glowing) {
        noGlow(context);
    }
}

// A band centre ∓ half-width through the points xs (data units, ascending) on map, clipped to
// its plot: the theory role as a fill at --quant-band-fill-alpha, no glow, with 1px full-colour
// theory edges (DEC-51). LAB02's band and LAB04's coverage band.
export function paintBand(context, map, xs, centres, halves, alpha) {
    const count = xs.length;
    if (count < 1) {
        return;
    }

    const upper = [];
    const lower = [];
    for (let i = 0; i < count; i++) {
        const x = map.X(xs[i]);
        upper.push(x, map.Y(centres[i] + halves[i]));
        lower.push(x, map.Y(centres[i] - halves[i]));
    }

    context.save();
    context.beginPath();
    context.rect(map.plot.x, map.plot.y, map.plot.w, map.plot.h);
    context.clip();

    const fill = withAlpha(tokens.theory, tokens.bandFillAlpha);
    context.globalAlpha = fill ? alpha : alpha * tokens.bandFillAlpha;
    context.fillStyle = fill ?? tokens.theory;
    context.beginPath();
    context.moveTo(upper[0], upper[1]);
    for (let i = 2; i < upper.length; i += 2) {
        context.lineTo(upper[i], upper[i + 1]);
    }
    for (let i = lower.length - 2; i >= 0; i -= 2) {
        context.lineTo(lower[i], lower[i + 1]);
    }
    context.closePath();
    context.fill();

    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = 1;
    context.setLineDash([]);
    context.beginPath();
    for (const edge of [upper, lower]) {
        context.moveTo(edge[0], edge[1]);
        for (let i = 2; i < edge.length; i += 2) {
            context.lineTo(edge[i], edge[i + 1]);
        }
    }
    context.stroke();
    context.restore();
}

// A plot's axes, ticks, tick labels (thinned as LAB01's) and titles; the x title in its line
// under the labels' row. yTitle is lines (spec Q-025, Q-026: yTitleOf's), drawn by drawYTitle in
// the column whose left edge is yTitleX. ends, when given (LAB02's paths kind, spec Q-027 rule 9),
// is { x, y }, each endLabels()' result for that axis's ticks: its texts are drawn and clearEnds()
// runs before thin(); without it every label is plain() and thin() runs alone.
export function drawPlotAxes(context, metrics, map, xTicks, yTicks, xTitle, yTitle, alpha, yTitleX = 0, ends = null) {
    const { plot } = map;
    const { scale, compact } = metrics;
    const bottom = plot.y + plot.h;
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.textMuted;
    context.lineWidth = tokens.strokeAxis;
    context.setLineDash([]);
    context.beginPath();
    context.moveTo(plot.x, crisp(bottom));
    context.lineTo(plot.x + plot.w, crisp(bottom));
    context.moveTo(crisp(plot.x), plot.y);
    context.lineTo(crisp(plot.x), bottom);
    for (const tick of xTicks) {
        const x = crisp(map.X(tick));
        context.moveTo(x, bottom);
        context.lineTo(x, bottom + TickLength * scale);
    }
    for (const tick of yTicks) {
        const y = crisp(map.Y(tick));
        context.moveTo(plot.x - TickLength * scale, y);
        context.lineTo(plot.x, y);
    }
    context.stroke();
    if (compact) {
        return;
    }

    const { fonts, titleLine, tickRow } = metrics;
    const rem = tokens.rootPx;
    context.fillStyle = tokens.textMuted;
    context.font = `${fonts.tick}px ${tokens.fontMono}`;
    context.textBaseline = "middle";
    // clearEnds() then thin() on the kept labels, mapped back to indices of all (with ends only).
    const visible = (axis, positions, widths, length, gap) => {
        if (!axis) {
            return thin(positions, widths, length, gap);
        }
        const kept = clearEnds(positions, widths, length, gap, axis.low, axis.high);
        return thin(kept.map((i) => positions[i]), kept.map((i) => widths[i]), length, gap).map((k) => kept[k]);
    };
    const xLabels = ends ? ends.x.texts : xTicks.map(plain);
    const xWidths = xLabels.map((label) => context.measureText(label).width);
    const xRow = bottom + XLabelGapRem * rem + tickRow / 2;
    context.textAlign = "center";
    for (const i of visible(ends?.x, xTicks.map((tick) => map.X(tick) - plot.x), xWidths, plot.w, ThinGapRem * rem)) {
        const half = xWidths[i] / 2 + 2;
        const x = Math.min(Math.max(map.X(xTicks[i]), half), metrics.width - half);
        context.fillText(xLabels[i], x, xRow);
    }

    const yLabels = ends ? ends.y.texts : yTicks.map(plain);
    context.textAlign = "end";
    for (const i of visible(ends?.y, yTicks.map((tick) => bottom - map.Y(tick)), yTicks.map(() => tickRow), plot.h, YThinGapRem * rem)) {
        context.fillText(yLabels[i], plot.x - ColumnGapRem * rem, map.Y(yTicks[i]));
    }

    context.fillStyle = tokens.text;
    context.font = `${fonts.title}px ${tokens.fontSans}`;
    context.textAlign = "center";
    context.fillText(xTitle ?? "", plot.x + plot.w / 2, bottom + XLabelGapRem * rem + tickRow + titleLine / 2);
    drawYTitle(context, metrics, plot, yTitle, yTitleX, alpha);
    context.textBaseline = "alphabetic";
}

// Lines of text centred in a rect { x, y, w, h } - a plot, or LAB02's whole Error chart area
// (spec Q-025, F13, DEC-191) - at the chart caption size, muted, as the Cauchy empty state, on a
// solid surface backing so a line through the centre (E[X], the reference) does not cross it. Each
// line wraps (wrapCaption) within the rect's width less the padding; the backing fits the widest
// wrapped line and the line count and may run past the rect over axes, ticks and titles; nothing
// is clipped and the canvas height is untouched.
export function drawPlotText(context, metrics, rect, lines, alpha) {
    const texts = lines.filter((line) => line);
    if (metrics.compact || texts.length === 0) {
        return;
    }

    const rem = tokens.rootPx;
    const size = tokens.captionRem * rem;
    const leading = size * TitleLeading;
    const padX = TagPadXRem * rem;
    context.font = `${size}px ${tokens.fontSans}`;
    const wrapped = texts.flatMap((text) => wrapCaption(context, text, Math.max(0, rect.w - 2 * padX)));
    const width = Math.max(...wrapped.map((text) => context.measureText(text).width)) + 2 * padX;
    const height = leading * wrapped.length + 2 * TagPadYRem * rem;
    const centreX = rect.x + rect.w / 2;
    const centreY = rect.y + rect.h / 2;
    context.globalAlpha = alpha;
    context.fillStyle = tokens.surface;
    context.fillRect(centreX - width / 2, centreY - height / 2, width, height);

    context.fillStyle = tokens.textMuted;
    context.textAlign = "center";
    context.textBaseline = "middle";
    const top = centreY - (leading * (wrapped.length - 1)) / 2;
    wrapped.forEach((text, i) => context.fillText(text, centreX, top + i * leading));
    context.textBaseline = "alphabetic";
}

// A plot's mapping from data units to canvas px, clamped to MaxOverflow viewBox units past the
// plot (finite coordinates only; nothing here draws a chevron).
export function clampedMap(plot, xMin, xMax, yMin, yMax) {
    const scale = plot.w / ViewBoxWidth;
    const height = scale > 0 ? plot.h / scale : 0;
    return {
        plot,
        X: (v) => plot.x + clampView((v - xMin) / (xMax - xMin) * ViewBoxWidth, ViewBoxWidth) * scale,
        Y: (v) => plot.y + clampView(height - (v - yMin) / (yMax - yMin) * height, height) * scale,
    };
}

// A small plot's heading in its row above the plot, at its column's left edge.
export function drawHeading(context, metrics, plot, text, alpha) {
    if (!text) {
        return;
    }
    context.globalAlpha = alpha;
    context.fillStyle = tokens.text;
    context.font = `${metrics.fonts.title}px ${tokens.fontSans}`;
    context.textAlign = "start";
    context.textBaseline = "middle";
    context.fillText(text, plot.left ?? 0, plot.y - metrics.titleLine / 2);
    context.textBaseline = "alphabetic";
}

// A horizontal theory or reference line across a plot at data y: colour, width and dash.
export function strokeLevel(context, metrics, map, y, color, width, dash, cap, alpha, glowing) {
    const { plot } = map;
    const py = map.Y(y);
    if (!(py >= plot.y - 0.5 && py <= plot.y + plot.h + 0.5)) {
        return;
    }
    context.save();
    context.globalAlpha = alpha;
    context.strokeStyle = color;
    context.lineWidth = width;
    context.lineCap = cap;
    const glow_ = glowing && glow(context, metrics, color, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash(dash);
    context.beginPath();
    context.moveTo(plot.x, width % 2 === 1 ? crisp(py) : py);
    context.lineTo(plot.x + plot.w, width % 2 === 1 ? crisp(py) : py);
    context.stroke();
    context.setLineDash([]);
    if (glow_) {
        noGlow(context);
    }
    context.restore();
}

// End labels inside a plot, right-aligned at its right edge minus one column gap, each just above
// its line's y, kept apart by spread() (at least one caption line between label tops, inside the
// plot). labels: { text, y (data units), color }; one whose text or y is missing is not drawn.
// Each label is backed by a surface rectangle at 0.85 of alpha (its width + 4 px, one caption
// line), as drawTestsPlot's counters are, so a line under it does not strike it through (F20).
export function drawEndLabels(context, metrics, map, labels, alpha) {
    const shown = labels.filter((label) => label.text && Number.isFinite(label.y));
    if (shown.length === 0) {
        return;
    }
    const { plot } = map;
    const { captionSize, captionLine } = metrics;
    const tops = spread(shown.map((label) => map.Y(label.y) - plot.y - captionLine), Math.max(0, plot.h - captionLine), captionLine);
    const x = plot.x + plot.w - ColumnGapRem * tokens.rootPx;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    context.textAlign = "end";
    context.textBaseline = "middle";
    shown.forEach((label, i) => {
        const top = plot.y + tops[i];
        const width = context.measureText(label.text).width;
        context.globalAlpha = alpha * 0.85;
        context.fillStyle = tokens.surface;
        context.fillRect(x - width - 2, top, width + 4, captionLine);
        context.globalAlpha = alpha;
        context.fillStyle = label.color;
        context.fillText(label.text, x, top + captionLine / 2);
    });
    context.textBaseline = "alphabetic";
}

// The fixed-size marks, in px: the latest triangle's half-width and height, a chevron's arm, the
// ring's and the dot's radius.
export const TestsTriangleHalf = 4;
export const TestsTriangleHeight = 7;
export const TestsChevronArm = 3;

export const InverseRootTwoPi = 1 / Math.sqrt(2 * Math.PI);

// A theory curve through count points packed at g[at + 2j + 0..1] as x, y on map: 2px in the
// theory role with dash and cap (dashed [8, 5], dotted [0, 5] round), the line glow (dark only).
export function strokeTestsCurve(context, metrics, g, at, count, map, dash, cap, alpha) {
    if (count < 1) {
        return;
    }
    context.save();
    context.globalAlpha = alpha;
    context.strokeStyle = tokens.theory;
    context.lineWidth = tokens.strokeLine;
    context.lineCap = cap;
    context.lineJoin = "round";
    const glowing = glow(context, metrics, tokens.theory, tokens.glowLineBlur, tokens.glowLineAlpha);
    context.setLineDash(dash);
    context.beginPath();
    let started = false;
    for (let j = 0; j < count; j++) {
        const point = at + TestsLayout.PointStride * j;
        if (!Number.isFinite(g[point]) || !Number.isFinite(g[point + 1])) {
            continue;
        }
        const x = map.X(g[point]);
        const y = map.Y(g[point + 1]);
        if (started) {
            context.lineTo(x, y);
        } else {
            context.moveTo(x, y);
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

// An open chevron at (x, y) pointing out of a plot (side −1 left, +1 right), arm px long.
export function traceChevron(context, x, y, side, arm) {
    context.moveTo(x - side * arm, y - arm);
    context.lineTo(x, y);
    context.lineTo(x - side * arm, y + arm);
}

// A small plot's heading in its row above the plot's caption row (spec Q-020: each small plot has
// a heading row and then one caption row).
export function drawTestsHeading(context, metrics, plot, text, alpha, captionRow = metrics.captionLine) {
    drawHeading(context, metrics, { left: plot.left, y: plot.y - captionRow }, text, alpha);
}

// A line of text in the caption row above a plot, at its left edge, at the chart caption size in
// text-muted, its middle at y (by default half a caption line above the plot).
export function drawCaptionRow(context, metrics, plot, text, alpha, y = plot.y - metrics.captionLine / 2) {
    if (!text) {
        return;
    }
    context.globalAlpha = alpha;
    context.fillStyle = tokens.textMuted;
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    context.textAlign = "start";
    context.textBaseline = "middle";
    context.fillText(text, plot.x, y);
    context.textBaseline = "alphabetic";
}

// The middle of a one-line caption row above a plot (spec Q-047, H4b): centred in CaptionRowRem
// above the CaptionGapRem gap over the plot.
export function captionRowMiddle(plot) {
    return plot.y - (CaptionGapRem + CaptionRowRem / 2) * tokens.rootPx;
}

// FIN-03's P or Q pill with its top-left corner at (x, y) (spec Q-042, rule 7), the shape of
// LabMeasureBadge and LabMeasurePillSvg: the letter at the chart caption size in colour
// (tokens.measureP or tokens.measureQ), centred on a surface pill one caption line tall and at
// least as wide, with a 1px outline in the same colour. Returns the pill's width, so a kind can
// place what follows it; the kind decides where and from which data it draws (Q-035).
export function drawMeasurePill(context, x, y, letter, colour, tokens) {
    const rem = tokens.rootPx;
    const size = tokens.captionRem * rem;
    const height = size * TitleLeading;
    context.save();
    context.font = `500 ${size}px ${tokens.fontSans}`;
    const width = Math.max(height, context.measureText(letter).width + 2 * MeasurePillPadXRem * rem);
    context.beginPath();
    if (typeof context.roundRect === "function") {
        context.roundRect(x, y, width, height, height / 2);
    } else {
        context.rect(x, y, width, height);
    }
    context.fillStyle = tokens.surface;
    context.fill();
    context.strokeStyle = colour;
    context.lineWidth = 1;
    context.stroke();
    context.fillStyle = colour;
    context.textAlign = "center";
    context.textBaseline = "middle";
    context.fillText(letter, x + width / 2, y + height / 2);
    context.restore();
    return width;
}

// Bars [x0, x1, height] on map, each clipped to [xMin, xMax]: the rectangles that have a height,
// as drawGrid and paintBars take them.
export function walksBarRects(bars, map, xMin, xMax) {
    const bottom = map.plot.y + map.plot.h;
    const rects = [];
    for (const [from, to, height] of bars) {
        if (!(height > 0) || !Number.isFinite(from) || !Number.isFinite(to)) {
            continue;
        }
        const a = Math.max(from, xMin);
        const b = Math.min(to, xMax);
        if (!(b > a)) {
            continue;
        }
        const x0 = map.X(a);
        const top = map.Y(height);
        const rect = { x0, top, width: Math.max(0, map.X(b) - x0), height: Math.max(0, bottom - top) };
        if (rect.height > 0) {
            rects.push(rect);
        }
    }
    return rects;
}

// The counters "◂ {k} below" and "above {k} ▸" at a plot's bottom corners, each only when its
// count is above 0, at the chart caption size in text-muted on a surface backing (LAB05's) unless
// backed is false (LAB08's short plots, UI-4).
export function drawWalksCounters(context, metrics, plot, below, above, data, alpha, backed = true) {
    const { captionSize, captionLine } = metrics;
    const gap = ColumnGapRem * tokens.rootPx;
    const y = plot.y + plot.h - captionLine / 2 - 2;
    context.font = `${captionSize}px ${tokens.fontSans}`;
    context.textBaseline = "middle";
    const counters = [
        { count: below, text: (data.counterBelow ?? "").replace("{0}", plainProse(below)), x: plot.x + gap / 2, align: "start" },
        { count: above, text: (data.counterAbove ?? "").replace("{0}", plainProse(above)), x: plot.x + plot.w - gap / 2, align: "end" },
    ];
    for (const counter of counters) {
        if (!(counter.count > 0) || !counter.text) {
            continue;
        }
        const width = context.measureText(counter.text).width;
        const left = counter.align === "start" ? counter.x : counter.x - width;
        if (backed) {
            context.globalAlpha = alpha * 0.85;
            context.fillStyle = tokens.surface;
            context.fillRect(left - 2, y - captionLine / 2, width + 4, captionLine);
        }
        context.globalAlpha = alpha;
        context.fillStyle = tokens.textMuted;
        context.textAlign = counter.align;
        context.fillText(counter.text, counter.x, y);
    }
    context.textBaseline = "alphabetic";
}

// A caption's lines when it wraps at spaces within maxWidth in the context's current font (a word
// wider than maxWidth keeps a line of its own); none for no text.
export function wrapCaption(context, text, maxWidth) {
    if (!text) {
        return [];
    }
    const lines = [];
    let line = "";
    for (const word of text.split(" ")) {
        const candidate = line ? `${line} ${word}` : word;
        if (line && context.measureText(candidate).width > maxWidth) {
            lines.push(line);
            line = word;
        } else {
            line = candidate;
        }
    }
    lines.push(line);
    return lines;
}

// A wrapping caption row (review UI-1): the caption's lines from left at its top, each line
// captionLine high, wrapped within maxWidth, at the chart caption size in text-muted.
export function drawWrappedCaption(context, metrics, left, top, maxWidth, text, alpha) {
    if (!text) {
        return;
    }
    context.globalAlpha = alpha;
    context.fillStyle = tokens.textMuted;
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    context.textAlign = "start";
    context.textBaseline = "middle";
    wrapCaption(context, text, maxWidth).forEach((line, i) => context.fillText(line, left, top + (i + 0.5) * metrics.captionLine));
    context.textBaseline = "alphabetic";
}

// The height of a wrapping caption row of the given lines (spec Q-047, H4b): the SVG's min-h-5,
// at least CaptionRowRem, else the lines' captionLine each.
export function captionRowPx(lines, captionLine) {
    return Math.max(CaptionRowRem * tokens.rootPx, lines * captionLine);
}

// A wrapping caption in its row from top (spec Q-047, H4b): a caption shorter than CaptionRowRem
// is centred in it, a taller one starts at the row's top, as the SVG's min-h-5 grid row.
export function drawCaptionInRow(context, metrics, left, top, maxWidth, text, alpha) {
    if (!text) {
        return;
    }
    context.font = `${metrics.captionSize}px ${tokens.fontSans}`;
    const lines = wrapCaption(context, text, maxWidth).length;
    const inset = Math.max(0, (CaptionRowRem * tokens.rootPx - lines * metrics.captionLine) / 2);
    drawWrappedCaption(context, metrics, left, top + inset, maxWidth, text, alpha);
}

// Mirrors Lab02ChartModel's Decades: the powers of ten inside [min, max]; none for an empty or
// non-positive range.
export function decades(min, max) {
    if (!(min > 0) || !(max > min)) {
        return [];
    }
    const first = Math.ceil(Math.log10(min) - 1e-9);
    const last = Math.floor(Math.log10(max) + 1e-9);
    const values = [];
    for (let e = first; e <= last; e++) {
        values.push(Math.pow(10, e));
    }
    return values;
}

export function yAxisTitle(canvas, yAxis) {
    switch (yAxis) {
        case 1: return canvas.dataset.axisFrequency ?? "";
        case 2: return canvas.dataset.axisMass ?? "";
        default: return canvas.dataset.axisDensity ?? "";
    }
}

// The plot's grid. "none" is the stage before Q-008: hairlines in the border colour at the y
// ticks. "dots" and "lines" draw a dot or line grid every gridStep px from the plot's bottom-left
// corner in the text colour at gridAlpha, plus lines at the x and y ticks at gridMajorAlpha; under
// the bars both fade to gridUnderDataAlpha. The SVG stand-in draws the dots whatever the style
// (Labs/ChartDotGrid.razor, spec Q-056) on the plots whose kind calls drawGrid outside compact,
// none on a Compact card, LAB11 or LAB05's families plot, and draws no tick hairlines.
export function drawGrid(context, plot, xTicks, yTicks, X, Y, bars, alpha) {
    const style = tokens.gridStyle;
    if (style !== "dots" && style !== "lines") {
        context.globalAlpha = alpha;
        context.strokeStyle = tokens.border;
        context.lineWidth = 1;
        context.beginPath();
        for (const tick of yTicks) {
            const y = crisp(Y(tick));
            context.moveTo(plot.x, y);
            context.lineTo(plot.x + plot.w, y);
        }
        context.stroke();
        return;
    }

    const right = plot.x + plot.w;
    const bottom = plot.y + plot.h;
    const step = tokens.gridStep;
    const pass = (minorAlpha, majorAlpha) => {
        context.fillStyle = tokens.text;
        context.strokeStyle = tokens.text;
        context.lineWidth = 1;
        if (minorAlpha > 0 && step >= 2) {
            context.globalAlpha = alpha * minorAlpha;
            context.beginPath();
            if (style === "dots") {
                for (let x = plot.x + step; x <= right + 0.01; x += step) {
                    for (let y = bottom - step; y >= plot.y - 0.01; y -= step) {
                        context.rect(Math.round(x) - 0.75, Math.round(y) - 0.75, 1.5, 1.5);
                    }
                }
                context.fill();
            } else {
                for (let x = plot.x + step; x <= right + 0.01; x += step) {
                    context.moveTo(crisp(x), plot.y);
                    context.lineTo(crisp(x), bottom);
                }
                for (let y = bottom - step; y >= plot.y - 0.01; y -= step) {
                    context.moveTo(plot.x, crisp(y));
                    context.lineTo(right, crisp(y));
                }
                context.stroke();
            }
        }
        if (majorAlpha > 0) {
            context.globalAlpha = alpha * majorAlpha;
            context.beginPath();
            for (const tick of xTicks) {
                const x = crisp(X(tick));
                context.moveTo(x, plot.y);
                context.lineTo(x, bottom);
            }
            for (const tick of yTicks) {
                const y = crisp(Y(tick));
                context.moveTo(plot.x, y);
                context.lineTo(right, y);
            }
            context.stroke();
        }
    };

    if (bars.length === 0) {
        pass(tokens.gridAlpha, tokens.gridMajorAlpha);
        return;
    }

    // Outside the bars (even-odd: the plot minus the bars) at the grid's alpha, under them faded.
    const under = Math.max(0, tokens.gridUnderDataAlpha);
    context.save();
    context.beginPath();
    context.rect(plot.x, plot.y, plot.w, plot.h);
    for (const bar of bars) {
        context.rect(bar.x0, bar.top, bar.width, bar.height);
    }
    context.clip("evenodd");
    pass(tokens.gridAlpha, tokens.gridMajorAlpha);
    context.restore();

    context.save();
    context.beginPath();
    for (const bar of bars) {
        context.rect(bar.x0, bar.top, bar.width, bar.height);
    }
    context.clip();
    pass(Math.min(tokens.gridAlpha, under), Math.min(tokens.gridMajorAlpha, under));
    context.restore();
}

// ---------------------------------------------------------------------------------------------
// Glow: ctx.shadowBlur in device pixels (the context transform does not scale it), set for one
// path and cleared after it. False, with nothing set, when the blur or the alpha is 0 or the
// colour is not a literal hex or rgb(a).

export function glow(context, metrics, color, blur, alpha) {
    if (!(blur > 0) || !(alpha > 0)) {
        return false;
    }

    const shadow = withAlpha(color, alpha);
    if (!shadow) {
        return false;
    }

    context.shadowColor = shadow;
    context.shadowBlur = blur * (metrics.ratio || window.devicePixelRatio || 1);
    context.shadowOffsetX = 0;
    context.shadowOffsetY = 0;
    return true;
}

export function noGlow(context) {
    context.shadowBlur = 0;
    context.shadowColor = "rgba(0, 0, 0, 0)";
}

// A literal colour (#rgb, #rgba, #rrggbb, #rrggbbaa, rgb(), rgba()) as rgba() with its alpha
// multiplied by alpha; null for anything else.
export function withAlpha(color, alpha) {
    const text = color.trim();
    let r;
    let g;
    let b;
    let a = 1;
    let match = /^#([0-9a-f]{3,8})$/i.exec(text);
    if (match) {
        let hex = match[1];
        if (hex.length === 3 || hex.length === 4) {
            hex = Array.from(hex, (digit) => digit + digit).join("");
        }
        if (hex.length !== 6 && hex.length !== 8) {
            return null;
        }
        r = parseInt(hex.slice(0, 2), 16);
        g = parseInt(hex.slice(2, 4), 16);
        b = parseInt(hex.slice(4, 6), 16);
        if (hex.length === 8) {
            a = parseInt(hex.slice(6, 8), 16) / 255;
        }
    } else if ((match = /^rgba?\(\s*([\d.]+)[\s,]+([\d.]+)[\s,]+([\d.]+)\s*(?:[,/]\s*([\d.]+)(%?))?\s*\)$/i.exec(text))) {
        r = parseFloat(match[1]);
        g = parseFloat(match[2]);
        b = parseFloat(match[3]);
        if (match[4] !== undefined) {
            a = parseFloat(match[4]) / (match[5] ? 100 : 1);
        }
    } else {
        return null;
    }

    return `rgba(${r}, ${g}, ${b}, ${Math.min(1, Math.max(0, a * alpha))})`;
}

// ---------------------------------------------------------------------------------------------
// Ticks and tick labels: the same values and text as the SVG prerender.

// Mirrors Labs/ChartTicks.cs: multiples of a nice step (1, 2 or 5 times a power of ten) inside
// [min, max], about target of them, the step at least minStep.
export const EndTolerance = 1e-9;

function niceStep(raw) {
    const magnitude = Math.pow(10, Math.floor(Math.log10(raw)));
    const normalised = raw / magnitude;
    const nice = normalised <= 1 + EndTolerance ? 1
        : normalised <= 2 + EndTolerance ? 2
            : normalised <= 5 + EndTolerance ? 5
                : 10;
    return nice * magnitude;
}

export function ticks(min, max, target, minStep = 0) {
    if (!Number.isFinite(min) || !Number.isFinite(max) || max <= min) {
        return [];
    }

    let step = niceStep((max - min) / target);
    if (minStep > 0 && step < minStep) {
        step = niceStep(minStep);
    }

    const decimals = Math.min(100, Math.max(0, Math.trunc(-Math.floor(Math.log10(step) + EndTolerance))));
    const first = Math.ceil(min / step - EndTolerance);
    const last = Math.floor(max / step + EndTolerance);
    const values = [];
    for (let i = first; i <= last && values.length < 1000; i++) {
        const value = Number((i * step).toFixed(decimals));
        values.push(value === 0 ? 0 : value);
    }
    return values;
}

// Mirrors Labs/ChartTicks.cs WithEnds (spec Q-027, DS-20): ticks with the exact min first when no
// tick lies within 5 % of the axis length of it, the exact max last likewise; on a log axis
// lengths and distances in log10. An empty or non-finite range (on a log axis also a non-positive
// one) returns ticks unchanged.
const EndNearShare = 0.05;

function withEnds(ticks, min, max, log = false) {
    if (!Number.isFinite(min) || !Number.isFinite(max) || max <= min || (log && min <= 0)) {
        return ticks;
    }

    const axis = (value) => (log ? Math.log10(value) : value);
    const low = axis(min);
    const high = axis(max);
    const near = EndNearShare * (high - low) * (1 + EndTolerance);
    const labelled = (end) =>
        ticks.some((t) => Number.isFinite(t) && (!log || t > 0) && Math.abs(axis(t) - end) <= near);

    const result = [];
    if (!labelled(low)) {
        result.push(min);
    }
    result.push(...ticks);
    if (!labelled(high)) {
        result.push(max);
    }
    return result;
}

// Mirrors Labs/ChartTicks.cs LogTicks (spec Q-027, DEC-197): the powers of ten inside [min, max];
// when fewer than two lie inside, also 2 and 5 times a power of ten inside, ascending. None for
// an empty, non-finite or non-positive range.
export function logTicks(min, max) {
    if (!Number.isFinite(min) || !Number.isFinite(max) || min <= 0 || max <= min) {
        return [];
    }

    const low = Math.log10(min) - EndTolerance;
    const high = Math.log10(max) + EndTolerance;
    const lastDecade = Math.floor(high);
    const multiples = lastDecade - Math.ceil(low) + 1 >= 2 ? [1] : [1, 2, 5];

    // m times 10^e as the nearest double: a division for a negative e, so 5e-3 is 0.005 exactly.
    const power = (m, e) => (e >= 0 ? m * Math.pow(10, e) : m / Math.pow(10, -e));
    const values = [];
    for (let e = Math.floor(low); e <= lastDecade; e++) {
        for (const m of multiples) {
            const value = power(m, e);
            const at = Math.log10(value);
            if (at >= low && at <= high) {
                values.push(value);
            }
        }
    }
    return values;
}

// Mirrors Labs/ChartTicks.cs Thin: the indices of the tick labels that stay visible (DEC-40).
// Centres at positions (ascending, from the axis start), extents along the axis in widths, each
// centre first kept inside [0, length] by its half width; two visible labels never closer than
// gap. The smallest stride k such that 0, k, 2k, ... and the last do not overlap; a final pick
// the last collides with goes, never the last. First and last always; a single tick too.
export function thin(positions, widths, length, gap) {
    const count = positions.length;
    if (count <= 2) {
        return positions.map((_, i) => i);
    }

    const centres = positions.map((position, i) => {
        const half = widths[i] / 2;
        return length > 0 ? Math.min(Math.max(position, half), Math.max(half, length - half)) : position;
    });
    const clear = (a, b) => centres[b] - centres[a] >= (widths[a] + widths[b]) / 2 + gap - EndTolerance;

    const last = count - 1;
    for (let stride = 1; stride <= last; stride++) {
        const picks = [];
        for (let i = 0; i < last; i += stride) {
            picks.push(i);
        }

        let fits = true;
        for (let p = 1; p < picks.length && fits; p++) {
            fits = clear(picks[p - 1], picks[p]);
        }
        if (!fits) {
            continue;
        }

        while (picks.length > 1 && !clear(picks[picks.length - 1], last)) {
            picks.pop();
        }
        picks.push(last);
        return picks;
    }

    return [0, last];
}

// Mirrors Labs/ChartTicks.cs ClearEnds (spec Q-027, DS-20): the indices of the labels that stay
// beside added end labels - every index, except that the regular label next to an added end
// (index 1 for addedLow, the one before the last for addedHigh) goes when the two fail thin()'s
// clearance test on centres kept inside [0, length] by half a width. An added end always stays;
// thin() then runs on the kept labels.
function clearEnds(positions, widths, length, gap, addedLow, addedHigh) {
    const count = positions.length;
    const last = count - 1;
    const centres = positions.map((position, i) => {
        const half = widths[i] / 2;
        return length > 0 ? Math.min(Math.max(position, half), Math.max(half, length - half)) : position;
    });
    const clear = (a, b) => centres[b] - centres[a] >= (widths[a] + widths[b]) / 2 + gap - EndTolerance;
    const added = (i) => (addedLow && i === 0) || (addedHigh && i === last);

    const dropLow = addedLow && count >= 2 && !added(1) && !clear(0, 1);
    const dropHigh = addedHigh && count >= 2 && !added(last - 1) && !clear(last - 1, last);
    return positions.map((_, i) => i).filter((i) => !(dropLow && i === 1) && !(dropHigh && i === last - 1));
}

// Mirrors Labs/ChartTicks.cs Spread (spec Q-017, End labels apart): the positions in the same
// order, at least minGap apart, inside [0, length], moving the fewest labels. In ascending order
// of position (ties in input order), each first kept inside [0, length]; one pass down pushes a
// label below its upper neighbour by minGap where it is closer, one pass up pulls the labels back
// from length; a set that cannot fit ends clamped to [0, length].
export function spread(positions, length, minGap) {
    const count = positions.length;
    const result = positions.slice();
    if (count === 0) {
        return result;
    }

    const order = positions.map((_, i) => i).sort((a, b) => positions[a] - positions[b] || a - b);
    const sorted = order.map((i) => Math.min(Math.max(positions[i], 0), Math.max(0, length)));
    for (let k = 1; k < count; k++) {
        sorted[k] = Math.max(sorted[k], sorted[k - 1] + minGap);
    }
    sorted[count - 1] = Math.min(sorted[count - 1], Math.max(0, length));
    for (let k = count - 2; k >= 0; k--) {
        sorted[k] = Math.min(sorted[k], sorted[k + 1] - minGap);
    }
    order.forEach((i, k) => {
        result[i] = Math.min(Math.max(sorted[k], 0), Math.max(0, length));
    });
    return result;
}

// One mono character of a tick label, in rem (0.6 em of TickRem, 1ch).
// Mirrors Labs/Lab01ChartModel.cs CharRem.
export const CharRem = 0.45;

// A y-label column's width in px: the longest label's characters times CharRem, as the SVG
// prerender reserves it (it cannot measure text), so the canvas gutter is the prerender's
// (spec Q-047, H1). The SVG is the reference; the canvas mirrors it.
export function labelColumnPx(texts) {
    return texts.reduce((most, text) => Math.max(most, text.length), 0) * CharRem * tokens.rootPx;
}

// Mirrors NumberFormat.Plain: the shortest form in fixed notation, the integer part grouped
// with U+202F from four digits, the minus sign U+2212.
export function plain(value) {
    if (Number.isNaN(value)) {
        return "—";
    }
    if (!Number.isFinite(value)) {
        return value > 0 ? "∞" : "−∞";
    }

    const magnitude = Math.abs(value);
    let text = String(magnitude);
    if (/e/i.test(text)) {
        text = magnitude.toFixed(20).replace(/\.?0+$/, "");
    }

    const [integerPart, fractionPart] = text.split(".");
    const grouped = integerPart.length < 4 ? integerPart : integerPart.replace(/\B(?=(\d{3})+(?!\d))/g, " ");
    return (value < 0 ? "−" : "") + grouped + (fractionPart ? "." + fractionPart : "");
}

// Mirrors Labs/ChartTicks.cs EndLabel (spec Q-027, DEC-202): the text of an added end label. On a
// count axis plain() of the exact integer; on a real axis the value rounded to nearest at 3
// significant digits, trailing zeros dropped, through plain(); below 1e-4 in magnitude after
// rounding, E notation with at most 3 significant digits and U+2212 for a minus (DEC-57).
function endLabel(value, count) {
    if (count || !Number.isFinite(value)) {
        return plain(value);
    }

    const rounded = Number(value.toPrecision(3));
    if (rounded === 0 || Math.abs(rounded) >= 1e-4) {
        return plain(rounded);
    }

    const [digits, power] = rounded.toExponential(2).split("e");
    const mantissa = digits.replace(/\.?0+$/, "").replace("-", "−");
    const exponent = Number(power);
    return mantissa + "e" + (exponent < 0 ? "−" : "") + Math.abs(exponent);
}

// An axis's label ticks and texts (spec Q-027 rule 9, as Lab02StageSvg's AxisLabels): withEnds()
// over the grid ticks, low/high true where an end was added, each added end's text endLabel()
// (count for an axis of k), every other plain().
export function endLabels(grid, min, max, log, count) {
    const labelTicks = withEnds(grid, min, max, log);
    const last = labelTicks.length - 1;
    const low = labelTicks.length > 0 && !grid.includes(labelTicks[0]);
    const high = labelTicks.length > 0 && !grid.includes(labelTicks[last]);
    const texts = labelTicks.map((tick, i) =>
        (low && i === 0) || (high && i === last) ? endLabel(tick, count) : plain(tick));
    return { ticks: labelTicks, texts, low, high };
}

// plain()'s grouping with U+00A0 (spec Q-025, F11, DEC-183): a number substituted into a sans
// caption, where the body face shows U+202F with no visible gap. Tick labels keep plain().
export function plainProse(value) {
    return plain(value).replace(/\u202F/g, "\u00A0");
}
