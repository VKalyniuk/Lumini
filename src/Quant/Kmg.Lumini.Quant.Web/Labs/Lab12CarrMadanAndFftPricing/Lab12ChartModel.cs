using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The axes LAB12's charts are drawn on (spec Q-040, *The per-lab contract*, rule 3): the strike
/// window <c>[StrikeMin, StrikeMax] = [0.5 S0, 2 S0]</c> of the price and error charts, the price
/// chart's y maximum <c>PriceMax = 1.1 x CallPrice(0.5 S0)</c> (DEC-73's headroom on the window's
/// largest analytic price) and the integrand chart's x maximum <c>IntegrandXMax</c>; from the
/// parameters only (<see cref="Lab12ChartModel.AxesFor"/>), so a model drag holds them.
/// </summary>
public readonly record struct Lab12Axes(double StrikeMin, double StrikeMax, double PriceMax, double IntegrandXMax);

/// <summary>How the price chart draws a node (spec Q-040, *The price chart*).</summary>
public enum Lab12NodeMark
{
    /// <summary>Not drawn: no price, or a strike off the x axis (clipped, not counted).</summary>
    None = 0,

    /// <summary>A dot; a price in <c>[-1e-3 PriceMax, 0)</c> is drawn at 0.</summary>
    Dot = 1,

    /// <summary>A triangle on the top edge: priced above PriceMax.</summary>
    Above = 2,

    /// <summary>A triangle on the bottom edge: priced below <c>-1e-3 PriceMax</c>.</summary>
    Below = 3,
}

/// <summary>
/// LAB12's charts in data units (spec Q-040, *The price chart*, *The error chart*, *The integrand
/// chart*, *Stage module: layout v14 and the Fourier kind*): from a <see cref="Lab12Snapshot"/> (or
/// the parameters alone, the model with NoData) to the drawn grid nodes - every node of the strike
/// window when at most 241, else the even-stride subset through node N/2 - with their FFT prices
/// and absolute errors, the analytic price and the interpolated error at 241 strikes even over the
/// window, the seven Monte Carlo marks with their 1.96 SE half widths and standard errors, the
/// integrand at K* over the integrand axis and its quadrature nodes, the counters and the flags;
/// packed into the two arrays of <c>draw</c> (layout v14, <see cref="StageLayout.KindFourier"/>)
/// and read back by <see cref="Unpack"/>. The same model draws the SVG prerender through its
/// projection (<see cref="PriceViewX"/> and the other <c>View</c> methods), which mirrors the
/// module's.
/// </summary>
/// <remarks>
/// <para><b>Axes</b> (rule 3): x and the price y from the parameters (<see cref="AxesFor"/>),
/// held during a model drag; the error y and the integrand y follow the data. Strikes are always
/// the current window's; a strike beyond the held x axis is clipped, never counted.</para>
/// <para><b>Owned values.</b> The model writes its blocks into one geometry buffer of its own,
/// reused by every <see cref="Update"/> and <see cref="Pack"/>; neither allocates.</para>
/// </remarks>
public sealed class Lab12ChartModel : ILabChartModel
{
    /// <summary>The headroom above the largest drawn value (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the price chart's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the error and integrand charts' viewBoxes, relative to their width (layout [16]).</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>
    /// The error and integrand plots' least height in rem (fourier.js SmallPlotMinRem, as LAB11's
    /// heatmap): on a phone a plot half as tall as wide is shorter than the integrand's y title, so
    /// the plot is stretched to it (review round 1, D5).
    /// </summary>
    public const double SmallPlotMinRem = 8;

    /// <summary>The most grid nodes drawn; above it the stride subset (DEC-150).</summary>
    public const int MaxDrawnNodeCount = Lab12Text.DrawnNodeLimit;

    /// <summary><c>A</c>, the analytic curve's strikes, even over the strike window.</summary>
    public const int CurvePointCount = 241;

    /// <summary>The Monte Carlo marks, one per reference strike.</summary>
    public const int McMarkCount = Lab12.McStrikeCount;

    /// <summary><c>I</c>, the integrand's values over <c>[0, IntegrandXMax]</c>.</summary>
    public const int IntegrandPointCount = StageLayout.FourierIntegrandPointCount;

    /// <summary>The most quadrature nodes drawn; above it none (so a coarse eta shows).</summary>
    public const int MaxQuadratureNodeCount = 400;

    /// <summary>The error chart's floor (Q-003's absolute tolerance): an error at or below it is drawn on it.</summary>
    public const double ErrorFloor = 1e-12;

    /// <summary>A node priced below this share of PriceMax under 0 is off the chart; one above it is drawn at 0.</summary>
    public const double OffChartShare = 1e-3;

    /// <summary>The Monte Carlo price bar's half width in standard errors (95 %).</summary>
    public const double HalfWidthFactor = 1.96;

    /// <summary>A viewBox coordinate is clamped to this far past its plot (lab-stage/core.js MaxOverflow).</summary>
    public const double MaxOverflow = 1e5;

