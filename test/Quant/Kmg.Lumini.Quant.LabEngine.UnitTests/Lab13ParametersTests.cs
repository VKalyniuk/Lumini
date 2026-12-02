using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab13ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab13Parameters.From(Lab13.Definition.Defaults());

        parameters.ShouldBe(new Lab13Parameters(
            Lab13Family.Normal,
            Correlation: 0.6,
            ScaleX: 1,
            ScaleY: 1,
            Points: 500,
            SliceCentre: 1,
            ShowsIndependent: false,
            ShowsEllipses: true));
        parameters.IndependentView.ShouldBeFalse();
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab13.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab13Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.FamilyId, 4)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.FamilyId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.CorrelationId, 1)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.CorrelationId, -0.991)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.CorrelationId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.ScaleXId, 0.49)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.ScaleYId, 2.01)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.PointsId, 1)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.PointsId, 5_001)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.PointsId, 20.5)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.SliceCentreId, 2.51)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.IndependentId, 2)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(defaults.With(Lab13.EllipseId, -1)));

        // A non-applying view value must still be representable by its bool.
        var mixture = defaults.With(Lab13.FamilyId, Lab13.Mixture);
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(mixture.With(Lab13.IndependentId, 2)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(mixture.With(Lab13.EllipseId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab13Parameters.From(mixture.With(Lab13.CorrelationId, 0.995)));
    }

    [Fact]
    public void From_NonApplyingValues_AreCarriedUnchecked()
    {
        var parabola = Lab13.Definition.Defaults()
            .With(Lab13.FamilyId, Lab13.Parabola)
            .With(Lab13.CorrelationId, 5)
            .With(Lab13.IndependentId, Lab13.IndependentOn)
            .With(Lab13.EllipseId, Lab13.EllipseOff);

        var parameters = Lab13Parameters.From(parabola);

        parameters.Family.ShouldBe(Lab13Family.Parabola);
        parameters.Correlation.ShouldBe(5);
        parameters.ShowsIndependent.ShouldBeTrue();
        parameters.ShowsEllipses.ShouldBeFalse();
        parameters.IndependentView.ShouldBeFalse();
        parameters.ToValues().ShouldBe(parabola);

        var student = Lab13.Definition.Defaults()
            .With(Lab13.FamilyId, Lab13.StudentT)
            .With(Lab13.IndependentId, Lab13.IndependentOn);

        var carried = Lab13Parameters.From(student);

        carried.ShowsIndependent.ShouldBeTrue();
        carried.IndependentView.ShouldBeFalse();
        carried.ToValues().ShouldBe(student);
    }

    [Fact]
    public void IndependentView_IsOnlyNormalWithZOn()
    {
        var defaults = Lab13Parameters.From(Lab13.Definition.Defaults());

        foreach (var family in Enum.GetValues<Lab13Family>())
        {
            (defaults with { Family = family, ShowsIndependent = true }).IndependentView
                .ShouldBe(family == Lab13Family.Normal, family.ToString());
            (defaults with { Family = family, ShowsIndependent = false }).IndependentView
                .ShouldBeFalse(family.ToString());
        }
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab13.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab13.FamilyId, Lab13.Mixture)
                .With(Lab13.CorrelationId, -0.99)
                .With(Lab13.ScaleXId, 0.5)
                .With(Lab13.ScaleYId, 2)
                .With(Lab13.PointsId, 2)
                .With(Lab13.SliceCentreId, -2.5)
                .With(Lab13.IndependentId, Lab13.IndependentOn)
                .With(Lab13.EllipseId, Lab13.EllipseOff))
            .Append(definition.Defaults()
                .With(Lab13.FamilyId, Lab13.Parabola)
                .With(Lab13.CorrelationId, 0.123456789)
                .With(Lab13.PointsId, 5_000)
                .With(Lab13.SliceCentreId, 2.5));

        foreach (var values in states)
        {
            var parameters = Lab13Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab13Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
