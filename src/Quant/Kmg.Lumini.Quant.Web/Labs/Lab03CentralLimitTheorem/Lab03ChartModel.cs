using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB03's held chart tops (spec Q-045, A3b, DEC-399): the histogram's y maximum and the Source
/// chart's, each kept by <see cref="ChartTicks.HeldMax"/> while its content stays inside the held
/// band. <see cref="None"/> (NaN) fits a top afresh.
/// </summary>
public readonly record struct Lab03Tops(double Y, double SourceY)
{
    /// <summary>No held top: both fitted afresh.</summary>
    public static Lab03Tops None { get; } = new(double.NaN, double.NaN);
}

/// <summary>
/// LAB03's two charts in data units (spec Q-014, *Stage module*, rules 3, 6 and 7): from a
/// <see cref="Lab03Snapshot"/> (or <see cref="Lab03Theory"/> and <see cref="Lab03Bins"/> alone, the
/// DEC-54 above-level model) and the shown view to the histogram of means - its bars, the normal
/// overlay, the axis ranges and x ticks - and the Source chart under it; packed into the two arrays
/// of <c>draw</c> (layout v9, <see cref="StageLayout.KindMeans"/>) and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Bars.</b> One per bin of the snapshot's <see cref="Lab03Snapshot.Bins"/>, at the bin's
/// edges, height the density <c>count / (total * width)</c> (total counting the replicates below and
/// above the bins too). Under <see cref="Lab03Show.Mean"/> the edges are mapped by
/// <see cref="Lab03Bins.ToRawMean"/> and the density scaled by <c>sqrt(n) / sigma</c> (one over the
/// standard error), so each bar keeps its area. At prefix 0, and in the DEC-54 model, every bin's
/// bar is there with height 0 (LAB01's rule), so the bar count is always the bins'.</para>
/// <para><b>Overlay.</b> 401 points evenly over the x axis: phi(z) under Z; under raw means the
/// same points mapped, N(mu, sigma^2 / n).</para>
/// <para><b>Axes</b> (DEC-70, DEC-73), from the parameters only (the bins and the theory), never
/// from the data or the progress. x: [-4, 4] for a continuous source; for a discrete one widened to
/// the bins' outer edges, never narrower; under raw means mapped by <see cref="Lab03Bins.ToRawMean"/>
/// and clamped to the sample mean's bound (spec Q-045, L3a): [0, .) for an Exponential or Poisson
/// source, [0, trials] for a Binomial one, [a, b] for a Uniform one - exactly at it for a continuous
/// source, half a bin (<c>0.5 / n</c>) outside it for a discrete one, whose bars are centred on the
/// <c>1 / n</c> lattice (A4); the overlay then ends at the bound at its height there. x ticks: every
/// integer inside the axis under Z, <see cref="ChartTicks"/>' round ticks on the raw axis (inside
/// <see cref="XFirst"/>..<see cref="XLast"/> for a discrete source). y: from 0 to
/// <see cref="ChartTicks.HeldMax"/> of the larger of the tallest bar and the overlay's peak (the
/// held top, or <see cref="ChartTicks.FittedMax"/>; spec Q-045, A3, A3b). Each axis is labelled at
/// both ends (A1, A2): the y axes at 0 and their top, the x axes at their ends, or at the outermost
/// support values in view on a discrete axis (A4).</para>
/// <para><b>Source chart</b> (DEC-72), theory only, from the snapshot's
/// <see cref="Lab03Snapshot.Theory"/>: a continuous source as its pdf at 401 points over its
/// <see cref="ContinuousDistribution.BinRange"/>, a discrete one as pmf markers over its
/// <see cref="DiscreteDistribution.DisplayRange"/> (x from <c>lower - 0.5</c> to
/// <c>upper + 0.5</c>, as LAB01's); mu marked; y from 0 to the held or fitted top of its peak. A compact
/// model (a card preview) has no Source chart.</para>
/// <para>The mapping uses the shown snapshot's bins and theory, which are the current parameters'
/// after an affine model change (Q-013's <c>Retarget</c>), so the raw axis and the Source chart
/// follow the parameters while the bars in Z stay.</para>
/// <para><b>Two kinds of model</b> (as LAB01's): <see cref="From"/>, <see cref="NotComputed"/>,
/// <see cref="Copy"/> and <see cref="Unpack"/> make an immutable model; <see cref="Reusable"/>
/// makes the per-frame model a stage frame rewrites with <see cref="Update"/>, in buffers reused
/// across frames, recomputing the overlay, the Source chart and the ticks only when what they
/// depend on changed. Every model packs into buffers of its own, reused by each <see cref="Pack"/>.</para>
/// </remarks>
public sealed class Lab03ChartModel : ILabChartModel
{
    // ------------------------------------------------------------------------------------------
    // The packing of draw(stageId, geometry: Float64 MemoryView, layout: Int32 MemoryView, ...)
    // for the means kind (StageLayout.KindMeans); the table is StageLayout's. In short:
    //
    // layout: [0] Version 5, [1] Kind 3, [2] YAxis 0 (density), [3] BarCount B, [4] OverlayCount P,
    //   [5] 0, [6] Progress, [7] BarsOffset (= 8), [8] OverlayOffset (= 8 + 3B), [9] 0, [10] TagKind,
    //   [11] Prefix, [12] SourceKind, [13] SourcePointCount S, [14] SourceOffset (= OverlayOffset
    //   + 2P), [15] SourcePlotHeight, [16] Show, [17] HasCaption, [18] n, [19] TickCount T,
    //   [20] TickOffset (= SourceOffset + 2S + 1), [21]..[23] 0.
    // geometry: [0..3] the histogram's XMin, XMax, YMin, YMax; [4..7] the Source chart's; the bars
    //   (x0, x1, height), the overlay (x, y), the Source points (x, y), mu, the x ticks.
    // ------------------------------------------------------------------------------------------

