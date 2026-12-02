namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The layout header shared by every kind of chart the stage module draws (spec Q-011, Stage
/// module): the version, the kind, the progress and the stage tag sit at the same layout indices
/// whatever the kind, so <c>drawTag</c> and the version check in <c>wwwroot/js/lab-stage/core.js</c>
/// read them without knowing the kind. Every other entry is the kind's own.
/// </summary>
/// <remarks>
/// <para>The layout array (Int32Array), <see cref="LayoutLength"/> = 24 entries for every kind:</para>
/// <code>
///   [0]  Version     = 18                                           shared
///   [1]  Kind        0 continuous, 1 discrete, 2 paths, 3 means, 4 intervals, 5 tests, 6 walks, 7 Monte Carlo, 8 Brownian, 9 CAPM,
///                    10 option value, 11 Monte Carlo pricing, 12 hedge, 13 local volatility, 14 Fourier, 15 joint,
///                    16 regression, 17 smile, 18 Heston paths       shared
///   [2]..[5]         the kind's own entries
///   [6]  Progress    k, observations shown                          shared
///   [7]..[9]         the kind's own entries
///   [10] TagKind     the stage tag (StageTagKind): 0 none, 1 preview, 2 updating   shared
///   [11] Prefix      N, the observations the drawing covers (= k unless provisional) shared
///   [12]..[23]       the kind's own entries
/// </code>
/// <para>LAB01's kinds (continuous, discrete) use [2]..[5] and [7]..[9] as in layout v2 (see
/// <see cref="Lab01ChartModel"/>) and leave [12]..[23] at 0. The paths kind (LAB02) takes its
/// entries - path count, points per path, highlight index, x axis, n, has-line, has-band, the
/// Error chart's message kind, the error-grid count and offset, the error-y offset - from
/// [2]..[5], [7]..[9] and [12]..[22]; the table is <see cref="Lab02ChartModel"/>'s.</para>
/// <para>The means kind (LAB03, spec Q-014, layout v4) keeps LAB01's meaning for [2] YAxis
/// (always 0, density), [3] BarCount, [4] OverlayCount, [7] BarsOffset and [8] OverlayOffset;
/// [5] and [9] are 0 (no sample strip). Its further entries:</para>
/// <code>
///   [12] SourceKind          0 pdf curve, 1 pmf markers
///   [13] SourcePointCount    S, the Source chart's points
///   [14] SourceOffset        geometry index of the first Source point
///   [15] SourcePlotHeight    the Source plot's height in viewBox units (width 800)
///   [16] Show                0 Z, 1 raw means
///   [17] HasCaption          1 for the DEC-54 above-level model (no bars, a caption)
///   [18] n                   observations per replicate
///   [19] TickCount           T, the histogram's x ticks
///   [20] TickOffset          geometry index of the first x tick value
///   [21]..[23]               0
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin  [1] XMax  [2] YMin (0)  [3] YMax                           the histogram
///   [4] SourceXMin  [5] SourceXMax  [6] SourceYMin (0)  [7] SourceYMax   the Source chart
///                                                        (MeansGeometryHeaderLength = 8)
///   BarsOffset    + 3i + 0..2 : bar i     x0, x1, height (density)    (i = 0..B-1, left to right)
///   OverlayOffset + 2j + 0..1 : point j   x, y                         (j = 0..P-1, left to right)
///   SourceOffset  + 2s + 0..1 : point s   x, y (pdf or pmf)            (s = 0..S-1, left to right)
///   SourceOffset  + 2S        : mu, the Source chart's mean marker
///   TickOffset    + t         : x tick t of the histogram              (t = 0..T-1, ascending)
/// </code>
/// <para>The intervals kind (LAB04, spec Q-017, layout v5) has its own entries throughout:</para>
/// <code>
///   [2]  IntervalCount       I, the stacked intervals (0..100)
///   [3]  SeriesCount         P, the running series' points (= Prefix)
///   [4]  BandCount           B, the coverage band's points (= R)
///   [5]  Replicates          R
///   [7]  IntervalsOffset     geometry index of the first interval
///   [8]  CoverageOffset      geometry index of the first running-coverage point
///   [9]  BandOffset          geometry index of the first band half-width
///   [12] UnbiasedOffset      geometry index of the first running mean of s^2_(n-1)
///   [13] BiasedOffset        geometry index of the first running mean of s^2_n
///   [14] CoveragePlotHeight  the coverage plot's height in viewBox units (relative to its own width, 800)
///   [15] BiasPlotHeight      the bias plot's height in viewBox units (relative to its own width, 800)
///   [16] HasCaption          1 for the DEC-54 above-level model
///   [17] n                   observations per replicate
///   [18] TickCount           T, the stack's x ticks
///   [19] TickOffset          geometry index of the first x tick value
///   [20] Method              0 t, 1 z
///   [21]..[23]               0
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin  [1] XMax  [2] YMin (0)  [3] YMax (100, rows)  [4] mu         the stack
///   [5] XMin (1)  [6] XMax (R)  [7] YMin (0)  [8] YMax (1)  [9] c          the coverage plot
///   [10] XMin (1)  [11] XMax (R)  [12] YMin (0)  [13] YMax (1.25 sigma^2)
///   [14] sigma^2  [15] (n - 1) sigma^2 / n                                  the bias plot
///   [16] the nominal 1 - alpha (read only under z)       (IntervalsGeometryHeaderLength = 17)
///   IntervalsOffset + 4i + 0..3 : interval i  Lower, Upper, Covered (0/1), Replicate
///                                             (i = 0..I-1, oldest first; drawn on row Prefix - 1 - Replicate)
///   CoverageOffset  + i : RunningCoverage(i + 1)                            (i = 0..P-1)
///   UnbiasedOffset  + i : RunningUnbiasedVariance(i + 1)                    (i = 0..P-1)
///   BiasedOffset    + i : RunningBiasedVariance(i + 1)                      (i = 0..P-1)
///   BandOffset      + i : 1.96 sqrt(c (1 - c) / (i + 1))                    (i = 0..R-1)
///   TickOffset      + t : x tick t of the stack                             (t = 0..T-1, ascending)
/// </code>
/// <para>The tests kind (LAB05, spec Q-020, layout v6) has its own entries throughout; every real
/// value is in the geometry:</para>
/// <code>
///   [2]  BarCount            the histogram's bars (40)
///   [3]  TileCount           T, the complete family tiles shown (0..100)
///   [4]  CompleteBlocks      k, the complete families
///   [5]  Replicates          R
///   [7]  BarsOffset          geometry index of the first bar
///   [8]  CurvesOffset        geometry index of the first H0 curve point (the true curve follows, C points each)
///   [9]  PowerOffset         geometry index of the first power point
///   [12] TilesOffset         geometry index of the first tile
///   [13] PowerPlotHeight     the power plot's height in viewBox units (relative to its own width, 800)
///   [14] FamiliesPlotHeight  the families plot's height in viewBox units (relative to its own width, 800)
///   [15] HasCaption          1 for the DEC-54 above-level model
///   [16] Below               the tests left of the Z axis
///   [17] Above               the tests right of the Z axis
///   [18] TickCount           the histogram's x ticks
///   [19] TickOffset          geometry index of the first x tick value
///   [20] CurvePointCount     C, the points of each density curve (401)
///   [21] PowerPointCount     Q, the power curve's points (401)
///   [22] m                   the family size
///   [23] Flags               bit 0 NullTrue, bit 1 LatestRejected, bit 2 NoData
/// </code>
/// <para>The module derives HasLatest = Prefix > 0, the trailing tile = Prefix > k m and the family
/// caption from k, R and m, each only when NoData is clear. Its geometry (Float64Array), in data
/// units:</para>
/// <code>
///   [0] ZMin  [1] ZMax  [2] YMin (0)  [3] YMax  [4] c  [5] Delta  [6] LatestZ    the histogram
///   [7] MuMin  [8] MuMax  [9] YMin (0)  [10] YMax (1)  [11] mu0  [12] mu  [13] Power
///   [14] RejectionRate                                                         the power plot
///   [15] alpha  [16] FamilyRate  [17] ExpectedFamilyRate  [18] p (ExpectedRejectionRate)
///                                                        (TestsGeometryHeaderLength = 19)
///   BarsOffset   + 3i + 0..2 : bar i     x0, x1, density            (i = 0..39, left to right)
///   CurvesOffset + 2j + 0..1 : H0 point j   x, y                    (j = 0..C-1)
///   CurvesOffset + 2C + 2j   : true point j x, y                    (j = 0..C-1)
///   PowerOffset  + 2q + 0..1 : power point q  mu, PowerAt(mu)       (q = 0..Q-1)
///   TilesOffset  + t         : tile t, 1 when the family has a rejection (t = 0..T-1, oldest first)
///   TickOffset   + t         : x tick t of the histogram            (ascending)
/// </code>
/// <para>The walks kind (LAB06, spec Q-022, layout v7) has its own entries throughout; every real
/// value is in the geometry:</para>
/// <code>
///   [2]  DrawnPathCount      D = min(M, 200) (0 under NoData)
///   [3]  PointsPerPath       P (0 at Prefix 0 or under NoData)
///   [4]  HighlightIndex      always 0 (path 1)
///   [5]  M                   the paths (the caption "Showing 200 of M paths" when M > 200)
///   [7]  K                   the steps
///   [8]  GridCount           G
///   [9]  GridOffset          geometry index of the first grid point (= WalksGeometryHeaderLength)
///   [12] YOffset             geometry index of the first position (path-major, D x P)
///   [13] BandOffset          geometry index of the first band half width (G)
///   [14] BarCount            B, the position bars inside the axis
///   [15] BarsOffset          geometry index of the first bar (S, empirical mass)
///   [16] MassOffset          geometry index of the first pmf value (B)
///   [17] TimeOffset          geometry index of the first time-above-zero density (20)
///   [18] SmallPlotHeight     both small plots' height in viewBox units (400, relative to their own width, 800)
///   [19] HasCaption          1 for the DEC-54 above-level model
///   [20] Below               the positions below the axis or the engine's range
///   [21] Above               the positions above the axis or the engine's range
///   [22] Flags               bit 0 Fair (p = 0.5), bit 1 NoData, bit 2 TimeEmpty (Prefix 0)
///   [23]                     0
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin (0)  [1] XMax (K)  [2] YMin  [3] YMax                           the paths chart
///   [4] XMin (= YMin)  [5] XMax (= YMax)  [6] YMin (0)  [7] YMax             the position chart
///   [8] YMin (0)  [9] YMax                                                   the time-above-zero chart
///   [10] the mean slope 2p - 1  [11] the mean at the prefix, Prefix (2p - 1)
///                                                        (WalksGeometryHeaderLength = 12)
///   GridOffset + i           : grid point k_i                                (i = 0..G-1)
///   YOffset    + jP + i      : path j's position at point i                  (j = 0..D-1, i = 0..P-1; point
///                              i at grid[i] for i &lt; P - 1 and at Prefix for i = P - 1)
///   BandOffset + i           : 2 sqrt(4 k_i p (1 - p))                       (i = 0..G-1)
///   BarsOffset + 2b + 0..1   : bar b  S, empirical mass                      (b = 0..B-1)
///   MassOffset + b           : bar b's pmf value                             (b = 0..B-1)
///   TimeOffset + t           : time bin t's density                          (t = 0..19)
/// </code>
/// <para>The Monte Carlo kind (LAB07, spec Q-024, layout v8) has its own entries throughout; every
/// real value is in the geometry:</para>
/// <code>
///   [2]  DotCount            D = min(Prefix, 20 000), the main run's points drawn as dots
///   [3]  RasterSize          G, 100 when Prefix > 20 000 (under either estimator), else 0
///   [4]  TraceCount          P, the convergence trace's grid points (at most 1 600)
///   [5]  Replicates          R
///   [7]  DotsOffset          geometry index of the first dot (= MonteCarloGeometryHeaderLength)
///   [8]  RasterOffset        geometry index of the first raster cell
///   [9]  TraceOffset         geometry index of the first trace point
///   [12] BarsOffset          geometry index of the first spread bar
///   [13] ConvergencePlotHeight  the convergence plot's height in viewBox units (400, relative to its own width, 800)
///   [14] SpreadPlotHeight    the spread plot's height in viewBox units (400, relative to its own width, 800)
///   [15] HasCaption          1 for the DEC-54 above-level model
///   [16] Below               the replicates left of the spread axis
///   [17] Above               the replicates right of the spread axis
///   [18] TickCount           the spread's x ticks
///   [19] TickOffset          geometry index of the first x tick value
///   [20] CurvePointCount     C, the spread curve's points (401; also the band's)
///   [21] CurveOffset         geometry index of the first spread curve point
///   [22] BandOffset          geometry index of the first band point
///   [23] Flags               bit 0 HasMainMarker, bit 1 HasSpread (R >= 2 and Prefix >= 1; the bars
///                            and Below/Above only), bit 2 NoData, bit 3 MeanValue (the estimator)
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] pi  [1] the main run's pi-hat (0 at Prefix 0)
///   [2] ConvergenceYMin (0)  [3] ConvergenceYMax (4)  [4] ConvergenceXMax (the held or current N, at least 10)
///   [5] SpreadXMin  [6] SpreadXMax (the hit-or-miss scale under either estimator, inside [0, 4])  [7] SpreadYMax
///   [8] the selected estimator's variance per point v  [9] SpreadScale
///   [10] RasterMaxCount (the largest cell total, 0 when none)  [11] the band's z (1.96)
///   [12] RasterAlpha (1 under hit or miss, 0 under mean value)  [13] N
///                                                        (MonteCarloGeometryHeaderLength = 14)
///   DotsOffset   + 3d + 0..2 : dot d    x (U1), y (U2, or sqrt(1 - U1^2) under mean value), hit (0/1)
///                                                                       (d = 0..D-1, oldest first)
///   RasterOffset + 2c + 0..1 : cell c   hits, misses                    (c = 0..G^2-1, row-major from the top-left)
///   TraceOffset  + 2p + 0..1 : point p  k, RunningEstimate(k)           (p = 0..P-1)
///   BarsOffset   + 3b + 0..2 : bar b    x0, x1, density                 (b = 0..39, left to right)
///   CurveOffset  + 2j + 0..1 : point j  x, y of N(pi, v / k)            (j = 0..C-1)
///   BandOffset   + 2j + 0..1 : point j  k, 1.96 sqrt(v / k)             (j = 0..C-1, a log grid from 1 to ConvergenceXMax)
///   TickOffset   + t         : x tick t of the spread                   (ascending)
/// </code>
/// <para>The Brownian kind (LAB08, spec Q-029, layout v9) has its own entries throughout; every real
/// value is in the geometry (DEC-217: the packed values are the unscaled sums B = W / sqrt(T / K),
/// and the module computes t, W, the price S and the GBM twin from them and the header):</para>
/// <code>
///   [2]  DrawnPathCount      D = min(M, 200) (0 under NoData)
///   [3]  PointsPerPath       P (0 at Prefix 0 or under NoData)
///   [4]  HighlightIndex      always 0 (path 1)
///   [5]  M                   the paths (the caption "Showing 200 of M paths" when M > 200)
///   [7]  K                   the steps
///   [8]  GridCount           G
///   [9]  GridOffset          geometry index of the first grid step (= BrownianGeometryHeaderLength)
///   [12] SumsOffset          geometry index of the first sum B (path-major, D x P)
///   [13] BandOffset          geometry index of the first band half width (G)
///   [14] PriceBarsOffset     geometry index of the first price bar (40 x 3)
///   [15] PriceCurveOffset    geometry index of the first price density (BrownianCurvePointCount)
///   [16] IncrementBarsOffset geometry index of the first increment density (40; 0 when increments are off)
///   [17] MomentsOffset       geometry index of the first moment pair (P x 2; 0 when increments are off)
///   [18] SmallPlotHeight     both small plots' height in viewBox units (400, or 0 when increments are off)
///   [19] PriceBelow          the prices below the distribution's axis
///   [20] PriceAbove          the prices above the distribution's axis
///   [21] IncrementBelow      the increments below -4
///   [22] IncrementAbove      the increments above 4
///   [23] Flags               bit 0 NoData, bit 1 StepZero, bit 2 Gbm, bit 3 GbmUndefined, bit 4 Increments,
///                            bit 5 ZeroInRange, bit 6 HasCaption
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin (0)  [1] XMax (the axis horizon, held during a drag)  [2] YMin  [3] YMax   the paths chart
///   [4] S0  [5] nu  [6] sigma_abs  [7] sigma_g  [8] mu  (sigma_g and mu 0 when GBM volatility is undefined)
///   [9] T, the model horizon  [10] PriceYMax  [11] IncrementYMax
///   [12] DistributionXMin  [13] DistributionXMax   the distribution chart's x range (DEC-229)
///                                                        (BrownianGeometryHeaderLength = 14)
///   GridOffset         + i      : grid step k_i                             (i = 0..G-1)
///   SumsOffset         + jP + i : path j's sum B at point i                 (j = 0..D-1, i = 0..P-1; point
///                                 i at grid[i] for i &lt; P - 1 and at Prefix for i = P - 1)
///   BandOffset         + i      : 2 sigma_abs sqrt(t_i), t_i = k_i T / K    (i = 0..G-1)
///   PriceBarsOffset    + 3b     : bar b  x0, x1, density                    (b = 0..39; density 0 for a bar
///                                                                            wholly outside the axis)
///   PriceCurveOffset   + c      : the price density at DXMin + c (DXMax - DXMin) / (C - 1) (c = 0..C-1)
///   IncrementBarsOffset + b     : bar b's density on [-4 + 0.2 b, -4 + 0.2 (b + 1)]       (b = 0..39)
///   MomentsOffset      + 2i + 0..1 : point i  mean B, variance B (NaN = a gap)  (i = 0..P-1)
/// </code>
/// <para>The module computes scale = sqrt(T / K), t = k T / K, W = scale B, S = S0 + nu t + sigma_abs W
/// and, under Gbm, S0 exp((mu - sigma_g^2 / 2) t + sigma_g W), skipping points that are not finite;
/// the moments of W are the packed moments times scale (mean) and scale^2 (variance).</para>
/// <para>The CAPM kind (LAB09, spec Q-031, layout v10) has its own entries; they avoid the shared
/// header. Its points are packed transformed - the exception to DEC-217's module transform: each
/// pair is (x_t, y_t), plus R_f each when raw is on, so the module draws them as they are:</para>
/// <code>
///   [2]  PointCount          P (= Prefix; 0 under NoData)
///   [3]  n                   the periods
///   [4]  PointsOutside       the points beyond the held scatter axes
///   [5]  Flags               bit 0 NoData, bit 1 Raw, bit 2 OlsLine (Beta and Alpha defined),
///                            bit 3 HasCaption (DEC-54), bit 4 SmlEstimates (SML betas defined)
///   [7]  PointsOffset        geometry index of the first point (= CapmGeometryHeaderLength; 2P: x, y)
///   [8]  DecompositionOffset geometry index of the decomposition (= PointsOffset + 2P; 4 entries)
///   [9]  SmlOffset           geometry index of the SML values (= DecompositionOffset + 4; 6 x 3)
///   [12] SmallPlotHeight     both small plots' height in viewBox units (400; 0 in compact mode)
///   [13] SmlOutside          the SML points beyond the held SML axes
/// </code>
/// <para>Its geometry (Float64Array), in data units (fractions, not percent):</para>
/// <code>
///   [0] XMin  [1] XMax  [2] YMin  [3] YMax              the scatter (held during a drag)
///   [4] true intercept (alpha, or RawIntercept when raw)  [5] true slope beta
///   [6] OLS intercept (Alpha, plus R_f (1 - Beta) when raw)  [7] OLS slope Beta (NaN when undefined)
///   [8] DecompositionYMax
///   [9] SmlXMin  [10] SmlXMax  [11] SmlYMin  [12] SmlYMax   the SML chart (held during a drag)
///   [13] the SML line's slope m_x  [14] SmlShift (R_f when raw, else 0)  [15] RiskFree (R_f)
///                                                        (CapmGeometryHeaderLength = 16)
///   PointsOffset        + 2t + 0..1 : period t's x, y                     (t = 0..P-1)
///   DecompositionOffset + 0..3      : theory systematic, theory idiosyncratic, sample systematic,
///                                     sample idiosyncratic (NaN undefined)
///   SmlOffset           + 3i + 0..2 : asset i's true beta, estimated beta, mean excess return
///                                     (i = 0..5: the five SML assets in SmlBetas order, then the
///                                     studied asset; NaN undefined)
/// </code>
/// <para>The module draws the SML line E = SmlShift + beta m_x and adds SmlShift to the SML points
/// and theory ticks; the scatter's points and lines are already shifted. It draws both scatter
/// lines over their own state's market range, [XMin + SmlShift, XMax - RiskFree + SmlShift].</para>
/// <para>The option value kind (LAB10's Price tab, spec Q-035, layout v11) has its own entries; they
/// avoid the shared header. The curve and the payoff are packed as y values only, at
/// <see cref="OptionValueCurvePointCount"/> spots evenly spaced over [XMin, XMax]:</para>
/// <code>
///   [2]  CurvePointCount     C (241)
///   [3]  Type                0 call, 1 put
///   [9]  CurveOffset         geometry index of the first curve value (= OptionValueGeometryHeaderLength; C values)
///   [12] PayoffOffset        geometry index of the first payoff value (= CurveOffset + C; C values)
///   [13] Flags               bit 0 NoData, bit 1 Expired (T = 0: the curve equals the payoff),
///                            bit 2 NoDiffusion (sigma = 0), bit 3 HasCaption
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin (0.25 K)  [1] XMax (2 K)  [2] YMin (0)  [3] YMax (held during a drag)
///   [4] S0  [5] the value at S0  [6] K  [7] K e^(-rT), the parity reference drawn as an x-axis tick
///                                                        (OptionValueGeometryHeaderLength = 8)
///   CurveOffset  + j : the value at XMin + j (XMax - XMin) / (C - 1)        (j = 0..C-1)
///   PayoffOffset + j : the payoff at expiry at the same spot                 (j = 0..C-1)
/// </code>
/// <para>The Monte Carlo pricing kind (LAB10's Monte Carlo tab, spec Q-035, layout v11) has its own
/// entries; they avoid the shared header, and the paths so far are the shared Prefix:</para>
/// <code>
///   [2]  TracePointCount     P (0 at Prefix 0 or under NoData)
///   [3]  BandPointCount      B (241)
///   [4]  Measure             0 Q, 1 P
///   [5]  N                   the paths
///   [7]  Type                0 call, 1 put (the side of the strike the in-the-money tint takes)
///   [8]  TraceOffset         geometry index of the first trace point (= MonteCarloPricingGeometryHeaderLength; 2P)
///   [9]  BandOffset          geometry index of the first band point (= TraceOffset + 2P; 3B)
///   [12] BarsOffset          geometry index of the first bar (= BandOffset + 3B; 40 x 3)
///   [13] DensityOffset       geometry index of the first density (= BarsOffset + 120; D, 0 entries when undefined)
///   [14] HistogramPlotHeight the histogram's height in viewBox units (relative to its width, 800; 0 in compact mode)
///   [15] TerminalBelow       the paths whose S_T is below the terminal axis (the run's current TerminalRange)
///   [16] TerminalAbove       the paths whose S_T is above it
///   [17] Flags               bit 0 NoData, bit 1 PathsZero, bit 2 NoDiffusion (no density curve),
///                            bit 3 MeasureP, bit 4 HasCaption
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin (1)  [1] XMax (max(N, 10), held)  [2] YMin  [3] YMax   the convergence chart's estimate axis
///   [4] Price (the Black-Scholes price, Q)  [5] Expected (the measure's target)
///   [6] TerminalXMin  [7] TerminalXMax  [8] K  [9] DensityYMax
///                                                        (MonteCarloPricingGeometryHeaderLength = 10)
///   TraceOffset   + 2p + 0..1 : point p  k, RunningEstimateAt(k) (NaN = a gap)   (p = 0..P-1, LAB02's log grid)
///   BandOffset    + 3j + 0..2 : point j  k, lower, upper                         (j = 0..B-1)
///   BarsOffset    + 3b + 0..2 : bar b    x0, x1, density count / (n width)       (b = 0..39)
///   DensityOffset + c         : the lognormal density at TerminalXMin + c (TerminalXMax - TerminalXMin) / (D - 1)
///                                                                                (c = 0..D-1, D = 241)
/// </code>
/// <para>The hedge kind (LAB10's Hedging tab, spec Q-036, layout v12) has its own entries; they
/// avoid the shared header ([6], [10], [11]), and [22] is unused. Path 1's four series share one
/// grid of P points, LAB06's <c>GridFor(n)</c> (at most 800 points) up to the Prefix:</para>
/// <code>
///   [2]  Steps               n, the hedging steps
///   [3]  PointsPerSeries     P, path 1's grid points up to the Prefix (0 under NoData)
///   [4]  Rebalancing         0 daily, 1 weekly, 2 monthly, 3 quarterly (the selected spread marker)
///   [5]  M                   the paths
///   [7]  GridOffset          geometry index of the first grid step (= HedgeGeometryHeaderLength; P values)
///   [8]  PriceOffset         geometry index of path 1's first price S (= GridOffset + P; P values)
///   [9]  ModelValueOffset    geometry index of the first model value C(t, S_t) at sigma_h (= PriceOffset + P; P values)
///   [12] PortfolioOffset     geometry index of the first hedge value Pi_t (= ModelValueOffset + P; P values)
///   [13] DeltaOffset         geometry index of the first delta, a step line (= PortfolioOffset + P; P values)
///   [14] DatesOffset         geometry index of the first rebalancing date (= DeltaOffset + P; DateCount values)
///   [15] DateCount           the rebalancing dates up to the Prefix
///   [16] ErrorBarsOffset     geometry index of the first error bar (= DatesOffset + DateCount; 40 x 3)
///   [17] SpreadOffset        geometry index of the first spread point (= ErrorBarsOffset + 120; 4 x 2)
///   [18] SmallPlotHeight     both small plots' height in viewBox units (relative to their width, 800; 0 in compact mode)
///   [19] ErrorBelow          the paths whose hedge error is below the error axis
///   [20] ErrorAbove          the paths whose hedge error is above it
///   [21] Type                0 call, 1 put
///   [23] Flags               bit 0 NoData, bit 1 StepZero, bit 2 Disabled, bit 3 HasCaption,
///                            bit 4 Costs (kappa > 0), bit 5 OwnVolatility (sigma_h != sigma)
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] T  [1] PriceYMin  [2] PriceYMax  [3] ValueYMin  [4] ValueYMax
///   [5] DeltaYMin (0 call, -1 put)  [6] DeltaYMax (1 call, 0 put)  [7] K
///   [8] ErrorXMin  [9] ErrorXMax (Theory.ErrorRange)  [10] ErrorYMax
///   [11] the reference constant c = ReferenceStandardDeviation(f) sqrt(RebalancesOf(f)), the
///        module draws c / sqrt(n)
///   [12] SpreadYMin  [13] SpreadYMax                     (HedgeGeometryHeaderLength = 14)
///   GridOffset       + i : point i's step (i = 0..P-1, the last the Prefix); its time is step T / n
///   PriceOffset      + i : path 1's S at point i
///   ModelValueOffset + i : the model value at point i
///   PortfolioOffset  + i : the selected frequency's hedge value at point i
///   DeltaOffset      + i : the selected frequency's delta at point i, held until the next point
///   DatesOffset      + d : rebalancing date d as a step index         (d = 0..DateCount-1)
///   ErrorBarsOffset  + 3b + 0..2 : bar b   x0, x1, density            (b = 0..39)
///   SpreadOffset     + 2f + 0..1 : frequency f   rebalances, sd (NaN = not drawn)
///                                                    (f = 0..3, daily, weekly, monthly, quarterly)
/// </code>
/// <para>The local volatility kind (LAB11, spec Q-038, layout v13) has its own entries; they avoid
/// the shared header ([6] Progress and [11] Prefix are the work items, [10] the tag). Every value is
/// in the engine's units - volatilities and errors as fractions, prices as they are -, and the
/// module shows volatilities and errors in percent:</para>
/// <code>
///   [2]  QuoteStrikeCount    Q, the quote strikes (51)
///   [3]  QuoteMaturityCount  M, the quote maturities (50)
///   [4]  Surface             the shown surface (Lab11Surface): 0 local, 1 price, 2 implied, 3 recovered, 4 error
///   [5]  SliceRow            m, the slice's quote maturity index
///   [7]  InvalidCount        the selected surface's hatched cells (recovered and error: the recovered
///                            mask; implied: its own undefined cells)
///   [8]  SubstitutedCount    the substituted cells
///   [9]  CellsOffset         geometry index of the first cell (= LocalVolatilityGeometryHeaderLength; M x Q)
///   [12] StatusOffset        geometry index of the first status (= CellsOffset + M Q; M x Q)
///   [13] SliceOffset         geometry index of the first slice point (= StatusOffset + M Q; Q x 3)
///   [14] SliceCurveOffset    geometry index of the first true local volatility of the curve (= SliceOffset + 3Q; 241)
///   [15] ScaleTickCount      the colour scale's ticks (2 to 8, DEC-354)
///   [16] ScaleTickOffset     geometry index of the first scale tick (= SliceCurveOffset + 241)
///   [17] SlicePlotHeight     the slice plot's height in viewBox units (relative to its width, 800; 0 in compact mode)
///   [23] Flags               bit 0 NoData, bit 1 MeasureQ (the price or implied surface shown), bit 2 HasCaption,
///                            bit 3 BelowScale, bit 4 AboveScale (a drawn cell lies beyond the scale's end)
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] KMin (25)  [1] KMax (250)  [2] TMin (0)  [3] TMax (2)     the heatmap's axes
///   [4] ScaleMin  [5] ScaleMax                                     the colour scale
///   [6] T*, the slice maturity (snapped)  [7] SliceYMin  [8] SliceYMax  [9] reserved, 0
///                                                        (LocalVolatilityGeometryHeaderLength = 10)
///   CellsOffset      + mQ + q   : cell (m, q)'s value, NaN for a hatched cell     (maturity-major)
///   StatusOffset     + mQ + q   : cell (m, q)'s Lab11CellStatus, or
///                                 <see cref="LocalVolatilityStatusUndefined"/> for an undefined implied cell
///   SliceOffset      + 3q + 0..2 : strike q's true local, implied, recovered volatility (NaN = a gap)
///   SliceCurveOffset + j        : the true local volatility at KMin + j (KMax - KMin) / 240   (j = 0..240)
///   ScaleTickOffset  + t        : the colour scale's tick t                                   (ascending)
/// </code>
/// <para>Cell (m, q) covers the strikes K_q +- 2.25 (clipped to the axis), K_q = KMin + q (KMax -
/// KMin) / (Q - 1), and the maturities T_m +- 0.02, T_m = TMin + (m + 0.5) (TMax - TMin) / M. The
/// held mask stays on the chart model, not in the layout.</para>
/// <para>The Fourier kind (LAB12, spec Q-040, layout v14) has its own entries; they avoid the
/// shared header ([6] Progress is the paths, [11] Prefix the Monte Carlo paths used, [10] the tag)
/// and leave [19]..[22] at 0. Every value is in the engine's units: strikes, prices, errors and
/// standard errors as prices are, frequencies v and the integrand as they are:</para>
/// <code>
///   [2]  DrawnNodeCount      D, the grid nodes drawn (at most 241)
///   [3]  McCount             the Monte Carlo marks (7; 0 under NoData)
///   [4]  CurvePointCount     A, the analytic curve's strikes (241)
///   [5]  GridExponent        n, the grid size N = 2^n (for sameShape)
///   [7]  QuadratureNodeCount Q, the quadrature nodes v_j = j eta inside the integrand axis (0 when above 400)
///   [8]  WindowNodeCount     every grid node in [0.5 S0, 2 S0] (the caption's count)
///   [9]  NodesOffset         geometry index of the first node (= FourierGeometryHeaderLength; D x 3)
///   [12] CurveOffset         geometry index of the first curve point (= NodesOffset + 3D; A x 3)
///   [13] McOffset            geometry index of the first Monte Carlo mark (= CurveOffset + 3A; McCount x 4)
///   [14] IntegrandOffset     geometry index of the first integrand value (= McOffset + 4 McCount; 481)
///   [15] QuadratureOffset    geometry index of the first quadrature value (= IntegrandOffset + 481; Q)
///   [16] SmallPlotHeight     both small plots' height in viewBox units (400, relative to their width, 800; 0 in compact mode)
///   [17] NodesOffChart       the nodes in the window priced above PriceMax or below -1e-3 PriceMax
///   [18] ErrorsBelowFloor    the drawn nodes' errors at or below ErrorFloor
///   [23] Flags               bit 0 NoData, bit 1 Provisional (Monte Carlo), bit 2 TruncationBeyondAxis,
///                            bit 3 NodesThinned, bit 4 HasCaption
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] StrikeMin  [1] StrikeMax  [2] PriceMax                     the price chart (y from 0)
///   [3] ErrorYMin  [4] ErrorYMax                                   the error chart's log y, as values
///   [5] IntegrandXMax  [6] IntegrandYMin  [7] IntegrandYMax        the integrand chart (x from 0)
///   [8] TruncationPoint N eta  [9] K*  [10] S0  [11] ErrorFloor (1e-12)
///   [12] FrequencyStep eta                                 (FourierGeometryHeaderLength = 13)
///   NodesOffset      + 3d + 0..2 : node d's strike, FFT price, absolute error (NaN = no price, a gap)
///   CurveOffset      + 3a + 0..2 : curve point a's strike, analytic price, interpolated error (NaN = a gap)
///   McOffset         + 4m + 0..3 : mark m's strike, price, 1.96 SE half width, SE (NaN = undefined)
///   IntegrandOffset  + i        : the integrand at v = i IntegrandXMax / 480   (i = 0..480)
///   QuadratureOffset + j        : the integrand at v_j = j eta                 (j = 0..Q-1)
/// </code>
/// <para>The module draws a node priced above PriceMax or below -1e-3 PriceMax as a triangle on
/// the plot's edge and one in [-1e-3 PriceMax, 0) at 0, and an error at or below ErrorFloor on the
/// floor. A morph lerps the header but ErrorYMin and ErrorYMax, the node strikes and prices, the
/// curve, the Monte Carlo marks and the integrand; the rest is the target's.</para>
/// <para>The joint kind (LAB13, spec Q-064, layout v15) has its own entries; they avoid the shared
/// header. Its points are packed transformed, as the CAPM kind's (the exception to DEC-217): each
/// is the shown pair's (x, y) - (IndependentX, IndependentY) in the independent view, else (X, Y) -
/// and an in-slice flag, so the module draws them as they are:</para>
/// <code>
///   [2]  PointCount          P (= Prefix; 0 under NoData)
///   [3]  SampleSize          n
///   [4]  PointsOutside       the points beyond the held axes
///   [5]  Flags               bit 0 NoData, bit 1 Independent (the independent view), bit 2 Ellipses
///                            (normal family and ellipse on), bit 3 SliceTheory, bit 4 HasCaption
///                            (DEC-54), bit 5 SliceEmpty
///   [7]  PointsOffset        geometry index of the first point (= JointGeometryHeaderLength; 3P: x, y, in-slice 0/1)
///   [8]  MarginalXOffset     geometry index of the X marginal (= PointsOffset + 3P; MarginalBinCount densities, NaN undefined)
///   [9]  MarginalYOffset     geometry index of the Y marginal (= MarginalXOffset + MarginalBinCount)
///   [12] SliceOffset         geometry index of the slice histogram (= MarginalYOffset + MarginalBinCount;
///                            SliceBinCount densities, then JointSliceTheoryPointCount theory densities under SliceTheory)
///   [13] SmallPlotHeight     the slice plot's height in viewBox units (relative to its width, 800; 0 in compact mode)
///   [14] MarginalBinCount    36   [15] SliceBinCount 24   [16] SliceCount, the points in the slice
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin  [1] XMax  [2] YMin  [3] YMax                 the held axes (+-AxisRange sigma)
///   [4] BandLeft  [5] BandRight                            the slice band's edges in x, sigma_x (x0 -+ 0.25)
///   [6] L11  [7] L21  [8] L22                              the theory Cholesky factor (sigma_x, 0, sigma_y in
///                                                          the independent view); ellipse k at L (k cos t, k sin t)
///   [9] SliceYMax                                          1.1 x the largest slice bar or theory value (DEC-73)
///   [10] SliceBinMin  [11] SliceBinMax                     the slice histogram's current bin range (+-AxisRange sigma_y)
///   [12] MarginalXDensityMax                               the X marginal's largest density
///   [13] MarginalXHalfRange  [14] MarginalYHalfRange       the marginals' current half-ranges, AxisRange sigma
///   [15] MarginalYDensityMax                               the Y marginal's largest density
///                                                          (JointGeometryHeaderLength = 16)
///   PointsOffset      + 3t + 0..2 : point t's x, y and in-slice flag (1 in the slice, else 0)   (t = 0..P-1)
///   MarginalXOffset   + b        : the density of X bin b on -h + 2h [b, b + 1] / B (h = [13])  (b = 0..B-1)
///   MarginalYOffset   + b        : the density of Y bin b on -h + 2h [b, b + 1] / B (h = [14])  (b = 0..B-1)
///   SliceOffset       + j        : the density of slice bin j on [SliceBinMin, SliceBinMax]     (j = 0..S-1)
///   SliceOffset + S   + i        : the theory density at SliceBinMin + i (SliceBinMax - SliceBinMin) / 40   (i = 0..40)
/// </code>
/// <para>The module maps the marginals' bars onto the held axes [0]..[3] and clips them (a sigma
/// drag), and draws the slice plot's x axis over the held [YMin, YMax]. A morph lerps the header, x
/// and y of the points both frames hold and the bars of the three histograms; the in-slice entries,
/// the theory block when SliceTheory differs, the flags and the counters are the target's.</para>
/// <para>The regression kind (LAB14, spec Q-066, layout v16) has its own entries; they avoid the
/// shared header. Its points are packed as they are drawn, (x, y), as the CAPM kind's:</para>
/// <code>
///   [2]  PointCount          P (= Prefix; 0 only under NoData)
///   [3]  SampleSize          n
///   [4]  PointsOutside       the points beyond the held scatter axes
///   [5]  Flags               bit 0 NoData (no result), bit 1 OlsLine, bit 2 Extra, bit 3 WithoutExtraLine,
///                            bit 4 Squares, bit 5 Reverse, bit 6 HasCaption (DEC-54), bit 7 Heteroskedastic,
///                            bit 8 MapNoData (m &lt; 2: map and residuals empty, least-squares marks off)
///   [7]  PointsOffset        geometry index of the first point (= RegressionGeometryHeaderLength; 2P: x, y)
///   [8]  MapOffset           geometry index of the SSE map (= PointsOffset + 2P; G x G values, slope-major)
///   [9]  FitCount            m, the fit's observation count
///   [12] SmallPlotHeight     both small plots' height in viewBox units (400; 0 in compact mode)
///   [13] ResidualsOffset     geometry index of the residuals (= MapOffset + G^2; P + 1 values)
/// </code>
/// <para>Its geometry (Float64Array), in data units:</para>
/// <code>
///   [0] XMin  [1] XMax  [2] YMin  [3] YMax              the scatter (held during a drag)
///   [4] true intercept  [5] true slope
///   [6] OLS intercept  [7] OLS slope                     the contours' centre (NaN when undefined)
///   [8] c0  [9] c1                                       the trial line
///   [10] intercept  [11] slope                           the fit without the extra point (NaN when off)
///   [12] x_o  [13] y_o                                   the extra point
///   [14] intercept  [15] slope                           the reverse line in y-on-x form (NaN when off or undefined)
///   [16] ResidualMax                                     the residual plot's y half-range
///   [17] MapSseMin  [18] MapSseMax                       the SSE map's lowest and highest cell
///   [19] XMean  [20] Sxx                                 the fit's
///   [21] LevelBase                                       L, the contours' base level (NaN without contours)
///                                                        (RegressionGeometryHeaderLength = 22)
///   PointsOffset    + 2t + 0..1 : point t's x, y                                     (t = 0..P-1)
///   MapOffset       + jG + i    : the SSE at c0 = -10 + 20 (i + 0.5) / G, c1 = -5 + 10 (j + 0.5) / G   (i, j = 0..G-1)
///   ResidualsOffset + t         : point t's least-squares residual (t = 0..P-1), then the extra
///                                 point's at t = P; NaN when undefined
/// </code>
/// <para>The module draws the SSE map over the trial sliders' ranges, c0 in [-10, 10] and c1 in
/// [-5, 5], with G = sqrt(ResidualsOffset - MapOffset), and the contours as the exact ellipses
/// SSE(c0, c1) = k L around [6], [7] from m, [19] and [20]. A morph lerps the header, the points
/// both frames hold, the map and the residuals, and fades the extra point when bit 2 differs; the
/// flags and the counters are the target's.</para>
/// <para>The smile kind (LAB15, spec Q-069, layout v17) has its own entries; they avoid the shared
/// header ([6] Progress = 41, the run's items; [11] Prefix = the items ready of the drawn snapshot:
/// below 40 while the smile and term structure are held, 40 while only the surface is, else 41);
/// [15] and [17]..[22] are 0. Every volatility is the engine's fraction; the module shows percent:</para>
/// <code>
///   [2]  SmileStrikeCount        the smile's strikes (57)
///   [3]  SmileMaturityCount      the smile's maturities (3: T/4, T/2, T)
///   [4]  TermPointCount          the term structure's points (40)
///   [5]  SurfaceStrikeCount      the surface's strikes (29)
///   [7]  SurfaceMaturityCount    the surface's maturities (20)
///   [8]  UndefinedCount          the drawn surface's cells without an implied volatility
///   [9]  SmileOffset             geometry index of the smiles (= SmileGeometryHeaderLength; 3 x 57, maturity-major)
///   [12] TermOffset              geometry index of the term structure (= SmileOffset + 3 x 57; 40 x 2)
///   [13] SurfaceOffset           geometry index of the surface (= TermOffset + 2 x 40; 20 x 29, maturity-major)
///   [14] MarkersOffset           geometry index of the markers (= SurfaceOffset + 20 x 29; 3 values)
///   [16] SmallPlotHeight         both small plots' height in viewBox units (400, relative to their width, 800; 0 in compact mode)
///   [23] Flags                   bit 0 NoData (no defined volatility), bit 1 HasUndefined (UndefinedCount &gt; 0),
///                                bit 2 Compact (the three smiles only), bit 3 SurfaceHeld, bit 4 SmileHeld
/// </code>
/// <para>Its geometry (Float64Array):</para>
/// <code>
///   [0] MoneynessMin (0.7)  [1] MoneynessMax (1.4)     the smile's and the surface's x axis, K/S0
///   [2] VolatilityMin  [3] VolatilityMax               the smile's and the term structure's y axis
///   [4] MaturityMax                                    T: the term structure's x axis and the surface's y axis
///   [5] RootTheta  [6] RootV0                          sqrt(theta) and sqrt(v0)
///   [7] ScaleMin  [8] ScaleMax                         the surface's colour range (= the volatility axis)
///                                                      (SmileGeometryHeaderLength = 9)
///   SmileOffset   + 57 m + i  : the implied volatility at maturity m (0 T/4, 1 T/2, 2 T) and
///                               K/S0 = MoneynessMin + (MoneynessMax - MoneynessMin) i / 56; NaN = undefined, a gap
///   TermOffset    + 2 (j - 1) : term point j's maturity T j / 40 and its at-the-money volatility (NaN = a gap)
///   SurfaceOffset + 29 (j - 1) + i : cell (j, i), j = 1..20, i = 0..28, over K/S0 = 0.7 + 0.025 i +- 0.0125
///                               clipped to [0.7, 1.4] and T from T (j - 1) / 20 to T j / 20; NaN = masked
///   MarkersOffset + 0..2      : the at-the-money volatility at T, the implied volatility at 0.9 and at 1.1 at T
/// </code>
/// <para>With <see cref="SmileFlagSurfaceHeld"/> the module dims the surface's cells and hatch and
/// tags the surface plot; with <see cref="SmileFlagSmileHeld"/> it dims the smile's and the term
/// structure's lines and markers and tags both plots. A morph needs the same counts; it lerps the
/// header, the smiles, the term structure, the surface and the markers, a value that is not a
/// number in either frame taking the target's; the flags and the counters are the target's.</para>
/// <para>The Heston paths kind (LAB15's Paths tab, spec Q-070, layout v18) has its own entries; they
/// avoid the shared header ([6] Progress = the paths at the playback position, [11] Prefix = the
/// paths the drawing covers, N under a preview); [19]..[22] are 0. Its playback unit is a path:
/// every drawn path is whole, from step 0 to StepCount:</para>
/// <code>
///   [2]  DrawnPathCount   D, the drawn paths: the first min(50, Prefix) (0 under NoData)
///   [3]  GridCount        G, the grid's points (Lab06ChartModel.GridFor(StepCount): at most 800, both ends)
///   [4]  BinCount         the terminal histogram's bins (40)
///   [5]  ZeroPathCount    the drawn paths whose variance reached 0
///   [7]  SpotOffset       geometry index of the spot paths (= GridOffset + G; D x G, path-major)
///   [8]  VarianceOffset   geometry index of the variance paths v+ (= SpotOffset + D x G; D x G, path-major)
///   [9]  ZeroFlagsOffset  geometry index of the drawn paths' zero flags (= VarianceOffset + D x G; D)
///   [12] BinsOffset       geometry index of the bins (= ZeroFlagsOffset + D; 40 shares)
///   [13] DensityOffset    geometry index of the density (= BinsOffset + 40; 161 points)
///   [14] GridOffset       geometry index of the grid (= HestonPathsGeometryHeaderLength, 9; G steps)
///   [15] StepCount        the total step count, Lab15.StepCount(T, steps)
///   [16] SmallPlotHeight  both small plots' height in viewBox units (relative to their width, 800; 0 in compact mode)
///   [17] BelowCount       the paths whose ln S_T lies below LogMin (counted, never dropped)
///   [18] AboveCount       the paths whose ln S_T lies above LogMax
///   [23] Flags            bit 0 NoData (no paths: above the level, or none ready), bit 1 Provisional (a preview),
///                         bit 2 KStarBelow (ln K &lt; LogMin), bit 3 KStarAbove (ln K &gt; LogMax)
/// </code>
/// <para>Its geometry (Float64Array):</para>
/// <code>
///   [0] SpotMin  [1] SpotMax      the spot chart's y axis (parameters only)
///   [2] VarianceMax               the variance chart's y axis, [0, VarianceMax]
///   [3] T                         the spot and variance charts' x axis, [0, T]
///   [4] LogMin  [5] LogMax        the terminal chart's x axis, ln S_T (parameters only)
///   [6] DensityMax                the terminal chart's y axis, [0, DensityMax], a density
///   [7] Theta                     the variance chart's reference line
///   [8] LogStrike                 ln K, K = (K/S0) S0: the check strike on the histogram
///                                 (HestonPathsGeometryHeaderLength = 9)
///   GridOffset      + i       : grid point i's step (an integer; 0 first, StepCount last); time = step T / StepCount
///   SpotOffset      + G j + i : drawn path j's spot S at grid point i (NaN = a gap)
///   VarianceOffset  + G j + i : drawn path j's variance v+ at grid point i (NaN = a gap)
///   ZeroFlagsOffset + j       : 1 when drawn path j's variance reached 0, else 0
///   BinsOffset      + b       : bin b's share of the Prefix paths, over [LogMin + b w, LogMin + (b + 1) w],
///                               w = (LogMax - LogMin) / 40, b = 0..39; the module draws it at share / w, a density
///   DensityOffset   + c       : the normal density of ln S_T at the reference volatility at
///                               LogMin + (LogMax - LogMin) c / 160, c = 0..160 (NaN = a gap)
/// </code>
/// <para>NoData draws the axes, the theta line, the density and the strike, and no path, bar or
/// counter. Provisional draws the paths and the bars at a reduced alpha. KStarBelow and KStarAbove
/// pin the strike's line at the nearer edge of the terminal plot, labelled with an outward
/// chevron. A morph and a grow need the same StepCount, D, G and bins; they lerp the header, the
/// spot and variance paths, the bins and the density, a value that is not a number in either frame
/// taking the target's; the zero flags keep the source's until the tween ends; the grid, the
/// counters and the flags are the target's.</para>
/// <para>The module mirrors this table; a change here changes <see cref="Version"/> and the
/// module in the same commit.</para>
/// </remarks>
public static class StageLayout
{
    /// <summary>The layout table's version, <c>layout[VersionIndex]</c>.</summary>
    public const int Version = 18;

