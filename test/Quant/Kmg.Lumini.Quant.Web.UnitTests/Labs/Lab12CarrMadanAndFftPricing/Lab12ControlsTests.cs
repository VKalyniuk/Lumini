using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's controls (spec Q-040, *The panel*): the spec table in definition order, the sliders' steps
// and pages in stored units, the grid size and paths ladders, the segmented choices, K* as a multiple
// with its price, and the rate and sigma in percent stored as fractions (DEC-366, spec Q-044).
public class Lab12ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = "\u00A0";

    private static readonly string[] PercentIds = [Lab12.RateId, Lab12.VolatilityId];

    [Fact]
    public void ControlSpec_EveryLab12Parameter_HasOne()
    {
        foreach (var parameter in Lab12.Definition.Parameters)
        {
            var spec = Lab12Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab12Controls.Spec(Lab12.SpotId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab12Controls.Spec(Lab12.RateId).ShouldBe(new ControlSpec(0.001, 0.01, 3, null, 100, "%"));
        Lab12Controls.Spec(Lab12.VolatilityId).ShouldBe(new ControlSpec(0.01, 0.05, 2, null, 100, "%"));
        Lab12Controls.Spec(Lab12.MaturityId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab12Controls.Spec(Lab12.GridExponentId).ShouldBe(
            new ControlSpec(1, 3, 0, Lab12Controls.GridExponentLadder, DisplayLadder: Lab12Controls.GridSizeLadder));
        Lab12Controls.Spec(Lab12.FrequencyStepId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab12Controls.Spec(Lab12.DampingId).ShouldBe(new ControlSpec(0.1, 0.5, 1, null));
        Lab12Controls.Spec(Lab12.QuadratureId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab12Controls.Spec(Lab12.InterpolationId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab12Controls.Spec(Lab12.PathsId).ShouldBe(new ControlSpec(1, 3, 0, Lab12Controls.PathsLadder));
        Lab12Controls.Spec(Lab12.IntegrandStrikeId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Should.Throw<ArgumentException>(() => Lab12Controls.Spec("s"));

        // The panel shows every parameter, in definition order.
        Lab12Controls.PanelParameterIds.ShouldBe(Lab12.Definition.Parameters.Select(p => p.Id));
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsPagesAndUnits()
    {
        // S0: 10..300 by 1, page 10.
        Lab12Controls.SliderPositions(Lab12.SpotId).ShouldBe(291);
        Lab12Controls.NextValue(Lab12.SpotId, 100, "ArrowUp").ShouldBe(101);
        Lab12Controls.NextValue(Lab12.SpotId, 100, "PageDown").ShouldBe(90);

        // r: -2..10 % by 0.1 %, page 1 %; sigma: 0..100 % by 1 %, page 5 %.
        Lab12Controls.SliderPositions(Lab12.RateId).ShouldBe(121);
        Lab12Controls.NextValue(Lab12.RateId, 0.03, "ArrowUp").ShouldBe(0.031);
        Lab12Controls.NextValue(Lab12.RateId, 0.03, "PageDown").ShouldBe(0.02);
        Lab12Controls.SliderPositions(Lab12.VolatilityId).ShouldBe(101);
        Lab12Controls.NextValue(Lab12.VolatilityId, 0.2, "ArrowUp").ShouldBe(0.21);
        Lab12Controls.NextValue(Lab12.VolatilityId, 0.2, "PageUp").ShouldBe(0.25);

        // T: 0.05..3 years by 0.05, page 0.25.
        Lab12Controls.SliderPositions(Lab12.MaturityId).ShouldBe(60);
        Lab12Controls.NextValue(Lab12.MaturityId, 1, "ArrowDown").ShouldBe(0.95);
        Lab12Controls.NextValue(Lab12.MaturityId, 1, "PageUp").ShouldBe(1.25);
        Lab12Controls.NextValue(Lab12.MaturityId, 1, "Home").ShouldBe(0.05);
        Lab12Controls.DragValue(Lab12.MaturityId, 0.52).ShouldBe(0.5);

        // eta: 0.01..1 by 0.01, page 0.1; a: 0.1..5 by 0.1, page 0.5.
        Lab12Controls.SliderPositions(Lab12.FrequencyStepId).ShouldBe(100);
        Lab12Controls.NextValue(Lab12.FrequencyStepId, 0.25, "ArrowUp").ShouldBe(0.26);
        Lab12Controls.NextValue(Lab12.FrequencyStepId, 0.25, "PageUp").ShouldBe(0.35);
        Lab12Controls.SliderPositions(Lab12.DampingId).ShouldBe(50);
        Lab12Controls.NextValue(Lab12.DampingId, 1.5, "ArrowDown").ShouldBe(1.4);
        Lab12Controls.NextValue(Lab12.DampingId, 1.5, "PageDown").ShouldBe(1);

        // The labels and their units: percent on r and sigma, years on T, none elsewhere.
        Lab12.Definition.Parameters.Select(p => En.Lab12.ParameterLabel(p.Id)).ShouldBe(
        [
            "Spot S₀", "Rate r (%)", "Volatility σ (%)", "Maturity T (years)", "Grid size N", "Frequency step η",
            "Damping a", "Quadrature", "Interpolation", "Monte Carlo paths", "Strike for the integrand K* (× S₀)",
        ]);
        foreach (var id in Lab12Controls.PanelParameterIds.Except(PercentIds))
        {
            Lab12Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
        }

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab12.ParameterLabelParts(Lab12.RateId).ShouldBe(("Rate", "r (%)"));
        En.Lab12.ParameterLabelParts(Lab12.MaturityId).ShouldBe(("Maturity", "T (years)"));
        En.Lab12.ParameterLabelParts(Lab12.GridExponentId).ShouldBe(("Grid size", "N"));
        En.Lab12.ParameterLabelParts(Lab12.IntegrandStrikeId).ShouldBe(("Strike for the integrand", "K* (× S₀)"));
        En.Lab12.ParameterLabelParts(Lab12.PathsId).ShouldBe(("Monte Carlo paths", null));
        En.Lab12.ParameterLabelParts(Lab12.QuadratureId).ShouldBe(("Quadrature", null));

        // No constraint and no product limit: every slider reaches its static maximum.
        foreach (var id in Lab12Controls.PanelParameterIds.Where(id => Lab12Controls.Kind(id) == Lab12ControlKind.Slider))
        {
            var max = Lab12.Definition.Parameter(id).Max;
            Lab12Controls.SliderValue(id, Lab12Controls.SliderPositions(id) - 1).ShouldBe(max, 1e-12, id);
        }
    }

    [Fact]
    public void Ladder_GridSizeIsPowersOfTwoFrom64To65536()
    {
        Lab12Controls.GridSizeLadder.ShouldBe([64, 128, 256, 512, 1_024, 2_048, 4_096, 8_192, 16_384, 32_768, 65_536]);
        var exponents = Lab12Controls.Spec(Lab12.GridExponentId).Ladder!;
        exponents.ShouldBe([6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16]);
        exponents[0].ShouldBe(Lab12.Definition.Parameter(Lab12.GridExponentId).Min);
        exponents[^1].ShouldBe(Lab12.Definition.Parameter(Lab12.GridExponentId).Max);
        Lab12Controls.SliderPositions(Lab12.GridExponentId).ShouldBe(11);

        // Slider position i stores n = 6 + i and shows N = 2^n, the grid the engine builds.
        for (var i = 0; i < exponents.Count; i++)
        {
            var n = Lab12Controls.SliderValue(Lab12.GridExponentId, i);
            n.ShouldBe(6 + i);
            Lab12Controls.GridSize((int)n).ShouldBe((int)Lab12Controls.GridSizeLadder[i]);
        }

        Lab12Controls.GridSize(12).ShouldBe(Lab12Parameters.From(Lab12.Definition.Defaults()).GridSize);

        // An arrow moves one rung (N doubles), a Page key three; Home and End are the static ends.
        Lab12Controls.NextValue(Lab12.GridExponentId, 12, "ArrowUp").ShouldBe(13);
        Lab12Controls.NextValue(Lab12.GridExponentId, 12, "PageUp").ShouldBe(15);
        Lab12Controls.NextValue(Lab12.GridExponentId, 12, "PageDown").ShouldBe(9);
        Lab12Controls.NextValue(Lab12.GridExponentId, 12, "Home").ShouldBe(6);
        Lab12Controls.NextValue(Lab12.GridExponentId, 12, "End").ShouldBe(16);

        // The grid warning names N.
        En.Lab12.GridWarning(65_536).ShouldBe("N = 65" + Nbsp + "536 grid points");
    }

    [Fact]
    public void GridSize_ShowsAndReadsNNeverTheExponent()
    {
        // DEC-376: the field, the range labels and aria-valuetext show N grouped; the link keeps n.
        var spec = Lab12Controls.Spec(Lab12.GridExponentId);
        Lab12Controls.RangeLabels(Lab12.GridExponentId).ShouldBe(("64", NumberFormat.Plain(65_536)));
        NumberFormat.Plain(65_536).ShouldBe("65 536");
        spec.DisplayText(12).ShouldBe(NumberFormat.Plain(4_096));
        spec.ToDisplay(6).ShouldBe(64);
        spec.ToDisplay(16).ShouldBe(65_536);

        // Typed text is N, stored as n = log2 N; a value no rung shows does not parse.
        spec.TryParseDisplay("4096", out var n).ShouldBeTrue();
        n.ShouldBe(12);
        spec.TryParseDisplay("65 536", out n).ShouldBeTrue();
        n.ShouldBe(16);
        spec.TryParseDisplay("12", out _).ShouldBeFalse();
        spec.TryParseDisplay("4000", out _).ShouldBeFalse();
        spec.TryParseDisplay("131072", out _).ShouldBeFalse();
        spec.TryParseDisplay("32", out _).ShouldBeFalse();
    }

    [Fact]
    public void Ladder_PathsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab12Controls.Spec(Lab12.PathsId).Ladder!;
        ladder.ShouldBe([1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000, 200_000]);
        ladder[0].ShouldBe(Lab12.Definition.Parameter(Lab12.PathsId).Min);
        ladder[^1].ShouldBe(Lab12.Definition.Parameter(Lab12.PathsId).Max);
        Lab12Controls.SliderPositions(Lab12.PathsId).ShouldBe(ladder.Count);

        // The default 50 000, the work level and every curated size (1 000 in try-few-paths) are rungs.
        ladder.ShouldContain(Lab12.Definition.Parameter(Lab12.PathsId).Default);
        ladder.ShouldContain(Lab12.WorkWarningLevel);
        foreach (var item in Lab12.Definition.TryThis.Where(t => t.Values.ContainsKey(Lab12.PathsId)))
        {
            ladder.ShouldContain(item.Values[Lab12.PathsId], item.Id);
        }

        ladder.ShouldContain(1_000);
        ladder.ShouldContain(50_000);
        ladder.ShouldContain(200_000);

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab12Controls.NextValue(Lab12.PathsId, 50_000, "ArrowUp").ShouldBe(100_000);
        Lab12Controls.NextValue(Lab12.PathsId, 50_000, "ArrowDown").ShouldBe(20_000);
        Lab12Controls.NextValue(Lab12.PathsId, 50_000, "PageDown").ShouldBe(5_000);
        Lab12Controls.NextValue(Lab12.PathsId, 50_000, "PageUp").ShouldBe(200_000);
        Lab12Controls.NextValue(Lab12.PathsId, 50_000, "Home").ShouldBe(1_000);
        Lab12Controls.RangeLabels(Lab12.PathsId).ShouldBe((NumberFormat.Plain(1_000), NumberFormat.Plain(200_000)));

        // The work warning names the paths.
        En.Lab12.WorkWarning(200_000).ShouldBe("200" + Nbsp + "000 Monte Carlo paths");
    }

    [Fact]
    public void QuadratureAndInterpolation_AreSegmented()
    {
        Lab12Controls.Kind(Lab12.QuadratureId).ShouldBe(Lab12ControlKind.Segmented);
        Lab12Controls.Kind(Lab12.InterpolationId).ShouldBe(Lab12ControlKind.Segmented);
        Lab12Controls.PanelParameterIds.Where(id => Lab12Controls.Kind(id) == Lab12ControlKind.Segmented)
            .ShouldBe([Lab12.QuadratureId, Lab12.InterpolationId]);
        Lab12.Definition.Parameter(Lab12.QuadratureId).Kind.ShouldBe(ParameterKind.Choice);

        // The options, in choice order: Simpson / Trapezoid, Cubic / Linear.
        Enum.GetValues<Lab12Quadrature>().Select(En.Lab12.QuadratureLabel).ShouldBe(["Simpson", "Trapezoid"]);
        Enum.GetValues<Lab12Interpolation>().Select(En.Lab12.InterpolationLabel).ShouldBe(["Cubic", "Linear"]);
        En.Lab12.QuadratureLabel((Lab12Quadrature)Lab12.Simpson).ShouldBe("Simpson");
        En.Lab12.InterpolationLabel((Lab12Interpolation)Lab12.Linear).ShouldBe("Linear");
        Lab12Controls.NextChoice(0, 2, "ArrowRight").ShouldBe(1);
    }

    [Fact]
    public void IntegrandStrike_ShowsMultipleAndPrice()
    {
        // K*: 0.50..2.00 by 0.01, page 0.1, shown and typed as the multiple of S0 it is stored as.
        var spec = Lab12Controls.Spec(Lab12.IntegrandStrikeId);
        spec.DisplayScale.ShouldBe(1);
        spec.DisplayUnit.ShouldBeNull();
        spec.Decimals.ShouldBe(2);
        Lab12Controls.SliderPositions(Lab12.IntegrandStrikeId).ShouldBe(151);
        Lab12Controls.NextValue(Lab12.IntegrandStrikeId, 1, "ArrowUp").ShouldBe(1.01);
        Lab12Controls.NextValue(Lab12.IntegrandStrikeId, 1, "PageUp").ShouldBe(1.1);
        Lab12Controls.RangeLabels(Lab12.IntegrandStrikeId).ShouldBe(("0.5", "2"));
        spec.TryParseDisplay("1.37", out var stored).ShouldBeTrue();
        stored.ShouldBe(1.37);

        // The price beside it: K = multiple x S0, with no float noise.
        var parameters = Lab12Parameters.From(Lab12.Definition.Defaults()
            .With(Lab12.IntegrandStrikeId, 1.37)
            .With(Lab12.SpotId, 100));
        En.Lab12.IntegrandStrike(parameters).ShouldBe(137);
        En.Lab12.IntegrandStrikePrice(En.Lab12.IntegrandStrike(parameters)).ShouldBe("= 137");
        En.Lab12.IntegrandStrikePrice(En.Lab12.IntegrandStrike(parameters with { Spot = 150 }))
            .ShouldBe("= 205.5");
    }

    [Fact]
    public void RateAndVolatility_ShowPercentAndStoreFractions()
    {
        foreach (var id in PercentIds)
        {
            var spec = Lab12Controls.Spec(id);
            spec.DisplayScale.ShouldBe(100, id);
            spec.DisplayUnit.ShouldBe("%", id);
        }

        foreach (var id in Lab12Controls.PanelParameterIds.Except(PercentIds))
        {
            Lab12Controls.Spec(id).DisplayScale.ShouldBe(1, id);
        }

        // The link carries rate=0.031, the field shows 3.1 %; typed percent is stored as a fraction.
        var rate = Lab12Controls.Spec(Lab12.RateId);
        rate.DisplayText(0.031).ShouldBe("3.1" + Nbsp + "%");
        rate.TryParseDisplay("3.1", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.031);
        rate.TryParseDisplay("3.1 %", out stored).ShouldBeTrue();
        stored.ShouldBe(0.031);
        var sigma = Lab12Controls.Spec(Lab12.VolatilityId);
        sigma.DisplayText(0.2).ShouldBe("20" + Nbsp + "%");
        sigma.TryParseDisplay("60", out stored).ShouldBeTrue();
        stored.ShouldBe(0.6);

        // The static ranges and the refusals are in percent.
        Lab12Controls.RangeLabels(Lab12.RateId).ShouldBe(("−2" + Nbsp + "%", "10" + Nbsp + "%"));
        Lab12Controls.RangeLabels(Lab12.VolatilityId).ShouldBe(("0" + Nbsp + "%", "100" + Nbsp + "%"));
        rate.RangeMessage(En.Lab, En.Lab12.ParameterSymbol(Lab12.RateId), -0.02, 0.10)
            .ShouldBe("r must be between −2" + Nbsp + "% and 10" + Nbsp + "%.");
    }
}
