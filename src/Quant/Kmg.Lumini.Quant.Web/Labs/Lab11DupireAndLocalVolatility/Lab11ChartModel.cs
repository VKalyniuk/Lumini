using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB11's scales (spec Q-038, *The heatmap*, *The slice chart*; DEC-352, DEC-353), in the engine's
/// units (fractions; the page shows volatilities and errors in percent): the volatility scale the
/// true, implied and recovered surfaces share, the Error scale's top, and the slice chart's y
/// range. A model drag holds them all at the drag-start values (<see cref="Lab11ChartModel.ScalesFor"/>);
/// the Prices scale is fixed and never held.
/// </summary>
public readonly record struct Lab11Scales(
    double VolatilityMin, double VolatilityMax, double ErrorMax, double SliceYMin, double SliceYMax);

/// <summary>
/// One run of a heatmap row for the SVG stand-in (spec Q-038, *The heatmap*): the cells
/// <c>First .. First + Count - 1</c> of quote maturity <c>Row</c>, all of one heat stop
/// (<c>Stop</c> 0..8, the class <c>fill-heat-(Stop + 1)</c>) or all hatched (<see cref="Hatch"/>).
/// </summary>
public readonly record struct Lab11HeatRun(int Row, int First, int Count, int Stop)
{
    /// <summary>The <c>Stop</c> of a run of hatched cells.</summary>
    public const int Hatch = -1;

    /// <summary><c>true</c> for a run of hatched cells.</summary>
    public bool IsHatch => Stop == Hatch;

    /// <summary>The run's fill class, <c>fill-heat-1</c> .. <c>fill-heat-9</c>; null for a hatched run.</summary>
    public string? Class => IsHatch ? null : Lab11ChartModel.HeatClasses[Stop];
}

/// <summary>
/// LAB11's chart model (spec Q-038, *Plain C# types*, *Stage module: layout v13*, *The heatmap*,
/// *The slice chart*): the selected surface on the quote grid (50 maturities by 51 strikes,
/// maturity-major, <c>NaN</c> for a hatched cell) with each cell's status, its colour scale with
/// round ticks (DEC-354) and the end flags, the slice at the snapped T* - the true, implied and recovered
/// volatility at the quote strikes and the true local volatility over 241 strikes - and the flags;
/// packed into the two arrays of <c>draw</c> (layout v13, <see cref="StageLayout.KindLocalVolatility"/>)
/// and read back by <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Scales.</b> The pure scales - volatility, prices and error - and the slice chart's y
/// axis are decided from the parameters' theory and the snapshot's largest interior error alone
/// (<see cref="ScalesFor"/>), so the session can hold them through a drag (DEC-353).</para>
/// <para><b>Held surfaces</b> (question 15). A model keeps the last complete quote-grid array of
/// every surface it has seen. A provisional snapshot draws the true local volatility from its
/// theory, every surface whose stage is complete from the snapshot and the rest from the held
/// arrays (<see cref="HeldStages"/>). The tag is Updating while the selected heatmap's stage or
/// the slice's implied line is incomplete (<see cref="HoldsVisible"/>), never Provisional.</para>
/// <para><b>Owned values.</b> A reusable model writes into buffers of its own, reused by every
/// <see cref="Update"/> and <see cref="Pack"/>: once sized it allocates nothing per frame.</para>
/// </remarks>
public sealed class Lab11ChartModel : ILabChartModel
{
    /// <summary>The number of quote strikes, <c>q = 0..50</c>.</summary>
    public const int QuoteStrikeCount = (Lab11Grid.StrikeCount - 1) / Lab11Grid.QuoteStrikeStride + 1;

    /// <summary>The number of quote maturities, <c>m = 0..49</c>.</summary>
    public const int QuoteMaturityCount = Lab11Grid.QuoteMaturityCount;

    /// <summary>The cells of the quote grid, <c>M x Q</c>.</summary>
    public const int CellCount = QuoteMaturityCount * QuoteStrikeCount;

    /// <summary>The true local volatility curve's points over the strike axis.</summary>
    public const int SliceCurvePointCount = StageLayout.LocalVolatilitySliceCurvePointCount;

    /// <summary>
    /// The most colour scale ticks (DEC-354): six at a fitting round step, at most eight from the
    /// round ticks of the fallback (six) with both ends added.
    /// </summary>
    public const int MaxScaleTickCount = 8;

    /// <summary>The least intervals a fitting round step splits the colour scale into (DEC-354).</summary>
    public const int MinScaleIntervals = 3;

    /// <summary>The most intervals a fitting round step splits the colour scale into (DEC-354).</summary>
    public const int MaxScaleIntervals = 5;

    /// <summary>The fallback's round ticks: about this many over the colour scale (DEC-354).</summary>
    public const int ScaleTickTarget = 5;

    /// <summary>The heat ramp's stops (DEC-352), <c>--quant-heat-1</c> .. <c>--quant-heat-9</c>.</summary>
    public const int HeatStopCount = 9;

    /// <summary>The width of the heatmap's and the slice's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the heatmap's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>
    /// The heatmap plot's least height in rem, so the y labels and the colour scale's title fit
    /// beside it on a phone (local-volatility.js HeatmapMinPlotRem).
    /// </summary>
    public const double HeatmapMinPlotRem = 8;

    /// <summary>The slice plot's height in viewBox units, relative to its width (layout [17]).</summary>
    public const int SliceViewBoxHeight = 300;

    /// <summary>The strike axis's low end, the first quote strike.</summary>
    public const double StrikeMin = Lab11Grid.StrikeMin;

    /// <summary>The strike axis's top, the last quote strike.</summary>
    public const double StrikeMax = Lab11Grid.StrikeMax;

    /// <summary>The maturity axis's low end.</summary>
    public const double MaturityMin = 0;

    /// <summary>The maturity axis's top.</summary>
    public const double MaturityMax = Lab11Grid.MaturityMax;

    /// <summary>Half a cell's width: half the quote strike spacing, 2.25.</summary>
    public const double HalfStrikeStep = (StrikeMax - StrikeMin) / (QuoteStrikeCount - 1) / 2;

    /// <summary>Half a cell's height: half the quote maturity spacing, 0.02.</summary>
    public const double HalfMaturityStep = (MaturityMax - MaturityMin) / QuoteMaturityCount / 2;

    /// <summary>The volatility scale's ends are multiples of 5 %.</summary>
    public const double VolatilityScaleStep = 0.05;

