using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB03's <see cref="ParameterValues"/>. It holds every parameter, applying or
/// not, so switching the distribution back restores the other distribution's values (DEC-29).
/// </summary>
public sealed record Lab03Parameters(
    Lab03Distribution Distribution,
    double Mu,
    double Sigma,
    double A,
    double B,
    double ExponentialRate,
    double PoissonRate,
    int Trials,
    double Probability,
    int Observations,
    int Replicates,
    Lab03Show Show)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>), a broken constraint or product limit included. A
    /// value that does not apply is carried without a range, constraint or limit check; it must
    /// still be representable by its typed property, so a non-applying integer value that is not
    /// a whole number within <c>int</c> range throws as well.
    /// </summary>
    public static Lab03Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab03.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB03 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab03Parameters(
            (Lab03Distribution)Whole(values, Lab03.DistributionId),
            values[Lab03.MuId],
            values[Lab03.SigmaId],
            values[Lab03.AId],
            values[Lab03.BId],
            values[Lab03.ExponentialRateId],
            values[Lab03.PoissonRateId],
            Whole(values, Lab03.TrialsId),
            values[Lab03.ProbabilityId],
            Whole(values, Lab03.ObservationsId),
            Whole(values, Lab03.ReplicatesId),
            (Lab03Show)Whole(values, Lab03.ShowId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab03.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab03.Definition.Defaults()
            .With(Lab03.DistributionId, (int)Distribution)
            .With(Lab03.MuId, Mu)
            .With(Lab03.SigmaId, Sigma)
            .With(Lab03.AId, A)
            .With(Lab03.BId, B)
            .With(Lab03.ExponentialRateId, ExponentialRate)
            .With(Lab03.PoissonRateId, PoissonRate)
            .With(Lab03.TrialsId, Trials)
            .With(Lab03.ProbabilityId, Probability)
            .With(Lab03.ObservationsId, Observations)
            .With(Lab03.ReplicatesId, Replicates)
            .With(Lab03.ShowId, (int)Show);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB03 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