    /// <summary>The width of both charts' viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the histogram's viewBox.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the Source chart's viewBox: the smaller chart under the histogram.</summary>
    public const int SourceViewBoxHeight = 200;

    /// <summary>
    /// The least height of the Source plot box, in rem, so the longest word of either Source y
    /// title ("Probability", 4.9em at text-label) fits its span, the plot plus the 1.5rem x-tick
    /// row (DEC-190; the exact need is 4.9em * 0.875 - 1.5rem = 2.79rem). The stage module's
    /// measure() mirrors it (spec Q-025, open question 24).
    /// </summary>
    public const double SourceMinPlotRem = 3;

    /// <summary>The overlay's points, and a continuous Source chart's: 800 / 2 + 1.</summary>
    public const int CurvePointCount = Lab01ChartModel.ContinuousOverlayPointCount;

    /// <summary>The y-axis maximum is this factor times the largest bar or overlay value (LAB01's rule).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The target number of round ticks on the raw axis (as LAB01's x axis).</summary>
    public const int RawTickTarget = 8;

    // Half a bar's slot on an axis of whole support values (spec Q-045, A4): LAB01's.
    private const double SlotHalfWidth = 0.5;

    // A support value within this many lattice steps of an axis end is in view (ChartTicks' tolerance).
    private const double LatticeTolerance = 1e-9;

    private static readonly double InverseRootTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private readonly ViewList<ChartBar> _bars = new();
    private readonly ViewList<ChartPoint> _overlay = new();
    private readonly ViewList<ChartPoint> _source = new();
    private readonly ViewList<double> _ticks = new();

    // A reusable model's caches: what the overlay, the Source chart and the ticks were computed for.
    private bool _overlayValid;
    private Lab03Show _overlayShow;
    private double _overlayXMin;
    private double _overlayXMax;
    private double _overlayStandardError;
    private double _overlayZMin;
    private double _overlayZMax;
    private double _overlayMax;
    private Lab03Theory? _sourceTheory;
    private double _sourceMax;
    private bool _ticksValid;
    private Lab03Show _ticksShow;
    private double _ticksXMin;
    private double _ticksXMax;
    private double _ticksXFirst;
    private double _ticksXLast;

    private Lab03ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>What the histogram shows: Z or the raw means.</summary>
    public Lab03Show Show { get; private set; }

    /// <summary><c>n</c>, the observations per replicate.</summary>
    public int Observations { get; private set; }

    /// <summary>The number of replicates shown, <c>r</c>.</summary>
    public int Progress { get; private set; }

    /// <summary>The replicates the bars cover: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix { get; private set; }

    /// <summary>True when the bars cover fewer replicates than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>True for the DEC-54 above-level model: axes, the overlay and the Source chart, every bar at height 0, a caption.</summary>
    public bool HasCaption { get; private set; }

    /// <summary>The caption of the DEC-54 above-level model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>True for a card preview's model: the histogram alone, no Source chart.</summary>
    public bool IsCompact { get; private set; }

    /// <summary>True when the Source chart is drawn: every model but a compact one.</summary>
    public bool HasSource => !IsCompact;

    /// <summary>True when the source is discrete: the Source chart is pmf markers.</summary>
    public bool IsDiscrete { get; private set; }

    /// <summary>The histogram's x-axis minimum.</summary>
    public double XMin { get; private set; }

    /// <summary>The histogram's x-axis maximum.</summary>
    public double XMax { get; private set; }

    /// <summary>The histogram's y-axis minimum: always 0.</summary>
    public double YMin => 0;

