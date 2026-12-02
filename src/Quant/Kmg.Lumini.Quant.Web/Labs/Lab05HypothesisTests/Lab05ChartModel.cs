using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB05's two axes that follow the parameters (spec Q-020, DEC-116, DEC-117): the histogram's Z
/// axis <c>[ZMin, ZMax]</c> and the power curve's mu axis <c>[MuMin, MuMax]</c>. A mu, mu0, sigma or
/// n drag holds the whole drag-start value (<see cref="Lab05ChartModel.AxesFor"/>).
/// </summary>
public readonly record struct Lab05Axes(double ZMin, double ZMax, double MuMin, double MuMax);

/// <summary>
/// LAB05's held chart top (spec Q-045, A3b): the histogram's y maximum a stage frame keeps from
/// build to build, re-fitted by <see cref="ChartTicks.HeldMax"/> only when the content leaves its
/// band; NaN (<see cref="None"/>) is no held top, so the next build fits it afresh.
/// </summary>
public readonly record struct Lab05Tops(double YMax)
{
    /// <summary>No held top: a build fits it afresh (<see cref="ChartTicks.FittedMax"/>).</summary>
    public static Lab05Tops None { get; } = new(double.NaN);
}

/// <summary>
/// LAB05's three charts in data units (spec Q-020, *Stage module*, *The stage drawing*, *The power
/// curve*, *The families chart*): from the shown <see cref="Lab05Snapshot"/> and the computation's
/// accessors (or <see cref="Lab05Theory"/> alone, the DEC-54 model with NoData) to the histogram of
/// the test statistics with its two densities, critical values and counters, the power curve with
/// its markers, and the families grid with its share bar; packed into the two arrays of
/// <c>draw</c> (layout v9, <see cref="StageLayout.KindTests"/>) and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Bars are not re-binned</b> (R4): bar i is the engine's W bin moved by Delta,
/// <c>[Delta + Edge(i), Delta + Edge(i + 1)]</c>, height <c>count / (Total * width)</c> with
/// <c>Total</c> counting the tests below and above the bins too. At prefix 0 and in the DEC-54
/// model every bar is there at height 0, so the bar count is always 40. The module clips each bar
/// to the Z axis at draw time; a bin wholly outside the axis is counted in <see cref="Below"/> or
/// <see cref="Above"/>.</para>
/// <para><b>Axes</b> (DEC-116, DEC-117), from parameters only, through <see cref="AxesFor"/> unless
/// a drag holds its drag-start axes. y: <see cref="ChartTicks.FittedMax"/> of the larger of the
/// tallest bar and <c>1 / sqrt(2 pi)</c> (spec Q-045, A3), held by a stage frame while the content
/// stays in its band (<see cref="Lab05Tops"/>, A3b); the power plot's y is <c>[0, 1]</c>. The Z
/// axis, the y axis (its 0 included, A2) and the power x label their ends (A1:
/// <see cref="XLabelTicks"/>, <see cref="YLabelTicks"/>, <see cref="PowerXLabelTicks"/>); the
/// power y keeps its ticks.</para>
/// <para><b>Owned values.</b> <see cref="Update"/> copies the latest test and the shown tiles into
/// buffers of its own, so a held view never reads the run.</para>
/// <para><b>Compact</b> (a card preview, DEC-118): the bars, the unlabelled H0 curve, the regions
/// and the critical lines only - no true curve, ticks, captions, counters, triangle, power plot or
/// families (both small plot heights 0).</para>
/// </remarks>
public sealed class Lab05ChartModel : ILabChartModel
{
    // ------------------------------------------------------------------------------------------
    // The packing of draw(stageId, geometry, layout) for the tests kind; the table is
    // StageLayout's. Geometry after the 19-long header, in this order:
    //   BarsOffset   (= 19)           + 3i : x0, x1, density                  (i < 40)
    //   CurvesOffset (= 19 + 120)     + 2j : H0 point x, y                    (j < C)
    //                                 + 2C + 2j : true point x, y            (j < C)
    //   PowerOffset  (= Curves + 4C)  + 2q : mu, PowerAt(mu)                  (q < Q)
    //   TilesOffset  (= Power + 2Q)   + t  : 1 when the family has a rejection (t < T)
    //   TickOffset   (= Tiles + T)    + t  : the histogram's x ticks
    // ------------------------------------------------------------------------------------------

    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the histogram's viewBox.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of each small plot's viewBox (power and families), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The histogram's bars: the engine's bins.</summary>
    public const int BarCount = Lab05.BinCount;

    /// <summary>The points of each density curve and of the power curve (LAB03's).</summary>
    public const int CurvePointCount = Lab03ChartModel.CurvePointCount;

    /// <summary>The slots of the families grid (DEC-118).</summary>
    public const int TileSlots = 100;

    /// <summary>The half-width of the Z axis around 0 and Delta.</summary>
    public const double ZHalfWidth = 4;

    /// <summary>Delta is clamped to plus or minus this before the Z axis is placed around it.</summary>
    public const double DeltaClamp = 8;

    /// <summary>The power axis is mu0 plus or minus this many sigma (DEC-117).</summary>
    public const double PowerSigmas = 2;

    /// <summary>The y-axis maximum is this factor times the tallest bar or the pdf peak (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The target number of round ticks on the Z axis (LAB01's).</summary>
    public const int ZTickTarget = 8;

    private static readonly double InverseRootTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    // The engine's W bins, for the edges of a model with no histogram (as ContinuousHistogram computes them).
    private static readonly ContinuousHistogram EmptyBins = new(-Lab05.ZRange, Lab05.ZRange, Lab05.BinCount);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private readonly ViewList<ChartBar> _bars = new();
    private readonly ViewList<ChartPoint> _nullCurve = new();
    private readonly ViewList<ChartPoint> _trueCurve = new();
    private readonly ViewList<ChartPoint> _power = new();
    private readonly ViewList<bool> _tiles = new();
    private readonly ViewList<double> _ticks = new();
    private Scalars _s;