    // The geometry's first block, and its capacity: every block at its largest.
    private const int NodesOffset = StageLayout.FourierGeometryHeaderLength;
    private const int GeometryCapacity = NodesOffset
        + (StageLayout.FourierNodeStride * MaxDrawnNodeCount)
        + (StageLayout.FourierCurveStride * CurvePointCount)
        + (StageLayout.FourierMcStride * McMarkCount)
        + IntegrandPointCount
        + MaxQuadratureNodeCount;

    // The flags of layout [23], every bit.
    private const int AllFlags = StageLayout.FourierFlagNoData | StageLayout.FourierFlagProvisional
        | StageLayout.FourierFlagTruncationBeyondAxis | StageLayout.FourierFlagNodesThinned | StageLayout.FourierFlagHasCaption;

    // A quotient within this of a whole number is that number.
    private const double Tolerance = 1e-9;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _geometry = new double[GeometryCapacity];
    private Scalars _s;

    private Lab12ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>The progress shown, the paths (pinned).</summary>
    public int Progress => _s.Progress;

    /// <summary>The Monte Carlo paths the marks are taken over.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> when the Monte Carlo marks are taken over fewer paths than <see cref="Progress"/> (flag bit 1).</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for the model with no Monte Carlo yet (the DEC-54 model, flag bit 0): no marks on either chart.</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> for the catalogue card: the analytic curve and the nodes only (layout [16] 0).</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>Both small plots' height in viewBox units, <see cref="SmallPlotViewBoxHeight"/>; 0 in compact mode.</summary>
    public int SmallPlotHeight => IsCompact ? 0 : SmallPlotViewBoxHeight;

    /// <summary>The grid exponent n (N = 2^n), the grid's identity for a morph.</summary>
    public int GridExponent => _s.GridExponent;

    /// <summary><c>D</c>, the grid nodes drawn.</summary>
    public int DrawnNodeCount => _s.DrawnNodeCount;

    /// <summary>Every grid node in the strike window <c>[0.5 S0, 2 S0]</c>.</summary>
    public int WindowNodeCount => _s.WindowNodeCount;

    /// <summary>The Monte Carlo marks: 7, or 0 under <see cref="NoData"/>.</summary>
    public int McCount => NoData ? 0 : McMarkCount;

    /// <summary><c>Q</c>, the quadrature nodes <c>v_j = j eta</c> inside the integrand axis; 0 when above 400.</summary>
    public int QuadratureNodeCount => _s.QuadratureNodeCount;

    /// <summary>The drawn nodes priced above PriceMax or below <c>-1e-3 PriceMax</c> (layout [17]).</summary>
    public int NodesOffChart => _s.NodesOffChart;

    /// <summary>The drawn nodes' errors at or below <see cref="ErrorFloor"/> (layout [18]).</summary>
    public int ErrorsBelowFloor => _s.ErrorsBelowFloor;

    /// <summary><c>true</c> when more than 241 nodes lie in the window, so the stride subset is drawn (flag bit 3).</summary>
    public bool NodesThinned => WindowNodeCount > MaxDrawnNodeCount;

    /// <summary><c>true</c> when the truncation point N eta lies beyond the integrand axis (flag bit 2).</summary>
    public bool TruncationBeyondAxis => _s.TruncationPoint > _s.IntegrandXMax;

    /// <summary><c>true</c> when the caption row carries the DEC-54 caption (flag bit 4).</summary>
    public bool HasCaption => NoData;

    /// <summary>The price chart's caption row: its captions joined with a middle dot; null for none.</summary>
    public string? Caption(LabText text, Lab12Text lab12)
    {
        ArgumentNullException.ThrowIfNull(text);
        var captions = new List<string>(3);
        if (NodesThinned)
        {
            captions.Add(lab12.NodeSubsetCaption(DrawnNodeCount, WindowNodeCount));
        }

        if (NodesOffChart > 0)
        {
            captions.Add(lab12.OffChartCaption(NodesOffChart));
        }

        if (HasCaption)
        {
            captions.Add(text.AboveLevelCaption);
        }

        return captions.Count == 0 ? null : string.Join(Lab12Text.CaptionSeparator, captions);
    }

    /// <summary>The error chart's floor caption; null when no drawn error lies at or below the floor.</summary>
    public string? FloorCaption(Lab12Text lab12) => lab12.FloorCaption(ErrorsBelowFloor);

    /// <summary>The strike axis's lower end.</summary>
    public double StrikeMin => _s.StrikeMin;

    /// <summary>The strike axis's upper end.</summary>
    public double StrikeMax => _s.StrikeMax;

    /// <summary>The price axis's upper end (its lower end is 0).</summary>
    public double PriceMax => _s.PriceMax;

    /// <summary>The error axis's lower end, a value: <see cref="ErrorFloor"/>.</summary>
    public double ErrorYMin => _s.ErrorYMin;

