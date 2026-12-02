namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB13's theoretical values for the current parameters (spec Q-063, Domain items 3, 6 and 7): the
/// theory correlation, the covariance matrix Sigma and its Cholesky factor L, the mixture's cluster
/// distance d and the slice's conditional mean and standard deviation at the band centre, which only
/// the normal family has.
/// </summary>
public sealed record Lab13Theory
{
    private Lab13Theory(Lab13Parameters parameters)
    {
        // rho does not apply to the parabola, whose theory correlation is 0.
        Correlation = parameters.Family == Lab13Family.Parabola ? 0 : parameters.Correlation;
        var scaleX = parameters.ScaleX;
        var scaleY = parameters.ScaleY;
        Covariance = Correlation * scaleX * scaleY;
        VarianceX = scaleX * scaleX;
        VarianceY = scaleY * scaleY;
        Sigma11 = VarianceX;
        Sigma12 = Covariance;
        Sigma22 = VarianceY;
        L11 = scaleX;
        L21 = Correlation * scaleY;
        L22 = scaleY * Math.Sqrt(1 - (Correlation * Correlation));

        if (parameters.Family == Lab13Family.Mixture)
        {
            const double p = Lab13.MixtureWeight;
            const double b = p * (1 - p);
            var magnitude = Math.Abs(parameters.Correlation);
            MixtureDistance = Math.Sqrt(magnitude / (b * (1 - magnitude)));
        }

        HasSliceTheory = parameters.Family == Lab13Family.Normal;
        if (HasSliceTheory)
        {
            // The independent view shows sigma_y Z2, independent of x: mean 0, SD sigma_y.
            SliceMean = parameters.IndependentView ? 0 : Correlation * scaleY * parameters.SliceCentre;
            SliceStandardDeviation = parameters.IndependentView ? scaleY : L22;
        }
    }

    /// <summary>The theory correlation rho; 0 for the parabola, whatever rho holds.</summary>
    public double Correlation { get; }

    /// <summary>The covariance, <c>Correlation sigma_x sigma_y</c>.</summary>
    public double Covariance { get; }

    /// <summary>The variance of x, <c>sigma_x^2</c>.</summary>
    public double VarianceX { get; }

    /// <summary>The variance of y, <c>sigma_y^2</c>.</summary>
    public double VarianceY { get; }

    /// <summary>Sigma's entry (1, 1), <see cref="VarianceX"/>.</summary>
    public double Sigma11 { get; }

    /// <summary>Sigma's entries (1, 2) and (2, 1), <see cref="Covariance"/>.</summary>
    public double Sigma12 { get; }

    /// <summary>Sigma's entry (2, 2), <see cref="VarianceY"/>.</summary>
    public double Sigma22 { get; }

    /// <summary>The Cholesky factor's entry (1, 1), <c>sigma_x</c>.</summary>
    public double L11 { get; }

    /// <summary>The Cholesky factor's entry (2, 1), <c>Correlation sigma_y</c>.</summary>
    public double L21 { get; }

    /// <summary>The Cholesky factor's entry (2, 2), <c>sigma_y sqrt(1 - Correlation^2)</c>.</summary>
    public double L22 { get; }

    /// <summary>
    /// The mixture's cluster distance d, <c>sqrt(|rho| / (B (1 - |rho|)))</c> with
    /// <c>B = p (1 - p)</c>, <c>p = </c><see cref="Lab13.MixtureWeight"/>, so the standardised pair's
    /// correlation is rho; 0 for the other families.
    /// </summary>
    public double MixtureDistance { get; }

    /// <summary>Whether the slice has a theory: the normal family only.</summary>
    public bool HasSliceTheory { get; }

    /// <summary>
    /// The slice's conditional mean at the band centre, <c>rho sigma_y x0</c>, or 0 in the independent
    /// view; null when <see cref="HasSliceTheory"/> is false.
    /// </summary>
    public double? SliceMean { get; }

    /// <summary>
    /// The slice's conditional standard deviation, <c>sigma_y sqrt(1 - rho^2)</c>, or <c>sigma_y</c> in
    /// the independent view; null when <see cref="HasSliceTheory"/> is false.
    /// </summary>
    public double? SliceStandardDeviation { get; }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public static Lab13Theory For(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab13.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB13 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab13Theory Of(Lab13Parameters parameters) => new(parameters);
}