    // A reusable model's caches: what the curves, the power curve and the ticks were computed for.
    private bool _curvesValid;
    private double _curvesZMin;
    private double _curvesZMax;
    private double _curvesDelta;
    private bool _powerValid;
    private double _powerMu0;
    private double _powerSigma;
    private int _powerObservations;
    private double _powerAlpha;
    private double _powerMuMin;
    private double _powerMuMax;
    private bool _ticksValid;
    private double _ticksZMin;
    private double _ticksZMax;

    private Lab05ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>R, the replicates.</summary>
    public int Replicates => _s.Replicates;

    /// <summary>m, the family size.</summary>
    public int FamilySize => _s.FamilySize;

    /// <summary>The number of replicates shown, <c>r</c>.</summary>
    public int Progress => _s.Progress;

    /// <summary>The replicates the drawing covers: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix => _s.Prefix;

    /// <summary>True when the drawing covers fewer replicates than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>True for the prerendered DEC-54 model: it carries the above-level caption.</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The caption of the prerendered DEC-54 model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>
    /// True for the DEC-54 model (<see cref="NotComputed"/>), prerendered and live: no latest
    /// triangle, empirical dot, trailing tile, family caption or counters (flag bit 2).
    /// </summary>
    public bool NoData => _s.NoData;

    /// <summary>True for a card preview's model: the histogram's bars, H0 curve, regions and critical lines only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>True when the power and families plots are drawn: every model but a compact one.</summary>
    public bool HasSmallPlots => !IsCompact;

    /// <summary>True when H0 holds, <c>mu == mu0</c> (<see cref="Lab05Theory.IsNullTrue"/>; flag bit 0): only the H0 curve is drawn.</summary>
    public bool IsNullTrue => _s.IsNullTrue;

    /// <summary>The Z axis's minimum.</summary>
    public double ZMin => _s.ZMin;

    /// <summary>The Z axis's maximum.</summary>
    public double ZMax => _s.ZMax;

    /// <summary>The histogram's y minimum: 0.</summary>
    public double YMin => 0;

    /// <summary>
    /// The histogram's y maximum (spec Q-045, A3, A3b): <see cref="ChartTicks.FittedMax"/> of the
    /// larger of the tallest bar and <c>1 / sqrt(2 pi)</c>, or the held top passed to
    /// <see cref="Update"/> while that content stays in its band (<see cref="ChartTicks.HeldMax"/>).
    /// </summary>
    public double YMax => _s.YMax;

    /// <summary>The top this build drew, for a stage frame to hold into the next one (A3b).</summary>
    public Lab05Tops Tops => new(YMax);

    /// <summary>c, the critical value <c>z_(1-alpha/2)</c> (<see cref="Lab05Theory.CriticalValue"/>).</summary>
    public double CriticalValue => _s.CriticalValue;

    /// <summary>The two critical lines, <c>-c</c> and <c>+c</c>.</summary>
    public (double Lower, double Upper) CriticalValues => (-CriticalValue, CriticalValue);

    /// <summary>The left rejection region on the axis, from <see cref="ZMin"/> to <c>-c</c> (empty when <c>-c</c> is left of the axis).</summary>
    public (double From, double To) LowerRegion => (ZMin, Math.Clamp(-CriticalValue, ZMin, ZMax));

    /// <summary>The right rejection region on the axis, from <c>+c</c> to <see cref="ZMax"/> (empty when <c>+c</c> is right of the axis).</summary>
    public (double From, double To) UpperRegion => (Math.Clamp(CriticalValue, ZMin, ZMax), ZMax);

    /// <summary>Delta, the true curve's centre (<see cref="Lab05Theory.Delta"/>).</summary>
    public double Delta => _s.Delta;

    /// <summary>The latest test's Z, test <c>Prefix - 1</c>; 0 without a latest test.</summary>
    public double LatestZ => _s.LatestZ;

    /// <summary>The latest test's <see cref="Lab05Test.Rejected"/> flag (R3; flag bit 1); false without a latest test.</summary>
    public bool LatestRejected => _s.LatestRejected;

    /// <summary>True when the latest-test triangle is drawn: prefix at least 1, NoData clear, not compact.</summary>
    public bool HasLatest => Prefix > 0 && !NoData && !IsCompact;

    /// <summary>The power axis's minimum, <c>mu0 - 2 sigma</c> unless held.</summary>
    public double MuMin => _s.MuMin;

    /// <summary>The power axis's maximum, <c>mu0 + 2 sigma</c> unless held.</summary>
    public double MuMax => _s.MuMax;

    /// <summary>The power plot's y minimum: 0.</summary>
    public double PowerYMin => 0;

    /// <summary>The power plot's y maximum: 1.</summary>
    public double PowerYMax => 1;

    /// <summary>The axes this model is drawn on.</summary>
    public Lab05Axes Axes => new(ZMin, ZMax, MuMin, MuMax);

    /// <summary>mu0, the hypothesised mean.</summary>
    public double Mu0 => _s.Mu0;

    /// <summary>mu, the true mean.</summary>
    public double Mu => _s.Mu;

    /// <summary>The theory power at mu (<see cref="Lab05Theory.Power"/>): the ring.</summary>
    public double Power => _s.Power;

    /// <summary>The empirical rejection rate over the prefix; 0 at prefix 0 and under NoData.</summary>
    public double RejectionRate => _s.RejectionRate;

