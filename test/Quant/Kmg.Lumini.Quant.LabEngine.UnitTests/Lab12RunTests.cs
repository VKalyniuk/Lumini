using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB12's run (spec Q-039 Domain items 10-12, Work contract): the Monte Carlo reference folded in
// Fill, the grid cache and the updates. Values the run computes by the same IEEE operations as a
// test's reference are compared bitwise; values checked against an independent formula (a
// two-pass mean or standard deviation) at relative 1e-12, or absolute 1e-12 near zero.
public class Lab12RunTests
{
    private static readonly Lab12Parameters Defaults = Lab12Parameters.From(Lab12.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-039 Acceptance): the fewest paths and a small grid.
    private static readonly Lab12Parameters Small = Defaults with { Paths = 1_000, GridExponent = 8, FrequencyStep = 0.5 };

    // ---- Paths and the Monte Carlo values ----

    [Fact]
    public void Paths_UseTheLab12ZStreamItemIFirstNormal()
    {
        var run = new Lab12Run(Small, Seed.Default);

        foreach (var k in new[] { 1, 2, 60, 1_000 })
        {
            AssertMcBitwise(ReferenceFolds(Small, Seed.Default, k), run.Snapshot(k), $"k {k}");
        }

        // The normals depend on the seed only: another model folds the same draws.
        var other = Small with { Spot = 250, Rate = -0.02, Volatility = 0.7, Maturity = 2.5 };
        AssertMcBitwise(ReferenceFolds(other, Seed.Default, 1_000), new Lab12Run(other, Seed.Default).Snapshot(1_000), "other model");

        var reseeded = new Lab12Run(Small, OtherSeed);
        AssertMcBitwise(ReferenceFolds(Small, OtherSeed, 1_000), reseeded.Snapshot(1_000), "other seed");
        ReferenceNormal(OtherSeed, 0).ShouldNotBe(ReferenceNormal(Seed.Default, 0));
    }

    [Fact]
    public void McPrices_AreDiscountedPayoffMeansOverThePrefix()
    {
        var run = new Lab12Run(Small, Seed.Default);

        foreach (var k in new[] { 1, 2, 500, 1_000 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.McPrices.Count.ShouldBe(Lab12.McStrikeCount);
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                var (mean, _) = TwoPass(Payoffs(Small, Seed.Default, k, s));
                Close(snapshot.McPrices[s].Value, mean, $"k {k}, strike {s}");
            }
        }
    }

    [Fact]
    public void McStandardErrors_AreSampleSdOverRootK()
    {
        var run = new Lab12Run(Small, Seed.Default);

        foreach (var k in new[] { 2, 3, 500, 1_000 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.McStandardErrors.Count.ShouldBe(Lab12.McStrikeCount);
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                var (_, variance) = TwoPass(Payoffs(Small, Seed.Default, k, s));
                Close(snapshot.McStandardErrors[s].Value, Math.Sqrt(variance) / Math.Sqrt(k), $"k {k}, strike {s}");
            }
        }
    }

    [Fact]
    public void Snapshot_AtZeroOrOnePath_IsUndefinedWithReason()
    {
        var run = new Lab12Run(Small, Seed.Default);

        var none = run.Snapshot(0);
        var one = run.Snapshot(1);
        for (var s = 0; s < Lab12.McStrikeCount; s++)
        {
            none.McPrices[s].Reason.ShouldBe(new NeedsAtLeastObservations(1), $"price {s} at 0");
            none.McStandardErrors[s].Reason.ShouldBe(new NeedsAtLeastObservations(2), $"error {s} at 0");
            one.McPrices[s].IsDefined.ShouldBeTrue($"price {s} at 1");
            one.McStandardErrors[s].Reason.ShouldBe(new NeedsAtLeastObservations(2), $"error {s} at 1");
            run.Snapshot(2).McStandardErrors[s].IsDefined.ShouldBeTrue($"error {s} at 2");
        }

        // An unfilled run gives the same at 0.
        var unfilled = Lab12Run.Unfilled(Small, Seed.Default).Snapshot(0);
        unfilled.McPrices.ShouldAllBe(p => p.Reason == new NeedsAtLeastObservations(1));
        unfilled.McStandardErrors.ShouldAllBe(e => e.Reason == new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void Snapshot_AtReady_FoldsNoPath()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);
        run.Fill(700, int.MaxValue);

        run.Snapshot(700);
        run.Provisional(900);
        run.Provisional(700);
        run.PathsRefolded.ShouldBe(0);

        // Below Ready the prefix is re-folded from the stored normals, and nothing is drawn.
        var drawn = run.NormalsDrawn;
        var items = run.ItemsComputed;
        AssertMcBitwise(ReferenceFolds(Small, Seed.Default, 300), run.Snapshot(300), "k 300");
        run.PathsRefolded.ShouldBe(300);
        run.NormalsDrawn.ShouldBe(drawn);
        run.ItemsComputed.ShouldBe(items);
        run.Ready.ShouldBe(700);
    }

