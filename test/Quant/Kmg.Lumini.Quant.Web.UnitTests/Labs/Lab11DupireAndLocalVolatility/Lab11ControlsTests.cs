using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's controls (spec Q-038, *The panel and checks*): the spec table, the sliders' steps and
// pages in stored units, sigma0 in percent (spec Q-044), T* on the quote maturities (DEC-334), and
// the static range labels.
public class Lab11ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    [Fact]
    public void ControlSpec_EveryLab11Parameter_HasOne()
    {
        foreach (var parameter in Lab11.Definition.Parameters)
        {
            var spec = Lab11Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
            spec.Ladder.ShouldBeNull(parameter.Id);
        }

        Lab11Controls.Spec(Lab11.BaseVolatilityId).ShouldBe(new ControlSpec(0.01, 0.05, 2, null, 100, "%"));
        Lab11Controls.Spec(Lab11.SkewId).ShouldBe(new ControlSpec(0.05, 0.1, 2, null));
        Lab11Controls.Spec(Lab11.CurvatureId).ShouldBe(new ControlSpec(0.05, 0.1, 2, null));
        Lab11Controls.Spec(Lab11.TermSlopeId).ShouldBe(new ControlSpec(0.05, 0.1, 2, null));
        Lab11Controls.Spec(Lab11.NoiseId).ShouldBe(new ControlSpec(0.001, 0.005, 3, null));
        Lab11Controls.Spec(Lab11.SmoothingId).ShouldBe(new ControlSpec(0.5, 1, 1, null));
        Lab11Controls.Spec(Lab11.SliceMaturityId).ShouldBe(new ControlSpec(0.04, 0.2, 2, null));
        Lab11Controls.Spec(Lab11.SurfaceId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Should.Throw<ArgumentException>(() => Lab11Controls.Spec("sigma"));

        // The panel's sliders are every parameter but the surface, in definition order.
        Lab11Controls.SliderParameterIds.ShouldBe(
            Lab11.Definition.Parameters.Select(p => p.Id).Where(id => id != Lab11.SurfaceId));
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsPagesAndUnits()
    {
        // sigma0: 5..60 % by 1 %, page 5 %; stored as fractions, shown in percent.
        Lab11Controls.SliderPositions(Lab11.BaseVolatilityId).ShouldBe(56);
        Lab11Controls.NextValue(Lab11.BaseVolatilityId, 0.2, "ArrowUp").ShouldBe(0.21);
        Lab11Controls.NextValue(Lab11.BaseVolatilityId, 0.2, "PageDown").ShouldBe(0.15);
        Lab11Controls.Spec(Lab11.BaseVolatilityId).DisplayUnit.ShouldBe("%");
        Lab11Controls.Spec(Lab11.BaseVolatilityId).ToDisplay(0.2).ShouldBe(20);

        // s: -0.5..0.5 by 0.05, page 0.1; c 0..0.5 and tau -0.3..0.5 likewise.
        Lab11Controls.SliderPositions(Lab11.SkewId).ShouldBe(21);
        Lab11Controls.NextValue(Lab11.SkewId, -0.3, "ArrowUp").ShouldBe(-0.25);
        Lab11Controls.NextValue(Lab11.SkewId, -0.3, "PageDown").ShouldBe(-0.4);
        Lab11Controls.SliderPositions(Lab11.CurvatureId).ShouldBe(11);
        Lab11Controls.NextValue(Lab11.CurvatureId, 0.1, "PageUp").ShouldBe(0.2);
        Lab11Controls.SliderPositions(Lab11.TermSlopeId).ShouldBe(17);
        Lab11Controls.NextValue(Lab11.TermSlopeId, 0, "ArrowDown").ShouldBe(-0.05);

        // eps: 0..0.05 by 0.001, page 0.005; h: 0..10 by 0.5, page 1.
        Lab11Controls.SliderPositions(Lab11.NoiseId).ShouldBe(51);
        Lab11Controls.NextValue(Lab11.NoiseId, 0.01, "ArrowUp").ShouldBe(0.011);
        Lab11Controls.NextValue(Lab11.NoiseId, 0.01, "PageUp").ShouldBe(0.015);
        Lab11Controls.SliderPositions(Lab11.SmoothingId).ShouldBe(21);
        Lab11Controls.NextValue(Lab11.SmoothingId, 4, "ArrowUp").ShouldBe(4.5);
        Lab11Controls.NextValue(Lab11.SmoothingId, 4, "PageDown").ShouldBe(3);

        // T*: 0.02..1.98 by 0.04, page 0.2 - the 50 quote maturities, slider stop i at maturity m = i.
        Lab11Controls.SliderPositions(Lab11.SliceMaturityId).ShouldBe(Lab11Grid.QuoteMaturityCount);
        for (var i = 0; i < Lab11Grid.QuoteMaturityCount; i++)
        {
            Lab11Controls.SliderValue(Lab11.SliceMaturityId, i).ShouldBe(Lab11Grid.QuoteMaturity(i), 1e-12);
        }

        Lab11Controls.SliderValue(Lab11.SliceMaturityId, 0).ShouldBe(0.02);
        Lab11Controls.SliderValue(Lab11.SliceMaturityId, 12).ShouldBe(0.5);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "ArrowUp").ShouldBe(0.54);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "PageUp").ShouldBe(0.7);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "Home").ShouldBe(0.02);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "End").ShouldBe(1.98);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "PageDown").ShouldBe(0.3);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.02, "ArrowDown").ShouldBe(0.02);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 1.98, "PageUp").ShouldBe(1.98);
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.5, "Tab").ShouldBeNull();

        // Off a stop, a key moves from the value's stop; a drag snaps to the nearest stop, a tie to
        // the lower (DEC-334).
        Lab11Controls.NextValue(Lab11.SliceMaturityId, 0.51, "ArrowUp").ShouldBe(0.54);
        Lab11Controls.DragValue(Lab11.SliceMaturityId, 0.52).ShouldBe(0.5);
        Lab11Controls.DragValue(Lab11.SliceMaturityId, 0.53).ShouldBe(0.54);
        Lab11Controls.DragValue(Lab11.SliceMaturityId, 0).ShouldBe(0.02);
        Lab11Controls.SliceMaturityStop(1.97).ShouldBe(1.98);
        Lab11Controls.DragValue(Lab11.SkewId, -0.27).ShouldBe(-0.25);

        // The labels and their units: percent on sigma0 only.
        En.Lab11.ParameterLabel(Lab11.BaseVolatilityId).ShouldBe("Base volatility σ₀");
        En.Lab11.ParameterLabel(Lab11.SkewId).ShouldBe("Skew s");
        En.Lab11.ParameterLabel(Lab11.CurvatureId).ShouldBe("Curvature c");
        En.Lab11.ParameterLabel(Lab11.TermSlopeId).ShouldBe("Term slope τ (per year)");
        En.Lab11.ParameterLabel(Lab11.NoiseId).ShouldBe("Quote noise ε (price units)");
        En.Lab11.ParameterLabel(Lab11.SmoothingId).ShouldBe("Smoothing bandwidth h (strike units)");
        En.Lab11.ParameterLabel(Lab11.SliceMaturityId).ShouldBe("Maturity slice T* (years)");
        En.Lab11.ParameterLabel(Lab11.SurfaceId).ShouldBe("Surface");
        foreach (var id in Lab11Controls.SliderParameterIds.Where(id => id != Lab11.BaseVolatilityId))
        {
            Lab11Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
        }

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab11.ParameterLabelParts(Lab11.BaseVolatilityId).ShouldBe(("Base volatility", "σ₀"));
        En.Lab11.ParameterLabelParts(Lab11.TermSlopeId).ShouldBe(("Term slope", "τ (per year)"));
        En.Lab11.ParameterLabelParts(Lab11.SliceMaturityId).ShouldBe(("Maturity slice", "T* (years)"));
        En.Lab11.ParameterLabelParts(Lab11.SurfaceId).ShouldBe(("Surface", null));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.ParameterSymbol(Lab11.SurfaceId));

        // The surface selector's options, in Lab11Surface order.
        Enum.GetValues<Lab11Surface>().Select(En.Lab11.SurfaceLabel).ShouldBe(
            ["Local", "Prices", "Implied", "Recovered", "Error"]);
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab11Controls.RangeLabels(Lab11.BaseVolatilityId).ShouldBe(("5" + Nbsp + "%", "60" + Nbsp + "%"));
        Lab11Controls.RangeLabels(Lab11.SkewId).ShouldBe(("−0.5", "0.5"));
        Lab11Controls.RangeLabels(Lab11.CurvatureId).ShouldBe(("0", "0.5"));
        Lab11Controls.RangeLabels(Lab11.TermSlopeId).ShouldBe(("−0.3", "0.5"));
        Lab11Controls.RangeLabels(Lab11.NoiseId).ShouldBe(("0", "0.05"));
        Lab11Controls.RangeLabels(Lab11.SmoothingId).ShouldBe(("0", "10"));
        Lab11Controls.RangeLabels(Lab11.SliceMaturityId).ShouldBe(("0.02", "1.98"));

        // No constraint and no product limit: every slider reaches its static maximum.
        foreach (var id in Lab11Controls.SliderParameterIds)
        {
            var max = Lab11.Definition.Parameter(id).Max;
            Lab11Controls.SliderValue(id, Lab11Controls.SliderPositions(id) - 1).ShouldBe(max, 1e-12, id);
        }
    }
}
