using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB08's controls (spec Q-029, *The panel*; DEC-221, LAB08-3): the spec table, the four model
// sliders' steps and pages, their units, the K and M ladders and the static range labels.
public class Lab08ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab08Parameter_HasOne()
    {
        foreach (var parameter in Lab08.Definition.Parameters)
        {
            var spec = Lab08Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab08Controls.Spec(Lab08.InitialPriceId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab08Controls.Spec(Lab08.VolatilityId).ShouldBe(new ControlSpec(0.5, 5, 1, null));
        Lab08Controls.Spec(Lab08.DriftId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab08Controls.Spec(Lab08.HorizonId).ShouldBe(new ControlSpec(0.1, 0.5, 1, null));
        Lab08Controls.Spec(Lab08.StepsId).ShouldBe(new ControlSpec(1, 3, 0, Lab08Controls.StepsLadder));
        Lab08Controls.Spec(Lab08.PathsId).ShouldBe(new ControlSpec(1, 5, 0, Lab08Controls.PathsLadder));
        Lab08Controls.Spec(Lab08.GbmId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab08Controls.Spec(Lab08.IncrementsId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Should.Throw<ArgumentException>(() => Lab08Controls.Spec("p"));

        // The two views are checkboxes, as LAB02's band; every number is a slider.
        Lab08Controls.Kind(Lab08.GbmId).ShouldBe(Lab08ControlKind.Checkbox);
        Lab08Controls.Kind(Lab08.IncrementsId).ShouldBe(Lab08ControlKind.Checkbox);
        foreach (var id in new[] { Lab08.InitialPriceId, Lab08.VolatilityId, Lab08.DriftId, Lab08.HorizonId, Lab08.StepsId, Lab08.PathsId })
        {
            Lab08Controls.Kind(id).ShouldBe(Lab08ControlKind.Slider, id);
        }
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsPagesAndUnits()
    {
        // S0: 0..200 by 1, page 10.
        Lab08Controls.SliderPositions(Lab08.InitialPriceId).ShouldBe(201);
        Lab08Controls.NextValue(Lab08.InitialPriceId, 100, "ArrowUp").ShouldBe(101);
        Lab08Controls.NextValue(Lab08.InitialPriceId, 100, "PageDown").ShouldBe(90);
        Lab08Controls.NextValue(Lab08.InitialPriceId, 195, "PageUp").ShouldBe(200);
        Lab08Controls.NextValue(Lab08.InitialPriceId, 100, "Home").ShouldBe(0);

        // sigma: 0.5..50 by 0.5, page 5.
        Lab08Controls.SliderPositions(Lab08.VolatilityId).ShouldBe(100);
        Lab08Controls.SliderValue(Lab08.VolatilityId, 0).ShouldBe(0.5);
        Lab08Controls.NextValue(Lab08.VolatilityId, 20, "ArrowUp").ShouldBe(20.5);
        Lab08Controls.NextValue(Lab08.VolatilityId, 20, "PageUp").ShouldBe(25);
        Lab08Controls.NextValue(Lab08.VolatilityId, 20, "End").ShouldBe(50);
        Lab08Controls.DragValue(Lab08.VolatilityId, 20.2).ShouldBe(20);
        Lab08Controls.DragValue(Lab08.VolatilityId, 20.3).ShouldBe(20.5);

        // nu: -50..50 by 1, page 10.
        Lab08Controls.SliderPositions(Lab08.DriftId).ShouldBe(101);
        Lab08Controls.NextValue(Lab08.DriftId, 0, "ArrowDown").ShouldBe(-1);
        Lab08Controls.NextValue(Lab08.DriftId, 0, "PageUp").ShouldBe(10);
        Lab08Controls.NextValue(Lab08.DriftId, 0, "Home").ShouldBe(-50);

        // T: 0.1..5 by 0.1, page 0.5.
        Lab08Controls.SliderPositions(Lab08.HorizonId).ShouldBe(50);
        Lab08Controls.NextValue(Lab08.HorizonId, 1, "ArrowUp").ShouldBe(1.1);
        Lab08Controls.NextValue(Lab08.HorizonId, 1, "PageUp").ShouldBe(1.5);
        Lab08Controls.NextValue(Lab08.HorizonId, 1, "PageDown").ShouldBe(0.5);
        Lab08Controls.NextValue(Lab08.HorizonId, 1, "End").ShouldBe(5);

        // The units (LAB08-3, FIN-02): sigma and nu name theirs, T is in years.
        En.Lab08.ParameterLabel(Lab08.InitialPriceId).ShouldBe("Initial price S₀");
        En.Lab08.ParameterLabel(Lab08.VolatilityId).ShouldBe("Volatility σ (price/√yr)");
        En.Lab08.ParameterLabel(Lab08.DriftId).ShouldBe("Drift ν (price/yr)");
        En.Lab08.ParameterLabel(Lab08.HorizonId).ShouldBe("Horizon T (years)");
        En.Lab08.ParameterLabel(Lab08.StepsId).ShouldBe("Steps K");
        En.Lab08.ParameterLabel(Lab08.PathsId).ShouldBe("Paths M");
        En.Lab08.ParameterLabel(Lab08.GbmId).ShouldBe("GBM overlay");
        En.Lab08.ParameterLabel(Lab08.IncrementsId).ShouldBe("Show increments");
    }

    [Fact]
    public void Ladder_StepsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab08Controls.Spec(Lab08.StepsId).Ladder!;
        ladder.ShouldBe([10, 20, 25, 40, 50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 600, 750, 800, 1_000]);
        ladder[0].ShouldBe(Lab08.Definition.Parameter(Lab08.StepsId).Min);
        ladder[^1].ShouldBe(Lab08.Definition.Parameter(Lab08.StepsId).Max);
        Lab08Controls.SliderPositions(Lab08.StepsId).ShouldBe(ladder.Count);

        // The default 250 and every curated size are rungs.
        ladder.ShouldContain(Lab08.Definition.Parameter(Lab08.StepsId).Default);
        foreach (var item in Lab08.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab08.StepsId], item.Id);
        }

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab08Controls.NextValue(Lab08.StepsId, 250, "ArrowUp").ShouldBe(300);
        Lab08Controls.NextValue(Lab08.StepsId, 250, "ArrowDown").ShouldBe(200);
        Lab08Controls.NextValue(Lab08.StepsId, 250, "PageUp").ShouldBe(500);
        Lab08Controls.NextValue(Lab08.StepsId, 250, "PageDown").ShouldBe(125);
        Lab08Controls.NextValue(Lab08.StepsId, 250, "Home").ShouldBe(10);
        Lab08Controls.NextValue(Lab08.StepsId, 250, "End").ShouldBe(1_000);
    }

    [Fact]
    public void Ladder_PathsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab08Controls.Spec(Lab08.PathsId).Ladder!;
        ladder.ShouldBe(Lab06Controls.PathsLadder);
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(5_000);
        Lab08Controls.SliderPositions(Lab08.PathsId).ShouldBe(ladder.Count);

        foreach (var m in new double[] { 1, 400, 1_000, 5_000 })
        {
            ladder.ShouldContain(m);
        }

        ladder.ShouldContain(Lab08.Definition.Parameter(Lab08.PathsId).Default);
        foreach (var item in Lab08.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab08.PathsId], item.Id);
        }

        Lab08Controls.NextValue(Lab08.PathsId, 1_000, "ArrowUp").ShouldBe(1_200);
        Lab08Controls.NextValue(Lab08.PathsId, 400, "ArrowDown").ShouldBe(300);
        Lab08Controls.NextValue(Lab08.PathsId, 1_000, "End").ShouldBe(5_000);
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab08Controls.RangeLabels(Lab08.InitialPriceId).ShouldBe(("0", "200"));
        Lab08Controls.RangeLabels(Lab08.VolatilityId).ShouldBe(("0.5", "50"));
        Lab08Controls.RangeLabels(Lab08.DriftId).ShouldBe((NumberFormat.Plain(-50), "50"));
        Lab08Controls.RangeLabels(Lab08.HorizonId).ShouldBe(("0.1", "5"));
        Lab08Controls.RangeLabels(Lab08.StepsId).ShouldBe(("10", NumberFormat.Plain(1_000)));
        Lab08Controls.RangeLabels(Lab08.PathsId).ShouldBe(("1", NumberFormat.Plain(5_000)));

        // LAB08 has no product limit: whatever the other size, every slider reaches its static maximum.
        Lab08Controls.SliderValue(Lab08.StepsId, Lab08Controls.SliderPositions(Lab08.StepsId) - 1).ShouldBe(1_000);
        Lab08Controls.SliderValue(Lab08.PathsId, Lab08Controls.SliderPositions(Lab08.PathsId) - 1).ShouldBe(5_000);
        var max = Lab08.Definition.Defaults().With(Lab08.StepsId, 1_000).With(Lab08.PathsId, 5_000);
        Lab08.Definition.EffectiveMax(Lab08.PathsId, max).ShouldBe(5_000);
        Lab08.Definition.EffectiveMax(Lab08.StepsId, max).ShouldBe(1_000);
    }
}
