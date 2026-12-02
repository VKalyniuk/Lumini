using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's Price chart in data units (spec Q-035, *Stage module: layout v11, kinds 10 and 11*,
/// *The Price chart*): from the shown <see cref="Lab10Pricing"/> (or the parameters alone, the
/// model with NoData) to the value curve and the payoff at expiry at
/// <see cref="CurvePointCount"/> spots evenly spaced over the held spot axis, the marker at
/// (S0, price), the strike and the parity reference <c>K e^(-rT)</c>; packed into the two arrays of
/// <c>draw</c> (layout v11, <see cref="StageLayout.KindOptionValue"/>) and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Axes</b> (DEC-73): x over <c>[0.25 K, 2 K]</c>, y from 0 to 1.1 times the largest
/// value of the curve and the payoff over that range; held during a drag (<see cref="Lab10Axes"/>),
/// so a K drag moves the strike line on a fixed axis and the release morphs to the new axes.</para>
/// <para><b>Owned values.</b> The model computes the curve and the payoff into buffers of its own,
/// reused by every <see cref="Update"/> and <see cref="Pack"/>.</para>
/// </remarks>
public sealed class Lab10PriceChartModel : ILabChartModel
{
    /// <summary>The width of the plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the plot's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The spots of the curve and the payoff, evenly spaced over the x axis (C).</summary>
    public const int CurvePointCount = StageLayout.OptionValueCurvePointCount;

    /// <summary>The x axis's lower end, as a multiple of K.</summary>
    public const double SpotMinPerStrike = 0.25;

    /// <summary>The x axis's upper end, as a multiple of K.</summary>
    public const double SpotMaxPerStrike = 2;

    /// <summary>The y axis's maximum is this factor times the largest value drawn (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _geometry = new double[StageLayout.OptionValueGeometryHeaderLength + (2 * CurvePointCount)];
    private readonly double[] _curve = new double[CurvePointCount];
    private readonly double[] _payoff = new double[CurvePointCount];
    private Scalars _s;

    private Lab10PriceChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The option type the curve is drawn for.</summary>
    public OptionType Type => _s.Type;

    /// <summary>The progress shown (0 or 1: the Price tab's one item).</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the values are taken at.</summary>
    public int Prefix => _s.Prefix;

    /// <summary><c>true</c> when the values are taken at fewer items than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary><c>true</c> for the model with no computed data: no curve and no marker (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> at T = 0: the curve equals the payoff (flag bit 1).</summary>
    public bool IsExpired => _s.IsExpired;

    /// <summary><c>true</c> at sigma = 0: the value is the discounted payoff (flag bit 2).</summary>
    public bool HasNoDiffusion => _s.HasNoDiffusion;

    /// <summary><c>true</c> when the caption row carries the Price chart's caption (flag bit 3).</summary>
    public bool HasCaption => IsExpired || HasNoDiffusion;

    /// <summary>The Price chart's caption: T = 0 wins over sigma = 0; null for none.</summary>
    public string? Caption(Lab10Text lab10) => lab10.PriceCaption(IsExpired, HasNoDiffusion);

    /// <summary>The x axis's minimum, <c>0.25 K</c> (held during a drag).</summary>
    public double XMin => _s.XMin;

    /// <summary>The x axis's maximum, <c>2 K</c> (held during a drag).</summary>
    public double XMax => _s.XMax;

    /// <summary>The y axis's minimum, 0.</summary>
    public double YMin => 0;

    /// <summary>The y axis's maximum (held during a drag).</summary>
    public double YMax => _s.YMax;

    /// <summary>The spot S0, where the marker stands.</summary>
    public double Spot => _s.Spot;

    /// <summary>The option's value at S0: the price, the marker's height.</summary>
    public double Value => _s.Value;

    /// <summary>The strike K, the vertical strike line.</summary>
    public double Strike => _s.Strike;

    /// <summary>The parity reference <c>K e^(-rT)</c>, the x-axis tick.</summary>
    public double DiscountedStrike => _s.DiscountedStrike;

    /// <summary><c>true</c> when the marker is drawn: computed data, the point within the axes.</summary>
    public bool HasMarker => !NoData && Within(Spot, XMin, XMax) && Within(Value, YMin, YMax);

    /// <summary>The value curve: the value today at the curve's spots, left to right.</summary>
    public IReadOnlyList<double> Curve => _curve;

    /// <summary>The payoff at expiry at the curve's spots, left to right.</summary>
    public IReadOnlyList<double> Payoff => _payoff;

