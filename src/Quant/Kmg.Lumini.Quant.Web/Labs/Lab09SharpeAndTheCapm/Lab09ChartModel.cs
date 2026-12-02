using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB09's charts in data units (spec Q-031, *Stage module: layout v10 and the CAPM kind*, *The
/// scatter*, *The risk decomposition*, *The Security Market Line*): from the shown
/// <see cref="Lab09Snapshot"/> and the computation's <see cref="ILab09Computation.MarketExcess"/>
/// and <see cref="ILab09Computation.AssetExcess"/> (or the parameters alone, the DEC-54 model with
/// NoData) to the scatter's points and lines, the decomposition's parts and the Security Market
/// Line's values; packed into the two arrays of <c>draw</c> (layout v10,
/// <see cref="StageLayout.KindCapm"/>) and read back by <see cref="Unpack"/>. The same model draws
/// the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Transformed points</b> (question 13, the exception to DEC-217): each point is
/// <c>(x_t, y_t)</c>, plus R_f each when raw returns are shown, for <c>t &lt; Prefix</c>, read
/// in O(1) each from the two accessors into a buffer of the model's own, so a held view never
/// reads the run. The scatter's lines carry the same shift in their intercepts; only the Security
/// Market Line is shifted by the module, by <see cref="SmlShift"/>.</para>
/// <para><b>Axes</b> (question 10, question 17): from the model values only, holding the raw and
/// the excess state alike, so the raw toggle translates the points and lines and never rescales
/// (DS-18, DEC-198). A point beyond the held axes is not drawn, never clamped, and is counted
/// (<see cref="PointsOutside"/>, <see cref="SmlOutside"/>).</para>
/// <para><b>Compact</b> (a card preview, DEC-147): the scatter's points and both lines only - the
/// small plots' height is 0.</para>
/// </remarks>
public sealed class Lab09ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the scatter's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of each small plot's viewBox (decomposition and SML), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most points packed: the largest n (spec Q-031, *Stage module*).</summary>
    public const int MaxPoints = 2_000;

    /// <summary>The decomposition's y maximum is this factor times the larger total (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>Returns are drawn in percent.</summary>
    public const double Percent = 100;

    /// <summary>Variances are drawn in (% per month)^2.</summary>
    public const double PercentSquared = Percent * Percent;

    /// <summary>The decomposition's x range is [0, this]: the theory bar centred at 0.5, the sample bar at 1.5 (lab-stage/kinds/capm.js CapmBarCentres).</summary>
    public const double DecompositionXMax = 2;

    /// <summary>The theory bar's centre on the decomposition's x range.</summary>
    public const double TheoryBarCentre = 0.5;

    /// <summary>The sample bar's centre on the decomposition's x range.</summary>
    public const double SampleBarCentre = 1.5;

    /// <summary>Each decomposition bar's width on its x range (lab-stage/kinds/capm.js CapmBarWidth).</summary>
    public const double BarWidth = 0.6;

    /// <summary>The Security Market Line's assets: the five of <see cref="Lab09.SmlBetas"/>, then the studied asset.</summary>
    public const int SmlAssetCount = StageLayout.CapmSmlAssetCount;

    /// <summary>The index of the studied asset among the SML assets.</summary>
    public const int StudiedAssetIndex = SmlAssetCount - 1;

    // q = -Phi^-1(0.001), the ranges' quantile (ENG-52, question 17).
    private static readonly double Quantile = -Normal.InverseCdf(0.001);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private double[] _points = [];
    private readonly double[] _decomposition = new double[StageLayout.CapmDecompositionLength];
    private readonly double[] _sml = new double[SmlAssetCount * StageLayout.CapmSmlStride];
    private Scalars _s;

    private Lab09ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The number of points P: the prefix, 0 under NoData.</summary>
    public int PointCount => _s.PointCount;

    /// <summary>The run's number of periods, n.</summary>
    public int Periods => _s.Periods;

    /// <summary>The progress shown, k.</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the values are taken at.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> when the values are taken at fewer periods than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary><c>true</c> when the DEC-54 caption is drawn (flag bit 3).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The DEC-54 caption, or null.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary><c>true</c> for the DEC-54 model: no points and no sample bars (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> when raw returns are shown (flag bit 1).</summary>
    public bool ShowRaw => _s.ShowRaw;

    /// <summary><c>true</c> when the OLS line is drawn: Beta and Alpha defined (flag bit 2).</summary>
    public bool HasOlsLine => _s.HasOlsLine;

    /// <summary><c>true</c> when the five SML assets' estimated betas are defined (flag bit 4).</summary>
    public bool HasSmlEstimates => _s.HasSmlEstimates;

    /// <summary><c>true</c> for a card preview: the scatter's points and lines only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The scatter's x minimum (held during a drag).</summary>
    public double XMin => _s.Axes.XMin;

    /// <summary>The scatter's x maximum.</summary>
    public double XMax => _s.Axes.XMax;

    /// <summary>The scatter's y minimum.</summary>
    public double YMin => _s.Axes.YMin;

    /// <summary>The scatter's y maximum.</summary>
    public double YMax => _s.Axes.YMax;

    /// <summary>The SML's x minimum (a beta; held during a drag).</summary>
    public double SmlXMin => _s.Axes.SmlXMin;

    /// <summary>The SML's x maximum.</summary>
    public double SmlXMax => _s.Axes.SmlXMax;

    /// <summary>The SML's y minimum.</summary>
    public double SmlYMin => _s.Axes.SmlYMin;

    /// <summary>The SML's y maximum.</summary>
    public double SmlYMax => _s.Axes.SmlYMax;

    /// <summary>The held axes this model is drawn on.</summary>
    public Lab09Axes Axes => _s.Axes;

    /// <summary>The true line's intercept: alpha, or <see cref="Lab09Theory.RawIntercept"/> when raw.</summary>
    public double TrueIntercept => _s.TrueIntercept;

    /// <summary>The true line's slope, beta.</summary>
    public double TrueSlope => _s.TrueSlope;

    /// <summary>The OLS line's intercept: Alpha, plus <c>R_f (1 - Beta)</c> when raw; NaN when undefined.</summary>
    public double OlsIntercept => _s.OlsIntercept;

    /// <summary>The OLS line's slope Beta; NaN when undefined.</summary>
    public double OlsSlope => _s.OlsSlope;

    /// <summary>The decomposition's y maximum (DEC-73; R5).</summary>
    public double DecompositionYMax => _s.DecompositionYMax;

    /// <summary>The SML line's slope, m_x.</summary>
    public double SmlSlope => _s.SmlSlope;

    /// <summary>The SML's vertical shift: R_f when raw, else 0 (question 6).</summary>
    public double SmlShift => _s.SmlShift;

    /// <summary>The risk-free rate R_f, in both states.</summary>
    public double RiskFree => _s.RiskFree;

    /// <summary>The scatter's points beyond the held axes.</summary>
    public int PointsOutside => _s.PointsOutside;

    /// <summary>The SML's points beyond the held SML axes.</summary>
    public int SmlOutside => _s.SmlOutside;

    /// <summary>Where both scatter lines start: the own state's market range's lower end, <c>XMin + SmlShift</c>.</summary>
    public double LineFrom => XMin + SmlShift;

    /// <summary>Where both scatter lines end: <c>XMax - RiskFree + SmlShift</c>.</summary>
    public double LineTo => XMax - RiskFree + SmlShift;

    /// <summary>The theory bar's systematic part, <c>beta^2 s_x^2</c>.</summary>
    public double TheorySystematic => _decomposition[0];

    /// <summary>The theory bar's idiosyncratic part, <c>s_eps^2</c>.</summary>
    public double TheoryIdiosyncratic => _decomposition[1];

    /// <summary>The sample bar's systematic part; NaN undefined.</summary>
    public double SampleSystematic => _decomposition[2];

    /// <summary>The sample bar's idiosyncratic part; NaN undefined.</summary>
    public double SampleIdiosyncratic => _decomposition[3];

    /// <summary><c>true</c> when the sample bar is drawn: not NoData, both parts defined.</summary>
    public bool HasSampleBar => !NoData && double.IsFinite(SampleSystematic) && double.IsFinite(SampleIdiosyncratic);

    /// <summary>
    /// The scatter's caption row (DEC-54, question 10): "{c} of {P} months beyond the chart's
    /// edges" when c &gt; 0 and the DEC-54 caption, joined with a middle dot; null for none or compact.
    /// </summary>
    public string? ScatterCaption(LabText text, Lab09Text lab09)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsCompact)
        {
            return null;
        }

        var outside = !NoData && PointsOutside > 0 ? lab09.ScatterOutside(PointsOutside, PointCount) : null;
        return (outside, Caption(text)) switch
        {
            (null, null) => null,
            ({ } a, null) => a,
            (null, { } b) => b,
            ({ } a, { } b) => a + Lab09Text.CaptionSeparator + b,
        };
    }

    /// <summary>The decomposition's caption: the sample bar's reason when its parts are undefined (not under NoData).</summary>
    public string? DecompositionCaption(Lab09Text lab09) =>
        !IsCompact && !NoData && !HasSampleBar ? lab09.SampleBarUndefined : null;

    /// <summary>The SML's caption: "{c} of 6 assets beyond the chart's edges" when c &gt; 0 (not under NoData).</summary>
    public string? SmlCaption(Lab09Text lab09) => !IsCompact && !NoData && SmlOutside > 0 ? lab09.SmlOutside(SmlOutside) : null;

    /// <summary>
    /// The axes for <paramref name="parameters"/> (question 10, question 17, R5): the scatter's x
    /// over <see cref="Lab09Theory.MarketRange"/> and y over <see cref="Lab09Theory.AssetRange"/>
    /// (<c>AssetMean -+ q s_x</c> when the asset's variance is 0), each upper end plus R_f, so they
    /// hold the raw and the excess state; the SML's ranges from the private helper. From the model
    /// values only, never the progress (DS-19).
    /// </summary>
    public static Lab09Axes AxesFor(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab09Theory.For(parameters);
        var riskFree = parameters.RiskFree;
        var (xLower, xUpper) = theory.MarketRange;
        var (yLower, yUpper) = theory.TotalVariance > 0
            ? theory.AssetRange
            : (theory.AssetMean - (Quantile * parameters.MarketVolatility), theory.AssetMean + (Quantile * parameters.MarketVolatility));
        var sml = SmlRanges(parameters);
        return new Lab09Axes(
            xLower, xUpper + riskFree, yLower, yUpper + riskFree, sml.XMin, sml.XMax, sml.YMin, sml.YMax);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the points from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab09ChartModel From(
        Lab09Snapshot snapshot,
        Lab09Parameters parameters,
        ILab09Computation computation,
        Lab09Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab09ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set (rule 3): the axes, the true line, the theory bar and the SML line with its
    /// ticks; no points, OLS line, sample bar or SML dots, and the caption when
    /// <paramref name="caption"/> (the prerender keeps it; the live stage passes false).
    /// </summary>
    public static Lab09ChartModel NotComputed(
        Lab09Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab09Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Periods);
        var model = new Lab09ChartModel(reusable: false);
        model.Write(snapshot: null, Lab09Theory.For(parameters), parameters, computation: null, progress, progress,
            axes ?? AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab09ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), reading the first <c>Prefix</c> points from <paramref name="computation"/> into
    /// its reused buffer. Call it only in a frame that takes the shown result, while the run is at
    /// those inputs. Returns this model.
    /// </summary>
    public Lab09ChartModel Update(
        Lab09Snapshot snapshot,
        Lab09Parameters parameters,
        ILab09Computation computation,
        Lab09Axes axes,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix, axes, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab09ChartModel Copy()
    {
        var copy = new Lab09ChartModel(reusable: false) { _s = _s };
        copy._points = _points.AsSpan(0, StageLayout.CapmPointStride * PointCount).ToArray();
        _decomposition.CopyTo(copy._decomposition, 0);
        _sml.CopyTo(copy._sml, 0);
        return copy;
    }

    /// <summary>Point <paramref name="t"/>'s x, transformed (plus R_f when raw).</summary>
    public double PointX(int t)
    {
        CheckIndex(t, PointCount);
        return _points[StageLayout.CapmPointStride * t];
    }

    /// <summary>Point <paramref name="t"/>'s y, transformed (plus R_f when raw).</summary>
    public double PointY(int t)
    {
        CheckIndex(t, PointCount);
        return _points[(StageLayout.CapmPointStride * t) + 1];
    }

    /// <summary><c>true</c> when point <paramref name="t"/> lies within the held scatter axes, so it is drawn.</summary>
    public bool IsPointInside(int t) => Within(PointX(t), XMin, XMax) && Within(PointY(t), YMin, YMax);

    /// <summary>SML asset <paramref name="i"/>'s true beta (0..4 the SML assets, 5 the studied asset).</summary>
    public double SmlTrueBeta(int i) => SmlValue(i, 0);

    /// <summary>SML asset <paramref name="i"/>'s estimated beta; NaN undefined.</summary>
    public double SmlEstimatedBeta(int i) => SmlValue(i, 1);

    /// <summary>SML asset <paramref name="i"/>'s mean excess return; NaN undefined.</summary>
    public double SmlMeanExcess(int i) => SmlValue(i, 2);

    /// <summary>
    /// SML asset <paramref name="i"/>'s drawn point <c>(estimated beta, mean + SmlShift)</c>, or
    /// null when it is not drawn: under NoData, an SML asset without <see cref="HasSmlEstimates"/>,
    /// an undefined value or a point beyond the held SML axes.
    /// </summary>
    public (double Beta, double Mean)? SmlPoint(int i)
    {
        CheckIndex(i, SmlAssetCount);
        if (NoData || (i < StudiedAssetIndex && !HasSmlEstimates))
        {
            return null;
        }

        var beta = SmlEstimatedBeta(i);
        var mean = SmlMeanExcess(i) + SmlShift;
        return Within(beta, SmlXMin, SmlXMax) && Within(mean, SmlYMin, SmlYMax) ? (beta, mean) : null;
    }

    /// <summary>The SML line's value at <paramref name="beta"/>: <c>SmlShift + beta m_x</c>.</summary>
    public double SmlLineAt(double beta) => SmlShift + (beta * SmlSlope);

    /// <summary>The scatter's viewBox x of the return <paramref name="x"/> (a fraction).</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The scatter's viewBox y of the return <paramref name="y"/> (a fraction).</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The decomposition's viewBox x of <paramref name="x"/> on [0, 2].</summary>
    public double DecompositionViewX(double x) => x / DecompositionXMax * ViewBoxWidth;

    /// <summary>The decomposition's viewBox y of the variance <paramref name="v"/>.</summary>
    public double DecompositionViewY(double v) => SmallPlotViewBoxHeight - (v / DecompositionYMax * SmallPlotViewBoxHeight);

    /// <summary>The SML's viewBox x of the beta <paramref name="beta"/>.</summary>
    public double SmlViewX(double beta) => (beta - SmlXMin) / (SmlXMax - SmlXMin) * ViewBoxWidth;

    /// <summary>The SML's viewBox y of the mean return <paramref name="mean"/> (a fraction).</summary>
    public double SmlViewY(double mean) => SmallPlotViewBoxHeight - ((mean - SmlYMin) / (SmlYMax - SmlYMin) * SmallPlotViewBoxHeight);

    /// <summary>The scatter's x ticks in percent: about 8 round values.</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(Percent * XMin, Percent * XMax, target: 8);

    /// <summary>The scatter's y ticks in percent (about 5).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(Percent * YMin, Percent * YMax, target: 5);

    /// <summary>The scatter's x label ticks in percent: <see cref="XTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), Percent * XMin, Percent * XMax);

    /// <summary>The scatter's y label ticks in percent: <see cref="YTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), Percent * YMin, Percent * YMax);

    /// <summary>The decomposition's y ticks in (% per month)^2 (about 5, above zero).</summary>
    public IReadOnlyList<double> DecompositionYTicks() =>
        ChartTicks.For(0, PercentSquared * DecompositionYMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The decomposition's y label ticks: <see cref="DecompositionYTicks"/> with 0 and the maximum labelled (DS-20).</summary>
    public IReadOnlyList<double> DecompositionYLabelTicks() =>
        ChartTicks.WithEnds(DecompositionYTicks(), 0, PercentSquared * DecompositionYMax);

    /// <summary>The SML's x ticks: about 5 round betas.</summary>
    public IReadOnlyList<double> SmlXTicks() => ChartTicks.For(SmlXMin, SmlXMax, target: 5);

    /// <summary>The SML's y ticks in percent (about 5).</summary>
    public IReadOnlyList<double> SmlYTicks() => ChartTicks.For(Percent * SmlYMin, Percent * SmlYMax, target: 5);

    /// <summary>The SML's x label ticks: <see cref="SmlXTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> SmlXLabelTicks() => ChartTicks.WithEnds(SmlXTicks(), SmlXMin, SmlXMax);

    /// <summary>The SML's y label ticks in percent: <see cref="SmlYTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> SmlYLabelTicks() => ChartTicks.WithEnds(SmlYTicks(), Percent * SmlYMin, Percent * SmlYMax);

    /// <summary>
    /// The model packed per layout v10's CAPM kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing once sized. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var p = PointCount;
        var pointsOffset = StageLayout.CapmGeometryHeaderLength;
        var decompositionOffset = pointsOffset + (StageLayout.CapmPointStride * p);
        var smlOffset = decompositionOffset + StageLayout.CapmDecompositionLength;
        var length = smlOffset + _sml.Length;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindCapm;
        layout[StageLayout.CapmPointCountIndex] = p;
        layout[StageLayout.CapmPeriodsIndex] = Periods;
        layout[StageLayout.CapmPointsOutsideIndex] = PointsOutside;
        layout[StageLayout.CapmFlagsIndex] = Flags;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.CapmPointsOffsetIndex] = pointsOffset;
        layout[StageLayout.CapmDecompositionOffsetIndex] = decompositionOffset;
        layout[StageLayout.CapmSmlOffsetIndex] = smlOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.CapmSmallPlotHeightIndex] = IsCompact ? 0 : SmallPlotViewBoxHeight;
        layout[StageLayout.CapmSmlOutsideIndex] = SmlOutside;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.CapmXMinIndex] = XMin;
        geometry[StageLayout.CapmXMaxIndex] = XMax;
        geometry[StageLayout.CapmYMinIndex] = YMin;
        geometry[StageLayout.CapmYMaxIndex] = YMax;
        geometry[StageLayout.CapmTrueInterceptIndex] = TrueIntercept;
        geometry[StageLayout.CapmTrueSlopeIndex] = TrueSlope;
        geometry[StageLayout.CapmOlsInterceptIndex] = OlsIntercept;
        geometry[StageLayout.CapmOlsSlopeIndex] = OlsSlope;
        geometry[StageLayout.CapmDecompositionYMaxIndex] = DecompositionYMax;
        geometry[StageLayout.CapmSmlXMinIndex] = SmlXMin;
        geometry[StageLayout.CapmSmlXMaxIndex] = SmlXMax;
        geometry[StageLayout.CapmSmlYMinIndex] = SmlYMin;
        geometry[StageLayout.CapmSmlYMaxIndex] = SmlYMax;
        geometry[StageLayout.CapmSmlSlopeIndex] = SmlSlope;
        geometry[StageLayout.CapmSmlShiftIndex] = SmlShift;
        geometry[StageLayout.CapmRiskFreeIndex] = RiskFree;
        _points.AsSpan(0, StageLayout.CapmPointStride * p).CopyTo(geometry.AsSpan(pointsOffset));
        _decomposition.CopyTo(geometry.AsSpan(decompositionOffset));
        _sml.CopyTo(geometry.AsSpan(smlOffset));
        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v10's CAPM kind; anything else throws.</summary>
    public static Lab09ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.CapmFlagNoData | StageLayout.CapmFlagRaw | StageLayout.CapmFlagOlsLine
            | StageLayout.CapmFlagHasCaption | StageLayout.CapmFlagSmlEstimates;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindCapm
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.CapmPeriodsIndex] < 1
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.CapmPeriodsIndex]
            || layout[StageLayout.CapmPointCountIndex] is < 0 or > MaxPoints
            || layout[StageLayout.CapmPointsOutsideIndex] < 0
            || layout[StageLayout.CapmPointsOutsideIndex] > layout[StageLayout.CapmPointCountIndex]
            || layout[StageLayout.CapmSmlOutsideIndex] is < 0 or > SmlAssetCount
            || layout[StageLayout.CapmSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.CapmFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var p = layout[StageLayout.CapmPointCountIndex];
        var flags = layout[StageLayout.CapmFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var noData = (flags & StageLayout.CapmFlagNoData) != 0;
        var pointsOffset = layout[StageLayout.CapmPointsOffsetIndex];
        var decompositionOffset = layout[StageLayout.CapmDecompositionOffsetIndex];
        var smlOffset = layout[StageLayout.CapmSmlOffsetIndex];
        if (pointsOffset != StageLayout.CapmGeometryHeaderLength
            || decompositionOffset != pointsOffset + (StageLayout.CapmPointStride * p)
            || smlOffset != decompositionOffset + StageLayout.CapmDecompositionLength
            || geometry.Length != smlOffset + (SmlAssetCount * StageLayout.CapmSmlStride)
            || p != (noData ? 0 : prefix)
            || (noData && (layout[StageLayout.CapmPointsOutsideIndex] != 0 || layout[StageLayout.CapmSmlOutsideIndex] != 0
                || (flags & (StageLayout.CapmFlagOlsLine | StageLayout.CapmFlagSmlEstimates)) != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab09ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                PointCount = p,
                Periods = layout[StageLayout.CapmPeriodsIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                HasCaption = (flags & StageLayout.CapmFlagHasCaption) != 0,
                NoData = noData,
                ShowRaw = (flags & StageLayout.CapmFlagRaw) != 0,
                HasOlsLine = (flags & StageLayout.CapmFlagOlsLine) != 0,
                HasSmlEstimates = (flags & StageLayout.CapmFlagSmlEstimates) != 0,
                IsCompact = layout[StageLayout.CapmSmallPlotHeightIndex] == 0,
                PointsOutside = layout[StageLayout.CapmPointsOutsideIndex],
                SmlOutside = layout[StageLayout.CapmSmlOutsideIndex],
                Axes = new Lab09Axes(
                    geometry[StageLayout.CapmXMinIndex],
                    geometry[StageLayout.CapmXMaxIndex],
                    geometry[StageLayout.CapmYMinIndex],
                    geometry[StageLayout.CapmYMaxIndex],
                    geometry[StageLayout.CapmSmlXMinIndex],
                    geometry[StageLayout.CapmSmlXMaxIndex],
                    geometry[StageLayout.CapmSmlYMinIndex],
                    geometry[StageLayout.CapmSmlYMaxIndex]),
                TrueIntercept = geometry[StageLayout.CapmTrueInterceptIndex],
                TrueSlope = geometry[StageLayout.CapmTrueSlopeIndex],
                OlsIntercept = geometry[StageLayout.CapmOlsInterceptIndex],
                OlsSlope = geometry[StageLayout.CapmOlsSlopeIndex],
                DecompositionYMax = geometry[StageLayout.CapmDecompositionYMaxIndex],
                SmlSlope = geometry[StageLayout.CapmSmlSlopeIndex],
                SmlShift = geometry[StageLayout.CapmSmlShiftIndex],
                RiskFree = geometry[StageLayout.CapmRiskFreeIndex],
            },
        };

        model._points = geometry.Slice(pointsOffset, StageLayout.CapmPointStride * p).ToArray();
        geometry.Slice(decompositionOffset, StageLayout.CapmDecompositionLength).CopyTo(model._decomposition);
        geometry.Slice(smlOffset, model._sml.Length).CopyTo(model._sml);
        return model;
    }

    // Layout [5]: bits 0-4 (StageLayout.CapmFlag*).
    private int Flags =>
        (NoData ? StageLayout.CapmFlagNoData : 0)
        | (ShowRaw ? StageLayout.CapmFlagRaw : 0)
        | (HasOlsLine ? StageLayout.CapmFlagOlsLine : 0)
        | (HasCaption ? StageLayout.CapmFlagHasCaption : 0)
        | (HasSmlEstimates ? StageLayout.CapmFlagSmlEstimates : 0);

    // Writes the charts into this model's buffers: snapshot the estimates (null: the DEC-54 model,
    // NoData), computation the points, theory and parameters the header, the theory bar and the
    // true SML values, axes the held ranges.
    private void Write(
        Lab09Snapshot? snapshot,
        Lab09Theory theory,
        Lab09Parameters parameters,
        ILab09Computation? computation,
        int progress,
        int prefix,
        Lab09Axes axes,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.XMin) || !double.IsFinite(axes.XMax) || !(axes.XMax > axes.XMin)
            || !double.IsFinite(axes.YMin) || !double.IsFinite(axes.YMax) || !(axes.YMax > axes.YMin)
            || !double.IsFinite(axes.SmlXMin) || !double.IsFinite(axes.SmlXMax) || !(axes.SmlXMax > axes.SmlXMin)
            || !double.IsFinite(axes.SmlYMin) || !double.IsFinite(axes.SmlYMax) || !(axes.SmlYMax > axes.SmlYMin))
        {
            throw new ArgumentException("The axes must be finite with each maximum above its minimum.", nameof(axes));
        }

        var noData = snapshot is null;
        var raw = parameters.ShowRaw;
        var riskFree = parameters.RiskFree;
        var shift = raw ? riskFree : 0;
        var olsDefined = snapshot is not null && snapshot.Beta.IsDefined && snapshot.Alpha.IsDefined;
        var smlEstimates = snapshot is not null && snapshot.SmlBeta.All(beta => beta.IsDefined);
        _s = new Scalars
        {
            PointCount = noData ? 0 : prefix,
            Periods = parameters.Periods,
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            ShowRaw = raw,
            HasOlsLine = olsDefined,
            HasSmlEstimates = smlEstimates,
            IsCompact = compact,
            Axes = axes,
            TrueIntercept = raw ? theory.RawIntercept : theory.Alpha,
            TrueSlope = theory.Beta,
            OlsIntercept = olsDefined
                ? snapshot!.Alpha.Value + (raw ? riskFree * (1 - snapshot.Beta.Value) : 0)
                : double.NaN,
            OlsSlope = olsDefined ? snapshot!.Beta.Value : double.NaN,
            SmlSlope = theory.MarketMean,
            SmlShift = shift,
            RiskFree = riskFree,
        };

        WritePoints(computation, shift);
        WriteDecomposition(snapshot, theory);
        WriteSml(snapshot, theory, shift);
    }

    // The first P points (x_t, y_t) plus shift each, and the count beyond the held axes.
    private void WritePoints(ILab09Computation? computation, double shift)
    {
        var p = _s.PointCount;
        if (p > MaxPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(computation), p, $"At most {MaxPoints} points are drawn.");
        }

        var need = StageLayout.CapmPointStride * p;
        if (_points.Length < need)
        {
            _points = new double[Math.Min(Math.Max(need, _points.Length * 2), StageLayout.CapmPointStride * MaxPoints)];
        }

        var outside = 0;
        for (var t = 0; t < p; t++)
        {
            var x = computation!.MarketExcess(t) + shift;
            var y = computation.AssetExcess(t) + shift;
            _points[StageLayout.CapmPointStride * t] = x;
            _points[(StageLayout.CapmPointStride * t) + 1] = y;
            if (!(Within(x, _s.Axes.XMin, _s.Axes.XMax) && Within(y, _s.Axes.YMin, _s.Axes.YMax)))
            {
                outside++;
            }
        }

        _s.PointsOutside = outside;
    }

    // The theory and the sample bar's parts (NaN undefined) and the y maximum: 1.1 x the larger
    // total, or 1.1 s_x^2 when both are 0 (DEC-73, R5).
    private void WriteDecomposition(Lab09Snapshot? snapshot, Lab09Theory theory)
    {
        _decomposition[0] = theory.SystematicVariance;
        _decomposition[1] = theory.IdiosyncraticVariance;
        _decomposition[2] = snapshot is not null && snapshot.SystematicVariance.IsDefined ? snapshot.SystematicVariance.Value : double.NaN;
        _decomposition[3] = snapshot is not null && snapshot.IdiosyncraticVariance.IsDefined ? snapshot.IdiosyncraticVariance.Value : double.NaN;
        var sampleTotal = _decomposition[2] + _decomposition[3];
        var largest = Math.Max(theory.TotalVariance, double.IsFinite(sampleTotal) ? sampleTotal : 0);
        _s.DecompositionYMax = Headroom * (largest > 0 ? largest : theory.MarketVolatility * theory.MarketVolatility);
    }

    // The six SML assets' true beta, estimated beta and mean excess return (NaN undefined), and the
    // drawn points beyond the held SML axes.
    private void WriteSml(Lab09Snapshot? snapshot, Lab09Theory theory, double shift)
    {
        var betas = Lab09.SmlBetas;
        var stride = StageLayout.CapmSmlStride;
        for (var i = 0; i < StudiedAssetIndex; i++)
        {
            _sml[stride * i] = betas[i];
            _sml[(stride * i) + 1] = snapshot is not null && snapshot.SmlBeta[i].IsDefined ? snapshot.SmlBeta[i].Value : double.NaN;
            _sml[(stride * i) + 2] = snapshot is not null && snapshot.SmlMean[i].IsDefined ? snapshot.SmlMean[i].Value : double.NaN;
        }

        var studied = stride * StudiedAssetIndex;
        _sml[studied] = theory.Beta;
        _sml[studied + 1] = snapshot is not null && snapshot.Beta.IsDefined ? snapshot.Beta.Value : double.NaN;
        _sml[studied + 2] = snapshot is not null && snapshot.AssetMean.IsDefined ? snapshot.AssetMean.Value : double.NaN;

        var outside = 0;
        if (snapshot is not null)
        {
            for (var i = 0; i < SmlAssetCount; i++)
            {
                var beta = _sml[(stride * i) + 1];
                var mean = _sml[(stride * i) + 2] + shift;
                var drawn = i == StudiedAssetIndex ? double.IsFinite(beta) && double.IsFinite(mean) : _s.HasSmlEstimates && double.IsFinite(mean);
                if (drawn && !(Within(beta, _s.Axes.SmlXMin, _s.Axes.SmlXMax) && Within(mean, _s.Axes.SmlYMin, _s.Axes.SmlYMax)))
                {
                    outside++;
                }
            }
        }

        _s.SmlOutside = outside;
    }

    // The SML's ranges (question 17; tech-lead's helper, not in the engine), from the model values
    // at n with the true betas {SmlBetas, beta}: x [min beta - q SE_beta, max beta + q SE_beta]
    // with SE_beta = s_eps / (s_x sqrt(n - 1)); y [min (beta_i m_x - q SE_i), max (beta_i m_x +
    // q SE_i) + R_f] with SE_i = sqrt(beta_i^2 s_x^2 + s_eps^2) / sqrt(n), widened to hold the
    // line beta m_x (+ R_f) at both x ends (DS-19). Raw-independent, as the scatter's.
    private static (double XMin, double XMax, double YMin, double YMax) SmlRanges(Lab09Parameters parameters)
    {
        var mx = parameters.MarketMean;
        var sx = parameters.MarketVolatility;
        var se = parameters.IdiosyncraticVolatility;
        var n = parameters.Periods;
        var betaError = Quantile * se / (sx * Math.Sqrt(n - 1));
        var betaMin = parameters.Beta;
        var betaMax = parameters.Beta;
        var yMin = double.PositiveInfinity;
        var yMax = double.NegativeInfinity;
        for (var i = 0; i <= Lab09.SmlBetas.Count; i++)
        {
            var beta = i < Lab09.SmlBetas.Count ? Lab09.SmlBetas[i] : parameters.Beta;
            betaMin = Math.Min(betaMin, beta);
            betaMax = Math.Max(betaMax, beta);
            var meanError = Quantile * Math.Sqrt((beta * beta * sx * sx) + (se * se)) / Math.Sqrt(n);
            yMin = Math.Min(yMin, (beta * mx) - meanError);
            yMax = Math.Max(yMax, (beta * mx) + meanError);
        }

        var xMin = betaMin - betaError;
        var xMax = betaMax + betaError;
        var rf = parameters.RiskFree;
        yMin = Math.Min(yMin, Math.Min(xMin * mx, xMax * mx));
        yMax = Math.Max(yMax + rf, Math.Max(xMin * mx, xMax * mx) + rf);
        return (xMin, xMax, yMin, yMax);
    }

    private double SmlValue(int i, int entry)
    {
        CheckIndex(i, SmlAssetCount);
        return _sml[(StageLayout.CapmSmlStride * i) + entry];
    }

    // Inside [min, max], as the module's within(): a NaN is outside.
    private static bool Within(double v, double min, double max) => v >= min && v <= max;

    private static void CheckIndex(int index, int count)
    {
        if (index < 0 || index >= count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"Must be in 0..{count - 1}.");
        }
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public int PointCount;
        public int Periods;
        public int Progress;
        public int Prefix;
        public bool HasCaption;
        public bool NoData;
        public bool ShowRaw;
        public bool HasOlsLine;
        public bool HasSmlEstimates;
        public bool IsCompact;
        public int PointsOutside;
        public int SmlOutside;
        public Lab09Axes Axes;
        public double TrueIntercept;
        public double TrueSlope;
        public double OlsIntercept;
        public double OlsSlope;
        public double DecompositionYMax;
        public double SmlSlope;
        public double SmlShift;
        public double RiskFree;
    }
}
