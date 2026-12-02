using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's controls on the Smile tab (spec Q-069, *The panel*, the copy's *Panel*): a spec for each of
// the eight model parameters in definition order, the decided steps in stored units, the rate in
// percent stored as a fraction (Q-044, DEC-396), the variances unscaled with their approximate
// volatility beside them (rule 6), the Paths tab's controls rendered only on Paths (spec Q-070,
// rule 4), and their labels (DEC-564).
public class Lab15ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    private static readonly string[] ModelIds =
    [
        Lab15.SpotId, Lab15.RateId, Lab15.InitialVarianceId, Lab15.LongRunVarianceId, Lab15.MeanReversionId,
        Lab15.VolOfVolId, Lab15.CorrelationId, Lab15.MaturityId,
    ];

    private static readonly string[] PathsIds = [Lab15.TabId, Lab15.CheckMoneynessId, Lab15.PathsId, Lab15.StepsId];

    [Fact]
    public void ControlSpec_EveryLab15ModelParameter_HasOne()
    {
        foreach (var id in ModelIds)
        {
            var spec = Lab15Controls.Spec(id);
            spec.Step.ShouldBeGreaterThan(0, id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, id);
            spec.Ladder.ShouldBeNull(id);
        }

        Lab15Controls.Spec(Lab15.SpotId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab15Controls.Spec(Lab15.RateId).ShouldBe(new ControlSpec(0.001, 0.01, 3, null, 100, "%"));
        Lab15Controls.Spec(Lab15.InitialVarianceId).ShouldBe(new ControlSpec(0.0025, 0.025, 4, null));
        Lab15Controls.Spec(Lab15.LongRunVarianceId).ShouldBe(new ControlSpec(0.0025, 0.025, 4, null));
        Lab15Controls.Spec(Lab15.MeanReversionId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab15Controls.Spec(Lab15.VolOfVolId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab15Controls.Spec(Lab15.CorrelationId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab15Controls.Spec(Lab15.MaturityId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Should.Throw<ArgumentException>(() => Lab15Controls.Spec("s"));

        // The panel shows the model parameters, in definition order.
        Lab15Controls.PanelParameterIds.ShouldBe(ModelIds);
        Lab15Controls.PanelParameterIds.ShouldBe(
            Lab15.Definition.Parameters.Select(p => p.Id).Where(id => ModelIds.Contains(id)));
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsAndUnits()
    {
        // S0: 10..300 by 1.
        Lab15Controls.SliderPositions(Lab15.SpotId).ShouldBe(291);
        Lab15Controls.NextValue(Lab15.SpotId, 100, "ArrowUp").ShouldBe(101);

        // r: -2..10 % by 0.1 %.
        Lab15Controls.SliderPositions(Lab15.RateId).ShouldBe(121);
        Lab15Controls.NextValue(Lab15.RateId, 0.03, "ArrowUp").ShouldBe(0.031);

        // v0 and theta: 0.0025..0.25 by 0.0025.
        foreach (var id in Lab15Controls.VarianceParameterIds)
        {
            Lab15Controls.SliderPositions(id).ShouldBe(100, id);
            Lab15Controls.NextValue(id, 0.04, "ArrowUp").ShouldBe(0.0425, id);
            Lab15Controls.NextValue(id, 0.04, "ArrowDown").ShouldBe(0.0375, id);
        }

        // kappa: 0.1..10 by 0.1; xi: 0.01..1.5 by 0.01; rho: -0.95..0.95 by 0.05; T: 0.1..3 by 0.05.
        Lab15Controls.SliderPositions(Lab15.MeanReversionId).ShouldBe(100);
        Lab15Controls.NextValue(Lab15.MeanReversionId, 2, "ArrowUp").ShouldBe(2.1);
        Lab15Controls.SliderPositions(Lab15.VolOfVolId).ShouldBe(150);
        Lab15Controls.NextValue(Lab15.VolOfVolId, 0.3, "ArrowDown").ShouldBe(0.29);
        Lab15Controls.SliderPositions(Lab15.CorrelationId).ShouldBe(39);
        Lab15Controls.NextValue(Lab15.CorrelationId, -0.7, "ArrowUp").ShouldBe(-0.65);
        Lab15Controls.SliderPositions(Lab15.MaturityId).ShouldBe(59);
        Lab15Controls.NextValue(Lab15.MaturityId, 1, "ArrowDown").ShouldBe(0.95);
        Lab15Controls.NextValue(Lab15.MaturityId, 1, "Home").ShouldBe(0.1);

        // The labels: the unit % on r only, every other slider unitless.
        ModelIds.Select(id => En.Lab15.ParameterLabel(id)).ShouldBe(
        [
            "Spot S₀", "Rate r", "Initial variance v₀", "Long-run variance θ", "Mean reversion κ", "Vol of vol ξ",
            "Correlation ρ", "Longest maturity T",
        ]);
        foreach (var id in ModelIds.Where(id => id != Lab15.RateId))
        {
            Lab15Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
            Lab15Controls.Spec(id).DisplayScale.ShouldBe(1, id);
        }

        // The label splits before its symbol, so the symbol keeps its case.
        foreach (var id in ModelIds)
        {
            var (name, symbol) = En.Lab15.ParameterLabelParts(id);
            symbol.ShouldBe(En.Lab15.ParameterSymbol(id), id);
            (name + " " + symbol).ShouldBe(En.Lab15.ParameterLabel(id), id);
        }

        // No constraint and no product limit: every slider reaches its static maximum.
        foreach (var id in ModelIds)
        {
            var max = Lab15.Definition.Parameter(id).Max;
            Lab15Controls.SliderValue(id, Lab15Controls.SliderPositions(id) - 1).ShouldBe(max, 1e-12, id);
        }
    }

    [Fact]
    public void Rate_ShowsPercentAndStoresFraction()
    {
        var rate = Lab15Controls.Spec(Lab15.RateId);
        rate.DisplayScale.ShouldBe(100);
        rate.DisplayUnit.ShouldBe("%");

        // The link carries rate=0.031, the field shows 3.1 %; typed percent is stored as a fraction.
        rate.DisplayText(0.031).ShouldBe("3.1" + Nbsp + "%");
        rate.TryParseDisplay("3.1", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.031);
        rate.TryParseDisplay("−1.5 %", out stored).ShouldBeTrue();
        stored.ShouldBe(-0.015);

        // The static range and the refusal are in percent.
        Lab15Controls.RangeLabels(Lab15.RateId).ShouldBe(("−2" + Nbsp + "%", "10" + Nbsp + "%"));
        rate.RangeMessage(En.Lab, En.Lab15.ParameterSymbol(Lab15.RateId), -0.02, 0.10)
            .ShouldBe("r must be between −2" + Nbsp + "% and 10" + Nbsp + "%.");
    }

    [Fact]
    public void VarianceFields_ShowVarianceAndApproximateVolatility()
    {
        Lab15Controls.VarianceParameterIds.ShouldBe([Lab15.InitialVarianceId, Lab15.LongRunVarianceId]);
        foreach (var id in Lab15Controls.VarianceParameterIds)
        {
            // The field shows and reads the variance itself: no scale, no unit, four decimals.
            var spec = Lab15Controls.Spec(id);
            spec.DisplayScale.ShouldBe(1, id);
            spec.DisplayUnit.ShouldBeNull(id);
            spec.Decimals.ShouldBe(4, id);
            spec.DisplayText(0.04).ShouldBe("0.04", id);
            spec.DisplayText(0.0225).ShouldBe("0.0225", id);
            spec.TryParseDisplay("0.09", out var stored).ShouldBeTrue(id);
            stored.ShouldBe(0.09, id);
            Lab15Controls.RangeLabels(id).ShouldBe(("0.0025", "0.25"), id);
        }

        // Beside it, the approximate volatility the variance stands for.
        En.Lab15.ApproximateVolatility(0.04).ShouldBe("≈ 20.0 % vol");
        En.Lab15.ApproximateVolatility(0.09).ShouldBe("≈ 30.0 % vol");
        En.Lab15.ApproximateVolatility(0.0025).ShouldBe("≈ 5.0 % vol");
    }

    // Spec Q-070, rule 4: the shared parameters above the tabs on both; K/S0, the paths and the
    // steps below them on Paths only; the tab is the tab strip, never a panel control.
    [Fact]
    public void PathsControls_RenderOnlyOnPaths()
    {
        foreach (var id in PathsIds)
        {
            Lab15Controls.PanelParameterIds.ShouldNotContain(id);
        }

        Lab15Controls.TabParameterIds(Lab15Tab.Smile).ShouldBeEmpty();
        Lab15Controls.TabParameterIds(Lab15Tab.Paths).ShouldBe([Lab15.CheckMoneynessId, Lab15.PathsId, Lab15.StepsId]);
        Lab15Controls.TabParameterIds(Lab15Tab.Paths).ShouldNotContain(Lab15.TabId);

        // The shared section is the eight model sliders; with the Paths section and the tab strip
        // every parameter has its control.
        Lab15Controls.PanelParameterIds.Count.ShouldBe(8);
        (Lab15Controls.PanelParameterIds.Count + Lab15Controls.TabParameterIds(Lab15Tab.Paths).Count + 1)
            .ShouldBe(Lab15.Definition.Parameters.Count);
    }

    // Spec Q-070, *The panel and readouts*: K/S0 0.50..2.00 by 0.01, shown as the multiple it is
    // stored as, with the strike K = K/S0 x S0 beside it (as LAB12's K*).
    [Fact]
    public void KStar_ShowsMultipleAndStrike()
    {
        var spec = Lab15Controls.Spec(Lab15.CheckMoneynessId);
        spec.ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab15Controls.SliderPositions(Lab15.CheckMoneynessId).ShouldBe(151);
        Lab15Controls.NextValue(Lab15.CheckMoneynessId, 1, "ArrowUp").ShouldBe(1.01);
        Lab15Controls.NextValue(Lab15.CheckMoneynessId, 1, "PageDown").ShouldBe(0.9);
        Lab15Controls.RangeLabels(Lab15.CheckMoneynessId).ShouldBe(("0.5", "2"));
        spec.DisplayText(1.37).ShouldBe("1.37");
        Lab15Controls.PathsParameterIds.ShouldBe([Lab15.CheckMoneynessId, Lab15.PathsId, Lab15.StepsId]);

        var parameters = Lab15Parameters.From(Lab15.Definition.Defaults()) with { CheckMoneyness = 1.37, Spot = 100 };
        En.Lab15.CheckStrike(parameters).ShouldBe(137);
        En.Lab15.CheckStrikePrice(En.Lab15.CheckStrike(parameters)).ShouldBe("K = 137");
        En.Lab15.CheckStrikePrice(En.Lab15.CheckStrike(parameters with { CheckMoneyness = 0.5, Spot = 25 })).ShouldBe("K = 12.5");
    }

    // The paths ladder: 100..20 000 on the 1-2-5 ladder; the default (DEC-581) and the curated sizes are rungs.
    [Fact]
    public void Ladder_PathsHoldsDefaultAndCuratedValues()
    {
        Lab15Controls.Spec(Lab15.PathsId).ShouldBe(new ControlSpec(1, 3, 0, Lab15Controls.PathsLadder));
        Lab15Controls.PathsLadder.ShouldBe([100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000]);
        Lab15Controls.PathsLadder[0].ShouldBe(Lab15.Definition.Parameter(Lab15.PathsId).Min);
        Lab15Controls.PathsLadder[^1].ShouldBe(Lab15.Definition.Parameter(Lab15.PathsId).Max);

        // The minimum 100 (the default at the measured level), the default and the maximum are rungs.
        Lab15Controls.PathsLadder.ShouldContain(100);
        Lab15Controls.PathsLadder.ShouldContain(Lab15.Definition.Parameter(Lab15.PathsId).Default);
        Lab15Controls.PathsLadder.ShouldContain(20_000);
        foreach (var item in Lab15.Definition.TryThis)
        {
            Lab15Controls.PathsLadder.ShouldContain(item.Values[Lab15.PathsId], item.Id);
        }

        Lab15Controls.SliderPositions(Lab15.PathsId).ShouldBe(8);
        Lab15Controls.NextValue(Lab15.PathsId, 500, "ArrowUp").ShouldBe(1_000);
        Lab15Controls.NextValue(Lab15.PathsId, 100, "PageUp").ShouldBe(1_000);
        Lab15Controls.NextValue(Lab15.PathsId, 2_000, "End").ShouldBe(20_000);
    }

    // The steps ladder: 12, 52, 126, 252, 504, each with its rung name beside the value (DEC-585).
    [Fact]
    public void Ladder_StepsIsTwelveToFiveHundredFourWithNamedRungs()
    {
        Lab15Controls.Spec(Lab15.StepsId).ShouldBe(new ControlSpec(1, 3, 0, Lab15Controls.StepsLadder));
        Lab15Controls.StepsLadder.ShouldBe([12, 52, 126, 252, 504]);
        Lab15Controls.StepsLadder[0].ShouldBe(Lab15.Definition.Parameter(Lab15.StepsId).Min);
        Lab15Controls.StepsLadder[^1].ShouldBe(Lab15.Definition.Parameter(Lab15.StepsId).Max);
        Lab15Controls.StepsLadder.ShouldContain(Lab15.Definition.Parameter(Lab15.StepsId).Default);

        Lab15Controls.StepsLadder.Select(rung => En.Lab15.StepsRungName((int)rung)).ShouldBe(
            ["12 · monthly", "52 · weekly", "126 · every 2 days", "252 · daily", "504 · twice daily"]);
        Lab15Controls.SliderPositions(Lab15.StepsId).ShouldBe(5);
        Lab15Controls.NextValue(Lab15.StepsId, 252, "ArrowUp").ShouldBe(504);
        Lab15Controls.NextValue(Lab15.StepsId, 252, "ArrowDown").ShouldBe(126);
    }

    // DEC-585: an off-rung steps value within 12..504 is a valid link value, kept as it is, a bare
    // number without a rung name; a key moves to the next rung that way.
    [Fact]
    public void Steps_OffLadderValue_KeptWithoutRungName()
    {
        var link = Kmg.Lumini.Quant.LabEngine.Links.LabLink.Parse(Lab15.Definition, "tab=paths&steps=100");
        link.RejectedKeys.ShouldBeEmpty();
        link.Values[Lab15.StepsId].ShouldBe(100);

        En.Lab15.StepsRungName(100).ShouldBeNull();
        Lab15Controls.Spec(Lab15.StepsId).DisplayText(100).ShouldBe("100");
        Lab15Controls.NextValue(Lab15.StepsId, 100, "ArrowUp").ShouldBe(126);
        Lab15Controls.NextValue(Lab15.StepsId, 100, "ArrowDown").ShouldBe(52);
    }

    [Fact]
    public void NonRenderedParameters_HaveLabels()
    {
        PathsIds.Select(id => En.Lab15.ParameterLabel(id)).ShouldBe(
            ["Tab", "Check strike K/S₀", "Monte Carlo paths", "Steps per year"]);

        // "Check strike K/S₀" keeps its symbol's case; the others have no symbol.
        En.Lab15.ParameterLabelParts(Lab15.CheckMoneynessId).ShouldBe(("Check strike", "K/S₀"));
        En.Lab15.ParameterLabelParts(Lab15.TabId).ShouldBe(("Tab", (string?)null));
        En.Lab15.ParameterLabelParts(Lab15.PathsId).ShouldBe(("Monte Carlo paths", (string?)null));
        En.Lab15.ParameterLabelParts(Lab15.StepsId).ShouldBe(("Steps per year", (string?)null));

        // Every parameter has a label.
        foreach (var parameter in Lab15.Definition.Parameters)
        {
            En.Lab15.ParameterLabel(parameter.Id).ShouldNotBeNullOrWhiteSpace(parameter.Id);
        }
    }
}