    /// <summary>The error axis's upper end, a value: the decade above the largest drawn error.</summary>
    public double ErrorYMax => _s.ErrorYMax;

    /// <summary>The integrand axis's upper end (its lower end is 0).</summary>
    public double IntegrandXMax => _s.IntegrandXMax;

    /// <summary>The integrand chart's y axis's lower end.</summary>
    public double IntegrandYMin => _s.IntegrandYMin;

    /// <summary>The integrand chart's y axis's upper end.</summary>
    public double IntegrandYMax => _s.IntegrandYMax;

    /// <summary>The truncation point N eta.</summary>
    public double TruncationPoint => _s.TruncationPoint;

    /// <summary>K*, the integrand's strike, where the price chart's marker stands.</summary>
    public double IntegrandStrike => _s.IntegrandStrike;

    /// <summary>The spot S0, which places the accuracy window <c>[0.7 S0, 1.4 S0]</c>.</summary>
    public double Spot => _s.Spot;

    /// <summary>The frequency step eta: quadrature node j sits at <c>v = j eta</c>.</summary>
    public double FrequencyStep => _s.FrequencyStep;

    /// <summary>
    /// The axes for <paramref name="parameters"/>: the strike window <c>[0.5 S0, 2 S0]</c>, the price
    /// maximum <c>1.1 x CallPrice(0.5 S0)</c> and the integrand's x maximum
    /// <c>1.1 x min(N eta, DecayPoint)</c>, always finite: at sigma = 0 the decay point is infinite
    /// and the truncation point bounds the axis.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab12Axes AxesFor(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab12Theory.For(parameters);
        var (low, high) = theory.Window;
        var truncation = parameters.GridSize * parameters.FrequencyStep;
        return new Lab12Axes(
            low, high, Headroom * theory.CallPrice(low), Headroom * Math.Min(truncation, theory.DecayPoint));
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/> shown per <paramref name="parameters"/> (its
    /// K*) on <paramref name="axes"/>, or <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab12ChartModel From(Lab12Snapshot snapshot, Lab12Parameters parameters, Lab12Axes? axes = null, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab12ChartModel(reusable: false);
        model.Write(snapshot.Strip, snapshot.Theory, parameters, axes ?? AxesFor(parameters), snapshot, compact);
        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> with no Monte Carlo yet (NoData, the DEC-54 model):
    /// the strip, the analytic curve, the errors and the integrand, all deterministic; no Monte Carlo
    /// marks, the above-level caption, the progress and prefix at the paths and no tag.
    /// </summary>
    public static Lab12ChartModel NotComputed(Lab12Parameters parameters, Lab12Axes? axes = null, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab12ChartModel(reusable: false);
        model.Write(Lab12Strip.For(parameters), Lab12Theory.For(parameters), parameters, axes ?? AxesFor(parameters), snapshot: null, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab12ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag). Returns this model; it allocates nothing.
    /// </summary>
    public Lab12ChartModel Update(Lab12Snapshot snapshot, Lab12Parameters parameters, Lab12Axes axes, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot.Strip, snapshot.Theory, parameters, axes, snapshot, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab12ChartModel Copy()
    {
        var copy = new Lab12ChartModel(reusable: false) { _s = _s };
        Array.Copy(_geometry, copy._geometry, GeometryLength);
        return copy;
    }

    /// <summary>Drawn node <paramref name="d"/>'s strike.</summary>
    public double NodeStrike(int d) => _geometry[NodeAt(d)];

    /// <summary>Drawn node <paramref name="d"/>'s FFT price; <c>NaN</c> when it has none (a gap).</summary>
    public double NodePrice(int d) => _geometry[NodeAt(d) + 1];

    /// <summary>Drawn node <paramref name="d"/>'s absolute error against the analytic price; <c>NaN</c> when it has no price.</summary>
    public double NodeError(int d) => _geometry[NodeAt(d) + 2];

    /// <summary>Curve point <paramref name="a"/>'s strike, <c>0.5 S0 + a (1.5 S0) / 240</c>.</summary>
    public double CurveStrike(int a) => _geometry[CurveAt(a)];

    /// <summary>Curve point <paramref name="a"/>'s analytic call price.</summary>
    public double CurvePrice(int a) => _geometry[CurveAt(a) + 1];

    /// <summary>Curve point <paramref name="a"/>'s interpolated error <c>|PriceAt(K) - CallPrice(K)|</c>; <c>NaN</c> where undefined (a gap).</summary>
    public double CurveError(int a) => _geometry[CurveAt(a) + 2];

    /// <summary>Monte Carlo mark <paramref name="m"/>'s strike, <c>S0 2^((m - 3) / 3)</c>.</summary>
    public double McStrike(int m) => _geometry[McAt(m)];

    /// <summary>Monte Carlo mark <paramref name="m"/>'s price; <c>NaN</c> when undefined.</summary>
    public double McPrice(int m) => _geometry[McAt(m) + 1];

    /// <summary>Monte Carlo mark <paramref name="m"/>'s bar half width on the price chart, <c>1.96 SE</c>; <c>NaN</c> when undefined.</summary>
    public double McHalfWidth(int m) => _geometry[McAt(m) + 2];

    /// <summary>Monte Carlo mark <paramref name="m"/>'s standard error, its diamond on the error chart; <c>NaN</c> when undefined.</summary>
    public double McStandardError(int m) => _geometry[McAt(m) + 3];

    /// <summary>The frequency of integrand point <paramref name="i"/>, <c>i IntegrandXMax / 480</c>.</summary>
    public double IntegrandV(int i)
    {
        CheckIndex(i, IntegrandPointCount);
        return i * IntegrandXMax / (IntegrandPointCount - 1);
    }

    /// <summary>The integrand at <see cref="IntegrandV"/> of <paramref name="i"/>.</summary>
    public double Integrand(int i)
    {
        CheckIndex(i, IntegrandPointCount);
        return _geometry[IntegrandOffset + i];
    }

    /// <summary>The integrand at the quadrature node <c>v_j = j eta</c>.</summary>
    public double Quadrature(int j)
    {
        CheckIndex(j, QuadratureNodeCount);
        return _geometry[QuadratureOffset + j];
    }

    // The projection the module draws with (lab-stage/core.js clampedMap and clampView, kinds/
    // fourier.js drawError's map), in viewBox units of a plot 800 wide: the SVG stand-in shares it.

    /// <summary>A viewBox coordinate kept within <see cref="MaxOverflow"/> of its plot of <paramref name="size"/> (core.js clampView).</summary>
    public static double ClampView(double value, double size) => Math.Min(Math.Max(value, -MaxOverflow), size + MaxOverflow);

    /// <summary>The viewBox x of <paramref name="strike"/> on the price and error charts.</summary>
    public double PriceViewX(double strike) =>
        ClampView((strike - StrikeMin) / (StrikeMax - StrikeMin) * ViewBoxWidth, ViewBoxWidth);

    /// <summary>The viewBox y of <paramref name="price"/> on the price chart, over <c>[0, PriceMax]</c>.</summary>
    public double PriceViewY(double price) =>
        ClampView(ViewBoxHeight - (price / PriceMax * ViewBoxHeight), ViewBoxHeight);

    /// <summary>
    /// The viewBox y of <paramref name="error"/> on the error chart's log axis over
    /// <c>[ErrorYMin, ErrorYMax]</c>; an error at or below <see cref="ErrorFloor"/> sits on it.
    /// </summary>
    public double ErrorViewY(double error)
    {
        const double Height = SmallPlotViewBoxHeight;
        var logMin = Math.Log10(ErrorYMin);
        var logSpan = Math.Log10(ErrorYMax) - logMin;
        return ClampView(Height - ((Math.Log10(Math.Max(error, ErrorFloor)) - logMin) / logSpan * Height), Height);
    }

    /// <summary>The viewBox x of frequency <paramref name="v"/> on the integrand chart, over <c>[0, IntegrandXMax]</c>.</summary>
    public double IntegrandViewX(double v) => ClampView(v / IntegrandXMax * ViewBoxWidth, ViewBoxWidth);

    /// <summary>The viewBox y of <paramref name="value"/> on the integrand chart.</summary>
    public double IntegrandViewY(double value)
    {
        const double Height = SmallPlotViewBoxHeight;
        return ClampView(Height - ((value - IntegrandYMin) / (IntegrandYMax - IntegrandYMin) * Height), Height);
    }

    /// <summary>
    /// How the price chart draws a node at <paramref name="strike"/> priced <paramref name="price"/>:
    /// not at all without a price or off the x axis; a triangle on the edge above PriceMax or below
    /// <c>-1e-3 PriceMax</c>; else a dot, at 0 for a price in <c>[-1e-3 PriceMax, 0)</c>
    /// (<see cref="NodeDotPrice"/>).
    /// </summary>
    public Lab12NodeMark NodeMark(double strike, double price)
    {
        if (!double.IsFinite(strike) || !double.IsFinite(price) || strike < StrikeMin || strike > StrikeMax)
        {
            return Lab12NodeMark.None;
        }

        if (price > PriceMax)
        {
            return Lab12NodeMark.Above;
        }

        return price < -OffChartShare * PriceMax ? Lab12NodeMark.Below : Lab12NodeMark.Dot;
    }

    /// <summary>The price a node's dot is drawn at: <paramref name="price"/>, or 0 for a rounding-negative one.</summary>
    public static double NodeDotPrice(double price) => Math.Max(price, 0);

    /// <summary>The error chart's y ticks: every decade in <c>[ErrorYMin, ErrorYMax]</c> (core.js decades).</summary>
    public IReadOnlyList<double> ErrorTicks() => Decades(ErrorYMin, ErrorYMax);

    /// <summary>The powers of ten in <c>[min, max]</c>, ascending (core.js decades); none unless <c>0 &lt; min &lt; max</c>.</summary>
    public static IReadOnlyList<double> Decades(double min, double max)
    {
        if (!(min > 0) || !(max > min))
        {
            return [];
        }

        var first = (int)Math.Ceiling(Math.Log10(min) - Tolerance);
        var last = (int)Math.Floor(Math.Log10(max) + Tolerance);
        var values = new List<double>(last - first + 1);
        for (var e = first; e <= last; e++)
        {
            values.Add(Math.Pow(10, e));
        }

        return values;
    }

    /// <summary>A decade's label (fourier.js decadeLabel): "10" with a superscript exponent, 1 and 10 as they are.</summary>
    public static string DecadeLabel(double value)
    {
        const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";
        var exponent = (int)Math.Round(Math.Log10(value));
        if (exponent == 0)
        {
            return "1";
        }

        if (exponent == 1)
        {
            return "10";
        }

        var digits = Math.Abs(exponent).ToString(CultureInfo.InvariantCulture).Select(digit => SuperscriptDigits[digit - '0']);
        return "10" + (exponent < 0 ? "⁻" : string.Empty) + string.Concat(digits);
    }

    /// <summary>
    /// The model packed per layout v14's Fourier kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindFourier;
        layout[StageLayout.FourierDrawnNodeCountIndex] = DrawnNodeCount;
        layout[StageLayout.FourierMcCountIndex] = McCount;
        layout[StageLayout.FourierCurvePointCountIndex] = CurvePointCount;
        layout[StageLayout.FourierGridExponentIndex] = GridExponent;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.FourierQuadratureNodeCountIndex] = QuadratureNodeCount;
        layout[StageLayout.FourierWindowNodeCountIndex] = WindowNodeCount;
        layout[StageLayout.FourierNodesOffsetIndex] = NodesOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.FourierCurveOffsetIndex] = CurveOffset;
        layout[StageLayout.FourierMcOffsetIndex] = McOffset;
        layout[StageLayout.FourierIntegrandOffsetIndex] = IntegrandOffset;
        layout[StageLayout.FourierQuadratureOffsetIndex] = QuadratureOffset;
        layout[StageLayout.FourierSmallPlotHeightIndex] = SmallPlotHeight;
        layout[StageLayout.FourierNodesOffChartIndex] = NodesOffChart;
        layout[StageLayout.FourierErrorsBelowFloorIndex] = ErrorsBelowFloor;
        layout[StageLayout.FourierFlagsIndex] = Flags;

        var geometry = _geometry;
        geometry[StageLayout.FourierStrikeMinIndex] = StrikeMin;
        geometry[StageLayout.FourierStrikeMaxIndex] = StrikeMax;
        geometry[StageLayout.FourierPriceMaxIndex] = PriceMax;
        geometry[StageLayout.FourierErrorYMinIndex] = ErrorYMin;
        geometry[StageLayout.FourierErrorYMaxIndex] = ErrorYMax;
        geometry[StageLayout.FourierIntegrandXMaxIndex] = IntegrandXMax;
        geometry[StageLayout.FourierIntegrandYMinIndex] = IntegrandYMin;
        geometry[StageLayout.FourierIntegrandYMaxIndex] = IntegrandYMax;
        geometry[StageLayout.FourierTruncationPointIndex] = TruncationPoint;
        geometry[StageLayout.FourierIntegrandStrikeIndex] = IntegrandStrike;
        geometry[StageLayout.FourierSpotIndex] = Spot;
        geometry[StageLayout.FourierErrorFloorIndex] = ErrorFloor;
        geometry[StageLayout.FourierFrequencyStepIndex] = FrequencyStep;
        return new Lab01PackedChart(geometry.AsSpan(0, GeometryLength), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v14's Fourier kind; anything else throws.</summary>
    public static Lab12ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindFourier
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.ProgressIndex] < 0
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.FourierDrawnNodeCountIndex] is < 0 or > MaxDrawnNodeCount
            || layout[StageLayout.FourierCurvePointCountIndex] != CurvePointCount
            || layout[StageLayout.FourierGridExponentIndex] is < 1 or > 30
            || layout[StageLayout.FourierQuadratureNodeCountIndex] is < 0 or > MaxQuadratureNodeCount
            || layout[StageLayout.FourierWindowNodeCountIndex] < layout[StageLayout.FourierDrawnNodeCountIndex]
            || layout[StageLayout.FourierSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.FourierNodesOffChartIndex] is < 0
            || layout[StageLayout.FourierNodesOffChartIndex] > layout[StageLayout.FourierDrawnNodeCountIndex]
            || layout[StageLayout.FourierErrorsBelowFloorIndex] is < 0
            || layout[StageLayout.FourierErrorsBelowFloorIndex] > layout[StageLayout.FourierDrawnNodeCountIndex]
            || layout[StageLayout.FourierFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var flags = layout[StageLayout.FourierFlagsIndex];
        var noData = (flags & StageLayout.FourierFlagNoData) != 0;
        var s = new Scalars
        {
            Progress = layout[StageLayout.ProgressIndex],
            Prefix = layout[StageLayout.PrefixIndex],
            NoData = noData,
            IsCompact = layout[StageLayout.FourierSmallPlotHeightIndex] == 0,
            GridExponent = layout[StageLayout.FourierGridExponentIndex],
            DrawnNodeCount = layout[StageLayout.FourierDrawnNodeCountIndex],
            WindowNodeCount = layout[StageLayout.FourierWindowNodeCountIndex],
            QuadratureNodeCount = layout[StageLayout.FourierQuadratureNodeCountIndex],
            NodesOffChart = layout[StageLayout.FourierNodesOffChartIndex],
            ErrorsBelowFloor = layout[StageLayout.FourierErrorsBelowFloorIndex],
        };
        var model = new Lab12ChartModel(reusable: false) { _s = s };
        if (geometry.Length < NodesOffset
            || layout[StageLayout.FourierMcCountIndex] != model.McCount
            || layout[StageLayout.FourierNodesOffsetIndex] != NodesOffset
            || layout[StageLayout.FourierCurveOffsetIndex] != model.CurveOffset
            || layout[StageLayout.FourierMcOffsetIndex] != model.McOffset
            || layout[StageLayout.FourierIntegrandOffsetIndex] != model.IntegrandOffset
            || layout[StageLayout.FourierQuadratureOffsetIndex] != model.QuadratureOffset
            || geometry.Length != model.GeometryLength
            || geometry[StageLayout.FourierErrorFloorIndex] != ErrorFloor)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        model._s.StrikeMin = geometry[StageLayout.FourierStrikeMinIndex];
        model._s.StrikeMax = geometry[StageLayout.FourierStrikeMaxIndex];
        model._s.PriceMax = geometry[StageLayout.FourierPriceMaxIndex];
        model._s.ErrorYMin = geometry[StageLayout.FourierErrorYMinIndex];
        model._s.ErrorYMax = geometry[StageLayout.FourierErrorYMaxIndex];
        model._s.IntegrandXMax = geometry[StageLayout.FourierIntegrandXMaxIndex];
        model._s.IntegrandYMin = geometry[StageLayout.FourierIntegrandYMinIndex];
        model._s.IntegrandYMax = geometry[StageLayout.FourierIntegrandYMaxIndex];
        model._s.TruncationPoint = geometry[StageLayout.FourierTruncationPointIndex];
        model._s.IntegrandStrike = geometry[StageLayout.FourierIntegrandStrikeIndex];
        model._s.Spot = geometry[StageLayout.FourierSpotIndex];
        model._s.FrequencyStep = geometry[StageLayout.FourierFrequencyStepIndex];
        if (model.Flags != flags)
        {
            throw new ArgumentException("The flags do not match the geometry.", nameof(layout));
        }

        geometry.CopyTo(model._geometry);
        return model;
    }