    /// <summary>True when the empirical dot is drawn: prefix at least 1, NoData clear, not compact.</summary>
    public bool HasEmpiricalDot => Prefix >= 1 && !NoData && !IsCompact;

    /// <summary>The x of the power markers (ring and dot): mu clamped to the power axis.</summary>
    public double PowerMarkerX => Math.Clamp(Mu, MuMin, MuMax);

    /// <summary>-1 when mu is left of the power axis, 1 when right of it (a chevron at that edge), else 0.</summary>
    public int PowerMarkerBeyond => Mu < MuMin ? -1 : Mu > MuMax ? 1 : 0;

    /// <summary>alpha, the significance level: the power plot's horizontal line.</summary>
    public double Alpha => _s.Alpha;

    /// <summary>The empirical share of complete families with a rejection; 0 while no family is complete.</summary>
    public double FamilyRate => _s.FamilyRate;

    /// <summary>True when the share bar has its empirical fill: at least one complete family, NoData clear, not compact.</summary>
    public bool HasFamilyFill => CompleteBlocks > 0 && !NoData && !IsCompact;

    /// <summary>The theory family share <c>1 - (1 - p)^m</c>: the dashed tick.</summary>
    public double ExpectedFamilyRate => _s.ExpectedFamilyRate;

    /// <summary>p, the theory rate of one test (alpha under H0, else the power): the thin tick.</summary>
    public double ExpectedRejectionRate => _s.ExpectedRejectionRate;

    /// <summary>The thin tick's label: "α" under H0, else "power".</summary>
    public string RateTickLabel(Lab05Text lab05) => lab05.RateTickLabel(IsNullTrue);

    /// <summary>k, the complete families (0 under NoData).</summary>
    public int CompleteBlocks => _s.CompleteBlocks;

    /// <summary>The complete family tiles shown, oldest first: true when the family holds a rejection.</summary>
    public IReadOnlyList<bool> Tiles => _tiles;

    /// <summary>
    /// True when the dashed in-progress tile follows the complete ones: <c>Prefix &gt; k m</c>,
    /// NoData clear, not compact. Its own rejections are never read.
    /// </summary>
    public bool HasTrailingFamily => !NoData && !IsCompact && Prefix > (long)CompleteBlocks * FamilySize;

    /// <summary>
    /// The families caption (DEC-118): R &lt; m names R and m (it wins); no complete family yet
    /// names replicate m; every complete family shown says "{k} families"; else "Last {shown} of
    /// {k} families". Null under NoData and in a compact model.
    /// </summary>
    public string? FamilyNote(Lab05Text lab05)
    {
        if (NoData || IsCompact)
        {
            return null;
        }

        if (Replicates < FamilySize)
        {
            return lab05.NoFamilyPossible(Replicates, FamilySize);
        }

        if (CompleteBlocks == 0)
        {
            return lab05.NoFamilyYet(FamilySize);
        }

        return _tiles.Count == CompleteBlocks
            ? lab05.AllFamilies(CompleteBlocks)
            : lab05.LastFamilies(_tiles.Count, CompleteBlocks);
    }

    /// <summary>The tests left of the Z axis: the histogram's below plus every bin whose Z upper edge is at or left of <see cref="ZMin"/>.</summary>
    public int Below => _s.Below;

    /// <summary>The tests right of the Z axis: the histogram's above plus every bin whose Z lower edge is at or right of <see cref="ZMax"/>.</summary>
    public int Above => _s.Above;

    /// <summary>The tests beyond the Z axis, <see cref="Below"/> + <see cref="Above"/>.</summary>
    public int Beyond => Below + Above;

    /// <summary>True when the counters are drawn: NoData clear, not compact.</summary>
    public bool HasCounters => !NoData && !IsCompact;

    /// <summary>The caption row's "{Beyond} tests beyond the axis" when there are any and the counters are drawn; null otherwise.</summary>
    public string? BeyondCaption(Lab05Text lab05) => HasCounters && Beyond > 0 ? lab05.Beyond(Beyond) : null;

    /// <summary>The 40 bars, left to right: W edges moved by Delta, density heights.</summary>
    public IReadOnlyList<ChartBar> Bars => _bars;

    /// <summary>The H0 density <c>phi(z)</c> at 401 points over the Z axis.</summary>
    public IReadOnlyList<ChartPoint> NullCurve => _nullCurve;

    /// <summary>The true density <c>phi(z - Delta)</c> at the same 401 points.</summary>
    public IReadOnlyList<ChartPoint> TrueCurve => _trueCurve;

    /// <summary>True when the dotted true curve and its label are drawn: H0 false and not compact.</summary>
    public bool HasTrueCurve => !IsNullTrue && !IsCompact;

    /// <summary>The H0 curve's label: "H₀ (true)" when H0 holds, else "H₀".</summary>
    public string NullLabel(Lab05Text lab05) => IsNullTrue ? lab05.NullTrueLabel : Lab05Text.NullLabel;

    /// <summary>The "true μ" label's x: Delta clamped to the Z axis.</summary>
    public double TrueLabelX => Math.Clamp(Delta, ZMin, ZMax);

    /// <summary>
    /// -1 when Delta is left of the Z axis, 1 when right of it (the label sits at that edge with an
    /// outward chevron, spec Q-045, L5a(b)), else 0 - also when |Delta| is past the clamp but inside
    /// the axis, where the true curve and its bars are cut at the edge (L5a(a)).
    /// </summary>
    public int TrueLabelBeyond => TrueLabelBeyondFor(Delta, Axes);

    /// <summary>
    /// The true curve's label: "true μ" (<see cref="Lab05Text.TrueMuLabel"/>), or "true: Δ = {Δ}"
    /// (<see cref="Lab05Text.TrueBeyondLabel"/>) when Delta is beyond the axis (spec Q-045, L5a(b)).
    /// </summary>
    public string TrueLabel(Lab05Text lab05) => TrueLabelBeyond != 0 ? lab05.TrueBeyondLabel(Delta) : lab05.TrueMuLabel;

