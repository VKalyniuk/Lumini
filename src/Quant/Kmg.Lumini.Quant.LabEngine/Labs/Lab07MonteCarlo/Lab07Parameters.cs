using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB07's <see cref="ParameterValues"/>: the number of points N, the estimator
/// and the number of runs R (the main run included). Every parameter always applies.
/// </summary>
public sealed record Lab07Parameters(
    int Points,
    Lab07Estimator Estimator,
    int Replicates)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>), the product limit on <c>N x R</c> included; every
    /// LAB07 parameter applies, so every value is checked.
    /// </summary>
    public static Lab07Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab07.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB07 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab07Parameters(
            Whole(values, Lab07.PointsId),
            (Lab07Estimator)Whole(values, Lab07.EstimatorId),
            Whole(values, Lab07.ReplicatesId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab07.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab07.Definition.Defaults()
            .With(Lab07.PointsId, Points)
            .With(Lab07.EstimatorId, (int)Estimator)
            .With(Lab07.ReplicatesId, Replicates);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB07 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
