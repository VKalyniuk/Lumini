using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB04's <see cref="ParameterValues"/>: the true mean and standard deviation,
/// the observations per replicate n, the confidence level <c>1 - alpha</c> as a fraction, the
/// interval method and the number of replicates R. Every parameter always applies.
/// </summary>
public sealed record Lab04Parameters(
    double Mu,
    double Sigma,
    int Observations,
    double Confidence,
    Lab04Method Method,
    int Replicates)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB04 parameter applies, so every value is
    /// checked, <c>n</c> below 2 included (LAB04-1).
    /// </summary>
    public static Lab04Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab04.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB04 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab04Parameters(
            values[Lab04.MuId],
            values[Lab04.SigmaId],
            Whole(values, Lab04.ObservationsId),
            values[Lab04.ConfidenceId],
            (Lab04Method)Whole(values, Lab04.MethodId),
            Whole(values, Lab04.ReplicatesId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab04.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab04.Definition.Defaults()
            .With(Lab04.MuId, Mu)
            .With(Lab04.SigmaId, Sigma)
            .With(Lab04.ObservationsId, Observations)
            .With(Lab04.ConfidenceId, Confidence)
            .With(Lab04.MethodId, (int)Method)
            .With(Lab04.ReplicatesId, Replicates);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB04 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