    /// <summary>
    /// <see cref="TrueLabelBeyond"/> of <paramref name="delta"/> on the Z axis of
    /// <paramref name="axes"/>: -1 left of it, 1 right of it, else 0.
    /// </summary>
    public static int TrueLabelBeyondFor(double delta, Lab05Axes axes) =>
        delta < axes.ZMin ? -1 : delta > axes.ZMax ? 1 : 0;

    /// <summary>The power curve, <c>(mu, PowerAt(mu))</c> at 401 points over the power axis; empty in a compact model.</summary>
    public IReadOnlyList<ChartPoint> PowerCurve => _power;

    /// <summary>
    /// The axes for <paramref name="parameters"/> (DEC-116, DEC-117): Z
    /// <c>[min(0, D) - 4, max(0, D) + 4]</c> with <c>D = clamp(Delta, -8, 8)</c>, and the power
    /// axis <c>[mu0 - 2 sigma, mu0 + 2 sigma]</c>, which depends on neither mu, n nor alpha.
    /// </summary>
    public static Lab05Axes AxesFor(Lab05Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        // Lab05Theory's Delta expression, so the axis follows the drawn curve bit for bit.
        var delta = Math.Sqrt(parameters.Observations) * (parameters.Mu - parameters.Mu0) / parameters.Sigma;
        var clamped = Math.Clamp(delta, -DeltaClamp, DeltaClamp);
        return new Lab05Axes(
            Math.Min(0, clamped) - ZHalfWidth,
            Math.Max(0, clamped) + ZHalfWidth,
            parameters.Mu0 - (PowerSigmas * parameters.Sigma),
            parameters.Mu0 + (PowerSigmas * parameters.Sigma));
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the latest test and the tiles from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab05ChartModel From(
        Lab05Snapshot snapshot,
        Lab05Parameters parameters,
        ILab05Computation computation,
        Lab05Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab05ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), Lab05Tops.None, caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set: the axes, both curves, the critical values and regions, the 40 bars at height
    /// 0, the power curve with its ring, the theory ticks; no tiles, latest test, dot or counters
    /// (T = k = Below = Above = 0), and the caption when <paramref name="caption"/> (the prerender
    /// keeps it; the live stage passes false).
    /// </summary>
    public static Lab05ChartModel NotComputed(
        Lab05Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab05Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        var model = new Lab05ChartModel(reusable: false);
        model.Write(snapshot: null, Lab05Theory.For(parameters), parameters, computation: null, progress, progress,
            axes ?? AxesFor(parameters), Lab05Tops.None, caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab05ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// mu, mu0, sigma or n drag), copying the latest test and the shown tiles from
    /// <paramref name="computation"/> into its reused buffers, the y top held from
    /// <paramref name="tops"/> while the content stays in its band (spec Q-045, A3b; null or
    /// <see cref="Lab05Tops.None"/> fits it afresh; the drawn top is <see cref="Tops"/>). Call it
    /// only in a frame that takes the shown result, while the run is at those inputs. Returns this
    /// model.
    /// </summary>
    public Lab05ChartModel Update(
        Lab05Snapshot snapshot,
        Lab05Parameters parameters,
        ILab05Computation computation,
        Lab05Axes axes,
        Lab05Tops? tops = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix, axes, tops ?? Lab05Tops.None, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab05ChartModel Copy()
    {
        var copy = new Lab05ChartModel(reusable: false) { _s = _s };
        copy._bars.CopyFrom(_bars);
        copy._nullCurve.CopyFrom(_nullCurve);
        copy._trueCurve.CopyFrom(_trueCurve);
        copy._power.CopyFrom(_power);
        copy._tiles.CopyFrom(_tiles);
        copy._ticks.CopyFrom(_ticks);
        return copy;
    }

    /// <summary>The x of a Z value on the histogram's 800-wide viewBox.</summary>
    public double ViewX(double z) => (z - ZMin) / (ZMax - ZMin) * ViewBoxWidth;

    /// <summary>The y of a density on the histogram's 400-high viewBox (0 at the top).</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x of a mean on the power plot's 800-wide viewBox.</summary>
    public double PowerViewX(double mu) => (mu - MuMin) / (MuMax - MuMin) * ViewBoxWidth;

    /// <summary>The y of a probability on the power plot's 400-high viewBox (0 at the top).</summary>
    public double PowerViewY(double p) => SmallPlotViewBoxHeight - ((p - PowerYMin) / (PowerYMax - PowerYMin) * SmallPlotViewBoxHeight);

    /// <summary>The histogram's x ticks, the ones packed at <see cref="StageLayout.TestsTickOffsetIndex"/>: LAB01's round ticks over the Z axis; none in a compact model.</summary>
    public IReadOnlyList<double> XTicks() => _ticks.Items.AsSpan(0, _ticks.Count).ToArray();

    /// <summary>The histogram's y ticks (about 5, above zero), as the stage module draws them.</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The power plot's x ticks, round ticks over the power axis; none in a compact model.</summary>
    public IReadOnlyList<double> PowerXTicks() => HasSmallPlots ? ChartTicks.For(MuMin, MuMax, target: 5) : [];

    /// <summary>The power plot's y ticks: 0, 0.2 .. 1; none in a compact model.</summary>
    public IReadOnlyList<double> PowerYTicks() => HasSmallPlots ? ChartTicks.For(PowerYMin, PowerYMax, target: 5) : [];

    /// <summary>The histogram's x labels (spec Q-045, A1): <see cref="XTicks"/> with both Z ends; none in a compact model.</summary>
    public IReadOnlyList<double> XLabelTicks() => IsCompact ? [] : ChartTicks.WithEnds(XTicks(), ZMin, ZMax);

    /// <summary>The histogram's y labels (A1, A2): <see cref="YTicks"/> with the 0 and <see cref="YMax"/> as ends; none in a compact model.</summary>
    public IReadOnlyList<double> YLabelTicks() => IsCompact ? [] : ChartTicks.WithEnds(YTicks(), 0, YMax);

    /// <summary>The power plot's x labels (A1): <see cref="PowerXTicks"/> with both mu ends; none in a compact model.</summary>
    public IReadOnlyList<double> PowerXLabelTicks() => HasSmallPlots ? ChartTicks.WithEnds(PowerXTicks(), MuMin, MuMax) : [];

    /// <summary>
    /// The curve labels' centres on the histogram's 800-wide viewBox, above their peaks, kept
    /// <paramref name="minGap"/> apart by <see cref="ChartTicks.Spread"/> (the module's
    /// <c>spread</c>, minGap the wider label plus one ColumnGap): the H0 label at 0, then the
    /// "true μ" label at <see cref="TrueLabelX"/> when the true curve is drawn.
    /// </summary>
    public IReadOnlyList<double> CurveLabelViewX(double minGap) =>
        HasTrueCurve
            ? ChartTicks.Spread([ViewX(0), ViewX(TrueLabelX)], ViewBoxWidth, minGap)
            : ChartTicks.Spread([ViewX(0)], ViewBoxWidth, minGap);

    /// <summary>
    /// The model packed per layout v9's tests kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        const int BarStride = StageLayout.TestsBarStride;
        const int PointStride = StageLayout.TestsPointStride;
        var c = _nullCurve.Count;
        var q = _power.Count;
        var t = _tiles.Count;
        var barsOffset = StageLayout.TestsGeometryHeaderLength;
        var curvesOffset = barsOffset + (BarStride * _bars.Count);
        var powerOffset = curvesOffset + (2 * PointStride * c);
        var tilesOffset = powerOffset + (PointStride * q);
        var tickOffset = tilesOffset + t;
        var length = tickOffset + _ticks.Count;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindTests;
        layout[StageLayout.TestsBarCountIndex] = _bars.Count;
        layout[StageLayout.TestsTileCountIndex] = t;
        layout[StageLayout.TestsCompleteBlocksIndex] = CompleteBlocks;
        layout[StageLayout.TestsReplicatesIndex] = Replicates;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.TestsBarsOffsetIndex] = barsOffset;
        layout[StageLayout.TestsCurvesOffsetIndex] = curvesOffset;
        layout[StageLayout.TestsPowerOffsetIndex] = powerOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.TestsTilesOffsetIndex] = tilesOffset;
        layout[StageLayout.TestsPowerPlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.TestsFamiliesPlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.TestsHasCaptionIndex] = HasCaption ? 1 : 0;
        layout[StageLayout.TestsBelowIndex] = Below;
        layout[StageLayout.TestsAboveIndex] = Above;
        layout[StageLayout.TestsTickCountIndex] = _ticks.Count;
        layout[StageLayout.TestsTickOffsetIndex] = tickOffset;
        layout[StageLayout.TestsCurvePointCountIndex] = c;
        layout[StageLayout.TestsPowerPointCountIndex] = q;
        layout[StageLayout.TestsFamilySizeIndex] = FamilySize;
        layout[StageLayout.TestsFlagsIndex] =
            (IsNullTrue ? StageLayout.TestsFlagNullTrue : 0)
            | (LatestRejected ? StageLayout.TestsFlagLatestRejected : 0)
            | (NoData ? StageLayout.TestsFlagNoData : 0);

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.TestsZMinIndex] = ZMin;
        geometry[StageLayout.TestsZMaxIndex] = ZMax;
        geometry[StageLayout.TestsYMinIndex] = YMin;
        geometry[StageLayout.TestsYMaxIndex] = YMax;
        geometry[StageLayout.TestsCriticalValueIndex] = CriticalValue;
        geometry[StageLayout.TestsDeltaIndex] = Delta;
        geometry[StageLayout.TestsLatestZIndex] = LatestZ;
        geometry[StageLayout.TestsPowerXMinIndex] = MuMin;
        geometry[StageLayout.TestsPowerXMaxIndex] = MuMax;
        geometry[StageLayout.TestsPowerYMinIndex] = PowerYMin;
        geometry[StageLayout.TestsPowerYMaxIndex] = PowerYMax;
        geometry[StageLayout.TestsMu0Index] = Mu0;
        geometry[StageLayout.TestsMuIndex] = Mu;
        geometry[StageLayout.TestsPowerIndex] = Power;
        geometry[StageLayout.TestsRejectionRateIndex] = RejectionRate;
        geometry[StageLayout.TestsAlphaIndex] = Alpha;
        geometry[StageLayout.TestsFamilyRateIndex] = FamilyRate;
        geometry[StageLayout.TestsExpectedFamilyRateIndex] = ExpectedFamilyRate;
        geometry[StageLayout.TestsExpectedRejectionRateIndex] = ExpectedRejectionRate;

        var bars = _bars.Items;
        for (var i = 0; i < _bars.Count; i++)
        {
            var at = barsOffset + (BarStride * i);
            geometry[at] = bars[i].X0;
            geometry[at + 1] = bars[i].X1;
            geometry[at + 2] = bars[i].Height;
        }

        WritePoints(_nullCurve, geometry, curvesOffset);
        WritePoints(_trueCurve, geometry, curvesOffset + (PointStride * c));
        WritePoints(_power, geometry, powerOffset);
        var tiles = _tiles.Items;
        for (var i = 0; i < t; i++)
        {
            geometry[tilesOffset + i] = tiles[i] ? 1 : 0;
        }

        _ticks.Items.AsSpan(0, _ticks.Count).CopyTo(geometry.AsSpan(tickOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's tests kind; anything else throws.</summary>
    public static Lab05ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindTests
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.TestsBarCountIndex] != BarCount
            || layout[StageLayout.TestsTileCountIndex] is < 0 or > TileSlots
            || layout[StageLayout.TestsCompleteBlocksIndex] < 0
            || layout[StageLayout.TestsTileCountIndex] > layout[StageLayout.TestsCompleteBlocksIndex]
            || layout[StageLayout.TestsReplicatesIndex] < 1
            || layout[StageLayout.TestsFamilySizeIndex] < 1
            || (long)layout[StageLayout.TestsCompleteBlocksIndex] * layout[StageLayout.TestsFamilySizeIndex] > layout[StageLayout.PrefixIndex]
            || layout[StageLayout.TestsHasCaptionIndex] is not (0 or 1)
            || layout[StageLayout.TestsPowerPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.TestsFamiliesPlotHeightIndex] != layout[StageLayout.TestsPowerPlotHeightIndex]
            || layout[StageLayout.TestsBelowIndex] < 0
            || layout[StageLayout.TestsAboveIndex] < 0
            || layout[StageLayout.TestsTickCountIndex] < 0
            || layout[StageLayout.TestsCurvePointCountIndex] != CurvePointCount
            || layout[StageLayout.TestsPowerPointCountIndex] is not (0 or CurvePointCount)
            || layout[StageLayout.TestsFlagsIndex] is < 0 or > (StageLayout.TestsFlagNullTrue | StageLayout.TestsFlagLatestRejected | StageLayout.TestsFlagNoData))
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        const int BarStride = StageLayout.TestsBarStride;
        const int PointStride = StageLayout.TestsPointStride;
        var c = layout[StageLayout.TestsCurvePointCountIndex];
        var q = layout[StageLayout.TestsPowerPointCountIndex];
        var t = layout[StageLayout.TestsTileCountIndex];
        var tickCount = layout[StageLayout.TestsTickCountIndex];
        var barsOffset = layout[StageLayout.TestsBarsOffsetIndex];
        var curvesOffset = layout[StageLayout.TestsCurvesOffsetIndex];
        var powerOffset = layout[StageLayout.TestsPowerOffsetIndex];
        var tilesOffset = layout[StageLayout.TestsTilesOffsetIndex];
        var tickOffset = layout[StageLayout.TestsTickOffsetIndex];
        var flags = layout[StageLayout.TestsFlagsIndex];
        var compact = layout[StageLayout.TestsPowerPlotHeightIndex] == 0;
        var noData = (flags & StageLayout.TestsFlagNoData) != 0;
        if (barsOffset != StageLayout.TestsGeometryHeaderLength
            || curvesOffset != barsOffset + (BarStride * BarCount)
            || powerOffset != curvesOffset + (2 * PointStride * c)
            || tilesOffset != powerOffset + (PointStride * q)
            || tickOffset != tilesOffset + t
            || geometry.Length != tickOffset + tickCount
            || compact != (q == 0)
            || (compact && (t != 0 || tickCount != 0))
            || (noData && (t != 0
                || layout[StageLayout.TestsCompleteBlocksIndex] != 0
                || layout[StageLayout.TestsBelowIndex] != 0
                || layout[StageLayout.TestsAboveIndex] != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab05ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Replicates = layout[StageLayout.TestsReplicatesIndex],
                FamilySize = layout[StageLayout.TestsFamilySizeIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = layout[StageLayout.PrefixIndex],
                HasCaption = layout[StageLayout.TestsHasCaptionIndex] == 1,
                NoData = noData,
                IsCompact = compact,
                IsNullTrue = (flags & StageLayout.TestsFlagNullTrue) != 0,
                LatestRejected = (flags & StageLayout.TestsFlagLatestRejected) != 0,
                CompleteBlocks = layout[StageLayout.TestsCompleteBlocksIndex],
                Below = layout[StageLayout.TestsBelowIndex],
                Above = layout[StageLayout.TestsAboveIndex],
                ZMin = geometry[StageLayout.TestsZMinIndex],
                ZMax = geometry[StageLayout.TestsZMaxIndex],
                YMax = geometry[StageLayout.TestsYMaxIndex],
                CriticalValue = geometry[StageLayout.TestsCriticalValueIndex],
                Delta = geometry[StageLayout.TestsDeltaIndex],
                LatestZ = geometry[StageLayout.TestsLatestZIndex],
                MuMin = geometry[StageLayout.TestsPowerXMinIndex],
                MuMax = geometry[StageLayout.TestsPowerXMaxIndex],
                Mu0 = geometry[StageLayout.TestsMu0Index],
                Mu = geometry[StageLayout.TestsMuIndex],
                Power = geometry[StageLayout.TestsPowerIndex],
                RejectionRate = geometry[StageLayout.TestsRejectionRateIndex],
                Alpha = geometry[StageLayout.TestsAlphaIndex],
                FamilyRate = geometry[StageLayout.TestsFamilyRateIndex],
                ExpectedFamilyRate = geometry[StageLayout.TestsExpectedFamilyRateIndex],
                ExpectedRejectionRate = geometry[StageLayout.TestsExpectedRejectionRateIndex],
            },
        };

        var bars = model._bars.Resize(BarCount);
        for (var i = 0; i < BarCount; i++)
        {
            var at = barsOffset + (BarStride * i);
            bars[i] = new ChartBar(geometry[at], geometry[at + 1], geometry[at + 2]);
        }

        ReadPoints(geometry, curvesOffset, c, model._nullCurve);
        ReadPoints(geometry, curvesOffset + (PointStride * c), c, model._trueCurve);
        ReadPoints(geometry, powerOffset, q, model._power);
        var tiles = model._tiles.Resize(t);
        for (var i = 0; i < t; i++)
        {
            tiles[i] = geometry[tilesOffset + i] == 1;
        }

        geometry.Slice(tickOffset, tickCount).CopyTo(model._ticks.Resize(tickCount));
        return model;
    }

    // Writes the charts into this model's buffers: snapshot the bars, counters, rates and families
    // (null: the DEC-54 model, NoData), computation the latest test and the tiles, theory and
    // parameters the curves, the power curve and the theory values, axes the ranges, tops the held
    // y top (A3b).
    private void Write(
        Lab05Snapshot? snapshot,
        Lab05Theory theory,
        Lab05Parameters parameters,
        ILab05Computation? computation,
        int progress,
        int prefix,
        Lab05Axes axes,
        Lab05Tops tops,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.ZMin) || !double.IsFinite(axes.ZMax) || !(axes.ZMax > axes.ZMin)
            || !double.IsFinite(axes.MuMin) || !double.IsFinite(axes.MuMax) || !(axes.MuMax > axes.MuMin))
        {
            throw new ArgumentException("The axes must be finite with each Max above its Min.", nameof(axes));
        }

        var noData = snapshot is null;
        _s = new Scalars
        {
            Replicates = parameters.Replicates,
            FamilySize = parameters.FamilySize,
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            IsCompact = compact,
            IsNullTrue = theory.IsNullTrue,
            ZMin = axes.ZMin,
            ZMax = axes.ZMax,
            CriticalValue = theory.CriticalValue,
            Delta = theory.Delta,
            MuMin = axes.MuMin,
            MuMax = axes.MuMax,
            Mu0 = parameters.Mu0,
            Mu = parameters.Mu,
            Power = theory.Power,
            Alpha = theory.Alpha,
            ExpectedFamilyRate = theory.ExpectedFamilyRate,
            ExpectedRejectionRate = theory.ExpectedRejectionRate,
            CompleteBlocks = snapshot?.CompleteBlocks ?? 0,
            RejectionRate = snapshot is { RejectionRate.IsDefined: true } ? snapshot.RejectionRate.Value : 0,
            FamilyRate = snapshot is { FamilyRate.IsDefined: true } ? snapshot.FamilyRate.Value : 0,
        };

        var barMax = WriteBars(snapshot?.Histogram);
        _s.YMax = ChartTicks.HeldMax(tops.YMax, Math.Max(barMax, InverseRootTwoPi));
        WriteLatest(computation, compact);
        WriteTiles(computation, compact);
        WriteCurves();
        WritePower(theory, parameters, compact);
        WriteTicks(compact);
    }

