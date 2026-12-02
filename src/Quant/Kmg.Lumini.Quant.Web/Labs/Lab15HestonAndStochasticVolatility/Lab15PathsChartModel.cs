using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB15's Paths charts in data units (spec Q-070, *The charts*): the spot paths, the variance paths
/// and the terminal distribution of <c>ln S_T</c>, packed into the two arrays of <c>draw</c>
/// (layout v18, <see cref="StageLayout.KindHestonPaths"/>) and read back by <see cref="Unpack"/>.
/// It owns the Paths group of <see cref="Lab15Axes"/> (<see cref="AxesFor"/>, rule 2): the spot and
/// log axes from the parameters only, the variance axis and the histogram's density axis
/// (<see cref="DensityMax"/>) also from the snapshot and the stored paths, which may rescale during
/// playback and a fill (DEC-73). The same model draws the SVG prerender through its projection
/// (<see cref="TimeViewX"/> and the other <c>View</c> methods), which mirrors the module's.
/// </summary>
/// <remarks>
/// <para><b>Paths</b>: the first <c>min(50, Prefix)</c> paths of the prefix (<see cref="DrawnPathCount"/>),
/// each whole from step 0 to <see cref="StepCount"/> at the grid <see cref="Lab06ChartModel.GridFor"/>
/// (at most 800 points, both ends); their spots, variances <c>v+</c> and zero flags are read through
/// <see cref="ILab15Computation"/>'s accessors, never past the drawn paths or the last step. A path
/// whose variance reached 0 is drawn in the highlight role. The SVG stand-in thins the grid further
/// (<see cref="SvgPointIndices"/>; DEC-150, DEC-227).</para>
/// <para><b>Terminal distribution</b>: the 40 bins' shares of all the prefix's paths (ENG-41), the
/// counters of the paths beyond the axis (counted, never dropped), the normal density at the
/// reference volatility at 161 points and the check strike ln K, pinned at the nearer edge with an
/// outward chevron when outside the axis (DEC-584).</para>
/// <para><b>Owned values.</b> The model writes its blocks straight into one geometry buffer of its
/// own at the packed offsets, reused by every <see cref="Update"/> and <see cref="Pack"/>; neither
/// allocates once sized.</para>
/// </remarks>
public sealed class Lab15PathsChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the spot chart's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the variance and terminal charts' viewBoxes, relative to their width (layout [16]).</summary>
    public const int SmallPlotViewBoxHeight = Lab15ChartModel.SmallPlotViewBoxHeight;

    /// <summary>The most paths drawn: the first 50 of the prefix.</summary>
    public const int MaxDrawnPaths = Lab15.DrawnPathCount;

    /// <summary>The terminal histogram's bins.</summary>
    public const int BinCount = StageLayout.HestonPathsBinCount;


    /// <summary>The share of the lognormal below the spot axis's lower end (and above its upper end).</summary>
    public const double SpotTailShare = 0.005;

    /// <summary>The variance axis reaches at least this many times theta.</summary>
    public const double VarianceThetaMultiple = 4;

    /// <summary>The variance axis reaches at least this many times v0.</summary>
    public const double VarianceInitialMultiple = 2;

    /// <summary>The histogram's y maximum is this factor times the larger of the tallest bar and the density's peak (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The normal density's points over the log axis, both ends included.</summary>
    public const int DensityPointCount = StageLayout.HestonPathsDensityPointCount;

    // The geometry's header (StageLayout's kind-18 table); the grid starts after it.
    private const int GridOffset = StageLayout.HestonPathsGeometryHeaderLength;

    // The flags of layout [23], every bit.
    private const int AllFlags = StageLayout.HestonPathsFlagNoData | StageLayout.HestonPathsFlagProvisional
        | StageLayout.HestonPathsFlagKStarBelow | StageLayout.HestonPathsFlagKStarAbove | StageLayout.HestonPathsFlagHasCaption;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private int[] _grid = [];
    private Scalars _s;

    private Lab15PathsChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>The progress shown, in paths: the paths at the playback position.</summary>
    public int Progress => _s.Progress;

    /// <summary>The paths the drawing covers: <see cref="Progress"/>, or N under a preview.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> under a preview: the drawing covers fewer paths than the progress.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag without the Updating hold: the preview's under a preview, else none.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> with no path (above the level, or none ready): the axes, the theta line, the density and the strike only.</summary>
    public bool NoData => _s.NoData;

    /// <summary>
    /// <c>true</c> for the DEC-54 model (<see cref="NotComputed"/>, flag bit 4): the spot plot shows
    /// the above-level caption; never for a snapshot with no paths ready yet.
    /// </summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The total step count, <see cref="Lab15.StepCount"/>.</summary>
    public int StepCount => _s.StepCount;

    /// <summary>G, the grid's points: <c>min(StepCount + 1, 800)</c>.</summary>
    public int GridCount => _grid.Length;

    /// <summary>The grid's points as integer steps, ascending, 0 first and <see cref="StepCount"/> last.</summary>
    public IReadOnlyList<int> Grid => _grid;

    /// <summary>D, the drawn paths: the first <c>min(50, Prefix)</c>; 0 under <see cref="NoData"/>.</summary>
    public int DrawnPathCount => _s.DrawnPathCount;

    /// <summary>The drawn paths whose variance reached 0.</summary>
    public int ZeroPathCount => _s.ZeroPathCount;

    /// <summary>The paths of the prefix whose <c>ln S_T</c> lies below <see cref="LogMin"/>.</summary>
    public int Below => _s.Below;

    /// <summary>The paths of the prefix whose <c>ln S_T</c> lies above <see cref="LogMax"/>.</summary>
    public int Above => _s.Above;

    /// <summary>T, the spot and variance charts' x axis's upper end.</summary>
    public double Maturity => _s.Maturity;

    /// <summary>The spot chart's y axis's lower end.</summary>
    public double SpotMin => _s.SpotMin;

    /// <summary>The spot chart's y axis's upper end.</summary>
    public double SpotMax => _s.SpotMax;

    /// <summary>The variance chart's y axis's upper end (its lower end is 0).</summary>
    public double VarianceMax => _s.VarianceMax;

    /// <summary>The terminal chart's x axis's lower end, <c>ln S_T</c>.</summary>
    public double LogMin => _s.LogMin;

    /// <summary>The terminal chart's x axis's upper end, <c>ln S_T</c>.</summary>
    public double LogMax => _s.LogMax;

    /// <summary>The terminal chart's y axis's upper end, a density.</summary>
    public double DensityAxisMax => _s.DensityMax;

    /// <summary>theta of the shown parameters: the variance chart's reference line.</summary>
    public double Theta => _s.Theta;

    /// <summary>ln K, K = (K/S0) S0 of the shown parameters: the check strike on the terminal chart.</summary>
    public double LogStrike => _s.LogStrike;

    /// <summary><c>true</c> when ln K lies below <see cref="LogMin"/>: the strike is pinned at the left edge, its label pointing left.</summary>
    public bool KStarBelow => LogStrike < LogMin;

    /// <summary><c>true</c> when ln K lies above <see cref="LogMax"/>: the strike is pinned at the right edge, its label pointing right.</summary>
    public bool KStarAbove => LogStrike > LogMax;

    /// <summary>The axes this model is drawn on: the Paths group, the Smile group NaN.</summary>
    public Lab15Axes Axes => new(double.NaN, double.NaN, Maturity, SpotMin, SpotMax, VarianceMax, LogMin, LogMax, DensityAxisMax);

    /// <summary>The counter under the terminal plot's left corner, "{0} below" with a left chevron, or null when none is below or nothing is drawn.</summary>
    public string? BelowLabel(Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return !NoData && Below > 0 ? lab15.Below(Below) : null;
    }

    /// <summary>The counter under the terminal plot's right corner, "above {0}" with a right chevron, or null when none is above or nothing is drawn.</summary>
    public string? AboveLabel(Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return !NoData && Above > 0 ? lab15.Above(Above) : null;
    }

    /// <summary>
    /// The paths area's caption (spec Q-070, Before live, DEC-54): <see cref="LabText.AboveLevelCaption"/>
    /// in the not-computed state, else null. The Paths stage has no compact mode, so it is never compact.
    /// </summary>
    public string? Caption(LabText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return HasCaption ? text.AboveLevelCaption : null;
    }

    /// <summary>The strike's label: "K", or with an outward chevron when it is pinned at an edge (DEC-584).</summary>
    public string StrikeLabel(Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return KStarBelow ? lab15.StrikeBelowLabel : KStarAbove ? lab15.StrikeAboveLabel : lab15.StrikeLabel;
    }

    /// <summary>
    /// The preview tag (DEC-583): "Preview: first {N} of {paths} paths" at 768 px and up,
    /// <see cref="LabText.PreviewTagNarrow"/> below it (<paramref name="wide"/> false), filled as the
    /// stage module fills it; null when not provisional.
    /// </summary>
    public string? PreviewTag(Lab15Text lab15, LabText text, bool wide)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        ArgumentNullException.ThrowIfNull(text);
        return IsProvisional
            ? string.Format(
                CultureInfo.InvariantCulture,
                wide ? lab15.PreviewTagWide : text.PreviewTagNarrow,
                NumberFormat.Prose.Integer(Prefix),
                NumberFormat.Prose.Integer(Progress))
            : null;
    }

    /// <summary>The time of grid point <paramref name="i"/>: its step times T / StepCount.</summary>
    public double GridTime(int i)
    {
        CheckIndex(i, GridCount);
        return _grid[i] * Maturity / StepCount;
    }

    /// <summary>Drawn path <paramref name="path"/>'s spot S at grid point <paramref name="i"/>.</summary>
    public double Spot(int path, int i) => _geometry[PointAt(_s.SpotOffset, path, i)];

    /// <summary>Drawn path <paramref name="path"/>'s variance <c>v+</c> at grid point <paramref name="i"/>.</summary>
    public double Variance(int path, int i) => _geometry[PointAt(_s.VarianceOffset, path, i)];

    /// <summary><c>true</c> when drawn path <paramref name="path"/>'s variance reached 0: it is drawn in the highlight role.</summary>
    public bool ReachedZero(int path)
    {
        CheckIndex(path, DrawnPathCount);
        return _geometry[_s.ZeroFlagsOffset + path] > 0;
    }

    /// <summary>Bin <paramref name="bin"/>'s (0..39) share of the prefix's paths; 0 under <see cref="NoData"/>.</summary>
    public double BinShare(int bin)
    {
        CheckIndex(bin, BinCount);
        return _geometry[_s.BinsOffset + bin];
    }

    /// <summary>Bin <paramref name="bin"/>'s lower edge on the log axis: <c>LogMin + bin w</c>, <c>w = (LogMax - LogMin) / 40</c>.</summary>
    public double BinLow(int bin) => LogMin + ((LogMax - LogMin) * bin / BinCount);

    /// <summary>Bin <paramref name="bin"/>'s height as drawn, a density: its share over the bin width.</summary>
    public double BinDensity(int bin) => BinShare(bin) / ((LogMax - LogMin) / BinCount);

    /// <summary>Point <paramref name="c"/>'s (0..160) <c>ln S_T</c>, evenly spaced over the log axis, both ends included.</summary>
    public double DensityX(int c)
    {
        CheckIndex(c, DensityPointCount);
        return c == DensityPointCount - 1 ? LogMax : LogMin + ((LogMax - LogMin) * c / (DensityPointCount - 1));
    }

    /// <summary>The normal density of <c>ln S_T</c> at the reference volatility at <see cref="DensityX"/>(<paramref name="c"/>).</summary>
    public double Density(int c)
    {
        CheckIndex(c, DensityPointCount);
        return _geometry[_s.DensityOffset + c];
    }

    /// <summary>
    /// The SVG stand-in's grid points (DEC-150, DEC-227): <see cref="Lab06ChartModel.SvgPointIndices"/>
    /// of the grid at <see cref="Lab06ChartModel.StandInMaxPoints"/> (201 in the server prerender,
    /// 51 in the browser's render).
    /// </summary>
    public IReadOnlyList<int> SvgPointIndices(bool interactive) =>
        Lab06ChartModel.SvgPointIndices(GridCount, Lab06ChartModel.StandInMaxPoints(interactive, compact: false));

    /// <summary>A time's x in the spot and variance charts' viewBox, clamped as the module's.</summary>
    public double TimeViewX(double t) => Lab15ChartModel.ClampView(t / Maturity * ViewBoxWidth, ViewBoxWidth);

    /// <summary>A spot's y in the spot chart's viewBox, clamped as the module's.</summary>
    public double SpotViewY(double s) =>
        Lab15ChartModel.ClampView(ViewBoxHeight - ((s - SpotMin) / (SpotMax - SpotMin) * ViewBoxHeight), ViewBoxHeight);

    /// <summary>A variance's y in the variance chart's viewBox, clamped as the module's.</summary>
    public double VarianceViewY(double v) =>
        Lab15ChartModel.ClampView(SmallPlotViewBoxHeight - (v / VarianceMax * SmallPlotViewBoxHeight), SmallPlotViewBoxHeight);

    /// <summary>An <c>ln S_T</c>'s x in the terminal chart's viewBox, clamped as the module's.</summary>
    public double LogViewX(double x) => Lab15ChartModel.ClampView((x - LogMin) / (LogMax - LogMin) * ViewBoxWidth, ViewBoxWidth);

    /// <summary>A density's y in the terminal chart's viewBox, clamped as the module's.</summary>
    public double DensityViewY(double density) =>
        Lab15ChartModel.ClampView(SmallPlotViewBoxHeight - (density / DensityAxisMax * SmallPlotViewBoxHeight), SmallPlotViewBoxHeight);

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>'s Paths shown per <paramref name="parameters"/>,
    /// reading the drawn paths from <paramref name="computation"/>; the axes are
    /// <paramref name="axes"/> when their Paths group is set, else <see cref="AxesFor"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The snapshot holds no Paths snapshot (it is Smile's).</exception>
    public static Lab15PathsChartModel From(
        Lab15Snapshot snapshot, Lab15Parameters parameters, ILab15Computation computation, Lab15Axes? axes = null)
    {
        var model = new Lab15PathsChartModel(reusable: false);
        model.WriteSnapshot(snapshot, parameters, computation, axes);
        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> at <paramref name="progress"/> paths with no
    /// computed data (NoData, the DEC-54 model): the axes, the theta line, the density and the
    /// strike and the above-level caption (<see cref="HasCaption"/>); no path, bar or counter.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static Lab15PathsChartModel NotComputed(Lab15Parameters parameters, int progress, Lab15Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Paths);
        var model = new Lab15PathsChartModel(reusable: false);
        model.Write(null, parameters, null, PathsAxesOr(axes, parameters, null, null), progress, progress, caption: true);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab15PathsChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with <paramref name="snapshot"/>'s Paths shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// drag) when their Paths group is set, else <see cref="AxesFor"/>, reading the drawn paths
    /// from <paramref name="computation"/>. Returns this model; once sized it allocates nothing.
    /// </summary>
    /// <exception cref="InvalidOperationException">This model is not reusable.</exception>
    public Lab15PathsChartModel Update(
        Lab15Snapshot snapshot, Lab15Parameters parameters, ILab15Computation computation, Lab15Axes? axes = null)
    {
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        WriteSnapshot(snapshot, parameters, computation, axes);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab15PathsChartModel Copy() =>
        new(reusable: false) { _s = _s, _grid = _grid, _geometry = _geometry.AsSpan(0, _s.Length).ToArray() };

    /// <summary>
    /// The model packed per layout v18's Heston paths kind into this model's own buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindHestonPaths;
        layout[StageLayout.HestonPathsDrawnPathCountIndex] = DrawnPathCount;
        layout[StageLayout.HestonPathsGridCountIndex] = GridCount;
        layout[StageLayout.HestonPathsBinCountIndex] = BinCount;
        layout[StageLayout.HestonPathsZeroPathCountIndex] = ZeroPathCount;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.HestonPathsSpotOffsetIndex] = _s.SpotOffset;
        layout[StageLayout.HestonPathsVarianceOffsetIndex] = _s.VarianceOffset;
        layout[StageLayout.HestonPathsZeroFlagsOffsetIndex] = _s.ZeroFlagsOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.HestonPathsBinsOffsetIndex] = _s.BinsOffset;
        layout[StageLayout.HestonPathsDensityOffsetIndex] = _s.DensityOffset;
        layout[StageLayout.HestonPathsGridOffsetIndex] = GridOffset;
        layout[StageLayout.HestonPathsStepCountIndex] = StepCount;
        layout[StageLayout.HestonPathsSmallPlotHeightIndex] = SmallPlotViewBoxHeight;
        layout[StageLayout.HestonPathsBelowCountIndex] = Below;
        layout[StageLayout.HestonPathsAboveCountIndex] = Above;
        layout[StageLayout.HestonPathsFlagsIndex] = Flags;
        return new Lab01PackedChart(_geometry.AsSpan(0, _s.Length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v18's Heston paths kind; anything else throws.</summary>
    public static Lab15PathsChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindHestonPaths
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.HestonPathsStepCountIndex] < 1
            || layout[StageLayout.HestonPathsGridCountIndex]
                != Math.Min(layout[StageLayout.HestonPathsStepCountIndex] + 1, Lab06ChartModel.GridMaxPoints)
            || layout[StageLayout.HestonPathsBinCountIndex] != BinCount
            || layout[StageLayout.HestonPathsSmallPlotHeightIndex] != SmallPlotViewBoxHeight
            || layout[StageLayout.HestonPathsBelowCountIndex] < 0
            || layout[StageLayout.HestonPathsAboveCountIndex] < 0
            || layout[StageLayout.HestonPathsFlagsIndex] is < 0 or > AllFlags
            || (layout[StageLayout.TagKindIndex] == (int)StageTagKind.Provisional
                && layout[StageLayout.PrefixIndex] == layout[StageLayout.ProgressIndex])
            || (layout[StageLayout.TagKindIndex] == (int)StageTagKind.None
                && layout[StageLayout.PrefixIndex] < layout[StageLayout.ProgressIndex]))
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var flags = layout[StageLayout.HestonPathsFlagsIndex];
        var noData = (flags & StageLayout.HestonPathsFlagNoData) != 0;
        var prefix = layout[StageLayout.PrefixIndex];
        var d = layout[StageLayout.HestonPathsDrawnPathCountIndex];
        var g = layout[StageLayout.HestonPathsGridCountIndex];
        var s = Offsets(g, d);
        s.Progress = layout[StageLayout.ProgressIndex];
        s.Prefix = prefix;
        s.NoData = noData;
        s.HasCaption = (flags & StageLayout.HestonPathsFlagHasCaption) != 0;
        s.StepCount = layout[StageLayout.HestonPathsStepCountIndex];
        s.DrawnPathCount = d;
        s.ZeroPathCount = layout[StageLayout.HestonPathsZeroPathCountIndex];
        s.Below = layout[StageLayout.HestonPathsBelowCountIndex];
        s.Above = layout[StageLayout.HestonPathsAboveCountIndex];
        if (d != (noData ? 0 : Math.Min(MaxDrawnPaths, prefix))
            || (noData && (s.Below != 0 || s.Above != 0))
            || s.ZeroPathCount is < 0 || s.ZeroPathCount > d
            || layout[StageLayout.HestonPathsGridOffsetIndex] != GridOffset
            || layout[StageLayout.HestonPathsSpotOffsetIndex] != s.SpotOffset
            || layout[StageLayout.HestonPathsVarianceOffsetIndex] != s.VarianceOffset
            || layout[StageLayout.HestonPathsZeroFlagsOffsetIndex] != s.ZeroFlagsOffset
            || layout[StageLayout.HestonPathsBinsOffsetIndex] != s.BinsOffset
            || layout[StageLayout.HestonPathsDensityOffsetIndex] != s.DensityOffset
            || geometry.Length != s.Length)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        s.SpotMin = geometry[StageLayout.HestonPathsSpotMinIndex];
        s.SpotMax = geometry[StageLayout.HestonPathsSpotMaxIndex];
        s.VarianceMax = geometry[StageLayout.HestonPathsVarianceMaxIndex];
        s.Maturity = geometry[StageLayout.HestonPathsMaturityIndex];
        s.LogMin = geometry[StageLayout.HestonPathsLogMinIndex];
        s.LogMax = geometry[StageLayout.HestonPathsLogMaxIndex];
        s.DensityMax = geometry[StageLayout.HestonPathsDensityMaxIndex];
        s.Theta = geometry[StageLayout.HestonPathsThetaIndex];
        s.LogStrike = geometry[StageLayout.HestonPathsLogStrikeIndex];

        var grid = Lab06ChartModel.GridFor(s.StepCount);
        var zeros = 0;
        for (var j = 0; j < d; j++)
        {
            zeros += geometry[s.ZeroFlagsOffset + j] > 0 ? 1 : 0;
        }

        var model = new Lab15PathsChartModel(reusable: false) { _s = s, _grid = grid, _geometry = geometry.ToArray() };
        if (model.Flags != flags || zeros != s.ZeroPathCount)
        {
            throw new ArgumentException("The flags do not match the layout.", nameof(layout));
        }

        for (var i = 0; i < g; i++)
        {
            if (geometry[GridOffset + i] != grid[i])
            {
                throw new ArgumentException("The grid is not the grid of the step count.", nameof(geometry));
            }
        }

        return model;
    }

    // Layout [23]: bits 0-4 (StageLayout.HestonPathsFlag*).
    private int Flags =>
        (NoData ? StageLayout.HestonPathsFlagNoData : 0)
        | (!NoData && IsProvisional ? StageLayout.HestonPathsFlagProvisional : 0)
        | (KStarBelow ? StageLayout.HestonPathsFlagKStarBelow : 0)
        | (KStarAbove ? StageLayout.HestonPathsFlagKStarAbove : 0)
        | (NoData && HasCaption ? StageLayout.HestonPathsFlagHasCaption : 0);

    /// <summary>
    /// The Paths group of the axes for <paramref name="parameters"/> (rule 2): <c>SpotMin</c> and
    /// <c>SpotMax</c> the 0.5 % and 99.5 % quantiles of the lognormal of S_T at the reference
    /// volatility (<see cref="Lab15PathsRun.ReferenceVolatilityFor"/>), with no further headroom;
    /// <c>LogMin</c> and <c>LogMax</c> <see cref="Lab15PathsRun.LogTerminalRangeFor"/>; both from
    /// the parameters only. <c>VarianceMax</c> is the largest of 4 theta, 2 v0 and the largest
    /// <c>v+</c> of <paramref name="snapshot"/>'s drawn paths over every step, read through
    /// <paramref name="computation"/>; <c>DensityMax</c> is <see cref="DensityMax"/> of the
    /// snapshot's histogram. Without a Paths snapshot (or a computation, for the variance) they come
    /// from the parameters alone. The theory is the snapshot's, else <see cref="Lab15Theory.For"/>.
    /// The Smile group is NaN; <c>MaturityMax</c> is T, the time axis.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static Lab15Axes AxesFor(Lab15Parameters parameters, Lab15Snapshot? snapshot, ILab15Computation? computation)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = snapshot?.Theory ?? Lab15Theory.For(parameters);
        var paths = snapshot?.Paths;
        var (mean, deviation) = LogTerminalNormal(parameters, theory);
        var z = Normal.InverseCdf(1 - SpotTailShare);
        var (logMin, logMax) = Lab15PathsRun.LogTerminalRangeFor(parameters, theory);
        return new Lab15Axes(
            double.NaN,
            double.NaN,
            parameters.Maturity,
            Math.Exp(mean - (z * deviation)),
            Math.Exp(mean + (z * deviation)),
            VarianceAxisMax(parameters, paths, computation),
            logMin,
            logMax,
            DensityMax(parameters, theory, paths));
    }

    /// <summary>
    /// The terminal histogram's y maximum (DEC-73, DEC-584): <see cref="Headroom"/> times the larger
    /// of the tallest bar of <paramref name="paths"/>' histogram (<c>count / (k width)</c>, over all
    /// k paths) and the peak of the normal density at the reference volatility over the
    /// <see cref="DensityPointCount"/> points of the log axis; the peak alone without paths.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="theory"/> is null.</exception>
    public static double DensityMax(Lab15Parameters parameters, Lab15Theory theory, Lab15PathsSnapshot? paths)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var (mean, deviation) = LogTerminalNormal(parameters, theory);
        var (lower, upper) = Lab15PathsRun.LogTerminalRangeFor(parameters, theory);
        var largest = 0.0;
        for (var c = 0; c < DensityPointCount; c++)
        {
            var x = c == DensityPointCount - 1 ? upper : lower + ((upper - lower) * c / (DensityPointCount - 1));
            var u = (x - mean) / deviation;
            largest = Math.Max(largest, Math.Exp(-0.5 * u * u) / (deviation * Math.Sqrt(2 * Math.PI)));
        }

        if (paths is not null)
        {
            var histogram = paths.LogTerminal;
            for (var bin = 0; bin < histogram.Counts.Length; bin++)
            {
                var density = histogram.Density(bin);
                if (density.IsDefined)
                {
                    largest = Math.Max(largest, density.Value);
                }
            }
        }

        return Headroom * largest;
    }

    // 4 theta, 2 v0 and the largest v+ of the drawn paths over every step.
    private static double VarianceAxisMax(Lab15Parameters parameters, Lab15PathsSnapshot? paths, ILab15Computation? computation)
    {
        var largest = Math.Max(
            VarianceThetaMultiple * parameters.LongRunVariance, VarianceInitialMultiple * parameters.InitialVariance);
        if (paths is null || computation is null)
        {
            return largest;
        }

        var steps = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
        for (var path = 0; path < paths.DrawnPathCount; path++)
        {
            for (var step = 0; step <= steps; step++)
            {
                largest = Math.Max(largest, computation.Variance(path, step));
            }
        }

        return largest;
    }

    // The reference normal of ln S_T: mean ln S0 + (r - sigma_ref^2 / 2) T, deviation sigma_ref sqrt(T).
    private static (double Mean, double Deviation) LogTerminalNormal(Lab15Parameters parameters, Lab15Theory theory)
    {
        var volatility = Lab15PathsRun.ReferenceVolatilityFor(theory).Value;
        var maturity = parameters.Maturity;
        var mean = Math.Log(parameters.Spot) + ((parameters.Rate - (0.5 * volatility * volatility)) * maturity);
        return (mean, volatility * Math.Sqrt(maturity));
    }

    // The given axes when their Paths group is set (the held drag-start axes), else AxesFor.
    private static Lab15Axes PathsAxesOr(
        Lab15Axes? axes, Lab15Parameters parameters, Lab15Snapshot? snapshot, ILab15Computation? computation) =>
        axes is { } held && double.IsFinite(held.SpotMin) ? held : AxesFor(parameters, snapshot, computation);

    // The block offsets of a geometry with g grid points and d drawn paths (StageLayout's kind-18 table).
    private static Scalars Offsets(int g, int d)
    {
        var spot = GridOffset + g;
        var variance = spot + (d * g);
        var zeroFlags = variance + (d * g);
        var bins = zeroFlags + d;
        var density = bins + BinCount;
        return new Scalars
        {
            SpotOffset = spot,
            VarianceOffset = variance,
            ZeroFlagsOffset = zeroFlags,
            BinsOffset = bins,
            DensityOffset = density,
            Length = density + DensityPointCount,
        };
    }

    private void WriteSnapshot(Lab15Snapshot snapshot, Lab15Parameters parameters, ILab15Computation computation, Lab15Axes? axes)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (snapshot.Paths is null)
        {
            throw new ArgumentException("The snapshot is not the Paths tab's.", nameof(snapshot));
        }

        Write(
            snapshot, parameters, computation, PathsAxesOr(axes, parameters, snapshot, computation), snapshot.Progress, snapshot.Prefix,
            caption: false);
    }

    // Writes the charts into this model's geometry at the packed offsets: the header, the grid, the
    // drawn paths' spots, variances and zero flags read through computation, the bins' shares and
    // the counters of the snapshot's histogram (none without a snapshot or paths: NoData), the
    // density on the axes' log range and the scalars; caption marks the DEC-54 model.
    private void Write(
        Lab15Snapshot? snapshot,
        Lab15Parameters parameters,
        ILab15Computation? computation,
        Lab15Axes axes,
        int progress,
        int prefix,
        bool caption)
    {
        if (!double.IsFinite(axes.MaturityMax) || !(axes.MaturityMax > 0)
            || !double.IsFinite(axes.SpotMin) || !double.IsFinite(axes.SpotMax) || !(axes.SpotMax > axes.SpotMin)
            || !double.IsFinite(axes.VarianceMax) || !(axes.VarianceMax > 0)
            || !double.IsFinite(axes.LogMin) || !double.IsFinite(axes.LogMax) || !(axes.LogMax > axes.LogMin)
            || !double.IsFinite(axes.DensityMax) || !(axes.DensityMax > 0))
        {
            throw new ArgumentException("The Paths axes must be finite, T positive and each maximum above its minimum.", nameof(axes));
        }

        var paths = snapshot?.Paths;
        var noData = paths is null || paths.Prefix == 0;
        var stepCount = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
        if (_grid.Length == 0 || _grid[^1] != stepCount)
        {
            _grid = Lab06ChartModel.GridFor(stepCount);
        }

        var grid = _grid;
        var g = grid.Length;
        var d = noData ? 0 : paths!.DrawnPathCount;
        var s = Offsets(g, d);
        if (_geometry.Length < s.Length)
        {
            _geometry = new double[Math.Max(s.Length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.HestonPathsSpotMinIndex] = axes.SpotMin;
        geometry[StageLayout.HestonPathsSpotMaxIndex] = axes.SpotMax;
        geometry[StageLayout.HestonPathsVarianceMaxIndex] = axes.VarianceMax;
        geometry[StageLayout.HestonPathsMaturityIndex] = axes.MaturityMax;
        geometry[StageLayout.HestonPathsLogMinIndex] = axes.LogMin;
        geometry[StageLayout.HestonPathsLogMaxIndex] = axes.LogMax;
        geometry[StageLayout.HestonPathsDensityMaxIndex] = axes.DensityMax;
        geometry[StageLayout.HestonPathsThetaIndex] = parameters.LongRunVariance;
        geometry[StageLayout.HestonPathsLogStrikeIndex] = Math.Log(parameters.CheckStrike);
        for (var i = 0; i < g; i++)
        {
            geometry[GridOffset + i] = grid[i];
        }

        var zeros = 0;
        for (var j = 0; j < d; j++)
        {
            var spotRow = s.SpotOffset + (j * g);
            var varianceRow = s.VarianceOffset + (j * g);
            for (var i = 0; i < g; i++)
            {
                geometry[spotRow + i] = computation!.Spot(j, grid[i]);
                geometry[varianceRow + i] = computation.Variance(j, grid[i]);
            }

            var reached = computation!.ReachedZero(j);
            geometry[s.ZeroFlagsOffset + j] = reached ? 1 : 0;
            zeros += reached ? 1 : 0;
        }

        // Each bin's share of every path of the prefix (ENG-41), from the counts: no Estimate per frame.
        var histogram = paths?.LogTerminal;
        var counts = noData ? default : histogram!.Counts;
        for (var b = 0; b < BinCount; b++)
        {
            geometry[s.BinsOffset + b] = noData ? 0 : (double)counts[b] / histogram!.Total;
        }

        // The normal density of ln S_T at the reference volatility over the axes' log range.
        var (mean, deviation) = LogTerminalNormal(parameters, snapshot?.Theory ?? Lab15Theory.For(parameters));
        for (var c = 0; c < DensityPointCount; c++)
        {
            var x = c == DensityPointCount - 1 ? axes.LogMax : axes.LogMin + ((axes.LogMax - axes.LogMin) * c / (DensityPointCount - 1));
            var u = (x - mean) / deviation;
            geometry[s.DensityOffset + c] = Math.Exp(-0.5 * u * u) / (deviation * Math.Sqrt(2 * Math.PI));
        }

        s.Progress = progress;
        s.Prefix = prefix;
        s.NoData = noData;
        s.HasCaption = caption && noData;
        s.StepCount = stepCount;
        s.DrawnPathCount = d;
        s.ZeroPathCount = zeros;
        s.Below = noData ? 0 : (int)histogram!.Below;
        s.Above = noData ? 0 : (int)histogram!.Above;
        s.Maturity = axes.MaturityMax;
        s.SpotMin = axes.SpotMin;
        s.SpotMax = axes.SpotMax;
        s.VarianceMax = axes.VarianceMax;
        s.LogMin = axes.LogMin;
        s.LogMax = axes.LogMax;
        s.DensityMax = axes.DensityMax;
        s.Theta = parameters.LongRunVariance;
        s.LogStrike = Math.Log(parameters.CheckStrike);
        _s = s;
    }

    private int PointAt(int offset, int path, int i)
    {
        CheckIndex(path, DrawnPathCount);
        CheckIndex(i, GridCount);
        return offset + (path * GridCount) + i;
    }

    private static void CheckIndex(int index, int count)
    {
        if (index < 0 || index >= count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be in 0..{count - 1}.");
        }
    }

    // The model's scalars and its blocks' offsets, set together by one write.
    private struct Scalars
    {
        public int Progress;
        public int Prefix;
        public bool NoData;
        public bool HasCaption;
        public int StepCount;
        public int DrawnPathCount;
        public int ZeroPathCount;
        public int Below;
        public int Above;
        public double Maturity;
        public double SpotMin;
        public double SpotMax;
        public double VarianceMax;
        public double LogMin;
        public double LogMax;
        public double DensityMax;
        public double Theta;
        public double LogStrike;
        public int SpotOffset;
        public int VarianceOffset;
        public int ZeroFlagsOffset;
        public int BinsOffset;
        public int DensityOffset;
        public int Length;
    }
}
