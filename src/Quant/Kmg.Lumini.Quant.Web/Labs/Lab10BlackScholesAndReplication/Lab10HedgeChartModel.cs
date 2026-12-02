using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's Hedging charts in data units (spec Q-036, *Stage module: layout v12 and the hedge kind*,
/// *The Hedging charts*, DEC-318): from the shown <see cref="Lab10HedgeSnapshot"/> and path 1's
/// series through <see cref="ILab10Computation"/> (or the parameters alone, the DEC-54 model with
/// NoData) to the three rows sharing the time axis - path 1's price with the strike and the
/// rebalancing dates, its hedge value and model value, its delta - and the small pair - the hedge
/// error histogram with its counters and the spread against rebalances with the reference
/// <c>c / sqrt(n)</c>; packed into the two arrays of <c>draw</c> (layout v12,
/// <see cref="StageLayout.KindHedge"/>) and read back by <see cref="Unpack"/>. The same model draws
/// the SVG stand-in.
/// </summary>
/// <remarks>
/// <para><b>Rows</b>: x the time <c>[0, T]</c>, shared; path 1's four series at LAB06's
/// <see cref="Lab06ChartModel.GridFor"/> points of n up to the prefix, the prefix appended when it is
/// no grid point; the delta held from one point to the next (a step line), fixed y <c>[0, 1]</c>
/// for a call and <c>[-1, 0]</c> for a put; the rebalancing dates up to the prefix as step indexes.
/// At <c>k = n</c> the gap at T is path 1's hedge error.</para>
/// <para><b>Prefix axes</b> (behaviour rule 6): price y over path 1's S on <c>0..ready</c> with S0
/// and K, value y over path 1's hedge value at the selected frequency and its model value on
/// <c>0..ready</c> with V0, each padded by a tenth of its span on each side and spanning at least
/// <c>S0 -+ 5 %</c> and <c>V0 -+ 1 % of S0</c>. They depend only on the values, the seed and
/// <c>ready</c>, only widen as <c>ready</c> grows and equal the whole run's axes at
/// <c>ready = Steps</c>. A chart drawn without held axes takes them at the computation's
/// <c>Ready</c>, not the playback position.</para>
/// <para><b>Parameter axes</b>: the hedge error histogram's x is the theory's
/// <see cref="Lab10HedgeTheory.ErrorRange"/> (DEC-289); the spread chart's y spans the reference
/// <c>c / sqrt(n)</c> over <c>n</c> in <c>[1, Steps]</c>, <c>c</c> the snapshot theory's reference
/// times the square root of its rebalances (the same for every frequency), floored at
/// <c>1e-6 S0</c> and padded on its log axis by a tenth of its decades (at least one decade) on each
/// side; NaN when the tab is disabled. Neither moves with the progress.</para>
/// <para><b>Histogram</b>: 40 bars over all M paths, densities <c>count / (M width)</c>, y by DEC-73
/// (<see cref="DensityYMax"/>) unless held. The counters are the paths beyond the drawn error axis:
/// the histogram's own below and above, plus the bars wholly beyond a held axis.</para>
/// <para><b>Spread</b>: the four frequencies' <see cref="Lab10HedgeSnapshot.StandardDeviationByFrequency"/>
/// at their <see cref="Lab10HedgeSnapshot.RebalancesByFrequency"/>; a non-positive or undefined
/// spread is NaN, not drawn.</para>
/// <para><b>Held axes</b>: a finite <see cref="Lab10Axes"/> tab C field wins over the computed one
/// (a drag holds them at its start); a NaN one is computed.</para>
/// <para><b>Compact</b>: the price and value rows only - the small plots' height is 0.</para>
/// <para><b>Owned values.</b> The model copies every value it reads into buffers of its own, sized
/// once, so a held view never reads the run and a pack allocates nothing.</para>
/// </remarks>
public sealed class Lab10HedgeChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The price row's viewBox height (hedge.js <c>HedgeRowUnits</c>, 3:3:2).</summary>
    public const double PriceViewBoxHeight = 300;

    /// <summary>The value row's viewBox height.</summary>
    public const double ValueViewBoxHeight = 300;

    /// <summary>The delta row's viewBox height.</summary>
    public const double DeltaViewBoxHeight = 200;

    /// <summary>The height of each small plot's viewBox (the histogram and the spread chart), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most points per series: LAB06's grid and the appended prefix.</summary>
    public const int SeriesMaxPoints = Lab06ChartModel.GridMaxPoints + 1;

    /// <summary>The histogram's bars.</summary>
    public const int BarCount = StageLayout.HedgeBarCount;

    /// <summary>The spread chart's markers, one per rebalancing frequency.</summary>
    public const int SpreadPointCount = StageLayout.HedgeSpreadPointCount;

    /// <summary>The price and value rows' y ranges are padded by this share of their span on each side.</summary>
    public const double YPadding = 0.1;

    /// <summary>The price row's y range spans at least S0 times one minus and one plus this share.</summary>
    public const double PriceMinimumHalfSpan = 0.05;

    /// <summary>The value row's y range spans at least V0 minus and plus this share of S0.</summary>
    public const double ValueMinimumHalfSpan = 0.01;

    /// <summary>The spread chart's log y range is padded by this share of its decades, at least one decade, on each side.</summary>
    public const double SpreadPadding = 0.1;

    /// <summary>The spread chart's reference is floored at this share of S0, as the theory's error range.</summary>
    public const double SpreadFloor = 1e-6;

    /// <summary>The histogram's y maximum is this factor times the tallest bar (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>
    /// The histogram's y label column is never narrower than this many characters (B9, DEC-426): the widest
    /// end label for an ErrorYMax in [0.01, 100 000), so DEC-73's rescale does not move the gutter over playback.
    /// Mirrored in hedge.js for the error frame.
    /// </summary>
    public const int ErrorLabelMinChars = 6;

    private const int GridOffset = StageLayout.HedgeGeometryHeaderLength;

    private const int BarsLength = StageLayout.HedgeBarStride * BarCount;

    private const int SpreadLength = StageLayout.HedgeSpreadStride * SpreadPointCount;

    private const int AllFlags = StageLayout.HedgeFlagNoData | StageLayout.HedgeFlagStepZero | StageLayout.HedgeFlagDisabled
        | StageLayout.HedgeFlagHasCaption | StageLayout.HedgeFlagCosts | StageLayout.HedgeFlagOwnVolatility;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _steps = new double[SeriesMaxPoints];
    private readonly double[] _price = new double[SeriesMaxPoints];
    private readonly double[] _modelValue = new double[SeriesMaxPoints];
    private readonly double[] _portfolio = new double[SeriesMaxPoints];
    private readonly double[] _delta = new double[SeriesMaxPoints];
    private readonly double[] _bars = new double[BarsLength];
    private readonly double[] _spread = new double[SpreadLength];
    private double[] _geometry = [];
    private int[] _grid = [];
    private int _gridSteps;
    private Lab10HedgeTheory? _referenceTheory;
    private Lab10Rebalancing _referenceRebalancing;
    private double _referenceConstant;
    private Scalars _s;

    private Lab10HedgeChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The option type: the delta row's range.</summary>
    public OptionType Type => _s.Type;

    /// <summary>The hedging steps n (0 when disabled).</summary>
    public int Steps => _s.Steps;

    /// <summary>The paths M.</summary>
    public int Paths => _s.Paths;

    /// <summary>The selected rebalancing frequency: the drawn hedge and the highlighted spread marker.</summary>
    public Lab10Rebalancing Rebalancing => _s.Rebalancing;

    /// <summary>The progress shown, k steps.</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the values are taken at: the steps so far.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> when the values are taken at fewer steps than <see cref="Progress"/> (a preview, DEC-317).</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary><c>true</c> for the DEC-54 model: no series, bars, counters or markers (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> at step 0: no time has passed (flag bit 1).</summary>
    public bool IsStepZero => Prefix == 0;

    /// <summary><c>true</c> when the tab is disabled: no charts, the disabled text (flag bit 2).</summary>
    public bool IsDisabled => _s.IsDisabled;

    /// <summary><c>true</c> when the DEC-54 caption is drawn (flag bit 3).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary><c>true</c> when the transaction cost is above 0 (flag bit 4).</summary>
    public bool HasCosts => _s.HasCosts;

    /// <summary><c>true</c> when the hedge volatility differs from sigma (flag bit 5).</summary>
    public bool HasOwnVolatility => _s.HasOwnVolatility;

    /// <summary><c>true</c> for a compact stage: the price and value rows only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The points per series P: 0 under NoData or when disabled.</summary>
    public int PointCount => _s.PointCount;

    /// <summary><c>true</c> when path 1's series are drawn.</summary>
    public bool HasSeries => PointCount > 0;

    /// <summary><c>true</c> when the bars and the counters are drawn: computed data, not disabled, not compact.</summary>
    public bool HasBars => !NoData && !IsDisabled && !IsCompact;

    /// <summary><c>true</c> when the spread markers are drawn: computed data, not disabled, not compact.</summary>
    public bool HasMarkers => !NoData && !IsDisabled && !IsCompact;

    /// <summary><c>true</c> at maturity, <c>k = n</c>: the histogram and spread captions say so, the gap is drawn.</summary>
    public bool IsAtMaturity => !IsStepZero && Steps > 0 && Prefix >= Steps;

    /// <summary>The maturity T, the time axis's upper end.</summary>
    public double Maturity => _s.Maturity;

    /// <summary>The time axis's lower end, 0.</summary>
    public double TimeMin => 0;

    /// <summary>The time axis's upper end, T.</summary>
    public double TimeMax => Maturity;

    /// <summary>The time of the prefix, <c>k T / n</c> in years (0 when disabled).</summary>
    public double Time => TimeOf(Prefix);

    /// <summary>The price row's y minimum.</summary>
    public double PriceYMin => _s.PriceYMin;

    /// <summary>The price row's y maximum.</summary>
    public double PriceYMax => _s.PriceYMax;

    /// <summary>The value row's y minimum.</summary>
    public double ValueYMin => _s.ValueYMin;

    /// <summary>The value row's y maximum.</summary>
    public double ValueYMax => _s.ValueYMax;

    /// <summary>The delta row's y minimum: 0 for a call, -1 for a put.</summary>
    public double DeltaYMin => Type == OptionType.Call ? 0 : -1;

    /// <summary>The delta row's y maximum: 1 for a call, 0 for a put.</summary>
    public double DeltaYMax => Type == OptionType.Call ? 1 : 0;

    /// <summary>The strike K: the price row's strike line.</summary>
    public double Strike => _s.Strike;

    /// <summary>The error axis's minimum.</summary>
    public double ErrorXMin => _s.ErrorXMin;

    /// <summary>The error axis's maximum.</summary>
    public double ErrorXMax => _s.ErrorXMax;

    /// <summary>The histogram's density y maximum (DEC-73, or held).</summary>
    public double ErrorYMax => _s.ErrorYMax;

    /// <summary>
    /// The reference constant <c>c</c> from the snapshot's theory,
    /// <c>ReferenceStandardDeviation(f) sqrt(RebalancesOf(f))</c>: the reference line is
    /// <c>c / sqrt(n)</c>; NaN when disabled.
    /// </summary>
    public double ReferenceConstant => _s.ReferenceConstant;

    /// <summary>The spread chart's x minimum, 1 rebalance.</summary>
    public double SpreadXMin => 1;

    /// <summary>The spread chart's x maximum, n rebalances (the most, daily).</summary>
    public double SpreadXMax => Steps;

    /// <summary>The spread chart's log y minimum.</summary>
    public double SpreadYMin => _s.SpreadYMin;

    /// <summary>The spread chart's log y maximum.</summary>
    public double SpreadYMax => _s.SpreadYMax;

    /// <summary><c>true</c> when the spread chart has axes to draw on: more than one step and a finite positive y range.</summary>
    public bool HasSpreadAxes =>
        SpreadXMax > SpreadXMin && SpreadYMin > 0 && SpreadYMax > SpreadYMin && double.IsFinite(SpreadYMax);

    /// <summary>The paths whose hedge error is below the drawn error axis.</summary>
    public int Below => _s.Below;

    /// <summary>The paths whose hedge error is above the drawn error axis.</summary>
    public int Above => _s.Above;

    /// <summary>The "below" counter, or null when not drawn or 0.</summary>
    public string? BelowLabel(Lab10Text lab10) => HasBars && Below > 0 ? lab10.Below(Below) : null;

    /// <summary>The "above" counter, or null when not drawn or 0.</summary>
    public string? AboveLabel(Lab10Text lab10) => HasBars && Above > 0 ? lab10.Above(Above) : null;

    /// <summary>
    /// Path 1's hedge error at maturity, the gap at T on the value row (its hedge value minus the
    /// payoff); NaN before maturity or without series.
    /// </summary>
    public double Gap => IsAtMaturity && HasSeries ? _portfolio[PointCount - 1] - _modelValue[PointCount - 1] : double.NaN;

    /// <summary>The price row's caption row: the DEC-54 caption; null for none, disabled or compact.</summary>
    public string? Caption(LabText text) => HasCaption && !IsDisabled && !IsCompact ? text.AboveLevelCaption : null;

    /// <summary>
    /// The histogram's caption (DEC-287): against the model value at t before maturity, against the
    /// payoff at maturity; null when disabled or compact.
    /// </summary>
    public string? ErrorCaption(Lab10Text lab10) => IsDisabled || IsCompact ? null : lab10.HedgeErrorCaption(IsAtMaturity, Time);

    /// <summary>
    /// The spread chart's caption by state - M = 1, k = 0, k = n, else so far at t - followed by the
    /// reference sentence; null when disabled or compact.
    /// </summary>
    public string? SpreadCaption(Lab10Text lab10) => IsDisabled || IsCompact ? null : lab10.SpreadCaption(Prefix, Steps, Paths, Time);

    /// <summary>
    /// The histogram's captions reachable for the current parameters (spec Q-050, B7, DEC-426):
    /// before maturity at T, the time at its final value, and at maturity; the SVG's invisible
    /// sizers, so the caption row keeps the tallest one's height during playback. Empty when
    /// disabled or compact.
    /// </summary>
    public IReadOnlyList<string> ReachableErrorCaptions(Lab10Text lab10) => IsDisabled || IsCompact
        ? []
        : [lab10.HedgeErrorCaption(atMaturity: false, TimeOf(Steps)), lab10.HedgeErrorCaption(atMaturity: true, TimeOf(Steps))];

    /// <summary>
    /// The spread chart's captions reachable for the current parameters (spec Q-050, B7, DEC-426),
    /// each with the reference sentence: at M &gt;= 2 the step-zero, so-far at T and at-maturity
    /// captions, at M = 1 the one-path caption only; the SVG's invisible sizers. Empty when disabled
    /// or compact.
    /// </summary>
    public IReadOnlyList<string> ReachableSpreadCaptions(Lab10Text lab10) => IsDisabled || IsCompact
        ? []
        : Paths < 2
            ? [lab10.SpreadCaption(0, Steps, Paths, TimeOf(Steps))]
            :
            [
                lab10.SpreadCaption(0, Steps, Paths, TimeOf(Steps)),
                // Any step strictly between 0 and n: the so-far caption, at T.
                lab10.SpreadCaption(1, Steps + 1, Paths, TimeOf(Steps)),
                lab10.SpreadCaption(Steps, Steps, Paths, TimeOf(Steps)),
            ];

    /// <summary>The text drawn in the charts' place when disabled; null otherwise.</summary>
    public string? DisabledText(Lab10Text lab10) => IsDisabled ? lab10.HedgingDisabled : null;

    /// <summary>
    /// The preview tag (DEC-317): "Preview: first {N} of {k} steps" at 768 px and up, "Preview: {N} of {k}"
    /// below it (<paramref name="wide"/> false), the template of <paramref name="lab10"/> or
    /// <paramref name="text"/> filled as the stage module fills it; null when not provisional.
    /// </summary>
    public string? PreviewTag(Lab10Text lab10, LabText text, bool wide) =>
        IsProvisional
            ? string.Format(
                CultureInfo.InvariantCulture,
                wide ? lab10.PreviewTagWide : text.PreviewTagNarrow,
                NumberFormat.Prose.Integer(Prefix),
                NumberFormat.Prose.Integer(Progress))
            : null;

    /// <summary>Path 1's points' steps, left to right, the last the prefix.</summary>
    public IReadOnlyList<int> PointSteps => Enumerable.Range(0, PointCount).Select(i => (int)_steps[i]).ToArray();

    /// <summary>Path 1's price (time, S) at its points.</summary>
    public IReadOnlyList<ChartPoint> PricePoints => SeriesOf(_price);

    /// <summary>Path 1's model value (time, C(t, S_t)) at sigma_h at its points.</summary>
    public IReadOnlyList<ChartPoint> ModelValuePoints => SeriesOf(_modelValue);

    /// <summary>Path 1's hedge value (time, Pi_t) at the selected frequency at its points.</summary>
    public IReadOnlyList<ChartPoint> PortfolioPoints => SeriesOf(_portfolio);

    /// <summary>Path 1's delta (time, Delta_t) at the selected frequency at its points, each held until the next point.</summary>
    public IReadOnlyList<ChartPoint> DeltaPoints => SeriesOf(_delta);

    /// <summary>The selected frequency's rebalancing dates up to the prefix, as step indexes; none under NoData or when disabled.</summary>
    public IReadOnlyList<int> DateSteps
    {
        get
        {
            var between = Lab10.StepsBetween(Rebalancing);
            return Enumerable.Range(0, DateCount).Select(d => d * between).ToArray();
        }
    }

    /// <summary>The 40 bars, left to right, in error units with density heights (0 when not drawn).</summary>
    public IReadOnlyList<ChartBar> Bars
    {
        get
        {
            var bars = new ChartBar[BarCount];
            for (var b = 0; b < BarCount; b++)
            {
                var at = StageLayout.HedgeBarStride * b;
                bars[b] = new ChartBar(_bars[at], _bars[at + 1], _bars[at + 2]);
            }

            return bars;
        }
    }

    /// <summary>The four spread markers in <see cref="Lab10Rebalancing"/> order: (rebalances, spread); a NaN spread is not drawn.</summary>
    public IReadOnlyList<ChartPoint> SpreadPoints
    {
        get
        {
            var points = new ChartPoint[SpreadPointCount];
            for (var f = 0; f < SpreadPointCount; f++)
            {
                var at = StageLayout.HedgeSpreadStride * f;
                points[f] = new ChartPoint(_spread[at], _spread[at + 1]);
            }

            return points;
        }
    }

    // The rebalancing dates up to the prefix, the start included, at most RebalancesOf(f); none
    // under NoData or when disabled.
    private int DateCount
    {
        get
        {
            if (NoData || IsDisabled || Steps <= 0)
            {
                return 0;
            }

            var between = Lab10.StepsBetween(Rebalancing);
            return Math.Min((Prefix / between) + 1, (Steps + between - 1) / between);
        }
    }

    /// <summary>
    /// Tab C's axes for <paramref name="parameters"/> with <paramref name="theory"/>, the shown
    /// snapshot's theory, reading path 1's series from <paramref name="computation"/> over
    /// <c>0..<paramref name="ready"/></c> and nothing above it: the price and value rows' prefix y,
    /// the histogram's x and the spread chart's y (see the remarks). The density y is left NaN, read
    /// as not held; the session holds the shown one through <see cref="DensityYMax"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ready"/> is outside <c>0..computation.Ready</c>.</exception>
    public static (
        double PriceYMin,
        double PriceYMax,
        double ValueYMin,
        double ValueYMax,
        double ErrorXMin,
        double ErrorXMax,
        double ErrorYMax,
        double SpreadYMin,
        double SpreadYMax) AxesFor(Lab10Parameters parameters, Lab10HedgeTheory theory, ILab10Computation computation, int ready)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        ArgumentNullException.ThrowIfNull(computation);
        ArgumentOutOfRangeException.ThrowIfNegative(ready);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ready, computation.Ready);
        return AxesOf(parameters, theory, computation, ready, ReferenceConstantOf(theory, parameters.Rebalancing));
    }

    /// <summary>
    /// The hedge error histogram's density y maximum of <paramref name="shown"/> (DEC-73):
    /// <see cref="Headroom"/> times the tallest of its 40 bars, each <c>count / (M width)</c> over
    /// all M paths; <see cref="Headroom"/> times 1 when every bar is 0 (as
    /// <see cref="Lab10MonteCarloChartModel.Headroom"/>'s histogram). The session holds it at a
    /// drag's start (spec Q-036, *Open questions* 30).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="shown"/> is null.</exception>
    public static double DensityYMax(Lab10HedgeSnapshot shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var histogram = shown.Errors;
        var counts = histogram.Counts;
        var total = histogram.Total;
        var tallest = 0.0;
        for (var b = 0; b < counts.Length && total > 0; b++)
        {
            var width = histogram.Edge(b + 1) - histogram.Edge(b);
            if (width > 0)
            {
                tallest = Math.Max(tallest, counts[b] / (total * width));
            }
        }

        return Headroom * (tallest > 0 ? tallest : 1);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading path 1's series from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>' finite tab C fields, the
    /// others computed (the prefix axes at the computation's <c>Ready</c>).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> is not tab C's.</exception>
    public static Lab10HedgeChartModel From(
        Lab10Snapshot snapshot,
        Lab10Parameters parameters,
        ILab10Computation computation,
        Lab10Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var hedge = HedgeOf(snapshot);
        var model = new Lab10HedgeChartModel(reusable: false);
        model.Write(hedge, hedge.Theory, parameters, computation, hedge.Progress, hedge.Prefix,
            axes ?? Lab10ChartModel.AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set (rule 3): the axes, the strike line, the reference line and the empty
    /// histogram; no series, dates, bars, counters or markers, and the caption when
    /// <paramref name="caption"/> (the prerender keeps it; the live stage passes false).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..n</c>.</exception>
    public static Lab10HedgeChartModel NotComputed(
        Lab10Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab10Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab10HedgeTheory.For(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, theory.Steps);
        var model = new Lab10HedgeChartModel(reusable: false);
        model.Write(snapshot: null, theory, parameters, computation: null, progress, progress,
            axes ?? Lab10ChartModel.AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab10HedgeChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (finite tab C fields held, the others
    /// computed), reading path 1's series from <paramref name="computation"/> into its reused
    /// buffers. Call it only in a frame that takes the shown result, while the run is at those
    /// inputs. Returns this model.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> is not tab C's.</exception>
    public Lab10HedgeChartModel Update(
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

        var hedge = HedgeOf(snapshot);
        Write(hedge, hedge.Theory, parameters, computation, hedge.Progress, hedge.Prefix, axes, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab10HedgeChartModel Copy()
    {
        var copy = new Lab10HedgeChartModel(reusable: false) { _s = _s };
        var p = PointCount;
        _steps.AsSpan(0, p).CopyTo(copy._steps);
        _price.AsSpan(0, p).CopyTo(copy._price);
        _modelValue.AsSpan(0, p).CopyTo(copy._modelValue);
        _portfolio.AsSpan(0, p).CopyTo(copy._portfolio);
        _delta.AsSpan(0, p).CopyTo(copy._delta);
        _bars.CopyTo(copy._bars, 0);
        _spread.CopyTo(copy._spread, 0);
        return copy;
    }

    /// <summary>The time of step <paramref name="step"/>, <c>step T / n</c> (0 when disabled).</summary>
    public double TimeOf(double step) => Steps > 0 ? step * Maturity / Steps : 0;

    /// <summary>The rows' viewBox x of the time <paramref name="t"/>.</summary>
    public double TimeViewX(double t) => t / Maturity * ViewBoxWidth;

    /// <summary>The price row's viewBox y of the price <paramref name="s"/>.</summary>
    public double PriceViewY(double s) => PriceViewBoxHeight - ((s - PriceYMin) / (PriceYMax - PriceYMin) * PriceViewBoxHeight);

    /// <summary>The value row's viewBox y of the value <paramref name="v"/>.</summary>
    public double ValueViewY(double v) => ValueViewBoxHeight - ((v - ValueYMin) / (ValueYMax - ValueYMin) * ValueViewBoxHeight);

    /// <summary>The delta row's viewBox y of the delta <paramref name="d"/>.</summary>
    public double DeltaViewY(double d) => DeltaViewBoxHeight - ((d - DeltaYMin) / (DeltaYMax - DeltaYMin) * DeltaViewBoxHeight);

    /// <summary>The histogram's viewBox x of the hedge error <paramref name="e"/>.</summary>
    public double ErrorViewX(double e) => (e - ErrorXMin) / (ErrorXMax - ErrorXMin) * ViewBoxWidth;

    /// <summary>The histogram's viewBox y of the density <paramref name="density"/>.</summary>
    public double ErrorViewY(double density) => SmallPlotViewBoxHeight - (density / ErrorYMax * SmallPlotViewBoxHeight);

    /// <summary>The spread chart's viewBox x of <paramref name="rebalances"/>: log10 over [1, n].</summary>
    public double SpreadViewX(double rebalances) => Math.Log10(rebalances) / Math.Log10(SpreadXMax) * ViewBoxWidth;

    /// <summary>The spread chart's viewBox y of the spread <paramref name="spread"/>: log10 over [SpreadYMin, SpreadYMax].</summary>
    public double SpreadViewY(double spread) =>
        SmallPlotViewBoxHeight
        - ((Math.Log10(spread) - Math.Log10(SpreadYMin)) / (Math.Log10(SpreadYMax) - Math.Log10(SpreadYMin)) * SmallPlotViewBoxHeight);

    /// <summary>The rows' time ticks (about 6).</summary>
    public IReadOnlyList<double> TimeTicks() => ChartTicks.For(TimeMin, TimeMax, target: 6);

    /// <summary>The rows' time label ticks: <see cref="TimeTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> TimeLabelTicks() => ChartTicks.WithEnds(TimeTicks(), TimeMin, TimeMax);

    /// <summary>The price row's y ticks (about 5).</summary>
    public IReadOnlyList<double> PriceYTicks() => ChartTicks.For(PriceYMin, PriceYMax, target: 5);

    /// <summary>The price row's y label ticks with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> PriceYLabelTicks() => ChartTicks.WithEnds(PriceYTicks(), PriceYMin, PriceYMax);

    /// <summary>The value row's y ticks (about 5).</summary>
    public IReadOnlyList<double> ValueYTicks() => ChartTicks.For(ValueYMin, ValueYMax, target: 5);

    /// <summary>The value row's y label ticks with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> ValueYLabelTicks() => ChartTicks.WithEnds(ValueYTicks(), ValueYMin, ValueYMax);

    /// <summary>The delta row's y ticks (about 4).</summary>
    public IReadOnlyList<double> DeltaYTicks() => ChartTicks.For(DeltaYMin, DeltaYMax, target: 4);

    /// <summary>The delta row's y label ticks with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> DeltaYLabelTicks() => ChartTicks.WithEnds(DeltaYTicks(), DeltaYMin, DeltaYMax);

    /// <summary>The histogram's x ticks (about 6).</summary>
    public IReadOnlyList<double> ErrorXTicks() => ChartTicks.For(ErrorXMin, ErrorXMax, target: 6);

    /// <summary>The histogram's x label ticks with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> ErrorXLabelTicks() => ChartTicks.WithEnds(ErrorXTicks(), ErrorXMin, ErrorXMax);

    /// <summary>The histogram's y ticks (about 5, above zero).</summary>
    public IReadOnlyList<double> ErrorYTicks() => ChartTicks.For(0, ErrorYMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The histogram's y label ticks with 0 and the maximum labelled (DS-20).</summary>
    public IReadOnlyList<double> ErrorYLabelTicks() => ChartTicks.WithEnds(ErrorYTicks(), 0, ErrorYMax);

    /// <summary>
    /// The histogram's y label column in characters: the widest of <paramref name="texts"/>, never below
    /// <see cref="ErrorLabelMinChars"/> (B9, DEC-426).
    /// </summary>
    public static int ErrorLabelChars(IReadOnlyList<string> texts) =>
        Math.Max(ErrorLabelMinChars, texts.Select(t => t.Length).DefaultIfEmpty(0).Max());

    /// <summary>The spread chart's x ticks: the decades inside [1, n].</summary>
    public IReadOnlyList<double> SpreadXTicks() => ChartTicks.LogTicks(SpreadXMin, SpreadXMax);

    /// <summary>The spread chart's x label ticks with both ends labelled, in decades (DS-20).</summary>
    public IReadOnlyList<double> SpreadXLabelTicks() => ChartTicks.WithEnds(SpreadXTicks(), SpreadXMin, SpreadXMax, log: true);

    /// <summary>The spread chart's y ticks: the decades inside its range.</summary>
    public IReadOnlyList<double> SpreadYTicks() => ChartTicks.LogTicks(SpreadYMin, SpreadYMax);

    /// <summary>The spread chart's y label ticks with both ends labelled, in decades (DS-20).</summary>
    public IReadOnlyList<double> SpreadYLabelTicks() => ChartTicks.WithEnds(SpreadYTicks(), SpreadYMin, SpreadYMax, log: true);

    /// <summary>
    /// The model packed per layout v12's hedge kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing once its geometry buffer has
    /// grown to the longest frame. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var p = PointCount;
        var dates = DateCount;
        var priceOffset = GridOffset + p;
        var modelValueOffset = priceOffset + p;
        var portfolioOffset = modelValueOffset + p;
        var deltaOffset = portfolioOffset + p;
        var datesOffset = deltaOffset + p;
        var barsOffset = datesOffset + dates;
        var spreadOffset = barsOffset + BarsLength;
        var length = spreadOffset + SpreadLength;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindHedge;
        layout[StageLayout.HedgeStepsIndex] = Steps;
        layout[StageLayout.HedgePointsPerSeriesIndex] = p;
        layout[StageLayout.HedgeRebalancingIndex] = (int)Rebalancing;
        layout[StageLayout.HedgePathsIndex] = Paths;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.HedgeGridOffsetIndex] = GridOffset;
        layout[StageLayout.HedgePriceOffsetIndex] = priceOffset;
        layout[StageLayout.HedgeModelValueOffsetIndex] = modelValueOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.HedgePortfolioOffsetIndex] = portfolioOffset;
        layout[StageLayout.HedgeDeltaOffsetIndex] = deltaOffset;
        layout[StageLayout.HedgeDatesOffsetIndex] = datesOffset;
        layout[StageLayout.HedgeDateCountIndex] = dates;
        layout[StageLayout.HedgeErrorBarsOffsetIndex] = barsOffset;
        layout[StageLayout.HedgeSpreadOffsetIndex] = spreadOffset;
        layout[StageLayout.HedgeSmallPlotHeightIndex] = IsCompact ? 0 : SmallPlotViewBoxHeight;
        layout[StageLayout.HedgeErrorBelowIndex] = Below;
        layout[StageLayout.HedgeErrorAboveIndex] = Above;
        layout[StageLayout.HedgeTypeIndex] = (int)Type;
        layout[StageLayout.HedgeFlagsIndex] = Flags;

        if (_geometry.Length < length)
        {
            _geometry = new double[length];
        }

        var geometry = _geometry;
        geometry[StageLayout.HedgeMaturityIndex] = Maturity;
        geometry[StageLayout.HedgePriceYMinIndex] = PriceYMin;
        geometry[StageLayout.HedgePriceYMaxIndex] = PriceYMax;
        geometry[StageLayout.HedgeValueYMinIndex] = ValueYMin;
        geometry[StageLayout.HedgeValueYMaxIndex] = ValueYMax;
        geometry[StageLayout.HedgeDeltaYMinIndex] = DeltaYMin;
        geometry[StageLayout.HedgeDeltaYMaxIndex] = DeltaYMax;
        geometry[StageLayout.HedgeStrikeIndex] = Strike;
        geometry[StageLayout.HedgeErrorXMinIndex] = ErrorXMin;
        geometry[StageLayout.HedgeErrorXMaxIndex] = ErrorXMax;
        geometry[StageLayout.HedgeErrorYMaxIndex] = ErrorYMax;
        geometry[StageLayout.HedgeReferenceConstantIndex] = ReferenceConstant;
        geometry[StageLayout.HedgeSpreadYMinIndex] = SpreadYMin;
        geometry[StageLayout.HedgeSpreadYMaxIndex] = SpreadYMax;
        _steps.AsSpan(0, p).CopyTo(geometry.AsSpan(GridOffset));
        _price.AsSpan(0, p).CopyTo(geometry.AsSpan(priceOffset));
        _modelValue.AsSpan(0, p).CopyTo(geometry.AsSpan(modelValueOffset));
        _portfolio.AsSpan(0, p).CopyTo(geometry.AsSpan(portfolioOffset));
        _delta.AsSpan(0, p).CopyTo(geometry.AsSpan(deltaOffset));
        var between = dates > 0 ? Lab10.StepsBetween(Rebalancing) : 0;
        for (var d = 0; d < dates; d++)
        {
            geometry[datesOffset + d] = d * between;
        }

        _bars.CopyTo(geometry, barsOffset);
        _spread.CopyTo(geometry, spreadOffset);
        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v12's hedge kind; anything else throws.</summary>
    public static Lab10HedgeChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindHedge
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.HedgeStepsIndex] < 0
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.HedgeStepsIndex]
            || layout[StageLayout.HedgePointsPerSeriesIndex] is < 0 or > SeriesMaxPoints
            || layout[StageLayout.HedgeRebalancingIndex] is < (int)Lab10Rebalancing.Daily or > (int)Lab10Rebalancing.Quarterly
            || layout[StageLayout.HedgePathsIndex] < 1
            || layout[StageLayout.HedgeTypeIndex] is not ((int)OptionType.Call or (int)OptionType.Put)
            || layout[StageLayout.HedgeSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.HedgeErrorBelowIndex] < 0
            || layout[StageLayout.HedgeErrorAboveIndex] < 0
            || layout[StageLayout.HedgeFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var p = layout[StageLayout.HedgePointsPerSeriesIndex];
        var flags = layout[StageLayout.HedgeFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var noData = (flags & StageLayout.HedgeFlagNoData) != 0;
        var disabled = (flags & StageLayout.HedgeFlagDisabled) != 0;
        var model = new Lab10HedgeChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Type = (OptionType)layout[StageLayout.HedgeTypeIndex],
                Steps = layout[StageLayout.HedgeStepsIndex],
                Paths = layout[StageLayout.HedgePathsIndex],
                Rebalancing = (Lab10Rebalancing)layout[StageLayout.HedgeRebalancingIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                NoData = noData,
                IsDisabled = disabled,
                HasCaption = (flags & StageLayout.HedgeFlagHasCaption) != 0,
                HasCosts = (flags & StageLayout.HedgeFlagCosts) != 0,
                HasOwnVolatility = (flags & StageLayout.HedgeFlagOwnVolatility) != 0,
                IsCompact = layout[StageLayout.HedgeSmallPlotHeightIndex] == 0,
                PointCount = p,
                Below = layout[StageLayout.HedgeErrorBelowIndex],
                Above = layout[StageLayout.HedgeErrorAboveIndex],
            },
        };

        var priceOffset = GridOffset + p;
        var modelValueOffset = priceOffset + p;
        var portfolioOffset = modelValueOffset + p;
        var deltaOffset = portfolioOffset + p;
        var datesOffset = deltaOffset + p;
        var dates = model.DateCount;
        var barsOffset = datesOffset + dates;
        var spreadOffset = barsOffset + BarsLength;
        if (layout[StageLayout.HedgeGridOffsetIndex] != GridOffset
            || layout[StageLayout.HedgePriceOffsetIndex] != priceOffset
            || layout[StageLayout.HedgeModelValueOffsetIndex] != modelValueOffset
            || layout[StageLayout.HedgePortfolioOffsetIndex] != portfolioOffset
            || layout[StageLayout.HedgeDeltaOffsetIndex] != deltaOffset
            || layout[StageLayout.HedgeDatesOffsetIndex] != datesOffset
            || layout[StageLayout.HedgeDateCountIndex] != dates
            || layout[StageLayout.HedgeErrorBarsOffsetIndex] != barsOffset
            || layout[StageLayout.HedgeSpreadOffsetIndex] != spreadOffset
            || geometry.Length != spreadOffset + SpreadLength
            || ((flags & StageLayout.HedgeFlagStepZero) != 0) != (prefix == 0)
            || ((noData || disabled) ? p != 0 : p < 1)
            || (p > 0 && geometry[GridOffset + p - 1] != prefix)
            || ((noData || disabled) && (layout[StageLayout.HedgeErrorBelowIndex] != 0 || layout[StageLayout.HedgeErrorAboveIndex] != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var between = dates > 0 ? Lab10.StepsBetween(model.Rebalancing) : 0;
        for (var d = 0; d < dates; d++)
        {
            if (geometry[datesOffset + d] != d * between)
            {
                throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
            }
        }

        model._s.Maturity = geometry[StageLayout.HedgeMaturityIndex];
        model._s.PriceYMin = geometry[StageLayout.HedgePriceYMinIndex];
        model._s.PriceYMax = geometry[StageLayout.HedgePriceYMaxIndex];
        model._s.ValueYMin = geometry[StageLayout.HedgeValueYMinIndex];
        model._s.ValueYMax = geometry[StageLayout.HedgeValueYMaxIndex];
        model._s.Strike = geometry[StageLayout.HedgeStrikeIndex];
        model._s.ErrorXMin = geometry[StageLayout.HedgeErrorXMinIndex];
        model._s.ErrorXMax = geometry[StageLayout.HedgeErrorXMaxIndex];
        model._s.ErrorYMax = geometry[StageLayout.HedgeErrorYMaxIndex];
        model._s.ReferenceConstant = geometry[StageLayout.HedgeReferenceConstantIndex];
        model._s.SpreadYMin = geometry[StageLayout.HedgeSpreadYMinIndex];
        model._s.SpreadYMax = geometry[StageLayout.HedgeSpreadYMaxIndex];
        geometry.Slice(GridOffset, p).CopyTo(model._steps);
        geometry.Slice(priceOffset, p).CopyTo(model._price);
        geometry.Slice(modelValueOffset, p).CopyTo(model._modelValue);
        geometry.Slice(portfolioOffset, p).CopyTo(model._portfolio);
        geometry.Slice(deltaOffset, p).CopyTo(model._delta);
        geometry.Slice(barsOffset, BarsLength).CopyTo(model._bars);
        geometry.Slice(spreadOffset, SpreadLength).CopyTo(model._spread);
        return model;
    }

    // Layout [23]: bits 0-5 (StageLayout.HedgeFlag*).
    private int Flags =>
        (NoData ? StageLayout.HedgeFlagNoData : 0)
        | (IsStepZero ? StageLayout.HedgeFlagStepZero : 0)
        | (IsDisabled ? StageLayout.HedgeFlagDisabled : 0)
        | (HasCaption ? StageLayout.HedgeFlagHasCaption : 0)
        | (HasCosts ? StageLayout.HedgeFlagCosts : 0)
        | (HasOwnVolatility ? StageLayout.HedgeFlagOwnVolatility : 0);

    private static Lab10HedgeSnapshot HedgeOf(Lab10Snapshot snapshot) =>
        snapshot.Hedge ?? throw new ArgumentException("The snapshot is not the Hedging tab's.", nameof(snapshot));

    // Tab C's axes over path 1's series on 0..ready from computation, none without one (the DEC-54
    // model: S0, K and V0 only); no argument checks.
    private static (
        double PriceYMin,
        double PriceYMax,
        double ValueYMin,
        double ValueYMax,
        double ErrorXMin,
        double ErrorXMax,
        double ErrorYMax,
        double SpreadYMin,
        double SpreadYMax) AxesOf(
            Lab10Parameters parameters, Lab10HedgeTheory theory, ILab10Computation? computation, int ready, double constant)
    {
        var spot = parameters.Spot;
        var priceLow = Math.Min(spot, parameters.Strike);
        var priceHigh = Math.Max(spot, parameters.Strike);
        var valueLow = Finite(theory.InitialValue, double.PositiveInfinity);
        var valueHigh = Finite(theory.InitialValue, double.NegativeInfinity);
        var rebalancing = parameters.Rebalancing;
        for (var step = 0; computation is not null && step <= ready; step++)
        {
            var price = computation.Price(step);
            priceLow = Math.Min(priceLow, Finite(price, double.PositiveInfinity));
            priceHigh = Math.Max(priceHigh, Finite(price, double.NegativeInfinity));
            var model = computation.ModelValue(step);
            var portfolio = computation.Portfolio(rebalancing, step);
            valueLow = Math.Min(valueLow, Math.Min(Finite(model, double.PositiveInfinity), Finite(portfolio, double.PositiveInfinity)));
            valueHigh = Math.Max(valueHigh, Math.Max(Finite(model, double.NegativeInfinity), Finite(portfolio, double.NegativeInfinity)));
        }

        var (priceYMin, priceYMax) = Padded(
            priceLow, priceHigh, spot * (1 - PriceMinimumHalfSpan), spot * (1 + PriceMinimumHalfSpan));
        var centre = double.IsFinite(theory.InitialValue) ? theory.InitialValue : 0.0;
        if (!double.IsFinite(valueLow))
        {
            (valueLow, valueHigh) = (centre, centre);
        }

        var (valueYMin, valueYMax) = Padded(
            valueLow, valueHigh, centre - (ValueMinimumHalfSpan * spot), centre + (ValueMinimumHalfSpan * spot));
        var (errorXMin, errorXMax) = theory.ErrorRange;
        var (spreadYMin, spreadYMax) = SpreadAxis(parameters, theory, constant);
        return (priceYMin, priceYMax, valueYMin, valueYMax, errorXMin, errorXMax, double.NaN, spreadYMin, spreadYMax);
    }

    // [low, high] padded by YPadding of its span on each side, then widened to [floor, ceiling].
    private static (double Min, double Max) Padded(double low, double high, double floor, double ceiling)
    {
        var pad = YPadding * (high - low);
        return (Math.Min(low - pad, floor), Math.Max(high + pad, ceiling));
    }

    // The reference constant / sqrt(n) over n in [1, Steps], floored and padded on the log axis; NaN
    // when the tab is disabled (the constant NaN). It reads the parameters and the theory only, so it
    // never moves with the progress, and c is the same for every frequency, so neither does it with
    // the rebalancing.
    private static (double Min, double Max) SpreadAxis(Lab10Parameters parameters, Lab10HedgeTheory theory, double constant)
    {
        if (!double.IsFinite(constant))
        {
            return (double.NaN, double.NaN);
        }

        var floor = SpreadFloor * parameters.Spot;
        var high = Math.Max(constant, floor);
        var low = Math.Max(Finite(constant / Math.Sqrt(theory.Steps), floor), floor);
        var decades = Math.Max(Math.Log10(high / low), 1.0);
        var factor = Math.Pow(10, SpreadPadding * decades);
        return (low / factor, high * factor);
    }

    // c = ReferenceStandardDeviation(f) sqrt(RebalancesOf(f)) of the theory; NaN when disabled.
    private static double ReferenceConstantOf(Lab10HedgeTheory theory, Lab10Rebalancing rebalancing)
    {
        var reference = theory.ReferenceStandardDeviation(rebalancing);
        return theory.IsDisabled || !reference.IsDefined
            ? double.NaN
            : reference.Value * Math.Sqrt(theory.RebalancesOf(rebalancing));
    }

    // ReferenceConstantOf, kept while the theory and the frequency are equal: the theory's reference
    // is a fresh estimate per call, so a frame of the same run reads the kept value and allocates
    // nothing.
    private double ReferenceConstantFor(Lab10HedgeTheory theory, Lab10Rebalancing rebalancing)
    {
        if (_referenceTheory is null || _referenceRebalancing != rebalancing || !_referenceTheory.Equals(theory))
        {
            _referenceConstant = ReferenceConstantOf(theory, rebalancing);
            _referenceTheory = theory;
            _referenceRebalancing = rebalancing;
        }

        return _referenceConstant;
    }

    private static double Finite(double value, double otherwise) => double.IsFinite(value) ? value : otherwise;

    // A held axis value when finite, else the computed one.
    private static double Held(double held, double computed) => double.IsFinite(held) ? held : computed;

    // Writes the charts into this model's buffers: snapshot the bars, counters and markers (null:
    // the DEC-54 model, NoData), computation path 1's series, theory the reference and the parameter
    // axes, axes the held ranges.
    private void Write(
        Lab10HedgeSnapshot? snapshot,
        Lab10HedgeTheory theory,
        Lab10Parameters parameters,
        ILab10Computation? computation,
        int progress,
        int prefix,
        Lab10Axes axes,
        bool caption,
        bool compact)
    {
        var disabled = theory.IsDisabled;
        var ready = computation is null || snapshot is null || disabled ? 0 : Math.Min(computation.Ready, theory.Steps);
        var constant = ReferenceConstantFor(theory, parameters.Rebalancing);
        var computed = AxesOf(parameters, theory, snapshot is null || disabled ? null : computation, ready, constant);
        _s = new Scalars
        {
            Type = parameters.Type,
            Steps = theory.Steps,
            Paths = parameters.HedgePaths,
            Rebalancing = parameters.Rebalancing,
            Progress = progress,
            Prefix = prefix,
            NoData = snapshot is null,
            IsDisabled = disabled,
            HasCaption = caption,
            HasCosts = parameters.Cost > 0,
            HasOwnVolatility = parameters.OwnHedgeVolatility && parameters.HedgeVolatility != parameters.Volatility,
            IsCompact = compact,
            Maturity = parameters.Maturity,
            PriceYMin = Held(axes.PriceYMin, computed.PriceYMin),
            PriceYMax = Held(axes.PriceYMax, computed.PriceYMax),
            ValueYMin = Held(axes.ValueYMin, computed.ValueYMin),
            ValueYMax = Held(axes.ValueYMax, computed.ValueYMax),
            Strike = parameters.Strike,
            ErrorXMin = Held(axes.ErrorXMin, computed.ErrorXMin),
            ErrorXMax = Held(axes.ErrorXMax, computed.ErrorXMax),
            ReferenceConstant = constant,
            SpreadYMin = Held(axes.SpreadYMin, computed.SpreadYMin),
            SpreadYMax = Held(axes.SpreadYMax, computed.SpreadYMax),
        };

        WriteSeries(disabled || snapshot is null ? null : computation, prefix);
        var tallest = WriteBars(disabled ? null : snapshot, theory);
        _s.ErrorYMax = Held(axes.ErrorYMax, Headroom * (tallest > 0 ? tallest : 1));
        WriteSpread(disabled ? null : snapshot);
    }

    // Path 1's four series at LAB06's grid points of n up to the prefix, then the prefix itself when
    // it is no grid point; none without a computation.
    private void WriteSeries(ILab10Computation? computation, int prefix)
    {
        var steps = _s.Steps;
        if (computation is null || steps <= 0)
        {
            _s.PointCount = 0;
            return;
        }

        if (_gridSteps != steps || _grid.Length == 0)
        {
            _grid = Lab06ChartModel.GridFor(steps);
            _gridSteps = steps;
        }

        var grid = _grid;
        var index = Array.BinarySearch(grid, prefix);
        var covered = index >= 0 ? index + 1 : ~index;
        for (var i = 0; i < covered; i++)
        {
            SetPoint(computation, i, grid[i]);
        }

        if (covered > 0 && grid[covered - 1] == prefix)
        {
            _s.PointCount = covered;
        }
        else
        {
            SetPoint(computation, covered, prefix);
            _s.PointCount = covered + 1;
        }
    }

    private void SetPoint(ILab10Computation computation, int i, int step)
    {
        var rebalancing = _s.Rebalancing;
        _steps[i] = step;
        _price[i] = computation.Price(step);
        _modelValue[i] = computation.ModelValue(step);
        _portfolio[i] = computation.Portfolio(rebalancing, step);
        _delta[i] = computation.Delta(rebalancing, step);
    }

    // The 40 bars on the snapshot's histogram edges with densities count / (M width), and the
    // counters beyond the drawn error axis; without a snapshot (NoData or disabled) 40 empty bars
    // over the theory's range. Returns the tallest bar.
    private double WriteBars(Lab10HedgeSnapshot? snapshot, Lab10HedgeTheory theory)
    {
        _s.Below = 0;
        _s.Above = 0;
        var tallest = 0.0;
        if (snapshot is null)
        {
            var (lower, upper) = theory.ErrorRange;
            for (var b = 0; b < BarCount; b++)
            {
                SetBar(b, lower + ((upper - lower) * b / BarCount), b == BarCount - 1 ? upper : lower + ((upper - lower) * (b + 1) / BarCount), 0);
            }

            return tallest;
        }

        var histogram = snapshot.Errors;
        var counts = histogram.Counts;
        if (counts.Length != BarCount)
        {
            throw new ArgumentException($"A LAB10 hedge error histogram has {BarCount} bins.", nameof(snapshot));
        }

        var total = histogram.Total;
        long below = histogram.Below;
        long above = histogram.Above;
        for (var b = 0; b < BarCount; b++)
        {
            var x0 = histogram.Edge(b);
            var x1 = histogram.Edge(b + 1);
            var width = x1 - x0;
            var density = total > 0 && width > 0 ? counts[b] / (total * width) : 0;
            SetBar(b, x0, x1, density);
            tallest = Math.Max(tallest, density);

            // A bar wholly beyond a held axis counts its paths beyond it.
            if (x1 <= _s.ErrorXMin)
            {
                below += counts[b];
            }
            else if (x0 >= _s.ErrorXMax)
            {
                above += counts[b];
            }
        }

        _s.Below = (int)below;
        _s.Above = (int)above;
        return tallest;
    }

    // The four frequencies' (rebalances, spread) at the prefix; a non-positive or undefined spread is
    // NaN, not drawn; all NaN without a snapshot.
    private void WriteSpread(Lab10HedgeSnapshot? snapshot)
    {
        for (var f = 0; f < SpreadPointCount; f++)
        {
            var at = StageLayout.HedgeSpreadStride * f;
            if (snapshot is null)
            {
                _spread[at] = double.NaN;
                _spread[at + 1] = double.NaN;
                continue;
            }

            var spread = snapshot.StandardDeviationByFrequency[f];
            _spread[at] = snapshot.RebalancesByFrequency[f];
            _spread[at + 1] = spread.IsDefined && spread.Value > 0 && double.IsFinite(spread.Value) ? spread.Value : double.NaN;
        }
    }

    private void SetBar(int b, double x0, double x1, double density)
    {
        var at = StageLayout.HedgeBarStride * b;
        _bars[at] = x0;
        _bars[at + 1] = x1;
        _bars[at + 2] = density;
    }

    private ChartPoint[] SeriesOf(double[] values)
    {
        var points = new ChartPoint[PointCount];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new ChartPoint(TimeOf(_steps[i]), values[i]);
        }

        return points;
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public OptionType Type;
        public int Steps;
        public int Paths;
        public Lab10Rebalancing Rebalancing;
        public int Progress;
        public int Prefix;
        public bool NoData;
        public bool IsDisabled;
        public bool HasCaption;
        public bool HasCosts;
        public bool HasOwnVolatility;
        public bool IsCompact;
        public int PointCount;
        public int Below;
        public int Above;
        public double Maturity;
        public double PriceYMin;
        public double PriceYMax;
        public double ValueYMin;
        public double ValueYMax;
        public double Strike;
        public double ErrorXMin;
        public double ErrorXMax;
        public double ErrorYMax;
        public double ReferenceConstant;
        public double SpreadYMin;
        public double SpreadYMax;
    }
}