    // The 40 bars on W edges moved by Delta (R4) and the counters; returns the tallest bar.
    private double WriteBars(ContinuousHistogram? histogram)
    {
        var delta = Delta;
        var bars = _bars.Resize(BarCount);
        if (histogram is null || histogram.Total == 0)
        {
            // No data: every bar at height 0 on its W edges + Delta (LAB03's rule), so a morph
            // from here keeps its shape and nothing divides by a zero total.
            var edges = histogram ?? EmptyBins;
            for (var i = 0; i < BarCount; i++)
            {
                bars[i] = new ChartBar(delta + edges.Edge(i), delta + edges.Edge(i + 1), 0);
            }

            _s.Below = (int)(histogram?.Below ?? 0);
            _s.Above = (int)(histogram?.Above ?? 0);
            return 0;
        }

        var counts = histogram.Counts;
        if (counts.Length != BarCount)
        {
            throw new ArgumentException($"A LAB05 histogram has {BarCount} bins.", nameof(histogram));
        }

        var total = (double)histogram.Total;
        var below = histogram.Below;
        var above = histogram.Above;
        var barMax = 0.0;
        for (var i = 0; i < BarCount; i++)
        {
            var w0 = histogram.Edge(i);
            var w1 = histogram.Edge(i + 1);
            var bar = new ChartBar(delta + w0, delta + w1, counts[i] / (total * (w1 - w0)));
            bars[i] = bar;
            barMax = Math.Max(barMax, bar.Height);

            // A bin wholly outside the axis counts beyond it; a bar partly inside is drawn clipped.
            if (bar.X1 <= ZMin)
            {
                below += counts[i];
            }
            else if (bar.X0 >= ZMax)
            {
                above += counts[i];
            }
        }

        _s.Below = (int)below;
        _s.Above = (int)above;
        return barMax;
    }

