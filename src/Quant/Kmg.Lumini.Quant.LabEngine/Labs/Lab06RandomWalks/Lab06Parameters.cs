using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB06's <see cref="ParameterValues"/>: the up probability p, the number of
/// steps K and the number of paths M. Every parameter always applies.
/// </summary>
public sealed record Lab06Parameters(double UpProbability, int Steps, int Paths)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>), the product limit on <c>K x M</c> included; every
    /// LAB06 parameter applies, so every value is checked.
    /// </summary>
    public static Lab06Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab06.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB06 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab06Parameters(
            values[Lab06.UpProbabilityId],
            Whole(values, Lab06.StepsId),
            Whole(values, Lab06.PathsId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab06.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab06.Definition.Defaults()
            .With(Lab06.UpProbabilityId, UpProbability)
            .With(Lab06.StepsId, Steps)
            .With(Lab06.PathsId, Paths);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB06 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