    /// <summary>The volatility scale's floor is at or below this share of the smallest true local volatility.</summary>
    public const double VolatilityFloorShare = 0.9;

    /// <summary>The volatility scale's top is at or above this share of the largest true local volatility.</summary>
    public const double VolatilityTopShare = 1.1;

    /// <summary>The Prices scale's low end, fixed.</summary>
    public const double PriceScaleMin = 0;

    /// <summary>The Prices scale's top, fixed.</summary>
    public const double PriceScaleMax = 75;

    /// <summary>The least Error scale top, 1 percentage point; also the top when no interior cell is valid.</summary>
    public const double ErrorScaleLeastTop = 0.01;

    /// <summary>The slice y range's padding each side, as a share of the true local volatility's span.</summary>
    public const double SlicePaddingShare = 0.1;

    /// <summary>The slice y range's least span, 4 percentage points.</summary>
    public const double SliceMinimumSpan = 0.04;

    // The geometry's blocks, chained after the header (StageLayout's kind-13 table).
    private const int CellsOffset = StageLayout.LocalVolatilityGeometryHeaderLength;
    private const int StatusOffset = CellsOffset + CellCount;
    private const int SliceOffset = StatusOffset + CellCount;
    private const int SliceCurveOffset = SliceOffset + (StageLayout.LocalVolatilitySliceStride * QuoteStrikeCount);
    private const int ScaleTickOffset = SliceCurveOffset + SliceCurvePointCount;
    private const int GeometryCapacity = ScaleTickOffset + MaxScaleTickCount;

    // The flags of layout [23], every bit.
    private const int AllFlags = StageLayout.LocalVolatilityFlagNoData | StageLayout.LocalVolatilityFlagMeasureQ
        | StageLayout.LocalVolatilityFlagHasCaption | StageLayout.LocalVolatilityFlagBelowScale
        | StageLayout.LocalVolatilityFlagAboveScale;

    // The stages the model holds an array of.
    private const Lab11Stages HeldKinds = Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied;

    // Five 5 % steps to the unit: a scale end is a whole number of them over this.
    private const double StepsPerUnit = 1 / VolatilityScaleStep;

    // A quotient within this of a whole number is that number, so an exact multiple is not moved
    // a step by rounding.
    private const double Tolerance = 1e-9;

    // The round step ladder's mantissas, largest first (DEC-354): 5, 2.5, 2 and 1 times 10^n.
    private static readonly double[] StepMantissas = [5, 2.5, 2, 1];

    // An end with a fallback tick within this share of the scale needs no added tick (DS-20).
    private const double EndNearShare = 0.05;

    private static readonly Estimate NoError = Estimate.Undefined(new NoValidCell());

    private static readonly double[] QuoteStrikes = Enumerable.Range(0, QuoteStrikeCount).Select(Lab11Grid.QuoteStrike).ToArray();

    private static readonly double[] QuoteMaturities = Enumerable.Range(0, QuoteMaturityCount).Select(Lab11Grid.QuoteMaturity).ToArray();

    private static readonly double[] CurveStrikes = Enumerable.Range(0, SliceCurvePointCount).Select(CurveStrikeAt).ToArray();

    // u = tanh(ln(K / S0)) of each quote and curve strike, as Lab11Theory.LocalVolatility computes
    // it: the true local volatility is then the cached bracket times the time factor, bit for bit
    // (the bracket precedent of Lab11Run).
    private static readonly double[] QuoteStrikeU = QuoteStrikes.Select(StrikeU).ToArray();

    private static readonly double[] CurveStrikeU = CurveStrikes.Select(StrikeU).ToArray();

    private readonly bool _reusable;
    private readonly double[] _quoteBracket = new double[QuoteStrikeCount];
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _geometry = new double[GeometryCapacity];
    private readonly double[] _cells = new double[CellCount];
    private readonly byte[] _statuses = new byte[CellCount];
    private readonly double[] _sliceTrue = new double[QuoteStrikeCount];
    private readonly double[] _sliceImplied = new double[QuoteStrikeCount];
    private readonly double[] _sliceRecovered = new double[QuoteStrikeCount];
    private readonly double[] _curve = new double[SliceCurvePointCount];
    private readonly double[] _ticks = new double[MaxScaleTickCount];
    private int _tickCount;
    private HeldSurfaces? _held;
    private Scalars _s;

    private Lab11ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>
    /// The heat classes of the SVG stand-in, low to high: Tailwind's <c>heat-1..9</c> theme colours,
    /// literal so the class scan finds them.
    /// </summary>
    public static IReadOnlyList<string> HeatClasses { get; } =
    [
        "fill-heat-1", "fill-heat-2", "fill-heat-3", "fill-heat-4", "fill-heat-5",
        "fill-heat-6", "fill-heat-7", "fill-heat-8", "fill-heat-9",
    ];

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>The surface the heatmap shows.</summary>
    public Lab11Surface Surface => _s.Surface;

    /// <summary>The slice's quote maturity index <c>m</c>.</summary>
    public int SliceRow => _s.SliceRow;

    /// <summary>The slice maturity T*, snapped to the quote maturity <see cref="SliceRow"/>: where the marker stands.</summary>
    public double SliceMaturity => _s.SliceMaturity;

    /// <summary><c>true</c> for the card's compact stage: the selected heatmap only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary><c>true</c> for the model with no computed data: no cells, dots or implied line (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> when the shown surface is under Q, Prices or Implied (FIN-03, flag bit 1).</summary>
    public bool MeasureQ => Surface is Lab11Surface.Price or Lab11Surface.Implied;

    /// <summary><c>true</c> when the caption row counts the hatched cells: Implied, Recovered and Error with data (flag bit 2).</summary>
    public bool HasCaption => !NoData && Surface is Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error;

    /// <summary>The caption row's text; null for none.</summary>
    public string? Caption(Lab11Text lab11) => HasCaption ? lab11.Caption(Surface, InvalidCount) : null;

    /// <summary><c>true</c> when a drawn cell lies below the scale: its low end tick reads "at most" (flag bit 3).</summary>
    public bool BelowScale => _s.BelowScale;

    /// <summary><c>true</c> when a drawn cell lies above the scale: its top end tick reads "at least" (flag bit 4).</summary>
    public bool AboveScale => _s.AboveScale;

