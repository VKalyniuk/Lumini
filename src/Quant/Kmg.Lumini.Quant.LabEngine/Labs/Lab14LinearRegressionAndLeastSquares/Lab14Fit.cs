namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The least-squares line through LAB14's shown points (spec Q-065 Domain items 6, 7 and 9): the
/// means, the slope and intercept with their standard errors, 95 % intervals and the test of the
/// slope, the residual standard error and sum of squares, R^2, the correlation and the reverse
/// regression of x on y. Built from the shown sample's moments, so it is O(1) apart from one
/// <see cref="StudentT.Cdf"/> and one <see cref="StudentT.InverseCdf"/> call. Immutable and owned by
/// the caller.
/// </summary>
public sealed class Lab14Fit
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NeedsThree = Estimate.Undefined(new NeedsAtLeastObservations(3));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    // The moments SseAt reads: the means, Syy and, with Sxx > 0, the fit's slope and SSE.
    private readonly double _xMean;
    private readonly double _yMean;
    private readonly double _syy;
    private readonly double _slope;
    private readonly double _sse;

    // The fit over count points with the means, the centred sums Sxx, Sxy, Syy and, when Sxx > 0,
    // the SSE (item 4 or 5; ignored otherwise). A sample of at most one point has no spread.
    private Lab14Fit(int count, double xMean, double yMean, double sxx, double sxy, double syy, double sse)
    {
        Count = count;
        if (count <= 1)
        {
            sxx = 0;
            sxy = 0;
            syy = 0;
        }

        _xMean = xMean;
        _yMean = yMean;
        _syy = syy;
        Sxx = sxx;

        // Item 9, in its order of precedence: m = 0, m < 2, m <= 2, Sxx = 0, Syy = 0, SE = 0.
        XMean = count == 0 ? NeedsOne : Estimate.Of(xMean);
        YMean = count == 0 ? NeedsOne : Estimate.Of(yMean);

        if (count < 2)
        {
            Intercept = Slope = NeedsTwo;
            InterceptStandardError = SlopeStandardError = NeedsTwo;
            InterceptLower = InterceptUpper = SlopeLower = SlopeUpper = NeedsTwo;
            SlopeT = SlopePValue = NeedsTwo;
            ResidualStandardError = Sse = RSquared = Correlation = ReverseSlope = SlopeProduct = NeedsTwo;
            return;
        }

        var belowThree = count <= 2;
        var standard = belowThree ? NeedsThree : NoSpread;
        if (sxx == 0)
        {
            Intercept = Slope = Sse = NoSpread;
            InterceptStandardError = SlopeStandardError = standard;
            InterceptLower = InterceptUpper = SlopeLower = SlopeUpper = standard;
            SlopeT = SlopePValue = ResidualStandardError = standard;
            RSquared = Correlation = ReverseSlope = SlopeProduct = NoSpread;
            return;
        }

        // Two points fit a line exactly.
        if (belowThree)
        {
            sse = 0;
        }

        _sse = sse;
        _slope = sxy / sxx;
        var intercept = yMean - _slope * xMean;
        Slope = Estimate.Of(_slope);
        Intercept = Estimate.Of(intercept);
        Sse = Estimate.Of(sse);

        if (belowThree)
        {
            InterceptStandardError = SlopeStandardError = NeedsThree;
            InterceptLower = InterceptUpper = SlopeLower = SlopeUpper = NeedsThree;
            SlopeT = SlopePValue = ResidualStandardError = NeedsThree;
        }
        else
        {
            var df = count - 2;
            var residual = Math.Sqrt(sse / df);
            var slopeSe = residual / Math.Sqrt(sxx);
            var interceptSe = residual * Math.Sqrt(1.0 / count + xMean * xMean / sxx);
            var q = StudentT.InverseCdf((1 + Lab14.ConfidenceLevel) / 2, df);
            ResidualStandardError = Estimate.Of(residual);
            SlopeStandardError = Estimate.Of(slopeSe);
            InterceptStandardError = Estimate.Of(interceptSe);
            SlopeLower = Estimate.Of(_slope - q * slopeSe);
            SlopeUpper = Estimate.Of(_slope + q * slopeSe);
            InterceptLower = Estimate.Of(intercept - q * interceptSe);
            InterceptUpper = Estimate.Of(intercept + q * interceptSe);
            if (slopeSe == 0)
            {
                SlopeT = SlopePValue = NoSpread;
            }
            else
            {
                // The small side computed directly: no 1 - Cdf cancellation.
                var t = _slope / slopeSe;
                var p = 2 * StudentT.Cdf(-Math.Abs(t), df);
                SlopeT = Estimate.Of(t);
                SlopePValue = Estimate.Of(p);
                SlopeSignificant = p < Lab14.SignificanceLevel;
            }
        }

        if (syy == 0)
        {
            RSquared = Correlation = ReverseSlope = SlopeProduct = NoSpread;
        }
        else
        {
            var reverse = sxy / syy;
            RSquared = Estimate.Of(1 - sse / syy);

            // A product of roots: Sxx Syy can underflow. Rounding can put r and r^2 a
            // hair outside their bounds (at m = 2 they come out +-1.0000000000000002), so
            // both are clamped, as Lab13Run's r is.
            Correlation = Estimate.Of(Math.Clamp(sxy / (Math.Sqrt(sxx) * Math.Sqrt(syy)), -1, 1));
            ReverseSlope = Estimate.Of(reverse);
            SlopeProduct = Estimate.Of(Math.Clamp(_slope * reverse, 0, 1));
        }
    }

    /// <summary>The number of shown points, m: the drawn prefix plus the extra point when it is on.</summary>
    public int Count { get; }

    /// <summary>The shown points' centred sum of squares of x; 0 at <c>Count &lt;= 1</c>.</summary>
    public double Sxx { get; }

    /// <summary>The mean of x; undefined, needing 1 point, at <c>m = 0</c>.</summary>
    public Estimate XMean { get; }

    /// <summary>The mean of y; undefined, needing 1 point, at <c>m = 0</c>.</summary>
    public Estimate YMean { get; }

    /// <summary>
    /// The least-squares intercept <c>YMean - Slope XMean</c>; undefined, needing 2 points, below
    /// <c>m = 2</c>, and with <see cref="LabEngine.NoSpread"/> when every x is equal.
    /// </summary>
    public Estimate Intercept { get; }

    /// <summary>The least-squares slope <c>Sxy / Sxx</c>, undefined as <see cref="Intercept"/> is.</summary>
    public Estimate Slope { get; }

    /// <summary>
    /// The standard error of <see cref="Intercept"/>, <c>s_e sqrt(1/m + XMean^2 / Sxx)</c>;
    /// undefined, needing 3 points, at <c>m &lt;= 2</c>.
    /// </summary>
    public Estimate InterceptStandardError { get; }

    /// <summary>The standard error of <see cref="Slope"/>, <c>s_e / sqrt(Sxx)</c>; undefined as <see cref="InterceptStandardError"/> is.</summary>
    public Estimate SlopeStandardError { get; }

    /// <summary>The lower end of the 95 % interval for the intercept, <c>Intercept - q SE</c>, q Student t with <c>m - 2</c> degrees of freedom.</summary>
    public Estimate InterceptLower { get; }

    /// <summary>The upper end of the 95 % interval for the intercept, <c>Intercept + q SE</c>.</summary>
    public Estimate InterceptUpper { get; }

    /// <summary>The lower end of the 95 % interval for the slope, <c>Slope - q SE</c>.</summary>
    public Estimate SlopeLower { get; }

    /// <summary>The upper end of the 95 % interval for the slope, <c>Slope + q SE</c>.</summary>
    public Estimate SlopeUpper { get; }

    /// <summary>
    /// The t statistic <c>Slope / SlopeStandardError</c>; undefined with
    /// <see cref="LabEngine.NoSpread"/> when the standard error is 0.
    /// </summary>
    public Estimate SlopeT { get; }

    /// <summary>The two-sided p-value of <see cref="SlopeT"/>, Student t with <c>m - 2</c> degrees of freedom.</summary>
    public Estimate SlopePValue { get; }

    /// <summary>
    /// <c>SlopePValue &lt; </c><see cref="Lab14.SignificanceLevel"/>; <c>null</c> when the p-value is
    /// undefined.
    /// </summary>
    public bool? SlopeSignificant { get; }

    /// <summary>The residual standard error <c>sqrt(Sse / (m - 2))</c>; undefined, needing 3 points, at <c>m &lt;= 2</c>.</summary>
    public Estimate ResidualStandardError { get; }

    /// <summary>
    /// The sum of squared residuals about the fit; 0 at <c>m = 2</c>, undefined, needing 2 points,
    /// below it, and with <see cref="LabEngine.NoSpread"/> when every x is equal.
    /// </summary>
    public Estimate Sse { get; }

    /// <summary>
    /// <c>1 - Sse / Syy</c>; undefined with <see cref="LabEngine.NoSpread"/> when every x or every y
    /// is equal.
    /// </summary>
    public Estimate RSquared { get; }

    /// <summary>The sample correlation <c>Sxy / (sqrt(Sxx) sqrt(Syy))</c>, undefined as <see cref="RSquared"/> is.</summary>
    public Estimate Correlation { get; }

    /// <summary>The slope of the regression of x on y, <c>Sxy / Syy</c> (dx/dy), undefined as <see cref="RSquared"/> is.</summary>
    public Estimate ReverseSlope { get; }

    /// <summary><c>Slope ReverseSlope</c>, which equals <c>Correlation^2</c> (LAB14-3).</summary>
    public Estimate SlopeProduct { get; }

    /// <summary>
    /// The sum of squared residuals about the line <c>c0 + c1 x</c> (item 7, LAB14-1):
    /// <c>Sse + (c1 - Slope)^2 Sxx + m (YMean - c0 - c1 XMean)^2</c> with <c>Sxx &gt; 0</c>, and
    /// <c>Syy + m (YMean - c0 - c1 XMean)^2</c> with <c>Sxx = 0</c>. O(1), no allocation; any finite
    /// line, not only the sliders' ranges.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="intercept"/> or <paramref name="slope"/> is not finite.</exception>
    /// <exception cref="InvalidOperationException">The fit has no points.</exception>
    public double SseAt(double intercept, double slope)
    {
        if (!double.IsFinite(intercept))
        {
            throw new ArgumentOutOfRangeException(nameof(intercept), intercept, "Must be finite.");
        }

        if (!double.IsFinite(slope))
        {
            throw new ArgumentOutOfRangeException(nameof(slope), slope, "Must be finite.");
        }

        if (Count == 0)
        {
            throw new InvalidOperationException("The trial SSE needs at least one point.");
        }

        var offset = _yMean - intercept - slope * _xMean;
        var level = Count * offset * offset;
        if (Sxx == 0)
        {
            return _syy + level;
        }

        var tilt = slope - _slope;
        return _sse + tilt * tilt * Sxx + level;
    }

    // The fit over count points from the shown sample's moments (items 4 and 5).
    internal static Lab14Fit Of(int count, double xMean, double yMean, double sxx, double sxy, double syy, double sse) =>
        new(count, xMean, yMean, sxx, sxy, syy, sse);
}