    /// <summary>
    /// The Price chart's axes of <paramref name="parameters"/>: x <c>[0.25 K, 2 K]</c>, y up to 1.1
    /// times the largest of the value curve and the payoff at the <see cref="CurvePointCount"/>
    /// spots over that range (DEC-73); from the model values only.
    /// </summary>
    public static (double SpotMin, double SpotMax, double ValueMax) AxesFor(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var pricing = Lab10Pricing.For(parameters);
        var spotMin = SpotMinPerStrike * parameters.Strike;
        var spotMax = SpotMaxPerStrike * parameters.Strike;
        var largest = 0.0;
        for (var j = 0; j < CurvePointCount; j++)
        {
            var spot = SpotAt(spotMin, spotMax, j);
            largest = Math.Max(largest, Math.Max(Finite(pricing.ValueAt(spot)), Finite(pricing.PayoffAt(spot))));
        }

        return (spotMin, spotMax, Headroom * (largest > 0 ? largest : 1));
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>'s pricing for <paramref name="parameters"/>;
    /// the axes are <paramref name="axes"/>, or <see cref="Lab10ChartModel.AxesFor"/> of
    /// <paramref name="parameters"/>.
    /// </summary>
    public static Lab10PriceChartModel From(Lab10Snapshot snapshot, Lab10Parameters parameters, Lab10Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab10PriceChartModel(reusable: false);
        model.Write(snapshot.Pricing, parameters, snapshot.Progress, snapshot.Prefix, axes ?? Lab10ChartModel.AxesFor(parameters), noData: false);
        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> at <paramref name="progress"/> with no computed
    /// data (NoData): the axes, the payoff, the strike line and the parity tick; no curve and no
    /// marker are drawn.
    /// </summary>
    public static Lab10PriceChartModel NotComputed(Lab10Parameters parameters, int progress, Lab10Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, 1);
        var model = new Lab10PriceChartModel(reusable: false);
        model.Write(Lab10Pricing.For(parameters), parameters, progress, progress, axes ?? Lab10ChartModel.AxesFor(parameters), noData: true);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab10PriceChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the chart of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag). Returns this model.
    /// </summary>
    public Lab10PriceChartModel Update(Lab10Snapshot snapshot, Lab10Parameters parameters, Lab10Axes axes)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot.Pricing, parameters, snapshot.Progress, snapshot.Prefix, axes, noData: false);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab10PriceChartModel Copy()
    {
        var copy = new Lab10PriceChartModel(reusable: false) { _s = _s };
        _curve.CopyTo(copy._curve, 0);
        _payoff.CopyTo(copy._payoff, 0);
        return copy;
    }

    /// <summary>The spot of curve point <paramref name="j"/>: <c>XMin + j (XMax - XMin) / (C - 1)</c>.</summary>
    public double CurveX(int j)
    {
        CheckIndex(j, CurvePointCount);
        return SpotAt(XMin, XMax, j);
    }

    /// <summary>The viewBox x of the spot <paramref name="spot"/>.</summary>
    public double ViewX(double spot) => (spot - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The viewBox y of the option value <paramref name="value"/>.</summary>
    public double ViewY(double value) => ViewBoxHeight - ((value - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x ticks: about 8 round spots.</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8);

    /// <summary>The y ticks (about 5).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5);

    /// <summary>The x label ticks: <see cref="XTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>The y label ticks: <see cref="YTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>
    /// The model packed per layout v11's option value kind into this model's own pack buffers,
    /// reused by every pack: the exact-length geometry and layout views of <c>draw</c>, valid until
    /// the next <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        const int CurveOffset = StageLayout.OptionValueGeometryHeaderLength;
        const int PayoffOffset = CurveOffset + CurvePointCount;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindOptionValue;
        layout[StageLayout.OptionValueCurvePointCountIndex] = CurvePointCount;
        layout[StageLayout.OptionValueTypeIndex] = (int)Type;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.OptionValueCurveOffsetIndex] = CurveOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.OptionValuePayoffOffsetIndex] = PayoffOffset;
        layout[StageLayout.OptionValueFlagsIndex] = Flags;