    /// <summary>
    /// The shown surface's hatched cells: Recovered and Error the invalid recovered cells, Implied
    /// its undefined cells; 0 on Local and Prices and under NoData.
    /// </summary>
    public int InvalidCount => _s.InvalidCount;

    /// <summary>The cells the repricing took from the nearest valid cell; 0 before any repricing.</summary>
    public int SubstitutedCount => _s.SubstitutedCount;

    /// <summary>The colour scale's low end.</summary>
    public double ScaleMin => _s.ScaleMin;

    /// <summary>The colour scale's top.</summary>
    public double ScaleMax => _s.ScaleMax;

    /// <summary>The colour scale's ticks, ascending (<see cref="ScaleTicksFor"/>).</summary>
    public IReadOnlyList<double> ScaleTicks => new ArraySegment<double>(_ticks, 0, _tickCount);

    /// <summary>The slice chart's y axis low end.</summary>
    public double SliceYMin => _s.SliceYMin;

    /// <summary>The slice chart's y axis top.</summary>
    public double SliceYMax => _s.SliceYMax;

    /// <summary>The slice plot's height in viewBox units, layout [17]: 0 in compact mode.</summary>
    public int SlicePlotHeight => IsCompact ? 0 : SliceViewBoxHeight;

    /// <summary>The cells, maturity-major (<c>m Q + q</c>), <c>NaN</c> for a hatched cell or under NoData.</summary>
    public IReadOnlyList<double> Cells => _cells;

    /// <summary>
    /// The cells' statuses, maturity-major: the recovered <see cref="Lab11CellStatus"/> on Recovered
    /// and Error, <see cref="StageLayout.LocalVolatilityStatusUndefined"/> for an undefined implied
    /// cell, else 0.
    /// </summary>
    public IReadOnlyList<byte> Statuses => _statuses;

    /// <summary>The true local volatility at the quote strikes at <see cref="SliceMaturity"/>.</summary>
    public IReadOnlyList<double> SliceTrueLocal => _sliceTrue;

    /// <summary>The implied volatility at the quote strikes at <see cref="SliceMaturity"/>; <c>NaN</c> where undefined (a gap).</summary>
    public IReadOnlyList<double> SliceImplied => _sliceImplied;

    /// <summary>The recovered local volatility at the quote strikes at <see cref="SliceMaturity"/>; <c>NaN</c> where invalid.</summary>
    public IReadOnlyList<double> SliceRecovered => _sliceRecovered;

    /// <summary>The true local volatility at <see cref="SliceMaturity"/> over the strike axis, at <see cref="CurveX"/>.</summary>
    public IReadOnlyList<double> SliceCurve => _curve;

    /// <summary>
    /// The stages drawn from the held arrays: incomplete in the snapshot, complete in an earlier
    /// one. The mask stays on the model; it is not packed.
    /// </summary>
    public Lab11Stages HeldStages => _s.HeldStages;

    /// <summary><c>true</c> while the selected heatmap's stage or, unless compact, the slice's implied line is incomplete.</summary>
    public bool HoldsVisible => _s.HoldsVisible;

    /// <summary>The stage tag of this model: Updating while a visible element is held, never Provisional.</summary>
    public StageTagKind TagKind => HoldsVisible ? StageTagKind.Updating : StageTagKind.None;

    /// <summary>
    /// The scales for <paramref name="theory"/>, a snapshot whose largest interior error is
    /// <paramref name="maxInteriorError"/>, and slice maturity <paramref name="sliceMaturity"/>:
    /// <see cref="VolatilityScale"/>, <see cref="ErrorScaleTop"/> and <see cref="SliceYAxis"/>.
    /// </summary>
    public static Lab11Scales ScalesFor(Lab11Theory theory, Estimate maxInteriorError, double sliceMaturity)
    {
        var (volatilityMin, volatilityMax) = VolatilityScale(theory);
        var (sliceMin, sliceMax) = SliceYAxis(theory, sliceMaturity);
        return new Lab11Scales(volatilityMin, volatilityMax, ErrorScaleTop(maxInteriorError), sliceMin, sliceMax);
    }

    /// <summary>
    /// The colour scale of <paramref name="surface"/> on <paramref name="scales"/>: the true, implied
    /// and recovered surfaces share the volatility scale, Prices is fixed at [0, 75] and Error is
    /// [0, top].
    /// </summary>
    public static (double Min, double Max) ScaleOf(Lab11Surface surface, Lab11Scales scales) => surface switch
    {
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered => (scales.VolatilityMin, scales.VolatilityMax),
        Lab11Surface.Price => (PriceScaleMin, PriceScaleMax),
        Lab11Surface.Error => (0, scales.ErrorMax),
        _ => throw new ArgumentOutOfRangeException(nameof(surface), surface, "Unknown surface."),
    };

    /// <summary>
    /// The colour scale's label column width in characters (spec Q-050, B4; DEC-426): the widest
    /// of <paramref name="plainTexts"/>, the scale's tick texts without prefix, with the first in its
    /// "at most" and the last in its "at least" form whether or not a cell lies beyond, so the
    /// column does not change with the flags. One text takes only the "at most" form, as the
    /// labels' own else-if; none gives 0. The canvas measures the same forms (local-volatility.js
    /// scaleTicks).
    /// </summary>
    public static int ScaleLabelColumnChars(IReadOnlyList<string> plainTexts, Lab11Text lab11)
    {
        ArgumentNullException.ThrowIfNull(plainTexts);
        var widest = 0;
        var last = plainTexts.Count - 1;
        for (var t = 0; t <= last; t++)
        {
            var text = t == 0 ? lab11.AtMost(plainTexts[t])
                : t == last ? lab11.AtLeast(plainTexts[t])
                : plainTexts[t];
            widest = Math.Max(widest, text.Length);
        }

        return widest;
    }