    /// <summary>
    /// The histogram's first x end label (spec Q-045, A4): under raw means of a discrete source the
    /// smallest support value of the mean (a multiple of <c>1 / n</c>) at or above
    /// <see cref="XMin"/>, else <see cref="XMin"/>.
    /// </summary>
    public double XFirst => DiscreteMeanAxis ? SupportAtOrAbove(XMin, Observations) : XMin;

    /// <summary>The histogram's last x end label: the largest support value at or below <see cref="XMax"/> on a discrete raw-means axis, else <see cref="XMax"/>.</summary>
    public double XLast => DiscreteMeanAxis ? SupportAtOrBelow(XMax, Observations) : XMax;

    /// <summary>The histogram's y-axis maximum (density).</summary>
    public double YMax { get; private set; }

    /// <summary>The tops this model drew, to hold in the next build (spec Q-045, A3b).</summary>
    public Lab03Tops Tops => new(YMax, HasSource ? SourceYMax : double.NaN);

    /// <summary>The Source chart's x-axis minimum (0 in a compact model).</summary>
    public double SourceXMin { get; private set; }

    /// <summary>The Source chart's x-axis maximum (0 in a compact model).</summary>
    public double SourceXMax { get; private set; }

    /// <summary>The Source chart's y-axis minimum: always 0.</summary>
    public double SourceYMin => 0;

    /// <summary>The Source chart's y-axis maximum (0 in a compact model).</summary>
    public double SourceYMax { get; private set; }

    /// <summary>The Source chart's first x end label: the lowest pmf value of a discrete source (A4), else <see cref="SourceXMin"/>.</summary>
    public double SourceXFirst => IsDiscrete ? SourceXMin + SlotHalfWidth : SourceXMin;

    /// <summary>The Source chart's last x end label: the highest pmf value of a discrete source (A4), else <see cref="SourceXMax"/>.</summary>
    public double SourceXLast => IsDiscrete ? SourceXMax - SlotHalfWidth : SourceXMax;

    /// <summary>mu, the source's mean, marked on the Source chart; NaN in a compact model.</summary>
    public double SourceMean { get; private set; } = double.NaN;

    /// <summary>The bars, one per bin, left to right; every one at height 0 at prefix 0 and in the DEC-54 model.</summary>
    public IReadOnlyList<ChartBar> Bars => _bars;

    /// <summary>The normal overlay, left to right.</summary>
    public IReadOnlyList<ChartPoint> Overlay => _overlay;

    /// <summary>The Source chart's points, left to right: pdf samples, or pmf markers; empty in a compact model.</summary>
    public IReadOnlyList<ChartPoint> SourcePoints => _source;

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/> shown per <paramref name="parameters"/>'
    /// <see cref="Lab03Parameters.Show"/>; <paramref name="compact"/> for a card preview (no Source
    /// chart). The bins and the theory are the snapshot's.
    /// </summary>
    public static Lab03ChartModel From(Lab03Snapshot snapshot, Lab03Parameters parameters, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab03ChartModel(reusable: false);
        model.Write(snapshot.Bins, snapshot.Theory, snapshot.Histogram, parameters, snapshot.Progress, snapshot.Prefix, caption: false, compact, Lab03Tops.None);
        return model;
    }