    // The blocks' offsets, chained after the header (StageLayout's kind-14 table).
    private int CurveOffset => NodesOffset + (StageLayout.FourierNodeStride * DrawnNodeCount);

    private int McOffset => CurveOffset + (StageLayout.FourierCurveStride * CurvePointCount);

    private int IntegrandOffset => McOffset + (StageLayout.FourierMcStride * McCount);

    private int QuadratureOffset => IntegrandOffset + IntegrandPointCount;

    private int GeometryLength => QuadratureOffset + QuadratureNodeCount;

    // Layout [23]: bits 0-4 (StageLayout.FourierFlag*).
    private int Flags =>
        (NoData ? StageLayout.FourierFlagNoData : 0)
        | (IsProvisional && !NoData ? StageLayout.FourierFlagProvisional : 0)
        | (TruncationBeyondAxis ? StageLayout.FourierFlagTruncationBeyondAxis : 0)
        | (NodesThinned ? StageLayout.FourierFlagNodesThinned : 0)
        | (HasCaption ? StageLayout.FourierFlagHasCaption : 0);

    // Writes the chart into this model's geometry: the drawn nodes, the curve, the Monte Carlo marks
    // (none without a snapshot), the integrand and its quadrature nodes, the ranges that follow the
    // data and the counters. Strikes come from the current window; the axes are the given ones.
    private void Write(Lab12Strip strip, Lab12Theory theory, Lab12Parameters parameters, Lab12Axes axes, Lab12Snapshot? snapshot, bool compact)
    {
        var s = new Scalars
        {
            Progress = snapshot?.Progress ?? parameters.Paths,
            Prefix = snapshot?.Prefix ?? parameters.Paths,
            NoData = snapshot is null,
            IsCompact = compact,
            GridExponent = strip.Exponent,
            StrikeMin = axes.StrikeMin,
            StrikeMax = axes.StrikeMax,
            PriceMax = axes.PriceMax,
            ErrorYMin = ErrorFloor,
            IntegrandXMax = axes.IntegrandXMax,
            TruncationPoint = strip.TruncationPoint,
            Spot = theory.Spot,
            FrequencyStep = strip.Eta,

            // K* = moneyness x S0 in decimal, as Lab12Text.IntegrandStrike.
            IntegrandStrike = (double)((decimal)parameters.IntegrandMoneyness * (decimal)theory.Spot),
        };
        _s = s;

        var largest = 0.0;
        WriteNodes(strip, theory, ref largest);
        WriteCurve(strip, theory, ref largest);
        if (snapshot is not null)
        {
            WriteMonteCarlo(snapshot, theory.Spot, ref largest);
        }

        // The error axis: from the floor to the decade above the largest drawn error, at least one decade.
        _s.ErrorYMax = largest > ErrorFloor
            ? Math.Pow(10, Math.Ceiling(Math.Log10(largest) - Tolerance))
            : 10 * ErrorFloor;
        WriteIntegrand(strip);
    }

