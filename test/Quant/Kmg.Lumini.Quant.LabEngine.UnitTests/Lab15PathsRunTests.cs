using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's Paths run (spec Q-068 Domain items 1-5): the per-path streams, full-truncation Euler in
// the pinned log-price form, the stored Y_T, flags and 50 full paths, the accessors, Fill in whole
// paths, Retarget and the check's running fold. Values the run computes by the same IEEE
// operations as a test's reference are compared bitwise; values checked against an independent
// formula (a two-pass mean or standard deviation) at relative 1e-12, or absolute 1e-12 near zero.
// Sizes follow the spec's rule: paths <= 200 and steps 12..52.
public class Lab15PathsRunTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // 120 paths of 24 steps.
    private static readonly Lab15Parameters Small = Defaults with { Paths = 120, StepsPerYear = 24 };

    // The try-variance-hits-zero item's model, at 12 steps: many variance paths reach 0.
    private static readonly Lab15Parameters HitsZero = Small with { VolOfVol = 1, MeanReversion = 1, StepsPerYear = 12 };

    // ---- Streams and the scheme ----

    [Fact]
    public void Paths_UseTheLab15PathsStreamItemI_TwoNormalsPerStepInOrder()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        AssertDrawnPathsBitwise(Small, Seed.Default, run);
        AssertCheckBitwise(Small, Seed.Default, run.Snapshot(Small.Paths), "beyond the drawn paths");

        // Step 1 of path 0 from the first two normals of item 0, Z1 first, then Z2.
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab15", "paths"), 0));
        var z1 = generator.NextNormal();
        var z2 = generator.NextNormal();
        var dt = Small.Maturity / 24;
        Bits(run.Variance(0, 1)).ShouldBe(Bits(FirstVariance(Small, dt, z1, z2)));
        Bits(run.Variance(0, 1)).ShouldNotBe(Bits(FirstVariance(Small, dt, z2, z1)));

        // No model parameter enters a draw: another model reads the same streams.
        var other = Small with { InitialVariance = 0.09, VolOfVol = 0.8, Correlation = 0.4, Maturity = 2 };
        var otherRun = new Lab15PathsRun(other, Seed.Default);
        AssertDrawnPathsBitwise(other, Seed.Default, otherRun);
        AssertCheckBitwise(other, Seed.Default, otherRun.Snapshot(other.Paths), "other model");

        var reseeded = new Lab15PathsRun(Small, OtherSeed);
        AssertDrawnPathsBitwise(Small, OtherSeed, reseeded);
        reseeded.Spot(0, 1).ShouldNotBe(run.Spot(0, 1));
    }

    [Fact]
    public void Step_IsFullTruncationEulerInLogPrice()
    {
        var p = Small with { Spot = 80, Rate = 0.05 };
        var run = new Lab15PathsRun(p, Seed.Default);
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab15", "paths"), 3));
        var dt = p.Maturity / 24;
        var complement = Math.Sqrt(1 - p.Correlation * p.Correlation);

        // Two steps by hand: Y and v from Y_0 = 0, v_0 = v0, x_n = ln S0 + r (n dt) + Y_n.
        var y = 0.0;
        var v = p.InitialVariance;
        Bits(run.Spot(3, 0)).ShouldBe(Bits(p.Spot));
        Bits(run.Variance(3, 0)).ShouldBe(Bits(p.InitialVariance));
        for (var n = 1; n <= 2; n++)
        {
            var z1 = generator.NextNormal();
            var z2 = generator.NextNormal();
            var positive = Math.Max(v, 0);
            y = y + (-positive / 2) * dt + Math.Sqrt(positive * dt) * z1;
            v = v + p.MeanReversion * (p.LongRunVariance - positive) * dt
                + p.VolOfVol * Math.Sqrt(positive * dt) * (p.Correlation * z1 + complement * z2);
            Bits(run.Spot(3, n)).ShouldBe(Bits(Math.Exp(Math.Log(p.Spot) + p.Rate * (n * dt) + y)), $"spot {n}");
            Bits(run.Variance(3, n)).ShouldBe(Bits(Math.Max(v, 0)), $"variance {n}");
        }

        // Y depends on neither s0 nor rate: another spot and rate give the same Y.
        var reference = ReferencePath(Small, Seed.Default, 3);
        for (var n = 1; n <= 24; n++)
        {
            Bits(run.Spot(3, n)).ShouldBe(Bits(Math.Exp(Math.Log(p.Spot) + p.Rate * (n * dt) + reference.Y[n])), $"step {n}");
        }
    }

    [Fact]
    public void Variance_BelowZero_OnlyPositivePartEntersNextStep()
    {
        var run = new Lab15PathsRun(HitsZero, Seed.Default);
        var dt = run.TimeStep;
        var found = 0;
        for (var j = 0; j < Lab15.DrawnPathCount; j++)
        {
            var reference = ReferencePath(HitsZero, Seed.Default, j);
            for (var n = 1; n < run.StepCount; n++)
            {
                if (reference.RawVariance[n] >= 0)
                {
                    continue;
                }

                // v+ = 0: Y does not move and v moves by kappa theta dt only.
                found += 1;
                Bits(reference.Y[n + 1]).ShouldBe(Bits(reference.Y[n]), $"path {j}, step {n}");
                Bits(run.Spot(j, n + 1)).ShouldBe(
                    Bits(Math.Exp(Math.Log(HitsZero.Spot) + HitsZero.Rate * ((n + 1) * dt) + reference.Y[n])),
                    $"path {j}, step {n}");
                Bits(run.Variance(j, n + 1)).ShouldBe(
                    Bits(Math.Max(reference.RawVariance[n] + HitsZero.MeanReversion * HitsZero.LongRunVariance * dt, 0)),
                    $"path {j}, step {n}");
            }
        }

        found.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Variance_ShowsPositivePart()
    {
        var run = new Lab15PathsRun(HitsZero, Seed.Default);
        var negative = 0;
        for (var j = 0; j < Lab15.DrawnPathCount; j++)
        {
            var reference = ReferencePath(HitsZero, Seed.Default, j);
            for (var n = 0; n <= run.StepCount; n++)
            {
                run.Variance(j, n).ShouldBeGreaterThanOrEqualTo(0);
                Bits(run.Variance(j, n)).ShouldBe(Bits(Math.Max(reference.RawVariance[n], 0)), $"path {j}, step {n}");
                negative += reference.RawVariance[n] < 0 ? 1 : 0;
            }
        }

        negative.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ReachedZero_IsAnyVarianceAtOrBelowZero()
    {
        var run = new Lab15PathsRun(HitsZero, Seed.Default);
        var reached = 0;
        for (var j = 0; j < Lab15.DrawnPathCount; j++)
        {
            var reference = ReferencePath(HitsZero, Seed.Default, j);
            var expected = reference.RawVariance.Skip(1).Any(v => v <= 0);
            run.ReachedZero(j).ShouldBe(expected, $"path {j}");
            reached += expected ? 1 : 0;
        }

        reached.ShouldBeInRange(1, Lab15.DrawnPathCount - 1);

        // The share over every path counts the same flags.
        var flags = Enumerable.Range(0, HitsZero.Paths).Count(i => ReferencePath(HitsZero, Seed.Default, i).ReachedZero);
        Bits(run.Snapshot(HitsZero.Paths).ZeroVarianceShare.Value).ShouldBe(Bits((double)flags / HitsZero.Paths));
    }

    [Fact]
    public void SpotVarianceAccessors_IndexOutOfRange_Throw()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(0, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Variance(0, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.ReachedZero(0)).ParamName.ShouldBe("path");

        run.Fill(30, int.MaxValue);
        Should.NotThrow(() => run.Spot(29, 24));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(30, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(-1, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(0, -1)).ParamName.ShouldBe("step");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(0, 25)).ParamName.ShouldBe("step");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Variance(30, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Variance(0, 25)).ParamName.ShouldBe("step");
        Should.Throw<ArgumentOutOfRangeException>(() => run.ReachedZero(30)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.ReachedZero(-1)).ParamName.ShouldBe("path");

        run.Fill(run.Max, int.MaxValue);
        Should.NotThrow(() => run.ReachedZero(49));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(50, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Variance(50, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.ReachedZero(50)).ParamName.ShouldBe("path");
    }

    [Fact]
    public void StepCount_IsRoundedStepsPerYearTimesMaturity_AtLeastOne()
    {
        Lab15.StepCount(1, 252).ShouldBe(252);
        Lab15.StepCount(3, 504).ShouldBe(1_512);
        Lab15.StepCount(0.5, 13).ShouldBe(7);
        Lab15.StepCount(0.1, 12).ShouldBe(1);
        Lab15.StepCount(0.01, 12).ShouldBe(1);
        Lab15.StepCount(1.0 / 3, 252).ShouldBe(84);
        Lab15.StepCount(0.1, 504).ShouldBe(50);

        var parameters = Small with { Maturity = 0.5, StepsPerYear = 13 };
        var run = Lab15PathsRun.Unfilled(parameters, Seed.Default);
        run.StepCount.ShouldBe(7);
        Bits(run.TimeStep).ShouldBe(Bits(0.5 / 7));
    }

    [Fact]
    public void StepCount_InvalidArguments_Throw()
    {
        foreach (var maturity in new[] { 0.0, -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Lab15.StepCount(maturity, 252)).ParamName.ShouldBe("maturity");
        }

        foreach (var steps in new[] { 0, -5, int.MinValue })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Lab15.StepCount(1, steps)).ParamName.ShouldBe("stepsPerYear");
        }
    }

    [Fact]
    public void DrawnPaths_AreTheFirstFiftyWithStepCountPlusOnePoints()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var k in new[] { 0, 1, 49, 50, 51, 120 })
        {
            run.Snapshot(k).DrawnPathCount.ShouldBe(Math.Min(50, k), $"k {k}");
        }

        // Points 0..StepCount of each of the first 50 paths, and no more.
        Should.NotThrow(() => run.Spot(49, run.StepCount));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(49, run.StepCount + 1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Spot(50, 0));
        AssertDrawnPathsBitwise(Small, Seed.Default, run);

        var partial = Lab15PathsRun.Unfilled(Small, Seed.Default);
        partial.Fill(30, int.MaxValue);
        partial.Snapshot(30).DrawnPathCount.ShouldBe(30);
        partial.Provisional(100).DrawnPathCount.ShouldBe(30);
    }

    // ---- The check ----

    [Fact]
    public void CheckEstimate_IsDiscountedPayoffMeanOverThePrefix()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var k in new[] { 1, 2, 57, 120 })
        {
            var (mean, _) = TwoPass(Payoffs(Small, Seed.Default, k));
            Close(run.Snapshot(k).CheckEstimate.Value, mean, $"k {k}");
        }
    }

    [Fact]
    public void CheckStandardError_IsSampleSdOverRootK()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var k in new[] { 2, 3, 57, 120 })
        {
            var (_, variance) = TwoPass(Payoffs(Small, Seed.Default, k));
            Close(run.Snapshot(k).CheckStandardError.Value, Math.Sqrt(variance) / Math.Sqrt(k), $"k {k}");
        }
    }

    [Fact]
    public void CheckError_IsAbsoluteDifferenceAndRatioOverStandardError()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var k in new[] { 1, 2, 57, 120 })
        {
            var snapshot = run.Snapshot(k);
            var error = Math.Abs(snapshot.CheckEstimate.Value - snapshot.CheckPrice);
            Bits(snapshot.CheckError.Value).ShouldBe(Bits(error), $"k {k}");
            if (k >= 2)
            {
                Bits(snapshot.CheckErrorInStandardErrors.Value)
                    .ShouldBe(Bits(error / snapshot.CheckStandardError.Value), $"k {k}");
            }
        }
    }

    [Fact]
    public void Check_AtZeroOrOnePath_IsUndefinedWithReason()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);

        var none = run.Snapshot(0);
        none.CheckEstimate.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        none.CheckError.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        none.CheckStandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        none.CheckErrorInStandardErrors.Reason.ShouldBe(new NeedsAtLeastObservations(2));

        var one = run.Snapshot(1);
        one.CheckEstimate.IsDefined.ShouldBeTrue();
        one.CheckError.IsDefined.ShouldBeTrue();
        one.CheckStandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        one.CheckErrorInStandardErrors.Reason.ShouldBe(new NeedsAtLeastObservations(2));

        var two = run.Snapshot(2);
        two.CheckStandardError.IsDefined.ShouldBeTrue();
        two.CheckErrorInStandardErrors.IsDefined.ShouldBeTrue();

        // An unfilled run gives the same at 0.
        var unfilled = Lab15PathsRun.Unfilled(Small, Seed.Default).Snapshot(0);
        unfilled.CheckEstimate.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        unfilled.CheckStandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void CheckErrorInStandardErrors_ZeroStandardError_IsUndefinedNoSpread()
    {
        // A 5 % volatility over 0.1 years never reaches K* = 2 S0: every payoff is 0.
        var parameters = Small with
        {
            InitialVariance = 0.0025, LongRunVariance = 0.0025, VolOfVol = 0.01, Maturity = 0.1,
            CheckMoneyness = 2, StepsPerYear = 12,
        };
        var snapshot = new Lab15PathsRun(parameters, Seed.Default).Snapshot(parameters.Paths);

        snapshot.CheckEstimate.Value.ShouldBe(0.0);
        snapshot.CheckStandardError.Value.ShouldBe(0.0);
        snapshot.CheckError.Value.ShouldBe(Math.Abs(snapshot.CheckPrice));
        snapshot.CheckErrorInStandardErrors.Reason.ShouldBe(new NoSpread());
    }

    [Fact]
    public void CheckPrice_EqualsTheorySemiClosedForm()
    {
        foreach (var parameters in new[] { Small, Small with { CheckMoneyness = 0.8 }, Small with { CheckMoneyness = 1.5, Maturity = 2 } })
        {
            var run = new Lab15PathsRun(parameters, Seed.Default);
            var price = Lab15Theory.For(parameters).CheckPrice;
            run.Snapshot(0).CheckPrice.ShouldBe(price, parameters.ToString());
            run.Snapshot(parameters.Paths).CheckPrice.ShouldBe(price, parameters.ToString());
        }
    }

    // ---- Updates ----

    [Fact]
    public void Retarget_KstarChange_ResimulatesNothingAndMovesTheCheck()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        var before = run.Snapshot(Small.Paths);
        var items = run.ItemsComputed;
        var refolded = run.PathsRefolded;

        var parameters = Small with { CheckMoneyness = 1.1 };
        run.Retarget(parameters, Seed.Default);
        run.Ready.ShouldBe(Small.Paths);
        run.Simulated.ShouldBe(Small.Paths);
        run.ItemsComputed.ShouldBe(items);

        var after = run.Snapshot(Small.Paths);
        (run.PathsRefolded - refolded).ShouldBe(Small.Paths);
        run.ItemsComputed.ShouldBe(items);
        after.CheckEstimate.Value.ShouldNotBe(before.CheckEstimate.Value);
        after.CheckPrice.ShouldNotBe(before.CheckPrice);
        after.LogTerminal.Counts.ToArray().ShouldBe(before.LogTerminal.Counts.ToArray());
        AssertSnapshotEqual(new Lab15PathsRun(parameters, Seed.Default).Snapshot(Small.Paths), after);
    }

    [Fact]
    public void Fill_AfterKstarChange_ExtendsAFoldAtTheNewStrike()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        run.Fill(60, int.MaxValue);
        var items = run.ItemsComputed;
        var refolded = run.PathsRefolded;

        var parameters = Small with { CheckMoneyness = 0.9 };
        run.Retarget(parameters, Seed.Default);
        run.Fill(run.Max, int.MaxValue).ShouldBe(Small.Paths);

        // The 60 ready paths refolded at the new strike first, then 60 simulated.
        (run.PathsRefolded - refolded).ShouldBe(60);
        (run.ItemsComputed - items).ShouldBe(60L * run.StepCount);
        AssertSameValues(new Lab15PathsRun(parameters, Seed.Default), run);
    }

    [Fact]
    public void Update_S0OrRateChange_SimulatesNothingAndEqualsNewRun()
    {
        var changes = new Func<Lab15Parameters, Lab15Parameters>[]
        {
            p => p with { Spot = 150 },
            p => p with { Rate = -0.02 },
            p => p with { Spot = 10, Rate = 0.1 },
        };

        var run = new Lab15PathsRun(Small, Seed.Default);
        var items = run.ItemsComputed;
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, Seed.Default);

            run.ItemsComputed.ShouldBe(items, parameters.ToString());
            run.Simulated.ShouldBe(Small.Paths, parameters.ToString());
            var fresh = new Lab15PathsRun(parameters, Seed.Default);
            AssertSameValues(fresh, run);
            AssertDrawnPathsEqual(fresh, run);
        }
    }

    [Fact]
    public void Snapshot_AtReady_ReadsTheRunningFold()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);

        run.Snapshot(70);
        run.Provisional(100);
        run.Provisional(70);
        run.PathsRefolded.ShouldBe(0);

        // Below Ready the prefix is refolded from the stored Y_T, and nothing is simulated.
        var items = run.ItemsComputed;
        AssertCheckBitwise(Small, Seed.Default, run.Snapshot(30), "k 30");
        run.PathsRefolded.ShouldBe(30);
        run.ItemsComputed.ShouldBe(items);
        run.Ready.ShouldBe(70);

        // A stale fold is refolded once by a snapshot at Ready, which keeps it.
        run.Retarget(Small with { CheckMoneyness = 1.2 }, Seed.Default);
        run.Snapshot(70);
        run.PathsRefolded.ShouldBe(100);
        run.Snapshot(70);
        run.Provisional(90);
        run.PathsRefolded.ShouldBe(100);
        run.ItemsComputed.ShouldBe(items);
    }

    [Fact]
    public void Retarget_ModelOrStepsChange_ResetsReadyAndResimulates()
    {
        var changes = new Func<Lab15Parameters, Lab15Parameters>[]
        {
            p => p with { InitialVariance = 0.09 },
            p => p with { LongRunVariance = 0.01 },
            p => p with { MeanReversion = 5 },
            p => p with { VolOfVol = 0.9 },
            p => p with { Correlation = 0.3 },
            p => p with { Maturity = 2 },
            p => p with { StepsPerYear = 12 },
            p => p with { StepsPerYear = 52, Maturity = 0.5 },
        };

        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            var items = run.ItemsComputed;

            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(0, parameters.ToString());
            run.Simulated.ShouldBe(0, parameters.ToString());
            run.ItemsComputed.ShouldBe(items);

            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - items).ShouldBe((long)parameters.Paths * run.StepCount, parameters.ToString());
            var fresh = new Lab15PathsRun(parameters, Seed.Default);
            AssertSameValues(fresh, run);
            AssertDrawnPathsEqual(fresh, run);
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Simulated.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.ItemsComputed.ShouldBe(items);

        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe((long)Small.Paths * run.StepCount);
        AssertSameValues(new Lab15PathsRun(Small, OtherSeed), run);

        // Back to the first seed: every path is simulated again.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(2L * Small.Paths * run.StepCount);
        AssertSameValues(new Lab15PathsRun(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_PathsShrunkThenRegrown_SimulatesNothing()
    {
        var parameters = Small with { Paths = 200 };
        var run = new Lab15PathsRun(parameters, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(parameters with { Paths = 100 }, Seed.Default);
        run.Ready.ShouldBe(100);
        run.Simulated.ShouldBe(200);
        run.Fill(run.Max, int.MaxValue).ShouldBe(100);
        AssertSameValues(new Lab15PathsRun(parameters with { Paths = 100 }, Seed.Default), run);

        // Regrown: Ready is kept and the paths up to Simulated are refolded, not simulated.
        run.Retarget(parameters, Seed.Default);
        run.Ready.ShouldBe(100);
        var refolded = run.PathsRefolded;
        run.Fill(run.Max, int.MaxValue).ShouldBe(200);
        (run.PathsRefolded - refolded).ShouldBe(100);
        run.ItemsComputed.ShouldBe(items);
        AssertSameValues(new Lab15PathsRun(parameters, Seed.Default), run);
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var parameters = Small with { Paths = 130 };
        var original = new Lab15PathsRun(parameters, Seed.Default);
        var run = new Lab15PathsRun(parameters, Seed.Default);

        // Growing keeps Ready and simulates only the new paths.
        var items = run.ItemsComputed;
        run.Retarget(parameters with { Paths = 200 }, Seed.Default);
        run.Ready.ShouldBe(130);
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(70L * run.StepCount);

        items = run.ItemsComputed;
        run.Update(parameters with { Paths = 100 }, Seed.Default);
        run.Update(parameters with { Paths = 200 }, Seed.Default);
        run.Update(parameters, Seed.Default);
        run.ItemsComputed.ShouldBe(items);

        AssertSameValues(original, run);
        foreach (var k in new[] { 0, 1, 2, 50, 77, 130 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab15Parameters, Lab15Parameters> Change, Seed Seed)[]
        {
            (p => p with { Spot = 150, CheckMoneyness = 0.7 }, Seed.Default),
            (p => p with { Paths = 190 }, Seed.Default),
            (p => p with { Paths = 101 }, new Seed(7)),
            (p => p with { Tab = Lab15Tab.Paths, StepsPerYear = 52 }, new Seed(7)),
            (p => p with { VolOfVol = 1.5, MeanReversion = 0.1, Paths = 150 }, new Seed(7)),
            (p => p with { Rate = 0.1, Correlation = 0.95 }, Seed.Default),
            (p => p with { Maturity = 0.1, StepsPerYear = 12 }, new Seed(0xdeadbeef)),
            (p => p with { Maturity = 3, InitialVariance = 0.25, Paths = 113 }, new Seed(0xdeadbeef)),
            (p => p with { Tab = Lab15Tab.Smile }, new Seed(0xdeadbeef)),
            (p => p with { LongRunVariance = 0.0025, Spot = 10, Paths = 100, StepsPerYear = 16 }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab15PathsRun(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab15PathsRun(parameters, seed);
            AssertSameValues(fresh, run);
            AssertDrawnPathsEqual(fresh, run);
        }
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Small with { Paths = 197 };
        var updated = new Lab15PathsRun(parameters, Seed.Default);

        foreach (var chunk in new[] { 24, 25, 47, 48, 24 * 7 + 3, int.MaxValue })
        {
            var run = Lab15PathsRun.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBe(run.Ready);
                (run.Ready - before).ShouldBe(Math.Min(chunk / 24, run.Max - before), $"chunk {chunk}");
            }

            AssertSameValues(updated, run);
            AssertDrawnPathsEqual(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        }

        // Chunks after a kstar change and after a model change.
        foreach (var changed in new[] { parameters with { CheckMoneyness = 1.3 }, parameters with { VolOfVol = 0.6 } })
        {
            foreach (var chunk in new[] { 24, 100 })
            {
                var run = Lab15PathsRun.Unfilled(parameters, Seed.Default);
                run.Fill(60, int.MaxValue);
                run.Retarget(changed, Seed.Default);
                while (!run.IsComplete)
                {
                    var before = run.Ready;
                    run.Fill(run.Max, chunk).ShouldBeGreaterThan(before, $"chunk {chunk}");
                }

                AssertSameValues(new Lab15PathsRun(changed, Seed.Default), run);
            }
        }
    }

    [Fact]
    public void Fill_MaxItems_CountsPathSteps()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        run.StepCount.ShouldBe(24);

        run.Fill(run.Max, 24 * 3 + 5).ShouldBe(3);
        run.ItemsComputed.ShouldBe(72);
        run.Fill(run.Max, 24).ShouldBe(4);
        run.ItemsComputed.ShouldBe(96);
        run.Fill(run.Max, int.MaxValue).ShouldBe(120);
        run.ItemsComputed.ShouldBe(120L * 24);
    }

    [Fact]
    public void Fill_MaxItemsBelowStepCount_ComputesNothing()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);

        run.Fill(run.Max, 23).ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
        run.Simulated.ShouldBe(0);

        run.Fill(10, int.MaxValue);
        run.Fill(run.Max, 23).ShouldBe(10);
        run.ItemsComputed.ShouldBe(240);
        run.Simulated.ShouldBe(10);
    }

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);

        run.Fill(30, int.MaxValue).ShouldBe(30);
        run.Ready.ShouldBe(30);
        run.Fill(120, 24 * 20).ShouldBe(50);
        run.Fill(40, int.MaxValue).ShouldBe(50);
        run.Fill(120, 0).ShouldBe(50);
        run.ItemsComputed.ShouldBe(50L * 24);
        run.IsComplete.ShouldBeFalse();

        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(120);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(120L * 24);
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_ProgressOutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        run.Fill(20, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(121)).ParamName.ShouldBe("progress");
        Should.Throw<InvalidOperationException>(() => run.Snapshot(21));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(120));
        Should.NotThrow(() => run.Snapshot(20));
        Should.NotThrow(() => run.Snapshot(0));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(121)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);

        var first = run.Snapshot(90);
        var second = run.Snapshot(90);
        first.ShouldNotBeSameAs(second);
        first.LogTerminal.ShouldNotBeSameAs(second.LogTerminal);
        AssertSnapshotEqual(first, second);

        // The running fold's histogram is not shared either.
        var atReady = run.Snapshot(120);
        atReady.LogTerminal.ShouldNotBeSameAs(run.Snapshot(120).LogTerminal);

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { VolOfVol = 0.9, Spot = 200, CheckMoneyness = 1.5 }, OtherSeed);
        AssertSnapshotEqual(new Lab15PathsRun(Small, Seed.Default).Snapshot(90), second);
        AssertSnapshotEqual(new Lab15PathsRun(Small, Seed.Default).Snapshot(120), atReady);
    }

    [Fact]
    public void Snapshot_PrefixBelowReady_EqualsRunStoppedThere()
    {
        var full = new Lab15PathsRun(Small, Seed.Default);
        foreach (var k in new[] { 0, 1, 2, 49, 50, 51, 77 })
        {
            var stopped = Lab15PathsRun.Unfilled(Small, Seed.Default);
            stopped.Fill(k, int.MaxValue);
            AssertSnapshotEqual(stopped.Snapshot(k), full.Snapshot(k));

            // A provisional snapshot above Ready takes the values at Ready.
            var provisional = stopped.Provisional(Small.Paths);
            provisional.Progress.ShouldBe(Small.Paths);
            provisional.Prefix.ShouldBe(k);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(full.Snapshot(k), provisional);
        }
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        // An unfilled run holds no path buffer and builds no theory, so it is cheap.
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Paths = 20_000, StepsPerYear = 504, Maturity = 3 } })
        {
            var allocated = Allocations.Minimum(() => Lab15PathsRun.Unfilled(parameters, Seed.Default));
            var run = Lab15PathsRun.Unfilled(parameters, Seed.Default);

            allocated.ShouldBeLessThan(64 * 1024, parameters.ToString());
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Max.ShouldBe(parameters.Paths);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            run.PathsRefolded.ShouldBe(0);
            run.Simulated.ShouldBe(0);
            run.StepCount.ShouldBe(Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear));
        }

        Should.Throw<ArgumentNullException>(() => Lab15PathsRun.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab15PathsRun.Unfilled(Small with { Paths = 99 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab15PathsRun.Unfilled(Small with { Paths = 20_001 }, Seed.Default));
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var expected = run.Snapshot(70);
        var items = run.ItemsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { Spot = 9 },
            Small with { Spot = double.NaN },
            Small with { Rate = 0.11 },
            Small with { InitialVariance = 0.002 },
            Small with { LongRunVariance = 0.26 },
            Small with { MeanReversion = double.PositiveInfinity },
            Small with { VolOfVol = 1.6 },
            Small with { Correlation = 1 },
            Small with { Maturity = 0.05 },
            Small with { CheckMoneyness = 2.1 },
            Small with { Paths = 99 },
            Small with { StepsPerYear = 11 },
            Small with { StepsPerYear = 505 },
            Small with { Tab = (Lab15Tab)2 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed), parameters.ToString());
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed), parameters.ToString());
            run.Parameters.ShouldBe(Small);
            run.Seed.ShouldBe(Seed.Default);
            run.Ready.ShouldBe(70);
            run.ItemsComputed.ShouldBe(items);
            AssertSnapshotEqual(expected, run.Snapshot(70));
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab15PathsRun(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        // Every corner of the variance process and T at 100 paths and 12 steps a year, with S0, r
        // and K*/S0 at their ends in turn; the largest step count at two corners.
        var corners =
            from v0 in new[] { 0.0025, 0.25 }
            from theta in new[] { 0.0025, 0.25 }
            from kappa in new[] { 0.1, 10.0 }
            from xi in new[] { 0.01, 1.5 }
            from rho in new[] { -0.95, 0.95 }
            from maturity in new[] { 0.1, 3.0 }
            select Small with
            {
                InitialVariance = v0, LongRunVariance = theta, MeanReversion = kappa, VolOfVol = xi,
                Correlation = rho, Maturity = maturity, Paths = 100, StepsPerYear = 12,
            };
        var ends = new[] { (10.0, -0.02, 0.5), (300.0, 0.1, 2.0) };
        var extra = new[]
        {
            Small with
            {
                Spot = 300, Rate = 0.1, InitialVariance = 0.25, LongRunVariance = 0.0025, MeanReversion = 0.1,
                VolOfVol = 1.5, Correlation = -0.95, Maturity = 3, CheckMoneyness = 2, Paths = 100, StepsPerYear = 504,
            },
            Small with
            {
                Spot = 10, Rate = -0.02, InitialVariance = 0.0025, LongRunVariance = 0.25, MeanReversion = 10,
                VolOfVol = 0.01, Correlation = 0.95, Maturity = 3, CheckMoneyness = 0.5, Paths = 100, StepsPerYear = 504,
            },
        };

        var run = Lab15PathsRun.Unfilled(Small, Seed.Default);
        var count = 0;
        foreach (var parameters in corners.Select((p, i) => p with
                 {
                     Spot = ends[i % 2].Item1, Rate = ends[i % 2].Item2, CheckMoneyness = ends[(i / 2) % 2].Item3,
                 }).Concat(extra))
        {
            var what = parameters.ToString();
            run.Update(parameters, Seed.Default);
            count += 1;

            foreach (var k in new[] { 0, 1, 2, parameters.Paths })
            {
                var snapshot = run.Snapshot(k);
                AssertFiniteOrUndefined(snapshot.CheckEstimate, what);
                AssertFiniteOrUndefined(snapshot.CheckStandardError, what);
                AssertFiniteOrUndefined(snapshot.CheckError, what);
                AssertFiniteOrUndefined(snapshot.CheckErrorInStandardErrors, what);
                AssertFiniteOrUndefined(snapshot.ZeroVarianceShare, what);
                double.IsFinite(snapshot.CheckPrice).ShouldBeTrue(what);
            }

            for (var j = 0; j < Lab15.DrawnPathCount; j++)
            {
                for (var n = 0; n <= run.StepCount; n++)
                {
                    var spot = run.Spot(j, n);
                    (double.IsFinite(spot) && spot >= 0).ShouldBeTrue($"{what}, path {j}, step {n}");
                    double.IsFinite(run.Variance(j, n)).ShouldBeTrue($"{what}, path {j}, step {n}");
                }
            }
        }

        count.ShouldBe(64 + 2);
    }

    // ---- Pinned and pooled values ----

    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        // Engine v1 values of this implementation at the defaults (S0 100, r 0.03, v0 = theta 0.04,
        // kappa 2, xi 0.3, rho -0.7, T 1, 252 steps) with 200 paths and the default seed; a change is
        // an engine version change (ENG-44).
        var p = Defaults with { Paths = 200 };
        var run = new Lab15PathsRun(p, Seed.Default);
        run.Fill(p.Paths, int.MaxValue);
        var snapshot = run.Snapshot(p.Paths);

        // The margins first: no v_n within 1e-9 of 0, no ln S_T within 1e-9 relative of a bin edge.
        for (var i = 0; i < p.Paths; i++)
        {
            var reference = ReferencePath(p, Seed.Default, i);
            for (var n = 1; n < reference.RawVariance.Length; n++)
            {
                Math.Abs(reference.RawVariance[n]).ShouldBeGreaterThan(1e-9, $"path {i}, step {n}");
            }

            var logTerminal = ReferenceLogTerminal(p, Seed.Default, i);
            for (var b = 0; b <= Lab15.TerminalBinCount; b++)
            {
                var edge = snapshot.LogTerminal.Edge(b);
                (Math.Abs(logTerminal - edge) / Math.Max(1, Math.Abs(edge)))
                    .ShouldBeGreaterThan(1e-9, $"path {i}, edge {b}");
            }
        }

        run.StepCount.ShouldBe(252);
        Close(snapshot.CheckEstimate.Value, 10.612867509061187, "estimate");
        Close(snapshot.CheckStandardError.Value, 0.8893733734468141, "standard error");
        Close(snapshot.ZeroVarianceShare.Value, 0.025, "zero share");
        Close(snapshot.CheckPrice, 9.24252107395911, "check price");
        Close(snapshot.ReferenceVolatility.Value, 0.19558000760970137, "reference volatility");
        Close(snapshot.LogTerminalRange.Lower, 3.8337243858609806, "range lower");
        Close(snapshot.LogTerminalRange.Upper, 5.398364446738592, "range upper");
        Close(run.Spot(0, 252), 94.20177364826937, "spot 0, 252");
        Close(run.Spot(7, 100), 92.2007242427261, "spot 7, 100");
        Close(run.Variance(0, 100), 0.00668120361743519, "variance 0, 100");
        Close(run.Variance(49, 252), 0.005993721780330061, "variance 49, 252");

        long[] counts =
        [
            0, 0, 0, 1, 1, 0, 1, 1, 2, 5, 3, 5, 4, 4, 4, 6, 7, 11, 12, 23,
            6, 19, 16, 16, 11, 14, 10, 7, 10, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];
        snapshot.LogTerminal.Counts.ToArray().ShouldBe(counts);
        snapshot.LogTerminal.Below.ShouldBe(0);
        snapshot.LogTerminal.Above.ShouldBe(0);
    }

    [Fact]
    public void CheckEstimate_DefaultsPooledWithinFourStandardErrorsOfSemiClosedForm()
    {
        // LAB15-3: seeds 0..9 at the defaults, 2 000 paths each (20 000 paths, equal sizes), pooled.
        // The semi-closed form is exact to its truncation bound, which is 0 there.
        var p = Defaults with { Paths = 2000 };
        var theory = Lab15Theory.For(p);
        theory.CheckTruncationBound.ShouldBe(0);

        const int seeds = 10;
        var sumOfEstimates = 0.0;
        var sumOfVariances = 0.0;
        for (uint s = 0; s < seeds; s++)
        {
            var run = new Lab15PathsRun(p, new Seed(s));
            run.Fill(p.Paths, int.MaxValue);
            var snapshot = run.Snapshot(p.Paths);
            sumOfEstimates += snapshot.CheckEstimate.Value;
            sumOfVariances += snapshot.CheckStandardError.Value * snapshot.CheckStandardError.Value;
        }

        var pooled = sumOfEstimates / seeds;
        var pooledStandardError = Math.Sqrt(sumOfVariances) / seeds;
        Math.Abs(pooled - theory.CheckPrice).ShouldBeLessThanOrEqualTo(4 * pooledStandardError);
    }

    [Fact]
    public void ZeroVarianceShare_TryVarianceHitsZero_ExceedsDefaults()
    {
        var applied = Lab15.Definition.TryThis.Single(t => t.Id == "try-variance-hits-zero")
            .ApplyTo(Lab15.Definition.Defaults());
        var tried = Lab15Parameters.From(applied) with { Paths = 200 };
        var defaults = Defaults with { Paths = 200 };

        var triedRun = new Lab15PathsRun(tried, Seed.Default);
        triedRun.Fill(200, int.MaxValue);
        var defaultRun = new Lab15PathsRun(defaults, Seed.Default);
        defaultRun.Fill(200, int.MaxValue);

        var triedShare = triedRun.Snapshot(200).ZeroVarianceShare.Value;
        var defaultShare = defaultRun.Snapshot(200).ZeroVarianceShare.Value;
        triedShare.ShouldBeGreaterThan(defaultShare);
    }

    // ---- Helpers ----

    // Y_n and the raw v_n, n = 0..StepCount, of path i, and whether some v_n <= 0, n >= 1: an
    // independent reading of Domain items 1 and 2.
    internal static (double[] Y, double[] RawVariance, bool ReachedZero) ReferencePath(Lab15Parameters p, Seed seed, int i)
    {
        var steps = Lab15.StepCount(p.Maturity, p.StepsPerYear);
        var dt = p.Maturity / steps;
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab15", "paths"), (ulong)i));
        var y = new double[steps + 1];
        var v = new double[steps + 1];
        v[0] = p.InitialVariance;
        var complement = Math.Sqrt(1 - p.Correlation * p.Correlation);
        var reached = false;
        for (var n = 0; n < steps; n++)
        {
            var z1 = generator.NextNormal();
            var z2 = generator.NextNormal();
            var positive = Math.Max(v[n], 0);
            y[n + 1] = y[n] + (-positive / 2) * dt + Math.Sqrt(positive * dt) * z1;
            v[n + 1] = v[n] + p.MeanReversion * (p.LongRunVariance - positive) * dt
                + p.VolOfVol * Math.Sqrt(positive * dt) * (p.Correlation * z1 + complement * z2);
            reached |= v[n + 1] <= 0;
        }

        return (y, v, reached);
    }

    // ln S_T = ln S0 + r (N dt) + Y_N of path i.
    internal static double ReferenceLogTerminal(Lab15Parameters p, Seed seed, int i)
    {
        var steps = Lab15.StepCount(p.Maturity, p.StepsPerYear);
        var dt = p.Maturity / steps;
        return Math.Log(p.Spot) + p.Rate * (steps * dt) + ReferencePath(p, seed, i).Y[steps];
    }

    // The discounted payoffs e^(-rT) max(S_T - K*, 0) of paths 0..k-1.
    private static double[] Payoffs(Lab15Parameters p, Seed seed, int k) =>
        Enumerable.Range(0, k).Select(i => Payoff(p, ReferenceLogTerminal(p, seed, i))).ToArray();

    private static double Payoff(Lab15Parameters p, double logTerminal) =>
        Math.Exp(-p.Rate * p.Maturity) * Math.Max(Math.Exp(logTerminal) - p.CheckStrike, 0.0);

    // v_1 from v0 and the two normals of step 1 taken as (Z1, Z2).
    private static double FirstVariance(Lab15Parameters p, double dt, double z1, double z2)
    {
        var complement = Math.Sqrt(1 - p.Correlation * p.Correlation);
        var v = p.InitialVariance;
        return Math.Max(
            v + p.MeanReversion * (p.LongRunVariance - v) * dt
            + p.VolOfVol * Math.Sqrt(v * dt) * (p.Correlation * z1 + complement * z2),
            0);
    }

    // Every point of the drawn paths against the reference, bitwise.
    private static void AssertDrawnPathsBitwise(Lab15Parameters p, Seed seed, Lab15PathsRun run)
    {
        var steps = run.StepCount;
        var dt = p.Maturity / steps;
        for (var j = 0; j < Math.Min(Lab15.DrawnPathCount, run.Ready); j++)
        {
            var reference = ReferencePath(p, seed, j);
            run.ReachedZero(j).ShouldBe(reference.ReachedZero, $"path {j}");
            for (var n = 0; n <= steps; n++)
            {
                var spot = n == 0 ? p.Spot : Math.Exp(Math.Log(p.Spot) + p.Rate * (n * dt) + reference.Y[n]);
                Bits(run.Spot(j, n)).ShouldBe(Bits(spot), $"path {j}, step {n}");
                Bits(run.Variance(j, n)).ShouldBe(Bits(Math.Max(reference.RawVariance[n], 0)), $"path {j}, step {n}");
            }
        }
    }

    // The check of a snapshot against a reference fold of its prefix, bitwise.
    private static void AssertCheckBitwise(Lab15Parameters p, Seed seed, Lab15PathsSnapshot snapshot, string what)
    {
        var fold = new RunningStatistics();
        for (var i = 0; i < snapshot.Prefix; i++)
        {
            fold.Add(Payoff(p, ReferenceLogTerminal(p, seed, i)));
        }

        Bits(snapshot.CheckEstimate.Value).ShouldBe(Bits(fold.Mean.Value), what);
        if (snapshot.Prefix >= 2)
        {
            Bits(snapshot.CheckStandardError.Value)
                .ShouldBe(Bits(fold.StandardDeviation.Value / Math.Sqrt(snapshot.Prefix)), what);
        }
    }

    private static void AssertDrawnPathsEqual(Lab15PathsRun expected, Lab15PathsRun actual)
    {
        actual.StepCount.ShouldBe(expected.StepCount);
        Bits(actual.TimeStep).ShouldBe(Bits(expected.TimeStep));
        for (var j = 0; j < Math.Min(Lab15.DrawnPathCount, expected.Ready); j++)
        {
            actual.ReachedZero(j).ShouldBe(expected.ReachedZero(j), $"path {j}");
            for (var n = 0; n <= expected.StepCount; n++)
            {
                Bits(actual.Spot(j, n)).ShouldBe(Bits(expected.Spot(j, n)), $"path {j}, step {n}");
                Bits(actual.Variance(j, n)).ShouldBe(Bits(expected.Variance(j, n)), $"path {j}, step {n}");
            }
        }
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

    // The same inputs and ready prefix, and every value at each prefix of a few, bitwise.
    private static void AssertSameValues(Lab15PathsRun expected, Lab15PathsRun actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Max.ShouldBe(expected.Max);
        actual.Ready.ShouldBe(expected.Ready);
        foreach (var k in new[] { 0, 1, 2, expected.Ready / 3, expected.Ready })
        {
            AssertSnapshotEqual(expected.Snapshot(k), actual.Snapshot(k));
        }
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    internal static void AssertSnapshotEqual(Lab15PathsSnapshot expected, Lab15PathsSnapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    internal static void AssertValuesEqual(Lab15PathsSnapshot expected, Lab15PathsSnapshot actual)
    {
        actual.DrawnPathCount.ShouldBe(expected.DrawnPathCount);
        AssertEstimateEqual(expected.ZeroVarianceShare, actual.ZeroVarianceShare, "zero share");
        AssertEstimateEqual(expected.CheckEstimate, actual.CheckEstimate, "check estimate");
        AssertEstimateEqual(expected.CheckStandardError, actual.CheckStandardError, "check standard error");
        AssertEstimateEqual(expected.CheckError, actual.CheckError, "check error");
        AssertEstimateEqual(expected.CheckErrorInStandardErrors, actual.CheckErrorInStandardErrors, "check ratio");
        Bits(actual.CheckPrice).ShouldBe(Bits(expected.CheckPrice), "check price");
        AssertEstimateEqual(expected.ReferenceVolatility, actual.ReferenceVolatility, "reference volatility");
        Bits(actual.LogTerminalRange.Lower).ShouldBe(Bits(expected.LogTerminalRange.Lower), "range lower");
        Bits(actual.LogTerminalRange.Upper).ShouldBe(Bits(expected.LogTerminalRange.Upper), "range upper");

        var e = expected.LogTerminal;
        var a = actual.LogTerminal;
        a.Counts.ToArray().ShouldBe(e.Counts.ToArray(), "counts");
        a.Below.ShouldBe(e.Below, "below");
        a.Above.ShouldBe(e.Above, "above");
        a.Total.ShouldBe(e.Total, "total");
        for (var i = 0; i <= e.Counts.Length; i++)
        {
            Bits(a.Edge(i)).ShouldBe(Bits(e.Edge(i)), $"edge {i}");
        }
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

    // Spec Q-071 rule 12: inside a Lab15Run the Paths sub-run takes the run's theory, on first
    // entry and on every retarget, and builds none of its own.
    [Fact]
    public void FirstEntryAndRetarget_WithRunTheory_BuildNoSecondTheory()
    {
        var run = Lab15Run.Unfilled(Small with { Tab = Lab15Tab.Paths }, Seed.Default);
        var paths = run.PathsRun!;
        run.Fill(run.Max, int.MaxValue);
        var snapshot = run.Snapshot(run.Ready);

        paths.TheoriesBuilt.ShouldBe(0);
        Bits(snapshot.Paths!.CheckPrice).ShouldBe(Bits(snapshot.Theory.CheckPrice));

        // A transform change (s0, K*), a model change, a seed change and a tab round trip.
        foreach (var (parameters, seed) in new[]
                 {
                     (Small with { Tab = Lab15Tab.Paths, Spot = 80.0 }, Seed.Default),
                     (Small with { Tab = Lab15Tab.Paths, Spot = 80.0, CheckMoneyness = 1.2 }, Seed.Default),
                     (Small with { Tab = Lab15Tab.Paths, VolOfVol = 0.5 }, OtherSeed),
                     (Small, OtherSeed),
                     (Small with { Tab = Lab15Tab.Paths, VolOfVol = 0.6 }, OtherSeed),
                 })
        {
            run.Update(parameters, seed);
            var next = run.Snapshot(run.Ready);
            if (parameters.Tab == Lab15Tab.Paths)
            {
                Bits(next.Paths!.CheckPrice).ShouldBe(Bits(Lab15Theory.For(parameters).CheckPrice));
                next.Paths.ReferenceVolatility.Value.ShouldBe(Lab15PathsRun.ReferenceVolatilityFor(next.Theory).Value);
            }
        }

        run.PathsRun.ShouldBeSameAs(paths);
        paths.TheoriesBuilt.ShouldBe(0);
    }

    [Fact]
    public void Snapshot_StandAlone_BuildsOwnTheory()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        var snapshot = run.Snapshot(run.Max);

        run.TheoriesBuilt.ShouldBe(1);
        Bits(snapshot.CheckPrice).ShouldBe(Bits(Lab15Theory.For(Small).CheckPrice));

        // The memo holds while the inputs do; a transform change builds the next one.
        run.Snapshot(run.Max);
        run.TheoriesBuilt.ShouldBe(1);
        run.Update(Small with { Spot = 80.0 }, Seed.Default);
        Bits(run.Snapshot(run.Max).CheckPrice).ShouldBe(Bits(Lab15Theory.For(Small with { Spot = 80.0 }).CheckPrice));
        run.TheoriesBuilt.ShouldBe(2);
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    // Relative 1e-12, or absolute 1e-12 near zero.
    private static void Close(double actual, double expected, string what) =>
        actual.ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), what);

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }
}