    /// <summary>
    /// The DEC-54 above-level model of <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run: the axes, the overlay and the Source chart from <see cref="Lab03Theory.For"/> and
    /// <see cref="Lab03Bins.For"/>, every bar at height 0, and the caption when <paramref name="caption"/> (the
    /// prerender keeps it; the live stage passes false).
    /// </summary>
    public static Lab03ChartModel NotComputed(Lab03Parameters parameters, int progress, bool caption = true, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        var model = new Lab03ChartModel(reusable: false);
        model.Write(Lab03Bins.For(parameters), Lab03Theory.For(parameters), histogram: null, parameters, progress, progress, caption, compact, Lab03Tops.None);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab03ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/>, in its reused buffers, every top fitted afresh. Returns this model.
    /// </summary>
    public Lab03ChartModel Update(Lab03Snapshot snapshot, Lab03Parameters parameters, bool compact = false) =>
        Update(snapshot, parameters, Lab03Tops.None, compact);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/>, in its reused buffers, holding <paramref name="held"/>'s tops
    /// while their content stays inside the held band (<see cref="ChartTicks.HeldMax"/>; spec Q-045,
    /// A3b). <see cref="Tops"/> reads back what it drew. Returns this model.
    /// </summary>
    public Lab03ChartModel Update(Lab03Snapshot snapshot, Lab03Parameters parameters, Lab03Tops held, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot.Bins, snapshot.Theory, snapshot.Histogram, parameters, snapshot.Progress, snapshot.Prefix, caption: false, compact, held);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab03ChartModel Copy()
    {
        var copy = new Lab03ChartModel(reusable: false);
        copy.CopyScalarsFrom(this);
        copy._bars.CopyFrom(_bars);
        copy._overlay.CopyFrom(_overlay);
        copy._source.CopyFrom(_source);
        copy._ticks.CopyFrom(_ticks);
        return copy;
    }

    /// <summary>The x of a data value on the histogram's 800-wide viewBox.</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The y of a density on the histogram's 400-high viewBox (0 at the top).</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x of a source value on the Source chart's 800-wide viewBox.</summary>
    public double SourceViewX(double x) => (x - SourceXMin) / (SourceXMax - SourceXMin) * ViewBoxWidth;

    /// <summary>The y of a pdf or pmf value on the Source chart's 200-high viewBox (0 at the top).</summary>
    public double SourceViewY(double y) => SourceViewBoxHeight - ((y - SourceYMin) / (SourceYMax - SourceYMin) * SourceViewBoxHeight);

    /// <summary>
    /// The histogram's x ticks, the ones packed at <see cref="StageLayout.MeansTickOffsetIndex"/>
    /// (DEC-73): every integer inside the axis under Z, round ticks on the raw axis.
    /// </summary>
    public IReadOnlyList<double> XTicks() => _ticks.Items.AsSpan(0, _ticks.Count).ToArray();

    /// <summary>The histogram's y ticks (about 5, above zero), as the stage module draws them.</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The Source chart's x ticks (about 8; whole for a discrete source), as the stage module draws them.</summary>
    public IReadOnlyList<double> SourceXTicks() =>
        HasSource ? ChartTicks.For(SourceXMin, SourceXMax, target: 8, minStep: IsDiscrete ? 1 : 0) : [];

    /// <summary>The Source chart's y ticks (about 5, above zero), as the stage module draws them.</summary>
    public IReadOnlyList<double> SourceYTicks() =>
        HasSource ? ChartTicks.For(SourceYMin, SourceYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>
    /// The histogram's x label ticks (spec Q-045, A1, A4): <see cref="XTicks"/> with each unlabelled
    /// end added (<see cref="ChartTicks.WithEnds"/>) - the axis ends, or on a discrete raw-means
    /// axis the outermost support values in view (<see cref="XFirst"/>, <see cref="XLast"/>).
    /// </summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XFirst, XLast);

    /// <summary>The histogram's y label ticks: <see cref="YTicks"/> with 0 and the top labelled (A1, A2).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>
    /// The Source chart's x label ticks: <see cref="SourceXTicks"/> with both ends labelled, a
    /// discrete source's at its lowest and highest pmf values (A4); none in a compact model.
    /// </summary>
    public IReadOnlyList<double> SourceXLabelTicks() =>
        HasSource ? ChartTicks.WithEnds(SourceXTicks(), SourceXFirst, SourceXLast) : [];

    /// <summary>The Source chart's y label ticks: <see cref="SourceYTicks"/> with 0 and the top labelled (A1, A2); none in a compact model.</summary>
    public IReadOnlyList<double> SourceYLabelTicks() =>
        HasSource ? ChartTicks.WithEnds(SourceYTicks(), SourceYMin, SourceYMax) : [];

    /// <summary>
    /// The characters of the longest y label of both charts, added end labels included (they share
    /// one y-label gutter; spec Q-045, A1), 0 with no labels.
    /// </summary>
    public int YLabelChars() =>
        LabelTexts(YTicks(), YLabelTicks()).Concat(LabelTexts(SourceYTicks(), SourceYLabelTicks()))
            .Select(text => text.Length).DefaultIfEmpty(0).Max();

    // The texts of label ticks over grid ticks, as Lab02StageSvg.AxisLabels writes them: an added
    // end by ChartTicks.EndLabel, every other label plain.
    private static IEnumerable<string> LabelTexts(IReadOnlyList<double> grid, IReadOnlyList<double> ticks) =>
        ticks.Select((tick, i) =>
            (i == 0 || i == ticks.Count - 1) && !grid.Contains(tick)
                ? ChartTicks.EndLabel(tick, count: false)
                : Formatting.NumberFormat.Plain(tick));

    /// <summary>
    /// The model packed per layout v9's means kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        const int BarStride = Lab01ChartModel.BarStride;
        const int PointStride = Lab01ChartModel.PointStride;
        var barsOffset = StageLayout.MeansGeometryHeaderLength;
        var overlayOffset = barsOffset + (BarStride * _bars.Count);
        var sourceOffset = overlayOffset + (PointStride * _overlay.Count);
        var tickOffset = sourceOffset + (PointStride * _source.Count) + 1;
        var length = tickOffset + _ticks.Count;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindMeans;
        layout[Lab01ChartModel.YAxisIndex] = (int)ChartYAxis.Density;
        layout[Lab01ChartModel.BarCountIndex] = _bars.Count;
        layout[Lab01ChartModel.OverlayCountIndex] = _overlay.Count;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[Lab01ChartModel.BarsOffsetIndex] = barsOffset;
        layout[Lab01ChartModel.OverlayOffsetIndex] = overlayOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.MeansSourceKindIndex] = IsDiscrete ? StageLayout.MeansSourcePmf : StageLayout.MeansSourcePdf;
        layout[StageLayout.MeansSourcePointCountIndex] = _source.Count;
        layout[StageLayout.MeansSourceOffsetIndex] = sourceOffset;
        layout[StageLayout.MeansSourcePlotHeightIndex] = HasSource ? SourceViewBoxHeight : 0;
        layout[StageLayout.MeansShowIndex] = Show == Lab03Show.Mean ? StageLayout.MeansShowRaw : StageLayout.MeansShowZ;
        layout[StageLayout.MeansHasCaptionIndex] = HasCaption ? 1 : 0;
        layout[StageLayout.MeansObservationsIndex] = Observations;
        layout[StageLayout.MeansTickCountIndex] = _ticks.Count;
        layout[StageLayout.MeansTickOffsetIndex] = tickOffset;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[0] = XMin;
        geometry[1] = XMax;
        geometry[2] = YMin;
        geometry[3] = YMax;
        geometry[StageLayout.MeansSourceXMinIndex] = SourceXMin;
        geometry[StageLayout.MeansSourceXMaxIndex] = SourceXMax;
        geometry[StageLayout.MeansSourceYMinIndex] = SourceYMin;
        geometry[StageLayout.MeansSourceYMaxIndex] = SourceYMax;

        var bars = _bars.Items;
        for (var i = 0; i < _bars.Count; i++)
        {
            var at = barsOffset + (BarStride * i);
            geometry[at] = bars[i].X0;
            geometry[at + 1] = bars[i].X1;
            geometry[at + 2] = bars[i].Height;
        }

        WritePoints(_overlay, geometry, overlayOffset);
        WritePoints(_source, geometry, sourceOffset);
        geometry[tickOffset - 1] = SourceMean;
        _ticks.Items.AsSpan(0, _ticks.Count).CopyTo(geometry.AsSpan(tickOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's means kind; anything else throws.</summary>
    public static Lab03ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindMeans
            || layout[Lab01ChartModel.YAxisIndex] != (int)ChartYAxis.Density
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.MeansSourceKindIndex] is not (StageLayout.MeansSourcePdf or StageLayout.MeansSourcePmf)
            || layout[StageLayout.MeansShowIndex] is not (StageLayout.MeansShowZ or StageLayout.MeansShowRaw)
            || layout[StageLayout.MeansHasCaptionIndex] is not (0 or 1)
            || layout[StageLayout.MeansSourcePlotHeightIndex] is not (0 or SourceViewBoxHeight)
            || layout[Lab01ChartModel.BarCountIndex] < 0
            || layout[Lab01ChartModel.OverlayCountIndex] < 0
            || layout[StageLayout.MeansSourcePointCountIndex] < 0
            || layout[StageLayout.MeansTickCountIndex] < 0)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        const int BarStride = Lab01ChartModel.BarStride;
        const int PointStride = Lab01ChartModel.PointStride;
        var barCount = layout[Lab01ChartModel.BarCountIndex];
        var overlayCount = layout[Lab01ChartModel.OverlayCountIndex];
        var sourceCount = layout[StageLayout.MeansSourcePointCountIndex];
        var tickCount = layout[StageLayout.MeansTickCountIndex];
        var barsOffset = layout[Lab01ChartModel.BarsOffsetIndex];
        var overlayOffset = layout[Lab01ChartModel.OverlayOffsetIndex];
        var sourceOffset = layout[StageLayout.MeansSourceOffsetIndex];
        var tickOffset = layout[StageLayout.MeansTickOffsetIndex];
        var compact = layout[StageLayout.MeansSourcePlotHeightIndex] == 0;
        if (barsOffset != StageLayout.MeansGeometryHeaderLength
            || overlayOffset != barsOffset + (BarStride * barCount)
            || sourceOffset != overlayOffset + (PointStride * overlayCount)
            || tickOffset != sourceOffset + (PointStride * sourceCount) + 1
            || geometry.Length != tickOffset + tickCount
            || (compact && sourceCount != 0)
            || layout[Lab01ChartModel.RecentCountIndex] != 0
            || layout[Lab01ChartModel.RecentOffsetIndex] != 0)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab03ChartModel(reusable: false)
        {
            Show = layout[StageLayout.MeansShowIndex] == StageLayout.MeansShowRaw ? Lab03Show.Mean : Lab03Show.Z,
            Observations = layout[StageLayout.MeansObservationsIndex],
            Progress = layout[StageLayout.ProgressIndex],
            Prefix = layout[StageLayout.PrefixIndex],
            HasCaption = layout[StageLayout.MeansHasCaptionIndex] == 1,
            IsCompact = compact,
            IsDiscrete = layout[StageLayout.MeansSourceKindIndex] == StageLayout.MeansSourcePmf,
            XMin = geometry[0],
            XMax = geometry[1],
            YMax = geometry[3],
            SourceXMin = geometry[StageLayout.MeansSourceXMinIndex],
            SourceXMax = geometry[StageLayout.MeansSourceXMaxIndex],
            SourceYMax = geometry[StageLayout.MeansSourceYMaxIndex],
            SourceMean = geometry[tickOffset - 1],
        };

        var bars = model._bars.Resize(barCount);
        for (var i = 0; i < barCount; i++)
        {
            var at = barsOffset + (BarStride * i);
            bars[i] = new ChartBar(geometry[at], geometry[at + 1], geometry[at + 2]);
        }

        ReadPoints(geometry, overlayOffset, overlayCount, model._overlay);
        ReadPoints(geometry, sourceOffset, sourceCount, model._source);
        geometry.Slice(tickOffset, tickCount).CopyTo(model._ticks.Resize(tickCount));
        return model;
    }