    /// <summary>
    /// <c>D</c> for <paramref name="strip"/>: the grid nodes the chart draws, every window node when
    /// at most 241, else the stride subset (the summary's drawn count, DEC-377).
    /// </summary>
    public static int DrawnNodeCountOf(Lab12Strip strip)
    {
        ArgumentNullException.ThrowIfNull(strip);
        var (start, stride) = NodeSubset(strip);
        return strip.LastWindowNode < start ? 0 : ((strip.LastWindowNode - start) / stride) + 1;
    }

    // The node subset: the first drawn node and the stride, N/2 + j stride through the window with
    // stride = ceil(W / 241).
    private static (int Start, int Stride) NodeSubset(Lab12Strip strip)
    {
        var first = strip.FirstWindowNode;
        var window = strip.LastWindowNode - first + 1;
        var middle = strip.Count / 2;
        var stride = window <= MaxDrawnNodeCount ? 1 : (window + MaxDrawnNodeCount - 1) / MaxDrawnNodeCount;
        return (middle - (stride * ((middle - first) / stride)), stride);
    }

    // The drawn nodes: every window node when at most 241, else N/2 + j stride through the window,
    // stride = ceil(W / 241); their strike, FFT price and absolute error, the off-chart and floor
    // counts of those on the x axis and the largest of their errors.
    private void WriteNodes(Lab12Strip strip, Lab12Theory theory, ref double largest)
    {
        var first = strip.FirstWindowNode;
        var last = strip.LastWindowNode;
        var window = last - first + 1;
        var (start, stride) = NodeSubset(strip);
        var drawn = 0;
        var offChart = 0;
        var belowFloor = 0;
        for (var u = start; u <= last; u += stride)
        {
            var strike = strip.Strike(u);
            var finite = strip.TryNodePrice(u, out var price);
            var error = finite ? Math.Abs(price - theory.CallPrice(strike)) : double.NaN;
            var at = NodesOffset + (StageLayout.FourierNodeStride * drawn);
            _geometry[at] = strike;
            _geometry[at + 1] = finite ? price : double.NaN;
            _geometry[at + 2] = error;
            drawn++;
            if (!finite || strike < _s.StrikeMin || strike > _s.StrikeMax)
            {
                continue;
            }

            if (price > _s.PriceMax || price < -OffChartShare * _s.PriceMax)
            {
                offChart++;
            }

            if (error <= ErrorFloor)
            {
                belowFloor++;
            }

            largest = Math.Max(largest, error);
        }

        _s.DrawnNodeCount = drawn;
        _s.WindowNodeCount = window;
        _s.NodesOffChart = offChart;
        _s.ErrorsBelowFloor = belowFloor;
    }