    /// <summary>The number of entries of the layout array, the same for every kind.</summary>
    public const int LayoutLength = 24;

    /// <summary>Layout index of <see cref="Version"/>.</summary>
    public const int VersionIndex = 0;

    /// <summary>Layout index of the kind: <see cref="KindContinuous"/>, <see cref="KindDiscrete"/>, <see cref="KindPaths"/>, <see cref="KindMeans"/>, <see cref="KindIntervals"/>, <see cref="KindTests"/>, <see cref="KindWalks"/>, <see cref="KindMonteCarlo"/>, <see cref="KindBrownian"/>, <see cref="KindCapm"/>, <see cref="KindOptionValue"/>, <see cref="KindMonteCarloPricing"/>, <see cref="KindHedge"/>, <see cref="KindLocalVolatility"/>, <see cref="KindFourier"/>, <see cref="KindJoint"/>, <see cref="KindRegression"/>, <see cref="KindSmile"/> or <see cref="KindHestonPaths"/>.</summary>
    public const int KindIndex = 1;

    /// <summary>Layout index of the progress: the observations shown, <c>k</c>.</summary>
    public const int ProgressIndex = 6;

    /// <summary>Layout index of the <see cref="StageTagKind"/>.</summary>
    public const int TagKindIndex = 10;

