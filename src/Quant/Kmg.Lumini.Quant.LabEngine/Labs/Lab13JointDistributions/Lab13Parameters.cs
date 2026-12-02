using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB13's <see cref="ParameterValues"/>: the family, the correlation rho, the
/// scales sigma_x and sigma_y, the number of points n, the slice centre x0 and the two views. It
/// holds every parameter, applying or not, so switching the family back restores rho and the views
/// (DEC-29). <see cref="ShowsIndependent"/> is <c>z == 1</c> (<see cref="Lab13.IndependentOn"/>);
/// <see cref="ShowsEllipses"/> is <c>ellipse == 0</c> (<see cref="Lab13.EllipseOn"/>).
/// </summary>
public sealed record Lab13Parameters(
    Lab13Family Family,
    double Correlation,
    double ScaleX,
    double ScaleY,
    int Points,
    double SliceCentre,
    bool ShowsIndependent,
    bool ShowsEllipses)
{
    /// <summary>
    /// Whether the independent pair is shown: <see cref="ShowsIndependent"/> under the normal family,
    /// the only family <c>z</c> applies to.
    /// </summary>
    public bool IndependentView => ShowsIndependent && Family == Lab13Family.Normal;

    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>). A value that does not apply is carried without a
    /// range check; it must still be representable by its typed property, so a non-applying
    /// <c>z</c> or <c>ellipse</c> value other than 0 or 1 throws as well, since both are
    /// <see langword="bool"/>.
    /// </summary>
    public static Lab13Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab13.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB13 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        var independent = Whole(values, Lab13.IndependentId);
        if (independent is not (Lab13.IndependentOff or Lab13.IndependentOn))
        {
            throw new ArgumentException(
                $"LAB13 parameter '{Lab13.IndependentId}' must be 0 (off) or 1 (on), got {independent}.", nameof(values));
        }

        var ellipse = Whole(values, Lab13.EllipseId);
        if (ellipse is not (Lab13.EllipseOn or Lab13.EllipseOff))
        {
            throw new ArgumentException(
                $"LAB13 parameter '{Lab13.EllipseId}' must be 0 (on) or 1 (off), got {ellipse}.", nameof(values));
        }

        return new Lab13Parameters(
            (Lab13Family)Whole(values, Lab13.FamilyId),
            values[Lab13.CorrelationId],
            values[Lab13.ScaleXId],
            values[Lab13.ScaleYId],
            Whole(values, Lab13.PointsId),
            values[Lab13.SliceCentreId],
            independent == Lab13.IndependentOn,
            ellipse == Lab13.EllipseOn);
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab13.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab13.Definition.Defaults()
            .With(Lab13.FamilyId, (int)Family)
            .With(Lab13.CorrelationId, Correlation)
            .With(Lab13.ScaleXId, ScaleX)
            .With(Lab13.ScaleYId, ScaleY)
            .With(Lab13.PointsId, Points)
            .With(Lab13.SliceCentreId, SliceCentre)
            .With(Lab13.IndependentId, ShowsIndependent ? Lab13.IndependentOn : Lab13.IndependentOff)
            .With(Lab13.EllipseId, ShowsEllipses ? Lab13.EllipseOn : Lab13.EllipseOff);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB13 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