    // Test(Prefix - 1), read once per build: its Z and its Rejected flag (R3).
    private void WriteLatest(ILab05Computation? computation, bool compact)
    {
        if (computation is null || compact || Prefix == 0)
        {
            _s.LatestZ = 0;
            _s.LatestRejected = false;
            return;
        }

        var latest = computation.Test(Prefix - 1);
        _s.LatestZ = latest.Z;
        _s.LatestRejected = latest.Rejected;
    }

    // The 100-slot rule (DEC-118): the last min(k, 100) complete families, or min(k, 99) when a
    // family is in progress so the dashed tile takes the slot after the newest; oldest first.
    private void WriteTiles(ILab05Computation? computation, bool compact)
    {
        var k = CompleteBlocks;
        if (computation is null || compact || k == 0)
        {
            _tiles.Resize(0);
            return;
        }

        var shown = Math.Min(k, HasTrailingFamily ? TileSlots - 1 : TileSlots);
        var tiles = _tiles.Resize(shown);
        var first = k - shown;
        for (var i = 0; i < shown; i++)
        {
            tiles[i] = computation.FamilyHasRejection(first + i);
        }
    }

    // phi(z) and phi(z - Delta) at CurvePointCount points over the Z axis; kept while the axis and
    // Delta stay.
    private void WriteCurves()
    {
        if (_reusable && _curvesValid && _curvesZMin.Equals(ZMin) && _curvesZMax.Equals(ZMax) && _curvesDelta.Equals(Delta))
        {
            return;
        }

        var nullCurve = _nullCurve.Resize(CurvePointCount);
        var trueCurve = _trueCurve.Resize(CurvePointCount);
        var steps = CurvePointCount - 1;
        var delta = Delta;
        for (var j = 0; j <= steps; j++)
        {
            var z = j == steps ? ZMax : ZMin + ((ZMax - ZMin) * j / steps);
            var shifted = z - delta;
            nullCurve[j] = new ChartPoint(z, InverseRootTwoPi * Math.Exp(-0.5 * z * z));
            trueCurve[j] = new ChartPoint(z, InverseRootTwoPi * Math.Exp(-0.5 * shifted * shifted));
        }

        _curvesValid = true;
        _curvesZMin = ZMin;
        _curvesZMax = ZMax;
        _curvesDelta = delta;
    }