    // Writes the charts into this model's buffers: bins and theory map, histogram (null: every bar at height 0)
    // the bars, parameters the view and n.
    private void Write(
        Lab03Bins bins,
        Lab03Theory theory,
        ContinuousHistogram? histogram,
        Lab03Parameters parameters,
        int progress,
        int prefix,
        bool caption,
        bool compact,
        Lab03Tops held)
    {
        var show = parameters.Show;
        var raw = show == Lab03Show.Mean;
        var standardError = theory.MeanStandardError;
        Show = show;
        Observations = parameters.Observations;
        Progress = progress;
        Prefix = prefix;
        HasCaption = caption;
        IsCompact = compact;
        IsDiscrete = theory.Discrete is not null;

        // x: [-4, 4], widened to a lattice's outer edges, mapped under raw means (rule 6) and there
        // clamped to the sample mean's bound (spec Q-045, L3a): exactly at it for a continuous
        // source, half a bin outside it for a discrete one (A4).
        var zMin = Math.Min(-Lab03.ZRange, bins.Lower);
        var zMax = Math.Max(Lab03.ZRange, bins.Upper);
        XMin = raw ? bins.ToRawMean(zMin) : zMin;
        XMax = raw ? bins.ToRawMean(zMax) : zMax;
        var (lowBound, highBound) = raw ? MeanBounds(parameters) : (double.NegativeInfinity, double.PositiveInfinity);
        var pad = IsDiscrete ? SlotHalfWidth / Observations : 0;
        if (XMin < lowBound - pad)
        {
            XMin = lowBound - pad;
        }

        if (XMax > highBound + pad)
        {
            XMax = highBound + pad;
        }

        // The overlay ends at the bound, at its height there (no drop line, not renormalised).
        var overlayLow = lowBound > bins.ToRawMean(zMin) ? lowBound : double.NaN;
        var overlayHigh = highBound < bins.ToRawMean(zMax) ? highBound : double.NaN;

        var barMax = WriteBars(bins, histogram, raw, standardError);
        WriteOverlay(bins, show, zMin, zMax, standardError, theory.SourceMean, overlayLow, overlayHigh);
        YMax = ChartTicks.HeldMax(held.Y, Math.Max(barMax, _overlayMax));

        WriteTicks(show);
        WriteSource(theory, compact, held.SourceY);
    }