        var geometry = _geometry;
        geometry[StageLayout.OptionValueXMinIndex] = XMin;
        geometry[StageLayout.OptionValueXMaxIndex] = XMax;
        geometry[StageLayout.OptionValueYMinIndex] = YMin;
        geometry[StageLayout.OptionValueYMaxIndex] = YMax;
        geometry[StageLayout.OptionValueSpotIndex] = Spot;
        geometry[StageLayout.OptionValueValueIndex] = Value;
        geometry[StageLayout.OptionValueStrikeIndex] = Strike;
        geometry[StageLayout.OptionValueDiscountedStrikeIndex] = DiscountedStrike;
        _curve.CopyTo(geometry, CurveOffset);
        _payoff.CopyTo(geometry, PayoffOffset);
        return new Lab01PackedChart(geometry, layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v11's option value kind; anything else throws.</summary>
    public static Lab10PriceChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.OptionValueFlagNoData | StageLayout.OptionValueFlagExpired
            | StageLayout.OptionValueFlagNoDiffusion | StageLayout.OptionValueFlagHasCaption;
        const int CurveOffset = StageLayout.OptionValueGeometryHeaderLength;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindOptionValue
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.ProgressIndex] is < 0 or > 1
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.OptionValueCurvePointCountIndex] != CurvePointCount
            || layout[StageLayout.OptionValueTypeIndex] is not ((int)OptionType.Call or (int)OptionType.Put)
            || layout[StageLayout.OptionValueFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var flags = layout[StageLayout.OptionValueFlagsIndex];
        var expired = (flags & StageLayout.OptionValueFlagExpired) != 0;
        var noDiffusion = (flags & StageLayout.OptionValueFlagNoDiffusion) != 0;
        if (layout[StageLayout.OptionValueCurveOffsetIndex] != CurveOffset
            || layout[StageLayout.OptionValuePayoffOffsetIndex] != CurveOffset + CurvePointCount
            || geometry.Length != CurveOffset + (2 * CurvePointCount)
            || ((flags & StageLayout.OptionValueFlagHasCaption) != 0) != (expired || noDiffusion))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab10PriceChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Type = (OptionType)layout[StageLayout.OptionValueTypeIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = layout[StageLayout.PrefixIndex],
                NoData = (flags & StageLayout.OptionValueFlagNoData) != 0,
                IsExpired = expired,
                HasNoDiffusion = noDiffusion,
                XMin = geometry[StageLayout.OptionValueXMinIndex],
                XMax = geometry[StageLayout.OptionValueXMaxIndex],
                YMax = geometry[StageLayout.OptionValueYMaxIndex],
                Spot = geometry[StageLayout.OptionValueSpotIndex],
                Value = geometry[StageLayout.OptionValueValueIndex],
                Strike = geometry[StageLayout.OptionValueStrikeIndex],
                DiscountedStrike = geometry[StageLayout.OptionValueDiscountedStrikeIndex],
            },
        };

        geometry.Slice(CurveOffset, CurvePointCount).CopyTo(model._curve);
        geometry.Slice(CurveOffset + CurvePointCount, CurvePointCount).CopyTo(model._payoff);
        return model;
    }

    // Layout [13]: bits 0-3 (StageLayout.OptionValueFlag*).
    private int Flags =>
        (NoData ? StageLayout.OptionValueFlagNoData : 0)
        | (IsExpired ? StageLayout.OptionValueFlagExpired : 0)
        | (HasNoDiffusion ? StageLayout.OptionValueFlagNoDiffusion : 0)
        | (HasCaption ? StageLayout.OptionValueFlagHasCaption : 0);

    // Writes the chart into this model's buffers: the pricing's curve and payoff over the held spot
    // axis, the header from the parameters.
    private void Write(Lab10Pricing pricing, Lab10Parameters parameters, int progress, int prefix, Lab10Axes axes, bool noData)
    {
        if (!double.IsFinite(axes.SpotMin) || !double.IsFinite(axes.SpotMax) || !(axes.SpotMax > axes.SpotMin)
            || !double.IsFinite(axes.ValueMax) || !(axes.ValueMax > 0))
        {
            throw new ArgumentException("The spot axis must be finite and increasing, and the value axis must end above 0.", nameof(axes));
        }

        _s = new Scalars
        {
            Type = parameters.Type,
            Progress = progress,
            Prefix = prefix,
            NoData = noData,
            IsExpired = parameters.Maturity == 0,
            HasNoDiffusion = parameters.Volatility == 0,
            XMin = axes.SpotMin,
            XMax = axes.SpotMax,
            YMax = axes.ValueMax,
            Spot = parameters.Spot,
            Value = pricing.Price,
            Strike = parameters.Strike,
            DiscountedStrike = parameters.Strike * Math.Exp(-parameters.Rate * parameters.Maturity),
        };

        for (var j = 0; j < CurvePointCount; j++)
        {
            var spot = SpotAt(axes.SpotMin, axes.SpotMax, j);
            _curve[j] = pricing.ValueAt(spot);
            _payoff[j] = pricing.PayoffAt(spot);
        }
    }

    // Spot j of C evenly spaced over [min, max], the last exactly max.
    private static double SpotAt(double min, double max, int j) =>
        j == CurvePointCount - 1 ? max : min + ((max - min) * j / (CurvePointCount - 1));

    private static double Finite(double value) => double.IsFinite(value) ? value : 0;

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
        public OptionType Type;
        public int Progress;
        public int Prefix;
        public bool NoData;
        public bool IsExpired;
        public bool HasNoDiffusion;
        public double XMin;
        public double XMax;
        public double YMax;
        public double Spot;
        public double Value;
        public double Strike;
        public double DiscountedStrike;
    }
}