    /// <summary>Layout index of the prefix: the observations the drawing covers, <c>N</c>.</summary>
    public const int PrefixIndex = 11;

    /// <summary>The first index past the shared header and LAB01's entries: every kind's further entries start here.</summary>
    public const int ExtensionStart = 12;

    /// <summary>The kind of LAB01's chart of a continuous distribution: bars and a pdf curve.</summary>
    public const int KindContinuous = 0;

    /// <summary>The kind of LAB01's chart of a discrete distribution: bars and pmf markers.</summary>
    public const int KindDiscrete = 1;

    /// <summary>The kind of LAB02's charts: running-mean paths and the Error chart.</summary>
    public const int KindPaths = 2;

    /// <summary>The kind of LAB03's charts: the histogram of means with its overlay, and the Source chart under it.</summary>
    public const int KindMeans = 3;

    /// <summary>The kind of LAB04's charts: the stack of the last 100 intervals, the running coverage and the estimator bias.</summary>
    public const int KindIntervals = 4;

    /// <summary>The kind of LAB05's charts: the histogram of the test statistics, the power curve and the families of tests.</summary>
    public const int KindTests = 5;

    /// <summary>The kind of LAB06's charts: the random-walk paths with their band and mean, the position distribution and the time above zero.</summary>
    public const int KindWalks = 6;

    /// <summary>The kind of LAB07's charts: the main run's points on the unit square, the convergence of the estimate and the spread of the replicates.</summary>
    public const int KindMonteCarlo = 7;

    /// <summary>The kind of LAB08's charts: the price paths with their band, mean and GBM twins, the distribution of the price and the increments row.</summary>
    public const int KindBrownian = 8;

    /// <summary>The kind of LAB09's charts: the scatter of the asset against the market with the true and OLS lines, the risk decomposition and the Security Market Line.</summary>
    public const int KindCapm = 9;

    /// <summary>The kind of LAB10's Price tab: the option value against spot with the payoff at expiry, the strike line and the marker at S0.</summary>
    public const int KindOptionValue = 10;

    /// <summary>The kind of LAB10's Monte Carlo tab: the convergence of the running estimate with its band and the price line, and the distribution of S_T under it.</summary>
    public const int KindMonteCarloPricing = 11;

    /// <summary>The kind of LAB10's Hedging tab: path 1's price, hedge and model value and delta over time, the distribution of the hedge error and its spread against the rebalances.</summary>
    public const int KindHedge = 12;

    /// <summary>The kind of LAB11's charts: the heatmap of the selected surface over strike and maturity with its colour scale and the T* marker, and the slice at T* under it.</summary>
    public const int KindLocalVolatility = 13;

    /// <summary>The kind of LAB12's charts: call prices against strike with the analytic curve, the FFT grid nodes, the Monte Carlo marks and the K* marker, and under it the log error chart and the integrand at K*.</summary>
    public const int KindFourier = 14;

    /// <summary>The kind of LAB13's charts: the scatter of the shown pair with the slice band, the marginal strips and the theory ellipses, and under it the histogram of Y in the slice with its theory density.</summary>
    public const int KindJoint = 15;

    /// <summary>The kind of LAB14's charts: the scatter with the true, least-squares and trial lines and the trial line's handles, and under it the SSE map over the trial line's intercept and slope and the residual plot.</summary>
    public const int KindRegression = 16;

    /// <summary>The kind of LAB15's charts: the smile at three maturities with the at-the-money line and the skew points, and under it the term structure and the implied volatility surface.</summary>
    public const int KindSmile = 17;

    /// <summary>The kind of LAB15's Paths tab: the spot paths, and under them the variance paths with the theta line and the histogram of ln S_T against the normal density with the check strike.</summary>
    public const int KindHestonPaths = 18;

    /// <summary>Means kind: layout index of the Source chart's kind, <see cref="MeansSourcePdf"/> or <see cref="MeansSourcePmf"/>.</summary>
    public const int MeansSourceKindIndex = 12;

    /// <summary>Means kind: layout index of the Source chart's point count.</summary>
    public const int MeansSourcePointCountIndex = 13;

    /// <summary>Means kind: layout index of the geometry index of the first Source point.</summary>
    public const int MeansSourceOffsetIndex = 14;

    /// <summary>Means kind: layout index of the Source plot's height in viewBox units (as LAB02's Error plot height).</summary>
    public const int MeansSourcePlotHeightIndex = 15;

    /// <summary>Means kind: layout index of what the histogram shows, <see cref="MeansShowZ"/> or <see cref="MeansShowRaw"/>.</summary>
    public const int MeansShowIndex = 16;

    /// <summary>Means kind: layout index of the caption flag (1 for the DEC-54 above-level model).</summary>
    public const int MeansHasCaptionIndex = 17;

    /// <summary>Means kind: layout index of <c>n</c>, the observations per replicate.</summary>
    public const int MeansObservationsIndex = 18;

    /// <summary>Means kind: layout index of the histogram's x tick count.</summary>
    public const int MeansTickCountIndex = 19;

    /// <summary>Means kind: layout index of the geometry index of the first x tick value.</summary>
    public const int MeansTickOffsetIndex = 20;

    /// <summary>Means kind: the geometry header's length - the histogram's x/y ranges, then the Source chart's; the bars start here.</summary>
    public const int MeansGeometryHeaderLength = 8;

    /// <summary>Means kind: geometry index of the Source chart's x minimum (its x/y ranges are [4..7]).</summary>
    public const int MeansSourceXMinIndex = 4;

    /// <summary>Means kind: geometry index of the Source chart's x maximum.</summary>
    public const int MeansSourceXMaxIndex = 5;

    /// <summary>Means kind: geometry index of the Source chart's y minimum (always 0).</summary>
    public const int MeansSourceYMinIndex = 6;

    /// <summary>Means kind: geometry index of the Source chart's y maximum.</summary>
    public const int MeansSourceYMaxIndex = 7;

    /// <summary>Means kind, <see cref="MeansSourceKindIndex"/>: a pdf, drawn as the dashed theory curve.</summary>
    public const int MeansSourcePdf = 0;

