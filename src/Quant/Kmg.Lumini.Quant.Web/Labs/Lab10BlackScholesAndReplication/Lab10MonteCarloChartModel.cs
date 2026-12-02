using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's Monte Carlo charts in data units (spec Q-035, *Stage module: layout v11, kinds 10 and
/// 11*, *The Monte Carlo charts*): from the shown <see cref="Lab10MonteCarloSnapshot"/> and the
/// computation's <see cref="ILab10Computation.RunningEstimateAt"/> (or the parameters alone, the
/// DEC-54 model with NoData) to the convergence chart's trace, band, price and Expected lines and
/// the distribution of S_T's bars, lognormal density and counters; packed into the two arrays of
/// <c>draw</c> (layout v11, <see cref="StageLayout.KindMonteCarloPricing"/>) and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Convergence</b> (LAB07's, DEC-166, DEC-277): x the paths n on a log axis from 1 to
/// <c>max(N, 10)</c>, held during a drag; y fixed by the parameters - the band at n = 10 around
/// Expected joined with the price line, padded by a tenth of that span on each side. The trace is
/// <c>RunningEstimateAt(k)</c> on LAB02's log grid for N (<see cref="Lab02ChartModel.GridFor"/>) up
/// to the prefix, the prefix appended when it is no grid point (an undefined estimate is NaN, a
/// gap); the band <c>Expected -+ 1.96 SE(k)</c> on a log grid of <see cref="BandPointCount"/>
/// points from 1 to the axis end.</para>
/// <para><b>Distribution of S_T</b> (DEC-275): x over the terminal axis (the parameters'
/// <see cref="Lab10MonteCarloTheory.TerminalRange"/>, held during a drag); the run's 40 bars with
/// densities <c>count / (n width)</c>, their counters from the run's own range; the lognormal
/// density at <see cref="DensityPointCount"/> points over the axis, none without a diffusion; y by
/// DEC-73. The 40 bars are always packed, at height 0 when not drawn.</para>
/// <para><b>Compact</b>: the convergence chart only - the histogram's height is 0.</para>
/// <para><b>Owned values.</b> The model copies every estimate and count it reads into buffers of
/// its own, sized once, so a held view never reads the run and a pack allocates nothing.</para>
/// </remarks>
public sealed class Lab10MonteCarloChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the convergence plot's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the full-width histogram's viewBox, at the width 800 (LAB08's distribution's).</summary>
    public const int HistogramViewBoxHeight = 200;

    /// <summary>The convergence chart's x axis ends at <c>max(N, this)</c>.</summary>
    public const int MinPathsAxis = 10;

    /// <summary>The most trace points: LAB02's log grid and the appended prefix.</summary>
    public const int TraceMaxPoints = Lab02ChartModel.GridMaxPoints + 1;

    /// <summary>The band's points on its own log grid (B).</summary>
    public const int BandPointCount = StageLayout.MonteCarloPricingBandPointCount;

    /// <summary>The histogram's bars.</summary>
    public const int BarCount = StageLayout.MonteCarloPricingBarCount;

    /// <summary>The lognormal density's points over the terminal axis (D).</summary>
    public const int DensityPointCount = StageLayout.MonteCarloPricingDensityPointCount;

    /// <summary>The band's half-width in standard errors.</summary>
    public const double BandZ = 1.96;

    /// <summary>The convergence chart's y range is padded by this share of its span on each side.</summary>
    public const double YPadding = 0.1;

    /// <summary>The histogram's y maximum is this factor times the larger of the tallest bar and the density's peak (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    // The caption row's separator (lab-stage/kinds/monte-carlo-pricing.js MonteCarloPricingCaptionSeparator).
    private const string CaptionSeparator = " \u00B7 ";

    private const int TraceOffset = StageLayout.MonteCarloPricingGeometryHeaderLength;

    private const int MaxGeometryLength = TraceOffset
        + (StageLayout.MonteCarloPricingTraceStride * TraceMaxPoints)
        + (StageLayout.MonteCarloPricingBandStride * BandPointCount)
        + (StageLayout.MonteCarloPricingBarStride * BarCount)
        + DensityPointCount;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _geometry = new double[MaxGeometryLength];
    private readonly double[] _trace = new double[StageLayout.MonteCarloPricingTraceStride * TraceMaxPoints];
    private readonly double[] _band = new double[StageLayout.MonteCarloPricingBandStride * BandPointCount];
    private readonly double[] _bars = new double[StageLayout.MonteCarloPricingBarStride * BarCount];
    private readonly double[] _density = new double[DensityPointCount];
    private int[] _grid = [];
    private int _gridPaths;
    private Scalars _s;

    private Lab10MonteCarloChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The measure simulated under, for the pills.</summary>
    public LabMeasure Measure => _s.MeasureP ? LabMeasure.P : LabMeasure.Q;

    /// <summary><c>true</c> under P: the P pills, the Expected line and the P caption (flag bit 3).</summary>
    public bool IsMeasureP => _s.MeasureP;

    /// <summary>The option type: the in-the-money side of the strike.</summary>
    public OptionType Type => _s.Type;

    /// <summary>The run's number of paths, N.</summary>
    public int Paths => _s.Paths;

    /// <summary>The progress shown, k paths.</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the values are taken at: the paths so far.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> when the values are taken at fewer paths than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary><c>true</c> for the DEC-54 model: no trace, bars or counters (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> when no path is shown yet: no trace and no bars (flag bit 1).</summary>
    public bool IsPathsZero => Prefix == 0;

    /// <summary><c>true</c> at sigma sqrt(T) = 0: no density curve, the distribution's caption (flag bit 2).</summary>
    public bool HasNoDiffusion => _s.HasNoDiffusion;

    /// <summary><c>true</c> when the DEC-54 caption is drawn (flag bit 4).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary><c>true</c> for a compact stage: the convergence chart only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The number of trace points P: 0 at no paths or under NoData.</summary>
    public int TraceCount => _s.TraceCount;

    /// <summary><c>true</c> when the trace is drawn.</summary>
    public bool HasTrace => TraceCount > 0;

    /// <summary><c>true</c> when the bars and the counters are drawn: computed paths, not compact.</summary>
    public bool HasBars => !NoData && !IsPathsZero && !IsCompact;

    /// <summary><c>true</c> when the lognormal density is drawn: a diffusion, not compact.</summary>
    public bool HasDensity => !HasNoDiffusion && !IsCompact;

    /// <summary>The convergence chart's x minimum, 1.</summary>
    public double XMin => 1;

    /// <summary>The convergence chart's x maximum, <c>max(N, 10)</c> (held during a drag).</summary>
    public double XMax => _s.XMax;

    /// <summary>The convergence chart's y minimum.</summary>
    public double YMin => _s.YMin;

    /// <summary>The convergence chart's y maximum.</summary>
    public double YMax => _s.YMax;

    /// <summary>The Black-Scholes price, under Q: the price line.</summary>
    public double Price => _s.Price;

    /// <summary>The measure's target, the discounted expected payoff: the band's centre and, under P, the Expected line.</summary>
    public double Expected => _s.Expected;

    /// <summary>The distribution's x minimum (held during a drag).</summary>
    public double TerminalXMin => _s.TerminalXMin;

    /// <summary>The distribution's x maximum (held during a drag).</summary>
    public double TerminalXMax => _s.TerminalXMax;

    /// <summary>The strike K.</summary>
    public double Strike => _s.Strike;

    /// <summary>The distribution's y maximum (DEC-73).</summary>
    public double DensityYMax => _s.DensityYMax;

    /// <summary><c>true</c> when the strike line and the in-the-money tint are drawn: K within the terminal axis (DEC-275), not compact.</summary>
    public bool HasStrikeLine => !IsCompact && Within(Strike, TerminalXMin, TerminalXMax);

    /// <summary>The paths whose S_T is below the run's terminal range.</summary>
    public int Below => _s.Below;

    /// <summary>The paths whose S_T is above the run's terminal range.</summary>
    public int Above => _s.Above;

    /// <summary>The "below" counter, or null when not drawn or 0.</summary>
    public string? BelowLabel(Lab10Text lab10) => HasBars && Below > 0 ? lab10.Below(Below) : null;

    /// <summary>The "above" counter, or null when not drawn or 0.</summary>
    public string? AboveLabel(Lab10Text lab10) => HasBars && Above > 0 ? lab10.Above(Above) : null;

    /// <summary>
    /// The convergence chart's caption row: the P caption under P and the DEC-54 caption, joined
    /// with a middle dot; null for none or compact.
    /// </summary>
    public string? ConvergenceCaption(LabText text, Lab10Text lab10)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsCompact)
        {
            return null;
        }

        var measure = IsMeasureP ? lab10.UnderPCaption : null;
        var level = HasCaption ? text.AboveLevelCaption : null;
        return (measure, level) switch
        {
            (null, null) => null,
            ({ } a, null) => a,
            (null, { } b) => b,
            ({ } a, { } b) => a + CaptionSeparator + b,
        };
    }

    /// <summary>The distribution's caption: the no-diffusion caption at sigma sqrt(T) = 0; null otherwise or compact.</summary>
    public string? DistributionCaption(Lab10Text lab10) => !IsCompact && HasNoDiffusion ? lab10.TerminalNoDiffusionCaption : null;

    /// <summary>The convergence trace, (k, <c>RunningEstimateAt(k)</c>), left to right; NaN is a gap.</summary>
    public IReadOnlyList<ChartPoint> Trace
    {
        get
        {
            var points = new ChartPoint[TraceCount];
            for (var p = 0; p < points.Length; p++)
            {
                points[p] = new ChartPoint(_trace[2 * p], _trace[(2 * p) + 1]);
            }

            return points;
        }
    }

    /// <summary>The 40 bars, left to right, in price units with density heights (0 when not drawn).</summary>
    public IReadOnlyList<ChartBar> Bars
    {
        get
        {
            var bars = new ChartBar[BarCount];
            for (var b = 0; b < BarCount; b++)
            {
                var at = StageLayout.MonteCarloPricingBarStride * b;
                bars[b] = new ChartBar(_bars[at], _bars[at + 1], _bars[at + 2]);
            }

            return bars;
        }
    }

    /// <summary>The lognormal density at the <see cref="DensityPointCount"/> points over the terminal axis; empty without a diffusion.</summary>
    public IReadOnlyList<double> Density => HasNoDiffusion ? [] : _density;

    /// <summary>
    /// The convergence and distribution axes of <paramref name="parameters"/>: x up to
    /// <c>max(N, 10)</c>; y the band at n = 10 around Expected joined with the price, padded by a
    /// tenth of the span on each side (by 1 when the span is 0, as LAB07's fixed half-range); the
    /// terminal axis the theory's <see cref="Lab10MonteCarloTheory.TerminalRange"/>. From the model
    /// values only, never the progress or the seed.
    /// </summary>
    public static (double PathsXMax, double EstimateMin, double EstimateMax, double TerminalMin, double TerminalMax) AxesFor(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab10MonteCarloTheory.For(parameters);
        var half = BandZ * theory.StandardErrorAt(MinPathsAxis);
        var low = Math.Min(theory.Expected - half, theory.Price);
        var high = Math.Max(theory.Expected + half, theory.Price);
        var span = high - low;
        var pad = span > 0 ? YPadding * span : 1;
        var (terminalMin, terminalMax) = theory.TerminalRange;
        return (Math.Max(parameters.Paths, MinPathsAxis), low - pad, high + pad, terminalMin, terminalMax);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the trace from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="Lab10ChartModel.AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> is not tab B's.</exception>
    public static Lab10MonteCarloChartModel From(
        Lab10Snapshot snapshot,
        Lab10Parameters parameters,
        ILab10Computation computation,
        Lab10Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var monteCarlo = MonteCarloOf(snapshot);
        var model = new Lab10MonteCarloChartModel(reusable: false);
        model.Write(monteCarlo, monteCarlo.Theory, parameters, computation, monteCarlo.Progress, monteCarlo.Prefix,
            axes ?? Lab10ChartModel.AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set (rule 3): the axes, the band, the price line (and the Expected line under P)
    /// and the density; no trace, bars or counters, and the caption when <paramref name="caption"/>
    /// (the prerender keeps it; the live stage passes false).
    /// </summary>
    public static Lab10MonteCarloChartModel NotComputed(
        Lab10Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab10Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Paths);
        var model = new Lab10MonteCarloChartModel(reusable: false);
        model.Write(snapshot: null, Lab10MonteCarloTheory.For(parameters), parameters, computation: null, progress, progress,
            axes ?? Lab10ChartModel.AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab10MonteCarloChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), reading the trace from <paramref name="computation"/> into its reused buffers.
    /// Call it only in a frame that takes the shown result, while the run is at those inputs.
    /// Returns this model.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> is not tab B's.</exception>
    public Lab10MonteCarloChartModel Update(
        Lab10Snapshot snapshot,
        Lab10Parameters parameters,
        ILab10Computation computation,
        Lab10Axes axes,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        var monteCarlo = MonteCarloOf(snapshot);
        Write(monteCarlo, monteCarlo.Theory, parameters, computation, monteCarlo.Progress, monteCarlo.Prefix, axes, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab10MonteCarloChartModel Copy()
    {
        var copy = new Lab10MonteCarloChartModel(reusable: false) { _s = _s };
        _trace.AsSpan(0, StageLayout.MonteCarloPricingTraceStride * TraceCount).CopyTo(copy._trace);
        _band.CopyTo(copy._band, 0);
        _bars.CopyTo(copy._bars, 0);
        _density.CopyTo(copy._density, 0);
        return copy;
    }

    /// <summary>Band point <paramref name="j"/>'s k on its log grid from 1 to <see cref="XMax"/>.</summary>
    public double BandK(int j) => BandValue(j, 0);

    /// <summary>Band point <paramref name="j"/>'s lower edge, <c>Expected - 1.96 SE(k)</c>.</summary>
    public double BandLower(int j) => BandValue(j, 1);

    /// <summary>Band point <paramref name="j"/>'s upper edge, <c>Expected + 1.96 SE(k)</c>.</summary>
    public double BandUpper(int j) => BandValue(j, 2);

    /// <summary>The price at maturity of density point <paramref name="c"/>, evenly spaced over the terminal axis.</summary>
    public double DensityX(int c)
    {
        CheckIndex(c, DensityPointCount);
        return c == DensityPointCount - 1
            ? TerminalXMax
            : TerminalXMin + ((TerminalXMax - TerminalXMin) * c / (DensityPointCount - 1));
    }

    /// <summary>The convergence chart's viewBox x of <paramref name="k"/> paths: log10(k) over [0, log10(XMax)].</summary>
    public double ViewX(double k) => Math.Log10(k) / Math.Log10(XMax) * ViewBoxWidth;

    /// <summary>The convergence chart's viewBox y of the option value <paramref name="value"/>.</summary>
    public double ViewY(double value) => ViewBoxHeight - ((value - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The histogram's viewBox x of the price at maturity <paramref name="s"/>.</summary>
    public double DistributionViewX(double s) => (s - TerminalXMin) / (TerminalXMax - TerminalXMin) * ViewBoxWidth;

    /// <summary>The histogram's viewBox y of the density <paramref name="density"/>.</summary>
    public double DistributionViewY(double density) => HistogramViewBoxHeight - (density / DensityYMax * HistogramViewBoxHeight);

    /// <summary>The convergence chart's x ticks: the decades inside [1, <see cref="XMax"/>].</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.LogTicks(XMin, XMax);

    /// <summary>The convergence chart's x label ticks: <see cref="XTicks"/> with both ends labelled, in decades (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax, log: true);

    /// <summary>The convergence chart's y ticks (about 5).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5);

    /// <summary>The convergence chart's y label ticks: <see cref="YTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>The distribution's x ticks: about 8 round prices.</summary>
    public IReadOnlyList<double> DistributionXTicks() => ChartTicks.For(TerminalXMin, TerminalXMax, target: 8);

    /// <summary>The distribution's x label ticks: <see cref="DistributionXTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> DistributionXLabelTicks() => ChartTicks.WithEnds(DistributionXTicks(), TerminalXMin, TerminalXMax);

    /// <summary>The distribution's y ticks (about 5, above zero).</summary>
    public IReadOnlyList<double> DistributionYTicks() =>
        ChartTicks.For(0, DensityYMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The distribution's y label ticks: <see cref="DistributionYTicks"/> with 0 and the maximum labelled (DS-20).</summary>
    public IReadOnlyList<double> DistributionYLabelTicks() => ChartTicks.WithEnds(DistributionYTicks(), 0, DensityYMax);

    /// <summary>
    /// The y label column the convergence plot and the distribution share, in characters: <paramref name="chars"/>,
    /// never below <see cref="Lab10HedgeChartModel.ErrorLabelMinChars"/>, so DensityYMax's rescale over playback
    /// (DEC-73) does not move the gutter (spec Q-050, B9). Mirrored in monte-carlo-pricing.js.
    /// </summary>
    public static int DensityLabelChars(int chars) => Math.Max(chars, Lab10HedgeChartModel.ErrorLabelMinChars);

    /// <summary>
    /// The model packed per layout v11's Monte Carlo pricing kind into this model's own pack
    /// buffers, reused by every pack: the exact-length geometry and layout views of <c>draw</c>,
    /// valid until the next <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. The
    /// tag is <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var p = TraceCount;
        var bandOffset = TraceOffset + (StageLayout.MonteCarloPricingTraceStride * p);
        var barsOffset = bandOffset + _band.Length;
        var densityOffset = barsOffset + _bars.Length;
        var length = densityOffset + (HasNoDiffusion ? 0 : DensityPointCount);

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindMonteCarloPricing;
        layout[StageLayout.MonteCarloPricingTracePointCountIndex] = p;
        layout[StageLayout.MonteCarloPricingBandPointCountIndex] = BandPointCount;
        layout[StageLayout.MonteCarloPricingMeasureIndex] = IsMeasureP ? StageLayout.MonteCarloPricingMeasureP : StageLayout.MonteCarloPricingMeasureQ;
        layout[StageLayout.MonteCarloPricingPathsIndex] = Paths;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.MonteCarloPricingTypeIndex] = (int)Type;
        layout[StageLayout.MonteCarloPricingTraceOffsetIndex] = TraceOffset;
        layout[StageLayout.MonteCarloPricingBandOffsetIndex] = bandOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.MonteCarloPricingBarsOffsetIndex] = barsOffset;
        layout[StageLayout.MonteCarloPricingDensityOffsetIndex] = densityOffset;
        layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex] = IsCompact ? 0 : HistogramViewBoxHeight;
        layout[StageLayout.MonteCarloPricingTerminalBelowIndex] = Below;
        layout[StageLayout.MonteCarloPricingTerminalAboveIndex] = Above;
        layout[StageLayout.MonteCarloPricingFlagsIndex] = Flags;

        var geometry = _geometry;
        geometry[StageLayout.MonteCarloPricingXMinIndex] = XMin;
        geometry[StageLayout.MonteCarloPricingXMaxIndex] = XMax;
        geometry[StageLayout.MonteCarloPricingYMinIndex] = YMin;
        geometry[StageLayout.MonteCarloPricingYMaxIndex] = YMax;
        geometry[StageLayout.MonteCarloPricingPriceIndex] = Price;
        geometry[StageLayout.MonteCarloPricingExpectedIndex] = Expected;
        geometry[StageLayout.MonteCarloPricingTerminalXMinIndex] = TerminalXMin;
        geometry[StageLayout.MonteCarloPricingTerminalXMaxIndex] = TerminalXMax;
        geometry[StageLayout.MonteCarloPricingStrikeIndex] = Strike;
        geometry[StageLayout.MonteCarloPricingDensityYMaxIndex] = DensityYMax;
        _trace.AsSpan(0, StageLayout.MonteCarloPricingTraceStride * p).CopyTo(geometry.AsSpan(TraceOffset));
        _band.CopyTo(geometry, bandOffset);
        _bars.CopyTo(geometry, barsOffset);
        if (!HasNoDiffusion)
        {
            _density.CopyTo(geometry, densityOffset);
        }

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v11's Monte Carlo pricing kind; anything else throws.</summary>
    public static Lab10MonteCarloChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.MonteCarloPricingFlagNoData | StageLayout.MonteCarloPricingFlagPathsZero
            | StageLayout.MonteCarloPricingFlagNoDiffusion | StageLayout.MonteCarloPricingFlagMeasureP
            | StageLayout.MonteCarloPricingFlagHasCaption;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindMonteCarloPricing
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.MonteCarloPricingPathsIndex] < 1
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.MonteCarloPricingPathsIndex]
            || layout[StageLayout.MonteCarloPricingTracePointCountIndex] is < 0 or > TraceMaxPoints
            || layout[StageLayout.MonteCarloPricingBandPointCountIndex] != BandPointCount
            || layout[StageLayout.MonteCarloPricingMeasureIndex] is not (StageLayout.MonteCarloPricingMeasureQ or StageLayout.MonteCarloPricingMeasureP)
            || layout[StageLayout.MonteCarloPricingTypeIndex] is not ((int)OptionType.Call or (int)OptionType.Put)
            || layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex] is not (0 or HistogramViewBoxHeight)
            || layout[StageLayout.MonteCarloPricingTerminalBelowIndex] < 0
            || layout[StageLayout.MonteCarloPricingTerminalAboveIndex] < 0
            || layout[StageLayout.MonteCarloPricingFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var p = layout[StageLayout.MonteCarloPricingTracePointCountIndex];
        var flags = layout[StageLayout.MonteCarloPricingFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var noData = (flags & StageLayout.MonteCarloPricingFlagNoData) != 0;
        var noDiffusion = (flags & StageLayout.MonteCarloPricingFlagNoDiffusion) != 0;
        var measureP = (flags & StageLayout.MonteCarloPricingFlagMeasureP) != 0;
        var bandOffset = layout[StageLayout.MonteCarloPricingBandOffsetIndex];
        var barsOffset = layout[StageLayout.MonteCarloPricingBarsOffsetIndex];
        var densityOffset = layout[StageLayout.MonteCarloPricingDensityOffsetIndex];
        if (layout[StageLayout.MonteCarloPricingTraceOffsetIndex] != TraceOffset
            || bandOffset != TraceOffset + (StageLayout.MonteCarloPricingTraceStride * p)
            || barsOffset != bandOffset + (StageLayout.MonteCarloPricingBandStride * BandPointCount)
            || densityOffset != barsOffset + (StageLayout.MonteCarloPricingBarStride * BarCount)
            || geometry.Length != densityOffset + (noDiffusion ? 0 : DensityPointCount)
            || ((flags & StageLayout.MonteCarloPricingFlagPathsZero) != 0) != (prefix == 0)
            || measureP != (layout[StageLayout.MonteCarloPricingMeasureIndex] == StageLayout.MonteCarloPricingMeasureP)
            || ((noData || prefix == 0) && p != 0)
            || (noData && (layout[StageLayout.MonteCarloPricingTerminalBelowIndex] != 0 || layout[StageLayout.MonteCarloPricingTerminalAboveIndex] != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab10MonteCarloChartModel(reusable: false)
        {
            _s = new Scalars
            {
                MeasureP = measureP,
                Type = (OptionType)layout[StageLayout.MonteCarloPricingTypeIndex],
                Paths = layout[StageLayout.MonteCarloPricingPathsIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                NoData = noData,
                HasNoDiffusion = noDiffusion,
                HasCaption = (flags & StageLayout.MonteCarloPricingFlagHasCaption) != 0,
                IsCompact = layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex] == 0,
                TraceCount = p,
                Below = layout[StageLayout.MonteCarloPricingTerminalBelowIndex],
                Above = layout[StageLayout.MonteCarloPricingTerminalAboveIndex],
                XMax = geometry[StageLayout.MonteCarloPricingXMaxIndex],
                YMin = geometry[StageLayout.MonteCarloPricingYMinIndex],
                YMax = geometry[StageLayout.MonteCarloPricingYMaxIndex],
                Price = geometry[StageLayout.MonteCarloPricingPriceIndex],
                Expected = geometry[StageLayout.MonteCarloPricingExpectedIndex],
                TerminalXMin = geometry[StageLayout.MonteCarloPricingTerminalXMinIndex],
                TerminalXMax = geometry[StageLayout.MonteCarloPricingTerminalXMaxIndex],
                Strike = geometry[StageLayout.MonteCarloPricingStrikeIndex],
                DensityYMax = geometry[StageLayout.MonteCarloPricingDensityYMaxIndex],
            },
        };

        geometry.Slice(TraceOffset, StageLayout.MonteCarloPricingTraceStride * p).CopyTo(model._trace);
        geometry.Slice(bandOffset, model._band.Length).CopyTo(model._band);
        geometry.Slice(barsOffset, model._bars.Length).CopyTo(model._bars);
        if (!noDiffusion)
        {
            geometry.Slice(densityOffset, DensityPointCount).CopyTo(model._density);
        }

        return model;
    }

    // Layout [17]: bits 0-4 (StageLayout.MonteCarloPricingFlag*).
    private int Flags =>
        (NoData ? StageLayout.MonteCarloPricingFlagNoData : 0)
        | (IsPathsZero ? StageLayout.MonteCarloPricingFlagPathsZero : 0)
        | (HasNoDiffusion ? StageLayout.MonteCarloPricingFlagNoDiffusion : 0)
        | (IsMeasureP ? StageLayout.MonteCarloPricingFlagMeasureP : 0)
        | (HasCaption ? StageLayout.MonteCarloPricingFlagHasCaption : 0);

    private static Lab10MonteCarloSnapshot MonteCarloOf(Lab10Snapshot snapshot) =>
        snapshot.MonteCarlo ?? throw new ArgumentException("The snapshot is not the Monte Carlo tab's.", nameof(snapshot));

    // Writes the charts into this model's buffers: snapshot the bars and the counters (null: the
    // DEC-54 model, NoData), computation the trace, theory the lines, band and density, axes the
    // held ranges.
    private void Write(
        Lab10MonteCarloSnapshot? snapshot,
        Lab10MonteCarloTheory theory,
        Lab10Parameters parameters,
        ILab10Computation? computation,
        int progress,
        int prefix,
        Lab10Axes axes,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.PathsXMax) || !(axes.PathsXMax > 1)
            || !double.IsFinite(axes.EstimateMin) || !double.IsFinite(axes.EstimateMax) || !(axes.EstimateMax > axes.EstimateMin)
            || !double.IsFinite(axes.TerminalMin) || !double.IsFinite(axes.TerminalMax) || !(axes.TerminalMax > axes.TerminalMin))
        {
            throw new ArgumentException("The axes must be finite with each maximum above its minimum and the paths axis above 1.", nameof(axes));
        }

        _s = new Scalars
        {
            MeasureP = parameters.Measure == Lab10Measure.P,
            Type = parameters.Type,
            Paths = parameters.Paths,
            Progress = progress,
            Prefix = prefix,
            NoData = snapshot is null,
            HasNoDiffusion = !(parameters.Volatility * Math.Sqrt(parameters.Maturity) > 0),
            HasCaption = caption,
            IsCompact = compact,
            XMax = axes.PathsXMax,
            YMin = axes.EstimateMin,
            YMax = axes.EstimateMax,
            Price = theory.Price,
            Expected = theory.Expected,
            TerminalXMin = axes.TerminalMin,
            TerminalXMax = axes.TerminalMax,
            Strike = parameters.Strike,
        };

        WriteTrace(snapshot, computation, parameters.Paths, prefix);
        WriteBand(theory);
        var tallest = WriteBars(snapshot, theory, prefix);
        var peak = WriteDensity(theory);
        var largest = Math.Max(tallest, peak);
        _s.DensityYMax = Headroom * (largest > 0 ? largest : 1);
    }

    // RunningEstimateAt at LAB02's log grid points for N up to the prefix, then the prefix itself
    // when it is no grid point, its value the snapshot's estimate; NaN for an undefined estimate.
    private void WriteTrace(Lab10MonteCarloSnapshot? snapshot, ILab10Computation? computation, int paths, int prefix)
    {
        if (snapshot is null || computation is null || prefix <= 0)
        {
            _s.TraceCount = 0;
            return;
        }

        if (_gridPaths != paths || _grid.Length == 0)
        {
            _grid = Lab02ChartModel.GridFor(Lab02XAxis.Log, paths);
            _gridPaths = paths;
        }

        var grid = _grid;
        var index = Array.BinarySearch(grid, prefix);
        var covered = index >= 0 ? index + 1 : ~index;
        for (var i = 0; i < covered; i++)
        {
            _trace[2 * i] = grid[i];
            _trace[(2 * i) + 1] = ValueOf(computation.RunningEstimateAt(grid[i]));
        }

        if (covered > 0 && grid[covered - 1] == prefix)
        {
            _s.TraceCount = covered;
        }
        else
        {
            _trace[2 * covered] = prefix;
            _trace[(2 * covered) + 1] = ValueOf(snapshot.Estimate);
            _s.TraceCount = covered + 1;
        }
    }

    // The band Expected -+ 1.96 SE(k) at B points on a log grid from 1 to the axis end.
    private void WriteBand(Lab10MonteCarloTheory theory)
    {
        var steps = BandPointCount - 1;
        var logMax = Math.Log10(XMax);
        var deviation = theory.PayoffStandardDeviation;
        var expected = theory.Expected;
        for (var j = 0; j <= steps; j++)
        {
            var k = j == steps ? XMax : Math.Pow(10, logMax * j / steps);
            var half = BandZ * deviation / Math.Sqrt(k);
            var at = StageLayout.MonteCarloPricingBandStride * j;
            _band[at] = k;
            _band[at + 1] = expected - half;
            _band[at + 2] = expected + half;
        }
    }

    // The 40 bars on the run's histogram edges with densities count / (n width), and the
    // counters; under NoData 40 empty bars over the theory's range. Returns the tallest bar.
    private double WriteBars(Lab10MonteCarloSnapshot? snapshot, Lab10MonteCarloTheory theory, int prefix)
    {
        _s.Below = 0;
        _s.Above = 0;
        var tallest = 0.0;
        if (snapshot is null)
        {
            var (lower, upper) = theory.TerminalRange;
            for (var b = 0; b < BarCount; b++)
            {
                SetBar(b, lower + ((upper - lower) * b / BarCount), b == BarCount - 1 ? upper : lower + ((upper - lower) * (b + 1) / BarCount), 0);
            }

            return tallest;
        }

        var histogram = snapshot.Terminal;
        var counts = histogram.Counts;
        if (counts.Length != BarCount)
        {
            throw new ArgumentException($"A LAB10 terminal histogram has {BarCount} bins.", nameof(snapshot));
        }

        for (var b = 0; b < BarCount; b++)
        {
            var x0 = histogram.Edge(b);
            var x1 = histogram.Edge(b + 1);
            var density = prefix > 0 ? counts[b] / (prefix * (x1 - x0)) : 0;
            SetBar(b, x0, x1, density);
            tallest = Math.Max(tallest, density);
        }

        _s.Below = (int)histogram.Below;
        _s.Above = (int)histogram.Above;
        return tallest;
    }

    // The lognormal density at D points over the held terminal axis (NaN where undefined); none
    // without a diffusion. Returns the density's peak.
    private double WriteDensity(Lab10MonteCarloTheory theory)
    {
        if (_s.HasNoDiffusion)
        {
            Array.Clear(_density);
            return 0;
        }

        var peak = 0.0;
        for (var c = 0; c < DensityPointCount; c++)
        {
            var density = ValueOf(theory.TerminalDensityAt(DensityX(c)));
            _density[c] = density;
            if (double.IsFinite(density))
            {
                peak = Math.Max(peak, density);
            }
        }

        return peak;
    }

    private void SetBar(int b, double x0, double x1, double density)
    {
        var at = StageLayout.MonteCarloPricingBarStride * b;
        _bars[at] = x0;
        _bars[at + 1] = x1;
        _bars[at + 2] = density;
    }

    private double BandValue(int j, int entry)
    {
        CheckIndex(j, BandPointCount);
        return _band[(StageLayout.MonteCarloPricingBandStride * j) + entry];
    }

    private static double ValueOf(Estimate estimate) => estimate.IsDefined ? estimate.Value : double.NaN;

    // Inside [min, max], as the module's within(): a NaN is outside.
    private static bool Within(double v, double min, double max) => v >= min && v <= max;

    private static void CheckIndex(int index, int count)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be 0..{count - 1}.");
        }
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public bool MeasureP;
        public OptionType Type;
        public int Paths;
        public int Progress;
        public int Prefix;
        public bool NoData;
        public bool HasNoDiffusion;
        public bool HasCaption;
        public bool IsCompact;
        public int TraceCount;
        public int Below;
        public int Above;
        public double XMax;
        public double YMin;
        public double YMax;
        public double Price;
        public double Expected;
        public double TerminalXMin;
        public double TerminalXMax;
        public double Strike;
        public double DensityYMax;
    }
}