    // The analytic price and the interpolated error at 241 strikes even over the current window.
    private void WriteCurve(Lab12Strip strip, Lab12Theory theory, ref double largest)
    {
        var (low, high) = theory.Window;
        var at = CurveOffset;
        for (var a = 0; a < CurvePointCount; a++, at += StageLayout.FourierCurveStride)
        {
            var strike = a == CurvePointCount - 1 ? high : low + ((high - low) * a / (CurvePointCount - 1));
            var analytic = theory.CallPrice(strike);
            var error = Interpolate(strip, theory.Spot, strike, out var price) ? Math.Abs(price - analytic) : double.NaN;
            _geometry[at] = strike;
            _geometry[at + 1] = analytic;
            _geometry[at + 2] = error;
            if (double.IsFinite(error) && strike >= _s.StrikeMin && strike <= _s.StrikeMax)
            {
                largest = Math.Max(largest, error);
            }
        }
    }

    // The seven marks at S0 2^((m - 3) / 3): price, 1.96 SE half width and SE, NaN where undefined.
    private void WriteMonteCarlo(Lab12Snapshot snapshot, double spot, ref double largest)
    {
        var at = McOffset;
        for (var m = 0; m < McMarkCount; m++, at += StageLayout.FourierMcStride)
        {
            var strike = spot * Math.Pow(2.0, (m - 3) / 3.0);
            var price = snapshot.McPrices[m];
            var error = snapshot.McStandardErrors[m];
            var standardError = error.IsDefined ? error.Value : double.NaN;
            _geometry[at] = strike;
            _geometry[at + 1] = price.IsDefined ? price.Value : double.NaN;
            _geometry[at + 2] = HalfWidthFactor * standardError;
            _geometry[at + 3] = standardError;
            if (double.IsFinite(standardError) && strike >= _s.StrikeMin && strike <= _s.StrikeMax)
            {
                largest = Math.Max(largest, standardError);
            }
        }
    }

