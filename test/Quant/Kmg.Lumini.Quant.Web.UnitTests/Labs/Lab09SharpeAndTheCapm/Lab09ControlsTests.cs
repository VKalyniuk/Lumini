using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's controls (spec Q-031, *The panel*; questions 11 and 18, F5): the spec table, the sliders'
// steps and pages in stored units, the percent display of the five returns (spec Q-044), the
// periods ladder, the month labels and the static range labels.
public class Lab09ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    private static readonly string[] PercentIds =
    [
        Lab09.MarketMeanId, Lab09.MarketVolatilityId, Lab09.AlphaId, Lab09.IdiosyncraticVolatilityId, Lab09.RiskFreeId,
    ];

    [Fact]
    public void ControlSpec_EveryLab09Parameter_HasOne()
    {
        foreach (var parameter in Lab09.Definition.Parameters)
        {
            var spec = Lab09Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab09Controls.Spec(Lab09.MarketMeanId).ShouldBe(new ControlSpec(0.0005, 0.005, 4, null, 100, "%"));
        Lab09Controls.Spec(Lab09.MarketVolatilityId).ShouldBe(new ControlSpec(0.001, 0.01, 3, null, 100, "%"));
        Lab09Controls.Spec(Lab09.BetaId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab09Controls.Spec(Lab09.AlphaId).ShouldBe(new ControlSpec(0.0005, 0.005, 4, null, 100, "%"));
        Lab09Controls.Spec(Lab09.IdiosyncraticVolatilityId).ShouldBe(new ControlSpec(0.001, 0.01, 3, null, 100, "%"));
        Lab09Controls.Spec(Lab09.RiskFreeId).ShouldBe(new ControlSpec(0.0005, 0.0025, 4, null, 100, "%"));
        Lab09Controls.Spec(Lab09.PeriodsId).ShouldBe(new ControlSpec(1, 3, 0, Lab09Controls.PeriodsLadder));
        Lab09Controls.Spec(Lab09.RawId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Should.Throw<ArgumentException>(() => Lab09Controls.Spec("p"));

        // The raw view is a checkbox, as LAB08's views; every number is a slider.
        Lab09Controls.Kind(Lab09.RawId).ShouldBe(Lab09ControlKind.Checkbox);
        foreach (var parameter in Lab09.Definition.Parameters.Where(p => p.Id != Lab09.RawId))
        {
            Lab09Controls.Kind(parameter.Id).ShouldBe(Lab09ControlKind.Slider, parameter.Id);
        }
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsPagesAndPercentUnits()
    {
        // m_x: -2..3 % by 0.05 %, page 0.5 %; stored as fractions.
        Lab09Controls.SliderPositions(Lab09.MarketMeanId).ShouldBe(101);
        Lab09Controls.NextValue(Lab09.MarketMeanId, 0.006, "ArrowUp").ShouldBe(0.0065);
        Lab09Controls.NextValue(Lab09.MarketMeanId, 0.006, "PageUp").ShouldBe(0.011);
        Lab09Controls.NextValue(Lab09.MarketMeanId, 0.006, "Home").ShouldBe(-0.02);
        Lab09Controls.NextValue(Lab09.MarketMeanId, 0.006, "End").ShouldBe(0.03);

        // s_x: 1..10 % by 0.1 %, page 1 %.
        Lab09Controls.SliderPositions(Lab09.MarketVolatilityId).ShouldBe(91);
        Lab09Controls.NextValue(Lab09.MarketVolatilityId, 0.045, "ArrowUp").ShouldBe(0.046);
        Lab09Controls.NextValue(Lab09.MarketVolatilityId, 0.045, "PageDown").ShouldBe(0.035);

        // beta: -1..3 by 0.05, page 0.25, a plain number.
        Lab09Controls.SliderPositions(Lab09.BetaId).ShouldBe(81);
        Lab09Controls.NextValue(Lab09.BetaId, 1.2, "ArrowUp").ShouldBe(1.25);
        Lab09Controls.NextValue(Lab09.BetaId, 1.2, "PageUp").ShouldBe(1.45);
        Lab09Controls.DragValue(Lab09.BetaId, 1.22).ShouldBe(1.2);
        Lab09Controls.DragValue(Lab09.BetaId, 1.23).ShouldBe(1.25);

        // alpha: -2..2 % by 0.05 %, page 0.5 %.
        Lab09Controls.SliderPositions(Lab09.AlphaId).ShouldBe(81);
        Lab09Controls.NextValue(Lab09.AlphaId, 0, "ArrowDown").ShouldBe(-0.0005);
        Lab09Controls.NextValue(Lab09.AlphaId, 0, "PageUp").ShouldBe(0.005);

        // s_eps: 0..10 % by 0.1 %, page 1 %.
        Lab09Controls.SliderPositions(Lab09.IdiosyncraticVolatilityId).ShouldBe(101);
        Lab09Controls.NextValue(Lab09.IdiosyncraticVolatilityId, 0.05, "ArrowUp").ShouldBe(0.051);
        Lab09Controls.NextValue(Lab09.IdiosyncraticVolatilityId, 0.05, "PageDown").ShouldBe(0.04);

        // R_f: 0..1 % by 0.05 %, page 0.25 %.
        Lab09Controls.SliderPositions(Lab09.RiskFreeId).ShouldBe(21);
        Lab09Controls.NextValue(Lab09.RiskFreeId, 0.0025, "ArrowUp").ShouldBe(0.003);
        Lab09Controls.NextValue(Lab09.RiskFreeId, 0.0025, "PageUp").ShouldBe(0.005);
        Lab09Controls.NextValue(Lab09.RiskFreeId, 0.0025, "End").ShouldBe(0.01);

        // The units: the returns per month in percent, beta none.
        En.Lab09.ParameterLabel(Lab09.MarketMeanId).ShouldBe("Market mean excess return mₓ (% per month)");
        En.Lab09.ParameterLabel(Lab09.MarketVolatilityId).ShouldBe("Market volatility sₓ (% per month)");
        En.Lab09.ParameterLabel(Lab09.BetaId).ShouldBe("True beta β");
        En.Lab09.ParameterLabel(Lab09.AlphaId).ShouldBe("True alpha α (% per month)");
        En.Lab09.ParameterLabel(Lab09.IdiosyncraticVolatilityId).ShouldBe("Idiosyncratic volatility s_ε (% per month)");
        En.Lab09.ParameterLabel(Lab09.RiskFreeId).ShouldBe("Risk-free rate R_f (% per month)");
        En.Lab09.ParameterLabel(Lab09.RawId).ShouldBe("Show raw returns (add R_f)");
        foreach (var id in PercentIds)
        {
            Lab09Controls.Spec(id).DisplayUnit.ShouldBe("%", id);
        }

        Lab09Controls.Spec(Lab09.BetaId).DisplayUnit.ShouldBeNull();

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab09.ParameterLabelParts(Lab09.MarketMeanId).ShouldBe(("Market mean excess return", "mₓ (% per month)"));
        En.Lab09.ParameterLabelParts(Lab09.BetaId).ShouldBe(("True beta", "β"));
        En.Lab09.ParameterLabelParts(Lab09.RiskFreeId).ShouldBe(("Risk-free rate", "R_f (% per month)"));
        En.Lab09.ParameterLabelParts(Lab09.RawId).ShouldBe(("Show raw returns (add R_f)", null));
        En.Lab09.ParameterSymbol(Lab09.IdiosyncraticVolatilityId).ShouldBe("s_ε");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.ParameterSymbol(Lab09.RawId));
    }

    [Fact]
    public void Ladder_PeriodsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab09Controls.Spec(Lab09.PeriodsId).Ladder!;
        ladder.ShouldBe([3, 6, 12, 24, 36, 60, 120, 240, 360, 600, 1_200, 2_000]);
        ladder[0].ShouldBe(Lab09.Definition.Parameter(Lab09.PeriodsId).Min);
        ladder[^1].ShouldBe(Lab09.Definition.Parameter(Lab09.PeriodsId).Max);
        Lab09Controls.SliderPositions(Lab09.PeriodsId).ShouldBe(ladder.Count);

        // The default 120, every curated size and the 600 that try-one-year names are rungs.
        foreach (var n in new double[] { 3, 12, 60, 120, 240, 600, 2_000 })
        {
            ladder.ShouldContain(n);
        }

        ladder.ShouldContain(Lab09.Definition.Parameter(Lab09.PeriodsId).Default);
        foreach (var item in Lab09.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab09.PeriodsId], item.Id);
        }

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "ArrowUp").ShouldBe(240);
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "ArrowDown").ShouldBe(60);
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "PageUp").ShouldBe(600);
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "PageDown").ShouldBe(24);
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "Home").ShouldBe(3);
        Lab09Controls.NextValue(Lab09.PeriodsId, 120, "End").ShouldBe(2_000);
    }

    [Fact]
    public void Labels_SayMonths()
    {
        // F5: the user-facing unit word is "months" everywhere.
        En.Lab09.ParameterLabel(Lab09.PeriodsId).ShouldBe("Periods n (months)");
        En.Lab09.ParameterLabelParts(Lab09.PeriodsId).ShouldBe(("Periods", "n (months)"));
        En.Lab09.ParameterSymbol(Lab09.PeriodsId).ShouldBe("n");
        En.Lab09.WorkWarning(2_000).ShouldBe("n = 2" + Nbsp + "000 months");
        En.Lab09.PeriodsProgress(60, 120).ShouldBe("60 / 120 months");
        En.Lab09.PeriodsTooltip.ShouldBe("Months simulated and the sample size n.");
        En.Lab09.ScatterOutside(3, 120).ShouldBe("3 of 120 months beyond the chart's edges");
        En.Lab09.NeedsTwoMonths.ShouldBe("Needs at least 2 months.");
        En.Lab09.NeedsThreeMonths.ShouldBe("Needs at least 3 months.");
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        // The percent controls state their ranges in percent: "−2 %" / "3 %".
        Lab09Controls.RangeLabels(Lab09.MarketMeanId).ShouldBe((NumberFormat.Plain(-2) + Nbsp + "%", "3" + Nbsp + "%"));
        Lab09Controls.RangeLabels(Lab09.MarketMeanId).Min.ShouldBe("−2" + Nbsp + "%");
        Lab09Controls.RangeLabels(Lab09.MarketVolatilityId).ShouldBe(("1" + Nbsp + "%", "10" + Nbsp + "%"));
        Lab09Controls.RangeLabels(Lab09.BetaId).ShouldBe((NumberFormat.Plain(-1), "3"));
        Lab09Controls.RangeLabels(Lab09.AlphaId).ShouldBe((NumberFormat.Plain(-2) + Nbsp + "%", "2" + Nbsp + "%"));
        Lab09Controls.RangeLabels(Lab09.IdiosyncraticVolatilityId).ShouldBe(("0" + Nbsp + "%", "10" + Nbsp + "%"));
        Lab09Controls.RangeLabels(Lab09.RiskFreeId).ShouldBe(("0" + Nbsp + "%", "1" + Nbsp + "%"));
        Lab09Controls.RangeLabels(Lab09.PeriodsId).ShouldBe(("3", NumberFormat.Plain(2_000)));

        // LAB09 has no product limit: every slider reaches its static maximum.
        Lab09Controls.SliderValue(Lab09.PeriodsId, Lab09Controls.SliderPositions(Lab09.PeriodsId) - 1).ShouldBe(2_000);
        Lab09Controls.SliderValue(Lab09.MarketMeanId, Lab09Controls.SliderPositions(Lab09.MarketMeanId) - 1).ShouldBe(0.03);
        var max = Lab09.Definition.Defaults().With(Lab09.PeriodsId, 2_000);
        Lab09.Definition.EffectiveMax(Lab09.PeriodsId, max).ShouldBe(2_000);
    }

    [Fact]
    public void PercentControls_UseDisplayScaleHundred()
    {
        foreach (var id in PercentIds)
        {
            var spec = Lab09Controls.Spec(id);
            spec.DisplayScale.ShouldBe(100, id);
            spec.DisplayUnit.ShouldBe("%", id);
        }

        // Beta, n and the view are not returns: scale 1, no unit.
        foreach (var id in new[] { Lab09.BetaId, Lab09.PeriodsId, Lab09.RawId })
        {
            Lab09Controls.Spec(id).DisplayScale.ShouldBe(1, id);
            Lab09Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
        }

        // The defaults show in percent; typed percent is stored as a fraction.
        var mx = Lab09Controls.Spec(Lab09.MarketMeanId);
        mx.DisplayText(0.006).ShouldBe("0.6" + Nbsp + "%");
        Lab09Controls.Spec(Lab09.RiskFreeId).DisplayText(0.0025).ShouldBe("0.25" + Nbsp + "%");
        mx.TryParseDisplay("0.6", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.006);
        mx.TryParseDisplay("0.6 %", out stored).ShouldBeTrue();
        stored.ShouldBe(0.006);

        // Refusals state the range in percent (the copy's *Panel*).
        mx.RangeMessage(En.Lab, En.Lab09.ParameterSymbol(Lab09.MarketMeanId), -0.02, 0.03)
            .ShouldBe("mₓ must be between −2" + Nbsp + "% and 3" + Nbsp + "%.");
        mx.NumberMessage(En.Lab, En.Lab09.ParameterSymbol(Lab09.MarketMeanId), -0.02, 0.03)
            .ShouldBe("mₓ must be a number between −2" + Nbsp + "% and 3" + Nbsp + "%.");
    }
}
