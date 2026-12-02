using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB11's <see cref="ParameterValues"/>: the base volatility sigma0, the skew s,
/// the curvature c, the term slope tau, the quote noise eps, the smoothing bandwidth h, the slice
/// maturity T* and the surface shown. Every parameter always applies.
/// </summary>
public sealed record Lab11Parameters(
    double BaseVolatility,
    double Skew,
    double Curvature,
    double TermSlope,
    double Noise,
    double Smoothing,
    double SliceMaturity,
    Lab11Surface Surface)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB11 parameter applies, so every value is
    /// checked.
    /// </summary>
    public static Lab11Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab11.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB11 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab11Parameters(
            values[Lab11.BaseVolatilityId],
            values[Lab11.SkewId],
            values[Lab11.CurvatureId],
            values[Lab11.TermSlopeId],
            values[Lab11.NoiseId],
            values[Lab11.SmoothingId],
            values[Lab11.SliceMaturityId],
            (Lab11Surface)(int)values[Lab11.SurfaceId]);
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab11.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab11.Definition.Defaults()
            .With(Lab11.BaseVolatilityId, BaseVolatility)
            .With(Lab11.SkewId, Skew)
            .With(Lab11.CurvatureId, Curvature)
            .With(Lab11.TermSlopeId, TermSlope)
            .With(Lab11.NoiseId, Noise)
            .With(Lab11.SmoothingId, Smoothing)
            .With(Lab11.SliceMaturityId, SliceMaturity)
            .With(Lab11.SurfaceId, (int)Surface);
}