    // The integrand at K* over [0, IntegrandXMax], the quadrature nodes inside the axis when at most
    // 400, and the y range over both with DEC-73's headroom and 0 included.
    private void WriteIntegrand(Lab12Strip strip)
    {
        var kStar = _s.IntegrandStrike;
        var low = 0.0;
        var high = 0.0;
        for (var i = 0; i < IntegrandPointCount; i++)
        {
            var value = strip.IntegrandAt(i * _s.IntegrandXMax / (IntegrandPointCount - 1), kStar);
            _geometry[IntegrandOffset + i] = value;
            if (double.IsFinite(value))
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }
        }

        var eta = strip.Eta;
        var inside = Math.Min((long)Math.Floor((_s.IntegrandXMax / eta) + Tolerance) + 1, strip.Count);
        var count = inside <= MaxQuadratureNodeCount ? (int)inside : 0;
        _s.QuadratureNodeCount = count;
        for (var j = 0; j < count; j++)
        {
            var value = strip.IntegrandAt(j * eta, kStar);
            _geometry[QuadratureOffset + j] = value;
            if (double.IsFinite(value))
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }
        }

        _s.IntegrandYMin = Headroom * low;
        _s.IntegrandYMax = high > low ? Headroom * high : 1;
    }

    // The price at strike interpolated over the node prices as Lab12Strip.PriceAt computes it (the
    // same operations, so the same bits), without its Estimate: false where a stencil node has no
    // price or lies off the grid.
    private static bool Interpolate(Lab12Strip strip, double spot, double strike, out double price)
    {
        var f = (strip.Count / 2) + (Math.Log(strike / spot) / strip.Lambda);
        var i = (int)Math.Floor(f);
        var t = f - i;
        price = 0;
        if (strip.Interpolation == Lab12Interpolation.Linear)
        {
            if (!TryNode(strip, i, out var c0) || !TryNode(strip, i + 1, out var c1))
            {
                return false;
            }

            price = ((1 - t) * c0) + (t * c1);
            return true;
        }

        if (!TryNode(strip, i - 1, out var cm)
            || !TryNode(strip, i, out var cz)
            || !TryNode(strip, i + 1, out var cp)
            || !TryNode(strip, i + 2, out var cq))
        {
            return false;
        }

        // The Lagrange basis on the nodes -1, 0, 1, 2 at t.
        price = (-t * (t - 1) * (t - 2) / 6 * cm)
            + ((t + 1) * (t - 1) * (t - 2) / 2 * cz)
            - ((t + 1) * t * (t - 2) / 2 * cp)
            + ((t + 1) * t * (t - 1) / 6 * cq);
        return true;
    }

    private static bool TryNode(Lab12Strip strip, int u, out double price)
    {
        price = 0;
        return u >= 0 && u < strip.Count && strip.TryNodePrice(u, out price);
    }

    private int NodeAt(int d)
    {
        CheckIndex(d, DrawnNodeCount);
        return NodesOffset + (StageLayout.FourierNodeStride * d);
    }

    private int CurveAt(int a)
    {
        CheckIndex(a, CurvePointCount);
        return CurveOffset + (StageLayout.FourierCurveStride * a);
    }

    private int McAt(int m)
    {
        CheckIndex(m, McCount);
        return McOffset + (StageLayout.FourierMcStride * m);
    }

    private static void CheckIndex(int index, int count)
    {
        if (index < 0 || index >= count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be in 0..{count - 1}.");
        }
    }

    // The model's scalars: one struct, so a copy is one assignment.
    private struct Scalars
    {
        public int Progress;
        public int Prefix;
        public bool NoData;
        public bool IsCompact;
        public int GridExponent;
        public int DrawnNodeCount;
        public int WindowNodeCount;
        public int QuadratureNodeCount;
        public int NodesOffChart;
        public int ErrorsBelowFloor;
        public double StrikeMin;
        public double StrikeMax;
        public double PriceMax;
        public double ErrorYMin;
        public double ErrorYMax;
        public double IntegrandXMax;
        public double IntegrandYMin;
        public double IntegrandYMax;
        public double TruncationPoint;
        public double IntegrandStrike;
        public double Spot;
        public double FrequencyStep;
    }
}
