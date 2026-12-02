using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The axes LAB15's charts are drawn on, held together in one struct as <see cref="Lab10Axes"/>, so
/// a model drag holds every group at its start. The Smile group (spec Q-069, *The per-lab
/// contract*, rule 3; <see cref="Lab15ChartModel.AxesFor"/>): the volatility range of the smile's
/// and the term structure's y axis and of the surface's colour scale, as fractions. <c>MaturityMax</c>
/// = T, the term structure's x axis, the surface's y axis and the Paths charts' time axis. The
/// Paths group (spec Q-070, *The per-lab contract*, rule 2; <see cref="Lab15PathsChartModel.AxesFor"/>),
/// NaN where it is not set, as the Smile group is on Paths.
/// </summary>
/// <param name="VolatilityMin">The Smile charts' lowest volatility (a fraction); NaN on Paths.</param>
/// <param name="VolatilityMax">The Smile charts' highest volatility (a fraction); NaN on Paths.</param>
/// <param name="MaturityMax">T.</param>
/// <param name="SpotMin">The spot paths' lowest spot, the lognormal's 0.5 % quantile at the reference volatility.</param>
/// <param name="SpotMax">The spot paths' highest spot, the lognormal's 99.5 % quantile at the reference volatility.</param>
/// <param name="VarianceMax">The variance paths' highest variance (its lowest is 0): the largest of 4 theta, 2 v0 and the stored paths' v+.</param>
/// <param name="LogMin">The terminal histogram's lowest ln S_T, <see cref="Lab15PathsRun.LogTerminalRangeFor"/>.</param>
/// <param name="LogMax">The terminal histogram's highest ln S_T, <see cref="Lab15PathsRun.LogTerminalRangeFor"/>.</param>
/// <param name="DensityMax">The terminal histogram's highest density, <see cref="Lab15PathsChartModel.DensityMax"/>.</param>
public readonly record struct Lab15Axes(
    double VolatilityMin,
    double VolatilityMax,
    double MaturityMax,
    double SpotMin = double.NaN,
    double SpotMax = double.NaN,
    double VarianceMax = double.NaN,
    double LogMin = double.NaN,
    double LogMax = double.NaN,
    double DensityMax = double.NaN);

