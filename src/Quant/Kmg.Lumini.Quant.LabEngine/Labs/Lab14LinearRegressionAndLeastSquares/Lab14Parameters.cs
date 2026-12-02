using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB14's <see cref="ParameterValues"/>: the true intercept b0 and slope b1, the
/// noise s, the heteroskedasticity h, the number of drawn points n, the trial line's c0 and c1, the
/// extra point (whether it is on, its x_o and y_o) and the two views. It holds every parameter,
/// applying or not, so switching the extra point back on restores x_o and y_o (DEC-29); the engine
/// reads <see cref="ExtraX"/> and <see cref="ExtraY"/> only when <see cref="HasExtra"/>. Each
/// choice is <c>== 1</c>: choice index 1 is <c>on</c> (<see cref="Lab14.On"/>).
/// </summary>
public sealed record Lab14Parameters(
    double Intercept,
    double Slope,
    double Noise,
    double Heteroskedasticity,
    int Points,
    double TrialIntercept,
    double TrialSlope,
    bool HasExtra,
    double ExtraX,
    double ExtraY,
    bool ShowSquares,
    bool ShowReverse)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>), when a choice is not 0 (<c>off</c>) or 1 (<c>on</c>),
    /// and when <c>xo</c> or <c>yo</c> is not finite. With the extra point off, <c>xo</c> and
    /// <c>yo</c> do not apply and are carried without a range check.
    /// </summary>
    public static Lab14Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab14.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB14 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab14Parameters(
            values[Lab14.InterceptId],
            values[Lab14.SlopeId],
            values[Lab14.NoiseId],
            values[Lab14.HeteroskedasticityId],
            Whole(values, Lab14.PointsId),
            values[Lab14.TrialInterceptId],
            values[Lab14.TrialSlopeId],
            OnOff(values, Lab14.ExtraId),
            Finite(values, Lab14.ExtraXId),
            Finite(values, Lab14.ExtraYId),
            OnOff(values, Lab14.SquaresId),
            OnOff(values, Lab14.ReverseId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab14.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab14.Definition.Defaults()
            .With(Lab14.InterceptId, Intercept)
            .With(Lab14.SlopeId, Slope)
            .With(Lab14.NoiseId, Noise)
            .With(Lab14.HeteroskedasticityId, Heteroskedasticity)
            .With(Lab14.PointsId, Points)
            .With(Lab14.TrialInterceptId, TrialIntercept)
            .With(Lab14.TrialSlopeId, TrialSlope)
            .With(Lab14.ExtraId, HasExtra ? Lab14.On : Lab14.Off)
            .With(Lab14.ExtraXId, ExtraX)
            .With(Lab14.ExtraYId, ExtraY)
            .With(Lab14.SquaresId, ShowSquares ? Lab14.On : Lab14.Off)
            .With(Lab14.ReverseId, ShowReverse ? Lab14.On : Lab14.Off);

    // The ids of the values that are not valid: the definition's violations, then a non-finite xo
    // or yo, which the definition does not check while the extra point is off.
    internal IReadOnlyList<string> Violations()
    {
        var violations = new List<string>(Lab14.Definition.Violations(ToValues()));
        if (!double.IsFinite(ExtraX) && !violations.Contains(Lab14.ExtraXId))
        {
            violations.Add(Lab14.ExtraXId);
        }

        if (!double.IsFinite(ExtraY) && !violations.Contains(Lab14.ExtraYId))
        {
            violations.Add(Lab14.ExtraYId);
        }

        return violations;
    }

    private static double Finite(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value))
        {
            throw new ArgumentException($"LAB14 parameter '{id}' must be finite, got {value}.", nameof(values));
        }

        return value;
    }

    private static bool OnOff(ParameterValues values, string id)
    {
        var value = Whole(values, id);
        if (value is not (Lab14.Off or Lab14.On))
        {
            throw new ArgumentException(
                $"LAB14 parameter '{id}' must be 0 (off) or 1 (on), got {value}.", nameof(values));
        }

        return value == Lab14.On;
    }

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB14 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