    // PowerAt at CurvePointCount points over the power axis (DEC-117); kept while mu0, sigma, n,
    // alpha and the axis stay, so an n or alpha change recomputes the curve but never moves its axis.
    private void WritePower(Lab05Theory theory, Lab05Parameters parameters, bool compact)
    {
        if (compact)
        {
            _power.Resize(0);
            _powerValid = false;
            return;
        }

        if (_reusable
            && _powerValid
            && _powerMu0.Equals(parameters.Mu0)
            && _powerSigma.Equals(parameters.Sigma)
            && _powerObservations == parameters.Observations
            && _powerAlpha.Equals(parameters.Alpha)
            && _powerMuMin.Equals(MuMin)
            && _powerMuMax.Equals(MuMax))
        {
            return;
        }

        var power = _power.Resize(CurvePointCount);
        var steps = CurvePointCount - 1;
        for (var q = 0; q <= steps; q++)
        {
            var mu = q == steps ? MuMax : MuMin + ((MuMax - MuMin) * q / steps);
            power[q] = new ChartPoint(mu, theory.PowerAt(mu));
        }

        _powerValid = true;
        _powerMu0 = parameters.Mu0;
        _powerSigma = parameters.Sigma;
        _powerObservations = parameters.Observations;
        _powerAlpha = parameters.Alpha;
        _powerMuMin = MuMin;
        _powerMuMax = MuMax;
    }

