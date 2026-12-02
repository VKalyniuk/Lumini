using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formula (a two-pass mean or standard deviation)
// at relative 1e-12, or absolute 1e-12 near zero (spec Q-033 Acceptance).
public class Lab10MonteCarloRunTests
{
    private static readonly Lab10Parameters Defaults =
        Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.MonteCarlo };

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-033, Acceptance): N <= 1 000 for the sequence, chunk and retarget tests.
    private static readonly Lab10Parameters Small = Defaults with { Paths = 1_000 };

    // The second pinned run (spec Q-033, Acceptance).
    private static readonly Lab10Parameters PutUnderP = Defaults with
    {
        Type = OptionType.Put,
        Spot = 80,
        Strike = 100,
        Maturity = 2,
        Rate = -0.01,
        Volatility = 0.35,
        Measure = Lab10Measure.P,
        Drift = 0.15,
        Paths = 50,
    };

    // ---- Paths ----

    [Fact]
    public void Normal_PathI_IsFirstNormalOfLab10McStreamItemI()
    {
        var parameters = Defaults with { Paths = 60 };
        var run = new Lab10MonteCarloRun(parameters, Seed.Default);
        var other = new Lab10MonteCarloRun(PutUnderP with { Paths = 60 }, Seed.Default);

        for (var i = 0; i < parameters.Paths; i++)
        {
            Bits(run.Normal(i)).ShouldBe(Bits(ReferenceNormal(Seed.Default, i)), $"path {i}");

            // No model parameter enters the draw.
            Bits(other.Normal(i)).ShouldBe(Bits(run.Normal(i)), $"path {i}, other model");
        }

        var reseeded = new Lab10MonteCarloRun(parameters, OtherSeed);
        Bits(reseeded.Normal(0)).ShouldBe(Bits(ReferenceNormal(OtherSeed, 0)));
        reseeded.Normal(0).ShouldNotBe(run.Normal(0));
    }

    [Fact]
    public void TerminalPrice_IsExactLognormalStep()
    {
        foreach (var parameters in new[]
                 {
                     Defaults with { Paths = 60 },
                     PutUnderP with { Paths = 60 },
                     Defaults with { Paths = 60, Volatility = 0 },
                     Defaults with { Paths = 60, Maturity = 0 },
                 })
        {
            var run = new Lab10MonteCarloRun(parameters, Seed.Default);
            for (var i = 0; i < parameters.Paths; i++)
            {
                Bits(run.TerminalPrice(i)).ShouldBe(Bits(ReferenceTerminal(parameters, run.Normal(i))), $"path {i}");
            }
        }
    }

    [Fact]
    public void Snapshot_EstimateIsDiscountedMeanPayoffAndSeIsSampleSdOverRootN()
    {
        foreach (var parameters in new[] { Defaults with { Paths = 300 }, PutUnderP with { Paths = 300 } })
        {
            var run = new Lab10MonteCarloRun(parameters, Seed.Default);
            var payoffs = DiscountedPayoffs(run);
            var (mean, variance) = TwoPass(payoffs);

            var snapshot = run.Snapshot(parameters.Paths);
            Close(snapshot.Estimate.Value, mean);
            Close(snapshot.StandardError.Value, Math.Sqrt(variance) / Math.Sqrt(parameters.Paths));
            Bits(snapshot.Error.Value).ShouldBe(Bits(Math.Abs(snapshot.Estimate.Value - snapshot.Theory.Expected)));
            Bits(snapshot.ErrorInStandardErrors.Value).ShouldBe(Bits(snapshot.Error.Value / snapshot.StandardError.Value));
        }
    }

    [Fact]
    public void Snapshot_UnderQ_DoesNotDependOnMu()
    {
        var low = new Lab10MonteCarloRun(Small with { Drift = -0.2 }, Seed.Default);
        var high = new Lab10MonteCarloRun(Small with { Drift = 0.3 }, Seed.Default);

        foreach (var k in new[] { 0, 1, 2, 500, 1_000 })
        {
            AssertSnapshotEqual(low.Snapshot(k), high.Snapshot(k));
        }

        for (var i = 0; i < Small.Paths; i++)
        {
            Bits(high.TerminalPrice(i)).ShouldBe(Bits(low.TerminalPrice(i)), $"path {i}");
        }
    }

    [Fact]
    public void Snapshot_AtZero_UndefinedNeedsOnePath_SeNeedsTwo()
    {
        // Paths 0 and 1 of this run end in the money, so two paths have a spread.
        var run = new Lab10MonteCarloRun(PutUnderP with { Paths = 10 }, Seed.Default);

        var zero = run.Snapshot(0);
        zero.Estimate.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        zero.Error.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        zero.StandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        zero.ErrorInStandardErrors.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        zero.Terminal.Total.ShouldBe(0);
        zero.InTheMoney.ShouldBe(0);
        run.RunningEstimateAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));
        run.RunningStandardErrorAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(2));

        var one = run.Snapshot(1);
        one.Estimate.IsDefined.ShouldBeTrue();
        one.Error.IsDefined.ShouldBeTrue();
        one.StandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        one.ErrorInStandardErrors.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        run.RunningStandardErrorAt(1).Reason.ShouldBe(new NeedsAtLeastObservations(2));

        var two = run.Snapshot(2);
        two.StandardError.IsDefined.ShouldBeTrue();
        two.ErrorInStandardErrors.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void RunningEstimateAt_IsWelfordPrefixMean()
    {
        var run = new Lab10MonteCarloRun(PutUnderP with { Paths = 500 }, Seed.Default);
        var statistics = new RunningStatistics();
        var payoffs = DiscountedPayoffs(run);

        for (var k = 1; k <= payoffs.Length; k++)
        {
            statistics.Add(payoffs[k - 1]);
            Bits(run.RunningEstimateAt(k).Value).ShouldBe(Bits(statistics.Mean.Value), $"k {k}");
            Bits(run.Snapshot(k).Estimate.Value).ShouldBe(Bits(statistics.Mean.Value), $"k {k}");
        }

        Close(run.RunningEstimateAt(payoffs.Length).Value, TwoPass(payoffs).Mean);
    }

    [Fact]
    public void RunningStandardErrorAt_IsPrefixSampleSdOverRootK()
    {
        var run = new Lab10MonteCarloRun(Defaults with { Paths = 500 }, Seed.Default);
        var statistics = new RunningStatistics();
        var payoffs = DiscountedPayoffs(run);

        for (var k = 1; k <= payoffs.Length; k++)
        {
            statistics.Add(payoffs[k - 1]);
            if (k >= 2)
            {
                var expected = statistics.StandardDeviation.Value / Math.Sqrt(k);
                Bits(run.RunningStandardErrorAt(k).Value).ShouldBe(Bits(expected), $"k {k}");
                Bits(run.Snapshot(k).StandardError.Value).ShouldBe(Bits(expected), $"k {k}");
            }
        }

        Close(run.RunningStandardErrorAt(payoffs.Length).Value, Math.Sqrt(TwoPass(payoffs).Variance / payoffs.Length));
    }

    [Fact]
    public void Accessors_OutOfRangeOrAboveReady_Throw()
    {
        var run = Lab10MonteCarloRun.Unfilled(Defaults with { Paths = 50 }, Seed.Default);
        run.Fill(10, int.MaxValue);

        foreach (var i in new[] { -1, 50, int.MaxValue })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => run.Normal(i)).ParamName.ShouldBe("i");
            Should.Throw<ArgumentOutOfRangeException>(() => run.TerminalPrice(i)).ParamName.ShouldBe("i");
        }

        foreach (var k in new[] { -1, 51, int.MinValue })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => run.RunningEstimateAt(k)).ParamName.ShouldBe("k");
            Should.Throw<ArgumentOutOfRangeException>(() => run.RunningStandardErrorAt(k)).ParamName.ShouldBe("k");
        }

        Should.Throw<InvalidOperationException>(() => run.Normal(10));
        Should.Throw<InvalidOperationException>(() => run.TerminalPrice(49));
        Should.Throw<InvalidOperationException>(() => run.RunningEstimateAt(11));
        Should.Throw<InvalidOperationException>(() => run.RunningStandardErrorAt(50));
        Should.NotThrow(() => run.Normal(9));
        Should.NotThrow(() => run.TerminalPrice(9));
        Should.NotThrow(() => run.RunningEstimateAt(10));
        Should.NotThrow(() => run.RunningStandardErrorAt(10));
    }

    [Fact]
    public void Snapshot_AllPayoffsEqual_ErrorInStandardErrorsUndefinedNoSpread()
    {
        // sigma 0: every S_T is S0 e^(rT); strike 300 at 20 paths: every call payoff is 0.
        foreach (var parameters in new[]
                 {
                     Defaults with { Paths = 20, Volatility = 0 },
                     Defaults with { Paths = 20, Strike = 300 },
                 })
        {
            var run = new Lab10MonteCarloRun(parameters, Seed.Default);
            var snapshot = run.Snapshot(20);

            snapshot.StandardError.Value.ShouldBe(0);
            snapshot.ErrorInStandardErrors.Reason.ShouldBe(new NoSpread());
            snapshot.Error.IsDefined.ShouldBeTrue();
            run.RunningStandardErrorAt(20).Value.ShouldBe(0);
        }

        new Lab10MonteCarloRun(Defaults with { Paths = 20, Strike = 300 }, Seed.Default)
            .Snapshot(20).InTheMoney.ShouldBe(0);
    }

    [Fact]
    public void Snapshot_ErrorUnderP_IsMeasuredFromExpected()
    {
        var parameters = Defaults with { Paths = 400, Measure = Lab10Measure.P, Drift = 0.2 };
        var snapshot = new Lab10MonteCarloRun(parameters, Seed.Default).Snapshot(400);

        snapshot.Theory.Expected.ShouldNotBe(snapshot.Theory.Price);
        snapshot.Theory.Expected.ShouldBe(BlackScholes.DiscountedExpectedPayoff(OptionType.Call, 100, 100, 1, 0.03, 0.2, 0.2));
        Bits(snapshot.Error.Value).ShouldBe(Bits(Math.Abs(snapshot.Estimate.Value - snapshot.Theory.Expected)));
    }

    [Fact]
    public void Snapshot_BelowReady_EqualsFreshRunAtThatProgress()
    {
        var parameters = Defaults with { Paths = 2_500 };
        var run = new Lab10MonteCarloRun(parameters, Seed.Default);

        foreach (var k in new[] { 0, 1, 999, 1_000, 1_001, 1_999, 2_000, 2_345, 2_500 })
        {
            var fresh = Lab10MonteCarloRun.Unfilled(parameters, Seed.Default);
            fresh.Fill(k, int.MaxValue).ShouldBe(k);
            AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Snapshot_Terminal_HistogramOverTheRangeWithCounters()
    {
        foreach (var parameters in new[] { Defaults with { Paths = 1_500 }, PutUnderP with { Paths = 1_500 } })
        {
            var run = new Lab10MonteCarloRun(parameters, Seed.Default);
            var (lower, upper) = Lab10MonteCarloTheory.For(parameters).TerminalRange;

            foreach (var k in new[] { 0, 1, 1_234, 1_500 })
            {
                var snapshot = run.Snapshot(k);
                var expected = new ContinuousHistogram(lower, upper, Lab10.TerminalBinCount);
                var inTheMoney = 0;
                for (var i = 0; i < k; i++)
                {
                    var s = run.TerminalPrice(i);
                    expected.Add(s);
                    inTheMoney += (parameters.Type == OptionType.Call ? s > parameters.Strike : s < parameters.Strike) ? 1 : 0;
                }

                snapshot.Terminal.Counts.Length.ShouldBe(Lab10.TerminalBinCount);
                snapshot.Terminal.Edge(0).ShouldBe(lower);
                snapshot.Terminal.Edge(Lab10.TerminalBinCount).ShouldBe(upper);
                snapshot.Terminal.Counts.ToArray().ShouldBe(expected.Counts.ToArray(), $"k {k}");
                snapshot.Terminal.Below.ShouldBe(expected.Below, $"k {k}");
                snapshot.Terminal.Above.ShouldBe(expected.Above, $"k {k}");
                snapshot.Terminal.Total.ShouldBe(k);
                snapshot.InTheMoney.ShouldBe(inTheMoney, $"k {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab10MonteCarloRun.Unfilled(Defaults with { Paths = 50 }, Seed.Default);
        run.Fill(20, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(51)).ParamName.ShouldBe("progress");
        Should.Throw<InvalidOperationException>(() => run.Snapshot(21));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(50));
        Should.NotThrow(() => run.Snapshot(20));
        Should.NotThrow(() => run.Snapshot(0));
    }

    // ---- Retarget and Update ----

    [Fact]
    public void Retarget_ModelChange_KeepsNormalsAndRefolds()
    {
        var changes = new Func<Lab10Parameters, Lab10Parameters>[]
        {
            p => p with { Type = OptionType.Put },
            p => p with { Spot = 120 },
            p => p with { Strike = 80 },
            p => p with { Maturity = 2 },
            p => p with { Rate = -0.01 },
            p => p with { Volatility = 0.5 },
            p => p with { Measure = Lab10Measure.P },
            p => p with { Measure = Lab10Measure.P, Drift = 0.25 },
        };

        var run = new Lab10MonteCarloRun(Small, Seed.Default);
        var normals = Enumerable.Range(0, Small.Paths).Select(run.Normal).ToArray();
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            var items = run.ItemsComputed;

            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(0, parameters.ToString());
            run.ItemsComputed.ShouldBe(items);

            run.Fill(run.Max, int.MaxValue).ShouldBe(Small.Paths);
            (run.ItemsComputed - items).ShouldBe(Small.Paths, parameters.ToString());
            for (var i = 0; i < Small.Paths; i++)
            {
                Bits(run.Normal(i)).ShouldBe(Bits(normals[i]), $"path {i}");
            }

            AssertSameValues(new Lab10MonteCarloRun(parameters, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_MuUnderQOrHedgeParameter_ComputesNothing()
    {
        var changes = new Func<Lab10Parameters, Lab10Parameters>[]
        {
            p => p with { Drift = -0.2 },
            p => p with { HedgePaths = 2_000 },
            p => p with { Rebalancing = Lab10Rebalancing.Daily },
            p => p with { OwnHedgeVolatility = true, HedgeVolatility = 0.5 },
            p => p with { Cost = 0.01 },
            p => p with { Tab = Lab10Tab.Price },
            p => p with { Tab = Lab10Tab.Hedging },
        };

        var run = new Lab10MonteCarloRun(Small, Seed.Default);
        var expected = run.Snapshot(Small.Paths);
        var items = run.ItemsComputed;
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            run.Retarget(parameters, Seed.Default);

            run.Ready.ShouldBe(Small.Paths, parameters.ToString());
            run.Fill(run.Max, int.MaxValue);
            run.ItemsComputed.ShouldBe(items, parameters.ToString());
            AssertSnapshotEqual(expected, run.Snapshot(Small.Paths));
            AssertSameValues(new Lab10MonteCarloRun(parameters, Seed.Default), run);
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_ValuesFiniteOrUndefined()
    {
        var corners =
            from spot in new[] { 10.0, 300 }
            from strike in new[] { 10.0, 300 }
            from maturity in new[] { 0.0, 3 }
            from rate in new[] { -0.02, 0.10 }
            from volatility in new[] { 0.0, 1 }
            from drift in new[] { -0.2, 0.3 }
            from type in new[] { OptionType.Call, OptionType.Put }
            from measure in new[] { Lab10Measure.Q, Lab10Measure.P }
            select Defaults with
            {
                Spot = spot, Strike = strike, Maturity = maturity, Rate = rate, Volatility = volatility,
                Drift = drift, Type = type, Measure = measure, Paths = 30,
            };
        var extra =
            from type in new[] { OptionType.Call, OptionType.Put }
            from measure in new[] { Lab10Measure.Q, Lab10Measure.P }
            from p in new[]
            {
                Defaults with { Volatility = 1e-9, Maturity = 1e-9, Rate = 0, Paths = 30 },
                Defaults with { Volatility = 5e-324, Maturity = 0.04, Paths = 30 },
            }
            select p with { Type = type, Measure = measure };

        var run = Lab10MonteCarloRun.Unfilled(Defaults with { Paths = 30 }, Seed.Default);
        var count = 0;
        foreach (var parameters in corners.Concat(extra))
        {
            var what = parameters.ToString();
            run.Update(parameters, Seed.Default);
            count += 1;

            for (var i = 0; i < parameters.Paths; i++)
            {
                double.IsFinite(run.TerminalPrice(i)).ShouldBeTrue(what);
            }

            foreach (var k in new[] { 0, 1, 2, 30 })
            {
                var snapshot = run.Snapshot(k);
                AssertFiniteOrUndefined(snapshot.Estimate, what);
                AssertFiniteOrUndefined(snapshot.StandardError, what);
                AssertFiniteOrUndefined(snapshot.Error, what);
                AssertFiniteOrUndefined(snapshot.ErrorInStandardErrors, what);
                AssertFiniteOrUndefined(run.RunningEstimateAt(k), what);
                AssertFiniteOrUndefined(run.RunningStandardErrorAt(k), what);
                snapshot.Terminal.Total.ShouldBe(k, what);
            }

            var theory = run.Snapshot(0).Theory;
            double.IsFinite(theory.Price).ShouldBeTrue(what);
            double.IsFinite(theory.Expected).ShouldBeTrue(what);
            double.IsFinite(theory.PayoffStandardDeviation).ShouldBeTrue(what);
            double.IsFinite(theory.StandardErrorAt(30)).ShouldBeTrue(what);
            foreach (var x in new[] { theory.TerminalRange.Lower, theory.TerminalRange.Upper, parameters.Strike })
            {
                AssertFiniteOrUndefined(theory.TerminalDensityAt(x), what);
            }
        }

        count.ShouldBe(256 + 8);
    }

    // ---- Shared run behaviour, as Lab08RunTests (ENG-02, ENG-03, ENG-13) ----

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab10MonteCarloRun(Small, Seed.Default);

        var first = run.Snapshot(600);
        var second = run.Snapshot(600);

        first.ShouldNotBeSameAs(second);
        first.Terminal.ShouldNotBeSameAs(second.Terminal);
        first.Estimate.ShouldNotBeSameAs(second.Estimate);
        AssertSnapshotEqual(first, second);

        // The histogram is the caller's: adding to it changes no later snapshot.
        first.Terminal.Add(100);
        AssertSnapshotEqual(second, run.Snapshot(600));

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(PutUnderP, OtherSeed);
        second.Terminal.Total.ShouldBe(600);
        AssertSnapshotEqual(new Lab10MonteCarloRun(Small, Seed.Default).Snapshot(600), second);
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab10MonteCarloRun.Unfilled(Small, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(800);
        none.Progress.ShouldBe(800);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(630, int.MaxValue);
        var atReady = run.Snapshot(630);
        foreach (var k in new[] { 631, 900, 1_000 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(630);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(atReady, provisional);
        }

        foreach (var k in new[] { 0, 1, 630 })
        {
            var provisional = run.Provisional(k);
            provisional.IsProvisional.ShouldBeFalse();
            AssertSnapshotEqual(run.Snapshot(k), provisional);
        }

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(1_001)).ParamName.ShouldBe("progress");

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(630);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab10MonteCarloRun(Small, Seed.Default).Snapshot(1_000), run.Provisional(1_000));
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = PutUnderP with { Paths = 997 };
        var updated = new Lab10MonteCarloRun(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 7, 999, 1_000, 1_001, int.MaxValue })
        {
            var run = Lab10MonteCarloRun.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBe(run.Ready);
                (run.Ready - before).ShouldBe((int)Math.Min(chunk, (long)run.Max - before), $"chunk {chunk}");
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        }

        // Chunks after a model change, where every path is re-folded from the stored normals.
        var changed = parameters with { Measure = Lab10Measure.Q, Volatility = 0.6 };
        foreach (var chunk in new[] { 3, 333 })
        {
            var run = Lab10MonteCarloRun.Unfilled(parameters, Seed.Default);
            run.Fill(600, int.MaxValue);
            run.Retarget(changed, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBeGreaterThan(before, $"chunk {chunk}");
            }

            AssertSameValues(new Lab10MonteCarloRun(changed, Seed.Default), run);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab10MonteCarloRun.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        // The ceiling itself: an unfilled run holds no path buffer, so it is cheap.
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Paths = 200_000 } })
        {
            var run = Lab10MonteCarloRun.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Paths.ShouldBe(parameters.Paths);
            run.Max.ShouldBe(parameters.Paths);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Normal(0));
            run.Snapshot(0).Terminal.Total.ShouldBe(0);
        }

        Should.Throw<ArgumentNullException>(() => Lab10MonteCarloRun.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloRun.Unfilled(Small with { Paths = 0 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloRun.Unfilled(Small with { Paths = 200_001 }, Seed.Default));
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab10MonteCarloRun.Unfilled(Small, Seed.Default);
        run.Fill(700, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(700);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { Spot = 9 },
            Small with { Spot = double.NaN },
            Small with { Strike = 301 },
            Small with { Maturity = -0.1 },
            Small with { Rate = 0.11 },
            Small with { Volatility = 1.01 },
            Small with { Volatility = double.PositiveInfinity },
            Small with { Drift = -0.21 },
            Small with { Paths = 0 },
            Small with { Paths = 200_001 },
            Small with { HedgePaths = 0 },
            Small with { Cost = 0.02 },
            Small with { Measure = (Lab10Measure)2 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed), parameters.ToString());
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed), parameters.ToString());
            run.Parameters.ShouldBe(Small);
            run.Seed.ShouldBe(Seed.Default);
            run.Ready.ShouldBe(700);
            run.ItemsComputed.ShouldBe(items);
            AssertSnapshotEqual(expected, run.Snapshot(700));
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab10MonteCarloRun(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab10MonteCarloRun(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.ItemsComputed.ShouldBe(items);

        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(Small.Paths);
        AssertSameValues(new Lab10MonteCarloRun(Small, OtherSeed), run);

        // Back to the first seed: the normals are drawn again, not kept.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab10MonteCarloRun(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var parameters = Small with { Paths = 400 };
        var original = new Lab10MonteCarloRun(parameters, Seed.Default);
        var run = new Lab10MonteCarloRun(parameters, Seed.Default);

        // Growing keeps Ready and draws only the new paths.
        var items = run.ItemsComputed;
        run.Retarget(parameters with { Paths = 1_000 }, Seed.Default);
        run.Ready.ShouldBe(400);
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(600);
        for (var i = 0; i < parameters.Paths; i++)
        {
            Bits(run.TerminalPrice(i)).ShouldBe(Bits(original.TerminalPrice(i)));
        }

        // Shrinking makes Ready min(Ready, N) and computes nothing; a regrow keeps the folds.
        items = run.ItemsComputed;
        run.Update(parameters, Seed.Default);
        run.Ready.ShouldBe(400);
        run.Update(parameters with { Paths = 3 }, Seed.Default);
        run.Ready.ShouldBe(3);
        run.Update(parameters with { Paths = 1_000 }, Seed.Default);
        run.Update(parameters, Seed.Default);
        run.ItemsComputed.ShouldBe(items);

        AssertSameValues(original, run);
        foreach (var k in new[] { 0, 1, 2, 200, 400 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab10Parameters, Lab10Parameters> Change, Seed Seed)[]
        {
            (p => p with { Type = OptionType.Put, Strike = 120 }, Seed.Default),
            (p => p with { Paths = 900 }, Seed.Default),
            (p => p with { Paths = 47 }, new Seed(7)),
            (p => p with { Measure = Lab10Measure.P, Drift = 0.3 }, new Seed(7)),
            (p => p with { Paths = 2 }, new Seed(7)),
            (p => p with { Volatility = 0, Paths = 1_000 }, new Seed(7)),
            (p => p with { Drift = -0.2, Tab = Lab10Tab.Hedging, Cost = 0.005 }, Seed.Default),
            (p => p with { Maturity = 0, Paths = 1 }, new Seed(0xdeadbeef)),
            (p => p with { Maturity = 3, Volatility = 1, Paths = 713 }, new Seed(0xdeadbeef)),
            (p => p with { Measure = Lab10Measure.Q, Paths = 999 }, new Seed(0xdeadbeef)),
            (p => p with { Rate = -0.02, Spot = 300, Paths = 1_000 }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab10MonteCarloRun(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab10MonteCarloRun(parameters, seed);
            AssertSameValues(fresh, run);
            foreach (var k in new[] { 0, 1, parameters.Paths / 2, parameters.Paths })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-033).
    // Doubles are compared at relative 1e-12, counts exactly after a golden-margin assert: no S_T
    // within 1e-9 relative of a histogram edge or of the strike.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(Defaults, GoldenDefaults.Paths, GoldenDefaults.At, GoldenDefaults.Theory);

    [Fact]
    public void Snapshot_PutUnderP_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(PutUnderP, GoldenPutUnderP.Paths, GoldenPutUnderP.At, GoldenPutUnderP.Theory);

    // ---- Statistical tests (LAB10-4) ----

    // The pooled estimate over seeds 0..9 at the defaults (200 000 paths) within 4 SE of the price.
    [Fact]
    public void Snapshot_PooledEstimateWithinFourStandardErrorsOfPrice()
    {
        var pooled = QPool.Value;
        var theory = Lab10MonteCarloTheory.For(Defaults);
        Math.Abs(pooled.Estimate - theory.Price).ShouldBeLessThanOrEqualTo(
            4 * theory.StandardErrorAt(pooled.Count), $"estimate {pooled.Estimate:R} against {theory.Price:R}");
    }

    // Under P with mu 0.2: within 4 SE of the expected discounted payoff.
    [Fact]
    public void Snapshot_PooledEstimateUnderPWithinFourStandardErrorsOfExpected()
    {
        var pooled = PPool.Value;
        var theory = Lab10MonteCarloTheory.For(PPoolParameters);
        theory.Expected.ShouldBeGreaterThan(theory.Price + 8 * theory.StandardErrorAt(pooled.Count));
        Math.Abs(pooled.Estimate - theory.Expected).ShouldBeLessThanOrEqualTo(
            4 * theory.StandardErrorAt(pooled.Count), $"estimate {pooled.Estimate:R} against {theory.Expected:R}");
    }

    // Each of the 42 terminal cells (below, 40 bins, above) within 4 binomial SE of its lognormal mass.
    [Fact]
    public void Snapshot_PooledTerminalBinsWithinFourBinomialStandardErrors()
    {
        var pooled = QPool.Value;
        var (lower, upper) = Lab10MonteCarloTheory.For(Defaults).TerminalRange;
        var edges = new ContinuousHistogram(lower, upper, Lab10.TerminalBinCount);
        var v = Defaults.Volatility * Math.Sqrt(Defaults.Maturity);
        var a = Math.Log(Defaults.Spot) + (Defaults.Rate - 0.5 * Defaults.Volatility * Defaults.Volatility) * Defaults.Maturity;
        var cdf = new double[Lab10.TerminalBinCount + 1];
        for (var e = 0; e <= Lab10.TerminalBinCount; e++)
        {
            cdf[e] = Normal.Cdf((Math.Log(edges.Edge(e)) - a) / v);
        }

        pooled.Cells.Sum().ShouldBe(pooled.Count);
        for (var cell = 0; cell < pooled.Cells.Length; cell++)
        {
            var expected = cell == 0 ? cdf[0]
                : cell == Lab10.TerminalBinCount + 1 ? 1 - cdf[Lab10.TerminalBinCount]
                : cdf[cell] - cdf[cell - 1];
            var share = (double)pooled.Cells[cell] / pooled.Count;
            Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(
                4 * Math.Sqrt(expected * (1 - expected) / pooled.Count), $"cell {cell}: {share:R} against {expected:R}");
        }
    }

    // ---- Pinned-value and pool helpers ----

    // A path's Z and S_T.
    private sealed record GoldenPath(int Path, double Normal, double Terminal);

    // Every snapshot value at progress P; null for an undefined value: needing 2 paths below 2, no
    // spread from 2 (all payoffs equal).
    private sealed record GoldenAt(
        int P, double Estimate, double? StandardError, double Error, double? ErrorInStandardErrors,
        long[] Counts, long Below, long Above, int InTheMoney);

    private sealed record GoldenTheory(double Price, double Expected, double PayoffStandardDeviation, double Lower, double Upper);

    private sealed record Golden(GoldenPath[] Paths, GoldenAt[] At, GoldenTheory Theory);

    private static void AssertMatchesGolden(Lab10Parameters parameters, GoldenPath[] paths, GoldenAt[] at, GoldenTheory theory)
    {
        var run = new Lab10MonteCarloRun(parameters, Seed.Default);
        var n = parameters.Paths;
        int[] progress = [1, 2, n / 2, n];

        paths.Select(g => g.Path).ShouldBe([0, 1, n - 1]);
        foreach (var golden in paths)
        {
            Close(run.Normal(golden.Path), golden.Normal, what: $"Z {golden.Path}");
            Close(run.TerminalPrice(golden.Path), golden.Terminal, what: $"S_T {golden.Path}");
        }

        var snapshotTheory = run.Snapshot(0).Theory;
        Close(snapshotTheory.Price, theory.Price, what: "price");
        Close(snapshotTheory.Expected, theory.Expected, what: "expected");
        Close(snapshotTheory.PayoffStandardDeviation, theory.PayoffStandardDeviation, what: "payoff sd");
        Close(snapshotTheory.TerminalRange.Lower, theory.Lower, what: "range lower");
        Close(snapshotTheory.TerminalRange.Upper, theory.Upper, what: "range upper");

        // Golden margin: no S_T near a histogram edge or the strike.
        var edges = run.Snapshot(0).Terminal;
        for (var i = 0; i < n; i++)
        {
            var s = run.TerminalPrice(i);
            NearEdge(s, parameters.Strike).ShouldBeFalse($"S_T {s:R} near the strike");
            for (var e = 0; e <= Lab10.TerminalBinCount; e++)
            {
                NearEdge(s, edges.Edge(e)).ShouldBeFalse($"S_T {s:R} near edge {e}");
            }
        }

        at.Select(g => g.P).ShouldBe(progress);
        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"k = {golden.P}";
            snapshot.Prefix.ShouldBe(golden.P, what);
            Close(snapshot.Estimate.Value, golden.Estimate, what: $"{what}, estimate");
            Close(snapshot.Error.Value, golden.Error, what: $"{what}, error");
            UndefinedReason reason = golden.P < 2 ? new NeedsAtLeastObservations(2) : new NoSpread();
            CloseOrUndefined(snapshot.StandardError, golden.StandardError, reason, $"{what}, se");
            CloseOrUndefined(snapshot.ErrorInStandardErrors, golden.ErrorInStandardErrors, reason, $"{what}, error in se");
            snapshot.Terminal.Counts.ToArray().ShouldBe(golden.Counts, $"{what}, counts");
            snapshot.Terminal.Below.ShouldBe(golden.Below, $"{what}, below");
            snapshot.Terminal.Above.ShouldBe(golden.Above, $"{what}, above");
            snapshot.Terminal.Total.ShouldBe(golden.P, $"{what}, total");
            snapshot.InTheMoney.ShouldBe(golden.InTheMoney, $"{what}, in the money");
        }
    }

    private static void CloseOrUndefined(Estimate actual, double? expected, UndefinedReason reason, string what)
    {
        if (expected is { } value)
        {
            Close(actual.Value, value, what: what);
        }
        else
        {
            actual.Reason.ShouldBe(reason, what);
        }
    }

    // Within 1e-9 relative of an edge.
    private static bool NearEdge(double x, double edge) =>
        Math.Abs(x - edge) <= 1e-9 * Math.Max(1, Math.Abs(edge));

    private const int PooledSeeds = 10;

    private static readonly Lab10Parameters PPoolParameters = Defaults with { Measure = Lab10Measure.P, Drift = 0.2 };

    // Two pools, each paid once and shared by the statistical tests.
    private static readonly Lazy<PooledRun> QPool = new(() => RunPooled(Defaults));

    private static readonly Lazy<PooledRun> PPool = new(() => RunPooled(PPoolParameters));

    private sealed record PooledRun(int Count, double Estimate, long[] Cells);

    // Every path over seeds 0..9: the pooled estimate (equal N per seed, so the mean of the
    // estimates) and the terminal cells (below, 40 bins, above) summed over seeds.
    private static PooledRun RunPooled(Lab10Parameters parameters)
    {
        var run = Lab10MonteCarloRun.Unfilled(parameters, new Seed(0));
        var sum = 0.0;
        var cells = new long[Lab10.TerminalBinCount + 2];
        for (var s = 0; s < PooledSeeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var snapshot = run.Snapshot(parameters.Paths);
            sum += snapshot.Estimate.Value;
            cells[0] += snapshot.Terminal.Below;
            for (var b = 0; b < Lab10.TerminalBinCount; b++)
            {
                cells[b + 1] += snapshot.Terminal.Counts[b];
            }

            cells[Lab10.TerminalBinCount + 1] += snapshot.Terminal.Above;
        }

        return new PooledRun(PooledSeeds * parameters.Paths, sum / PooledSeeds, cells);
    }

    private static void AssertFiniteOrUndefined(Estimate estimate, string what)
    {
        if (estimate.IsDefined)
        {
            double.IsFinite(estimate.Value).ShouldBeTrue(what);
        }
        else
        {
            estimate.Reason.ShouldNotBeNull(what);
        }
    }

    // The same inputs, ready prefix and every ready value of every path and prefix, bitwise.
    private static void AssertSameValues(Lab10MonteCarloRun expected, Lab10MonteCarloRun actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Paths.ShouldBe(expected.Paths);
        actual.Ready.ShouldBe(expected.Ready);
        for (var i = 0; i < expected.Ready; i++)
        {
            Bits(actual.Normal(i)).ShouldBe(Bits(expected.Normal(i)), $"Z {i}");
            Bits(actual.TerminalPrice(i)).ShouldBe(Bits(expected.TerminalPrice(i)), $"S_T {i}");
        }

        for (var k = 0; k <= expected.Ready; k++)
        {
            AssertEstimateEqual(expected.RunningEstimateAt(k), actual.RunningEstimateAt(k), $"estimate {k}");
            AssertEstimateEqual(expected.RunningStandardErrorAt(k), actual.RunningStandardErrorAt(k), $"se {k}");
        }

        AssertSnapshotEqual(expected.Snapshot(expected.Ready), actual.Snapshot(actual.Ready));
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab10MonteCarloSnapshot expected, Lab10MonteCarloSnapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab10MonteCarloSnapshot expected, Lab10MonteCarloSnapshot actual)
    {
        AssertEstimateEqual(expected.Estimate, actual.Estimate, "estimate");
        AssertEstimateEqual(expected.StandardError, actual.StandardError, "se");
        AssertEstimateEqual(expected.Error, actual.Error, "error");
        AssertEstimateEqual(expected.ErrorInStandardErrors, actual.ErrorInStandardErrors, "error in se");
        actual.Terminal.Counts.ToArray().ShouldBe(expected.Terminal.Counts.ToArray(), "counts");
        Bits(actual.Terminal.Edge(0)).ShouldBe(Bits(expected.Terminal.Edge(0)), "lower");
        Bits(actual.Terminal.Edge(Lab10.TerminalBinCount)).ShouldBe(Bits(expected.Terminal.Edge(Lab10.TerminalBinCount)), "upper");
        actual.Terminal.Below.ShouldBe(expected.Terminal.Below, "below");
        actual.Terminal.Above.ShouldBe(expected.Terminal.Above, "above");
        actual.Terminal.Total.ShouldBe(expected.Terminal.Total, "total");
        actual.InTheMoney.ShouldBe(expected.InTheMoney, "in the money");
        actual.Theory.ShouldBe(expected.Theory, "theory");
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static double ReferenceNormal(Seed seed, int i) =>
        new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab10", "mc"), (ulong)i)).NextNormal();

    // S_T = S0 exp((b - sigma^2 / 2) T + sigma sqrt(T) Z) with b = r under Q and mu under P.
    private static double ReferenceTerminal(Lab10Parameters p, double z)
    {
        var b = p.Measure == Lab10Measure.P ? p.Drift : p.Rate;
        return p.Spot * Math.Exp((b - 0.5 * p.Volatility * p.Volatility) * p.Maturity + p.Volatility * Math.Sqrt(p.Maturity) * z);
    }

    // e^(-rT) payoff(S_T) of every ready path, in path order.
    private static double[] DiscountedPayoffs(Lab10MonteCarloRun run)
    {
        var p = run.Parameters;
        var discount = Math.Exp(-p.Rate * p.Maturity);
        return Enumerable.Range(0, run.Ready)
            .Select(i => run.TerminalPrice(i))
            .Select(s => discount * (p.Type == OptionType.Call ? Math.Max(s - p.Strike, 0.0) : Math.Max(p.Strike - s, 0.0)))
            .ToArray();
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static void Close(double actual, double expected, double relative = 1e-12, string? what = null)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance, what);
    }

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }

    // Defaults on tab B (N 20 000) and put, s0 80, strike 100, maturity 2, rate -0.01, sigma 0.35,
    // measure p, mu 0.15, N 50: paths 0, 1 and N - 1 and the snapshots at 1, 2, N / 2 and N.
    private static readonly Golden GoldenDefaults = new(
        [
            new GoldenPath(0, -2.2746859648898434, 64.08645255607051),
            new GoldenPath(1, -0.3446185855986335, 94.2778684287616),
            new GoldenPath(19999, 0.4003712666809491, 109.42555328126198),
        ],
        [
            new GoldenAt(1, 0, null, 9.413403383853016, null,
                [0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 0),
            new GoldenAt(2, 0, 0, 9.413403383853016, null,
                [0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 0),
            new GoldenAt(10000, 9.347709803680042, 0.13954556128128506, 0.06569358017297411, 0.4707679668904274,
                [14, 44, 64, 105, 176, 245, 346, 405, 490, 553, 634, 639, 638, 660, 647, 586, 574, 495, 427, 379, 356, 292, 230, 208, 183, 145, 98, 75, 78, 54, 34, 23, 28, 16, 12, 9, 4, 3, 8, 2], 12, 9, 5167),
            new GoldenAt(20000, 9.398436470984006, 0.09862721881157502, 0.014966912869009974, 0.15175235649302765,
                [37, 79, 138, 200, 332, 475, 651, 843, 955, 1116, 1190, 1286, 1308, 1333, 1278, 1177, 1146, 999, 911, 802, 709, 582, 479, 422, 352, 264, 196, 159, 139, 96, 71, 49, 63, 27, 28, 20, 12, 6, 18, 8], 30, 14, 10417),
        ],
        new GoldenTheory(9.413403383853016, 9.413403383853016, 14.11088091379828, 54.441336353517244, 187.39461746530867));

    private static readonly Golden GoldenPutUnderP = new(
        [
            new GoldenPath(0, -2.2746859648898434, 30.988449091074028),
            new GoldenPath(1, -0.3446185855986335, 80.55572149981882),
            new GoldenPath(49, -2.008167431836297, 35.35834627756219),
        ],
        [
            new GoldenAt(1, 70.40567671461095, null, 53.498113600620805, null,
                [1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 1),
            new GoldenAt(2, 45.12137784817462, 25.28429886643633, 28.213814734184474, 1.115863045411037,
                [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 2),
            new GoldenAt(25, 22.76909345674708, 5.256057802544339, 5.861530342756936, 1.1151951829600317,
                [2, 1, 3, 2, 2, 2, 1, 3, 2, 2, 0, 1, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 14),
            new GoldenAt(50, 20.971027307484903, 3.59194831325311, 4.0634641934947595, 1.1312702297251636,
                [3, 2, 7, 2, 4, 5, 2, 3, 3, 5, 4, 2, 1, 1, 0, 1, 1, 0, 1, 0, 0, 0, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0, 26),
        ],
        new GoldenTheory(30.848698363943015, 16.907563113990143, 21.003431132492597, 20.695984196479394, 441.030303306579));
}