    // The bound of a mean of n draws of the source (spec Q-045, L3a): [0, .) Exponential and
    // Poisson, [0, trials] Binomial, [a, b] Uniform, none for a Normal source.
    private static (double Low, double High) MeanBounds(Lab03Parameters parameters) =>
        parameters.Distribution switch
        {
            Lab03Distribution.Uniform => (parameters.A, parameters.B),
            Lab03Distribution.Exponential or Lab03Distribution.Poisson => (0, double.PositiveInfinity),
            Lab03Distribution.Binomial => (0, parameters.Trials),
            _ => (double.NegativeInfinity, double.PositiveInfinity),
        };

    // True when the histogram shows the raw means of a discrete source: its bars are centred on
    // the 1 / n lattice (spec Q-045, A4).
    private bool DiscreteMeanAxis => IsDiscrete && Show == Lab03Show.Mean && Observations > 0;

    // The smallest and largest multiples of 1 / n at or above and at or below value: the support
    // values of a mean of n whole draws (A4). The stage module mirrors them (kinds/means.js); a
    // signed zero becomes 0.
    private static double SupportAtOrAbove(double value, int n) => (Math.Ceiling((value * n) - LatticeTolerance) / n) + 0.0;

    private static double SupportAtOrBelow(double value, int n) => (Math.Floor((value * n) + LatticeTolerance) / n) + 0.0;

