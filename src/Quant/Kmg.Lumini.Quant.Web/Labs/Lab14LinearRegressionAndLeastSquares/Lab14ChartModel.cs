using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One drag target's centre (spec Q-066, *Stage module*, the <c>drag</c> hook): in data units
/// from <see cref="Lab14ChartModel"/>'s handle members, or in pixels for
/// <see cref="Lab14ChartModel.Hit"/>. <paramref name="Side"/> is 0 for a handle inside its plot;
/// a trial handle whose y lies beyond the scatter's y axis is pinned to that edge with
/// <paramref name="Side"/> 1 above the top and -1 below the bottom, its chevron pointing out
/// (DEC-511, DEC-166).
/// </summary>
public readonly record struct Lab14Handle(Lab14DragTarget Target, double X, double Y, int Side);

/// <summary>
/// The least-squares ring on the SSE map (spec Q-066, *The SSE map*): its centre clamped per axis
/// to the map's ranges, and on each axis the side it was clamped to - -1 below the range, 1 above,
/// 0 inside - so a ring outside the map is drawn whole on the nearest edge point with the outward
/// chevron in the empirical role.
/// </summary>
public readonly record struct Lab14MapRing(double C0, double C1, int SideC0, int SideC1)
{
    /// <summary><c>true</c> when the least-squares minimum lies outside the map: the ring carries a chevron.</summary>
    public bool HasChevron => SideC0 != 0 || SideC1 != 0;
}

