using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB01's <see cref="ParameterValues"/>. It holds every parameter, applying or
/// not, so switching the distribution back restores the other distribution's values (DEC-29).
/// </summary>
public sealed record Lab01Parameters(
    Lab01Distribution Distribution,
    double Mu,
    double Sigma,
    double A,
    double B,
    double ExponentialRate,
    double PoissonRate,
    int Trials,
    double Probability,
    int SampleSize,
    int Bins,
    Lab01YAxis YAxis)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>). A value that does not apply is carried without
    /// a range or constraint check; it must still be representable by its typed property, so a
    /// non-applying integer or choice value that is not a whole number within <c>int</c> range
    /// throws as well.
    /// </summary>
    public static Lab01Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab01.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB01 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab01Parameters(
            (Lab01Distribution)Whole(values, Lab01.DistributionId),
            values[Lab01.MuId],
            values[Lab01.SigmaId],
            values[Lab01.AId],
            values[Lab01.BId],
            values[Lab01.ExponentialRateId],
            values[Lab01.PoissonRateId],
            Whole(values, Lab01.TrialsId),
            values[Lab01.ProbabilityId],
            Whole(values, Lab01.SampleSizeId),
            Whole(values, Lab01.BinsId),
            (Lab01YAxis)Whole(values, Lab01.YAxisId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab01.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab01.Definition.Defaults()
            .With(Lab01.DistributionId, (int)Distribution)
            .With(Lab01.MuId, Mu)
            .With(Lab01.SigmaId, Sigma)
            .With(Lab01.AId, A)
            .With(Lab01.BId, B)
            .With(Lab01.ExponentialRateId, ExponentialRate)
            .With(Lab01.PoissonRateId, PoissonRate)
            .With(Lab01.TrialsId, Trials)
            .With(Lab01.ProbabilityId, Probability)
            .With(Lab01.SampleSizeId, SampleSize)
            .With(Lab01.BinsId, Bins)
            .With(Lab01.YAxisId, (int)YAxis);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB01 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