    private double WriteBars(Lab03Bins bins, ContinuousHistogram? histogram, bool raw, double standardError)
    {
        if (histogram is null || histogram.Total == 0)
        {
            // No data: every bin's bar at height 0 (LAB01's rule), so the bar count is always the
            // bins' and a grow or morph from here keeps its shape. Edges as ContinuousHistogram's.
            var count = bins.Count;
            var empty = _bars.Resize(count);
            var range = bins.Upper - bins.Lower;
            for (var i = 0; i < count; i++)
            {
                var z0 = histogram?.Edge(i) ?? EdgeOf(bins, i, range);
                var z1 = histogram?.Edge(i + 1) ?? EdgeOf(bins, i + 1, range);
                empty[i] = raw ? new ChartBar(bins.ToRawMean(z0), bins.ToRawMean(z1), 0) : new ChartBar(z0, z1, 0);
            }

            return 0;
        }

        var counts = histogram.Counts;
        var total = (double)histogram.Total;
        var bars = _bars.Resize(counts.Length);
        var barMax = 0.0;
        for (var i = 0; i < counts.Length; i++)
        {
            var z0 = histogram.Edge(i);
            var z1 = histogram.Edge(i + 1);
            var density = counts[i] / (total * (z1 - z0));
            bars[i] = raw
                ? new ChartBar(bins.ToRawMean(z0), bins.ToRawMean(z1), density / standardError)
                : new ChartBar(z0, z1, density);
            barMax = Math.Max(barMax, bars[i].Height);
        }

        return barMax;
    }

    // phi(z) at CurvePointCount points over [zMin, zMax]; under raw means the same points mapped
    // to N(mu, sigma^2 / n), from low and to high instead where the mean's bound cuts the axis
    // (each NaN when it does not; spec Q-045, L3a), so the curve ends at the bound at its height
    // there. Kept while the view, the axis and the standard error stay.
    private void WriteOverlay(
        Lab03Bins bins, Lab03Show show, double zMin, double zMax, double standardError, double mean, double low, double high)
    {
        var raw = show == Lab03Show.Mean;
        if (raw && standardError > 0)
        {
            zMin = double.IsNaN(low) ? zMin : (low - mean) / standardError;
            zMax = double.IsNaN(high) ? zMax : (high - mean) / standardError;
        }

        if (_reusable
            && _overlayValid
            && _overlayShow == show
            && _overlayXMin.Equals(XMin)
            && _overlayXMax.Equals(XMax)
            && _overlayZMin.Equals(zMin)
            && _overlayZMax.Equals(zMax)
            && (!raw || _overlayStandardError.Equals(standardError)))
        {
            return;
        }

        var overlay = _overlay.Resize(CurvePointCount);
        var steps = CurvePointCount - 1;
        var max = 0.0;
        for (var j = 0; j <= steps; j++)
        {
            var z = j == steps ? zMax : zMin + ((zMax - zMin) * j / steps);
            var phi = InverseRootTwoPi * Math.Exp(-0.5 * z * z);
            overlay[j] = raw
                ? new ChartPoint(RawOverlayX(bins, z, j, steps, low, high), phi / standardError)
                : new ChartPoint(z, phi);
            max = Math.Max(max, overlay[j].Y);
        }

        _overlayMax = max;
        _overlayValid = true;
        _overlayShow = show;
        _overlayXMin = XMin;
        _overlayXMax = XMax;
        _overlayZMin = zMin;
        _overlayZMax = zMax;
        _overlayStandardError = standardError;
    }

    // An overlay point's raw x: the bound exactly at a cut end, else z mapped.
    private static double RawOverlayX(Lab03Bins bins, double z, int j, int steps, double low, double high) =>
        j == 0 && !double.IsNaN(low) ? low
        : j == steps && !double.IsNaN(high) ? high
        : bins.ToRawMean(z);