    /// <summary>Means kind, <see cref="MeansSourceKindIndex"/>: a pmf, drawn as outlined markers.</summary>
    public const int MeansSourcePmf = 1;

    /// <summary>Means kind, <see cref="MeansShowIndex"/>: the standardised means Z.</summary>
    public const int MeansShowZ = 0;

    /// <summary>Means kind, <see cref="MeansShowIndex"/>: the raw replicate means.</summary>
    public const int MeansShowRaw = 1;

    /// <summary>Intervals kind: layout index of <c>I</c>, the stacked intervals (0..100).</summary>
    public const int IntervalsIntervalCountIndex = 2;

    /// <summary>Intervals kind: layout index of <c>P</c>, the running series' points (= the prefix).</summary>
    public const int IntervalsSeriesCountIndex = 3;

    /// <summary>Intervals kind: layout index of <c>B</c>, the coverage band's points (= R).</summary>
    public const int IntervalsBandCountIndex = 4;

    /// <summary>Intervals kind: layout index of <c>R</c>, the replicates.</summary>
    public const int IntervalsReplicatesIndex = 5;

    /// <summary>Intervals kind: layout index of the geometry index of the first interval.</summary>
    public const int IntervalsOffsetIndex = 7;

    /// <summary>Intervals kind: layout index of the geometry index of the first running-coverage point.</summary>
    public const int IntervalsCoverageOffsetIndex = 8;

    /// <summary>Intervals kind: layout index of the geometry index of the first band half-width.</summary>
    public const int IntervalsBandOffsetIndex = 9;

    /// <summary>Intervals kind: layout index of the geometry index of the first running mean of s<sup>2</sup><sub>n-1</sub>.</summary>
    public const int IntervalsUnbiasedOffsetIndex = 12;

    /// <summary>Intervals kind: layout index of the geometry index of the first running mean of s<sup>2</sup><sub>n</sub>.</summary>
    public const int IntervalsBiasedOffsetIndex = 13;

    /// <summary>Intervals kind: layout index of the coverage plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int IntervalsCoveragePlotHeightIndex = 14;

    /// <summary>Intervals kind: layout index of the bias plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int IntervalsBiasPlotHeightIndex = 15;

    /// <summary>Intervals kind: layout index of the caption flag (1 for the DEC-54 above-level model).</summary>
    public const int IntervalsHasCaptionIndex = 16;

    /// <summary>Intervals kind: layout index of <c>n</c>, the observations per replicate.</summary>
    public const int IntervalsObservationsIndex = 17;

    /// <summary>Intervals kind: layout index of the stack's x tick count.</summary>
    public const int IntervalsTickCountIndex = 18;

    /// <summary>Intervals kind: layout index of the geometry index of the first x tick value.</summary>
    public const int IntervalsTickOffsetIndex = 19;

    /// <summary>Intervals kind: layout index of the interval method, <see cref="IntervalsMethodT"/> or <see cref="IntervalsMethodZ"/>.</summary>
    public const int IntervalsMethodIndex = 20;

    /// <summary>Intervals kind: the geometry header's length - the stack's, the coverage plot's and the bias plot's ranges and theory values; the intervals start here.</summary>
    public const int IntervalsGeometryHeaderLength = 17;

    /// <summary>Intervals kind: geometry index of mu, the stack's theory line (the stack's x/y ranges are [0..3]).</summary>
    public const int IntervalsMuIndex = 4;

    /// <summary>Intervals kind: geometry index of the coverage plot's x minimum (always 1; its x/y ranges are [5..8]).</summary>
    public const int IntervalsCoverageXMinIndex = 5;

    /// <summary>Intervals kind: geometry index of the coverage plot's x maximum (R).</summary>
    public const int IntervalsCoverageXMaxIndex = 6;

    /// <summary>Intervals kind: geometry index of the coverage plot's y minimum (always 0).</summary>
    public const int IntervalsCoverageYMinIndex = 7;

    /// <summary>Intervals kind: geometry index of the coverage plot's y maximum (always 1).</summary>
    public const int IntervalsCoverageYMaxIndex = 8;

    /// <summary>Intervals kind: geometry index of <c>c</c>, the theoretical coverage.</summary>
    public const int IntervalsTheoreticalCoverageIndex = 9;

    /// <summary>Intervals kind: geometry index of the bias plot's x minimum (always 1; its x/y ranges are [10..13]).</summary>
    public const int IntervalsBiasXMinIndex = 10;

    /// <summary>Intervals kind: geometry index of the bias plot's x maximum (R).</summary>
    public const int IntervalsBiasXMaxIndex = 11;

    /// <summary>Intervals kind: geometry index of the bias plot's y minimum (always 0).</summary>
    public const int IntervalsBiasYMinIndex = 12;

    /// <summary>Intervals kind: geometry index of the bias plot's y maximum (1.25 sigma<sup>2</sup>).</summary>
    public const int IntervalsBiasYMaxIndex = 13;

    /// <summary>Intervals kind: geometry index of sigma<sup>2</sup>.</summary>
    public const int IntervalsSigmaSquaredIndex = 14;

    /// <summary>Intervals kind: geometry index of (n - 1) sigma<sup>2</sup> / n, the mean of s<sup>2</sup><sub>n</sub>.</summary>
    public const int IntervalsBiasedTargetIndex = 15;

    /// <summary>Intervals kind: geometry index of the nominal 1 - alpha (read only under z).</summary>
    public const int IntervalsNominalIndex = 16;

    /// <summary>Intervals kind: the entries per interval at <see cref="IntervalsOffsetIndex"/>: Lower, Upper, Covered (0/1), Replicate.</summary>
    public const int IntervalsStride = 4;

    /// <summary>Intervals kind, <see cref="IntervalsMethodIndex"/>: Student t intervals.</summary>
    public const int IntervalsMethodT = 0;

    /// <summary>Intervals kind, <see cref="IntervalsMethodIndex"/>: naive z intervals.</summary>
    public const int IntervalsMethodZ = 1;

    /// <summary>Tests kind: layout index of the histogram's bar count (40).</summary>
    public const int TestsBarCountIndex = 2;

    /// <summary>Tests kind: layout index of <c>T</c>, the complete family tiles shown (0..100).</summary>
    public const int TestsTileCountIndex = 3;

    /// <summary>Tests kind: layout index of <c>k</c>, the complete families.</summary>
    public const int TestsCompleteBlocksIndex = 4;

    /// <summary>Tests kind: layout index of <c>R</c>, the replicates.</summary>
    public const int TestsReplicatesIndex = 5;

    /// <summary>Tests kind: layout index of the geometry index of the first bar.</summary>
    public const int TestsBarsOffsetIndex = 7;

    /// <summary>Tests kind: layout index of the geometry index of the first H0 curve point; the true curve's points follow the H0 curve's.</summary>
    public const int TestsCurvesOffsetIndex = 8;

    /// <summary>Tests kind: layout index of the geometry index of the first power point.</summary>
    public const int TestsPowerOffsetIndex = 9;

    /// <summary>Tests kind: layout index of the geometry index of the first tile.</summary>
    public const int TestsTilesOffsetIndex = 12;

    /// <summary>Tests kind: layout index of the power plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int TestsPowerPlotHeightIndex = 13;

    /// <summary>Tests kind: layout index of the families plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int TestsFamiliesPlotHeightIndex = 14;

    /// <summary>Tests kind: layout index of the caption flag (1 for the DEC-54 above-level model).</summary>
    public const int TestsHasCaptionIndex = 15;

    /// <summary>Tests kind: layout index of the tests left of the Z axis.</summary>
    public const int TestsBelowIndex = 16;

    /// <summary>Tests kind: layout index of the tests right of the Z axis.</summary>
    public const int TestsAboveIndex = 17;

    /// <summary>Tests kind: layout index of the histogram's x tick count.</summary>
    public const int TestsTickCountIndex = 18;

    /// <summary>Tests kind: layout index of the geometry index of the first x tick value.</summary>
    public const int TestsTickOffsetIndex = 19;

    /// <summary>Tests kind: layout index of <c>C</c>, the points of each density curve.</summary>
    public const int TestsCurvePointCountIndex = 20;

    /// <summary>Tests kind: layout index of <c>Q</c>, the power curve's points.</summary>
    public const int TestsPowerPointCountIndex = 21;

    /// <summary>Tests kind: layout index of <c>m</c>, the family size.</summary>
    public const int TestsFamilySizeIndex = 22;

    /// <summary>Tests kind: layout index of the flags, <see cref="TestsFlagNullTrue"/>, <see cref="TestsFlagLatestRejected"/> and <see cref="TestsFlagNoData"/>.</summary>
    public const int TestsFlagsIndex = 23;

    /// <summary>Tests kind, <see cref="TestsFlagsIndex"/> bit 0: H0 is true (mu = mu0), so only the H0 curve is drawn.</summary>
    public const int TestsFlagNullTrue = 1;

    /// <summary>Tests kind, <see cref="TestsFlagsIndex"/> bit 1: the latest test rejects H0.</summary>
    public const int TestsFlagLatestRejected = 2;

    /// <summary>Tests kind, <see cref="TestsFlagsIndex"/> bit 2: no computed data (the DEC-54 model): no latest triangle, empirical dot, trailing tile, family caption or counters.</summary>
    public const int TestsFlagNoData = 4;

    /// <summary>Tests kind: the geometry header's length - the histogram's, the power plot's and the families' ranges and values; the bars start here.</summary>
    public const int TestsGeometryHeaderLength = 19;

    /// <summary>Tests kind: geometry index of the Z axis's minimum (the histogram's x/y ranges are [0..3]).</summary>
    public const int TestsZMinIndex = 0;

    /// <summary>Tests kind: geometry index of the Z axis's maximum.</summary>
    public const int TestsZMaxIndex = 1;

    /// <summary>Tests kind: geometry index of the histogram's y minimum (always 0).</summary>
    public const int TestsYMinIndex = 2;

    /// <summary>Tests kind: geometry index of the histogram's y maximum.</summary>
    public const int TestsYMaxIndex = 3;

    /// <summary>Tests kind: geometry index of <c>c</c>, the critical value.</summary>
    public const int TestsCriticalValueIndex = 4;

    /// <summary>Tests kind: geometry index of Delta, the true curve's centre.</summary>
    public const int TestsDeltaIndex = 5;

    /// <summary>Tests kind: geometry index of the latest test's Z (0 when the prefix is 0).</summary>
    public const int TestsLatestZIndex = 6;

    /// <summary>Tests kind: geometry index of the power plot's x minimum (its x/y ranges are [7..10]).</summary>
    public const int TestsPowerXMinIndex = 7;

    /// <summary>Tests kind: geometry index of the power plot's x maximum.</summary>
    public const int TestsPowerXMaxIndex = 8;

    /// <summary>Tests kind: geometry index of the power plot's y minimum (always 0).</summary>
    public const int TestsPowerYMinIndex = 9;

    /// <summary>Tests kind: geometry index of the power plot's y maximum (always 1).</summary>
    public const int TestsPowerYMaxIndex = 10;

    /// <summary>Tests kind: geometry index of mu0, the hypothesised mean.</summary>
    public const int TestsMu0Index = 11;

    /// <summary>Tests kind: geometry index of mu, the true mean.</summary>
    public const int TestsMuIndex = 12;

    /// <summary>Tests kind: geometry index of the theory power at mu (the ring).</summary>
    public const int TestsPowerIndex = 13;

    /// <summary>Tests kind: geometry index of the empirical rejection rate (0 when the prefix is 0).</summary>
    public const int TestsRejectionRateIndex = 14;

    /// <summary>Tests kind: geometry index of alpha, the significance level.</summary>
    public const int TestsAlphaIndex = 15;

    /// <summary>Tests kind: geometry index of the empirical family share (0 when k = 0, and then no fill is drawn).</summary>
    public const int TestsFamilyRateIndex = 16;

    /// <summary>Tests kind: geometry index of the theory family share, 1 - (1 - p)<sup>m</sup>.</summary>
    public const int TestsExpectedFamilyRateIndex = 17;

    /// <summary>Tests kind: geometry index of p, the theory rejection rate of one test (alpha or the power).</summary>
    public const int TestsExpectedRejectionRateIndex = 18;

    /// <summary>Tests kind: the entries per bar at <see cref="TestsBarsOffsetIndex"/>: x0, x1, density.</summary>
    public const int TestsBarStride = 3;

    /// <summary>Tests kind: the entries per curve or power point: x, y.</summary>
    public const int TestsPointStride = 2;

    /// <summary>Walks kind: layout index of <c>D</c> = min(M, 200), the drawn paths (0 under NoData).</summary>
    public const int WalksDrawnPathCountIndex = 2;

    /// <summary>Walks kind: layout index of <c>P</c>, the points of each drawn path (0 at prefix 0 or under NoData).</summary>
    public const int WalksPointsPerPathIndex = 3;

    /// <summary>Walks kind: layout index of the highlighted path, always 0 (path 1).</summary>
    public const int WalksHighlightIndexIndex = 4;

    /// <summary>Walks kind: layout index of <c>M</c>, the paths (the "Showing 200 of M paths" caption when M &gt; 200).</summary>
    public const int WalksPathCountIndex = 5;

    /// <summary>Walks kind: layout index of <c>K</c>, the steps.</summary>
    public const int WalksStepsIndex = 7;

    /// <summary>Walks kind: layout index of <c>G</c>, the k grid's points.</summary>
    public const int WalksGridCountIndex = 8;

    /// <summary>Walks kind: layout index of the geometry index of the first grid point (= <see cref="WalksGeometryHeaderLength"/>).</summary>
    public const int WalksGridOffsetIndex = 9;

    /// <summary>Walks kind: layout index of the geometry index of the first path position (path-major, D x P).</summary>
    public const int WalksYOffsetIndex = 12;

    /// <summary>Walks kind: layout index of the geometry index of the first band half width (G, at the grid points).</summary>
    public const int WalksBandOffsetIndex = 13;

    /// <summary>Walks kind: layout index of <c>B</c>, the position bars inside the axis.</summary>
    public const int WalksBarCountIndex = 14;

    /// <summary>Walks kind: layout index of the geometry index of the first position bar (S, empirical mass).</summary>
    public const int WalksBarsOffsetIndex = 15;

    /// <summary>Walks kind: layout index of the geometry index of the first pmf value (B).</summary>
    public const int WalksMassOffsetIndex = 16;

    /// <summary>Walks kind: layout index of the geometry index of the first time-above-zero density (<see cref="WalksTimeBinCount"/>).</summary>
    public const int WalksTimeOffsetIndex = 17;

    /// <summary>Walks kind: layout index of both small plots' height in viewBox units (relative to their own width, 800).</summary>
    public const int WalksSmallPlotHeightIndex = 18;

    /// <summary>Walks kind: layout index of the caption flag (1 for the DEC-54 above-level model).</summary>
    public const int WalksHasCaptionIndex = 19;

    /// <summary>Walks kind: layout index of the positions below the position chart's axis or the engine's range.</summary>
    public const int WalksBelowIndex = 20;

    /// <summary>Walks kind: layout index of the positions above the position chart's axis or the engine's range.</summary>
    public const int WalksAboveIndex = 21;

    /// <summary>Walks kind: layout index of the flags, <see cref="WalksFlagFair"/>, <see cref="WalksFlagNoData"/> and <see cref="WalksFlagTimeEmpty"/>.</summary>
    public const int WalksFlagsIndex = 22;

    /// <summary>Walks kind, <see cref="WalksFlagsIndex"/> bit 0: p = 0.5, so the arcsine curve is drawn.</summary>
    public const int WalksFlagFair = 1;

    /// <summary>Walks kind, <see cref="WalksFlagsIndex"/> bit 1: no computed data (the DEC-54 model): no paths, bars or counters.</summary>
    public const int WalksFlagNoData = 2;

    /// <summary>Walks kind, <see cref="WalksFlagsIndex"/> bit 2: the prefix is 0, so the time-above-zero chart has no bars.</summary>
    public const int WalksFlagTimeEmpty = 4;

    /// <summary>Walks kind: the geometry header's length - the three charts' ranges, the mean slope and the mean at the prefix; the grid starts here.</summary>
    public const int WalksGeometryHeaderLength = 12;

    /// <summary>Walks kind: geometry index of the paths chart's x minimum (0; its x/y ranges are [0..3]).</summary>
    public const int WalksPathsXMinIndex = 0;

    /// <summary>Walks kind: geometry index of the paths chart's x maximum (K).</summary>
    public const int WalksPathsXMaxIndex = 1;

    /// <summary>Walks kind: geometry index of the paths chart's y minimum.</summary>
    public const int WalksPathsYMinIndex = 2;

    /// <summary>Walks kind: geometry index of the paths chart's y maximum.</summary>
    public const int WalksPathsYMaxIndex = 3;

    /// <summary>Walks kind: geometry index of the position chart's x minimum (= the paths chart's y minimum; its x/y ranges are [4..7]).</summary>
    public const int WalksPositionsXMinIndex = 4;

    /// <summary>Walks kind: geometry index of the position chart's x maximum (= the paths chart's y maximum).</summary>
    public const int WalksPositionsXMaxIndex = 5;

    /// <summary>Walks kind: geometry index of the position chart's y minimum (always 0).</summary>
    public const int WalksPositionsYMinIndex = 6;

    /// <summary>Walks kind: geometry index of the position chart's y maximum.</summary>
    public const int WalksPositionsYMaxIndex = 7;

    /// <summary>Walks kind: geometry index of the time-above-zero chart's y minimum (always 0; its x axis is [0, 1]).</summary>
    public const int WalksTimeYMinIndex = 8;

    /// <summary>Walks kind: geometry index of the time-above-zero chart's y maximum.</summary>
    public const int WalksTimeYMaxIndex = 9;

    /// <summary>Walks kind: geometry index of the mean slope 2p - 1 (the mean line is slope x k).</summary>
    public const int WalksMeanSlopeIndex = 10;

    /// <summary>Walks kind: geometry index of the theoretical mean at the prefix, Prefix (2p - 1).</summary>
    public const int WalksMeanAtPrefixIndex = 11;

    /// <summary>Walks kind: the entries per position bar at <see cref="WalksBarsOffsetIndex"/>: S, empirical mass.</summary>
    public const int WalksBarStride = 2;

    /// <summary>Walks kind: the time-above-zero chart's bins (20, each 0.05 wide).</summary>
    public const int WalksTimeBinCount = 20;

    /// <summary>Monte Carlo kind: layout index of <c>D</c> = min(Prefix, 20 000), the main run's points drawn as dots.</summary>
    public const int MonteCarloDotCountIndex = 2;

    /// <summary>Monte Carlo kind: layout index of <c>G</c>, the raster's side in cells (100 past the dots, under either estimator; else 0).</summary>
    public const int MonteCarloRasterSizeIndex = 3;