    [Fact]
    public void Snapshot_ZeroVolatility_StandardErrorIsZero()
    {
        var parameters = Small with { Volatility = 0 };
        var run = new Lab12Run(parameters, Seed.Default);
        var discount = Math.Exp(-parameters.Rate * parameters.Maturity);
        var terminal = parameters.Spot * Math.Exp(parameters.Rate * parameters.Maturity);

        foreach (var k in new[] { 2, 1_000 })
        {
            var snapshot = run.Snapshot(k);
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                snapshot.McStandardErrors[s].IsDefined.ShouldBeTrue($"k {k}, strike {s}");
                snapshot.McStandardErrors[s].Value.ShouldBe(0.0, $"k {k}, strike {s}");
                var strike = snapshot.Theory.McStrikes[s];
                Close(snapshot.McPrices[s].Value, discount * Math.Max(terminal - strike, 0.0), $"k {k}, strike {s}");
            }
        }
    }

    // ---- Updates ----

    [Fact]
    public void Fill_ModelChange_RefoldsWithoutRedrawingAndMovesTheMonteCarlo()
    {
        var changes = new Func<Lab12Parameters, Lab12Parameters>[]
        {
            p => p with { Spot = 120 },
            p => p with { Rate = -0.01 },
            p => p with { Volatility = 0.5 },
            p => p with { Maturity = 2 },
        };

        var run = new Lab12Run(Small, Seed.Default);
        var drawn = run.NormalsDrawn;
        drawn.ShouldBe(Small.Paths);
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            var before = run.Snapshot(Small.Paths);
            var items = run.ItemsComputed;

            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(0, parameters.ToString());
            run.ItemsComputed.ShouldBe(items);

            run.Fill(run.Max, int.MaxValue).ShouldBe(Small.Paths);
            (run.ItemsComputed - items).ShouldBe(Small.Paths, parameters.ToString());
            run.NormalsDrawn.ShouldBe(drawn, parameters.ToString());

            var after = run.Snapshot(Small.Paths);
            after.McPrices[3].Value.ShouldNotBe(before.McPrices[3].Value, parameters.ToString());
            AssertSnapshotEqual(new Lab12Run(parameters, Seed.Default).Snapshot(Small.Paths), after);
        }
    }

    [Fact]
    public void Snapshot_SeedChange_KeepsTheStripAndAnalytic()
    {
        var run = new Lab12Run(Small, Seed.Default);
        var before = run.Snapshot(Small.Paths);
        var strips = run.StripsComputed;

        run.Update(Small, OtherSeed);
        var after = run.Snapshot(Small.Paths);

        run.StripsComputed.ShouldBe(strips);
        Lab12StripTests.AssertStripsEqual(before.Strip, after.Strip);
        after.Theory.ShouldBe(before.Theory);
        after.McPrices[3].Value.ShouldNotBe(before.McPrices[3].Value);
        AssertSnapshotEqual(new Lab12Run(Small, OtherSeed).Snapshot(Small.Paths), after);
    }

    [Fact]
    public void Snapshot_StripRebuiltOnlyWhenItsKeyChanges()
    {
        var keyChanges = new Func<Lab12Parameters, Lab12Parameters>[]
        {
            p => p with { Spot = 120 },
            p => p with { Rate = -0.01 },
            p => p with { Volatility = 0.5 },
            p => p with { Maturity = 2 },
            p => p with { GridExponent = 9 },
            p => p with { FrequencyStep = 0.4 },
            p => p with { Damping = 2.5 },
            p => p with { Quadrature = Lab12Quadrature.Trapezoid },
        };
        var otherChanges = new Func<Lab12Parameters, Lab12Parameters>[]
        {
            p => p with { Interpolation = Lab12Interpolation.Linear },
            p => p with { Paths = 1_500 },
            p => p with { IntegrandMoneyness = 1.7 },
            p => p with { Interpolation = Lab12Interpolation.Cubic, Paths = 1_000 },
        };

        var run = new Lab12Run(Small, Seed.Default);
        run.StripsComputed.ShouldBe(0);
        run.Snapshot(0);
        run.StripsComputed.ShouldBe(1);
        run.Snapshot(Small.Paths);
        run.StripsComputed.ShouldBe(1);

        foreach (var change in keyChanges)
        {
            var parameters = change(run.Parameters);
            var strips = run.StripsComputed;
            run.Update(parameters, Seed.Default);
            run.StripsComputed.ShouldBe(strips, $"{parameters}, update");
            run.Snapshot(0);
            run.StripsComputed.ShouldBe(strips + 1, parameters.ToString());
            run.Provisional(5);
            run.StripsComputed.ShouldBe(strips + 1, parameters.ToString());
        }

        foreach (var change in otherChanges)
        {
            var parameters = change(run.Parameters);
            var strips = run.StripsComputed;
            run.Update(parameters, new Seed(7));
            var snapshot = run.Snapshot(run.Max);
            run.StripsComputed.ShouldBe(strips, parameters.ToString());
            snapshot.Strip.Interpolation.ShouldBe(parameters.Interpolation);
            Lab12StripTests.AssertStripsEqual(Lab12Strip.For(parameters), snapshot.Strip);
        }

        // An interpolation change rebuilds no grid but changes PriceAt.
        var cubic = run.Snapshot(0).Strip;
        run.Update(run.Parameters with { Interpolation = Lab12Interpolation.Linear }, new Seed(7));
        var linear = run.Snapshot(0).Strip;
        linear.PriceAt(77.5 * run.Parameters.Spot / 100).Value.ShouldNotBe(cubic.PriceAt(77.5 * run.Parameters.Spot / 100).Value);
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab12Run(Small, Seed.Default);

        var first = run.Snapshot(600);
        var second = run.Snapshot(600);

        first.ShouldNotBeSameAs(second);
        first.Strip.ShouldNotBeSameAs(second.Strip);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        first.McPrices.ShouldNotBeSameAs(second.McPrices);
        first.McStandardErrors.ShouldNotBeSameAs(second.McStandardErrors);
        AssertSnapshotEqual(first, second);

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { Volatility = 0.9, GridExponent = 7, Interpolation = Lab12Interpolation.Linear }, OtherSeed);
        AssertSnapshotEqual(new Lab12Run(Small, Seed.Default).Snapshot(600), second);
    }

    [Fact]
    public void Snapshot_ProgressOutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);
        run.Fill(20, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(1_001)).ParamName.ShouldBe("progress");
        Should.Throw<InvalidOperationException>(() => run.Snapshot(21));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1_000));
        Should.NotThrow(() => run.Snapshot(20));
        Should.NotThrow(() => run.Snapshot(0));
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);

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
        AssertSnapshotEqual(new Lab12Run(Small, Seed.Default).Snapshot(1_000), run.Provisional(1_000));
    }

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);

        run.Fill(300, int.MaxValue).ShouldBe(300);
        run.Ready.ShouldBe(300);
        run.Fill(1_000, 200).ShouldBe(500);
        run.Fill(400, int.MaxValue).ShouldBe(500);
        run.Fill(1_000, 0).ShouldBe(500);
        run.ItemsComputed.ShouldBe(500);
        run.IsComplete.ShouldBeFalse();

        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(1_000);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(1_000);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Small with { Paths = 1_997 };
        var updated = new Lab12Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 7, 999, 1_000, 1_001, int.MaxValue })
        {
            var run = Lab12Run.Unfilled(parameters, Seed.Default);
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
        var changed = parameters with { Volatility = 0.6 };
        foreach (var chunk in new[] { 3, 333 })
        {
            var run = Lab12Run.Unfilled(parameters, Seed.Default);
            run.Fill(600, int.MaxValue);
            run.Retarget(changed, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBeGreaterThan(before, $"chunk {chunk}");
            }

            AssertSameValues(new Lab12Run(changed, Seed.Default), run);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab12Run(Small, OtherSeed);

        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(OtherSeed);
        run.Max.ShouldBe(Small.Paths);
        run.Ready.ShouldBe(Small.Paths);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(Small.Paths);
        run.Fill(run.Max, int.MaxValue).ShouldBe(Small.Paths);
        run.ItemsComputed.ShouldBe(Small.Paths);

        Should.Throw<ArgumentNullException>(() => new Lab12Run(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => new Lab12Run(Small with { Paths = 999 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        // The ceiling itself: an unfilled run holds no path buffer, so it is cheap.
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Paths = 200_000, GridExponent = 16 } })
        {
            var allocated = Allocations.Minimum(() => Lab12Run.Unfilled(parameters, Seed.Default));
            var run = Lab12Run.Unfilled(parameters, Seed.Default);

            allocated.ShouldBeLessThan(64 * 1024, parameters.ToString());
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Max.ShouldBe(parameters.Paths);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            run.NormalsDrawn.ShouldBe(0);
            run.StripsComputed.ShouldBe(0);
        }

        Should.Throw<ArgumentNullException>(() => Lab12Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab12Run.Unfilled(Small with { Paths = 0 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab12Run.Unfilled(Small with { Paths = 200_001 }, Seed.Default));
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab12Run.Unfilled(Small, Seed.Default);
        run.Fill(700, int.MaxValue);
        var expected = run.Snapshot(700);
        var items = run.ItemsComputed;
        var strips = run.StripsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { Spot = 9 },
            Small with { Spot = double.NaN },
            Small with { Rate = 0.11 },
            Small with { Volatility = 1.01 },
            Small with { Volatility = double.PositiveInfinity },
            Small with { Maturity = 0.04 },
            Small with { GridExponent = 5 },
            Small with { GridExponent = 17 },
            Small with { FrequencyStep = 0 },
            Small with { Damping = 0 },
            Small with { Quadrature = (Lab12Quadrature)2 },
            Small with { Interpolation = (Lab12Interpolation)2 },
            Small with { Paths = 999 },
            Small with { Paths = 200_001 },
            Small with { IntegrandMoneyness = 2.1 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed), parameters.ToString());
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed), parameters.ToString());
            run.Parameters.ShouldBe(Small);
            run.Seed.ShouldBe(Seed.Default);
            run.Ready.ShouldBe(700);
            run.ItemsComputed.ShouldBe(items);
            run.StripsComputed.ShouldBe(strips);
            AssertSnapshotEqual(expected, run.Snapshot(700));
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab12Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_MonteCarloInputChange_KeepsNormalsAndResetsReady()
    {
        var changes = new Func<Lab12Parameters, Lab12Parameters>[]
        {
            p => p with { Spot = 30 },
            p => p with { Rate = 0.1 },
            p => p with { Volatility = 1 },
            p => p with { Maturity = 0.05 },
            p => p with { Paths = 1_200 },
        };

        var run = new Lab12Run(Small with { Paths = 1_500 }, Seed.Default);
        var drawn = run.NormalsDrawn;
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            var items = run.ItemsComputed;

            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(0, parameters.ToString());
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(items);

            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - items).ShouldBe(parameters.Paths, parameters.ToString());
            run.NormalsDrawn.ShouldBe(drawn, parameters.ToString());
            AssertSameValues(new Lab12Run(parameters, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_AnyOtherChange_ComputesNothingAndKeepsReady()
    {
        var changes = new Func<Lab12Parameters, Lab12Parameters>[]
        {
            p => p with { GridExponent = 6 },
            p => p with { FrequencyStep = 1 },
            p => p with { Damping = 0.1 },
            p => p with { Quadrature = Lab12Quadrature.Trapezoid },
            p => p with { Interpolation = Lab12Interpolation.Linear },
            p => p with { IntegrandMoneyness = 0.5 },
        };

        var run = Lab12Run.Unfilled(Small, Seed.Default);
        run.Fill(800, int.MaxValue);
        var expected = run.Snapshot(800);
        var items = run.ItemsComputed;
        var drawn = run.NormalsDrawn;
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            var strips = run.StripsComputed;
            run.Retarget(parameters, Seed.Default);

            run.Ready.ShouldBe(800, parameters.ToString());
            run.StripsComputed.ShouldBe(strips, parameters.ToString());
            run.ItemsComputed.ShouldBe(items, parameters.ToString());
            run.NormalsDrawn.ShouldBe(drawn, parameters.ToString());
            AssertMcEqual(expected, run.Snapshot(800));
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab12Run(run.Parameters, Seed.Default), run);
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab12Run(Small, Seed.Default);
        var items = run.ItemsComputed;
        var drawn = run.NormalsDrawn;

        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.ItemsComputed.ShouldBe(items);

        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(Small.Paths);
        (run.NormalsDrawn - drawn).ShouldBe(Small.Paths);
        AssertSameValues(new Lab12Run(Small, OtherSeed), run);

        // Back to the first seed: the normals are drawn again, not kept.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        (run.NormalsDrawn - drawn).ShouldBe(2 * Small.Paths);
        AssertSameValues(new Lab12Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var parameters = Small with { Paths = 1_400 };
        var original = new Lab12Run(parameters, Seed.Default);
        var run = new Lab12Run(parameters, Seed.Default);

        // Growing keeps Ready and draws and folds only the new paths.
        var items = run.ItemsComputed;
        var drawn = run.NormalsDrawn;
        run.Retarget(parameters with { Paths = 3_000 }, Seed.Default);
        run.Ready.ShouldBe(1_400);
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(1_600);
        (run.NormalsDrawn - drawn).ShouldBe(1_600);

        // Shrinking below the folded count keeps the normals and re-folds without drawing.
        drawn = run.NormalsDrawn;
        run.Retarget(parameters, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.Update(parameters with { Paths = 1_000 }, Seed.Default);
        run.Update(parameters with { Paths = 3_000 }, Seed.Default);
        run.Update(parameters, Seed.Default);
        run.NormalsDrawn.ShouldBe(drawn);

        AssertSameValues(original, run);
        foreach (var k in new[] { 0, 1, 2, 700, 1_400 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab12Parameters, Lab12Parameters> Change, Seed Seed)[]
        {
            (p => p with { Spot = 150, Quadrature = Lab12Quadrature.Trapezoid }, Seed.Default),
            (p => p with { Paths = 1_900 }, Seed.Default),
            (p => p with { Paths = 1_047 }, new Seed(7)),
            (p => p with { GridExponent = 6, Interpolation = Lab12Interpolation.Linear }, new Seed(7)),
            (p => p with { Volatility = 0, Paths = 1_000 }, new Seed(7)),
            (p => p with { Damping = 4, FrequencyStep = 0.02, IntegrandMoneyness = 0.6 }, Seed.Default),
            (p => p with { Maturity = 0.05, Rate = -0.02 }, new Seed(0xdeadbeef)),
            (p => p with { Maturity = 3, Volatility = 1, Paths = 1_713 }, new Seed(0xdeadbeef)),
            (p => p with { GridExponent = 10 }, new Seed(0xdeadbeef)),
            (p => p with { Rate = 0.1, Spot = 10, Paths = 1_000 }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab12Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab12Run(parameters, seed);
            AssertSameValues(fresh, run);
            foreach (var k in new[] { 0, 1, parameters.Paths / 2 })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        // Every corner of the model, eta and damping at n 6; the costly n 16 at two model corners.
        var corners =
            from spot in new[] { 10.0, 300 }
            from rate in new[] { -0.02, 0.1 }
            from volatility in new[] { 0.0, 1 }
            from maturity in new[] { 0.05, 3 }
            from eta in new[] { 0.01, 1 }
            from damping in new[] { 0.1, 5 }
            select Small with
            {
                Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity,
                GridExponent = 6, FrequencyStep = eta, Damping = damping,
            };
        var extra = new[]
        {
            Small with { Spot = 300, Rate = 0.1, Volatility = 1, Maturity = 3, GridExponent = 16, FrequencyStep = 0.01, Damping = 5 },
            Small with { Spot = 10, Rate = -0.02, Volatility = 0, Maturity = 0.05, GridExponent = 16, FrequencyStep = 1, Damping = 0.1 },
        };

        var run = Lab12Run.Unfilled(Small, Seed.Default);
        var count = 0;
        foreach (var parameters in corners.Concat(extra))
        {
            var what = parameters.ToString();
            run.Update(parameters, Seed.Default);
            count += 1;

            foreach (var k in new[] { 0, 1, 2, parameters.Paths })
            {
                var snapshot = run.Snapshot(k);
                snapshot.McPrices.ShouldAllBe(e => !e.IsDefined || double.IsFinite(e.Value), what);
                snapshot.McStandardErrors.ShouldAllBe(e => !e.IsDefined || double.IsFinite(e.Value), what);
            }

            var strip = run.Snapshot(0).Strip;
            AssertFiniteOrUndefined(strip.MaxNodeError, what);
            AssertFiniteOrUndefined(strip.MaxInterpolatedError, what);
            foreach (var moneyness in new[] { 0.5, 1, 2 })
            {
                AssertFiniteOrUndefined(strip.PriceAt(moneyness * parameters.Spot), what);
                double.IsFinite(strip.IntegrandAt(1, moneyness * parameters.Spot)).ShouldBeTrue(what);
            }
        }

        count.ShouldBe(64 + 2);
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, defaults (50 000 paths), generated once by this implementation and
    // pinned (spec Q-039 Acceptance): every Monte Carlo price and standard error at k 1 000 and 50 000.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        var run = new Lab12Run(Defaults, Seed.Default);

        foreach (var (k, prices, errors) in new[] { (1_000, GoldenPrices1000, GoldenErrors1000), (50_000, GoldenPrices50000, GoldenErrors50000) })
        {
            var snapshot = run.Snapshot(k);
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                Close(snapshot.McPrices[s].Value, prices[s], $"k {k}, price {s}");
                Close(snapshot.McStandardErrors[s].Value, errors[s], $"k {k}, error {s}");
            }
        }
    }

    // ---- Statistical test (LAB12-4) ----

    // At the defaults, pooled over seeds 0..3 (200 000 paths), each of the seven Monte Carlo prices
    // within 4 standard errors of the analytic call.
    [Fact]
    public void Snapshot_DefaultsPooledMcWithinFourStandardErrorsOfAnalytic()
    {
        const int seeds = 4;
        var sums = new double[Lab12.McStrikeCount];
        var variances = new double[Lab12.McStrikeCount];
        var run = Lab12Run.Unfilled(Defaults, new Seed(0));
        for (var seed = 0; seed < seeds; seed++)
        {
            run.Update(Defaults, new Seed((uint)seed));
            var snapshot = run.Snapshot(Defaults.Paths);
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                sums[s] += snapshot.McPrices[s].Value;
                variances[s] += snapshot.McStandardErrors[s].Value * snapshot.McStandardErrors[s].Value;
            }
        }

        var theory = Lab12Theory.For(Defaults);
        for (var s = 0; s < Lab12.McStrikeCount; s++)
        {
            // Equal paths per seed: the pooled price is the mean of the seeds' prices.
            var pooled = sums[s] / seeds;
            var standardError = Math.Sqrt(variances[s]) / seeds;
            var analytic = theory.CallPrice(theory.McStrikes[s]);
            Math.Abs(pooled - analytic).ShouldBeLessThanOrEqualTo(
                4 * standardError, $"strike {theory.McStrikes[s]:R}: {pooled:R} against {analytic:R}");
        }
    }

    // ---- Helpers ----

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
    private static void AssertSameValues(Lab12Run expected, Lab12Run actual)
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
    private static void AssertSnapshotEqual(Lab12Snapshot expected, Lab12Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab12Snapshot expected, Lab12Snapshot actual)
    {
        AssertMcEqual(expected, actual);
        Lab12StripTests.AssertStripsEqual(expected.Strip, actual.Strip);
        actual.Theory.ShouldBe(expected.Theory, "theory");
    }

    private static void AssertMcEqual(Lab12Snapshot expected, Lab12Snapshot actual)
    {
        for (var s = 0; s < Lab12.McStrikeCount; s++)
        {
            AssertEstimateEqual(expected.McPrices[s], actual.McPrices[s], $"price {s}");
            AssertEstimateEqual(expected.McStandardErrors[s], actual.McStandardErrors[s], $"error {s}");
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

    // The Monte Carlo values of a snapshot against a reference fold, bitwise.
    private static void AssertMcBitwise(RunningStatistics[] folds, Lab12Snapshot snapshot, string what)
    {
        var k = (int)folds[0].Count;
        snapshot.Prefix.ShouldBe(k, what);
        for (var s = 0; s < Lab12.McStrikeCount; s++)
        {
            Bits(snapshot.McPrices[s].Value).ShouldBe(Bits(folds[s].Mean.Value), $"{what}, price {s}");
            if (k >= 2)
            {
                Bits(snapshot.McStandardErrors[s].Value)
                    .ShouldBe(Bits(folds[s].StandardDeviation.Value / Math.Sqrt(k)), $"{what}, error {s}");
            }
        }
    }

    // Paths 0..k-1 folded at the seven strikes in path order, from the reference normals.
    private static RunningStatistics[] ReferenceFolds(Lab12Parameters p, Seed seed, int k)
    {
        var folds = Enumerable.Range(0, Lab12.McStrikeCount).Select(_ => new RunningStatistics()).ToArray();
        for (var i = 0; i < k; i++)
        {
            for (var s = 0; s < Lab12.McStrikeCount; s++)
            {
                folds[s].Add(Payoff(p, ReferenceNormal(seed, i), s));
            }
        }

        return folds;
    }

    // The discounted payoffs at strike s of paths 0..k-1.
    private static double[] Payoffs(Lab12Parameters p, Seed seed, int k, int s) =>
        Enumerable.Range(0, k).Select(i => Payoff(p, ReferenceNormal(seed, i), s)).ToArray();

    // e^(-rT) max(S_T - K_s, 0) with S_T = S0 exp((r - sigma^2 / 2) T + sigma sqrt(T) Z), K_s = S0 2^((s - 3) / 3).
    private static double Payoff(Lab12Parameters p, double z, int s)
    {
        var terminal = p.Spot * Math.Exp((p.Rate - 0.5 * p.Volatility * p.Volatility) * p.Maturity + p.Volatility * Math.Sqrt(p.Maturity) * z);
        var strike = p.Spot * Math.Pow(2.0, (s - 3) / 3.0);
        return Math.Exp(-p.Rate * p.Maturity) * Math.Max(terminal - strike, 0.0);
    }

    private static double ReferenceNormal(Seed seed, int i) =>
        new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab12", "z"), (ulong)i)).NextNormal();

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    // Relative 1e-12, or absolute 1e-12 near zero (spec Q-039 Acceptance).
    private static void Close(double actual, double expected, string what) =>
        actual.ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), what);

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }

    // At the seven strikes S0 2^((s - 3) / 3), s = 0..6.
    private static readonly double[] GoldenPrices1000 =
    [
        51.17390551459757, 38.60998979913729, 23.539255147971016, 9.363021252856969,
        1.8264897095150927, 0.20073982060101014, 0.007951025626171334,
    ];

    private static readonly double[] GoldenErrors1000 =
    [
        0.649980845908085, 0.6468620861912927, 0.6098408211537633, 0.4509762580951994,
        0.21748358149242228, 0.0719872218159794, 0.007951025626171325,
    ];

    private static readonly double[] GoldenPrices50000 =
    [
        51.54839118954069, 38.96848299507626, 23.823308962241253, 9.453264158579683,
        1.8309558207152974, 0.13909393052794441, 0.00438251404829459,
    ];

    private static readonly double[] GoldenErrors50000 =
    [
        0.09040705605404625, 0.09010926672822858, 0.08526483413647334, 0.06330554878950889,
        0.029433703934888113, 0.007978679569997005, 0.0012243065974356197,
    ];
}
