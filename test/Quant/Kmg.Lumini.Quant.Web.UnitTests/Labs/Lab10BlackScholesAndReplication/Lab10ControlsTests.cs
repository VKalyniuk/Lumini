using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's controls (spec Q-035, *The panel*; DEC-303): the spec table, the sliders' steps and pages
// in stored units, the percent display of r, sigma and mu (spec Q-044), the paths ladder, the
// shared and tab sections, the tab section's heading and the line under mu; the Hedging section
// (spec Q-036, *The panel*).
public class Lab10ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    private static readonly string[] PercentIds = [Lab10.RateId, Lab10.VolatilityId, Lab10.DriftId];

    [Fact]
    public void ControlSpec_SharedAndTabParameters_HaveOneEach()
    {
        var panelIds = Lab10Controls.SharedParameterIds.Concat(Lab10Controls.TabParameterIds(Lab10Tab.MonteCarlo)).ToList();
        foreach (var id in panelIds)
        {
            var spec = Lab10Controls.Spec(id);
            spec.Step.ShouldBeGreaterThan(0, id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, id);
        }

        Lab10Controls.Spec(Lab10.TypeId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab10Controls.Spec(Lab10.SpotId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab10Controls.Spec(Lab10.StrikeId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab10Controls.Spec(Lab10.MaturityId).ShouldBe(new ControlSpec(0.01, 0.25, 2, null));
        Lab10Controls.Spec(Lab10.RateId).ShouldBe(new ControlSpec(0.001, 0.01, 3, null, 100, "%"));
        Lab10Controls.Spec(Lab10.VolatilityId).ShouldBe(new ControlSpec(0.01, 0.05, 2, null, 100, "%"));
        Lab10Controls.Spec(Lab10.DriftId).ShouldBe(new ControlSpec(0.01, 0.05, 2, null, 100, "%"));
        Lab10Controls.Spec(Lab10.PathsId).ShouldBe(new ControlSpec(1, 3, 0, Lab10Controls.PathsLadder));
        Lab10Controls.Spec(Lab10.MeasureId).ShouldBe(new ControlSpec(1, 1, 0, null));

        // The tab strip is not a panel control.
        Should.Throw<ArgumentException>(() => Lab10Controls.Spec(Lab10.TabId));
        Should.Throw<ArgumentException>(() => Lab10Controls.Spec("p"));

        // The option and the measure are segmented controls; every number is a slider.
        Lab10Controls.Kind(Lab10.TypeId).ShouldBe(Lab10ControlKind.Segmented);
        Lab10Controls.Kind(Lab10.MeasureId).ShouldBe(Lab10ControlKind.Segmented);
        foreach (var id in panelIds.Where(id => id is not (Lab10.TypeId or Lab10.MeasureId)))
        {
            Lab10Controls.Kind(id).ShouldBe(Lab10ControlKind.Slider, id);
        }

        Should.Throw<ArgumentException>(() => Lab10Controls.Kind(Lab10.TabId));

        // Every parameter is in at most one section, and the sections hold no duplicate.
        panelIds.ShouldBeUnique();
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsPagesAndUnits()
    {
        // S0 and K: 10..300 by 1, page 10.
        foreach (var id in new[] { Lab10.SpotId, Lab10.StrikeId })
        {
            Lab10Controls.SliderPositions(id).ShouldBe(291, id);
            Lab10Controls.NextValue(id, 100, "ArrowUp").ShouldBe(101, id);
            Lab10Controls.NextValue(id, 100, "PageDown").ShouldBe(90, id);
            Lab10Controls.NextValue(id, 100, "Home").ShouldBe(10, id);
            Lab10Controls.NextValue(id, 100, "End").ShouldBe(300, id);
        }

        // T: 0..3 years by 0.01, page 0.25.
        Lab10Controls.SliderPositions(Lab10.MaturityId).ShouldBe(301);
        Lab10Controls.NextValue(Lab10.MaturityId, 1, "ArrowDown").ShouldBe(0.99);
        Lab10Controls.NextValue(Lab10.MaturityId, 1, "PageUp").ShouldBe(1.25);
        Lab10Controls.DragValue(Lab10.MaturityId, 0.052).ShouldBe(0.05);

        // r: -2..10 % by 0.1 %, page 1 %; stored as fractions.
        Lab10Controls.SliderPositions(Lab10.RateId).ShouldBe(121);
        Lab10Controls.NextValue(Lab10.RateId, 0.03, "ArrowUp").ShouldBe(0.031);
        Lab10Controls.NextValue(Lab10.RateId, 0.03, "PageDown").ShouldBe(0.02);
        Lab10Controls.NextValue(Lab10.RateId, 0.03, "Home").ShouldBe(-0.02);
        Lab10Controls.NextValue(Lab10.RateId, 0.03, "End").ShouldBe(0.10);

        // sigma: 0..100 % by 1 %, page 5 %.
        Lab10Controls.SliderPositions(Lab10.VolatilityId).ShouldBe(101);
        Lab10Controls.NextValue(Lab10.VolatilityId, 0.2, "ArrowUp").ShouldBe(0.21);
        Lab10Controls.NextValue(Lab10.VolatilityId, 0.2, "PageUp").ShouldBe(0.25);

        // mu: -20..30 % by 1 %, page 5 %.
        Lab10Controls.SliderPositions(Lab10.DriftId).ShouldBe(51);
        Lab10Controls.NextValue(Lab10.DriftId, 0.08, "ArrowDown").ShouldBe(0.07);
        Lab10Controls.NextValue(Lab10.DriftId, 0.08, "PageDown").ShouldBe(0.03);

        // The units: years on T, percent on the rate and the volatilities, none on prices.
        En.Lab10.ParameterLabel(Lab10.TypeId).ShouldBe("Option");
        En.Lab10.ParameterLabel(Lab10.SpotId).ShouldBe("Spot S₀");
        En.Lab10.ParameterLabel(Lab10.StrikeId).ShouldBe("Strike K");
        En.Lab10.ParameterLabel(Lab10.MaturityId).ShouldBe("Maturity T (years)");
        En.Lab10.ParameterLabel(Lab10.RateId).ShouldBe("Rate r (%)");
        En.Lab10.ParameterLabel(Lab10.VolatilityId).ShouldBe("Volatility σ (%)");
        En.Lab10.ParameterLabel(Lab10.DriftId).ShouldBe("Expected return μ (%)");
        En.Lab10.ParameterLabel(Lab10.PathsId).ShouldBe("Paths N");
        En.Lab10.ParameterLabel(Lab10.MeasureId).ShouldBe("Measure");
        foreach (var id in PercentIds)
        {
            Lab10Controls.Spec(id).DisplayUnit.ShouldBe("%", id);
        }

        Lab10Controls.Spec(Lab10.MaturityId).DisplayUnit.ShouldBeNull();
        Lab10Controls.Spec(Lab10.SpotId).DisplayUnit.ShouldBeNull();

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab10.ParameterLabelParts(Lab10.SpotId).ShouldBe(("Spot", "S₀"));
        En.Lab10.ParameterLabelParts(Lab10.RateId).ShouldBe(("Rate", "r (%)"));
        En.Lab10.ParameterLabelParts(Lab10.DriftId).ShouldBe(("Expected return", "μ (%)"));
        En.Lab10.ParameterLabelParts(Lab10.MaturityId).ShouldBe(("Maturity", "T (years)"));
        En.Lab10.ParameterLabelParts(Lab10.TypeId).ShouldBe(("Option", null));
        En.Lab10.ParameterLabelParts(Lab10.MeasureId).ShouldBe(("Measure", null));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.ParameterSymbol(Lab10.MeasureId));

        // The segments' labels.
        En.Lab10.OptionLabel(OptionType.Call).ShouldBe("Call");
        En.Lab10.OptionLabel(OptionType.Put).ShouldBe("Put");
        En.Lab10.MeasureLabel(Lab10Measure.Q).ShouldBe("Q (risk-neutral)");
        En.Lab10.MeasureLabel(Lab10Measure.P).ShouldBe("P (real world)");

        // Static range labels; LAB10 has no product limit, so every slider reaches its maximum.
        Lab10Controls.RangeLabels(Lab10.SpotId).ShouldBe(("10", "300"));
        Lab10Controls.RangeLabels(Lab10.MaturityId).ShouldBe(("0", "3"));
        Lab10Controls.SliderValue(Lab10.StrikeId, Lab10Controls.SliderPositions(Lab10.StrikeId) - 1).ShouldBe(300);
    }

    [Fact]
    public void Ladder_PathsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab10Controls.Spec(Lab10.PathsId).Ladder!;
        ladder.ShouldBe([1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000, 200_000]);
        ladder[0].ShouldBe(Lab10.Definition.Parameter(Lab10.PathsId).Min);
        ladder[^1].ShouldBe(Lab10.Definition.Parameter(Lab10.PathsId).Max);
        Lab10Controls.SliderPositions(Lab10.PathsId).ShouldBe(ladder.Count);

        // The default 20 000, the work level and every curated size are rungs.
        ladder.ShouldContain(Lab10.Definition.Parameter(Lab10.PathsId).Default);
        ladder.ShouldContain(Lab10.MonteCarloWorkWarningLevel);
        foreach (var item in Lab10.Definition.TryThis.Where(t => t.Values.ContainsKey(Lab10.PathsId)))
        {
            ladder.ShouldContain(item.Values[Lab10.PathsId], item.Id);
        }

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "ArrowUp").ShouldBe(50_000);
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "ArrowDown").ShouldBe(10_000);
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "PageUp").ShouldBe(200_000);
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "PageDown").ShouldBe(2_000);
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "Home").ShouldBe(1);
        Lab10Controls.NextValue(Lab10.PathsId, 20_000, "End").ShouldBe(200_000);
        Lab10Controls.RangeLabels(Lab10.PathsId).ShouldBe(("1", NumberFormat.Plain(200_000)));
    }

    [Fact]
    public void TabSection_ShowsOnlyTheActiveTabsParameters()
    {
        // The shared section, in definition order: the option and the market, then mu.
        Lab10Controls.SharedParameterIds.ShouldBe(
            [Lab10.TypeId, Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.RateId, Lab10.VolatilityId, Lab10.DriftId]);
        var order = Lab10.Definition.Parameters.Select(p => p.Id).ToList();
        Lab10Controls.SharedParameterIds.Select(id => order.IndexOf(id)).ShouldBeInOrder();

        // Price has no tab section; Monte Carlo shows N and the measure; Hedging its own section
        // (HedgingSection_HasPathsRebalancingHedgeVolatilityAndCost).
        Lab10Controls.TabParameterIds(Lab10Tab.Price).ShouldBeEmpty();
        Lab10Controls.TabParameterIds(Lab10Tab.MonteCarlo).ShouldBe([Lab10.PathsId, Lab10.MeasureId]);

        // No tab parameter is shared, and the tab itself is in no section.
        Lab10Controls.SharedParameterIds.ShouldNotContain(Lab10.PathsId);
        Lab10Controls.SharedParameterIds.ShouldNotContain(Lab10.MeasureId);
        Lab10Controls.SharedParameterIds.ShouldNotContain(Lab10.TabId);
        Lab10Controls.TabParameterIds(Lab10Tab.MonteCarlo).ShouldNotContain(Lab10.TabId);
    }

    [Fact]
    public void TabSection_HeadingNoneOnPriceAndFollowsMeasureOnMonteCarlo()
    {
        Lab10Controls.TabHeading(Lab10Tab.Price, Lab10Measure.Q, En.Lab10).ShouldBeNull();
        Lab10Controls.TabHeading(Lab10Tab.Price, Lab10Measure.P, En.Lab10).ShouldBeNull();
        Lab10Controls.TabHeading(Lab10Tab.MonteCarlo, Lab10Measure.Q, En.Lab10).ShouldBe("Monte Carlo under Q");
        Lab10Controls.TabHeading(Lab10Tab.MonteCarlo, Lab10Measure.P, En.Lab10).ShouldBe("Monte Carlo under P");

        // The measure's badge follows the same choice (FIN-03, rule 9).
        Lab10Measure.Q.ToLabMeasure().ShouldBe(LabMeasure.Q);
        Lab10Measure.P.ToLabMeasure().ShouldBe(LabMeasure.P);
        Should.Throw<ArgumentOutOfRangeException>(() => ((Lab10Measure)2).ToLabMeasure());

        // The tab strip's labels (DEC-271).
        En.Lab10.TabLabel(Lab10Tab.Price).ShouldBe("Price");
        En.Lab10.TabLabel(Lab10Tab.MonteCarlo).ShouldBe("Monte Carlo");
        En.Lab10.TabLabel(Lab10Tab.Hedging).ShouldBe("Hedging");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.TabLabel((Lab10Tab)3));
    }

    // Spec Q-036, *The panel*: the tab section "Delta hedging under P" holds Paths M, Rebalancing,
    // the hedge volatility's "Same as σ", sigma_h and kappa, in definition order.
    [Fact]
    public void HedgingSection_HasPathsRebalancingHedgeVolatilityAndCost()
    {
        var ids = Lab10Controls.TabParameterIds(Lab10Tab.Hedging);
        ids.ShouldBe([Lab10.HedgePathsId, Lab10.RebalancingId, Lab10.HedgeVolatilityChoiceId, Lab10.HedgeVolatilityId, Lab10.CostId]);
        var order = Lab10.Definition.Parameters.Select(p => p.Id).ToList();
        ids.Select(id => order.IndexOf(id)).ShouldBeInOrder();
        ids.ShouldNotContain(Lab10.TabId);
        Lab10Controls.SharedParameterIds.Intersect(ids).ShouldBeEmpty();
        Lab10Controls.TabParameterIds(Lab10Tab.MonteCarlo).Intersect(ids).ShouldBeEmpty();

        // The heading is under P whatever the measure (DEC-271); no line under mu.
        Lab10Controls.TabHeading(Lab10Tab.Hedging, Lab10Measure.Q, En.Lab10).ShouldBe("Delta hedging under P");
        Lab10Controls.TabHeading(Lab10Tab.Hedging, Lab10Measure.P, En.Lab10).ShouldBe("Delta hedging under P");
        Lab10Controls.MuNote(Lab10Tab.Hedging, Lab10Measure.Q, En.Lab10).ShouldBeNull();

        // The specs: M on its ladder, the choices one step, sigma_h 1..100 % by 1 % (page 5 %) and
        // kappa 0..1 % by 0.05 % (page 0.25 %).
        Lab10Controls.Spec(Lab10.HedgePathsId).ShouldBe(new ControlSpec(1, 3, 0, Lab10Controls.HedgePathsLadder));
        Lab10Controls.Spec(Lab10.RebalancingId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab10Controls.Spec(Lab10.HedgeVolatilityChoiceId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab10Controls.Spec(Lab10.HedgeVolatilityId).ShouldBe(new ControlSpec(0.01, 0.05, 2, null, 100, "%"));
        Lab10Controls.Spec(Lab10.CostId).ShouldBe(new ControlSpec(0.0005, 0.0025, 4, null, 100, "%"));
        Lab10Controls.SliderPositions(Lab10.HedgeVolatilityId).ShouldBe(100);
        Lab10Controls.NextValue(Lab10.HedgeVolatilityId, 0.2, "ArrowUp").ShouldBe(0.21);
        Lab10Controls.NextValue(Lab10.HedgeVolatilityId, 0.2, "PageDown").ShouldBe(0.15);
        Lab10Controls.SliderPositions(Lab10.CostId).ShouldBe(21);
        Lab10Controls.NextValue(Lab10.CostId, 0.005, "ArrowUp")!.Value.ShouldBe(0.0055, 1e-12);
        Lab10Controls.NextValue(Lab10.CostId, 0.005, "PageUp")!.Value.ShouldBe(0.0075, 1e-12);
        Lab10Controls.NextValue(Lab10.CostId, 0.005, "End").ShouldBe(0.01);

        // The kinds: the frequency segmented, "Same as σ" a checkbox, the numbers sliders.
        Lab10Controls.Kind(Lab10.HedgePathsId).ShouldBe(Lab10ControlKind.Slider);
        Lab10Controls.Kind(Lab10.RebalancingId).ShouldBe(Lab10ControlKind.Segmented);
        Lab10Controls.Kind(Lab10.HedgeVolatilityChoiceId).ShouldBe(Lab10ControlKind.Checkbox);
        Lab10Controls.Kind(Lab10.HedgeVolatilityId).ShouldBe(Lab10ControlKind.Slider);
        Lab10Controls.Kind(Lab10.CostId).ShouldBe(Lab10ControlKind.Slider);

        // The labels and the segments.
        En.Lab10.HedgingHeading.ShouldBe("Delta hedging under P");
        En.Lab10.ParameterLabel(Lab10.HedgePathsId).ShouldBe("Paths M");
        En.Lab10.ParameterLabel(Lab10.RebalancingId).ShouldBe("Rebalancing");
        En.Lab10.ParameterLabel(Lab10.HedgeVolatilityId).ShouldBe("Hedge volatility σₕ (%)");
        En.Lab10.ParameterLabel(Lab10.CostId).ShouldBe("Transaction cost κ (%)");
        En.Lab10.SameAsSigma.ShouldBe("Same as σ");
        Enum.GetValues<Lab10Rebalancing>().Select(En.Lab10.RebalancingLabel)
            .ShouldBe(["Daily", "Weekly", "Monthly", "Quarterly"]);
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.RebalancingLabel((Lab10Rebalancing)4));
    }

    [Fact]
    public void HedgeVolatilitySlider_ShownOnlyWhenNotSame()
    {
        var same = Lab10.Definition.Defaults().With(Lab10.TabId, (int)Lab10Tab.Hedging);
        same[Lab10.HedgeVolatilityChoiceId].ShouldBe(Lab10.Same);
        var own = same.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own);

        // Checked ("Same as σ", hvol=same): no sigma_h slider; unchecked (hvol=own): shown.
        Lab10Controls.IsShown(Lab10.HedgeVolatilityId, same).ShouldBeFalse();
        Lab10Controls.IsShown(Lab10.HedgeVolatilityId, own).ShouldBeTrue();

        // Every other control of the section is shown either way, the checkbox included.
        foreach (var id in Lab10Controls.TabParameterIds(Lab10Tab.Hedging).Where(id => id != Lab10.HedgeVolatilityId))
        {
            Lab10Controls.IsShown(id, same).ShouldBeTrue(id);
            Lab10Controls.IsShown(id, own).ShouldBeTrue(id);
        }

        Should.Throw<ArgumentException>(() => Lab10Controls.IsShown(Lab10.TabId, same));
        Should.Throw<ArgumentNullException>(() => Lab10Controls.IsShown(Lab10.HedgeVolatilityId, null!));
    }

    // Spec Q-036, review round 1, P2: a rebalancing switch renders its segmented control alone, not
    // the whole panel; the measure and "Same as σ" change other controls, so they render the panel.
    [Fact]
    public void ChoiceRendersPanel_RebalancingAndOption_RenderOnlyTheirControl()
    {
        Lab10Controls.ChoiceRendersPanel(Lab10.RebalancingId).ShouldBeFalse();
        Lab10Controls.ChoiceRendersPanel(Lab10.TypeId).ShouldBeFalse();
        Lab10Controls.ChoiceRendersPanel(Lab10.MeasureId).ShouldBeTrue();
        Lab10Controls.ChoiceRendersPanel(Lab10.HedgeVolatilityChoiceId).ShouldBeTrue();
        Should.Throw<ArgumentException>(() => Lab10Controls.ChoiceRendersPanel(Lab10.TabId));
    }

    // DEC-278 (spec Q-033), spec Q-044: sigma_h and kappa store fractions and show percent.
    [Fact]
    public void HedgeVolatilityAndCost_StoreFractionsShowPercent()
    {
        foreach (var id in new[] { Lab10.HedgeVolatilityId, Lab10.CostId })
        {
            var spec = Lab10Controls.Spec(id);
            spec.DisplayScale.ShouldBe(100, id);
            spec.DisplayUnit.ShouldBe("%", id);
        }

        // M, the frequency and the checkbox are not percentages.
        foreach (var id in new[] { Lab10.HedgePathsId, Lab10.RebalancingId, Lab10.HedgeVolatilityChoiceId })
        {
            Lab10Controls.Spec(id).DisplayScale.ShouldBe(1, id);
            Lab10Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
        }

        // The link carries sigmah=0.3 and cost=0.005; the fields show 30 % and 0.5 %.
        var hedgeVolatility = Lab10Controls.Spec(Lab10.HedgeVolatilityId);
        hedgeVolatility.DisplayText(0.3).ShouldBe("30" + Nbsp + "%");
        hedgeVolatility.TryParseDisplay("30", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.3);
        var cost = Lab10Controls.Spec(Lab10.CostId);
        cost.DisplayText(0.005).ShouldBe("0.5" + Nbsp + "%");
        cost.TryParseDisplay("0.25 %", out stored).ShouldBeTrue();
        stored.ShouldBe(0.0025, 1e-12);

        // The static ranges are in percent.
        Lab10Controls.RangeLabels(Lab10.HedgeVolatilityId).ShouldBe(("1" + Nbsp + "%", "100" + Nbsp + "%"));
        Lab10Controls.RangeLabels(Lab10.CostId).ShouldBe(("0" + Nbsp + "%", "1" + Nbsp + "%"));
    }

    [Fact]
    public void Ladder_HedgePathsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab10Controls.Spec(Lab10.HedgePathsId).Ladder!;
        ladder.ShouldBe([1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000]);
        ladder[0].ShouldBe(Lab10.Definition.Parameter(Lab10.HedgePathsId).Min);
        ladder[^1].ShouldBe(Lab10.Definition.Parameter(Lab10.HedgePathsId).Max);
        Lab10Controls.SliderPositions(Lab10.HedgePathsId).ShouldBe(ladder.Count);

        // The default 100 and every curated size are rungs: 1 (the spread needs 2), 100 and 2 000.
        ladder.ShouldContain(Lab10.Definition.Parameter(Lab10.HedgePathsId).Default);
        ladder.ShouldContain(1);
        ladder.ShouldContain(100);
        ladder.ShouldContain(2_000);
        foreach (var item in Lab10.Definition.TryThis.Where(t => t.Values.ContainsKey(Lab10.HedgePathsId)))
        {
            ladder.ShouldContain(item.Values[Lab10.HedgePathsId], item.Id);
        }

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "ArrowUp").ShouldBe(1_000);
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "ArrowDown").ShouldBe(200);
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "PageDown").ShouldBe(50);
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "PageUp").ShouldBe(2_000);
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "Home").ShouldBe(1);
        Lab10Controls.NextValue(Lab10.HedgePathsId, 500, "End").ShouldBe(2_000);
        Lab10Controls.RangeLabels(Lab10.HedgePathsId).ShouldBe(("1", NumberFormat.Plain(2_000)));
    }

    [Fact]
    public void Mu_OnPriceOrUnderQ_ShowsMovesNothingLine()
    {
        // LAB10-2: mu moves nothing on Price, under either measure, and nothing under Q on Monte Carlo.
        Lab10Controls.MuNote(Lab10Tab.Price, Lab10Measure.Q, En.Lab10).ShouldBe("Moves nothing on this tab.");
        Lab10Controls.MuNote(Lab10Tab.Price, Lab10Measure.P, En.Lab10).ShouldBe("Moves nothing on this tab.");
        Lab10Controls.MuNote(Lab10Tab.MonteCarlo, Lab10Measure.Q, En.Lab10).ShouldBe("Moves nothing under Q.");

        // Under P mu is the drift of the paths: no line.
        Lab10Controls.MuNote(Lab10Tab.MonteCarlo, Lab10Measure.P, En.Lab10).ShouldBeNull();
    }

    [Fact]
    public void PercentSliders_StoreFractionsShowPercent()
    {
        foreach (var id in PercentIds)
        {
            var spec = Lab10Controls.Spec(id);
            spec.DisplayScale.ShouldBe(100, id);
            spec.DisplayUnit.ShouldBe("%", id);
        }

        // Prices, T, N and the choices are not percentages: scale 1, no unit.
        foreach (var id in new[] { Lab10.TypeId, Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.PathsId, Lab10.MeasureId })
        {
            Lab10Controls.Spec(id).DisplayScale.ShouldBe(1, id);
            Lab10Controls.Spec(id).DisplayUnit.ShouldBeNull(id);
        }

        // The link carries rate=0.031, the field shows 3.1 %; typed percent is stored as a fraction.
        var rate = Lab10Controls.Spec(Lab10.RateId);
        rate.DisplayText(0.031).ShouldBe("3.1" + Nbsp + "%");
        rate.TryParseDisplay("3.1", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.031);
        rate.TryParseDisplay("3.1 %", out stored).ShouldBeTrue();
        stored.ShouldBe(0.031);
        Lab10Controls.Spec(Lab10.VolatilityId).DisplayText(0.2).ShouldBe("20" + Nbsp + "%");
        Lab10Controls.Spec(Lab10.DriftId).TryParseDisplay("-20", out stored).ShouldBeTrue();
        stored.ShouldBe(-0.2);

        // The static ranges and the refusals are in percent.
        Lab10Controls.RangeLabels(Lab10.RateId).ShouldBe(("−2" + Nbsp + "%", "10" + Nbsp + "%"));
        Lab10Controls.RangeLabels(Lab10.VolatilityId).ShouldBe(("0" + Nbsp + "%", "100" + Nbsp + "%"));
        Lab10Controls.RangeLabels(Lab10.DriftId).ShouldBe(("−20" + Nbsp + "%", "30" + Nbsp + "%"));
        rate.RangeMessage(En.Lab, En.Lab10.ParameterSymbol(Lab10.RateId), -0.02, 0.10)
            .ShouldBe("r must be between −2" + Nbsp + "% and 10" + Nbsp + "%.");
        Lab10Controls.Spec(Lab10.VolatilityId).NumberMessage(En.Lab, En.Lab10.ParameterSymbol(Lab10.VolatilityId), 0, 1)
            .ShouldBe("σ must be a number between 0" + Nbsp + "% and 100" + Nbsp + "%.");
    }
}
