using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB05's <see cref="ParameterValues"/>: the null-hypothesis mean mu0, the true
/// mean mu, the known standard deviation sigma, the observations per replicate n, the significance
/// level alpha as a fraction, the number of replicates R and the family size m. Every parameter
/// always applies.
/// </summary>
public sealed record Lab05Parameters(
    double Mu0,
    double Mu,
    double Sigma,
    int Observations,
    double Alpha,
    int Replicates,
    int FamilySize)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>), the product limit on <c>n x R</c> included; every
    /// LAB05 parameter applies, so every value is checked.
    /// </summary>
    public static Lab05Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab05.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB05 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab05Parameters(
            values[Lab05.Mu0Id],
            values[Lab05.MuId],
            values[Lab05.SigmaId],
            Whole(values, Lab05.ObservationsId),
            values[Lab05.AlphaId],
            Whole(values, Lab05.ReplicatesId),
            Whole(values, Lab05.FamilySizeId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab05.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab05.Definition.Defaults()
            .With(Lab05.Mu0Id, Mu0)
            .With(Lab05.MuId, Mu)
            .With(Lab05.SigmaId, Sigma)
            .With(Lab05.ObservationsId, Observations)
            .With(Lab05.AlphaId, Alpha)
            .With(Lab05.ReplicatesId, Replicates)
            .With(Lab05.FamilySizeId, FamilySize);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB05 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