/// <summary>
/// LAB14's charts in data units (spec Q-066, *Stage module: layout v16*, *The scatter*, *The SSE
/// map and the residual plot*): from the shown <see cref="Lab14Snapshot"/> and the computation's
/// <see cref="ILab14Computation.X"/> and <see cref="ILab14Computation.Y"/> (or the parameters
/// alone, the DEC-54 model with NoData) to the scatter's points and lines, the trial line and its
/// handles, the extra point, the SSE map with its header and the least-squares residuals; packed
/// into the two arrays of <c>draw</c> (layout v16, <see cref="StageLayout.KindRegression"/>) and
/// read back by <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Axes</b> (<see cref="AxesFor"/>): from the model values only - the trial line never
/// sets them (DEC-511) - and held during any drag (rule 2).</para>
/// <para><b>The SSE map</b> (Q-065 R4): G x G cell centres (<see cref="MapSize"/>), slope-major,
/// each <see cref="Lab14Fit.SseAt"/>, into a buffer of the model's own, refilled only when the fit
/// changes - never on a trial line change. The header holds the contours' centre, m, XMean, Sxx
/// and the level base L (<see cref="LevelBase"/>).</para>
/// <para><b>Compact</b> (a card preview): the scatter's points, the true and the least-squares
/// line only - the small plots' height is 0.</para>
/// </remarks>
public sealed class Lab14ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the scatter's viewBox (the other kinds' 2:1 main plot).</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of each small plot's viewBox (the SSE map and the residuals), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most points packed: the largest n.</summary>
    public const int MaxPoints = 1_000;

    /// <summary>The SSE map's side G: G x G cells.</summary>
    public const int MapSize = 41;

    /// <summary>The SSE map's lowest c0, the trial intercept slider's minimum.</summary>
    public const double MapC0Min = -10;

    /// <summary>The SSE map's highest c0, the trial intercept slider's maximum.</summary>
    public const double MapC0Max = 10;

    /// <summary>The SSE map's lowest c1, the trial slope slider's minimum.</summary>
    public const double MapC1Min = -5;

    /// <summary>The SSE map's highest c1, the trial slope slider's maximum.</summary>
    public const double MapC1Max = 5;

    /// <summary>The trial line's left handle's x.</summary>
    public const double LeftHandleX = -2;

    /// <summary>The trial line's right handle's x.</summary>
    public const double RightHandleX = 2;

    /// <summary>Every drag target's square target side in px (WCAG 2.5.8; regression.js RegressionHandleTargetPx).</summary>
    public const double HandleTargetPx = 24;

    /// <summary>The scatter's x half-width with the extra point off: the design's.</summary>
    public const double XHalfWidth = Lab14.DesignHalfWidth;

    /// <summary>The scatter's x half-width with the extra point on (DS-12).</summary>
    public const double ExtraXHalfWidth = 6;

    /// <summary>The share of the x half-width added at each x end (review round 1, R1-5): [-3.3, 3.3], or [-6.6, 6.6].</summary>
    public const double XPadShare = 0.1;

    /// <summary>The share of the scatter's y content span added at each y end before rounding (review round 1, R1-5).</summary>
    public const double YPadShare = 0.05;

    /// <summary>The residual plot's half-range over the widest residual it expects (review round 1, R1-5).</summary>
    public const double ResidualHeadroom = 1.1;

    /// <summary>The share of the y axis its content spans at least, else its ends round to a tenth of the step (DEC-399).</summary>
    public const double FittedShare = 0.8;

    // The scatter's y tick target, which the padded y ends round to (DEC-399).
    private const int YTickTarget = 5;

    /// <summary>The colour base's floor per fit point (regression.js RegressionBaseFloor).</summary>
    public const double BaseFloor = 1e-12;

    /// <summary>The half-width a degenerate y range (or residual range) is opened to, so the axes never collapse.</summary>
    public const double DegenerateHalfWidth = 1;

    /// <summary>The contours' levels as multiples of the level base L (regression.js RegressionContourLevels).</summary>
    public static IReadOnlyList<double> ContourLevels { get; } = [1.25, 1.5, 2, 3, 5, 9];

    // The hit order on a tie: the reverse of the paint order, then the map point.
    private static readonly Lab14DragTarget[] HitOrder =
        [Lab14DragTarget.Extra, Lab14DragTarget.LineRight, Lab14DragTarget.LineLeft, Lab14DragTarget.MapPoint];

    // q = -Phi^-1(0.001), the theory's quantile (ENG-52).
    private static readonly double Quantile = -Normal.InverseCdf(0.001);

    private const int GeometryHeaderLength = StageLayout.RegressionGeometryHeaderLength;
    private const int PointStride = StageLayout.RegressionPointStride;
    private const int MapCells = MapSize * MapSize;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private readonly double[] _map = new double[MapCells];
    private double[] _geometry = [];
    private double[] _points = [];
    private double[] _residuals = [];
    private Scalars _s;

    // The fit the map was filled for: refilled only when it changes (never on c0, c1).
    private MapKey _mapKey;
    private bool _mapFilled;
    private double _mapMin = double.NaN;
    private double _mapMax = double.NaN;

    private Lab14ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The number of points P: the prefix, 0 under NoData.</summary>
    public int PointCount => _s.PointCount;

    /// <summary>The run's number of points, n.</summary>
    public int SampleSize => _s.SampleSize;

    /// <summary>The progress shown, k.</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the values are taken at.</summary>
    public int Prefix => _s.Prefix;

    /// <summary>m, the fit's observation count: P plus the extra point when it is on; 0 under NoData.</summary>
    public int FitCount => _s.FitCount;

    /// <summary><c>true</c> when the values are taken at fewer points than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag of this model.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary><c>true</c> for the DEC-54 model: no points, map cells or residuals (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary><c>true</c> when the least-squares line is drawn: its intercept and slope defined (flag bit 1).</summary>
    public bool HasOlsLine => _s.HasOlsLine;

    /// <summary><c>true</c> when the extra point is on (flag bit 2).</summary>
    public bool HasExtra => _s.HasExtra;

    /// <summary><c>true</c> when the line without the extra point is drawn: the point on and both fits defined (flag bit 3, LAB14-4).</summary>
    public bool HasWithoutExtraLine => _s.HasWithoutExtraLine;

    /// <summary><c>true</c> when the trial line's errors are drawn as squares (flag bit 4).</summary>
    public bool ShowSquares => _s.ShowSquares;

    /// <summary><c>true</c> when the regression of x on y is drawn (flag bit 5).</summary>
    public bool ShowReverse => _s.ShowReverse;

    /// <summary><c>true</c> when the DEC-54 caption is drawn (flag bit 6).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary><c>true</c> when the noise grows with the distance of x from 0, h &gt; 0 (flag bit 7, LAB14-5); no canvas text.</summary>
    public bool IsHeteroskedastic => _s.IsHeteroskedastic;

    /// <summary><c>true</c> when the fit has fewer than 2 points (flag bit 8): the map and the residuals are empty.</summary>
    public bool MapNoData => _s.MapNoData;

    /// <summary><c>true</c> for a card preview: the scatter's points, the true and the least-squares line only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The held axes this model is drawn on.</summary>
    public Lab14Axes Axes => _s.Axes;

    /// <summary>The scatter's x minimum.</summary>
    public double XMin => _s.Axes.XMin;

    /// <summary>The scatter's x maximum.</summary>
    public double XMax => _s.Axes.XMax;

    /// <summary>The scatter's y minimum.</summary>
    public double YMin => _s.Axes.YMin;

    /// <summary>The scatter's y maximum.</summary>
    public double YMax => _s.Axes.YMax;

    /// <summary>The residual plot's y half-range.</summary>
    public double ResidualMax => _s.Axes.ResidualMax;

    /// <summary>The true intercept b0.</summary>
    public double TrueIntercept => _s.TrueIntercept;

    /// <summary>The true slope b1.</summary>
    public double TrueSlope => _s.TrueSlope;

    /// <summary>The least-squares intercept, the contours' centre; NaN when undefined.</summary>
    public double OlsIntercept => _s.OlsIntercept;

    /// <summary>The least-squares slope, the contours' centre; NaN when undefined.</summary>
    public double OlsSlope => _s.OlsSlope;

    /// <summary>The trial line's intercept c0.</summary>
    public double TrialIntercept => _s.TrialIntercept;

    /// <summary>The trial line's slope c1.</summary>
    public double TrialSlope => _s.TrialSlope;

    /// <summary>The intercept of the fit without the extra point; NaN when off or undefined.</summary>
    public double WithoutExtraIntercept => _s.WithoutExtraIntercept;

    /// <summary>The slope of the fit without the extra point; NaN when off or undefined.</summary>
    public double WithoutExtraSlope => _s.WithoutExtraSlope;

    /// <summary>The extra point's x, x_o (carried while off, as the parameters do).</summary>
    public double ExtraX => _s.ExtraX;

    /// <summary>The extra point's y, y_o.</summary>
    public double ExtraY => _s.ExtraY;

    /// <summary>The regression of x on y as a line in y-on-x form: its intercept; NaN when off or undefined.</summary>
    public double ReverseIntercept => _s.ReverseIntercept;

    /// <summary>The regression of x on y as a line in y-on-x form: its slope; NaN when off or undefined.</summary>
    public double ReverseSlope => _s.ReverseSlope;

    /// <summary>The SSE map's lowest cell; NaN without cells.</summary>
    public double MapSseMin => _s.MapSseMin;

    /// <summary>The SSE map's highest cell; NaN without cells.</summary>
    public double MapSseMax => _s.MapSseMax;

    /// <summary>The fit's mean of x; NaN with no point.</summary>
    public double XMean => _s.XMean;

    /// <summary>The fit's centred sum of squares of x; NaN under NoData.</summary>
    public double Sxx => _s.Sxx;

    /// <summary>
    /// The contours' level base L: the least-squares SSE when it is above 0, else the SSE one cell
    /// step from the centre, <c>min(m dc0^2, (Sxx + m XMean^2) dc1^2)</c> with <c>dc0 = 20 / G</c>
    /// and <c>dc1 = 10 / G</c>; NaN without contours (no least-squares line).
    /// </summary>
    public double LevelBase => _s.LevelBase;

    /// <summary>The scatter's points beyond the held axes.</summary>
    public int PointsOutside => _s.PointsOutside;

    /// <summary>
    /// The fit's SSE, the sum of the packed squared residuals while the least-squares line is
    /// defined; NaN otherwise. The module computes it from the residuals.
    /// </summary>
    public double FitSse
    {
        get
        {
            if (!HasOlsLine)
            {
                return double.NaN;
            }

            var sum = 0.0;
            var count = PointCount + (HasExtra ? 1 : 0);
            for (var t = 0; t < count; t++)
            {
                var e = _residuals[t];
                if (double.IsFinite(e))
                {
                    sum += e * e;
                }
            }

            return sum;
        }
    }

    /// <summary>
    /// The map's colour base: <c>max(Sse, 1e-12 m)</c> while the least-squares SSE is defined,
    /// else <c>max(MapSseMin, 1e-12 m)</c> (at Sxx = 0); NaN without cells. The cells are coloured
    /// <c>log10(1 + SSE / base)</c>, as the module does.
    /// </summary>
    public double ColourBase
    {
        get
        {
            if (NoData || MapNoData)
            {
                return double.NaN;
            }

            var floor = BaseFloor * Math.Max(1, FitCount);
            return Math.Max(HasOlsLine ? FitSse : MapSseMin, floor);
        }
    }

    /// <summary>The DEC-54 caption, or null.</summary>
    public string? Caption(LabText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return HasCaption ? text.AboveLevelCaption : null;
    }

    /// <summary>
    /// The scatter's caption row (DEC-54): "{c} of {P} points beyond the chart's edges" when c &gt; 0
    /// and the DEC-54 caption, joined with a middle dot; null for none or compact.
    /// </summary>
    public string? ScatterCaption(LabText text, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab14);
        if (IsCompact)
        {
            return null;
        }

        var outside = !NoData && PointsOutside > 0 ? lab14.ScatterOutside(PointsOutside, PointCount) : null;
        return (outside, Caption(text)) switch
        {
            (null, null) => null,
            ({ } a, null) => a,
            (null, { } b) => b,
            ({ } a, { } b) => a + Lab14Text.CaptionSeparator + b,
        };
    }

    /// <summary>
    /// The SSE map's caption: "Needs at least 2 points." under MapNoData, none under NoData, the
    /// contours' line with a least-squares line, else the no-spread caption (Sxx = 0).
    /// </summary>
    public string? MapCaption(Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return IsCompact ? null
            : MapNoData ? lab14.NeedsTwoPoints
            : NoData ? null
            : HasContours ? lab14.MapContours
            : lab14.MapNoSpread;
    }

    /// <summary>
    /// The residual plot's caption: "Needs at least 2 points." under MapNoData, "No spread in x."
    /// at Sxx = 0, else none.
    /// </summary>
    public string? ResidualsCaption(Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return IsCompact ? null
            : MapNoData ? lab14.NeedsTwoPoints
            : NoData || HasContours ? null
            : lab14.XNoSpread;
    }

    /// <summary><c>true</c> when the contours and the least-squares ring are drawn: the centre [6] is finite.</summary>
    public bool HasContours => !NoData && !MapNoData && double.IsFinite(OlsIntercept) && double.IsFinite(OlsSlope);

    /// <summary>
    /// The axes for <paramref name="parameters"/> (spec Q-066, *The scatter*; review round 1, R1-5):
    /// x over [-3.3, 3.3], or [-6.6, 6.6] with the extra point (DS-12), the design's half-width
    /// widened by <see cref="XPadShare"/> at each end, so a point at the design's edge never sits on
    /// the plot's; y the union of <see cref="Lab14Theory.YRange"/>, the true line at both x ends and,
    /// with the extra point, y_o - never the trial line (DEC-511) - plus <see cref="YPadShare"/> of
    /// its span at each end, rounded outward to the tick step as DEC-399; the residual plot's
    /// half-range <see cref="ResidualHeadroom"/> times the widest noise times q,
    /// <c>q s (1 + 3h)</c>, widened with the extra point to its distance from the true line,
    /// |y_o - b0 - b1 x_o|. A range that would collapse (no noise, no slope, no extra point) opens to
    /// +-<see cref="DegenerateHalfWidth"/>. From the model values only, never the progress (DS-19).
    /// </summary>
    public static Lab14Axes AxesFor(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab14Theory.For(parameters);
        var half = Math.Round((parameters.HasExtra ? ExtraXHalfWidth : XHalfWidth) * (1 + XPadShare), 6);
        var (yMin, yMax) = theory.YRange;
        var left = theory.LineAt(-half);
        var right = theory.LineAt(half);
        yMin = Math.Min(yMin, Math.Min(left, right));
        yMax = Math.Max(yMax, Math.Max(left, right));
        var residualMax = Quantile * parameters.Noise * (1 + (3 * parameters.Heteroskedasticity));
        if (parameters.HasExtra)
        {
            yMin = Math.Min(yMin, parameters.ExtraY);
            yMax = Math.Max(yMax, parameters.ExtraY);
            residualMax = Math.Max(residualMax, Math.Abs(parameters.ExtraY - theory.LineAt(parameters.ExtraX)));
        }

        if (!(yMax > yMin))
        {
            var middle = (yMin + yMax) / 2;
            (yMin, yMax) = (middle - DegenerateHalfWidth, middle + DegenerateHalfWidth);
        }

        (yMin, yMax) = PaddedY(yMin, yMax);
        return new Lab14Axes(-half, half, yMin, yMax, residualMax > 0 ? ResidualHeadroom * residualMax : DegenerateHalfWidth);
    }

    // The scatter's y content [lower, upper] plus YPadShare of its span at each end, each end rounded
    // outward to the step of the y ticks (YTicks' target) when the content still spans at least
    // FittedShare of the axis, else to a tenth of that step (DEC-399), rounded to that unit's
    // decimals as ChartTicks rounds a tick.
    private static (double Min, double Max) PaddedY(double lower, double upper)
    {
        var pad = YPadShare * (upper - lower);
        var (min, max) = (lower - pad, upper + pad);
        var step = ChartTicks.NiceStepFor(min, max, YTickTarget);
        if (!double.IsFinite(step))
        {
            return (min, max);
        }

        var (roundMin, roundMax) = (RoundOutward(min, step, up: false), RoundOutward(max, step, up: true));
        if (upper - lower >= FittedShare * (roundMax - roundMin))
        {
            return (roundMin, roundMax);
        }

        return (RoundOutward(min, step / 10, up: false), RoundOutward(max, step / 10, up: true));
    }

    // value rounded to a multiple of unit away from the content - up for a top, down for a bottom -
    // never inward.
    private static double RoundOutward(double value, double unit, bool up)
    {
        const double Tolerance = 1e-9;
        var decimals = Math.Clamp((int)-Math.Floor(Math.Log10(unit) + Tolerance), 0, 15);
        var rounded = up
            ? Math.Round(Math.Ceiling((value / unit) - Tolerance) * unit, decimals)
            : Math.Round(Math.Floor((value / unit) + Tolerance) * unit, decimals);
        rounded = rounded == 0 ? 0 : rounded;
        return up ? Math.Max(rounded, value) : Math.Min(rounded, value);
    }

    /// <summary>
    /// The trial line through its two handles (spec Q-066, *Two-value drag*): the handles sit at
    /// x = -2 and 2, so <c>c1 = (yR - yL) / 4</c> and <c>c0 = (yL + yR) / 2</c>.
    /// </summary>
    public static (double Intercept, double Slope) LineThroughHandles(double leftY, double rightY) =>
        ((leftY + rightY) / 2, (rightY - leftY) / (RightHandleX - LeftHandleX));

    /// <summary>
    /// The drag target under (<paramref name="x"/>, <paramref name="y"/>), as the module's
    /// <c>hit</c> (spec Q-066, the <c>drag</c> hook): among <paramref name="centres"/> (in px), the
    /// one whose <see cref="HandleTargetPx"/> square target holds the point and whose centre is
    /// nearest, ties going to Extra, then LineRight, then LineLeft, then MapPoint; the extra point
    /// only when <paramref name="extraOn"/>. Null off every target.
    /// </summary>
    public static Lab14DragTarget? Hit(IReadOnlyList<Lab14Handle> centres, double x, double y, bool extraOn)
    {
        ArgumentNullException.ThrowIfNull(centres);
        const double Half = HandleTargetPx / 2;
        Lab14DragTarget? best = null;
        var bestDistance = double.PositiveInfinity;
        foreach (var target in HitOrder)
        {
            if (target == Lab14DragTarget.Extra && !extraOn)
            {
                continue;
            }

            foreach (var centre in centres)
            {
                if (centre.Target != target)
                {
                    continue;
                }

                var dx = x - centre.X;
                var dy = y - centre.Y;
                if (Math.Abs(dx) > Half || Math.Abs(dy) > Half)
                {
                    break;
                }

                var distance = Math.Sqrt((dx * dx) + (dy * dy));
                if (distance < bestDistance)
                {
                    best = target;
                    bestDistance = distance;
                }

                break;
            }
        }

        return best;
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the points from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab14ChartModel From(
        Lab14Snapshot snapshot,
        Lab14Parameters parameters,
        ILab14Computation computation,
        Lab14Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab14ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set: the axes, the true line, the trial line with its handles and the extra point;
    /// no points, least-squares marks, map cells or residuals, and the caption when
    /// <paramref name="caption"/> (the prerender keeps it; the live stage passes false).
    /// </summary>
    public static Lab14ChartModel NotComputed(
        Lab14Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab14Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Points);
        var model = new Lab14ChartModel(reusable: false);
        model.Write(snapshot: null, Lab14Theory.For(parameters), parameters, computation: null, progress, progress,
            axes ?? AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab14ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// drag), reading the first <c>Prefix</c> points from <paramref name="computation"/> into its
    /// reused buffer and refilling the SSE map only when the fit changed. Call it only in a frame
    /// that takes the shown result, while the run is at those inputs. Returns this model.
    /// </summary>
    public Lab14ChartModel Update(
        Lab14Snapshot snapshot,
        Lab14Parameters parameters,
        ILab14Computation computation,
        Lab14Axes axes,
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
    public Lab14ChartModel Copy()
    {
        var copy = new Lab14ChartModel(reusable: false) { _s = _s };
        copy._points = _points.AsSpan(0, PointStride * PointCount).ToArray();
        copy._residuals = _residuals.AsSpan(0, PointCount + 1).ToArray();
        _map.CopyTo(copy._map, 0);
        return copy;
    }

    /// <summary>Point <paramref name="t"/>'s x.</summary>
    public double PointX(int t)
    {
        CheckIndex(t, PointCount);
        return _points[PointStride * t];
    }

    /// <summary>Point <paramref name="t"/>'s y.</summary>
    public double PointY(int t)
    {
        CheckIndex(t, PointCount);
        return _points[(PointStride * t) + 1];
    }

    /// <summary><c>true</c> when point <paramref name="t"/> lies within the held scatter axes, so it is drawn.</summary>
    public bool IsPointInside(int t) => Within(PointX(t), XMin, XMax) && Within(PointY(t), YMin, YMax);

    /// <summary>
    /// The least-squares residual of point <paramref name="t"/> (0..P-1), or of the extra point at
    /// <c>t = P</c>; NaN when undefined (no line, MapNoData, or the extra point off).
    /// </summary>
    public double Residual(int t)
    {
        CheckIndex(t, PointCount + 1);
        return _residuals[t];
    }

    /// <summary>The SSE at map cell (<paramref name="i"/>, <paramref name="j"/>) - c0 column i, c1 row j - NaN without cells.</summary>
    public double MapCell(int i, int j)
    {
        CheckIndex(i, MapSize);
        CheckIndex(j, MapSize);
        return _map[(j * MapSize) + i];
    }

    /// <summary>The c0 of map column <paramref name="i"/>'s centre, <c>-10 + 20 (i + 0.5) / G</c>.</summary>
    public static double MapC0(int i) => MapC0Min + ((MapC0Max - MapC0Min) * (i + 0.5) / MapSize);

    /// <summary>The c1 of map row <paramref name="j"/>'s centre, <c>-5 + 10 (j + 0.5) / G</c>.</summary>
    public static double MapC1(int j) => MapC1Min + ((MapC1Max - MapC1Min) * (j + 0.5) / MapSize);

    /// <summary>
    /// The heat stop of map cell (<paramref name="i"/>, <paramref name="j"/>), 0..8, by
    /// <c>log10(1 + SSE / ColourBase)</c> over the lowest and the highest cell, as the module
    /// colours it; -1 for a cell that is not drawn.
    /// </summary>
    public int MapHeatStop(int i, int j)
    {
        var sse = MapCell(i, j);
        var colourBase = ColourBase;
        if (!double.IsFinite(sse) || !(colourBase > 0))
        {
            return -1;
        }

        var min = Math.Log10(1 + (MapSseMin / colourBase));
        var max = Math.Log10(1 + (MapSseMax / colourBase));
        return max > min ? Lab11ChartModel.HeatStop(Math.Log10(1 + (sse / colourBase)), min, max) : 0;
    }

    /// <summary>The trial line at <paramref name="x"/>, <c>c0 + c1 x</c>.</summary>
    public double TrialLineAt(double x) => TrialIntercept + (TrialSlope * x);

    /// <summary>
    /// The trial handle <paramref name="target"/> (LineLeft or LineRight) in data units: at x = -2
    /// or 2 and the trial line's y there, pinned to the nearest edge of the held y axis when it lies
    /// beyond it, with its <see cref="Lab14Handle.Side"/> (DEC-511).
    /// </summary>
    public Lab14Handle TrialHandle(Lab14DragTarget target)
    {
        if (target is not (Lab14DragTarget.LineLeft or Lab14DragTarget.LineRight))
        {
            throw new ArgumentOutOfRangeException(nameof(target), target, "Only a trial line handle.");
        }

        var x = target == Lab14DragTarget.LineLeft ? LeftHandleX : RightHandleX;
        var y = TrialLineAt(x);
        var side = y > YMax ? 1 : y < YMin ? -1 : 0;
        return new Lab14Handle(target, x, Math.Clamp(y, YMin, YMax), side);
    }

    /// <summary>The extra point in data units, clamped to the held axes as the module draws it; null when off.</summary>
    public Lab14Handle? ExtraHandle =>
        HasExtra
            ? new Lab14Handle(Lab14DragTarget.Extra, Math.Clamp(ExtraX, XMin, XMax), Math.Clamp(ExtraY, YMin, YMax), 0)
            : null;

    /// <summary>The trial point on the SSE map, (c0, c1); never pinned, the sliders keep it inside.</summary>
    public Lab14Handle MapHandle => new(Lab14DragTarget.MapPoint, TrialIntercept, TrialSlope, 0);

    /// <summary>
    /// The least-squares ring on the SSE map, clamped per axis to the map with the side of each
    /// clamp; null without contours.
    /// </summary>
    public Lab14MapRing? OlsRing
    {
        get
        {
            if (!HasContours)
            {
                return null;
            }

            static int SideOf(double v, double min, double max) => v < min ? -1 : v > max ? 1 : 0;
            return new Lab14MapRing(
                Math.Clamp(OlsIntercept, MapC0Min, MapC0Max),
                Math.Clamp(OlsSlope, MapC1Min, MapC1Max),
                SideOf(OlsIntercept, MapC0Min, MapC0Max),
                SideOf(OlsSlope, MapC1Min, MapC1Max));
        }
    }

    /// <summary>The scatter's viewBox x of <paramref name="x"/>.</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The scatter's viewBox y of <paramref name="y"/>.</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The SSE map's viewBox x of <paramref name="c0"/>.</summary>
    public static double MapViewX(double c0) => (c0 - MapC0Min) / (MapC0Max - MapC0Min) * ViewBoxWidth;

    /// <summary>The SSE map's viewBox y of <paramref name="c1"/>.</summary>
    public static double MapViewY(double c1) => SmallPlotViewBoxHeight - ((c1 - MapC1Min) / (MapC1Max - MapC1Min) * SmallPlotViewBoxHeight);

    /// <summary>The residual plot's viewBox y of the residual <paramref name="e"/>.</summary>
    public double ResidualViewY(double e) => SmallPlotViewBoxHeight - ((e + ResidualMax) / (2 * ResidualMax) * SmallPlotViewBoxHeight);

    /// <summary>The scatter's (and the residual plot's) x ticks: about 8 round values.</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8);

    /// <summary>The scatter's y ticks (about 5).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: YTickTarget);

    /// <summary>The scatter's x label ticks: <see cref="XTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>The scatter's y label ticks: <see cref="YTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>The SSE map's c0 ticks (about 5).</summary>
    public static IReadOnlyList<double> MapXTicks() => ChartTicks.For(MapC0Min, MapC0Max, target: 5);

    /// <summary>The SSE map's c1 ticks (about 5).</summary>
    public static IReadOnlyList<double> MapYTicks() => ChartTicks.For(MapC1Min, MapC1Max, target: 5);

    /// <summary>The residual plot's y ticks (about 5).</summary>
    public IReadOnlyList<double> ResidualYTicks() => ChartTicks.For(-ResidualMax, ResidualMax, target: 5);

    /// <summary>The residual plot's y label ticks: <see cref="ResidualYTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> ResidualYLabelTicks() => ChartTicks.WithEnds(ResidualYTicks(), -ResidualMax, ResidualMax);

    /// <summary>
    /// The model packed per layout v16's regression kind into this model's own pack buffers, reused
    /// by every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the
    /// next <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing once sized. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var p = PointCount;
        var pointsOffset = GeometryHeaderLength;
        var mapOffset = pointsOffset + (PointStride * p);
        var residualsOffset = mapOffset + MapCells;
        var length = residualsOffset + p + 1;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindRegression;
        layout[StageLayout.RegressionPointCountIndex] = p;
        layout[StageLayout.RegressionSampleSizeIndex] = SampleSize;
        layout[StageLayout.RegressionPointsOutsideIndex] = PointsOutside;
        layout[StageLayout.RegressionFlagsIndex] = Flags;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.RegressionPointsOffsetIndex] = pointsOffset;
        layout[StageLayout.RegressionMapOffsetIndex] = mapOffset;
        layout[StageLayout.RegressionFitCountIndex] = FitCount;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.RegressionSmallPlotHeightIndex] = IsCompact ? 0 : SmallPlotViewBoxHeight;
        layout[StageLayout.RegressionResidualsOffsetIndex] = residualsOffset;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.RegressionXMinIndex] = XMin;
        geometry[StageLayout.RegressionXMaxIndex] = XMax;
        geometry[StageLayout.RegressionYMinIndex] = YMin;
        geometry[StageLayout.RegressionYMaxIndex] = YMax;
        geometry[StageLayout.RegressionTrueInterceptIndex] = TrueIntercept;
        geometry[StageLayout.RegressionTrueSlopeIndex] = TrueSlope;
        geometry[StageLayout.RegressionOlsInterceptIndex] = OlsIntercept;
        geometry[StageLayout.RegressionOlsSlopeIndex] = OlsSlope;
        geometry[StageLayout.RegressionTrialInterceptIndex] = TrialIntercept;
        geometry[StageLayout.RegressionTrialSlopeIndex] = TrialSlope;
        geometry[StageLayout.RegressionWithoutExtraInterceptIndex] = WithoutExtraIntercept;
        geometry[StageLayout.RegressionWithoutExtraSlopeIndex] = WithoutExtraSlope;
        geometry[StageLayout.RegressionExtraXIndex] = ExtraX;
        geometry[StageLayout.RegressionExtraYIndex] = ExtraY;
        geometry[StageLayout.RegressionReverseInterceptIndex] = ReverseIntercept;
        geometry[StageLayout.RegressionReverseSlopeIndex] = ReverseSlope;
        geometry[StageLayout.RegressionResidualMaxIndex] = ResidualMax;
        geometry[StageLayout.RegressionMapSseMinIndex] = MapSseMin;
        geometry[StageLayout.RegressionMapSseMaxIndex] = MapSseMax;
        geometry[StageLayout.RegressionXMeanIndex] = XMean;
        geometry[StageLayout.RegressionSxxIndex] = Sxx;
        geometry[StageLayout.RegressionLevelBaseIndex] = LevelBase;
        _points.AsSpan(0, PointStride * p).CopyTo(geometry.AsSpan(pointsOffset));
        _map.CopyTo(geometry.AsSpan(mapOffset));
        _residuals.AsSpan(0, p + 1).CopyTo(geometry.AsSpan(residualsOffset));
        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v16's regression kind; anything else throws.</summary>
    public static Lab14ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.RegressionFlagNoData | StageLayout.RegressionFlagOlsLine | StageLayout.RegressionFlagExtra
            | StageLayout.RegressionFlagWithoutExtraLine | StageLayout.RegressionFlagSquares | StageLayout.RegressionFlagReverse
            | StageLayout.RegressionFlagHasCaption | StageLayout.RegressionFlagHeteroskedastic | StageLayout.RegressionFlagMapNoData;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindRegression
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.RegressionSampleSizeIndex] is < 1 or > MaxPoints
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.RegressionSampleSizeIndex]
            || layout[StageLayout.RegressionPointCountIndex] is < 0 or > MaxPoints
            || layout[StageLayout.RegressionPointsOutsideIndex] < 0
            || layout[StageLayout.RegressionPointsOutsideIndex] > layout[StageLayout.RegressionPointCountIndex]
            || layout[StageLayout.RegressionFitCountIndex] < 0
            || layout[StageLayout.RegressionFitCountIndex] > layout[StageLayout.RegressionPointCountIndex] + 1
            || layout[StageLayout.RegressionSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.RegressionFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var p = layout[StageLayout.RegressionPointCountIndex];
        var flags = layout[StageLayout.RegressionFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var noData = (flags & StageLayout.RegressionFlagNoData) != 0;
        var pointsOffset = layout[StageLayout.RegressionPointsOffsetIndex];
        var mapOffset = layout[StageLayout.RegressionMapOffsetIndex];
        var residualsOffset = layout[StageLayout.RegressionResidualsOffsetIndex];
        const int NoDataExcludes = StageLayout.RegressionFlagOlsLine | StageLayout.RegressionFlagWithoutExtraLine
            | StageLayout.RegressionFlagMapNoData;
        if (pointsOffset != GeometryHeaderLength
            || mapOffset != pointsOffset + (PointStride * p)
            || residualsOffset != mapOffset + MapCells
            || geometry.Length != residualsOffset + p + 1
            || p != (noData ? 0 : prefix)
            || (noData && (layout[StageLayout.RegressionPointsOutsideIndex] != 0
                || layout[StageLayout.RegressionFitCountIndex] != 0 || (flags & NoDataExcludes) != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab14ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                PointCount = p,
                SampleSize = layout[StageLayout.RegressionSampleSizeIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                FitCount = layout[StageLayout.RegressionFitCountIndex],
                NoData = noData,
                HasOlsLine = (flags & StageLayout.RegressionFlagOlsLine) != 0,
                HasExtra = (flags & StageLayout.RegressionFlagExtra) != 0,
                HasWithoutExtraLine = (flags & StageLayout.RegressionFlagWithoutExtraLine) != 0,
                ShowSquares = (flags & StageLayout.RegressionFlagSquares) != 0,
                ShowReverse = (flags & StageLayout.RegressionFlagReverse) != 0,
                HasCaption = (flags & StageLayout.RegressionFlagHasCaption) != 0,
                IsHeteroskedastic = (flags & StageLayout.RegressionFlagHeteroskedastic) != 0,
                MapNoData = (flags & StageLayout.RegressionFlagMapNoData) != 0,
                IsCompact = layout[StageLayout.RegressionSmallPlotHeightIndex] == 0,
                PointsOutside = layout[StageLayout.RegressionPointsOutsideIndex],
                Axes = new Lab14Axes(
                    geometry[StageLayout.RegressionXMinIndex],
                    geometry[StageLayout.RegressionXMaxIndex],
                    geometry[StageLayout.RegressionYMinIndex],
                    geometry[StageLayout.RegressionYMaxIndex],
                    geometry[StageLayout.RegressionResidualMaxIndex]),
                TrueIntercept = geometry[StageLayout.RegressionTrueInterceptIndex],
                TrueSlope = geometry[StageLayout.RegressionTrueSlopeIndex],
                OlsIntercept = geometry[StageLayout.RegressionOlsInterceptIndex],
                OlsSlope = geometry[StageLayout.RegressionOlsSlopeIndex],
                TrialIntercept = geometry[StageLayout.RegressionTrialInterceptIndex],
                TrialSlope = geometry[StageLayout.RegressionTrialSlopeIndex],
                WithoutExtraIntercept = geometry[StageLayout.RegressionWithoutExtraInterceptIndex],
                WithoutExtraSlope = geometry[StageLayout.RegressionWithoutExtraSlopeIndex],
                ExtraX = geometry[StageLayout.RegressionExtraXIndex],
                ExtraY = geometry[StageLayout.RegressionExtraYIndex],
                ReverseIntercept = geometry[StageLayout.RegressionReverseInterceptIndex],
                ReverseSlope = geometry[StageLayout.RegressionReverseSlopeIndex],
                MapSseMin = geometry[StageLayout.RegressionMapSseMinIndex],
                MapSseMax = geometry[StageLayout.RegressionMapSseMaxIndex],
                XMean = geometry[StageLayout.RegressionXMeanIndex],
                Sxx = geometry[StageLayout.RegressionSxxIndex],
                LevelBase = geometry[StageLayout.RegressionLevelBaseIndex],
            },
        };

        model._points = geometry.Slice(pointsOffset, PointStride * p).ToArray();
        geometry.Slice(mapOffset, MapCells).CopyTo(model._map);
        model._residuals = geometry.Slice(residualsOffset, p + 1).ToArray();
        return model;
    }

    // Layout [5]: bits 0-8 (StageLayout.RegressionFlag*).
    private int Flags =>
        (NoData ? StageLayout.RegressionFlagNoData : 0)
        | (HasOlsLine ? StageLayout.RegressionFlagOlsLine : 0)
        | (HasExtra ? StageLayout.RegressionFlagExtra : 0)
        | (HasWithoutExtraLine ? StageLayout.RegressionFlagWithoutExtraLine : 0)
        | (ShowSquares ? StageLayout.RegressionFlagSquares : 0)
        | (ShowReverse ? StageLayout.RegressionFlagReverse : 0)
        | (HasCaption ? StageLayout.RegressionFlagHasCaption : 0)
        | (IsHeteroskedastic ? StageLayout.RegressionFlagHeteroskedastic : 0)
        | (MapNoData ? StageLayout.RegressionFlagMapNoData : 0);

    // Writes the charts into this model's buffers: snapshot the fit (null: the DEC-54 model,
    // NoData), computation the points, theory and parameters the header, the trial line and the
    // extra point, axes the held ranges.
    private void Write(
        Lab14Snapshot? snapshot,
        Lab14Theory theory,
        Lab14Parameters parameters,
        ILab14Computation? computation,
        int progress,
        int prefix,
        Lab14Axes axes,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.XMin) || !double.IsFinite(axes.XMax) || !(axes.XMax > axes.XMin)
            || !double.IsFinite(axes.YMin) || !double.IsFinite(axes.YMax) || !(axes.YMax > axes.YMin)
            || !double.IsFinite(axes.ResidualMax) || !(axes.ResidualMax > 0))
        {
            throw new ArgumentException("The axes must be finite with each maximum above its minimum.", nameof(axes));
        }

        var noData = snapshot is null;
        var fit = snapshot?.Fit;
        var m = fit?.Count ?? 0;
        var ols = fit is not null && fit.Intercept.IsDefined && fit.Slope.IsDefined;
        var without = snapshot?.FitWithoutExtra;
        var withoutDefined = parameters.HasExtra && ols && without is not null
            && without.Intercept.IsDefined && without.Slope.IsDefined;
        var reverse = parameters.ShowReverse && fit is not null && fit.ReverseSlope.IsDefined && fit.ReverseSlope.Value != 0
            && fit.XMean.IsDefined && fit.YMean.IsDefined;
        var xMean = fit is not null && fit.XMean.IsDefined ? fit.XMean.Value : double.NaN;
        var sxx = fit?.Sxx ?? double.NaN;

        _s = new Scalars
        {
            PointCount = noData ? 0 : prefix,
            SampleSize = parameters.Points,
            Progress = progress,
            Prefix = prefix,
            FitCount = m,
            NoData = noData,
            HasOlsLine = ols,
            HasExtra = parameters.HasExtra,
            HasWithoutExtraLine = withoutDefined,
            ShowSquares = parameters.ShowSquares,
            ShowReverse = parameters.ShowReverse,
            HasCaption = caption,
            IsHeteroskedastic = parameters.Heteroskedasticity > 0,
            MapNoData = !noData && m < 2,
            IsCompact = compact,
            Axes = axes,
            TrueIntercept = theory.Intercept,
            TrueSlope = theory.Slope,
            OlsIntercept = ols ? fit!.Intercept.Value : double.NaN,
            OlsSlope = ols ? fit!.Slope.Value : double.NaN,
            TrialIntercept = parameters.TrialIntercept,
            TrialSlope = parameters.TrialSlope,
            WithoutExtraIntercept = withoutDefined ? without!.Intercept.Value : double.NaN,
            WithoutExtraSlope = withoutDefined ? without!.Slope.Value : double.NaN,
            ExtraX = parameters.ExtraX,
            ExtraY = parameters.ExtraY,
            ReverseIntercept = reverse ? fit!.YMean.Value - (fit.XMean.Value / fit.ReverseSlope.Value) : double.NaN,
            ReverseSlope = reverse ? 1 / fit!.ReverseSlope.Value : double.NaN,
            XMean = xMean,
            Sxx = sxx,
            LevelBase = ols ? LevelBaseOf(fit!.Sse.Value, m, sxx, xMean) : double.NaN,
        };

        WritePoints(computation);
        WriteMap(_s.MapNoData || noData ? null : fit);
        _s.MapSseMin = _mapMin;
        _s.MapSseMax = _mapMax;
        WriteResiduals(parameters);
    }

    // L: the least-squares SSE when above 0, else the SSE one cell step from the centre.
    private static double LevelBaseOf(double sse, int m, double sxx, double xMean)
    {
        if (sse > 0)
        {
            return sse;
        }

        const double StepC0 = (MapC0Max - MapC0Min) / MapSize;
        const double StepC1 = (MapC1Max - MapC1Min) / MapSize;
        return Math.Min(m * StepC0 * StepC0, (sxx + (m * xMean * xMean)) * StepC1 * StepC1);
    }

    // The first P points (x_t, y_t) and the count beyond the held axes.
    private void WritePoints(ILab14Computation? computation)
    {
        var p = _s.PointCount;
        if (p > MaxPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(computation), p, $"At most {MaxPoints} points are drawn.");
        }

        var need = PointStride * p;
        if (_points.Length < need)
        {
            _points = new double[Math.Min(Math.Max(need, _points.Length * 2), PointStride * MaxPoints)];
        }

        var outside = 0;
        for (var t = 0; t < p; t++)
        {
            var x = computation!.X(t);
            var y = computation.Y(t);
            _points[PointStride * t] = x;
            _points[(PointStride * t) + 1] = y;
            if (!(Within(x, _s.Axes.XMin, _s.Axes.XMax) && Within(y, _s.Axes.YMin, _s.Axes.YMax)))
            {
                outside++;
            }
        }

        _s.PointsOutside = outside;
    }

    // The G x G cells, Fit.SseAt at each centre, slope-major, and their lowest and highest; NaN
    // without a fit of at least 2 points. Refilled only when the fit changed.
    private void WriteMap(Lab14Fit? fit)
    {
        var key = fit is null
            ? MapKey.Empty
            : new MapKey(fit.Count, fit.XMean.Value, fit.YMean.Value, fit.Sxx,
                fit.Slope.IsDefined ? fit.Slope.Value : double.NaN, fit.SseAt(0, 0));
        if (_mapFilled && key == _mapKey)
        {
            return;
        }

        _mapKey = key;
        _mapFilled = true;
        if (fit is null)
        {
            Array.Fill(_map, double.NaN);
            _mapMin = _mapMax = double.NaN;
            return;
        }

        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        for (var j = 0; j < MapSize; j++)
        {
            var c1 = MapC1(j);
            for (var i = 0; i < MapSize; i++)
            {
                var sse = fit.SseAt(MapC0(i), c1);
                _map[(j * MapSize) + i] = sse;
                min = Math.Min(min, sse);
                max = Math.Max(max, sse);
            }
        }

        _mapMin = min;
        _mapMax = max;
    }

    // The P points' least-squares residuals and the extra point's at P; NaN when undefined.
    private void WriteResiduals(Lab14Parameters parameters)
    {
        var p = _s.PointCount;
        if (_residuals.Length < p + 1)
        {
            _residuals = new double[Math.Min(Math.Max(p + 1, _residuals.Length * 2), MaxPoints + 1)];
        }

        var defined = _s.HasOlsLine && !_s.MapNoData;
        var b0 = _s.OlsIntercept;
        var b1 = _s.OlsSlope;
        for (var t = 0; t < p; t++)
        {
            _residuals[t] = defined ? _points[(PointStride * t) + 1] - (b0 + (b1 * _points[PointStride * t])) : double.NaN;
        }

        _residuals[p] = defined && parameters.HasExtra ? parameters.ExtraY - (b0 + (b1 * parameters.ExtraX)) : double.NaN;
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

    // What the map depends on: the fit's count, means, Sxx, slope and one SSE, which with them
    // fix its SSE everywhere (Lab14Fit.SseAt). NaN equals NaN here (record struct equality).
    private readonly record struct MapKey(int Count, double XMean, double YMean, double Sxx, double Slope, double SseAtOrigin)
    {
        public static MapKey Empty { get; } = new(-1, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public int PointCount;
        public int SampleSize;
        public int Progress;
        public int Prefix;
        public int FitCount;
        public bool NoData;
        public bool HasOlsLine;
        public bool HasExtra;
        public bool HasWithoutExtraLine;
        public bool ShowSquares;
        public bool ShowReverse;
        public bool HasCaption;
        public bool IsHeteroskedastic;
        public bool MapNoData;
        public bool IsCompact;
        public int PointsOutside;
        public Lab14Axes Axes;
        public double TrueIntercept;
        public double TrueSlope;
        public double OlsIntercept;
        public double OlsSlope;
        public double TrialIntercept;
        public double TrialSlope;
        public double WithoutExtraIntercept;
        public double WithoutExtraSlope;
        public double ExtraX;
        public double ExtraY;
        public double ReverseIntercept;
        public double ReverseSlope;
        public double MapSseMin;
        public double MapSseMax;
        public double XMean;
        public double Sxx;
        public double LevelBase;
    }
}