    /// <summary>Monte Carlo kind: layout index of <c>P</c>, the convergence trace's grid points (at most 1 600).</summary>
    public const int MonteCarloTraceCountIndex = 4;

    /// <summary>Monte Carlo kind: layout index of <c>R</c>, the replicates.</summary>
    public const int MonteCarloReplicatesIndex = 5;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first dot (= <see cref="MonteCarloGeometryHeaderLength"/>).</summary>
    public const int MonteCarloDotsOffsetIndex = 7;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first raster cell.</summary>
    public const int MonteCarloRasterOffsetIndex = 8;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first trace point.</summary>
    public const int MonteCarloTraceOffsetIndex = 9;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first spread bar.</summary>
    public const int MonteCarloBarsOffsetIndex = 12;

    /// <summary>Monte Carlo kind: layout index of the convergence plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int MonteCarloConvergencePlotHeightIndex = 13;

    /// <summary>Monte Carlo kind: layout index of the spread plot's height in viewBox units (relative to its own width, 800).</summary>
    public const int MonteCarloSpreadPlotHeightIndex = 14;

    /// <summary>Monte Carlo kind: layout index of the caption flag (1 for the DEC-54 above-level model).</summary>
    public const int MonteCarloHasCaptionIndex = 15;

    /// <summary>Monte Carlo kind: layout index of the replicates left of the spread axis.</summary>
    public const int MonteCarloBelowIndex = 16;

    /// <summary>Monte Carlo kind: layout index of the replicates right of the spread axis.</summary>
    public const int MonteCarloAboveIndex = 17;

    /// <summary>Monte Carlo kind: layout index of the spread's x tick count.</summary>
    public const int MonteCarloTickCountIndex = 18;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first x tick value.</summary>
    public const int MonteCarloTickOffsetIndex = 19;

    /// <summary>Monte Carlo kind: layout index of <c>C</c>, the spread curve's points (401), also the band's.</summary>
    public const int MonteCarloCurvePointCountIndex = 20;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first spread curve point.</summary>
    public const int MonteCarloCurveOffsetIndex = 21;

    /// <summary>Monte Carlo kind: layout index of the geometry index of the first band point.</summary>
    public const int MonteCarloBandOffsetIndex = 22;

    /// <summary>Monte Carlo kind: layout index of the flags, <see cref="MonteCarloFlagMainMarker"/>, <see cref="MonteCarloFlagSpread"/>, <see cref="MonteCarloFlagNoData"/> and <see cref="MonteCarloFlagMeanValue"/>.</summary>
    public const int MonteCarloFlagsIndex = 23;

    /// <summary>Monte Carlo kind, <see cref="MonteCarloFlagsIndex"/> bit 0: the main run's marker is drawn (Prefix &gt;= 1).</summary>
    public const int MonteCarloFlagMainMarker = 1;

    /// <summary>Monte Carlo kind, <see cref="MonteCarloFlagsIndex"/> bit 1: R &gt;= 2 and Prefix &gt;= 1, so the spread bars and Below/Above are drawn; the curve does not depend on it.</summary>
    public const int MonteCarloFlagSpread = 2;

    /// <summary>Monte Carlo kind, <see cref="MonteCarloFlagsIndex"/> bit 2: no computed data (the DEC-54 model): no dots, raster, trace, bars or marker.</summary>
    public const int MonteCarloFlagNoData = 4;

    /// <summary>Monte Carlo kind, <see cref="MonteCarloFlagsIndex"/> bit 3: the mean-value estimator (clear: hit or miss).</summary>
    public const int MonteCarloFlagMeanValue = 8;

    /// <summary>Monte Carlo kind: the geometry header's length - pi, the main estimate, the three charts' ranges, the variance, the scale, the raster's maximum and alpha, the band's z and N; the dots start here.</summary>
    public const int MonteCarloGeometryHeaderLength = 14;

    /// <summary>Monte Carlo kind: geometry index of pi.</summary>
    public const int MonteCarloPiIndex = 0;

    /// <summary>Monte Carlo kind: geometry index of the main run's pi-hat (0 at Prefix 0).</summary>
    public const int MonteCarloMainEstimateIndex = 1;

    /// <summary>Monte Carlo kind: geometry index of the convergence plot's y minimum (0).</summary>
    public const int MonteCarloConvergenceYMinIndex = 2;

    /// <summary>Monte Carlo kind: geometry index of the convergence plot's y maximum (4).</summary>
    public const int MonteCarloConvergenceYMaxIndex = 3;

    /// <summary>Monte Carlo kind: geometry index of the convergence plot's log x axis end (the held or current max(N, 10)).</summary>
    public const int MonteCarloConvergenceXMaxIndex = 4;

    /// <summary>Monte Carlo kind: geometry index of the spread plot's x minimum (the hit-or-miss scale under either estimator, at least 0).</summary>
    public const int MonteCarloSpreadXMinIndex = 5;

    /// <summary>Monte Carlo kind: geometry index of the spread plot's x maximum (the hit-or-miss scale under either estimator, at most 4).</summary>
    public const int MonteCarloSpreadXMaxIndex = 6;

    /// <summary>Monte Carlo kind: geometry index of the spread plot's y maximum.</summary>
    public const int MonteCarloSpreadYMaxIndex = 7;

    /// <summary>Monte Carlo kind: geometry index of the selected estimator's variance per point v.</summary>
    public const int MonteCarloVariancePerPointIndex = 8;

    /// <summary>Monte Carlo kind: geometry index of SpreadScale, the factor that maps a T bin edge to pi-hat (pi + edge * SpreadScale).</summary>
    public const int MonteCarloSpreadScaleIndex = 9;

    /// <summary>Monte Carlo kind: geometry index of the largest raster cell total (0 when there is none).</summary>
    public const int MonteCarloRasterMaxCountIndex = 10;

    /// <summary>Monte Carlo kind: geometry index of the band's z, 1.96.</summary>
    public const int MonteCarloBandZIndex = 11;

    /// <summary>Monte Carlo kind: geometry index of the raster's alpha (1 under hit or miss, 0 under mean value).</summary>
    public const int MonteCarloRasterAlphaIndex = 12;

    /// <summary>Monte Carlo kind: geometry index of N, the points of each replicate.</summary>
    public const int MonteCarloPointsIndex = 13;

    /// <summary>Monte Carlo kind: the entries per dot at <see cref="MonteCarloDotsOffsetIndex"/>: x, y, hit (0/1).</summary>
    public const int MonteCarloDotStride = 3;

    /// <summary>Monte Carlo kind: the entries per raster cell at <see cref="MonteCarloRasterOffsetIndex"/>: hits, misses.</summary>
    public const int MonteCarloCellStride = 2;

    /// <summary>Monte Carlo kind: the entries per bar at <see cref="MonteCarloBarsOffsetIndex"/>: x0, x1, density.</summary>
    public const int MonteCarloBarStride = 3;

    /// <summary>Monte Carlo kind: the spread's bars (40, the engine's bins).</summary>
    public const int MonteCarloBarCount = 40;

    /// <summary>Monte Carlo kind: the entries per trace, curve or band point: x (or k), y (or the half width).</summary>
    public const int MonteCarloPointStride = 2;

    /// <summary>Brownian kind: layout index of <c>D</c> = min(M, 200), the drawn paths (0 under NoData).</summary>
    public const int BrownianDrawnPathCountIndex = 2;

    /// <summary>Brownian kind: layout index of <c>P</c>, the points of each drawn path (0 at prefix 0 or under NoData).</summary>
    public const int BrownianPointsPerPathIndex = 3;

    /// <summary>Brownian kind: layout index of the highlighted path, always 0 (path 1).</summary>
    public const int BrownianHighlightIndexIndex = 4;

    /// <summary>Brownian kind: layout index of <c>M</c>, the paths (the "Showing 200 of M paths" caption when M &gt; 200).</summary>
    public const int BrownianPathCountIndex = 5;

    /// <summary>Brownian kind: layout index of <c>K</c>, the steps.</summary>
    public const int BrownianStepsIndex = 7;

    /// <summary>Brownian kind: layout index of <c>G</c>, the grid's points.</summary>
    public const int BrownianGridCountIndex = 8;

    /// <summary>Brownian kind: layout index of the geometry index of the first grid step (= <see cref="BrownianGeometryHeaderLength"/>).</summary>
    public const int BrownianGridOffsetIndex = 9;

    /// <summary>Brownian kind: layout index of the geometry index of the first sum B (path-major, D x P).</summary>
    public const int BrownianSumsOffsetIndex = 12;

    /// <summary>Brownian kind: layout index of the geometry index of the first band half width (G, at the grid points).</summary>
    public const int BrownianBandOffsetIndex = 13;

    /// <summary>Brownian kind: layout index of the geometry index of the first price bar (x0, x1, density).</summary>
    public const int BrownianPriceBarsOffsetIndex = 14;

    /// <summary>Brownian kind: layout index of the geometry index of the first price density (<see cref="BrownianCurvePointCount"/>).</summary>
    public const int BrownianPriceCurveOffsetIndex = 15;

    /// <summary>Brownian kind: layout index of the geometry index of the first increment density (0 when the increments are off).</summary>
    public const int BrownianIncrementBarsOffsetIndex = 16;

    /// <summary>Brownian kind: layout index of the geometry index of the first moment pair (mean B, variance B; 0 when the increments are off).</summary>
    public const int BrownianMomentsOffsetIndex = 17;

    /// <summary>Brownian kind: layout index of both small plots' height in viewBox units (400 relative to their own width, 800; 0 when the increments are off).</summary>
    public const int BrownianSmallPlotHeightIndex = 18;

    /// <summary>Brownian kind: layout index of the prices below the distribution's axis.</summary>
    public const int BrownianPriceBelowIndex = 19;

    /// <summary>Brownian kind: layout index of the prices above the distribution's axis.</summary>
    public const int BrownianPriceAboveIndex = 20;

    /// <summary>Brownian kind: layout index of the increments below the increments chart's axis.</summary>
    public const int BrownianIncrementBelowIndex = 21;

    /// <summary>Brownian kind: layout index of the increments above the increments chart's axis.</summary>
    public const int BrownianIncrementAboveIndex = 22;

    /// <summary>Brownian kind: layout index of the flags, <see cref="BrownianFlagNoData"/> to <see cref="BrownianFlagHasCaption"/>.</summary>
    public const int BrownianFlagsIndex = 23;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no paths, bars or counters.</summary>
    public const int BrownianFlagNoData = 1;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 1: the prefix is 0: no price curve, no increment bars.</summary>
    public const int BrownianFlagStepZero = 2;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 2: the GBM overlay is on and its volatility defined, so the twins are drawn.</summary>
    public const int BrownianFlagGbm = 4;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 3: the GBM overlay is on and its volatility undefined, so its caption is drawn.</summary>
    public const int BrownianFlagGbmUndefined = 8;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 4: the increments row is shown.</summary>
    public const int BrownianFlagIncrements = 16;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 5: 0 is in the paths chart's y range, so the zero line is drawn.</summary>
    public const int BrownianFlagZeroInRange = 32;

    /// <summary>Brownian kind, <see cref="BrownianFlagsIndex"/> bit 6: the DEC-54 caption is drawn.</summary>
    public const int BrownianFlagHasCaption = 64;

    /// <summary>Brownian kind: the geometry header's length - the paths chart's ranges, the model values, the model horizon, the two density maxima and the distribution's x range; the grid starts here.</summary>
    public const int BrownianGeometryHeaderLength = 14;

    /// <summary>Brownian kind: geometry index of the paths chart's x minimum (0; its x/y ranges are [0..3]).</summary>
    public const int BrownianXMinIndex = 0;

    /// <summary>Brownian kind: geometry index of the paths chart's x maximum, the axis horizon (held during a drag).</summary>
    public const int BrownianXMaxIndex = 1;

    /// <summary>Brownian kind: geometry index of the paths chart's y minimum.</summary>
    public const int BrownianYMinIndex = 2;

    /// <summary>Brownian kind: geometry index of the paths chart's y maximum.</summary>
    public const int BrownianYMaxIndex = 3;

    /// <summary>Brownian kind: geometry index of S0, the initial price.</summary>
    public const int BrownianInitialPriceIndex = 4;

    /// <summary>Brownian kind: geometry index of nu, the drift.</summary>
    public const int BrownianDriftIndex = 5;

    /// <summary>Brownian kind: geometry index of sigma_abs, the volatility.</summary>
    public const int BrownianVolatilityIndex = 6;

    /// <summary>Brownian kind: geometry index of sigma_g, the GBM volatility (0 when undefined, never NaN).</summary>
    public const int BrownianGbmVolatilityIndex = 7;

    /// <summary>Brownian kind: geometry index of mu, the GBM drift (0 when the GBM volatility is undefined, never NaN).</summary>
    public const int BrownianGbmDriftIndex = 8;

    /// <summary>Brownian kind: geometry index of T, the model horizon (the module's t = k T / K).</summary>
    public const int BrownianHorizonIndex = 9;

    /// <summary>Brownian kind: geometry index of the distribution chart's y maximum.</summary>
    public const int BrownianPriceYMaxIndex = 10;

    /// <summary>Brownian kind: geometry index of the increments chart's y maximum.</summary>
    public const int BrownianIncrementYMaxIndex = 11;

    /// <summary>Brownian kind: geometry index of the distribution chart's x minimum (DEC-229: the engine's price range, held during a drag).</summary>
    public const int BrownianDistributionXMinIndex = 12;

    /// <summary>Brownian kind: geometry index of the distribution chart's x maximum (DEC-229).</summary>
    public const int BrownianDistributionXMaxIndex = 13;

    /// <summary>Brownian kind: the price bars and the increment bars (40 each).</summary>
    public const int BrownianBarCount = 40;

    /// <summary>Brownian kind: the entries per price bar at <see cref="BrownianPriceBarsOffsetIndex"/>: x0, x1, density.</summary>
    public const int BrownianBarStride = 3;

    /// <summary>Brownian kind: the entries per moment point at <see cref="BrownianMomentsOffsetIndex"/>: mean B, variance B.</summary>
    public const int BrownianMomentStride = 2;

    /// <summary>Brownian kind: the price density's points, evenly spaced over the distribution's x range.</summary>
    public const int BrownianCurvePointCount = 241;

    /// <summary>CAPM kind: layout index of <c>P</c>, the points drawn (= Prefix; 0 under NoData).</summary>
    public const int CapmPointCountIndex = 2;

    /// <summary>CAPM kind: layout index of <c>n</c>, the periods.</summary>
    public const int CapmPeriodsIndex = 3;

    /// <summary>CAPM kind: layout index of the points beyond the held scatter axes.</summary>
    public const int CapmPointsOutsideIndex = 4;

    /// <summary>CAPM kind: layout index of the flags, <see cref="CapmFlagNoData"/> to <see cref="CapmFlagSmlEstimates"/>.</summary>
    public const int CapmFlagsIndex = 5;

    /// <summary>CAPM kind: layout index of the geometry index of the first point (= <see cref="CapmGeometryHeaderLength"/>; 2P: x, y).</summary>
    public const int CapmPointsOffsetIndex = 7;

    /// <summary>CAPM kind: layout index of the geometry index of the decomposition (= PointsOffset + 2P; <see cref="CapmDecompositionLength"/> entries).</summary>
    public const int CapmDecompositionOffsetIndex = 8;

    /// <summary>CAPM kind: layout index of the geometry index of the SML values (= DecompositionOffset + 4; <see cref="CapmSmlAssetCount"/> x <see cref="CapmSmlStride"/>).</summary>
    public const int CapmSmlOffsetIndex = 9;

    /// <summary>CAPM kind: layout index of both small plots' height in viewBox units (400 relative to their own width, 800; 0 in compact mode).</summary>
    public const int CapmSmallPlotHeightIndex = 12;

    /// <summary>CAPM kind: layout index of the SML points beyond the held SML axes.</summary>
    public const int CapmSmlOutsideIndex = 13;

    /// <summary>CAPM kind, <see cref="CapmFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no points and no sample bars.</summary>
    public const int CapmFlagNoData = 1;

    /// <summary>CAPM kind, <see cref="CapmFlagsIndex"/> bit 1: raw returns are shown (the points and lines carry R_f).</summary>
    public const int CapmFlagRaw = 2;

    /// <summary>CAPM kind, <see cref="CapmFlagsIndex"/> bit 2: the OLS line is drawn (Beta and Alpha defined).</summary>
    public const int CapmFlagOlsLine = 4;

    /// <summary>CAPM kind, <see cref="CapmFlagsIndex"/> bit 3: the DEC-54 caption is drawn.</summary>
    public const int CapmFlagHasCaption = 8;

    /// <summary>CAPM kind, <see cref="CapmFlagsIndex"/> bit 4: the SML assets' estimated betas are defined, so their dots are drawn.</summary>
    public const int CapmFlagSmlEstimates = 16;

    /// <summary>CAPM kind: the geometry header's length - the scatter's ranges, the two lines, the decomposition's y maximum, the SML's ranges, slope and shift; the points start here.</summary>
    public const int CapmGeometryHeaderLength = 16;

    /// <summary>CAPM kind: geometry index of the scatter's x minimum (held during a drag).</summary>
    public const int CapmXMinIndex = 0;

    /// <summary>CAPM kind: geometry index of the scatter's x maximum.</summary>
    public const int CapmXMaxIndex = 1;

    /// <summary>CAPM kind: geometry index of the scatter's y minimum.</summary>
    public const int CapmYMinIndex = 2;

    /// <summary>CAPM kind: geometry index of the scatter's y maximum.</summary>
    public const int CapmYMaxIndex = 3;

    /// <summary>CAPM kind: geometry index of the true line's intercept (alpha, or RawIntercept when raw).</summary>
    public const int CapmTrueInterceptIndex = 4;

    /// <summary>CAPM kind: geometry index of the true line's slope, beta.</summary>
    public const int CapmTrueSlopeIndex = 5;

    /// <summary>CAPM kind: geometry index of the OLS line's intercept (Alpha, plus R_f (1 - Beta) when raw).</summary>
    public const int CapmOlsInterceptIndex = 6;

    /// <summary>CAPM kind: geometry index of the OLS line's slope, Beta (NaN when undefined).</summary>
    public const int CapmOlsSlopeIndex = 7;

    /// <summary>CAPM kind: geometry index of the decomposition chart's y maximum.</summary>
    public const int CapmDecompositionYMaxIndex = 8;

    /// <summary>CAPM kind: geometry index of the SML chart's x minimum (held during a drag).</summary>
    public const int CapmSmlXMinIndex = 9;

    /// <summary>CAPM kind: geometry index of the SML chart's x maximum.</summary>
    public const int CapmSmlXMaxIndex = 10;

    /// <summary>CAPM kind: geometry index of the SML chart's y minimum.</summary>
    public const int CapmSmlYMinIndex = 11;