    /// <summary>
    /// The colour scale's ticks over [<paramref name="min"/>, <paramref name="max"/>] (DEC-354),
    /// ascending, written into <paramref name="ticks"/> (at least <see cref="MaxScaleTickCount"/>
    /// long); returns their count. The ticks are the multiples of the largest step of the ladder 1,
    /// 2, 2.5 or 5 times 10^n that splits the scale into 3 to 5 equal intervals, so both ends are
    /// ticks: [0, 75] gives 0, 25, 50, 75 and [15 %, 25 %] gives 15, 17.5, 20, 22.5, 25 %. When no
    /// step fits ([5 %, 40 %]), the shared round ticks (<see cref="ChartTicks.For"/>, target 5) with
    /// the ends added as DS-20 does (<see cref="ChartTicks.WithEnds"/>). Each tick is rounded to its
    /// step's decimals. It allocates nothing.
    /// </summary>
    public static int ScaleTicksFor(double min, double max, Span<double> ticks)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || !(max > min))
        {
            throw new ArgumentException("The colour scale must be finite and increasing.", nameof(max));
        }

        if (ticks.Length < MaxScaleTickCount)
        {
            throw new ArgumentException("The tick buffer is shorter than the most ticks.", nameof(ticks));
        }

        var span = max - min;
        var magnitude = (int)Math.Floor(Math.Log10(span));

        // A step of 10^magnitude splits the span into fewer than 10 parts and one of 10^(magnitude - 1)
        // into at least 10, so the fitting steps lie at these two magnitudes; one more above covers a
        // span a rounding just below a power of ten. Largest first.
        for (var k = magnitude + 1; k >= magnitude - 1; k--)
        {
            foreach (var mantissa in StepMantissas)
            {
                var step = OneTwoFive(1, k) * mantissa;
                var parts = span / step;
                var first = min / step;
                var whole = Math.Round(parts);
                if (whole is >= MinScaleIntervals and <= MaxScaleIntervals
                    && Math.Abs(parts - whole) < Tolerance && Math.Abs(first - Math.Round(first)) < Tolerance)
                {
                    var decimals = StepDecimals(step);
                    for (var t = 0; t <= whole; t++)
                    {
                        ticks[t] = Rounded((Math.Round(first) + t) * step, decimals);
                    }

                    return (int)whole + 1;
                }
            }
        }

        // The fallback: ChartTicks.For's round ticks, then the ends DS-20 adds (ChartTicks.WithEnds),
        // written here without the lists those return.
        var roundStep = ChartTicks.NiceStepFor(min, max, ScaleTickTarget);
        var roundDecimals = StepDecimals(roundStep);
        var low = (long)Math.Ceiling((min / roundStep) - Tolerance);
        var high = (long)Math.Floor((max / roundStep) + Tolerance);
        var near = EndNearShare * span * (1 + Tolerance);
        var count = 0;
        if (low > high || Rounded(low * roundStep, roundDecimals) - min > near)
        {
            ticks[count++] = min;
        }

        for (var i = low; i <= high; i++)
        {
            ticks[count++] = Rounded(i * roundStep, roundDecimals);
        }

        if (low > high || max - ticks[count - 1] > near)
        {
            ticks[count++] = max;
        }

        return count;
    }

    /// <summary>
    /// The volatility scale (DEC-352) the true, implied and recovered surfaces share: the floor is
    /// the largest multiple of 5 % at or below 0.9 times the smallest true local volatility on the
    /// quote grid, never below 0; the top is the smallest multiple of 5 % at or above 1.1 times the
    /// largest. A flat 20 % gives [15 %, 25 %].
    /// </summary>
    public static (double Min, double Max) VolatilityScale(Lab11Theory theory)
    {
        ArgumentNullException.ThrowIfNull(theory);
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        for (var m = 0; m < QuoteMaturityCount; m++)
        {
            var t = Lab11Grid.QuoteMaturity(m);
            for (var q = 0; q < QuoteStrikeCount; q++)
            {
                var sigma = theory.LocalVolatility(t, Lab11Grid.QuoteStrike(q));
                min = Math.Min(min, sigma);
                max = Math.Max(max, sigma);
            }
        }

        var floor = Math.Max(0, Math.Floor((VolatilityFloorShare * min * StepsPerUnit) + Tolerance));
        var top = Math.Ceiling((VolatilityTopShare * max * StepsPerUnit) - Tolerance);
        return (floor / StepsPerUnit, top / StepsPerUnit);
    }

    /// <summary>
    /// The Error scale's top: the smallest value of the 1-2-5 sequence at or above
    /// max(0.01, <paramref name="maxInteriorError"/>), so at least 1 percentage point; 0.01 when the
    /// largest interior error is undefined (no valid interior cell). The scale is sequential from 0.
    /// </summary>
    public static double ErrorScaleTop(Estimate maxInteriorError)
    {
        ArgumentNullException.ThrowIfNull(maxInteriorError);
        if (!maxInteriorError.IsDefined || !(maxInteriorError.Value > ErrorScaleLeastTop))
        {
            return ErrorScaleLeastTop;
        }

        // The decade 10^k at or below the value, then the first of 1, 2, 5, 10 times it at or
        // above; a negative decade divides, so 0.02 is the double nearest the decimal.
        var value = maxInteriorError.Value;
        var k = (int)Math.Floor(Math.Log10(value));
        for (var i = 0; i < 3; i++)
        {
            var candidate = OneTwoFive(i switch { 0 => 1, 1 => 2, _ => 5 }, k);
            if (candidate >= value * (1 - Tolerance))
            {
                return candidate;
            }
        }

        return OneTwoFive(1, k + 1);
    }

    /// <summary>
    /// The slice chart's y range (DS-18, DS-19) at <paramref name="sliceMaturity"/>: the true local
    /// volatility at the quote strikes over t in [0, T*] - linear in t, so its ends are at t = 0 and
    /// t = T* - padded by 10 % of its span each side; a span under 4 percentage points widens to 4,
    /// centred on the volatility's range; the low end is floored at 0, keeping the 4-point span.
    /// </summary>
    public static (double Min, double Max) SliceYAxis(Lab11Theory theory, double sliceMaturity)
    {
        ArgumentNullException.ThrowIfNull(theory);
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        for (var q = 0; q < QuoteStrikeCount; q++)
        {
            var strike = Lab11Grid.QuoteStrike(q);
            for (var end = 0; end < 2; end++)
            {
                var sigma = theory.LocalVolatility(end == 0 ? 0 : sliceMaturity, strike);
                min = Math.Min(min, sigma);
                max = Math.Max(max, sigma);
            }
        }

        var pad = SlicePaddingShare * (max - min);
        var low = min - pad;
        var high = max + pad;
        if (high - low < SliceMinimumSpan)
        {
            var centre = (min + max) / 2;
            low = centre - (SliceMinimumSpan / 2);
            high = centre + (SliceMinimumSpan / 2);
        }

        if (low < 0)
        {
            low = 0;
            high = Math.Max(high, SliceMinimumSpan);
        }

        return (low, high);
    }

    /// <summary>
    /// The heat stop of <paramref name="value"/> on the scale [<paramref name="min"/>,
    /// <paramref name="max"/>], 0..8: the nearest of the nine evenly spaced stops; a value beyond
    /// the scale takes the end stop.
    /// </summary>
    public static int HeatStop(double value, double min, double max)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Only a number has a heat stop.");
        }

        var share = Math.Clamp((value - min) / (max - min), 0, 1);
        return (int)Math.Round(share * (HeatStopCount - 1), MidpointRounding.AwayFromZero);
    }

    /// <summary>The factor from <paramref name="surface"/>'s values to those shown: 1 for prices, 100 (percent) for the rest.</summary>
    public static double DisplayFactor(Lab11Surface surface) => surface == Lab11Surface.Price ? 1 : 100;

    /// <summary>The quote strike <c>K_q</c>, a cell's centre.</summary>
    public static double QuoteStrikeAt(int q)
    {
        CheckIndex(q, QuoteStrikeCount);
        return QuoteStrikes[q];
    }

    /// <summary>The quote maturity <c>T_m</c>, a cell's centre.</summary>
    public static double QuoteMaturityAt(int m)
    {
        CheckIndex(m, QuoteMaturityCount);
        return QuoteMaturities[m];
    }

    /// <summary>The strike of curve point <paramref name="j"/>: <c>KMin + j (KMax - KMin) / 240</c>.</summary>
    public static double CurveX(int j)
    {
        CheckIndex(j, SliceCurvePointCount);
        return CurveStrikes[j];
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/> shown per <paramref name="parameters"/> on
    /// <paramref name="scales"/>, or the scales of the snapshot's theory and largest interior error.
    /// A stage the snapshot does not hold has nothing to draw from: the selected surface's missing
    /// stage draws as NoData.
    /// </summary>
    public static Lab11ChartModel From(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Scales? scales = null, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab11ChartModel(reusable: false);
        model.WriteSnapshot(snapshot, parameters, scales, compact);
        model._held = null;
        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> with no computed data (NoData, the DEC-54 model):
    /// the axes, the scale, the marker and the true local volatility curve; no cells, dots or
    /// implied line, and no tag.
    /// </summary>
    public static Lab11ChartModel NotComputed(Lab11Parameters parameters, Lab11Scales? scales = null, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab11Theory.For(parameters);
        var model = new Lab11ChartModel(reusable: false);
        model.Write(theory, parameters, Lab11Stages.None, held: null, scales ?? ScalesFor(theory, NoError, parameters.SliceMaturity),
            compact, notComputed: true);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab11ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="scales"/> (the held drag-start scales during
    /// a model drag), or the snapshot's own scales; every stage the snapshot does not hold is drawn
    /// from the last snapshot that did. Returns this model.
    /// </summary>
    public Lab11ChartModel Update(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Scales? scales = null, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        WriteSnapshot(snapshot, parameters, scales, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets. The held arrays stay here.</summary>
    public Lab11ChartModel Copy()
    {
        var copy = new Lab11ChartModel(reusable: false) { _s = _s };
        _cells.CopyTo(copy._cells, 0);
        _statuses.CopyTo(copy._statuses, 0);
        _sliceTrue.CopyTo(copy._sliceTrue, 0);
        _sliceImplied.CopyTo(copy._sliceImplied, 0);
        _sliceRecovered.CopyTo(copy._sliceRecovered, 0);
        _curve.CopyTo(copy._curve, 0);
        _ticks.CopyTo(copy._ticks, 0);
        copy._tickCount = _tickCount;
        return copy;
    }

    /// <summary>Cell (<paramref name="m"/>, <paramref name="q"/>)'s value; <c>NaN</c> when hatched or under NoData.</summary>
    public double Cell(int m, int q) => _cells[CellIndex(m, q)];

    /// <summary>Cell (<paramref name="m"/>, <paramref name="q"/>)'s status code (<see cref="Statuses"/>).</summary>
    public int Status(int m, int q) => _statuses[CellIndex(m, q)];

    /// <summary><c>true</c> when cell (<paramref name="m"/>, <paramref name="q"/>) is drawn hatched: data, but no number.</summary>
    public bool IsHatched(int m, int q) => !NoData && double.IsNaN(Cell(m, q));

    /// <summary>The viewBox x of <paramref name="strike"/>, on the heatmap and the slice.</summary>
    public double ViewX(double strike) => (strike - StrikeMin) / (StrikeMax - StrikeMin) * ViewBoxWidth;

    /// <summary>The heatmap's viewBox y of the maturity <paramref name="maturity"/>, upward.</summary>
    public double ViewY(double maturity) => ViewBoxHeight - ((maturity - MaturityMin) / (MaturityMax - MaturityMin) * ViewBoxHeight);

    /// <summary>The slice's viewBox y of the volatility <paramref name="volatility"/>.</summary>
    public double SliceViewY(double volatility) =>
        SliceViewBoxHeight - ((volatility - SliceYMin) / (SliceYMax - SliceYMin) * SliceViewBoxHeight);

    /// <summary>
    /// The heatmap's runs for the SVG stand-in: per row, bottom to top and left to right, the
    /// longest runs of neighbouring cells of one heat stop or all hatched, each one rectangle.
    /// Empty under NoData.
    /// </summary>
    public IReadOnlyList<Lab11HeatRun> HeatRuns()
    {
        var runs = new List<Lab11HeatRun>();
        if (NoData)
        {
            return runs;
        }

        for (var m = 0; m < QuoteMaturityCount; m++)
        {
            var first = 0;
            var stop = StopAt(m, 0);
            for (var q = 1; q <= QuoteStrikeCount; q++)
            {
                var next = q < QuoteStrikeCount ? StopAt(m, q) : int.MinValue;
                if (next != stop)
                {
                    runs.Add(new Lab11HeatRun(m, first, q - first, stop));
                    first = q;
                    stop = next;
                }
            }
        }

        return runs;
    }

    /// <summary>
    /// The model packed per layout v13's local volatility kind into this model's own pack buffers,
    /// reused by every pack: the exact-length geometry and layout views of <c>draw</c>, valid until
    /// the next <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindLocalVolatility;
        layout[StageLayout.LocalVolatilityQuoteStrikeCountIndex] = QuoteStrikeCount;
        layout[StageLayout.LocalVolatilityQuoteMaturityCountIndex] = QuoteMaturityCount;
        layout[StageLayout.LocalVolatilitySurfaceIndex] = (int)Surface;
        layout[StageLayout.LocalVolatilitySliceRowIndex] = SliceRow;
        layout[StageLayout.ProgressIndex] = Lab11Grid.WorkItems;
        layout[StageLayout.LocalVolatilityInvalidCountIndex] = InvalidCount;
        layout[StageLayout.LocalVolatilitySubstitutedCountIndex] = SubstitutedCount;
        layout[StageLayout.LocalVolatilityCellsOffsetIndex] = CellsOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Lab11Grid.WorkItems;
        layout[StageLayout.LocalVolatilityStatusOffsetIndex] = StatusOffset;
        layout[StageLayout.LocalVolatilitySliceOffsetIndex] = SliceOffset;
        layout[StageLayout.LocalVolatilitySliceCurveOffsetIndex] = SliceCurveOffset;
        layout[StageLayout.LocalVolatilityScaleTickCountIndex] = _tickCount;
        layout[StageLayout.LocalVolatilityScaleTickOffsetIndex] = ScaleTickOffset;
        layout[StageLayout.LocalVolatilitySlicePlotHeightIndex] = SlicePlotHeight;
        layout[StageLayout.LocalVolatilityFlagsIndex] = Flags;

        var geometry = _geometry;
        geometry[StageLayout.LocalVolatilityStrikeMinIndex] = StrikeMin;
        geometry[StageLayout.LocalVolatilityStrikeMaxIndex] = StrikeMax;
        geometry[StageLayout.LocalVolatilityMaturityMinIndex] = MaturityMin;
        geometry[StageLayout.LocalVolatilityMaturityMaxIndex] = MaturityMax;
        geometry[StageLayout.LocalVolatilityScaleMinIndex] = ScaleMin;
        geometry[StageLayout.LocalVolatilityScaleMaxIndex] = ScaleMax;
        geometry[StageLayout.LocalVolatilitySliceMaturityIndex] = SliceMaturity;
        geometry[StageLayout.LocalVolatilitySliceYMinIndex] = SliceYMin;
        geometry[StageLayout.LocalVolatilitySliceYMaxIndex] = SliceYMax;
        geometry[StageLayout.LocalVolatilityGeometryHeaderLength - 1] = 0;
        _cells.CopyTo(geometry, CellsOffset);
        for (var c = 0; c < CellCount; c++)
        {
            geometry[StatusOffset + c] = _statuses[c];
        }

        for (var q = 0; q < QuoteStrikeCount; q++)
        {
            var at = SliceOffset + (StageLayout.LocalVolatilitySliceStride * q);
            geometry[at] = _sliceTrue[q];
            geometry[at + 1] = _sliceImplied[q];
            geometry[at + 2] = _sliceRecovered[q];
        }

        _curve.CopyTo(geometry, SliceCurveOffset);
        Array.Copy(_ticks, 0, geometry, ScaleTickOffset, _tickCount);
        return new Lab01PackedChart(geometry.AsSpan(0, ScaleTickOffset + _tickCount), layout);
    }

    /// <summary>
    /// Reads an immutable model back from arrays packed per layout v13's local volatility kind;
    /// anything else throws. The held mask is not packed: the model read back holds no stage, and
    /// an Updating tag reads back as <see cref="HoldsVisible"/>.
    /// </summary>
    public static Lab11ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindLocalVolatility
            || layout[StageLayout.TagKindIndex] is not ((int)StageTagKind.None or (int)StageTagKind.Updating)
            || layout[StageLayout.ProgressIndex] != Lab11Grid.WorkItems
            || layout[StageLayout.PrefixIndex] != Lab11Grid.WorkItems
            || layout[StageLayout.LocalVolatilityQuoteStrikeCountIndex] != QuoteStrikeCount
            || layout[StageLayout.LocalVolatilityQuoteMaturityCountIndex] != QuoteMaturityCount
            || layout[StageLayout.LocalVolatilitySurfaceIndex] is < (int)Lab11Surface.Local or > (int)Lab11Surface.Error
            || layout[StageLayout.LocalVolatilitySliceRowIndex] is < 0 or >= QuoteMaturityCount
            || layout[StageLayout.LocalVolatilityInvalidCountIndex] is < 0 or > CellCount
            || layout[StageLayout.LocalVolatilitySubstitutedCountIndex] is < 0 or > CellCount
            || layout[StageLayout.LocalVolatilityScaleTickCountIndex] is < 2 or > MaxScaleTickCount
            || layout[StageLayout.LocalVolatilitySlicePlotHeightIndex] is not (0 or SliceViewBoxHeight)
            || layout[StageLayout.LocalVolatilityFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var surface = (Lab11Surface)layout[StageLayout.LocalVolatilitySurfaceIndex];
        var flags = layout[StageLayout.LocalVolatilityFlagsIndex];
        var noData = (flags & StageLayout.LocalVolatilityFlagNoData) != 0;
        var measureQ = surface is Lab11Surface.Price or Lab11Surface.Implied;
        var hasCaption = !noData && surface is Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error;
        if (layout[StageLayout.LocalVolatilityCellsOffsetIndex] != CellsOffset
            || layout[StageLayout.LocalVolatilityStatusOffsetIndex] != StatusOffset
            || layout[StageLayout.LocalVolatilitySliceOffsetIndex] != SliceOffset
            || layout[StageLayout.LocalVolatilitySliceCurveOffsetIndex] != SliceCurveOffset
            || layout[StageLayout.LocalVolatilityScaleTickOffsetIndex] != ScaleTickOffset
            || geometry.Length != ScaleTickOffset + layout[StageLayout.LocalVolatilityScaleTickCountIndex]
            || ((flags & StageLayout.LocalVolatilityFlagMeasureQ) != 0) != measureQ
            || ((flags & StageLayout.LocalVolatilityFlagHasCaption) != 0) != hasCaption)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab11ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Surface = surface,
                SliceRow = layout[StageLayout.LocalVolatilitySliceRowIndex],
                SliceMaturity = geometry[StageLayout.LocalVolatilitySliceMaturityIndex],
                IsCompact = layout[StageLayout.LocalVolatilitySlicePlotHeightIndex] == 0,
                NoData = noData,
                BelowScale = (flags & StageLayout.LocalVolatilityFlagBelowScale) != 0,
                AboveScale = (flags & StageLayout.LocalVolatilityFlagAboveScale) != 0,
                InvalidCount = layout[StageLayout.LocalVolatilityInvalidCountIndex],
                SubstitutedCount = layout[StageLayout.LocalVolatilitySubstitutedCountIndex],
                ScaleMin = geometry[StageLayout.LocalVolatilityScaleMinIndex],
                ScaleMax = geometry[StageLayout.LocalVolatilityScaleMaxIndex],
                SliceYMin = geometry[StageLayout.LocalVolatilitySliceYMinIndex],
                SliceYMax = geometry[StageLayout.LocalVolatilitySliceYMaxIndex],
                HoldsVisible = layout[StageLayout.TagKindIndex] == (int)StageTagKind.Updating,
                HeldStages = Lab11Stages.None,
            },
        };

        geometry.Slice(CellsOffset, CellCount).CopyTo(model._cells);
        for (var c = 0; c < CellCount; c++)
        {
            var status = geometry[StatusOffset + c];
            if (status != Math.Floor(status)
                || !((status >= (int)Lab11CellStatus.Valid && status <= (int)Lab11CellStatus.Negative)
                    || status == StageLayout.LocalVolatilityStatusUndefined))
            {
                throw new ArgumentException("A cell status is not a status code.", nameof(geometry));
            }

            model._statuses[c] = (byte)status;
        }

        for (var q = 0; q < QuoteStrikeCount; q++)
        {
            var at = SliceOffset + (StageLayout.LocalVolatilitySliceStride * q);
            model._sliceTrue[q] = geometry[at];
            model._sliceImplied[q] = geometry[at + 1];
            model._sliceRecovered[q] = geometry[at + 2];
        }

        geometry.Slice(SliceCurveOffset, SliceCurvePointCount).CopyTo(model._curve);
        model._tickCount = layout[StageLayout.LocalVolatilityScaleTickCountIndex];
        geometry.Slice(ScaleTickOffset, model._tickCount).CopyTo(model._ticks);
        return model;
    }

    // Layout [23]: bits 0-4 (StageLayout.LocalVolatilityFlag*).
    private int Flags =>
        (NoData ? StageLayout.LocalVolatilityFlagNoData : 0)
        | (MeasureQ ? StageLayout.LocalVolatilityFlagMeasureQ : 0)
        | (HasCaption ? StageLayout.LocalVolatilityFlagHasCaption : 0)
        | (BelowScale ? StageLayout.LocalVolatilityFlagBelowScale : 0)
        | (AboveScale ? StageLayout.LocalVolatilityFlagAboveScale : 0);

    // The stage a surface's heatmap is drawn from: none for the true local volatility (its
    // theory), the quotes for Prices.
    private static Lab11Stages StageOf(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => Lab11Stages.None,
        Lab11Surface.Price => Lab11Stages.Quotes,
        Lab11Surface.Implied => Lab11Stages.Implied,
        Lab11Surface.Recovered or Lab11Surface.Error => Lab11Stages.Recovered,
        _ => throw new ArgumentOutOfRangeException(nameof(surface), surface, "Unknown surface."),
    };

    // Holds the snapshot's complete stages, then writes the chart from the held snapshots.
    private void WriteSnapshot(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Scales? scales, bool compact)
    {
        var held = _held ??= new HeldSurfaces();
        held.Read(snapshot);
        var error = (held.Stages & Lab11Stages.Recovered) != 0 ? held.MaxInteriorError : NoError;
        Write(snapshot.Theory, parameters, snapshot.CompleteStages, held,
            scales ?? ScalesFor(snapshot.Theory, error, parameters.SliceMaturity), compact, notComputed: false);
    }

    // Writes the chart into this model's buffers: the selected surface's cells and statuses from the
    // theory or the held snapshots, the slice at the snapped T*, the scale and its ticks, the flags.
    // Only the selected surface's cells and the slice row's are read from a snapshot.
    private void Write(
        Lab11Theory theory, Lab11Parameters parameters, Lab11Stages complete, HeldSurfaces? held, Lab11Scales scales, bool compact, bool notComputed)
    {
        for (var q = 0; q < QuoteStrikeCount; q++)
        {
            var u = QuoteStrikeU[q];
            _quoteBracket[q] = theory.BaseVolatility * (1 + theory.Skew * u + theory.Curvature * u * u);
        }

        var surface = parameters.Surface;
        var (scaleMin, scaleMax) = ScaleOf(surface, scales);
        if (!double.IsFinite(scaleMin) || !double.IsFinite(scaleMax) || !(scaleMax > scaleMin)
            || !double.IsFinite(scales.SliceYMin) || !double.IsFinite(scales.SliceYMax) || !(scales.SliceYMax > scales.SliceYMin))
        {
            throw new ArgumentException("The colour scale and the slice's y axis must be finite and increasing.", nameof(scales));
        }

        var available = held?.Stages ?? Lab11Stages.None;
        var stage = StageOf(surface);
        var noData = notComputed || (stage != Lab11Stages.None && (available & stage) == 0);
        var invalid = 0;
        bool below = false, above = false;

        // The snapshot the selected surface reads; none for the true local volatility.
        var source = noData ? null : held?.Of(stage);
        for (var m = 0; m < QuoteMaturityCount; m++)
        {
            var timeFactor = 1 + theory.TermSlope * QuoteMaturities[m];
            for (var q = 0; q < QuoteStrikeCount; q++)
            {
                var c = (m * QuoteStrikeCount) + q;
                var value = double.NaN;
                byte status = 0;
                if (!noData)
                {
                    switch (surface)
                    {
                        case Lab11Surface.Local:
                            value = _quoteBracket[q] * timeFactor;
                            break;
                        case Lab11Surface.Price:
                            value = source!.Quote(m, q);
                            break;
                        case Lab11Surface.Implied:
                            if (source!.TryImpliedVolatility(m, q, out var implied))
                            {
                                value = implied;
                            }
                            else
                            {
                                status = StageLayout.LocalVolatilityStatusUndefined;
                                invalid += 1;
                            }

                            break;
                        default:
                            status = (byte)source!.RecoveredStatus(m, q);
                            if (status == (byte)Lab11CellStatus.Valid)
                            {
                                value = surface == Lab11Surface.Recovered
                                    ? source.TryRecovered(m, q, out var sigma) ? sigma : double.NaN
                                    : source.TryError(m, q, out var error) ? error : double.NaN;
                            }
                            else
                            {
                                invalid += 1;
                            }

                            break;
                    }

                    below |= value < scaleMin;
                    above |= value > scaleMax;
                }

                _cells[c] = value;
                _statuses[c] = status;
            }
        }

        var row = Lab11Grid.QuoteMaturityIndexOf(parameters.SliceMaturity);
        var sliceMaturity = QuoteMaturities[row];
        var sliceFactor = 1 + theory.TermSlope * sliceMaturity;
        var impliedRow = notComputed ? null : held?.Of(Lab11Stages.Implied);
        var recoveredRow = notComputed ? null : held?.Of(Lab11Stages.Recovered);
        for (var q = 0; q < QuoteStrikeCount; q++)
        {
            _sliceTrue[q] = _quoteBracket[q] * sliceFactor;
            _sliceImplied[q] = impliedRow is not null && impliedRow.TryImpliedVolatility(row, q, out var implied) ? implied : double.NaN;
            _sliceRecovered[q] = recoveredRow is not null && recoveredRow.TryRecovered(row, q, out var sigma) ? sigma : double.NaN;
        }

        for (var j = 0; j < SliceCurvePointCount; j++)
        {
            var u = CurveStrikeU[j];
            var bracket = theory.BaseVolatility * (1 + theory.Skew * u + theory.Curvature * u * u);
            _curve[j] = bracket * sliceFactor;
        }

        _tickCount = ScaleTicksFor(scaleMin, scaleMax, _ticks);

        var heatmapIncomplete = stage != Lab11Stages.None && (complete & stage) == 0;
        var sliceIncomplete = !compact && (complete & Lab11Stages.Implied) == 0;
        _s = new Scalars
        {
            Surface = surface,
            SliceRow = row,
            SliceMaturity = sliceMaturity,
            IsCompact = compact,
            NoData = noData,
            BelowScale = below,
            AboveScale = above,
            InvalidCount = invalid,
            SubstitutedCount = !notComputed && (available & Lab11Stages.Repriced) != 0 ? held!.SubstitutedCount : 0,
            ScaleMin = scaleMin,
            ScaleMax = scaleMax,
            SliceYMin = scales.SliceYMin,
            SliceYMax = scales.SliceYMax,
            HoldsVisible = !notComputed && (heatmapIncomplete || sliceIncomplete),
            HeldStages = notComputed ? Lab11Stages.None : available & ~complete,
        };
    }

    // The heat stop of cell (m, q), or Hatch.
    private int StopAt(int m, int q)
    {
        var value = _cells[(m * QuoteStrikeCount) + q];
        return double.IsNaN(value) ? Lab11HeatRun.Hatch : HeatStop(value, ScaleMin, ScaleMax);
    }

    // Curve point j of 241 evenly spaced over the strike axis, the last exactly its top.
    private static double CurveStrikeAt(int j) =>
        j == SliceCurvePointCount - 1 ? StrikeMax : StrikeMin + ((StrikeMax - StrikeMin) * j / (SliceCurvePointCount - 1));

    // u = tanh(ln(K / S0)), as Lab11Theory.LocalVolatility computes it.
    private static double StrikeU(double strike) => Math.Tanh(Math.Log(strike / Lab11.InitialPrice));

    // mantissa times 10^k, dividing for a negative k so the result is the double nearest the decimal.
    private static double OneTwoFive(int mantissa, int k) =>
        k >= 0 ? mantissa * Math.Pow(10, k) : mantissa / Math.Pow(10, -k);

    // The decimals a multiple of step needs: those of step itself (0.025 needs 3), at most 15.
    private static int StepDecimals(double step)
    {
        var decimals = 0;
        while (decimals < 15 && Math.Abs(step - Math.Round(step, decimals)) > step * Tolerance)
        {
            decimals++;
        }

        return decimals;
    }

    // value rounded to decimals, a negative zero as 0.
    private static double Rounded(double value, int decimals)
    {
        var rounded = Math.Round(value, decimals);
        return rounded == 0 ? 0 : rounded;
    }

    private static int CellIndex(int m, int q)
    {
        CheckIndex(m, QuoteMaturityCount);
        CheckIndex(q, QuoteStrikeCount);
        return (m * QuoteStrikeCount) + q;
    }

    private static void CheckIndex(int index, int count)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be 0..{count - 1}.");
        }
    }

    // The newest snapshot the model has seen that held each stage complete (question 15): a
    // snapshot is immutable, so a held stage is read through it when drawn, never copied.
    private sealed class HeldSurfaces
    {
        private Lab11Snapshot? _quotes;
        private Lab11Snapshot? _recovered;
        private Lab11Snapshot? _repriced;
        private Lab11Snapshot? _implied;
        private Lab11Snapshot? _source;

        public Lab11Stages Stages { get; private set; }

        public Estimate MaxInteriorError => _recovered?.MaxInteriorError ?? NoError;

        public int SubstitutedCount => _repriced?.SubstitutedCount ?? 0;

        // The snapshot holding stage complete, or null (always for None).
        public Lab11Snapshot? Of(Lab11Stages stage) => stage switch
        {
            Lab11Stages.Quotes => _quotes,
            Lab11Stages.Recovered => _recovered,
            Lab11Stages.Repriced => _repriced,
            Lab11Stages.Implied => _implied,
            _ => null,
        };

        // A snapshot is immutable: the one read last is not read again.
        public void Read(Lab11Snapshot snapshot)
        {
            if (ReferenceEquals(snapshot, _source))
            {
                return;
            }

            _source = snapshot;
            var complete = snapshot.CompleteStages;
            if ((complete & Lab11Stages.Quotes) != 0)
            {
                _quotes = snapshot;
            }

            if ((complete & Lab11Stages.Recovered) != 0)
            {
                _recovered = snapshot;
            }

            if ((complete & Lab11Stages.Repriced) != 0)
            {
                _repriced = snapshot;
            }

            if ((complete & Lab11Stages.Implied) != 0)
            {
                _implied = snapshot;
            }

            Stages |= complete & HeldKinds;
        }
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public Lab11Surface Surface;
        public int SliceRow;
        public double SliceMaturity;
        public bool IsCompact;
        public bool NoData;
        public bool BelowScale;
        public bool AboveScale;
        public int InvalidCount;
        public int SubstitutedCount;
        public double ScaleMin;
        public double ScaleMax;
        public double SliceYMin;
        public double SliceYMax;
        public bool HoldsVisible;
        public Lab11Stages HeldStages;
    }
}
