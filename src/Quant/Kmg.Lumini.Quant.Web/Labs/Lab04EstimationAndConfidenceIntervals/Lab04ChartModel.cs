using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One interval of the stack as drawn (spec Q-017, *The stack's drawing*): its row (0 at the top,
/// the newest), the drawn segment <c>[X0, X1]</c> clamped to the stack's axis, an open chevron at
/// an edge where an end is clamped, and its cover flag. An interval wholly beyond one edge is the
/// chevron alone at that edge (<c>X0 = X1</c> = the edge).
/// </summary>
public readonly record struct Lab04StackSegment(
    int Row,
    int Replicate,
    double X0,
    double X1,
    bool Covered,
    bool ChevronAtMin,
    bool ChevronAtMax,
    bool WhollyBeyond);

/// <summary>
/// LAB04's three charts in data units (spec Q-017, *Stage module*, rules 6 and 7): from the shown
/// <see cref="Lab04Snapshot"/> and the computation's running accessors (or
/// <see cref="Lab04Theory"/> alone, the DEC-54 above-level model) to the interval stack (the
/// snapshot's <see cref="Lab04Snapshot.RecentIntervals"/>), the running coverage with its band and
/// theory line, the two running variance means with their theory lines, the axis ranges and the
/// stack's x ticks; packed into the two arrays of <c>draw</c> (layout v9,
/// <see cref="StageLayout.KindIntervals"/>) and read back by <see cref="Unpack"/>. The same model
/// draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Axes</b> (DEC-86, DEC-87), from parameters only. The stack: the range it is given,
/// <see cref="StackRange"/> = <c>[mu - 4 sigma, mu + 4 sigma]</c> unless a mu or sigma drag holds
/// its drag-start range; y 0..100 rows. Coverage: x <c>[1, R]</c>, y <c>[0, 1]</c>. Bias: x
/// <c>[1, R]</c>, y <c>[0, 1.25 sigma^2]</c> (spec Q-045, L4b: a running s^2 above it is clipped
/// without a cue). Every numeric axis labels both its ends (DS-20, spec Q-045 A1): the
/// <c>*LabelTicks</c> members.</para>
/// <para><b>Owned points.</b> <see cref="Update"/> copies every interval reference and every
/// running value (k = 1..prefix) into buffers of its own, so a held view never reads the run; no
/// decimation (R is at most 2 000).</para>
/// <para><b>Compact</b> (a card preview, DEC-92): the stack only - no series, band or small plots
/// (both plot heights 0).</para>
/// </remarks>
public sealed class Lab04ChartModel : ILabChartModel
{
    // ------------------------------------------------------------------------------------------
    // The packing of draw(stageId, geometry, layout) for the intervals kind; the table is
    // StageLayout's. Geometry after the 17-long header, in this order:
    //   IntervalsOffset (= 17)           + 4i : Lower, Upper, Covered (0/1), Replicate   (i < I)
    //   CoverageOffset  (= 17 + 4I)      + i  : RunningCoverage(i + 1)                   (i < P)
    //   UnbiasedOffset  (= Coverage + P) + i  : RunningUnbiasedVariance(i + 1)           (i < P)
    //   BiasedOffset    (= Unbiased + P) + i  : RunningBiasedVariance(i + 1)             (i < P)
    //   BandOffset      (= Biased + P)   + i  : 1.96 sqrt(c (1 - c) / (i + 1))           (i < B)
    //   TickOffset      (= Band + B)     + t  : the stack's x ticks                      (t < T)
    // ------------------------------------------------------------------------------------------

    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = 800;

    /// <summary>The height of each small plot's viewBox (coverage and bias), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The stack's rows: the most recent intervals it shows.</summary>
    public const int StackRows = Lab04.IntervalStackSize;

    /// <summary>The stack's axis is mu plus or minus this many sigma.</summary>
    public const double StackSigmas = 4;

    /// <summary>The z of the coverage band, <c>c +- BandZ sqrt(c (1 - c) / k)</c>.</summary>
    public const double BandZ = 1.96;

    /// <summary>The bias plot's y maximum in variances: <c>1.25 sigma^2</c> (spec Q-045, L4b).</summary>
    public const double BiasYVariances = 1.25;

    /// <summary>The target number of round ticks on the stack's x axis (LAB01's).</summary>
    public const int StackTickTarget = 8;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private readonly ViewList<Lab04Interval> _intervals = new();
    private readonly ViewList<double> _coverage = new();
    private readonly ViewList<double> _unbiased = new();
    private readonly ViewList<double> _biased = new();
    private readonly ViewList<double> _band = new();
    private readonly ViewList<double> _ticks = new();

    // A reusable model's caches: what the band and the ticks were computed for.
    private bool _bandValid;
    private double _bandCoverage;
    private int _bandReplicates;
    private bool _ticksValid;
    private double _ticksXMin;
    private double _ticksXMax;

    private Lab04ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary><c>n</c>, the observations per replicate.</summary>
    public int Observations { get; private set; }

    /// <summary>R, the replicates: the small plots' x maximum.</summary>
    public int Replicates { get; private set; }

    /// <summary>The interval method.</summary>
    public Lab04Method Method { get; private set; }

    /// <summary>The number of replicates shown, <c>r</c>.</summary>
    public int Progress { get; private set; }

    /// <summary>The replicates the drawing covers: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix { get; private set; }

    /// <summary>The completed intervals, <see cref="Prefix"/>.</summary>
    public int Completed => Prefix;

    /// <summary>True when the drawing covers fewer replicates than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>True for the DEC-54 above-level model: axes, theory lines and the band, no intervals or series, a caption.</summary>
    public bool HasCaption { get; private set; }

    /// <summary>The caption of the DEC-54 above-level model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>True for a card preview's model: the stack alone.</summary>
    public bool IsCompact { get; private set; }

    /// <summary>True when the coverage and bias plots are drawn: every model but a compact one.</summary>
    public bool HasSmallPlots => !IsCompact;

    /// <summary>The caption row's note "Last 100 of {completed} intervals" above 100 completed intervals (DS-14, DEC-92); null otherwise.</summary>
    public string? SubsetNote(Lab04Text lab04) => !HasCaption && Completed > StackRows ? lab04.SubsetNote(Completed) : null;

    /// <summary>The stack's x-axis minimum: the given stack range's.</summary>
    public double XMin { get; private set; }

    /// <summary>The stack's x-axis maximum: the given stack range's.</summary>
    public double XMax { get; private set; }

    /// <summary>The stack's y-axis minimum: 0.</summary>
    public double YMin => 0;

    /// <summary>The stack's y-axis maximum: 100 rows.</summary>
    public double YMax => StackRows;

    /// <summary>mu, the stack's theory line.</summary>
    public double Mu { get; private set; }

    /// <summary>The coverage plot's x minimum: 1.</summary>
    public double CoverageXMin => 1;

    /// <summary>The coverage plot's x maximum: R.</summary>
    public double CoverageXMax => Replicates;

    /// <summary>The coverage plot's y minimum: 0.</summary>
    public double CoverageYMin => 0;

    /// <summary>The coverage plot's y maximum: 1.</summary>
    public double CoverageYMax => 1;

    /// <summary>c, the theoretical coverage (<see cref="Lab04Theory.Coverage"/>).</summary>
    public double TheoreticalCoverage { get; private set; }

    /// <summary>The bias plot's x minimum: 1.</summary>
    public double BiasXMin => 1;

    /// <summary>The bias plot's x maximum: R.</summary>
    public double BiasXMax => Replicates;

    /// <summary>The bias plot's y minimum: 0.</summary>
    public double BiasYMin => 0;

    /// <summary>The bias plot's y maximum: <c>1.25 sigma^2</c> (spec Q-045, L4b).</summary>
    public double BiasYMax => BiasYVariances * Variance;

    /// <summary>sigma^2, the expectation of <c>s^2_(n-1)</c>: the dashed theory line.</summary>
    public double Variance { get; private set; }

    /// <summary><c>(n - 1) sigma^2 / n</c>, the expectation of <c>s^2_n</c>: the dotted theory line.</summary>
    public double ExpectedBiasedVariance { get; private set; }

    /// <summary>The confidence level <c>1 - alpha</c>, packed at geometry [16].</summary>
    public double Confidence { get; private set; }

    /// <summary>True when the nominal <c>1 - alpha</c> line is drawn on the coverage plot: under naive z only (DEC-86).</summary>
    public bool HasNominal => Method == Lab04Method.NaiveZ && HasSmallPlots;

    /// <summary>The nominal <c>1 - alpha</c> under naive z; null otherwise.</summary>
    public double? Nominal => HasNominal ? Confidence : null;

    /// <summary>The stacked intervals, oldest first (the snapshot's <see cref="Lab04Snapshot.RecentIntervals"/>).</summary>
    public IReadOnlyList<Lab04Interval> Intervals => _intervals;

    /// <summary>The running coverage at k = 1..P.</summary>
    public IReadOnlyList<double> Coverage => _coverage;

    /// <summary>The running mean of <c>s^2_(n-1)</c> at k = 1..P.</summary>
    public IReadOnlyList<double> UnbiasedVariance => _unbiased;

    /// <summary>The running mean of <c>s^2_n</c> at k = 1..P.</summary>
    public IReadOnlyList<double> BiasedVariance => _biased;

    /// <summary>The band's half-widths <c>1.96 sqrt(c (1 - c) / k)</c> at k = 1..R; empty in a compact model.</summary>
    public IReadOnlyList<double> BandHalfWidths => _band;

    /// <summary>
    /// The stack's axis for <paramref name="parameters"/>: <c>[mu - 4 sigma, mu + 4 sigma]</c>,
    /// independent of n, the confidence, the method, the data and the progress (DEC-87).
    /// </summary>
    public static (double Min, double Max) StackRange(Lab04Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return (parameters.Mu - (StackSigmas * parameters.Sigma), parameters.Mu + (StackSigmas * parameters.Sigma));
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the running series from
    /// <paramref name="computation"/>; the stack's axis is <paramref name="stackRange"/>, or
    /// <see cref="StackRange"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab04ChartModel From(
        Lab04Snapshot snapshot,
        Lab04Parameters parameters,
        ILab04Computation computation,
        (double Min, double Max)? stackRange = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab04ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix,
            stackRange ?? StackRange(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 above-level model of <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run: the axes, the theory lines and the band from <see cref="Lab04Theory.For"/>, no
    /// intervals or series, and the caption when <paramref name="caption"/> (the prerender keeps it;
    /// the live stage passes false).
    /// </summary>
    public static Lab04ChartModel NotComputed(
        Lab04Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        (double Min, double Max)? stackRange = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        var model = new Lab04ChartModel(reusable: false);
        model.Write(snapshot: null, Lab04Theory.For(parameters), parameters, computation: null, progress, progress,
            stackRange ?? StackRange(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab04ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/>, copying every running value up to the snapshot's prefix from
    /// <paramref name="computation"/> into its reused buffers; the stack's axis is
    /// <paramref name="stackRange"/>, packed at geometry [0..1] (DEC-87: the held drag-start range
    /// during a mu or sigma drag). Call it only in a frame that takes the shown result, while the
    /// run is at those inputs. Returns this model.
    /// </summary>
    public Lab04ChartModel Update(
        Lab04Snapshot snapshot,
        Lab04Parameters parameters,
        ILab04Computation computation,
        (double Min, double Max) stackRange,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix, stackRange, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab04ChartModel Copy()
    {
        var copy = new Lab04ChartModel(reusable: false);
        copy.CopyScalarsFrom(this);
        copy._intervals.CopyFrom(_intervals);
        copy._coverage.CopyFrom(_coverage);
        copy._unbiased.CopyFrom(_unbiased);
        copy._biased.CopyFrom(_biased);
        copy._band.CopyFrom(_band);
        copy._ticks.CopyFrom(_ticks);
        return copy;
    }

    /// <summary>The row of interval <paramref name="i"/> (0 at the top): <c>Prefix - 1 - Replicate</c>, so the newest is at the top.</summary>
    public int Row(int i) => Prefix - 1 - _intervals[i].Replicate;

    /// <summary>The stacked intervals as drawn, oldest first: rows, clamped segments, chevrons and cover flags (R4: the flag only).</summary>
    public IReadOnlyList<Lab04StackSegment> Segments()
    {
        var segments = new Lab04StackSegment[_intervals.Count];
        for (var i = 0; i < segments.Length; i++)
        {
            var interval = _intervals[i];
            var row = Row(i);
            if (interval.Upper < XMin)
            {
                segments[i] = new(row, interval.Replicate, XMin, XMin, interval.Covered, true, false, true);
            }
            else if (interval.Lower > XMax)
            {
                segments[i] = new(row, interval.Replicate, XMax, XMax, interval.Covered, false, true, true);
            }
            else
            {
                segments[i] = new(
                    row,
                    interval.Replicate,
                    Math.Max(interval.Lower, XMin),
                    Math.Min(interval.Upper, XMax),
                    interval.Covered,
                    interval.Lower < XMin,
                    interval.Upper > XMax,
                    false);
            }
        }

        return segments;
    }

    /// <summary>The x of a data value on the stack's 800-wide viewBox.</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The x of replicate count <paramref name="k"/> on a small plot's 800-wide viewBox; R = 1 maps over [1, 2].</summary>
    public double SmallPlotViewX(double k) => (k - 1) / (Math.Max(Replicates, 2) - 1) * ViewBoxWidth;

    /// <summary>The y of a coverage on the coverage plot's 400-high viewBox (0 at the top).</summary>
    public double CoverageViewY(double y) => SmallPlotViewBoxHeight - ((y - CoverageYMin) / (CoverageYMax - CoverageYMin) * SmallPlotViewBoxHeight);

    /// <summary>The y of a variance on the bias plot's 400-high viewBox (0 at the top).</summary>
    public double BiasViewY(double y) => SmallPlotViewBoxHeight - ((y - BiasYMin) / (BiasYMax - BiasYMin) * SmallPlotViewBoxHeight);

    /// <summary>The stack's x ticks, the ones packed at <see cref="StageLayout.IntervalsTickOffsetIndex"/>: LAB01's round ticks over the stack range.</summary>
    public IReadOnlyList<double> XTicks() => _ticks.Items.AsSpan(0, _ticks.Count).ToArray();

    /// <summary>The small plots' x ticks, as the module's: LAB02's linear ticks over <c>[1, max(R, 2)]</c>, those at most R.</summary>
    public IReadOnlyList<double> SmallPlotXTicks() =>
        HasSmallPlots ? ChartTicks.For(1, Math.Max(Replicates, 2), target: 8, minStep: 1).Where(tick => tick <= Replicates).ToArray() : [];

    /// <summary>The coverage plot's y ticks: 0, 0.2 .. 1.</summary>
    public IReadOnlyList<double> CoverageYTicks() => HasSmallPlots ? ChartTicks.For(CoverageYMin, CoverageYMax, target: 5) : [];

    /// <summary>The bias plot's y ticks: round ticks over <c>[0, 1.25 sigma^2]</c>, about 5.</summary>
    public IReadOnlyList<double> BiasYTicks() => HasSmallPlots ? ChartTicks.For(BiasYMin, BiasYMax, target: 5) : [];

    // The label ticks (spec Q-045, A1, DS-20): each axis's ticks with each unlabelled axis end
    // added (ChartTicks.WithEnds); an added end gets a label but no grid line.

    /// <summary>The stack's x label ticks: <see cref="XTicks"/> with both ends of <c>[XMin, XMax]</c>.</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>The coverage plot's x label ticks: <see cref="SmallPlotXTicks"/> with both ends of <c>[1, R]</c> (L4d).</summary>
    public IReadOnlyList<double> CoverageXLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(SmallPlotXTicks(), CoverageXMin, CoverageXMax) : [];

    /// <summary>The coverage plot's y label ticks: <see cref="CoverageYTicks"/> with both ends of <c>[0, 1]</c>.</summary>
    public IReadOnlyList<double> CoverageYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(CoverageYTicks(), CoverageYMin, CoverageYMax) : [];

    /// <summary>The bias plot's x label ticks: <see cref="SmallPlotXTicks"/> with both ends of <c>[1, R]</c> (L4d).</summary>
    public IReadOnlyList<double> BiasXLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(SmallPlotXTicks(), BiasXMin, BiasXMax) : [];

    /// <summary>The bias plot's y label ticks: <see cref="BiasYTicks"/> with both ends of <c>[0, 1.25 sigma^2]</c> (L4b).</summary>
    public IReadOnlyList<double> BiasYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(BiasYTicks(), BiasYMin, BiasYMax) : [];

    /// <summary>
    /// The model packed per layout v9's intervals kind into this model's own pack buffers, reused
    /// by every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the
    /// next <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        const int Stride = StageLayout.IntervalsStride;
        var intervalCount = _intervals.Count;
        var p = _coverage.Count;
        var b = _band.Count;
        var intervalsOffset = StageLayout.IntervalsGeometryHeaderLength;
        var coverageOffset = intervalsOffset + (Stride * intervalCount);
        var unbiasedOffset = coverageOffset + p;
        var biasedOffset = unbiasedOffset + p;
        var bandOffset = biasedOffset + p;
        var tickOffset = bandOffset + b;
        var length = tickOffset + _ticks.Count;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindIntervals;
        layout[StageLayout.IntervalsIntervalCountIndex] = intervalCount;
        layout[StageLayout.IntervalsSeriesCountIndex] = p;
        layout[StageLayout.IntervalsBandCountIndex] = b;
        layout[StageLayout.IntervalsReplicatesIndex] = Replicates;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.IntervalsOffsetIndex] = intervalsOffset;
        layout[StageLayout.IntervalsCoverageOffsetIndex] = coverageOffset;
        layout[StageLayout.IntervalsBandOffsetIndex] = bandOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.IntervalsUnbiasedOffsetIndex] = unbiasedOffset;
        layout[StageLayout.IntervalsBiasedOffsetIndex] = biasedOffset;
        layout[StageLayout.IntervalsCoveragePlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.IntervalsBiasPlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.IntervalsHasCaptionIndex] = HasCaption ? 1 : 0;
        layout[StageLayout.IntervalsObservationsIndex] = Observations;
        layout[StageLayout.IntervalsTickCountIndex] = _ticks.Count;
        layout[StageLayout.IntervalsTickOffsetIndex] = tickOffset;
        layout[StageLayout.IntervalsMethodIndex] = Method == Lab04Method.NaiveZ ? StageLayout.IntervalsMethodZ : StageLayout.IntervalsMethodT;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[0] = XMin;
        geometry[1] = XMax;
        geometry[2] = YMin;
        geometry[3] = YMax;
        geometry[StageLayout.IntervalsMuIndex] = Mu;
        geometry[StageLayout.IntervalsCoverageXMinIndex] = CoverageXMin;
        geometry[StageLayout.IntervalsCoverageXMaxIndex] = CoverageXMax;
        geometry[StageLayout.IntervalsCoverageYMinIndex] = CoverageYMin;
        geometry[StageLayout.IntervalsCoverageYMaxIndex] = CoverageYMax;
        geometry[StageLayout.IntervalsTheoreticalCoverageIndex] = TheoreticalCoverage;
        geometry[StageLayout.IntervalsBiasXMinIndex] = BiasXMin;
        geometry[StageLayout.IntervalsBiasXMaxIndex] = BiasXMax;
        geometry[StageLayout.IntervalsBiasYMinIndex] = BiasYMin;
        geometry[StageLayout.IntervalsBiasYMaxIndex] = BiasYMax;
        geometry[StageLayout.IntervalsSigmaSquaredIndex] = Variance;
        geometry[StageLayout.IntervalsBiasedTargetIndex] = ExpectedBiasedVariance;
        geometry[StageLayout.IntervalsNominalIndex] = Confidence;

        var intervals = _intervals.Items;
        for (var i = 0; i < intervalCount; i++)
        {
            var at = intervalsOffset + (Stride * i);
            geometry[at] = intervals[i].Lower;
            geometry[at + 1] = intervals[i].Upper;
            geometry[at + 2] = intervals[i].Covered ? 1 : 0;
            geometry[at + 3] = intervals[i].Replicate;
        }

        _coverage.Items.AsSpan(0, p).CopyTo(geometry.AsSpan(coverageOffset));
        _unbiased.Items.AsSpan(0, p).CopyTo(geometry.AsSpan(unbiasedOffset));
        _biased.Items.AsSpan(0, p).CopyTo(geometry.AsSpan(biasedOffset));
        _band.Items.AsSpan(0, b).CopyTo(geometry.AsSpan(bandOffset));
        _ticks.Items.AsSpan(0, _ticks.Count).CopyTo(geometry.AsSpan(tickOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's intervals kind; anything else throws.</summary>
    public static Lab04ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindIntervals
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.IntervalsIntervalCountIndex] is < 0 or > StackRows
            || layout[StageLayout.IntervalsSeriesCountIndex] < 0
            || layout[StageLayout.IntervalsSeriesCountIndex] > layout[StageLayout.PrefixIndex]
            || layout[StageLayout.IntervalsBandCountIndex] < 0
            || layout[StageLayout.IntervalsReplicatesIndex] < 1
            || layout[StageLayout.IntervalsHasCaptionIndex] is not (0 or 1)
            || layout[StageLayout.IntervalsMethodIndex] is not (StageLayout.IntervalsMethodT or StageLayout.IntervalsMethodZ)
            || layout[StageLayout.IntervalsCoveragePlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.IntervalsBiasPlotHeightIndex] != layout[StageLayout.IntervalsCoveragePlotHeightIndex]
            || layout[StageLayout.IntervalsTickCountIndex] < 0)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        const int Stride = StageLayout.IntervalsStride;
        var intervalCount = layout[StageLayout.IntervalsIntervalCountIndex];
        var p = layout[StageLayout.IntervalsSeriesCountIndex];
        var b = layout[StageLayout.IntervalsBandCountIndex];
        var tickCount = layout[StageLayout.IntervalsTickCountIndex];
        var intervalsOffset = layout[StageLayout.IntervalsOffsetIndex];
        var coverageOffset = layout[StageLayout.IntervalsCoverageOffsetIndex];
        var unbiasedOffset = layout[StageLayout.IntervalsUnbiasedOffsetIndex];
        var biasedOffset = layout[StageLayout.IntervalsBiasedOffsetIndex];
        var bandOffset = layout[StageLayout.IntervalsBandOffsetIndex];
        var tickOffset = layout[StageLayout.IntervalsTickOffsetIndex];
        var compact = layout[StageLayout.IntervalsCoveragePlotHeightIndex] == 0;
        if (intervalsOffset != StageLayout.IntervalsGeometryHeaderLength
            || coverageOffset != intervalsOffset + (Stride * intervalCount)
            || unbiasedOffset != coverageOffset + p
            || biasedOffset != unbiasedOffset + p
            || bandOffset != biasedOffset + p
            || tickOffset != bandOffset + b
            || geometry.Length != tickOffset + tickCount
            || (compact && (p != 0 || b != 0))
            || layout[21] != 0
            || layout[22] != 0
            || layout[23] != 0)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab04ChartModel(reusable: false)
        {
            Observations = layout[StageLayout.IntervalsObservationsIndex],
            Replicates = layout[StageLayout.IntervalsReplicatesIndex],
            Method = layout[StageLayout.IntervalsMethodIndex] == StageLayout.IntervalsMethodZ ? Lab04Method.NaiveZ : Lab04Method.StudentT,
            Progress = layout[StageLayout.ProgressIndex],
            Prefix = layout[StageLayout.PrefixIndex],
            HasCaption = layout[StageLayout.IntervalsHasCaptionIndex] == 1,
            IsCompact = compact,
            XMin = geometry[0],
            XMax = geometry[1],
            Mu = geometry[StageLayout.IntervalsMuIndex],
            TheoreticalCoverage = geometry[StageLayout.IntervalsTheoreticalCoverageIndex],
            Variance = geometry[StageLayout.IntervalsSigmaSquaredIndex],
            ExpectedBiasedVariance = geometry[StageLayout.IntervalsBiasedTargetIndex],
            Confidence = geometry[StageLayout.IntervalsNominalIndex],
        };

        var intervals = model._intervals.Resize(intervalCount);
        for (var i = 0; i < intervalCount; i++)
        {
            var at = intervalsOffset + (Stride * i);
            intervals[i] = new Lab04Interval((int)geometry[at + 3], geometry[at], geometry[at + 1], geometry[at + 2] == 1);
        }

        geometry.Slice(coverageOffset, p).CopyTo(model._coverage.Resize(p));
        geometry.Slice(unbiasedOffset, p).CopyTo(model._unbiased.Resize(p));
        geometry.Slice(biasedOffset, p).CopyTo(model._biased.Resize(p));
        geometry.Slice(bandOffset, b).CopyTo(model._band.Resize(b));
        geometry.Slice(tickOffset, tickCount).CopyTo(model._ticks.Resize(tickCount));
        return model;
    }

    // Writes the charts into this model's buffers: snapshot the stack (null: none), computation the
    // series up to prefix (null or a caption: none), theory and parameters the theory lines and axes.
    private void Write(
        Lab04Snapshot? snapshot,
        Lab04Theory theory,
        Lab04Parameters parameters,
        ILab04Computation? computation,
        int progress,
        int prefix,
        (double Min, double Max) stackRange,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(stackRange.Min) || !double.IsFinite(stackRange.Max) || !(stackRange.Max > stackRange.Min))
        {
            throw new ArgumentException("The stack range must be finite with Max above Min.", nameof(stackRange));
        }

        Observations = parameters.Observations;
        Replicates = parameters.Replicates;
        Method = parameters.Method;
        Progress = progress;
        Prefix = prefix;
        HasCaption = caption;
        IsCompact = compact;
        XMin = stackRange.Min;
        XMax = stackRange.Max;
        Mu = parameters.Mu;
        TheoreticalCoverage = theory.Coverage;
        Variance = theory.Variance;
        ExpectedBiasedVariance = theory.ExpectedBiasedVariance;
        Confidence = parameters.Confidence;

        WriteIntervals(caption ? null : snapshot);
        WriteSeries(caption || compact ? null : computation, prefix);
        WriteBand(compact);
        WriteTicks();
    }

    private void WriteIntervals(Lab04Snapshot? snapshot)
    {
        if (snapshot is null)
        {
            _intervals.Resize(0);
            return;
        }

        var recent = snapshot.RecentIntervals;
        var intervals = _intervals.Resize(recent.Count);
        for (var i = 0; i < recent.Count; i++)
        {
            intervals[i] = recent[i];
        }
    }

    private void WriteSeries(ILab04Computation? computation, int prefix)
    {
        var count = computation is null ? 0 : prefix;
        var coverage = _coverage.Resize(count);
        var unbiased = _unbiased.Resize(count);
        var biased = _biased.Resize(count);
        for (var i = 0; i < count; i++)
        {
            coverage[i] = computation!.RunningCoverage(i + 1);
            unbiased[i] = computation.RunningUnbiasedVariance(i + 1);
            biased[i] = computation.RunningBiasedVariance(i + 1);
        }
    }

    // c +- 1.96 sqrt(c (1 - c) / k) at k = 1..R; kept while c and R stay.
    private void WriteBand(bool compact)
    {
        if (compact)
        {
            _band.Resize(0);
            _bandValid = false;
            return;
        }

        var c = TheoreticalCoverage;
        if (_reusable && _bandValid && _bandCoverage.Equals(c) && _bandReplicates == Replicates)
        {
            return;
        }

        var band = _band.Resize(Replicates);
        var spread = c * (1 - c);
        for (var i = 0; i < Replicates; i++)
        {
            band[i] = BandZ * Math.Sqrt(spread / (i + 1));
        }

        _bandValid = true;
        _bandCoverage = c;
        _bandReplicates = Replicates;
    }

    private void WriteTicks()
    {
        if (_reusable && _ticksValid && _ticksXMin.Equals(XMin) && _ticksXMax.Equals(XMax))
        {
            return;
        }

        var round = ChartTicks.For(XMin, XMax, target: StackTickTarget);
        var ticks = _ticks.Resize(round.Count);
        for (var t = 0; t < round.Count; t++)
        {
            ticks[t] = round[t];
        }

        _ticksValid = true;
        _ticksXMin = XMin;
        _ticksXMax = XMax;
    }

    private void CopyScalarsFrom(Lab04ChartModel other)
    {
        Observations = other.Observations;
        Replicates = other.Replicates;
        Method = other.Method;
        Progress = other.Progress;
        Prefix = other.Prefix;
        HasCaption = other.HasCaption;
        IsCompact = other.IsCompact;
        XMin = other.XMin;
        XMax = other.XMax;
        Mu = other.Mu;
        TheoreticalCoverage = other.TheoreticalCoverage;
        Variance = other.Variance;
        ExpectedBiasedVariance = other.ExpectedBiasedVariance;
        Confidence = other.Confidence;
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