    /// <summary>CAPM kind: geometry index of the SML chart's y maximum.</summary>
    public const int CapmSmlYMaxIndex = 12;

    /// <summary>CAPM kind: geometry index of the SML line's slope, m_x.</summary>
    public const int CapmSmlSlopeIndex = 13;

    /// <summary>CAPM kind: geometry index of SmlShift, the SML's vertical shift - R_f when raw, else 0.</summary>
    public const int CapmSmlShiftIndex = 14;

    /// <summary>CAPM kind: geometry index of RiskFree, R_f in both states; the scatter's lines span [XMin + SmlShift, XMax - RiskFree + SmlShift].</summary>
    public const int CapmRiskFreeIndex = 15;

    /// <summary>CAPM kind: the entries per point at <see cref="CapmPointsOffsetIndex"/>: x, y.</summary>
    public const int CapmPointStride = 2;

    /// <summary>CAPM kind: the decomposition's entries - theory systematic, theory idiosyncratic, sample systematic, sample idiosyncratic.</summary>
    public const int CapmDecompositionLength = 4;

    /// <summary>CAPM kind: the SML's assets - the five SML assets in SmlBetas order, then the studied asset.</summary>
    public const int CapmSmlAssetCount = 6;

    /// <summary>CAPM kind: the entries per SML asset at <see cref="CapmSmlOffsetIndex"/>: true beta, estimated beta, mean excess return.</summary>
    public const int CapmSmlStride = 3;

    /// <summary>Option value kind: layout index of the curve's point count C (<see cref="OptionValueCurvePointCount"/>).</summary>
    public const int OptionValueCurvePointCountIndex = 2;

    /// <summary>Option value kind: layout index of the option type, 0 call or 1 put.</summary>
    public const int OptionValueTypeIndex = 3;

    /// <summary>Option value kind: layout index of the geometry index of the first curve value (= <see cref="OptionValueGeometryHeaderLength"/>; C values).</summary>
    public const int OptionValueCurveOffsetIndex = 9;

    /// <summary>Option value kind: layout index of the geometry index of the first payoff value (= CurveOffset + C; C values).</summary>
    public const int OptionValuePayoffOffsetIndex = 12;

    /// <summary>Option value kind: layout index of the flags, <see cref="OptionValueFlagNoData"/> to <see cref="OptionValueFlagHasCaption"/>.</summary>
    public const int OptionValueFlagsIndex = 13;

    /// <summary>Option value kind, <see cref="OptionValueFlagsIndex"/> bit 0: no computed data: no curve and no marker.</summary>
    public const int OptionValueFlagNoData = 1;

    /// <summary>Option value kind, <see cref="OptionValueFlagsIndex"/> bit 1: T = 0, the curve equals the payoff.</summary>
    public const int OptionValueFlagExpired = 2;

    /// <summary>Option value kind, <see cref="OptionValueFlagsIndex"/> bit 2: sigma = 0, the value is the discounted payoff.</summary>
    public const int OptionValueFlagNoDiffusion = 4;

    /// <summary>Option value kind, <see cref="OptionValueFlagsIndex"/> bit 3: the caption row carries the Price chart's caption (Expired wins over NoDiffusion).</summary>
    public const int OptionValueFlagHasCaption = 8;

    /// <summary>Option value kind: the geometry header's length; the curve starts here.</summary>
    public const int OptionValueGeometryHeaderLength = 8;

    /// <summary>Option value kind: geometry index of the spot axis's lower end, 0.25 K.</summary>
    public const int OptionValueXMinIndex = 0;

    /// <summary>Option value kind: geometry index of the spot axis's upper end, 2 K.</summary>
    public const int OptionValueXMaxIndex = 1;

    /// <summary>Option value kind: geometry index of the value axis's lower end, 0.</summary>
    public const int OptionValueYMinIndex = 2;

    /// <summary>Option value kind: geometry index of the value axis's upper end (held during a drag).</summary>
    public const int OptionValueYMaxIndex = 3;

    /// <summary>Option value kind: geometry index of the spot S0, the marker's x.</summary>
    public const int OptionValueSpotIndex = 4;

    /// <summary>Option value kind: geometry index of the value at S0, the marker's y and label.</summary>
    public const int OptionValueValueIndex = 5;

    /// <summary>Option value kind: geometry index of the strike K, the strike line's x.</summary>
    public const int OptionValueStrikeIndex = 6;

    /// <summary>Option value kind: geometry index of K e^(-rT), the parity reference drawn as an x-axis tick.</summary>
    public const int OptionValueDiscountedStrikeIndex = 7;

    /// <summary>Option value kind: the curve's and the payoff's points, evenly spaced over [XMin, XMax].</summary>
    public const int OptionValueCurvePointCount = 241;

    /// <summary>Monte Carlo pricing kind: layout index of the trace's point count P (0 at Prefix 0 or under NoData).</summary>
    public const int MonteCarloPricingTracePointCountIndex = 2;

    /// <summary>Monte Carlo pricing kind: layout index of the band's point count B (<see cref="MonteCarloPricingBandPointCount"/>).</summary>
    public const int MonteCarloPricingBandPointCountIndex = 3;

    /// <summary>Monte Carlo pricing kind: layout index of the measure, <see cref="MonteCarloPricingMeasureQ"/> or <see cref="MonteCarloPricingMeasureP"/>.</summary>
    public const int MonteCarloPricingMeasureIndex = 4;

    /// <summary>Monte Carlo pricing kind: layout index of N, the paths.</summary>
    public const int MonteCarloPricingPathsIndex = 5;

    /// <summary>Monte Carlo pricing kind: layout index of the option type, 0 call or 1 put (the side of the strike the in-the-money tint takes).</summary>
    public const int MonteCarloPricingTypeIndex = 7;

    /// <summary>Monte Carlo pricing kind: layout index of the geometry index of the first trace point (= <see cref="MonteCarloPricingGeometryHeaderLength"/>; 2P: k, estimate).</summary>
    public const int MonteCarloPricingTraceOffsetIndex = 8;

    /// <summary>Monte Carlo pricing kind: layout index of the geometry index of the first band point (= TraceOffset + 2P; 3B: k, lower, upper).</summary>
    public const int MonteCarloPricingBandOffsetIndex = 9;

    /// <summary>Monte Carlo pricing kind: layout index of the geometry index of the first bar (= BandOffset + 3B; 40 x 3: x0, x1, density).</summary>
    public const int MonteCarloPricingBarsOffsetIndex = 12;

    /// <summary>Monte Carlo pricing kind: layout index of the geometry index of the first density (= BarsOffset + 120; <see cref="MonteCarloPricingDensityPointCount"/> values, 0 when undefined).</summary>
    public const int MonteCarloPricingDensityOffsetIndex = 13;

    /// <summary>Monte Carlo pricing kind: layout index of the histogram's height in viewBox units (relative to its width, 800; 0 in compact mode).</summary>
    public const int MonteCarloPricingHistogramPlotHeightIndex = 14;

    /// <summary>Monte Carlo pricing kind: layout index of the paths whose S_T is below the terminal axis.</summary>
    public const int MonteCarloPricingTerminalBelowIndex = 15;

    /// <summary>Monte Carlo pricing kind: layout index of the paths whose S_T is above the terminal axis.</summary>
    public const int MonteCarloPricingTerminalAboveIndex = 16;

    /// <summary>Monte Carlo pricing kind: layout index of the flags, <see cref="MonteCarloPricingFlagNoData"/> to <see cref="MonteCarloPricingFlagHasCaption"/>.</summary>
    public const int MonteCarloPricingFlagsIndex = 17;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no trace, bars or counters.</summary>
    public const int MonteCarloPricingFlagNoData = 1;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingFlagsIndex"/> bit 1: no paths yet: no trace and no bars.</summary>
    public const int MonteCarloPricingFlagPathsZero = 2;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingFlagsIndex"/> bit 2: sigma sqrt(T) = 0: no density curve, the distribution's caption.</summary>
    public const int MonteCarloPricingFlagNoDiffusion = 4;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingFlagsIndex"/> bit 3: the measure is P: the P pills, the Expected line and the P caption.</summary>
    public const int MonteCarloPricingFlagMeasureP = 8;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingFlagsIndex"/> bit 4: the DEC-54 caption is drawn.</summary>
    public const int MonteCarloPricingFlagHasCaption = 16;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingMeasureIndex"/>: the risk-neutral measure Q.</summary>
    public const int MonteCarloPricingMeasureQ = 0;

    /// <summary>Monte Carlo pricing kind, <see cref="MonteCarloPricingMeasureIndex"/>: the real-world measure P.</summary>
    public const int MonteCarloPricingMeasureP = 1;

    /// <summary>Monte Carlo pricing kind: the geometry header's length; the trace starts here.</summary>
    public const int MonteCarloPricingGeometryHeaderLength = 10;

    /// <summary>Monte Carlo pricing kind: geometry index of the paths axis's lower end, 1.</summary>
    public const int MonteCarloPricingXMinIndex = 0;

    /// <summary>Monte Carlo pricing kind: geometry index of the paths axis's upper end, max(N, 10) (held during a drag).</summary>
    public const int MonteCarloPricingXMaxIndex = 1;

    /// <summary>Monte Carlo pricing kind: geometry index of the estimate axis's lower end.</summary>
    public const int MonteCarloPricingYMinIndex = 2;

    /// <summary>Monte Carlo pricing kind: geometry index of the estimate axis's upper end.</summary>
    public const int MonteCarloPricingYMaxIndex = 3;

    /// <summary>Monte Carlo pricing kind: geometry index of the Black-Scholes price (Q), the price line.</summary>
    public const int MonteCarloPricingPriceIndex = 4;

    /// <summary>Monte Carlo pricing kind: geometry index of the measure's target, the band's centre (and the Expected line under P).</summary>
    public const int MonteCarloPricingExpectedIndex = 5;

    /// <summary>Monte Carlo pricing kind: geometry index of the terminal axis's lower end.</summary>
    public const int MonteCarloPricingTerminalXMinIndex = 6;

    /// <summary>Monte Carlo pricing kind: geometry index of the terminal axis's upper end.</summary>
    public const int MonteCarloPricingTerminalXMaxIndex = 7;

    /// <summary>Monte Carlo pricing kind: geometry index of the strike K, the distribution's strike line.</summary>
    public const int MonteCarloPricingStrikeIndex = 8;

    /// <summary>Monte Carlo pricing kind: geometry index of the density axis's upper end.</summary>
    public const int MonteCarloPricingDensityYMaxIndex = 9;

    /// <summary>Monte Carlo pricing kind: the entries per trace point at <see cref="MonteCarloPricingTraceOffsetIndex"/>: k, estimate.</summary>
    public const int MonteCarloPricingTraceStride = 2;

    /// <summary>Monte Carlo pricing kind: the entries per band point at <see cref="MonteCarloPricingBandOffsetIndex"/>: k, lower, upper.</summary>
    public const int MonteCarloPricingBandStride = 3;

    /// <summary>Monte Carlo pricing kind: the band's points.</summary>
    public const int MonteCarloPricingBandPointCount = 241;

    /// <summary>Monte Carlo pricing kind: the histogram's bars.</summary>
    public const int MonteCarloPricingBarCount = 40;

    /// <summary>Monte Carlo pricing kind: the entries per bar at <see cref="MonteCarloPricingBarsOffsetIndex"/>: x0, x1, density.</summary>
    public const int MonteCarloPricingBarStride = 3;

    /// <summary>Monte Carlo pricing kind: the density's points, evenly spaced over the terminal axis (when defined).</summary>
    public const int MonteCarloPricingDensityPointCount = 241;

    /// <summary>Hedge kind: layout index of n, the hedging steps.</summary>
    public const int HedgeStepsIndex = 2;

    /// <summary>Hedge kind: layout index of P, path 1's grid points up to the Prefix (0 under NoData).</summary>
    public const int HedgePointsPerSeriesIndex = 3;

    /// <summary>Hedge kind: layout index of the rebalancing frequency, 0 daily to 3 quarterly (the selected spread marker).</summary>
    public const int HedgeRebalancingIndex = 4;

    /// <summary>Hedge kind: layout index of M, the paths.</summary>
    public const int HedgePathsIndex = 5;

    /// <summary>Hedge kind: layout index of the geometry index of the first grid step (= <see cref="HedgeGeometryHeaderLength"/>; P values, the last the Prefix).</summary>
    public const int HedgeGridOffsetIndex = 7;

    /// <summary>Hedge kind: layout index of the geometry index of path 1's first price S (= GridOffset + P; P values).</summary>
    public const int HedgePriceOffsetIndex = 8;

    /// <summary>Hedge kind: layout index of the geometry index of the first model value C(t, S_t) at sigma_h (= PriceOffset + P; P values).</summary>
    public const int HedgeModelValueOffsetIndex = 9;

    /// <summary>Hedge kind: layout index of the geometry index of the selected frequency's first hedge value Pi_t (= ModelValueOffset + P; P values).</summary>
    public const int HedgePortfolioOffsetIndex = 12;

    /// <summary>Hedge kind: layout index of the geometry index of the selected frequency's first delta, drawn as a step line (= PortfolioOffset + P; P values).</summary>
    public const int HedgeDeltaOffsetIndex = 13;

    /// <summary>Hedge kind: layout index of the geometry index of the first rebalancing date as a step index (= DeltaOffset + P; DateCount values).</summary>
    public const int HedgeDatesOffsetIndex = 14;

    /// <summary>Hedge kind: layout index of the rebalancing dates up to the Prefix.</summary>
    public const int HedgeDateCountIndex = 15;

    /// <summary>Hedge kind: layout index of the geometry index of the first error bar (= DatesOffset + DateCount; 40 x 3: x0, x1, density).</summary>
    public const int HedgeErrorBarsOffsetIndex = 16;

    /// <summary>Hedge kind: layout index of the geometry index of the first spread point (= ErrorBarsOffset + 120; 4 x 2: rebalances, sd, NaN not drawn).</summary>
    public const int HedgeSpreadOffsetIndex = 17;

    /// <summary>Hedge kind: layout index of both small plots' height in viewBox units (relative to their width, 800; 0 in compact mode).</summary>
    public const int HedgeSmallPlotHeightIndex = 18;

    /// <summary>Hedge kind: layout index of the paths whose hedge error is below the error axis.</summary>
    public const int HedgeErrorBelowIndex = 19;

    /// <summary>Hedge kind: layout index of the paths whose hedge error is above the error axis.</summary>
    public const int HedgeErrorAboveIndex = 20;

    /// <summary>Hedge kind: layout index of the option type, 0 call or 1 put.</summary>
    public const int HedgeTypeIndex = 21;

    /// <summary>Hedge kind: layout index of the flags, <see cref="HedgeFlagNoData"/> to <see cref="HedgeFlagOwnVolatility"/>.</summary>
    public const int HedgeFlagsIndex = 23;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no series, bars or spread markers.</summary>
    public const int HedgeFlagNoData = 1;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 1: step 0, no time has passed.</summary>
    public const int HedgeFlagStepZero = 2;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 2: sigma sqrt(T) = 0 or sigma_h sqrt(dt) = 0: no charts, the disabled text in their place.</summary>
    public const int HedgeFlagDisabled = 4;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 3: the DEC-54 caption is drawn.</summary>
    public const int HedgeFlagHasCaption = 8;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 4: the transaction cost kappa is above 0.</summary>
    public const int HedgeFlagCosts = 16;

    /// <summary>Hedge kind, <see cref="HedgeFlagsIndex"/> bit 5: the hedge volatility sigma_h differs from sigma.</summary>
    public const int HedgeFlagOwnVolatility = 32;

    /// <summary>Hedge kind: the geometry header's length; the grid starts here.</summary>
    public const int HedgeGeometryHeaderLength = 14;

    /// <summary>Hedge kind: geometry index of the maturity T, the time axis's upper end.</summary>
    public const int HedgeMaturityIndex = 0;

    /// <summary>Hedge kind: geometry index of the price row's y axis's lower end.</summary>
    public const int HedgePriceYMinIndex = 1;

    /// <summary>Hedge kind: geometry index of the price row's y axis's upper end.</summary>
    public const int HedgePriceYMaxIndex = 2;

    /// <summary>Hedge kind: geometry index of the value row's y axis's lower end.</summary>
    public const int HedgeValueYMinIndex = 3;

    /// <summary>Hedge kind: geometry index of the value row's y axis's upper end.</summary>
    public const int HedgeValueYMaxIndex = 4;

    /// <summary>Hedge kind: geometry index of the delta row's y axis's lower end (0 call, -1 put).</summary>
    public const int HedgeDeltaYMinIndex = 5;

    /// <summary>Hedge kind: geometry index of the delta row's y axis's upper end (1 call, 0 put).</summary>
    public const int HedgeDeltaYMaxIndex = 6;

    /// <summary>Hedge kind: geometry index of the strike K, the price row's strike line.</summary>
    public const int HedgeStrikeIndex = 7;

    /// <summary>Hedge kind: geometry index of the error axis's lower end (Theory.ErrorRange).</summary>
    public const int HedgeErrorXMinIndex = 8;

    /// <summary>Hedge kind: geometry index of the error axis's upper end (Theory.ErrorRange).</summary>
    public const int HedgeErrorXMaxIndex = 9;

    /// <summary>Hedge kind: geometry index of the error histogram's density axis's upper end.</summary>
    public const int HedgeErrorYMaxIndex = 10;

    /// <summary>Hedge kind: geometry index of the reference constant c = ReferenceStandardDeviation(f) sqrt(RebalancesOf(f)); the module draws c / sqrt(n).</summary>
    public const int HedgeReferenceConstantIndex = 11;

    /// <summary>Hedge kind: geometry index of the spread chart's log y axis's lower end.</summary>
    public const int HedgeSpreadYMinIndex = 12;

    /// <summary>Hedge kind: geometry index of the spread chart's log y axis's upper end.</summary>
    public const int HedgeSpreadYMaxIndex = 13;

    /// <summary>Hedge kind: the error histogram's bars.</summary>
    public const int HedgeBarCount = 40;

    /// <summary>Hedge kind: the entries per bar at <see cref="HedgeErrorBarsOffsetIndex"/>: x0, x1, density.</summary>
    public const int HedgeBarStride = 3;

    /// <summary>Hedge kind: the spread points, one per rebalancing frequency.</summary>
    public const int HedgeSpreadPointCount = 4;

    /// <summary>Hedge kind: the entries per spread point at <see cref="HedgeSpreadOffsetIndex"/>: rebalances, sd.</summary>
    public const int HedgeSpreadStride = 2;

    /// <summary>Local volatility kind: layout index of <c>Q</c>, the quote strikes (51).</summary>
    public const int LocalVolatilityQuoteStrikeCountIndex = 2;