    private void WriteTicks(bool compact)
    {
        if (compact)
        {
            _ticks.Resize(0);
            _ticksValid = false;
            return;
        }

        if (_reusable && _ticksValid && _ticksZMin.Equals(ZMin) && _ticksZMax.Equals(ZMax))
        {
            return;
        }

        var round = ChartTicks.For(ZMin, ZMax, target: ZTickTarget);
        var ticks = _ticks.Resize(round.Count);
        for (var t = 0; t < round.Count; t++)
        {
            ticks[t] = round[t];
        }

        _ticksValid = true;
        _ticksZMin = ZMin;
        _ticksZMax = ZMax;
    }

    private static void WritePoints(ViewList<ChartPoint> points, double[] geometry, int offset)
    {
        var items = points.Items;
        for (var j = 0; j < points.Count; j++)
        {
            var at = offset + (StageLayout.TestsPointStride * j);
            geometry[at] = items[j].X;
            geometry[at + 1] = items[j].Y;
        }
    }

    private static void ReadPoints(ReadOnlySpan<double> geometry, int offset, int count, ViewList<ChartPoint> into)
    {
        var points = into.Resize(count);
        for (var j = 0; j < count; j++)
        {
            var at = offset + (StageLayout.TestsPointStride * j);
            points[j] = new ChartPoint(geometry[at], geometry[at + 1]);
        }
    }

    // Every scalar of the model, so a copy and an unpack take them in one assignment.
    private struct Scalars
    {
        public int Replicates;
        public int FamilySize;
        public int Progress;
        public int Prefix;
        public bool HasCaption;
        public bool NoData;
        public bool IsCompact;
        public bool IsNullTrue;
        public bool LatestRejected;
        public int CompleteBlocks;
        public int Below;
        public int Above;
        public double ZMin;
        public double ZMax;
        public double YMax;
        public double CriticalValue;
        public double Delta;
        public double LatestZ;
        public double MuMin;
        public double MuMax;
        public double Mu0;
        public double Mu;
        public double Power;
        public double RejectionRate;
        public double Alpha;
        public double FamilyRate;
        public double ExpectedFamilyRate;
        public double ExpectedRejectionRate;
    }

    // The first Count items of a buffer that grows and is reused, read-only to the outside.
    private sealed class ViewList<T> : IReadOnlyList<T>
    {
        public T[] Items { get; private set; } = [];

        public int Count { get; private set; }

        public T this[int index] =>
            (uint)index < (uint)Count ? Items[index] : throw new ArgumentOutOfRangeException(nameof(index));

        // Count items, growing the buffer when it is too small; returns the buffer.
        public T[] Resize(int count)
        {
            if (Items.Length < count)
            {
                Items = new T[Math.Max(count, Items.Length * 2)];
            }

            Count = count;
            return Items;
        }

        // An exact-length copy of other's items.
        public void CopyFrom(ViewList<T> other)
        {
            Items = other.Items.AsSpan(0, other.Count).ToArray();
            Count = other.Count;
        }

        public IEnumerator<T> GetEnumerator()
        {
            for (var i = 0; i < Count; i++)
            {
                yield return Items[i];
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