    private void WriteTicks(Lab03Show show)
    {
        var xFirst = XFirst;
        var xLast = XLast;
        if (_reusable && _ticksValid && _ticksShow == show && _ticksXMin.Equals(XMin) && _ticksXMax.Equals(XMax)
            && _ticksXFirst.Equals(xFirst) && _ticksXLast.Equals(xLast))
        {
            return;
        }

        if (show == Lab03Show.Z)
        {
            var first = (int)Math.Ceiling(XMin - 1e-9);
            var last = (int)Math.Floor(XMax + 1e-9);
            var ticks = _ticks.Resize(Math.Max(0, last - first + 1));
            for (var t = first; t <= last; t++)
            {
                ticks[t - first] = t;
            }
        }
        else
        {
            var round = RawTicks(XMin, XMax, xFirst, xLast);
            var ticks = _ticks.Resize(round.Length);
            for (var t = 0; t < round.Length; t++)
            {
                ticks[t] = round[t];
            }
        }

        _ticksValid = true;
        _ticksShow = show;
        _ticksXMin = XMin;
        _ticksXMax = XMax;
        _ticksXFirst = xFirst;
        _ticksXLast = xLast;
    }

    // The round ticks of the raw axis [min, max], inside first..last, the outermost support values
    // on a discrete axis (A4): no tick on a half slot.
    private static double[] RawTicks(double min, double max, double first, double last)
    {
        var tolerance = (max - min) * LatticeTolerance;
        return ChartTicks.For(min, max, target: RawTickTarget)
            .Where(tick => tick >= first - tolerance && tick <= last + tolerance)
            .ToArray();
    }

    // The Source chart of theory (DEC-72): the pdf at CurvePointCount points over its BinRange,
    // or pmf markers over its DisplayRange; mu; the y range from them alone. Kept while the theory
    // is the same instance (a run hands the same one until it is retargeted).
    private void WriteSource(Lab03Theory theory, bool compact, double held)
    {
        if (compact)
        {
            _source.Resize(0);
            _sourceTheory = null;
            SourceXMin = 0;
            SourceXMax = 0;
            SourceYMax = 0;
            SourceMean = double.NaN;
            return;
        }

        if (_reusable && ReferenceEquals(_sourceTheory, theory))
        {
            SourceYMax = ChartTicks.HeldMax(held, _sourceMax);
            return;
        }

        var max = 0.0;
        if (theory.Continuous is { } continuous)
        {
            var (lower, upper) = continuous.BinRange;
            var points = _source.Resize(CurvePointCount);
            var steps = CurvePointCount - 1;
            for (var s = 0; s <= steps; s++)
            {
                var x = s == steps ? upper : lower + ((upper - lower) * s / steps);
                points[s] = new ChartPoint(x, continuous.Density(x));
                max = MaxFinite(max, points[s].Y);
            }

            SourceXMin = lower;
            SourceXMax = upper;
        }
        else
        {
            var discrete = theory.Discrete!;
            var (lower, upper) = discrete.DisplayRange;
            var count = upper - lower + 1;
            var points = _source.Resize(count);
            for (var s = 0; s < count; s++)
            {
                var value = lower + s;
                points[s] = new ChartPoint(value, discrete.Mass(value));
                max = MaxFinite(max, points[s].Y);
            }

            SourceXMin = lower - 0.5;
            SourceXMax = upper + 0.5;
        }

        _sourceMax = max;
        SourceYMax = ChartTicks.HeldMax(held, max);
        SourceMean = theory.SourceMean;
        _sourceTheory = _reusable ? theory : null;
    }

    // Edge i of bins, computed exactly as ContinuousHistogram computes its edges.
    private static double EdgeOf(Lab03Bins bins, int i, double range) =>
        i == 0 ? bins.Lower : i == bins.Count ? bins.Upper : bins.Lower + (range * i / bins.Count);

    private static double MaxFinite(double max, double value) => double.IsFinite(value) ? Math.Max(max, value) : max;

    private static void WritePoints(ViewList<ChartPoint> points, double[] geometry, int offset)
    {
        var items = points.Items;
        for (var j = 0; j < points.Count; j++)
        {
            var at = offset + (Lab01ChartModel.PointStride * j);
            geometry[at] = items[j].X;
            geometry[at + 1] = items[j].Y;
        }
    }

    private static void ReadPoints(ReadOnlySpan<double> geometry, int offset, int count, ViewList<ChartPoint> into)
    {
        var points = into.Resize(count);
        for (var j = 0; j < count; j++)
        {
            var at = offset + (Lab01ChartModel.PointStride * j);
            points[j] = new ChartPoint(geometry[at], geometry[at + 1]);
        }
    }

    private void CopyScalarsFrom(Lab03ChartModel other)
    {
        Show = other.Show;
        Observations = other.Observations;
        Progress = other.Progress;
        Prefix = other.Prefix;
        HasCaption = other.HasCaption;
        IsCompact = other.IsCompact;
        IsDiscrete = other.IsDiscrete;
        XMin = other.XMin;
        XMax = other.XMax;
        YMax = other.YMax;
        SourceXMin = other.SourceXMin;
        SourceXMax = other.SourceXMax;
        SourceYMax = other.SourceYMax;
        SourceMean = other.SourceMean;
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