    /// <summary>Local volatility kind: layout index of <c>M</c>, the quote maturities (50).</summary>
    public const int LocalVolatilityQuoteMaturityCountIndex = 3;

    /// <summary>Local volatility kind: layout index of the shown surface, a <c>Lab11Surface</c> (0 local, 1 price, 2 implied, 3 recovered, 4 error).</summary>
    public const int LocalVolatilitySurfaceIndex = 4;

    /// <summary>Local volatility kind: layout index of <c>m</c>, the slice's quote maturity index.</summary>
    public const int LocalVolatilitySliceRowIndex = 5;

    /// <summary>Local volatility kind: layout index of the selected surface's hatched cells (recovered and error: the recovered mask; implied: its own undefined cells).</summary>
    public const int LocalVolatilityInvalidCountIndex = 7;

    /// <summary>Local volatility kind: layout index of the substituted cells.</summary>
    public const int LocalVolatilitySubstitutedCountIndex = 8;

    /// <summary>Local volatility kind: layout index of the geometry index of the first cell (= <see cref="LocalVolatilityGeometryHeaderLength"/>; M x Q values, maturity-major, NaN for a hatched cell).</summary>
    public const int LocalVolatilityCellsOffsetIndex = 9;

    /// <summary>Local volatility kind: layout index of the geometry index of the first cell status (= CellsOffset + M Q; M x Q codes, <c>Lab11CellStatus</c> or <see cref="LocalVolatilityStatusUndefined"/>).</summary>
    public const int LocalVolatilityStatusOffsetIndex = 12;

    /// <summary>Local volatility kind: layout index of the geometry index of the first slice point (= StatusOffset + M Q; Q x 3: true local, implied, recovered, NaN a gap).</summary>
    public const int LocalVolatilitySliceOffsetIndex = 13;

    /// <summary>Local volatility kind: layout index of the geometry index of the slice's first curve value (= SliceOffset + 3Q; <see cref="LocalVolatilitySliceCurvePointCount"/> true local volatilities over the strike axis).</summary>
    public const int LocalVolatilitySliceCurveOffsetIndex = 14;

    /// <summary>Local volatility kind: layout index of the colour scale's tick count.</summary>
    public const int LocalVolatilityScaleTickCountIndex = 15;

    /// <summary>Local volatility kind: layout index of the geometry index of the colour scale's first tick (ascending).</summary>
    public const int LocalVolatilityScaleTickOffsetIndex = 16;

    /// <summary>Local volatility kind: layout index of the slice plot's height in viewBox units (relative to its width, 800; 0 in compact mode).</summary>
    public const int LocalVolatilitySlicePlotHeightIndex = 17;

    /// <summary>Local volatility kind: layout index of the flags, <see cref="LocalVolatilityFlagNoData"/> to <see cref="LocalVolatilityFlagAboveScale"/>.</summary>
    public const int LocalVolatilityFlagsIndex = 23;

    /// <summary>Local volatility kind, <see cref="LocalVolatilityFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no cells, dots or implied line.</summary>
    public const int LocalVolatilityFlagNoData = 1;

    /// <summary>Local volatility kind, <see cref="LocalVolatilityFlagsIndex"/> bit 1: the price or implied surface is shown, so its heading carries the Q badge (FIN-03).</summary>
    public const int LocalVolatilityFlagMeasureQ = 2;

    /// <summary>Local volatility kind, <see cref="LocalVolatilityFlagsIndex"/> bit 2: the caption row counts the hatched cells.</summary>
    public const int LocalVolatilityFlagHasCaption = 4;

    /// <summary>Local volatility kind, <see cref="LocalVolatilityFlagsIndex"/> bit 3: a drawn cell lies below the scale, so its low end tick reads "at most".</summary>
    public const int LocalVolatilityFlagBelowScale = 8;

    /// <summary>Local volatility kind, <see cref="LocalVolatilityFlagsIndex"/> bit 4: a drawn cell lies above the scale, so its top end tick reads "at least".</summary>
    public const int LocalVolatilityFlagAboveScale = 16;

    /// <summary>Local volatility kind: the status code of an undefined implied cell, past every <c>Lab11CellStatus</c>.</summary>
    public const int LocalVolatilityStatusUndefined = 255;

    /// <summary>Local volatility kind: the geometry header's length; the cells start here.</summary>
    public const int LocalVolatilityGeometryHeaderLength = 10;

    /// <summary>Local volatility kind: geometry index of the strike axis's lower end (25).</summary>
    public const int LocalVolatilityStrikeMinIndex = 0;

    /// <summary>Local volatility kind: geometry index of the strike axis's upper end (250).</summary>
    public const int LocalVolatilityStrikeMaxIndex = 1;

    /// <summary>Local volatility kind: geometry index of the maturity axis's lower end (0).</summary>
    public const int LocalVolatilityMaturityMinIndex = 2;

    /// <summary>Local volatility kind: geometry index of the maturity axis's upper end (2).</summary>
    public const int LocalVolatilityMaturityMaxIndex = 3;

    /// <summary>Local volatility kind: geometry index of the colour scale's lower end.</summary>
    public const int LocalVolatilityScaleMinIndex = 4;

    /// <summary>Local volatility kind: geometry index of the colour scale's upper end.</summary>
    public const int LocalVolatilityScaleMaxIndex = 5;

    /// <summary>Local volatility kind: geometry index of T*, the slice maturity (snapped), where the marker is drawn.</summary>
    public const int LocalVolatilitySliceMaturityIndex = 6;

    /// <summary>Local volatility kind: geometry index of the slice chart's y axis's lower end.</summary>
    public const int LocalVolatilitySliceYMinIndex = 7;

    /// <summary>Local volatility kind: geometry index of the slice chart's y axis's upper end.</summary>
    public const int LocalVolatilitySliceYMaxIndex = 8;

    /// <summary>Local volatility kind: the entries per slice point at <see cref="LocalVolatilitySliceOffsetIndex"/>: true local, implied, recovered.</summary>
    public const int LocalVolatilitySliceStride = 3;

    /// <summary>Local volatility kind: the slice curve's points over the strike axis.</summary>
    public const int LocalVolatilitySliceCurvePointCount = 241;

    /// <summary>Fourier kind: layout index of <c>D</c>, the grid nodes drawn (every node in the window when at most 241, else the stride subset).</summary>
    public const int FourierDrawnNodeCountIndex = 2;

    /// <summary>Fourier kind: layout index of the Monte Carlo marks (7; 0 under <see cref="FourierFlagNoData"/>).</summary>
    public const int FourierMcCountIndex = 3;

    /// <summary>Fourier kind: layout index of <c>A</c>, the analytic curve's strikes (241).</summary>
    public const int FourierCurvePointCountIndex = 4;

    /// <summary>Fourier kind: layout index of <c>n</c>, the grid exponent (N = 2^n), the grid's identity for a morph.</summary>
    public const int FourierGridExponentIndex = 5;

    /// <summary>Fourier kind: layout index of <c>Q</c>, the quadrature nodes v_j = j eta inside the integrand axis (0 when above 400).</summary>
    public const int FourierQuadratureNodeCountIndex = 7;

    /// <summary>Fourier kind: layout index of the grid nodes in the strike window [0.5 S0, 2 S0], for the caption.</summary>
    public const int FourierWindowNodeCountIndex = 8;

    /// <summary>Fourier kind: layout index of the geometry index of the first node (= <see cref="FourierGeometryHeaderLength"/>; D x 3: strike, FFT price, absolute error, NaN a gap).</summary>
    public const int FourierNodesOffsetIndex = 9;

    /// <summary>Fourier kind: layout index of the geometry index of the first curve point (= NodesOffset + 3D; A x 3: strike, analytic price, interpolated error, NaN a gap).</summary>
    public const int FourierCurveOffsetIndex = 12;

    /// <summary>Fourier kind: layout index of the geometry index of the first Monte Carlo mark (= CurveOffset + 3A; McCount x 4: strike, price, 1.96 SE half width, SE, NaN undefined).</summary>
    public const int FourierMcOffsetIndex = 13;

    /// <summary>Fourier kind: layout index of the geometry index of the first integrand value (= McOffset + 4 McCount; <see cref="FourierIntegrandPointCount"/> values over [0, IntegrandXMax]).</summary>
    public const int FourierIntegrandOffsetIndex = 14;

    /// <summary>Fourier kind: layout index of the geometry index of the first quadrature value (= IntegrandOffset + <see cref="FourierIntegrandPointCount"/>; Q values at v_j = j eta).</summary>
    public const int FourierQuadratureOffsetIndex = 15;

    /// <summary>Fourier kind: layout index of both small plots' height in viewBox units (400, relative to their width, 800; 0 in compact mode).</summary>
    public const int FourierSmallPlotHeightIndex = 16;

    /// <summary>Fourier kind: layout index of the nodes in the window off the price chart (priced above PriceMax or below -1e-3 PriceMax).</summary>
    public const int FourierNodesOffChartIndex = 17;

    /// <summary>Fourier kind: layout index of the drawn nodes' errors at or below the error floor, drawn on it.</summary>
    public const int FourierErrorsBelowFloorIndex = 18;

    /// <summary>Fourier kind: layout index of the flags, <see cref="FourierFlagNoData"/> to <see cref="FourierFlagHasCaption"/>.</summary>
    public const int FourierFlagsIndex = 23;

    /// <summary>Fourier kind, <see cref="FourierFlagsIndex"/> bit 0: no Monte Carlo yet (the DEC-54 model): no Monte Carlo marks on either chart.</summary>
    public const int FourierFlagNoData = 1;

    /// <summary>Fourier kind, <see cref="FourierFlagsIndex"/> bit 1: the Monte Carlo marks are provisional (a model drag above the preview cap), drawn at reduced alpha.</summary>
    public const int FourierFlagProvisional = 2;

    /// <summary>Fourier kind, <see cref="FourierFlagsIndex"/> bit 2: the truncation point N eta lies beyond the integrand axis, so it is an end label, not a line.</summary>
    public const int FourierFlagTruncationBeyondAxis = 4;

    /// <summary>Fourier kind, <see cref="FourierFlagsIndex"/> bit 3: more than 241 nodes lie in the window, so the stride subset is drawn and the caption says so.</summary>
    public const int FourierFlagNodesThinned = 8;

    /// <summary>Fourier kind, <see cref="FourierFlagsIndex"/> bit 4: the caption row carries the DEC-54 caption.</summary>
    public const int FourierFlagHasCaption = 16;

    /// <summary>Fourier kind: the geometry header's length; the nodes start here.</summary>
    public const int FourierGeometryHeaderLength = 13;

    /// <summary>Fourier kind: geometry index of the strike axis's lower end.</summary>
    public const int FourierStrikeMinIndex = 0;

    /// <summary>Fourier kind: geometry index of the strike axis's upper end.</summary>
    public const int FourierStrikeMaxIndex = 1;

    /// <summary>Fourier kind: geometry index of the price axis's upper end (its lower end is 0).</summary>
    public const int FourierPriceMaxIndex = 2;

    /// <summary>Fourier kind: geometry index of the error axis's lower end, a value (the error floor).</summary>
    public const int FourierErrorYMinIndex = 3;

    /// <summary>Fourier kind: geometry index of the error axis's upper end, a value (the decade above the largest drawn error).</summary>
    public const int FourierErrorYMaxIndex = 4;

    /// <summary>Fourier kind: geometry index of the integrand axis's upper end (its lower end is 0).</summary>
    public const int FourierIntegrandXMaxIndex = 5;

    /// <summary>Fourier kind: geometry index of the integrand chart's y axis's lower end.</summary>
    public const int FourierIntegrandYMinIndex = 6;

    /// <summary>Fourier kind: geometry index of the integrand chart's y axis's upper end.</summary>
    public const int FourierIntegrandYMaxIndex = 7;

    /// <summary>Fourier kind: geometry index of the truncation point N eta.</summary>
    public const int FourierTruncationPointIndex = 8;

    /// <summary>Fourier kind: geometry index of K*, the integrand's strike, where the price chart's marker is drawn.</summary>
    public const int FourierIntegrandStrikeIndex = 9;

    /// <summary>Fourier kind: geometry index of S0, which places the accuracy window [0.7 S0, 1.4 S0].</summary>
    public const int FourierSpotIndex = 10;

    /// <summary>Fourier kind: geometry index of the error floor (1e-12): an error at or below it is drawn on it.</summary>
    public const int FourierErrorFloorIndex = 11;

    /// <summary>Fourier kind: geometry index of the frequency step eta: quadrature node j sits at v = j eta.</summary>
    public const int FourierFrequencyStepIndex = 12;

    /// <summary>Fourier kind: the entries per node at <see cref="FourierNodesOffsetIndex"/>: strike, FFT price, absolute error.</summary>
    public const int FourierNodeStride = 3;

    /// <summary>Fourier kind: the entries per curve point at <see cref="FourierCurveOffsetIndex"/>: strike, analytic price, interpolated error.</summary>
    public const int FourierCurveStride = 3;

    /// <summary>Fourier kind: the entries per Monte Carlo mark at <see cref="FourierMcOffsetIndex"/>: strike, price, 1.96 SE half width, SE.</summary>
    public const int FourierMcStride = 4;

    /// <summary>Fourier kind: <c>I</c>, the integrand's values over [0, IntegrandXMax], evenly spaced.</summary>
    public const int FourierIntegrandPointCount = 481;

    /// <summary>Joint kind: layout index of <c>P</c>, the points drawn (= Prefix; 0 under <see cref="JointFlagNoData"/>).</summary>
    public const int JointPointCountIndex = 2;

    /// <summary>Joint kind: layout index of <c>n</c>, the run's points.</summary>
    public const int JointSampleSizeIndex = 3;

    /// <summary>Joint kind: layout index of the points beyond the held axes, counted in the caption row.</summary>
    public const int JointPointsOutsideIndex = 4;

    /// <summary>Joint kind: layout index of the flags, <see cref="JointFlagNoData"/> to <see cref="JointFlagSliceEmpty"/>.</summary>
    public const int JointFlagsIndex = 5;

    /// <summary>Joint kind: layout index of the geometry index of the first point (= <see cref="JointGeometryHeaderLength"/>; 3P: x, y, in-slice 0/1).</summary>
    public const int JointPointsOffsetIndex = 7;

    /// <summary>Joint kind: layout index of the geometry index of the X marginal (= PointsOffset + 3P; MarginalBinCount densities, NaN undefined).</summary>
    public const int JointMarginalXOffsetIndex = 8;

    /// <summary>Joint kind: layout index of the geometry index of the Y marginal (= MarginalXOffset + MarginalBinCount; NaN undefined).</summary>
    public const int JointMarginalYOffsetIndex = 9;

    /// <summary>Joint kind: layout index of the geometry index of the slice histogram (= MarginalYOffset + MarginalBinCount; SliceBinCount densities, then <see cref="JointSliceTheoryPointCount"/> theory densities under <see cref="JointFlagSliceTheory"/>).</summary>
    public const int JointSliceOffsetIndex = 12;

    /// <summary>Joint kind: layout index of the slice plot's height in viewBox units (relative to its width, 800; 0 in compact mode).</summary>
    public const int JointSmallPlotHeightIndex = 13;

    /// <summary>Joint kind: layout index of the bins of each marginal (36).</summary>
    public const int JointMarginalBinCountIndex = 14;

    /// <summary>Joint kind: layout index of the slice histogram's bins (24).</summary>
    public const int JointSliceBinCountIndex = 15;

    /// <summary>Joint kind: layout index of the points in the slice.</summary>
    public const int JointSliceCountIndex = 16;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 0: no computed data (the DEC-54 model): no points and no bars.</summary>
    public const int JointFlagNoData = 1;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 1: the independent pair is shown, and the caption row says so.</summary>
    public const int JointFlagIndependent = 2;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 2: the 1 sigma and 2 sigma theory ellipses are drawn (the normal family with the ellipses on).</summary>
    public const int JointFlagEllipses = 4;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 3: the slice has a theory density (the theory block follows the slice bars); otherwise the slice plot shows the note.</summary>
    public const int JointFlagSliceTheory = 8;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 4: the caption row carries the DEC-54 caption.</summary>
    public const int JointFlagHasCaption = 16;

    /// <summary>Joint kind, <see cref="JointFlagsIndex"/> bit 5: no point lies in the slice, so the slice plot shows its message.</summary>
    public const int JointFlagSliceEmpty = 32;

    /// <summary>Joint kind: the geometry header's length; the points start here.</summary>
    public const int JointGeometryHeaderLength = 16;

    /// <summary>Joint kind: geometry index of the held x axis's lower end.</summary>
    public const int JointXMinIndex = 0;

    /// <summary>Joint kind: geometry index of the held x axis's upper end.</summary>
    public const int JointXMaxIndex = 1;

    /// <summary>Joint kind: geometry index of the held y axis's lower end (also the slice plot's x axis).</summary>
    public const int JointYMinIndex = 2;

    /// <summary>Joint kind: geometry index of the held y axis's upper end (also the slice plot's x axis).</summary>
    public const int JointYMaxIndex = 3;

    /// <summary>Joint kind: geometry index of the slice band's left edge in x, sigma_x (x0 - 0.25).</summary>
    public const int JointBandLeftIndex = 4;

    /// <summary>Joint kind: geometry index of the slice band's right edge in x, sigma_x (x0 + 0.25).</summary>
    public const int JointBandRightIndex = 5;

    /// <summary>Joint kind: geometry index of the theory Cholesky factor's L11 (sigma_x).</summary>
    public const int JointL11Index = 6;

    /// <summary>Joint kind: geometry index of the theory Cholesky factor's L21 (rho sigma_y; 0 in the independent view).</summary>
    public const int JointL21Index = 7;

    /// <summary>Joint kind: geometry index of the theory Cholesky factor's L22 (sigma_y sqrt(1 - rho^2); sigma_y in the independent view).</summary>
    public const int JointL22Index = 8;

    /// <summary>Joint kind: geometry index of the slice plot's y maximum, 1.1 x the largest bar or theory value (DEC-73).</summary>
    public const int JointSliceYMaxIndex = 9;

    /// <summary>Joint kind: geometry index of the slice histogram's current bin range's lower end (-AxisRange sigma_y).</summary>
    public const int JointSliceBinMinIndex = 10;

    /// <summary>Joint kind: geometry index of the slice histogram's current bin range's upper end (AxisRange sigma_y).</summary>
    public const int JointSliceBinMaxIndex = 11;

    /// <summary>Joint kind: geometry index of the X marginal's largest density, its strip's full height.</summary>
    public const int JointMarginalXDensityMaxIndex = 12;

    /// <summary>Joint kind: geometry index of the X marginal's current half-range, AxisRange sigma_x.</summary>
    public const int JointMarginalXHalfRangeIndex = 13;

