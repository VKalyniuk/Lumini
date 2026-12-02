using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's controls (spec Q-064, *The panel*): the spec table, the family select, the sliders' steps
// and pages, the points ladder, the two checkboxes and the static range labels.
public class Lab13ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab13Parameter_HasOne()
    {
        foreach (var parameter in Lab13.Definition.Parameters)
        {
            var spec = Lab13Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab13Controls.Spec(Lab13.FamilyId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab13Controls.Spec(Lab13.CorrelationId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab13Controls.Spec(Lab13.ScaleXId).ShouldBe(new ControlSpec(0.01, 0.25, 2, null));
        Lab13Controls.Spec(Lab13.ScaleYId).ShouldBe(new ControlSpec(0.01, 0.25, 2, null));
        Lab13Controls.Spec(Lab13.PointsId).ShouldBe(new ControlSpec(1, 3, 0, Lab13Controls.PointsLadder));
        Lab13Controls.Spec(Lab13.SliceCentreId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab13Controls.Spec(Lab13.IndependentId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab13Controls.Spec(Lab13.EllipseId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Should.Throw<ArgumentException>(() => Lab13Controls.Spec("p"));

        // In definition order: the family a select, the two views checkboxes, every number a slider.
        Lab13.Definition.Parameters.Select(p => Lab13Controls.Kind(p.Id)).ShouldBe(
        [
            Lab13ControlKind.Select, Lab13ControlKind.Slider, Lab13ControlKind.Slider, Lab13ControlKind.Slider,
            Lab13ControlKind.Slider, Lab13ControlKind.Slider, Lab13ControlKind.Checkbox, Lab13ControlKind.Checkbox,
        ]);

        // The independent pair is checked at z = on (index 1), the ellipses at ellipse = on (index 0).
        Lab13Controls.CheckedIndex(Lab13.IndependentId).ShouldBe(Lab13.IndependentOn);
        Lab13Controls.CheckedIndex(Lab13.EllipseId).ShouldBe(Lab13.EllipseOn);
        Lab13.Definition.Parameter(Lab13.IndependentId).Choices[Lab13Controls.CheckedIndex(Lab13.IndependentId)].ShouldBe("on");
        Lab13.Definition.Parameter(Lab13.EllipseId).Choices[Lab13Controls.CheckedIndex(Lab13.EllipseId)].ShouldBe("on");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab13Controls.CheckedIndex(Lab13.FamilyId));

        // The panel's labels, in definition order (the copy's *Panel*).
        Lab13.Definition.Parameters.Select(p => En.Lab13.ParameterLabel(p.Id)).ShouldBe(
        [
            "Family", "Correlation ρ", "Scale σₓ", "Scale σᵧ", "Points n", "Slice centre x₀ (in units of σₓ)",
            "Show the independent pair (Z₁, Z₂)", "Covariance ellipses",
        ]);
        En.Lab13.CorrelationParabolaNote.ShouldBe("Correlation is 0 for this family.");
        En.Lab13.NormalFamilyOnlyNote.ShouldBe("Shown for the normal family only.");
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsAndPages()
    {
        // rho: -0.99..0.99 by 0.01, page 0.1.
        Lab13Controls.SliderPositions(Lab13.CorrelationId).ShouldBe(199);
        Lab13Controls.NextValue(Lab13.CorrelationId, 0.6, "ArrowUp").ShouldBe(0.61);
        Lab13Controls.NextValue(Lab13.CorrelationId, 0.6, "PageUp").ShouldBe(0.7);
        Lab13Controls.NextValue(Lab13.CorrelationId, 0.6, "PageDown").ShouldBe(0.5);
        Lab13Controls.NextValue(Lab13.CorrelationId, 0.6, "Home").ShouldBe(-0.99);
        Lab13Controls.NextValue(Lab13.CorrelationId, 0.6, "End").ShouldBe(0.99);
        Lab13Controls.DragValue(Lab13.CorrelationId, 0.604).ShouldBe(0.6);

        // sigma_x and sigma_y: 0.5..2 by 0.01, page 0.25.
        foreach (var id in new[] { Lab13.ScaleXId, Lab13.ScaleYId })
        {
            Lab13Controls.SliderPositions(id).ShouldBe(151, id);
            Lab13Controls.NextValue(id, 1, "ArrowUp").ShouldBe(1.01, id);
            Lab13Controls.NextValue(id, 1, "PageUp").ShouldBe(1.25, id);
            Lab13Controls.NextValue(id, 1, "PageDown").ShouldBe(0.75, id);
            Lab13Controls.NextValue(id, 1, "End").ShouldBe(2, id);
        }

        // x0: -2.5..2.5 by 0.05, page 0.5.
        Lab13Controls.SliderPositions(Lab13.SliceCentreId).ShouldBe(101);
        Lab13Controls.NextValue(Lab13.SliceCentreId, 1, "ArrowDown").ShouldBe(0.95);
        Lab13Controls.NextValue(Lab13.SliceCentreId, 1, "PageUp").ShouldBe(1.5);
        Lab13Controls.NextValue(Lab13.SliceCentreId, 1, "Home").ShouldBe(-2.5);
        Lab13Controls.DragValue(Lab13.SliceCentreId, 1.02).ShouldBe(1);
        Lab13Controls.DragValue(Lab13.SliceCentreId, 1.03).ShouldBe(1.05);

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab13.ParameterLabelParts(Lab13.CorrelationId).ShouldBe(("Correlation", "ρ"));
        En.Lab13.ParameterLabelParts(Lab13.ScaleYId).ShouldBe(("Scale", "σᵧ"));
        En.Lab13.ParameterLabelParts(Lab13.SliceCentreId).ShouldBe(("Slice centre", "x₀ (in units of σₓ)"));
        En.Lab13.ParameterLabelParts(Lab13.FamilyId).ShouldBe(("Family", null));
        En.Lab13.ParameterLabelParts(Lab13.EllipseId).ShouldBe(("Covariance ellipses", null));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.ParameterSymbol(Lab13.IndependentId));
    }

    [Fact]
    public void Ladder_PointsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab13Controls.Spec(Lab13.PointsId).Ladder!;
        ladder.ShouldBe([2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000]);
        ladder[0].ShouldBe(Lab13.Definition.Parameter(Lab13.PointsId).Min);
        ladder[^1].ShouldBe(Lab13.Definition.Parameter(Lab13.PointsId).Max);
        Lab13Controls.SliderPositions(Lab13.PointsId).ShouldBe(ladder.Count);

        // The default 500 and every n a Try this names (try-small-sample's 20) are rungs.
        ladder.ShouldContain(Lab13.Definition.Parameter(Lab13.PointsId).Default);
        foreach (var item in Lab13.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab13.PointsId], item.Id);
        }

        ladder.ShouldContain(20);

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab13Controls.NextValue(Lab13.PointsId, 500, "ArrowUp").ShouldBe(1_000);
        Lab13Controls.NextValue(Lab13.PointsId, 500, "ArrowDown").ShouldBe(200);
        Lab13Controls.NextValue(Lab13.PointsId, 500, "PageUp").ShouldBe(5_000);
        Lab13Controls.NextValue(Lab13.PointsId, 500, "PageDown").ShouldBe(50);
        Lab13Controls.NextValue(Lab13.PointsId, 500, "Home").ShouldBe(2);
        Lab13Controls.NextValue(Lab13.PointsId, 500, "End").ShouldBe(5_000);
    }

    [Fact]
    public void Family_IsASelectWithFourOptions()
    {
        Lab13Controls.Kind(Lab13.FamilyId).ShouldBe(Lab13ControlKind.Select);
        var family = Lab13.Definition.Parameter(Lab13.FamilyId);
        family.Choices.Count.ShouldBe(4);

        // One option per choice, in choice order, with the copy's labels.
        Enumerable.Range(0, family.Choices.Count).Select(i => En.Lab13.FamilyLabel((Lab13Family)i)).ShouldBe(
        [
            "Normal", "Student t (3 degrees of freedom)", "Mixture with an outlier cluster",
            "Parabola (Y follows X², plus noise)",
        ]);
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.FamilyLabel((Lab13Family)4));
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab13Controls.RangeLabels(Lab13.CorrelationId).ShouldBe((NumberFormat.Plain(-0.99), "0.99"));
        Lab13Controls.RangeLabels(Lab13.CorrelationId).Min.ShouldBe("−0.99");
        Lab13Controls.RangeLabels(Lab13.ScaleXId).ShouldBe(("0.5", "2"));
        Lab13Controls.RangeLabels(Lab13.ScaleYId).ShouldBe(("0.5", "2"));
        Lab13Controls.RangeLabels(Lab13.PointsId).ShouldBe(("2", NumberFormat.Plain(5_000)));
        Lab13Controls.RangeLabels(Lab13.PointsId).Max.ShouldBe("5" + NumberFormat.GroupSeparator + "000");
        Lab13Controls.RangeLabels(Lab13.SliceCentreId).ShouldBe(("−2.5", "2.5"));

        // LAB13 has no product limit: every slider reaches its static maximum, whatever the family.
        Lab13Controls.SliderValue(Lab13.PointsId, Lab13Controls.SliderPositions(Lab13.PointsId) - 1).ShouldBe(5_000);
        Lab13Controls.SliderValue(Lab13.CorrelationId, Lab13Controls.SliderPositions(Lab13.CorrelationId) - 1).ShouldBe(0.99);
        var max = Lab13.Definition.Defaults().With(Lab13.PointsId, 5_000).With(Lab13.FamilyId, Lab13.Parabola);
        Lab13.Definition.EffectiveMax(Lab13.PointsId, max).ShouldBe(5_000);

        // Refusals state the static range.
        Lab13Controls.Spec(Lab13.CorrelationId).RangeMessage(En.Lab, En.Lab13.ParameterSymbol(Lab13.CorrelationId), -0.99, 0.99)
            .ShouldBe("ρ must be between −0.99 and 0.99.");
    }
}
