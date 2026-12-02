using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab10RunTests
{
    private static readonly Lab10Parameters Defaults = Lab10Parameters.From(Lab10.Definition.Defaults());

    private static readonly Lab10Parameters PriceTab = Defaults with { Paths = 500 };

    private static readonly Lab10Parameters MonteCarloTab = PriceTab with { Tab = Lab10Tab.MonteCarlo };

    // The size rule (spec Q-034, Acceptance): M <= 50 and T <= 0.25; 63 steps.
    private static readonly Lab10Parameters HedgingTab =
        PriceTab with { Tab = Lab10Tab.Hedging, Maturity = 0.25, HedgePaths = 50 };

    [Fact]
    public void PriceTab_MaxIsOneAndSnapshotCarriesPricing()
    {
        var run = Lab10Run.Unfilled(PriceTab, Seed.Default);
        run.Tab.ShouldBe(Lab10Tab.Price);
        run.Max.ShouldBe(1);
        run.Ready.ShouldBe(0);
        run.IsComplete.ShouldBeFalse();

        var provisional = run.Provisional(1);
        provisional.Prefix.ShouldBe(0);
        provisional.IsProvisional.ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));

        run.Fill(1, 0).ShouldBe(0);
        run.Fill(1, 1).ShouldBe(1);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(1);
        run.Fill(1, int.MaxValue).ShouldBe(1);
        run.ItemsComputed.ShouldBe(1);

        var snapshot = run.Snapshot(1);
        snapshot.Tab.ShouldBe(Lab10Tab.Price);
        snapshot.Progress.ShouldBe(1);
        snapshot.Prefix.ShouldBe(1);
        snapshot.IsProvisional.ShouldBeFalse();
        snapshot.MonteCarlo.ShouldBeNull();
        AssertPricing(Lab10Pricing.For(PriceTab), snapshot.Pricing);
        AssertPricing(Lab10Pricing.For(PriceTab), run.Snapshot(0).Pricing);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(2)).ParamName.ShouldBe("progress");

        // A change of the option or the market makes the item stale; mu does not (LAB10-2).
        run.Retarget(PriceTab with { Drift = 0.25 }, Seed.Default);
        run.Ready.ShouldBe(1);
        run.Retarget(PriceTab with { Strike = 120 }, Seed.Default);
        run.Ready.ShouldBe(0);
        AssertPricing(Lab10Pricing.For(PriceTab with { Strike = 120 }), run.Snapshot(0).Pricing);
        new Lab10Run(PriceTab, Seed.Default).Ready.ShouldBe(1);
    }

    [Fact]
    public void MonteCarloTab_DelegatesToMonteCarloRun()
    {
        var run = Lab10Run.Unfilled(MonteCarloTab, Seed.Default);
        var expected = new Lab10MonteCarloRun(MonteCarloTab, Seed.Default);
        run.Max.ShouldBe(500);
        run.Ready.ShouldBe(0);

        run.Fill(300, 120).ShouldBe(120);
        run.Fill(300, int.MaxValue).ShouldBe(300);
        run.Ready.ShouldBe(300);
        run.ItemsComputed.ShouldBe(300);
        AssertMonteCarlo(expected.Snapshot(300), run.Snapshot(300).MonteCarlo!);

        var provisional = run.Provisional(450);
        provisional.Progress.ShouldBe(450);
        provisional.Prefix.ShouldBe(300);
        provisional.IsProvisional.ShouldBeTrue();
        provisional.MonteCarlo!.Prefix.ShouldBe(300);
        provisional.MonteCarlo.Progress.ShouldBe(450);

        run.Fill(run.Max, int.MaxValue).ShouldBe(500);
        run.IsComplete.ShouldBeTrue();
        foreach (var k in new[] { 0, 1, 250, 500 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Tab.ShouldBe(Lab10Tab.MonteCarlo);
            snapshot.Progress.ShouldBe(k);
            snapshot.Prefix.ShouldBe(k);
            AssertMonteCarlo(expected.Snapshot(k), snapshot.MonteCarlo!);
        }

        run.Update(MonteCarloTab with { Paths = 50 }, new Seed(9));
        AssertMonteCarlo(new Lab10MonteCarloRun(MonteCarloTab with { Paths = 50 }, new Seed(9)).Snapshot(50), run.Snapshot(50).MonteCarlo!);
    }

    [Fact]
    public void MonteCarloTab_SnapshotCarriesPricing()
    {
        var parameters = MonteCarloTab with { Type = OptionType.Put, Measure = Lab10Measure.P, Drift = 0.2 };
        var run = Lab10Run.Unfilled(parameters, Seed.Default);

        // On every progress, before and after the fill.
        AssertPricing(Lab10Pricing.For(parameters), run.Snapshot(0).Pricing);
        AssertPricing(Lab10Pricing.For(parameters), run.Provisional(500).Pricing);
        run.Fill(run.Max, int.MaxValue);
        AssertPricing(Lab10Pricing.For(parameters), run.Snapshot(1).Pricing);
        AssertPricing(Lab10Pricing.For(parameters), run.Snapshot(500).Pricing);
        run.Snapshot(500).Pricing.Price.ShouldBe(run.Snapshot(500).MonteCarlo!.Theory.Price);
    }

    [Fact]
    public void HedgingTab_DelegatesToHedgeRun()
    {
        var run = Lab10Run.Unfilled(HedgingTab, Seed.Default);
        var expected = new Lab10HedgeRun(HedgingTab, Seed.Default);
        run.Max.ShouldBe(63);
        run.Ready.ShouldBe(0);

        run.Fill(63, 10 * 50 + 49).ShouldBe(10);
        run.Fill(30, int.MaxValue).ShouldBe(30);
        run.Ready.ShouldBe(30);

        var provisional = run.Provisional(50);
        provisional.Progress.ShouldBe(50);
        provisional.Prefix.ShouldBe(30);
        provisional.IsProvisional.ShouldBeTrue();
        provisional.Hedge!.Prefix.ShouldBe(30);
        provisional.Hedge.Progress.ShouldBe(50);
        provisional.MonteCarlo.ShouldBeNull();

        run.Fill(run.Max, int.MaxValue).ShouldBe(63);
        run.IsComplete.ShouldBeTrue();
        foreach (var k in new[] { 0, 1, 31, 63 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Tab.ShouldBe(Lab10Tab.Hedging);
            snapshot.Progress.ShouldBe(k);
            snapshot.Prefix.ShouldBe(k);
            snapshot.MonteCarlo.ShouldBeNull();
            AssertPricing(Lab10Pricing.For(HedgingTab), snapshot.Pricing);
            AssertHedge(expected.Snapshot(k), snapshot.Hedge!);
        }

        run.Update(HedgingTab with { HedgePaths = 20, Cost = 0.003 }, new Seed(9));
        AssertHedge(
            new Lab10HedgeRun(HedgingTab with { HedgePaths = 20, Cost = 0.003 }, new Seed(9)).Snapshot(63),
            run.Snapshot(63).Hedge!);
    }

    [Fact]
    public void HedgingTab_Disabled_HasMaxZero()
    {
        foreach (var disabled in new[] { HedgingTab with { Maturity = 0 }, HedgingTab with { Volatility = 0, HedgeVolatility = 0 } })
        {
            var run = new Lab10Run(disabled, Seed.Default);
            run.Max.ShouldBe(0);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeTrue();
            run.Fill(10, int.MaxValue).ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);

            var snapshot = run.Snapshot(0);
            snapshot.Tab.ShouldBe(Lab10Tab.Hedging);
            snapshot.Hedge!.IsDisabled.ShouldBeTrue();
            snapshot.Hedge.MeanError.Reason.ShouldBe(new NoTimeOrVolatility());
            AssertPricing(Lab10Pricing.For(disabled), snapshot.Pricing);
        }
    }

    [Fact]
    public void HedgingTab_ItemsComputed_IncludesHedgeItems()
    {
        var run = new Lab10Run(HedgingTab, Seed.Default);
        run.ItemsComputed.ShouldBe(63L * 50);
        run.HedgeRun!.ItemsComputed.ShouldBe(63L * 50);

        run.Update(PriceTab, Seed.Default);
        run.Update(MonteCarloTab, Seed.Default);
        run.ItemsComputed.ShouldBe(run.PricingItems + run.MonteCarloRun!.ItemsComputed + 63L * 50);

        // A model change on tab C re-folds every step: M items per step again.
        run.Update(HedgingTab with { Cost = 0.001 }, Seed.Default);
        run.HedgeRun.ItemsComputed.ShouldBe(2 * 63L * 50);
        run.ItemsComputed.ShouldBe(run.PricingItems + run.MonteCarloRun.ItemsComputed + 2 * 63L * 50);
    }

    [Fact]
    public void HedgingTab_HedgeRun_IsTheActiveSubRun()
    {
        var run = new Lab10Run(PriceTab, Seed.Default);
        run.HedgeRun.ShouldBeNull();
        run.Update(MonteCarloTab, Seed.Default);
        run.HedgeRun.ShouldBeNull();

        run.Retarget(HedgingTab, Seed.Default);
        var hedge = run.HedgeRun.ShouldNotBeNull();
        hedge.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        hedge.Parameters.ShouldBe(HedgingTab);
        hedge.Ready.ShouldBe(63);
        var expected = new Lab10HedgeRun(HedgingTab, Seed.Default);
        for (var i = 0; i <= 63; i++)
        {
            hedge.Price(i).ShouldBe(expected.Price(i));
            hedge.Portfolio(Lab10Rebalancing.Weekly, i).ShouldBe(expected.Portfolio(Lab10Rebalancing.Weekly, i));
        }

        // Off tab C the run keeps the same sub-run and leaves it as it was until tab C is active.
        run.Update(MonteCarloTab with { Strike = 120 }, new Seed(7));
        run.HedgeRun.ShouldBeSameAs(hedge);
        hedge.Parameters.ShouldBe(HedgingTab);
        hedge.Seed.ShouldBe(Seed.Default);
        run.Retarget(HedgingTab with { Strike = 120 }, new Seed(7));
        run.HedgeRun.ShouldBeSameAs(hedge);
        hedge.Seed.ShouldBe(new Seed(7));
        run.Ready.ShouldBe(0);
    }

    // Spec Q-035, *The per-lab contract*: the page reads tab B's running estimate from the public
    // sub-run, null until tab B has been active.
    [Fact]
    public void MonteCarloRun_IsNullBeforeTabBAndTheActiveSubRunAfter()
    {
        var run = new Lab10Run(PriceTab, Seed.Default);
        run.MonteCarloRun.ShouldBeNull();
        run.Update(HedgingTab, Seed.Default);
        run.MonteCarloRun.ShouldBeNull();

        run.Retarget(MonteCarloTab, Seed.Default);
        var monteCarlo = run.MonteCarloRun.ShouldNotBeNull();
        monteCarlo.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        monteCarlo.Parameters.ShouldBe(MonteCarloTab);
        monteCarlo.Ready.ShouldBe(500);
        var expected = new Lab10MonteCarloRun(MonteCarloTab, Seed.Default);
        foreach (var k in new[] { 0, 1, 2, 250, 500 })
        {
            AssertEstimateEqual(expected.RunningEstimateAt(k), monteCarlo.RunningEstimateAt(k), $"estimate at {k}");
        }

        // Off tab B the run keeps the same sub-run and leaves it as it was until tab B is active.
        run.Update(PriceTab with { Strike = 120 }, new Seed(7));
        run.MonteCarloRun.ShouldBeSameAs(monteCarlo);
        monteCarlo.Parameters.ShouldBe(MonteCarloTab);
        monteCarlo.Seed.ShouldBe(Seed.Default);
        run.Retarget(MonteCarloTab with { Strike = 120 }, new Seed(7));
        run.MonteCarloRun.ShouldBeSameAs(monteCarlo);
        monteCarlo.Seed.ShouldBe(new Seed(7));
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void HedgingTab_SnapshotAboveMax_Throws()
    {
        var run = new Lab10Run(HedgingTab, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void TabSwitchAndBack_UnchangedInputs_KeepsHedgeReady()
    {
        var run = new Lab10Run(HedgingTab, Seed.Default);
        var items = run.HedgeRun!.ItemsComputed;
        var expected = run.Snapshot(63).Hedge!;

        foreach (var other in new[] { PriceTab, MonteCarloTab })
        {
            run.Update(other, Seed.Default);
            run.Retarget(HedgingTab, Seed.Default);
            run.Ready.ShouldBe(63);
            run.IsComplete.ShouldBeTrue();
            run.HedgeRun.ItemsComputed.ShouldBe(items);
            AssertHedge(expected, run.Snapshot(63).Hedge!);
        }
    }

    [Fact]
    public void TabSwitchAndBack_UnchangedInputs_KeepsMonteCarloReady()
    {
        var run = new Lab10Run(MonteCarloTab, Seed.Default);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(500).MonteCarlo!;

        foreach (var other in new[] { PriceTab, HedgingTab })
        {
            run.Update(other, Seed.Default);
            run.Retarget(MonteCarloTab, Seed.Default);
            run.Ready.ShouldBe(500);
            run.IsComplete.ShouldBeTrue();
            run.MonteCarloRun!.ItemsComputed.ShouldBe(items);
            AssertMonteCarlo(expected, run.Snapshot(500).MonteCarlo!);
        }

        // Tab A keeps its item as well.
        run.Update(PriceTab, Seed.Default);
        var pricing = run.PricingItems;
        run.Retarget(MonteCarloTab, Seed.Default);
        run.Retarget(PriceTab, Seed.Default);
        run.Ready.ShouldBe(1);
        run.PricingItems.ShouldBe(pricing);
    }

    [Fact]
    public void TabSwitch_RetargetsOnlyTheActiveSubRun()
    {
        var run = new Lab10Run(MonteCarloTab, Seed.Default);
        var monteCarlo = run.MonteCarloRun!;
        var items = monteCarlo.ItemsComputed;

        // On tab A a model change and a seed change leave tab B's run as it was.
        run.Update(PriceTab with { Strike = 120 }, new Seed(7));
        monteCarlo.Parameters.ShouldBe(MonteCarloTab);
        monteCarlo.Seed.ShouldBe(Seed.Default);
        monteCarlo.Ready.ShouldBe(500);
        monteCarlo.ItemsComputed.ShouldBe(items);
        run.Ready.ShouldBe(1);

        // On activation tab B is retargeted to the current inputs: the model change re-folds.
        run.Retarget(MonteCarloTab with { Strike = 120 }, new Seed(7));
        run.MonteCarloRun.ShouldBeSameAs(monteCarlo);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        AssertMonteCarlo(
            new Lab10MonteCarloRun(MonteCarloTab with { Strike = 120 }, new Seed(7)).Snapshot(500),
            run.Snapshot(500).MonteCarlo!);

        // On tab B a model change leaves tab A's item as it was until tab A is active again.
        run.Update(PriceTab with { Strike = 120 }, new Seed(7));
        var pricing = run.PricingItems;
        run.Update(MonteCarloTab with { Strike = 90 }, new Seed(7));
        run.PricingItems.ShouldBe(pricing);
        run.Retarget(PriceTab with { Strike = 90 }, new Seed(7));
        run.Ready.ShouldBe(0);
    }

    private static void AssertPricing(Lab10Pricing expected, Lab10Pricing actual)
    {
        actual.Price.ShouldBe(expected.Price);
        actual.CallPrice.ShouldBe(expected.CallPrice);
        actual.PutPrice.ShouldBe(expected.PutPrice);
        actual.ParityDifference.ShouldBe(expected.ParityDifference);
        actual.Delta.IsDefined.ShouldBe(expected.Delta.IsDefined);
        if (expected.Delta.IsDefined)
        {
            actual.Delta.Value.ShouldBe(expected.Delta.Value);
            actual.Gamma.Value.ShouldBe(expected.Gamma.Value);
            actual.Vega.Value.ShouldBe(expected.Vega.Value);
            actual.Theta.Value.ShouldBe(expected.Theta.Value);
        }
    }

    private static void AssertMonteCarlo(Lab10MonteCarloSnapshot expected, Lab10MonteCarloSnapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        AssertEstimateEqual(expected.Estimate, actual.Estimate, "estimate");
        AssertEstimateEqual(expected.StandardError, actual.StandardError, "se");
        AssertEstimateEqual(expected.Error, actual.Error, "error");
        AssertEstimateEqual(expected.ErrorInStandardErrors, actual.ErrorInStandardErrors, "error in se");
        actual.Terminal.Counts.ToArray().ShouldBe(expected.Terminal.Counts.ToArray());
        actual.Terminal.Below.ShouldBe(expected.Terminal.Below);
        actual.Terminal.Above.ShouldBe(expected.Terminal.Above);
        actual.InTheMoney.ShouldBe(expected.InTheMoney);
        actual.Theory.ShouldBe(expected.Theory);
    }

    private static void AssertHedge(Lab10HedgeSnapshot expected, Lab10HedgeSnapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.Paths.ShouldBe(expected.Paths);
        actual.Rebalancing.ShouldBe(expected.Rebalancing);
        actual.Time.ShouldBe(expected.Time);
        actual.RebalancesSoFar.ShouldBe(expected.RebalancesSoFar);
        AssertEstimateEqual(expected.MeanError, actual.MeanError, "mean");
        AssertEstimateEqual(expected.ErrorStandardDeviation, actual.ErrorStandardDeviation, "sd");
        AssertEstimateEqual(expected.ErrorStandardError, actual.ErrorStandardError, "se");
        actual.Errors.Counts.ToArray().ShouldBe(expected.Errors.Counts.ToArray());
        actual.Errors.Below.ShouldBe(expected.Errors.Below);
        actual.Errors.Above.ShouldBe(expected.Errors.Above);
        for (var f = 0; f < 4; f++)
        {
            AssertEstimateEqual(expected.StandardDeviationByFrequency[f], actual.StandardDeviationByFrequency[f], $"sd {f}");
        }

        actual.RebalancesByFrequency.ShouldBe(expected.RebalancesByFrequency);
        actual.Theory.ShouldBe(expected.Theory);
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            BitConverter.DoubleToInt64Bits(actual.Value).ShouldBe(BitConverter.DoubleToInt64Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }
}