    /// <summary>Joint kind: geometry index of the Y marginal's current half-range, AxisRange sigma_y.</summary>
    public const int JointMarginalYHalfRangeIndex = 14;

    /// <summary>Joint kind: geometry index of the Y marginal's largest density, its strip's full width.</summary>
    public const int JointMarginalYDensityMaxIndex = 15;

    /// <summary>Joint kind: the entries per point at <see cref="JointPointsOffsetIndex"/>: x, y, in-slice flag.</summary>
    public const int JointPointStride = 3;

    /// <summary>Joint kind: the theory densities after the slice bars under <see cref="JointFlagSliceTheory"/>, evenly spaced over [SliceBinMin, SliceBinMax].</summary>
    public const int JointSliceTheoryPointCount = 41;

    /// <summary>Regression kind: layout index of <c>P</c>, the points drawn (= Prefix; 0 only under <see cref="RegressionFlagNoData"/>).</summary>
    public const int RegressionPointCountIndex = 2;

    /// <summary>Regression kind: layout index of <c>n</c>, the run's points.</summary>
    public const int RegressionSampleSizeIndex = 3;

    /// <summary>Regression kind: layout index of the points beyond the held scatter axes, counted in the caption row.</summary>
    public const int RegressionPointsOutsideIndex = 4;

    /// <summary>Regression kind: layout index of the flags, <see cref="RegressionFlagNoData"/> to <see cref="RegressionFlagMapNoData"/>.</summary>
    public const int RegressionFlagsIndex = 5;

    /// <summary>Regression kind: layout index of the geometry index of the first point (= <see cref="RegressionGeometryHeaderLength"/>; 2P: x, y).</summary>
    public const int RegressionPointsOffsetIndex = 7;

    /// <summary>Regression kind: layout index of the geometry index of the SSE map (= PointsOffset + 2P; G x G values, slope-major).</summary>
    public const int RegressionMapOffsetIndex = 8;

    /// <summary>Regression kind: layout index of <c>m</c>, the fit's observation count.</summary>
    public const int RegressionFitCountIndex = 9;

    /// <summary>Regression kind: layout index of both small plots' height in viewBox units (400; 0 in compact mode).</summary>
    public const int RegressionSmallPlotHeightIndex = 12;

    /// <summary>Regression kind: layout index of the geometry index of the residuals (= MapOffset + G^2; P + 1 values, the extra point's last, NaN when undefined).</summary>
    public const int RegressionResidualsOffsetIndex = 13;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 0: no result (the DEC-54 model): no points, map cells or residuals.</summary>
    public const int RegressionFlagNoData = 1;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 1: the least-squares line is drawn.</summary>
    public const int RegressionFlagOlsLine = 2;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 2: the extra point is on.</summary>
    public const int RegressionFlagExtra = 4;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 3: the least-squares line without the extra point is drawn (extra on and both fits defined; LAB14-4).</summary>
    public const int RegressionFlagWithoutExtraLine = 8;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 4: the trial line's errors are drawn as squares.</summary>
    public const int RegressionFlagSquares = 16;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 5: the regression of x on y is drawn.</summary>
    public const int RegressionFlagReverse = 32;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 6: the caption row carries the DEC-54 caption.</summary>
    public const int RegressionFlagHasCaption = 64;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 7: the noise grows with |x| (h &gt; 0; LAB14-5); no canvas text.</summary>
    public const int RegressionFlagHeteroskedastic = 128;

    /// <summary>Regression kind, <see cref="RegressionFlagsIndex"/> bit 8: the fit has fewer than 2 points (m &lt; 2): the map and the residuals are empty with the needs-two caption, and the least-squares marks are off.</summary>
    public const int RegressionFlagMapNoData = 256;

    /// <summary>Regression kind: the geometry header's length; the points start here.</summary>
    public const int RegressionGeometryHeaderLength = 22;

    /// <summary>Regression kind: geometry index of the held scatter x axis's lower end.</summary>
    public const int RegressionXMinIndex = 0;

    /// <summary>Regression kind: geometry index of the held scatter x axis's upper end.</summary>
    public const int RegressionXMaxIndex = 1;

    /// <summary>Regression kind: geometry index of the held scatter y axis's lower end.</summary>
    public const int RegressionYMinIndex = 2;

    /// <summary>Regression kind: geometry index of the held scatter y axis's upper end.</summary>
    public const int RegressionYMaxIndex = 3;

    /// <summary>Regression kind: geometry index of the true intercept.</summary>
    public const int RegressionTrueInterceptIndex = 4;

    /// <summary>Regression kind: geometry index of the true slope.</summary>
    public const int RegressionTrueSlopeIndex = 5;

    /// <summary>Regression kind: geometry index of the least-squares intercept, the contours' centre (NaN when undefined).</summary>
    public const int RegressionOlsInterceptIndex = 6;

    /// <summary>Regression kind: geometry index of the least-squares slope, the contours' centre (NaN when undefined).</summary>
    public const int RegressionOlsSlopeIndex = 7;

    /// <summary>Regression kind: geometry index of the trial line's intercept c0.</summary>
    public const int RegressionTrialInterceptIndex = 8;

    /// <summary>Regression kind: geometry index of the trial line's slope c1.</summary>
    public const int RegressionTrialSlopeIndex = 9;

    /// <summary>Regression kind: geometry index of the intercept of the fit without the extra point (NaN when off).</summary>
    public const int RegressionWithoutExtraInterceptIndex = 10;

    /// <summary>Regression kind: geometry index of the slope of the fit without the extra point (NaN when off).</summary>
    public const int RegressionWithoutExtraSlopeIndex = 11;

    /// <summary>Regression kind: geometry index of the extra point's x, x_o.</summary>
    public const int RegressionExtraXIndex = 12;

    /// <summary>Regression kind: geometry index of the extra point's y, y_o.</summary>
    public const int RegressionExtraYIndex = 13;

    /// <summary>Regression kind: geometry index of the reverse line's intercept in y-on-x form (NaN when off or undefined).</summary>
    public const int RegressionReverseInterceptIndex = 14;

    /// <summary>Regression kind: geometry index of the reverse line's slope in y-on-x form (NaN when off or undefined).</summary>
    public const int RegressionReverseSlopeIndex = 15;

    /// <summary>Regression kind: geometry index of the residual plot's y half-range.</summary>
    public const int RegressionResidualMaxIndex = 16;

    /// <summary>Regression kind: geometry index of the SSE map's lowest cell value.</summary>
    public const int RegressionMapSseMinIndex = 17;

    /// <summary>Regression kind: geometry index of the SSE map's highest cell value.</summary>
    public const int RegressionMapSseMaxIndex = 18;

    /// <summary>Regression kind: geometry index of the fit's mean of x.</summary>
    public const int RegressionXMeanIndex = 19;

    /// <summary>Regression kind: geometry index of the fit's Sxx.</summary>
    public const int RegressionSxxIndex = 20;

    /// <summary>Regression kind: geometry index of L, the contours' base level (NaN without contours).</summary>
    public const int RegressionLevelBaseIndex = 21;

    /// <summary>Regression kind: the entries per point at <see cref="RegressionPointsOffsetIndex"/>: x, y.</summary>
    public const int RegressionPointStride = 2;

    /// <summary>Smile kind: layout index of the smile's strikes (57).</summary>
    public const int SmileStrikeCountIndex = 2;

    /// <summary>Smile kind: layout index of the smile's maturities (3: T/4, T/2, T).</summary>
    public const int SmileMaturityCountIndex = 3;

    /// <summary>Smile kind: layout index of the term structure's points (40).</summary>
    public const int SmileTermPointCountIndex = 4;

    /// <summary>Smile kind: layout index of the surface's strikes (29).</summary>
    public const int SmileSurfaceStrikeCountIndex = 5;

    /// <summary>Smile kind: layout index of the surface's maturities (20).</summary>
    public const int SmileSurfaceMaturityCountIndex = 7;

    /// <summary>Smile kind: layout index of the drawn surface's cells without an implied volatility (<c>Lab15Surface.UndefinedCount</c>).</summary>
    public const int SmileUndefinedCountIndex = 8;

    /// <summary>Smile kind: layout index of the geometry index of the smiles (= <see cref="SmileGeometryHeaderLength"/>; maturity-major, T/4, T/2, T, NaN a gap).</summary>
    public const int SmileOffsetIndex = 9;

    /// <summary>Smile kind: layout index of the geometry index of the term structure (= SmileOffset + strikes x maturities; points x <see cref="SmileTermStride"/>: maturity, volatility).</summary>
    public const int SmileTermOffsetIndex = 12;

    /// <summary>Smile kind: layout index of the geometry index of the surface (= TermOffset + 2 x points; maturity-major, NaN masked).</summary>
    public const int SmileSurfaceOffsetIndex = 13;

    /// <summary>Smile kind: layout index of the geometry index of the markers (= SurfaceOffset + maturities x strikes; <see cref="SmileMarkerCount"/> values).</summary>
    public const int SmileMarkersOffsetIndex = 14;

    /// <summary>Smile kind: layout index of both small plots' height in viewBox units (400, relative to their width, 800; 0 in compact mode).</summary>
    public const int SmileSmallPlotHeightIndex = 16;

    /// <summary>Smile kind: layout index of the flags, <see cref="SmileFlagNoData"/> to <see cref="SmileFlagSmileHeld"/>.</summary>
    public const int SmileFlagsIndex = 23;

    /// <summary>Smile kind, <see cref="SmileFlagsIndex"/> bit 0: no defined volatility; the axes are 10..30 % and nothing is drawn on them.</summary>
    public const int SmileFlagNoData = 1;

    /// <summary>Smile kind, <see cref="SmileFlagsIndex"/> bit 1: the drawn surface has cells without an implied volatility (<see cref="SmileUndefinedCountIndex"/> &gt; 0); the caption counts them.</summary>
    public const int SmileFlagHasUndefined = 2;

    /// <summary>Smile kind, <see cref="SmileFlagsIndex"/> bit 2: compact mode, the three smiles only.</summary>
    public const int SmileFlagCompact = 4;

    /// <summary>Smile kind, <see cref="SmileFlagsIndex"/> bit 3: the surface is held during a model drag; its cells and hatch are dimmed and its plot tagged (DEC-531).</summary>
    public const int SmileFlagSurfaceHeld = 8;

    /// <summary>Smile kind, <see cref="SmileFlagsIndex"/> bit 4: the smile and the term structure are held during a model drag; their lines and markers are dimmed and both plots tagged (DEC-531).</summary>
    public const int SmileFlagSmileHeld = 16;

    /// <summary>Smile kind: the geometry header's length; the smiles start here.</summary>
    public const int SmileGeometryHeaderLength = 9;

    /// <summary>Smile kind: geometry index of the x axes' lower end, K/S0 (0.7).</summary>
    public const int SmileMoneynessMinIndex = 0;

    /// <summary>Smile kind: geometry index of the x axes' upper end, K/S0 (1.4).</summary>
    public const int SmileMoneynessMaxIndex = 1;

    /// <summary>Smile kind: geometry index of the volatility axis's lower end (a fraction).</summary>
    public const int SmileVolatilityMinIndex = 2;

    /// <summary>Smile kind: geometry index of the volatility axis's upper end (a fraction).</summary>
    public const int SmileVolatilityMaxIndex = 3;

    /// <summary>Smile kind: geometry index of T, the term structure's x axis's and the surface's y axis's upper end.</summary>
    public const int SmileMaturityMaxIndex = 4;

    /// <summary>Smile kind: geometry index of sqrt(theta), the term structure's long-run level.</summary>
    public const int SmileRootThetaIndex = 5;

    /// <summary>Smile kind: geometry index of sqrt(v0), the term structure's dot at maturity 0.</summary>
    public const int SmileRootV0Index = 6;

    /// <summary>Smile kind: geometry index of the surface's colour range's lower end (= the volatility axis's).</summary>
    public const int SmileScaleMinIndex = 7;

    /// <summary>Smile kind: geometry index of the surface's colour range's upper end (= the volatility axis's).</summary>
    public const int SmileScaleMaxIndex = 8;

    /// <summary>Smile kind: the entries per term point at <see cref="SmileTermOffsetIndex"/>: maturity, volatility.</summary>
    public const int SmileTermStride = 2;

    /// <summary>Smile kind: the markers at <see cref="SmileMarkersOffsetIndex"/>: the at-the-money volatility at T, then the implied volatility at 0.9 and at 1.1 at T.</summary>
    public const int SmileMarkerCount = 3;

    /// <summary>Heston paths kind: layout index of the drawn paths, D: the first min(50, Prefix) (0 under NoData).</summary>
    public const int HestonPathsDrawnPathCountIndex = 2;

    /// <summary>Heston paths kind: layout index of the grid's points, G (<c>Lab06ChartModel.GridFor(StepCount)</c>: at most 800, both ends).</summary>
    public const int HestonPathsGridCountIndex = 3;

    /// <summary>Heston paths kind: layout index of the terminal histogram's bins (<see cref="HestonPathsBinCount"/>).</summary>
    public const int HestonPathsBinCountIndex = 4;

    /// <summary>Heston paths kind: layout index of the drawn paths whose variance reached 0.</summary>
    public const int HestonPathsZeroPathCountIndex = 5;

    /// <summary>Heston paths kind: layout index of the geometry index of the spot paths (= GridOffset + G; D x G, path-major, NaN a gap).</summary>
    public const int HestonPathsSpotOffsetIndex = 7;

    /// <summary>Heston paths kind: layout index of the geometry index of the variance paths v+ (= SpotOffset + D x G; D x G, path-major, NaN a gap).</summary>
    public const int HestonPathsVarianceOffsetIndex = 8;

    /// <summary>Heston paths kind: layout index of the geometry index of the drawn paths' zero flags (= VarianceOffset + D x G; D values, 1 or 0).</summary>
    public const int HestonPathsZeroFlagsOffsetIndex = 9;

    /// <summary>Heston paths kind: layout index of the geometry index of the bins (= ZeroFlagsOffset + D; <see cref="HestonPathsBinCount"/> shares of the Prefix paths).</summary>
    public const int HestonPathsBinsOffsetIndex = 12;

    /// <summary>Heston paths kind: layout index of the geometry index of the density (= BinsOffset + <see cref="HestonPathsBinCount"/>; <see cref="HestonPathsDensityPointCount"/> points).</summary>
    public const int HestonPathsDensityOffsetIndex = 13;

    /// <summary>Heston paths kind: layout index of the geometry index of the grid (= <see cref="HestonPathsGeometryHeaderLength"/>; G integer steps).</summary>
    public const int HestonPathsGridOffsetIndex = 14;

    /// <summary>Heston paths kind: layout index of the total step count, <c>Lab15.StepCount(T, steps)</c>.</summary>
    public const int HestonPathsStepCountIndex = 15;

    /// <summary>Heston paths kind: layout index of both small plots' height in viewBox units (relative to their width, 800; 0 in compact mode).</summary>
    public const int HestonPathsSmallPlotHeightIndex = 16;

    /// <summary>Heston paths kind: layout index of the paths whose ln S_T lies below the terminal axis (counted, never dropped).</summary>
    public const int HestonPathsBelowCountIndex = 17;

    /// <summary>Heston paths kind: layout index of the paths whose ln S_T lies above the terminal axis (counted, never dropped).</summary>
    public const int HestonPathsAboveCountIndex = 18;

    /// <summary>Heston paths kind: layout index of the flags, <see cref="HestonPathsFlagNoData"/> to <see cref="HestonPathsFlagHasCaption"/>.</summary>
    public const int HestonPathsFlagsIndex = 23;

    /// <summary>Heston paths kind, <see cref="HestonPathsFlagsIndex"/> bit 0: no paths (above the level, or none ready); the axes, the theta line, the density and the strike only.</summary>
    public const int HestonPathsFlagNoData = 1;

    /// <summary>Heston paths kind, <see cref="HestonPathsFlagsIndex"/> bit 1: a preview of the first N paths; the paths and the bars are drawn at a reduced alpha.</summary>
    public const int HestonPathsFlagProvisional = 2;

    /// <summary>Heston paths kind, <see cref="HestonPathsFlagsIndex"/> bit 2: ln K lies below LogMin; the strike is pinned at the terminal plot's left edge, its label with a chevron pointing left.</summary>
    public const int HestonPathsFlagKStarBelow = 4;

    /// <summary>Heston paths kind, <see cref="HestonPathsFlagsIndex"/> bit 3: ln K lies above LogMax; the strike is pinned at the terminal plot's right edge, its label with a chevron pointing right.</summary>
    public const int HestonPathsFlagKStarAbove = 8;

    /// <summary>Heston paths kind, <see cref="HestonPathsFlagsIndex"/> bit 4: the DEC-54 model (nothing computed, above the level); the spot plot shows the above-level caption. Only with <see cref="HestonPathsFlagNoData"/>.</summary>
    public const int HestonPathsFlagHasCaption = 16;

    /// <summary>Heston paths kind: the geometry header's length; the grid starts here.</summary>
    public const int HestonPathsGeometryHeaderLength = 9;

    /// <summary>Heston paths kind: geometry index of the spot chart's y axis's lower end.</summary>
    public const int HestonPathsSpotMinIndex = 0;

    /// <summary>Heston paths kind: geometry index of the spot chart's y axis's upper end.</summary>
    public const int HestonPathsSpotMaxIndex = 1;

    /// <summary>Heston paths kind: geometry index of the variance chart's y axis's upper end (its lower end is 0).</summary>
    public const int HestonPathsVarianceMaxIndex = 2;

    /// <summary>Heston paths kind: geometry index of T, the spot and variance charts' x axis's upper end.</summary>
    public const int HestonPathsMaturityIndex = 3;

    /// <summary>Heston paths kind: geometry index of the terminal chart's x axis's lower end, ln S_T.</summary>
    public const int HestonPathsLogMinIndex = 4;

    /// <summary>Heston paths kind: geometry index of the terminal chart's x axis's upper end, ln S_T.</summary>
    public const int HestonPathsLogMaxIndex = 5;

    /// <summary>Heston paths kind: geometry index of the terminal chart's y axis's upper end, a density.</summary>
    public const int HestonPathsDensityMaxIndex = 6;

    /// <summary>Heston paths kind: geometry index of theta, the variance chart's reference line.</summary>
    public const int HestonPathsThetaIndex = 7;

    /// <summary>Heston paths kind: geometry index of ln K, K = (K/S0) S0, the check strike on the terminal chart.</summary>
    public const int HestonPathsLogStrikeIndex = 8;

    /// <summary>Heston paths kind: the terminal histogram's bins, of equal width over [LogMin, LogMax].</summary>
    public const int HestonPathsBinCount = 40;

    /// <summary>Heston paths kind: the density's points, evenly spaced over [LogMin, LogMax], both ends included.</summary>
    public const int HestonPathsDensityPointCount = 161;
}
