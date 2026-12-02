namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB14's theoretical values for the current parameters (spec Q-065 Domain item 10): the model
/// values, the noise variance averaged over the design, the residual standard error, the share R^2
/// of the line's variance and the correlation, the true line and the range of y. They depend on
/// the model values only: neither n, the trial line, the extra point nor the views enter them.
/// </summary>
public sealed record Lab14Theory
{
    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double UpperQuantile = -Normal.InverseCdf(0.001);

    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    private Lab14Theory(Lab14Parameters parameters)
    {
        Intercept = parameters.Intercept;
        Slope = parameters.Slope;
        Noise = parameters.Noise;
        Heteroskedasticity = parameters.Heteroskedasticity;

        var h = Heteroskedasticity;
        NoiseVariance = Noise * Noise * (1 + 3 * h + 3 * h * h);
        ResidualStandardError = Math.Sqrt(NoiseVariance);

        // Var x = 3 on the design; tested on the computed value: b1 0 and s 0, or an underflow,
        // leave no variance to share.
        var lineVariance = 3 * Slope * Slope;
        var totalVariance = lineVariance + NoiseVariance;
        RSquared = totalVariance == 0 ? NoSpread : Estimate.Of(lineVariance / totalVariance);
        Correlation = RSquared.IsDefined ? Estimate.Of(Math.Sign(Slope) * Math.Sqrt(RSquared.Value)) : NoSpread;

        // The widest noise in the design is at |x| = 3: s^2 (1 + 3h)^2.
        var widest = 1 + 3 * h;
        var halfWidth = UpperQuantile * Math.Sqrt(Noise * Noise * widest * widest);
        var left = LineAt(-Lab14.DesignHalfWidth);
        var right = LineAt(Lab14.DesignHalfWidth);
        YRange = (Math.Min(left, right) - halfWidth, Math.Max(left, right) + halfWidth);
    }

    /// <summary>The true intercept b0.</summary>
    public double Intercept { get; }

    /// <summary>The true slope b1.</summary>
    public double Slope { get; }

    /// <summary>The noise s.</summary>
    public double Noise { get; }

    /// <summary>The heteroskedasticity h.</summary>
    public double Heteroskedasticity { get; }

    /// <summary>
    /// The noise variance averaged over the design, <c>s^2 (1 + 3h + 3h^2)</c>: the mean of
    /// <c>s^2 (1 + h|x|)^2</c> for x uniform on <c>[-3, 3]</c>.
    /// </summary>
    public double NoiseVariance { get; }

    /// <summary>The residual standard error, <c>sqrt(NoiseVariance)</c>.</summary>
    public double ResidualStandardError { get; }

    /// <summary>
    /// The share of the line's variance, <c>3 b1^2 / (3 b1^2 + NoiseVariance)</c>; undefined with
    /// <see cref="LabEngine.NoSpread"/> when the computed denominator is 0.
    /// </summary>
    public Estimate RSquared { get; }

    /// <summary>
    /// The correlation of x and y, <c>sign(b1) sqrt(RSquared)</c>; undefined with
    /// <see cref="LabEngine.NoSpread"/> when <see cref="RSquared"/> is.
    /// </summary>
    public Estimate Correlation { get; }

    /// <summary>
    /// The range of y, the min and max of the true line at <c>x = -3</c> and <c>x = 3</c> widened by
    /// <c>q sqrt(s^2 (1 + 3h)^2)</c>, the widest noise in the design, <c>q = -Phi^-1(0.001)</c> (ENG-52).
    /// </summary>
    public (double Lower, double Upper) YRange { get; }

    /// <summary>The true line at <paramref name="x"/>, <c>b0 + b1 x</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is not finite.</exception>
    public double LineAt(double x)
    {
        if (!double.IsFinite(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Must be finite.");
        }

        return Intercept + Slope * x;
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab14Theory For(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = parameters.Violations();
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB14 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab14Theory Of(Lab14Parameters parameters) => new(parameters);
}