/// <summary>
/// LAB15's Smile charts in data units (spec Q-069, *The charts*, *Stage module: the smile kind*,
/// rules 1 and 3): from a <see cref="Lab15Snapshot"/> (or the parameters alone, NoData) to the
/// three smiles at T/4, T/2 and T over the 57 strikes, the 40-point term structure, the 20 x 29
/// surface, the at-the-money and skew markers, the undefined count and the flags; packed into the
/// two arrays of <c>draw</c> (layout v17, <see cref="StageLayout.KindSmile"/>) and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender through its projection
/// (<see cref="SmileViewX"/> and the other <c>View</c> methods), which mirrors the module's.
/// </summary>
/// <remarks>
/// <para><b>Held panels</b> (rule 1, DEC-531 as amended): a reusable model keeps the last complete
/// smile (with its term structure) and the last complete surface it was given. While the drawn
/// snapshot's prefix is below 40 (<see cref="HoldsSmile"/>) the smile, the term structure and the
/// surface are drawn from the held ones; while it is below 41 (<see cref="HoldsSurface"/>) the
/// surface is. During a continuous move (<c>markHeld</c>) each held panel is marked
/// (<see cref="MarksHeldSmile"/>, <see cref="MarksHeldSurface"/>): the module dims and tags it and
/// the stage-level tag is none; after a discrete change it is drawn behind, unmarked (DEC-46).</para>
/// <para><b>Axes</b> (rule 3): x fixed at [0.7, 1.4]; the volatility axis and T from
/// <see cref="AxesFor"/>, or the held drag-start axes; a value beyond them is clipped by the
/// module, never moved.</para>
/// <para><b>Owned values.</b> The model writes its blocks into one geometry buffer of its own,
/// reused by every <see cref="Update"/> and <see cref="Pack"/>; neither allocates.</para>
/// <para><b>Tabs</b> (spec Q-070, *The charts*): on Paths the model dispatches to a
/// <see cref="Lab15PathsChartModel"/> (<see cref="Paths"/>, layout v18,
/// <see cref="StageLayout.KindHestonPaths"/>), as <see cref="Lab10ChartModel"/> dispatches on its
/// tab; a reusable model keeps one reusable Paths model, made at its first Paths update, so a tab
/// switch reuses its buffers. The Smile members describe the last Smile chart; on Paths the
/// progress, the prefix, the tag, NoData and the axes are the Paths model's and no panel is held.</para>
/// </remarks>
public sealed class Lab15ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the smile chart's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the term structure's and the surface's viewBoxes, relative to their width (layout [16]).</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The small plots' least height in rem (smile.js SmallPlotMinRem, as LAB12's).</summary>
    public const double SmallPlotMinRem = 8;

    /// <summary>The smile's strikes, K/S0 = 0.7 to 1.4 in steps of 1/80.</summary>
    public const int SmileStrikeCount = Lab15.SmileStrikeCount;

    /// <summary>The smile's maturities: T/4, T/2 and T.</summary>
    public const int SmileMaturityCount = 3;

    /// <summary>The term structure's points, at maturities T j / 40.</summary>
    public const int TermPointCount = Lab15.TermPointCount;

    /// <summary>The surface's strikes, K/S0 = 0.7 to 1.4 in steps of 0.025.</summary>
    public const int SurfaceStrikeCount = Lab15.SurfaceStrikeCount;

    /// <summary>The surface's maturities, T j / 20.</summary>
    public const int SurfaceMaturityCount = Lab15.SurfaceMaturityCount;

    /// <summary>The x axes' lower end, K/S0.</summary>
    public const double MoneynessMin = Lab15.MoneynessLow;

    /// <summary>The x axes' upper end, K/S0.</summary>
    public const double MoneynessMax = Lab15.MoneynessHigh;

    /// <summary>The share of the volatility span added at each end of the axis (as LAB11's slice).</summary>
    public const double PaddingShare = Lab11ChartModel.SlicePaddingShare;

    /// <summary>The volatility axis's lower end with no defined value (10 %).</summary>
    public const double NoDataVolatilityMin = 0.1;

    /// <summary>The volatility axis's upper end with no defined value (30 %).</summary>
    public const double NoDataVolatilityMax = 0.3;

    /// <summary>A viewBox coordinate is clamped to this far past its plot (lab-stage/core.js MaxOverflow).</summary>
    public const double MaxOverflow = 1e5;

    /// <summary>The smile's grid strike at K/S0 = 0.9, the skew's low point: (56 + 16) / 80.</summary>
    public const int SkewLowStrike = 16;

    /// <summary>The smile's grid strike at K/S0 = 1.1, the skew's high point: (56 + 32) / 80.</summary>
    public const int SkewHighStrike = 32;

    // The axes are rounded out to whole percent; a quotient within this of a whole number is that number.
    private const double Percent = 100;
    private const double Tolerance = 1e-9;

    // The smile row of T (maturity-major: T/4, T/2, T).
    private const int LongestSmileRow = SmileMaturityCount - 1;

    // The geometry's blocks (StageLayout's kind-17 table): fixed counts, so fixed offsets.
    private const int SmileOffset = StageLayout.SmileGeometryHeaderLength;
    private const int TermOffset = SmileOffset + (SmileMaturityCount * SmileStrikeCount);
    private const int SurfaceOffset = TermOffset + (StageLayout.SmileTermStride * TermPointCount);
    private const int MarkersOffset = SurfaceOffset + (SurfaceMaturityCount * SurfaceStrikeCount);
    private const int GeometryLength = MarkersOffset + StageLayout.SmileMarkerCount;

    // The flags of layout [23], every bit.
    private const int AllFlags = StageLayout.SmileFlagNoData | StageLayout.SmileFlagHasUndefined | StageLayout.SmileFlagCompact
        | StageLayout.SmileFlagSurfaceHeld | StageLayout.SmileFlagSmileHeld;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _geometry = new double[GeometryLength];
    private Lab15Smile? _smile;
    private Lab15Surface? _surface;
    private Scalars _s;
    private Lab15PathsChartModel? _reusablePaths;
    private Lab15PathsChartModel? _paths;

    private Lab15ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>The tab drawn: <see cref="Lab15Tab.Paths"/> while it holds a <see cref="Paths"/> chart, else <see cref="Lab15Tab.Smile"/>.</summary>
    public Lab15Tab Tab => _paths is null ? Lab15Tab.Smile : Lab15Tab.Paths;

    /// <summary>The Paths charts (spec Q-070); null on Smile.</summary>
    public Lab15PathsChartModel? Paths => _paths;

    /// <summary>The progress shown: on Smile the run's items (41), on Paths the paths.</summary>
    public int Progress => _paths?.Progress ?? _s.Progress;

    /// <summary>The prefix drawn: on Smile the items ready of the drawn snapshot (below 40 while the smile is held, 40 while only the surface is, else 41), on Paths the paths.</summary>
    public int Prefix => _paths?.Prefix ?? _s.Prefix;

    /// <summary><c>true</c> when the smile and the term structure (and the surface) are drawn from the held ones: <see cref="Prefix"/> below 40; never on Paths.</summary>
    public bool HoldsSmile => _paths is null && Prefix < Lab15Run.SmileMaturityItemCount;

    /// <summary><c>true</c> when the surface is drawn from the held one: <see cref="Prefix"/> below 41; never on Paths. <see cref="HoldsSmile"/> implies it.</summary>
    public bool HoldsSurface => _paths is null && Prefix < Lab15Run.SmileMax;

    /// <summary><c>true</c> when the held smile and term structure are dimmed and tagged: held during a continuous move; never on Paths.</summary>
    public bool MarksHeldSmile => _paths is null && _s.MarksHeldSmile;

    /// <summary><c>true</c> when the held surface is dimmed and tagged: held during a continuous move; never on Paths.</summary>
    public bool MarksHeldSurface => _paths is null && _s.MarksHeldSurface;

    /// <summary>
    /// The stage-level tag without the Updating hold: on Smile always none - a held panel carries
    /// its own tag (rule 1) and a drag draws no preview tag; on Paths the Paths model's (the preview's).
    /// </summary>
    public StageTagKind TagKind => _paths?.TagKind ?? StageTagKind.None;

    /// <summary><c>true</c> with nothing drawn: on Smile no defined volatility, on Paths no path.</summary>
    public bool NoData => _paths?.NoData ?? _s.NoData;

    /// <summary><c>true</c> in compact mode: the three smiles only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>Both small plots' height in viewBox units (layout [16]); 0 in compact mode.</summary>
    public int SmallPlotHeight => IsCompact ? 0 : SmallPlotViewBoxHeight;

    /// <summary>The drawn surface's cells without an implied volatility.</summary>
    public int UndefinedCount => _s.UndefinedCount;

    /// <summary><c>true</c> when the drawn surface has a masked cell: the caption counts them.</summary>
    public bool HasUndefined => UndefinedCount > 0;

    /// <summary>The caption under the surface (<see cref="Lab15Text.UndefinedCaption"/>), or <c>null</c> with no masked cell.</summary>
    public string? Caption(Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return HasUndefined ? lab15.UndefinedCaption(UndefinedCount) : null;
    }

    /// <summary>The volatility axis's lower end (a fraction).</summary>
    public double VolatilityMin => _s.VolatilityMin;

    /// <summary>The volatility axis's upper end (a fraction).</summary>
    public double VolatilityMax => _s.VolatilityMax;

    /// <summary>T: the term structure's x axis's and the surface's y axis's upper end.</summary>
    public double MaturityMax => _s.MaturityMax;

    /// <summary>The axes this model is drawn on: on Paths the Paths model's.</summary>
    public Lab15Axes Axes => _paths?.Axes ?? new(VolatilityMin, VolatilityMax, MaturityMax);

    /// <summary>sqrt(theta) of the shown parameters: the term structure's long-run line.</summary>
    public double RootTheta => _s.RootTheta;

    /// <summary>sqrt(v0) of the shown parameters: the term structure's dot at maturity 0.</summary>
    public double RootV0 => _s.RootV0;

    /// <summary>The surface's colour range's lower end (= the volatility axis's).</summary>
    public double ScaleMin => VolatilityMin;

    /// <summary>The surface's colour range's upper end (= the volatility axis's).</summary>
    public double ScaleMax => VolatilityMax;

    /// <summary>The drawn smile: the snapshot's, or the held one; <c>null</c> when none was given (and on an unpacked model).</summary>
    public Lab15Smile? Smile => _smile;

    /// <summary>The drawn surface: the snapshot's, or the held one; <c>null</c> when none was given (and on an unpacked model).</summary>
    public Lab15Surface? Surface => _surface;

    /// <summary>
    /// The axes for <paramref name="parameters"/> with <paramref name="snapshot"/>'s smile and the
    /// drawn <paramref name="surface"/> (the held one during a drag): the union of their defined
    /// volatility ranges with sqrt(theta) and sqrt(v0), plus <see cref="PaddingShare"/> of its span
    /// at each end, rounded out to whole percent and never below 0 (a span that rounds to nothing
    /// is widened by one percent at each end); with no defined value 10 % to 30 %. MaturityMax is T.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static Lab15Axes AxesFor(Lab15Parameters parameters, Lab15Snapshot? snapshot, Lab15Surface? surface)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var smileRange = snapshot?.Smile?.VolatilityRange;
        var surfaceRange = surface?.VolatilityRange;
        if (smileRange is null && surfaceRange is null)
        {
            return new Lab15Axes(NoDataVolatilityMin, NoDataVolatilityMax, parameters.Maturity);
        }

        var rootTheta = Math.Sqrt(parameters.LongRunVariance);
        var rootV0 = Math.Sqrt(parameters.InitialVariance);
        var min = Math.Min(rootTheta, rootV0);
        var max = Math.Max(rootTheta, rootV0);
        if (smileRange is { } s)
        {
            min = Math.Min(min, s.Min);
            max = Math.Max(max, s.Max);
        }

        if (surfaceRange is { } f)
        {
            min = Math.Min(min, f.Min);
            max = Math.Max(max, f.Max);
        }

        var pad = PaddingShare * (max - min);
        var low = Math.Max(0, Math.Floor(((min - pad) * Percent) + Tolerance));
        var high = Math.Ceiling(((max + pad) * Percent) - Tolerance);
        if (high <= low)
        {
            low = Math.Max(0, low - 1);
            high += 1;
        }

        return new Lab15Axes(low / Percent, high / Percent, parameters.Maturity);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/> shown per <paramref name="parameters"/> on
    /// <paramref name="axes"/>, or <see cref="AxesFor"/> of the snapshot and its surface. Nothing is
    /// held: a smile or surface the snapshot does not hold is not drawn. On Paths it is
    /// <see cref="Lab15PathsChartModel.From"/>, reading the drawn paths from
    /// <paramref name="computation"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The snapshot is another tab's than the parameters'.</exception>
    /// <exception cref="ArgumentNullException">On Paths, <paramref name="computation"/> is null.</exception>
    public static Lab15ChartModel From(
        Lab15Snapshot snapshot,
        Lab15Parameters parameters,
        Lab15Axes? axes = null,
        bool compact = false,
        bool markHeld = false,
        ILab15Computation? computation = null)
    {
        var model = new Lab15ChartModel(reusable: false);
        if (IsPaths(snapshot, parameters))
        {
            ArgumentNullException.ThrowIfNull(computation);
            model._paths = Lab15PathsChartModel.From(snapshot, parameters, computation, axes);
        }
        else
        {
            model.WriteSnapshot(snapshot, parameters, axes, compact, markHeld);
        }

        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> with nothing computed (NoData, the DEC-54 model):
    /// on Smile the axes, sqrt(theta) and sqrt(v0); no smile, term structure or surface, the progress
    /// and the prefix at 41 and no tag. On Paths <see cref="Lab15PathsChartModel.NotComputed"/> at
    /// <paramref name="progress"/> paths (default: every path).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static Lab15ChartModel NotComputed(
        Lab15Parameters parameters, Lab15Axes? axes = null, bool compact = false, int? progress = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab15ChartModel(reusable: false);
        if (parameters.Tab == Lab15Tab.Paths)
        {
            model._paths = Lab15PathsChartModel.NotComputed(parameters, progress ?? parameters.Paths, axes);
        }
        else
        {
            model.Write(null, parameters, axes ?? AxesFor(parameters, null, null), compact, markHeld: false);
        }

        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab15ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), or <see cref="AxesFor"/> of the snapshot and the drawn surface. A smile or a
    /// surface the snapshot does not hold yet is drawn from the last one this model was given; with
    /// <paramref name="markHeld"/> (a continuous move) each held panel is marked. Returns this
    /// model; it allocates nothing. On Paths it rewrites its reusable Paths model
    /// (<see cref="Lab15PathsChartModel.Update"/>), reading the drawn paths from
    /// <paramref name="computation"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">This model is not reusable.</exception>
    /// <exception cref="ArgumentException">The snapshot is another tab's than the parameters'.</exception>
    /// <exception cref="ArgumentNullException">On Paths, <paramref name="computation"/> is null.</exception>
    public Lab15ChartModel Update(
        Lab15Snapshot snapshot,
        Lab15Parameters parameters,
        Lab15Axes? axes = null,
        bool compact = false,
        bool markHeld = false,
        ILab15Computation? computation = null)
    {
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        if (IsPaths(snapshot, parameters))
        {
            ArgumentNullException.ThrowIfNull(computation);
            _paths = (_reusablePaths ??= Lab15PathsChartModel.Reusable()).Update(snapshot, parameters, computation, axes);
        }
        else
        {
            _paths = null;
            WriteSnapshot(snapshot, parameters, axes, compact, markHeld);
        }

        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab15ChartModel Copy()
    {
        var copy = new Lab15ChartModel(reusable: false) { _s = _s, _smile = _smile, _surface = _surface, _paths = _paths?.Copy() };
        Array.Copy(_geometry, copy._geometry, GeometryLength);
        return copy;
    }

    /// <summary>Strike <paramref name="i"/>'s (0..56) K/S0 on the smile chart, as the module spaces it.</summary>
    public static double SmileMoneyness(int i)
    {
        CheckIndex(i, SmileStrikeCount);
        return MoneynessMin + ((MoneynessMax - MoneynessMin) * i / (SmileStrikeCount - 1));
    }

    /// <summary>The implied volatility at smile maturity <paramref name="m"/> (0 T/4, 1 T/2, 2 T) and strike <paramref name="i"/>; NaN a gap.</summary>
    public double SmileVolatility(int m, int i)
    {
        CheckIndex(m, SmileMaturityCount);
        CheckIndex(i, SmileStrikeCount);
        return _geometry[SmileOffset + (m * SmileStrikeCount) + i];
    }

    /// <summary>Term point <paramref name="j"/>'s (1..40) maturity, T j / 40 of the drawn smile.</summary>
    public double TermMaturity(int j) => _geometry[TermAt(j)];

    /// <summary>Term point <paramref name="j"/>'s (1..40) at-the-money implied volatility; NaN a gap.</summary>
    public double TermVolatility(int j) => _geometry[TermAt(j) + 1];

    /// <summary>Surface cell (<paramref name="j"/>, <paramref name="i"/>)'s (j 1..20, i 0..28) implied volatility; NaN masked.</summary>
    public double SurfaceVolatility(int j, int i) => _geometry[SurfaceAt(j, i)];

    /// <summary><c>true</c> when surface cell (<paramref name="j"/>, <paramref name="i"/>) is masked (hatched); never under NoData.</summary>
    public bool IsMasked(int j, int i) => !NoData && double.IsNaN(SurfaceVolatility(j, i));

    /// <summary>
    /// Surface cell (<paramref name="j"/>, <paramref name="i"/>)'s extent: K/S0 = 0.7 + 0.025 i
    /// +- 0.0125 clipped to [0.7, 1.4], and T from MaturityMax (j - 1) / 20 to MaturityMax j / 20.
    /// </summary>
    public (double MoneynessLow, double MoneynessHigh, double MaturityLow, double MaturityHigh) SurfaceCell(int j, int i)
    {
        _ = SurfaceAt(j, i);
        var step = (MoneynessMax - MoneynessMin) / (SurfaceStrikeCount - 1);
        var centre = MoneynessMin + (step * i);
        return (
            Math.Max(MoneynessMin, centre - (step / 2)),
            Math.Min(MoneynessMax, centre + (step / 2)),
            MaturityMax * (j - 1) / SurfaceMaturityCount,
            MaturityMax * j / SurfaceMaturityCount);
    }

    /// <summary>
    /// Surface cell (<paramref name="j"/>, <paramref name="i"/>)'s heat stop over
    /// [<see cref="ScaleMin"/>, <see cref="ScaleMax"/>] (<see cref="Lab11ChartModel.HeatStop"/>), or -1 when masked.
    /// </summary>
    public int HeatStop(int j, int i)
    {
        var value = SurfaceVolatility(j, i);
        return double.IsNaN(value) ? -1 : Lab11ChartModel.HeatStop(value, ScaleMin, ScaleMax);
    }

    /// <summary>The at-the-money implied volatility at T (marker 0); NaN when undefined.</summary>
    public double AtmVolatility => _geometry[MarkersOffset];

    /// <summary>The implied volatility at 0.9 S0 and T (marker 1, the skew's low point); NaN when undefined.</summary>
    public double SkewLowVolatility => _geometry[MarkersOffset + 1];

    /// <summary>The implied volatility at 1.1 S0 and T (marker 2, the skew's high point); NaN when undefined.</summary>
    public double SkewHighVolatility => _geometry[MarkersOffset + 2];

    /// <summary>A viewBox coordinate kept within <see cref="MaxOverflow"/> of its plot of <paramref name="size"/> (core.js clampView).</summary>
    public static double ClampView(double value, double size) => Math.Min(Math.Max(value, -MaxOverflow), size + MaxOverflow);

    /// <summary>The viewBox x of <paramref name="moneyness"/> (K/S0) on the smile chart and the surface.</summary>
    public static double SmileViewX(double moneyness) =>
        ClampView((moneyness - MoneynessMin) / (MoneynessMax - MoneynessMin) * ViewBoxWidth, ViewBoxWidth);

    /// <summary>The viewBox y of <paramref name="volatility"/> on the smile chart.</summary>
    public double SmileViewY(double volatility) =>
        ClampView(ViewBoxHeight - ((volatility - VolatilityMin) / (VolatilityMax - VolatilityMin) * ViewBoxHeight), ViewBoxHeight);

    /// <summary>The viewBox x of <paramref name="maturity"/> on the term structure, over [0, MaturityMax].</summary>
    public double TermViewX(double maturity) => ClampView(maturity / MaturityMax * ViewBoxWidth, ViewBoxWidth);

    /// <summary>The viewBox y of <paramref name="volatility"/> on the term structure.</summary>
    public double TermViewY(double volatility)
    {
        const double Height = SmallPlotViewBoxHeight;
        return ClampView(Height - ((volatility - VolatilityMin) / (VolatilityMax - VolatilityMin) * Height), Height);
    }

    /// <summary>The viewBox y of <paramref name="maturity"/> on the surface, over [0, MaturityMax], upward.</summary>
    public double SurfaceViewY(double maturity)
    {
        const double Height = SmallPlotViewBoxHeight;
        return ClampView(Height - (maturity / MaturityMax * Height), Height);
    }

    /// <summary>
    /// The model packed per layout v17's smile kind into this model's own pack buffers, reused by
    /// every pack: the geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. A marked held panel sets its
    /// flag and the tag is none; otherwise the tag is <see cref="StageTagKind.Updating"/> when
    /// <paramref name="updating"/>, else none.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        if (_paths is { } paths)
        {
            return paths.Pack(updating);
        }

        var layout = _layout;
        Array.Clear(layout);
        var marked = MarksHeldSmile || MarksHeldSurface;
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindSmile;
        layout[StageLayout.SmileStrikeCountIndex] = SmileStrikeCount;
        layout[StageLayout.SmileMaturityCountIndex] = SmileMaturityCount;
        layout[StageLayout.SmileTermPointCountIndex] = TermPointCount;
        layout[StageLayout.SmileSurfaceStrikeCountIndex] = SurfaceStrikeCount;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.SmileSurfaceMaturityCountIndex] = SurfaceMaturityCount;
        layout[StageLayout.SmileUndefinedCountIndex] = UndefinedCount;
        layout[StageLayout.SmileOffsetIndex] = SmileOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating && !marked ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.SmileTermOffsetIndex] = TermOffset;
        layout[StageLayout.SmileSurfaceOffsetIndex] = SurfaceOffset;
        layout[StageLayout.SmileMarkersOffsetIndex] = MarkersOffset;
        layout[StageLayout.SmileSmallPlotHeightIndex] = SmallPlotHeight;
        layout[StageLayout.SmileFlagsIndex] = Flags;

        var geometry = _geometry;
        geometry[StageLayout.SmileMoneynessMinIndex] = MoneynessMin;
        geometry[StageLayout.SmileMoneynessMaxIndex] = MoneynessMax;
        geometry[StageLayout.SmileVolatilityMinIndex] = VolatilityMin;
        geometry[StageLayout.SmileVolatilityMaxIndex] = VolatilityMax;
        geometry[StageLayout.SmileMaturityMaxIndex] = MaturityMax;
        geometry[StageLayout.SmileRootThetaIndex] = RootTheta;
        geometry[StageLayout.SmileRootV0Index] = RootV0;
        geometry[StageLayout.SmileScaleMinIndex] = ScaleMin;
        geometry[StageLayout.SmileScaleMaxIndex] = ScaleMax;
        return new Lab01PackedChart(geometry, layout);
    }

    /// <summary>
    /// Reads an immutable model back from arrays packed per layout v18's smile kind, or its Heston
    /// paths kind (<see cref="Lab15PathsChartModel.Unpack"/>); anything else throws.
    /// </summary>
    public static Lab15ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length == StageLayout.LayoutLength && layout[StageLayout.KindIndex] == StageLayout.KindHestonPaths)
        {
            return new Lab15ChartModel(reusable: false) { _paths = Lab15PathsChartModel.Unpack(geometry, layout) };
        }

        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindSmile
            || layout[StageLayout.TagKindIndex] is not ((int)StageTagKind.None or (int)StageTagKind.Updating)
            || layout[StageLayout.ProgressIndex] < 0
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.SmileStrikeCountIndex] != SmileStrikeCount
            || layout[StageLayout.SmileMaturityCountIndex] != SmileMaturityCount
            || layout[StageLayout.SmileTermPointCountIndex] != TermPointCount
            || layout[StageLayout.SmileSurfaceStrikeCountIndex] != SurfaceStrikeCount
            || layout[StageLayout.SmileSurfaceMaturityCountIndex] != SurfaceMaturityCount
            || layout[StageLayout.SmileUndefinedCountIndex] is < 0 or > SurfaceMaturityCount * SurfaceStrikeCount
            || layout[StageLayout.SmileOffsetIndex] != SmileOffset
            || layout[StageLayout.SmileTermOffsetIndex] != TermOffset
            || layout[StageLayout.SmileSurfaceOffsetIndex] != SurfaceOffset
            || layout[StageLayout.SmileMarkersOffsetIndex] != MarkersOffset
            || layout[StageLayout.SmileSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.SmileFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        if (geometry.Length != GeometryLength
            || geometry[StageLayout.SmileMoneynessMinIndex] != MoneynessMin
            || geometry[StageLayout.SmileMoneynessMaxIndex] != MoneynessMax
            || geometry[StageLayout.SmileScaleMinIndex] != geometry[StageLayout.SmileVolatilityMinIndex]
            || geometry[StageLayout.SmileScaleMaxIndex] != geometry[StageLayout.SmileVolatilityMaxIndex])
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var flags = layout[StageLayout.SmileFlagsIndex];
        var model = new Lab15ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = layout[StageLayout.PrefixIndex],
                NoData = (flags & StageLayout.SmileFlagNoData) != 0,
                IsCompact = layout[StageLayout.SmileSmallPlotHeightIndex] == 0,
                UndefinedCount = layout[StageLayout.SmileUndefinedCountIndex],
                MarksHeldSmile = (flags & StageLayout.SmileFlagSmileHeld) != 0,
                MarksHeldSurface = (flags & StageLayout.SmileFlagSurfaceHeld) != 0,
                VolatilityMin = geometry[StageLayout.SmileVolatilityMinIndex],
                VolatilityMax = geometry[StageLayout.SmileVolatilityMaxIndex],
                MaturityMax = geometry[StageLayout.SmileMaturityMaxIndex],
                RootTheta = geometry[StageLayout.SmileRootThetaIndex],
                RootV0 = geometry[StageLayout.SmileRootV0Index],
            },
        };

        // A mark needs its panel held; the counters and the flags agree.
        if (model.Flags != flags
            || (model.MarksHeldSmile && !model.HoldsSmile)
            || (model.MarksHeldSurface && !model.HoldsSurface)
            || (layout[StageLayout.TagKindIndex] == (int)StageTagKind.Updating && (model.MarksHeldSmile || model.MarksHeldSurface)))
        {
            throw new ArgumentException("The flags do not match the layout.", nameof(layout));
        }

        geometry.CopyTo(model._geometry);
        return model;
    }

    // Layout [23]: bits 0-4 (StageLayout.SmileFlag*).
    private int Flags =>
        (NoData ? StageLayout.SmileFlagNoData : 0)
        | (HasUndefined ? StageLayout.SmileFlagHasUndefined : 0)
        | (IsCompact ? StageLayout.SmileFlagCompact : 0)
        | (MarksHeldSurface ? StageLayout.SmileFlagSurfaceHeld : 0)
        | (MarksHeldSmile ? StageLayout.SmileFlagSmileHeld : 0);

    // Keeps the snapshot's smile and surface when it holds them, then writes the chart from the
    // kept ones on the given axes or the snapshot's own.
    private void WriteSnapshot(Lab15Snapshot snapshot, Lab15Parameters parameters, Lab15Axes? axes, bool compact, bool markHeld)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (snapshot.Smile is { } smile)
        {
            _smile = smile;
        }

        if (snapshot.Surface is { } surface)
        {
            _surface = surface;
        }

        Write(snapshot, parameters, axes ?? AxesFor(parameters, snapshot, _surface), compact, markHeld);
    }

    // Writes the chart into this model's geometry from the kept smile and surface (none without a
    // snapshot): the three smile rows, the term points, the surface cells and the markers, NaN
    // where a value is undefined or nothing is kept; then the scalars.
    private void Write(Lab15Snapshot? snapshot, Lab15Parameters parameters, Lab15Axes axes, bool compact, bool markHeld)
    {
        if (!double.IsFinite(axes.VolatilityMin) || !double.IsFinite(axes.VolatilityMax) || !(axes.VolatilityMax > axes.VolatilityMin)
            || !double.IsFinite(axes.MaturityMax) || !(axes.MaturityMax > 0))
        {
            throw new ArgumentException("The volatility axis must be finite and increasing and T positive.", nameof(axes));
        }

        var smile = snapshot is null ? null : _smile;
        var surface = snapshot is null ? null : _surface;
        var geometry = _geometry;
        for (var m = 0; m < SmileMaturityCount; m++)
        {
            for (var i = 0; i < SmileStrikeCount; i++)
            {
                geometry[SmileOffset + (m * SmileStrikeCount) + i] = smile is null ? double.NaN : ValueOf(smile.Volatility(m, i));
            }
        }

        for (var j = 1; j <= TermPointCount; j++)
        {
            var at = TermOffset + (StageLayout.SmileTermStride * (j - 1));
            geometry[at] = smile is null ? axes.MaturityMax * j / TermPointCount : smile.TermMaturities[j - 1];
            geometry[at + 1] = smile is null ? double.NaN : ValueOf(smile.TermVolatility(j));
        }

        for (var j = 0; j < SurfaceMaturityCount; j++)
        {
            for (var i = 0; i < SurfaceStrikeCount; i++)
            {
                geometry[SurfaceOffset + (j * SurfaceStrikeCount) + i] = surface is null ? double.NaN : ValueOf(surface.Volatility(j, i));
            }
        }

        geometry[MarkersOffset] = smile is null ? double.NaN : ValueOf(smile.AtmVolatility);
        geometry[MarkersOffset + 1] = smile is null ? double.NaN : ValueOf(smile.Volatility(LongestSmileRow, SkewLowStrike));
        geometry[MarkersOffset + 2] = smile is null ? double.NaN : ValueOf(smile.Volatility(LongestSmileRow, SkewHighStrike));

        var progress = snapshot?.Progress ?? Lab15Run.SmileMax;
        var prefix = snapshot?.Prefix ?? progress;
        _s = new Scalars
        {
            Progress = progress,
            Prefix = prefix,
            NoData = smile?.VolatilityRange is null && surface?.VolatilityRange is null,
            IsCompact = compact,
            UndefinedCount = surface?.UndefinedCount ?? 0,
            MarksHeldSmile = markHeld && prefix < Lab15Run.SmileMaturityItemCount,
            MarksHeldSurface = markHeld && prefix < Lab15Run.SmileMax,
            VolatilityMin = axes.VolatilityMin,
            VolatilityMax = axes.VolatilityMax,
            MaturityMax = axes.MaturityMax,
            RootTheta = Math.Sqrt(parameters.LongRunVariance),
            RootV0 = Math.Sqrt(parameters.InitialVariance),
        };
    }

    private static double ValueOf(Estimate estimate) => estimate.IsDefined ? estimate.Value : double.NaN;

    // Whether the snapshot is drawn by the Paths model: the parameters' tab, which the snapshot's must match.
    private static bool IsPaths(Lab15Snapshot snapshot, Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (snapshot.Tab != parameters.Tab)
        {
            throw new ArgumentException("The snapshot is another tab's than the parameters'.", nameof(snapshot));
        }

        return parameters.Tab == Lab15Tab.Paths;
    }

    private static int TermAt(int j)
    {
        CheckIndex(j - 1, TermPointCount);
        return TermOffset + (StageLayout.SmileTermStride * (j - 1));
    }

    private static int SurfaceAt(int j, int i)
    {
        CheckIndex(j - 1, SurfaceMaturityCount);
        CheckIndex(i, SurfaceStrikeCount);
        return SurfaceOffset + ((j - 1) * SurfaceStrikeCount) + i;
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
        public int UndefinedCount;
        public bool MarksHeldSmile;
        public bool MarksHeldSurface;
        public double VolatilityMin;
        public double VolatilityMax;
        public double MaturityMax;
        public double RootTheta;
        public double RootV0;
    }
}
