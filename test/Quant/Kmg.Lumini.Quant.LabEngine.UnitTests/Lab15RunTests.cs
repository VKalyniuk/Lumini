using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's run (spec Q-067 Domain items 3, 8 and 9, R2 and R4): the 41 Smile work items, both Fill
// overloads and the characteristic-function ceiling, the grid cache keyed by the model at unit
// spot and T, Retarget, the snapshot's theory on every tab; and the Paths tab's sub-run (spec Q-068
// task 2): its Max, its snapshot on every progress, and a tab switch keeping each tab's Ready.
public class Lab15RunTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // A small Paths run for the delegation tests: 120 paths of 24 steps (Acceptance's test sizes).
    private static readonly Lab15Parameters SmallPaths = Defaults with { Tab = Lab15Tab.Paths, Paths = 120, StepsPerYear = 24 };

    [Fact]
    public void Smile_IsFortyOneWorkItems_MaturitiesThenSurface()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        Lab15Run.SmileMaturityItemCount.ShouldBe(40);
        Lab15Run.SmileMax.ShouldBe(41);
        run.Max.ShouldBe(41);
        for (var k = 1; k <= 41; k++)
        {
            run.Fill(41, 1).ShouldBe(k);
            run.Ready.ShouldBe(k);
            run.ItemsComputed.ShouldBe(k);
            run.SmilesComputed.ShouldBe(k >= 40 ? 1 : 0);
            run.SurfacesComputed.ShouldBe(k == 41 ? 1 : 0);
        }

        run.IsComplete.ShouldBeTrue();
        run.Fill(41, 1).ShouldBe(41);
        run.ItemsComputed.ShouldBe(41);
    }

    [Fact]
    public void Fill_ToForty_ComputesNoSurface()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Fill(40, int.MaxValue).ShouldBe(40);

        run.SmilesComputed.ShouldBe(1);
        run.SurfacesComputed.ShouldBe(0);
        run.IsComplete.ShouldBeFalse();
        var snapshot = run.Snapshot(40);
        snapshot.Smile.ShouldNotBeNull();
        snapshot.Surface.ShouldBeNull();
    }

    [Fact]
    public void Fill_MaturityItem_BuildsOneNodeSet()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        var unit = Lab15Model.From(Defaults).AtUnitSpot;

        for (var j = 1; j <= 40; j++)
        {
            var before = run.CharacteristicFunctionsComputed;
            var maturity = Defaults.Maturity * (j / 40.0);
            var nodes = j % 2 == 0 ? Lab15Nodes.ForGrid(unit, maturity) : Lab15Nodes.ForStrike(unit, 1.0, maturity);

            run.Fill(j, 1).ShouldBe(j);

            (run.CharacteristicFunctionsComputed - before).ShouldBe(nodes.CharacteristicFunctionCount, $"j {j}");
        }

        // 7 973 phi over the 40 items at the defaults (Domain 3).
        run.CharacteristicFunctionsComputed.ShouldBe(7_973);
    }

    [Fact]
    public void Fill_CeilingAfterFinishedItem_DoesNotStartSurface()
    {
        // DEC-566 with steps (spec Q-071 rule 7): a call that finished item 40 stops before the
        // surface, whatever budget is left.
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(39, int.MaxValue);

        run.Fill(41, int.MaxValue, int.MaxValue).ShouldBe(40);

        run.SurfacesComputed.ShouldBe(0);
        run.SurfaceStrikeSums.ShouldBe(0);

        // The next call begins on the surface: its first step always runs.
        run.Fill(41, int.MaxValue, 1).ShouldBe(40);
        run.SurfaceStrikeSums.ShouldBe(1);

        // maxItems and the target still bound the call.
        Lab15Run.Unfilled(Defaults, Seed.Default).Fill(41, 3, int.MaxValue).ShouldBe(3);
        Lab15Run.Unfilled(Defaults, Seed.Default).Fill(5, int.MaxValue, int.MaxValue).ShouldBe(5);
        Lab15Run.Unfilled(Defaults, Seed.Default).Fill(41, 0, 1).ShouldBe(0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(1_000)]
    public void Fill_BudgetSplitsMaturityItem_ValuesBitIdenticalToReference(int ceiling)
    {
        var unit = Lab15Model.From(Defaults).AtUnitSpot;
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        var calls = 0;
        while (run.Ready < Lab15Run.SmileMaturityItemCount)
        {
            run.Fill(Lab15Run.SmileMaturityItemCount, int.MaxValue, ceiling);
            calls++;
        }

        calls.ShouldBeGreaterThan(Lab15Run.SmileMaturityItemCount / (ceiling == 1 ? 1 : 10));
        var smile = run.Snapshot(Lab15Run.SmileMaturityItemCount).Smile!;
        for (var j = 1; j <= Lab15Run.SmileMaturityItemCount; j++)
        {
            var t = Defaults.Maturity * (j / 40.0);
            var reference = j % 2 == 0 ? Lab15V1Reference.ForGrid(unit, t) : Lab15V1Reference.ForStrike(unit, 1.0, t);
            Lab15NodesTests.ShouldBeBitIdentical(smile.NodeSets[j - 1], reference);
            Bits(smile.TermVolatility(j)).ShouldBe(Bits(Lab15V1Reference.ImpliedVolatility(unit, 1.0, t, reference)), $"j {j}");
        }

        for (var row = 0; row < 3; row++)
        {
            var t = smile.SmileMaturities[row];
            var reference = Lab15V1Reference.ForGrid(unit, t);
            for (var i = 0; i < Lab15.SmileStrikeCount; i++)
            {
                Bits(smile.Volatility(row, i)).ShouldBe(
                    Bits(Lab15V1Reference.ImpliedVolatility(unit, (56 + i) / 80.0, t, reference)), $"row {row}, strike {i}");
            }
        }

        Lab15SmileTests.AssertBitwise(Lab15Smile.For(Defaults), smile, $"ceiling {ceiling}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(1_000)]
    public void Fill_BudgetSplitsSurfaceRow_BitIdenticalToReference(int ceiling)
    {
        var unit = Lab15Model.From(Defaults).AtUnitSpot;
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(Lab15Run.SmileMaturityItemCount, int.MaxValue);
        var calls = 0;
        while (!run.IsComplete)
        {
            run.Fill(Lab15Run.SmileMax, int.MaxValue, ceiling);
            calls++;
        }

        calls.ShouldBeGreaterThan(1);
        var surface = run.Snapshot(Lab15Run.SmileMax).Surface!;
        for (var j = 1; j <= Lab15.SurfaceMaturityCount; j++)
        {
            var t = Defaults.Maturity * (j / 20.0);
            var reference = Lab15V1Reference.ForGrid(unit, t);
            for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
            {
                Bits(surface.Volatility(j - 1, i)).ShouldBe(
                    Bits(Lab15V1Reference.ImpliedVolatility(unit, (28 + i) / 40.0, t, reference)), $"row {j}, strike {i}");
            }
        }

        // The capped corner's row 1, from item 2's set (spec Q-071 rule 18): the run's builder
        // stepped by the same budgets the run passes it.
        var capped = new Lab15Model(1.0, 0.03, 0.0025, 0.0025, 0.1, 1.5, -0.95);
        var cornerMaturity = 3.0 * (2 / 40.0);
        var cornerSet = Lab15Nodes.ForGrid(capped, cornerMaturity);
        var corner = new Lab15Surface.Builder(capped, 3.0, [.. Enumerable.Repeat(cornerSet, Lab15.SurfaceMaturityCount)]);
        while (corner.Computed < Lab15.SurfaceStrikeCount)
        {
            corner.Step(ceiling);
        }

        var cornerReference = Lab15V1Reference.ForGrid(capped, cornerMaturity);
        for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
        {
            Bits(corner.Volatilities[i]).ShouldBe(
                Bits(Lab15V1Reference.ImpliedVolatility(capped, (28 + i) / 40.0, cornerMaturity, cornerReference)), $"corner strike {i}");
        }
    }

    [Fact]
    public void Fill_StoppedMidItem_ReadyUnchanged()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Fill(41, int.MaxValue, 1).ShouldBe(0);

        run.Ready.ShouldBe(0);
        run.SmileItemsComputed.ShouldBe(0);
        run.CharacteristicFunctionsComputed.ShouldBe(1);
        run.Snapshot(0).Prefix.ShouldBe(0);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
    }

    [Fact]
    public void Fill_NoCeiling_FinishesWholeItems()
    {
        var unit = Lab15Model.From(Defaults).AtUnitSpot;
        var first = Lab15Nodes.ForStrike(unit, 1.0, Defaults.Maturity / 40).CharacteristicFunctionCount;
        var second = Lab15Nodes.ForGrid(unit, Defaults.Maturity * (2 / 40.0)).CharacteristicFunctionCount;
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(41, int.MaxValue, 1).ShouldBe(0);

        // The item in progress is finished, then each further item whole.
        run.Fill(41, 1).ShouldBe(1);
        run.CharacteristicFunctionsComputed.ShouldBe(first);
        run.Fill(41, 1).ShouldBe(2);
        run.CharacteristicFunctionsComputed.ShouldBe(first + second);

        // The surface too, in one call.
        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.Fill(41, 1).ShouldBe(41);
        run.SurfacesComputed.ShouldBe(1);
    }

    [Fact]
    public void Fill_SurfaceInProgress_ContinuesInNextCall()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(40, int.MaxValue);

        // A ceiling of one: every call is one strike sum, continuing the surface in progress.
        var calls = 0;
        while (!run.IsComplete)
        {
            run.Fill(41, int.MaxValue, 1).ShouldBe(calls + 1 < Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount ? 40 : 41);
            calls++;
            run.SurfaceStrikeSums.ShouldBe(calls);
        }

        calls.ShouldBe(Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount);
        run.SurfacesComputed.ShouldBe(1);
        Lab15SmileTests.AssertBitwise(new Lab15Run(Defaults, Seed.Default).Snapshot(41).Surface!, run.Snapshot(41).Surface!, "surface");
    }

    [Fact]
    public void Fill_CeilingMidSurface_StopsAfterWeightedStrikeSums()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(40, int.MaxValue);
        var cost = Lab15Run.StrikeSumCost(run.Snapshot(40).Smile!.NodeSets[1].Abscissas.Length);
        cost.ShouldBeGreaterThan(0);

        // Row 1's sums each cost the same: a budget of exactly three stops after three.
        run.Fill(41, int.MaxValue, 3 * cost).ShouldBe(40);
        run.SurfaceStrikeSums.ShouldBe(3);

        // One more phi-equivalent takes a fourth sum; then the next call continues from there.
        run.Fill(41, int.MaxValue, (3 * cost) + 1).ShouldBe(40);
        run.SurfaceStrikeSums.ShouldBe(7);
    }

    [Fact]
    public void Fill_MaxItemsWithPartialItem_CountsFinishedItemsOnly()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(41, int.MaxValue, 1).ShouldBe(0);

        // Finishing the item in progress is one finished item, the next one a second.
        run.Fill(41, 2).ShouldBe(2);
        run.SmileItemsComputed.ShouldBe(2);

        // Item 3 left in progress; with a ceiling that does not bind, maxItems 1 stops after it.
        run.Fill(41, int.MaxValue, 1).ShouldBe(2);
        run.Fill(41, 1, int.MaxValue).ShouldBe(3);
        run.SmileItemsComputed.ShouldBe(3);
    }

    [Fact]
    public void Snapshot_PartialItem_SmileAndSurfaceNull()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(39, int.MaxValue);

        // Item 40 in progress: no smile.
        run.Fill(41, int.MaxValue, 1).ShouldBe(39);
        run.Snapshot(39).Smile.ShouldBeNull();
        run.Provisional(41).Smile.ShouldBeNull();
        run.Provisional(41).Prefix.ShouldBe(39);

        // The surface in progress: the smile, no surface.
        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.Fill(41, int.MaxValue, 1).ShouldBe(40);
        run.SurfaceStrikeSums.ShouldBe(1);
        run.Snapshot(40).Smile.ShouldNotBeNull();
        run.Snapshot(40).Surface.ShouldBeNull();
        run.Provisional(41).Surface.ShouldBeNull();
        run.Provisional(41).Prefix.ShouldBe(40);
    }

    [Fact]
    public void Retarget_ModelChangeMidItem_DiscardsPartialItem()
    {
        var moved = Defaults with { VolOfVol = 0.5 };
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(2, int.MaxValue);
        run.Fill(41, int.MaxValue, 1).ShouldBe(2);

        run.Retarget(moved, Seed.Default);

        run.Ready.ShouldBe(0);
        var before = run.CharacteristicFunctionsComputed;
        run.Fill(41, int.MaxValue);
        (run.CharacteristicFunctionsComputed - before).ShouldBe(Lab15Smile.For(moved).NodeSets.Sum(s => (long)s.CharacteristicFunctionCount));
        Lab15SmileTests.AssertBitwise(Lab15Smile.For(moved), run.Snapshot(41).Smile!, "moved");

        // A surface in progress is discarded as well.
        run.Retarget(Defaults, Seed.Default);
        run.Fill(40, int.MaxValue);
        run.Fill(41, int.MaxValue, 1);
        run.SurfaceStrikeSums.ShouldBe(1);
        run.Retarget(moved, Seed.Default);
        run.SurfaceStrikeSums.ShouldBe(0);
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Retarget_NonModelChangeMidItem_KeepsPartialItem()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(3, int.MaxValue);
        run.Fill(41, int.MaxValue, 1).ShouldBe(3);
        var partial = run.CharacteristicFunctionsComputed;

        run.Retarget(Defaults with { Spot = 80.0 }, Seed.Default);
        run.Retarget(Defaults with { Spot = 80.0, CheckMoneyness = 1.2 }, OtherSeed);
        run.Retarget(Defaults with { Spot = 80.0, CheckMoneyness = 1.2, Tab = Lab15Tab.Paths, Paths = 120, StepsPerYear = 24 }, OtherSeed);
        run.Retarget(Defaults with { Spot = 80.0, CheckMoneyness = 1.2 }, OtherSeed);

        run.Ready.ShouldBe(3);
        run.CharacteristicFunctionsComputed.ShouldBe(partial);
        run.Fill(41, int.MaxValue).ShouldBe(41);

        // Nothing was evaluated twice: the 40 items' 7 973 phi in all.
        run.CharacteristicFunctionsComputed.ShouldBe(7_973);
        Lab15SmileTests.AssertBitwise(Lab15Smile.For(Defaults), run.Snapshot(41).Smile!, "kept");
    }

    [Fact]
    public void Fill_AnyChunkingAndUpdates_EqualsNewRunWithFinalInputs()
    {
        var final = Defaults with { Spot = 80.0, Correlation = -0.3, CheckMoneyness = 1.2 };
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Fill(41, int.MaxValue, 700);
        run.Retarget(Defaults with { Spot = 150.0 }, Seed.Default);
        run.Fill(41, 5, 333);
        _ = run.Provisional(41).Theory.AtmVolatility;
        run.Retarget(Defaults with { Spot = 150.0, Correlation = -0.3 }, OtherSeed);
        run.Fill(39, int.MaxValue);
        run.Fill(41, int.MaxValue, 50);
        _ = run.Provisional(41).Theory.AtmVolatility;
        run.Retarget(final with { Tab = Lab15Tab.Paths, Paths = 120, StepsPerYear = 24 }, OtherSeed);
        run.Fill(41, int.MaxValue);
        run.Retarget(final with { Spot = 120.0 }, Seed.Default);
        while (!run.IsComplete)
        {
            run.Fill(41, int.MaxValue, 2_000);
        }

        run.Retarget(final, Seed.Default);
        run.Fill(41, 2, 1).ShouldBe(41);

        var expected = new Lab15Run(final, Seed.Default).Snapshot(41);
        var actual = run.Snapshot(41);
        Lab15SmileTests.AssertBitwise(expected.Smile!, actual.Smile!, "smile");
        Lab15SmileTests.AssertBitwise(expected.Surface!, actual.Surface!, "surface");
        actual.Theory.ShouldBe(expected.Theory);
        AssertTheory(Lab15Theory.For(final), actual.Theory);
    }

    [Fact]
    public void Fill_CeilingCallComputedMaturity_StopsBeforeSurface()
    {
        // DEC-566: the surface evaluates no phi, so the ceiling alone would let it run mid-call.
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(37, int.MaxValue);

        run.Fill(41, 4, int.MaxValue).ShouldBe(40);

        run.SurfacesComputed.ShouldBe(0);
        run.Snapshot(40).Surface.ShouldBeNull();
    }

    [Fact]
    public void Fill_CeilingCallStartingAtSurface_ComputesSurface()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(40, int.MaxValue);

        run.Fill(41, 4, int.MaxValue).ShouldBe(41);

        run.SurfacesComputed.ShouldBe(1);
        run.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void Fill_AnyChunkingOrCeiling_GivesTheSameSmileAndSurface()
    {
        var parameters = Defaults with { Correlation = 0.4, Maturity = 2.2 };
        var reference = new Lab15Run(parameters, Seed.Default).Snapshot(41);

        foreach (var (maxItems, ceiling) in new[] { (1, int.MaxValue), (3, int.MaxValue), (int.MaxValue, 1), (7, 500), (int.MaxValue, 2_000) })
        {
            var run = Lab15Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                run.Fill(41, maxItems, ceiling);
            }

            var snapshot = run.Snapshot(41);
            Lab15SmileTests.AssertBitwise(reference.Smile!, snapshot.Smile!, $"{maxItems}, {ceiling}");
            Lab15SmileTests.AssertBitwise(reference.Surface!, snapshot.Surface!, $"{maxItems}, {ceiling}");
        }

        Lab15SmileTests.AssertBitwise(reference.Smile!, Lab15Smile.For(parameters), "For");
    }

    [Fact]
    public void Fill_CeilingNotPositive_Throws()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(41, 1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(41, 1, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(41, 1, int.MinValue));

        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Snapshot_TheoryOnEveryTabAndProgress()
    {
        var expected = Lab15Theory.For(Defaults);
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        AssertTheory(expected, run.Snapshot(0).Theory);
        AssertTheory(expected, run.Provisional(41).Theory);
        run.Fill(1, int.MaxValue);
        AssertTheory(expected, run.Snapshot(1).Theory);
        run.Fill(41, int.MaxValue);
        AssertTheory(expected, run.Snapshot(40).Theory);
        AssertTheory(expected, run.Snapshot(41).Theory);

        var paths = Defaults with { Tab = Lab15Tab.Paths };
        run.Retarget(paths, Seed.Default);
        var onPaths = run.Snapshot(0);
        onPaths.Tab.ShouldBe(Lab15Tab.Paths);
        AssertTheory(Lab15Theory.For(paths), onPaths.Theory);
        AssertTheory(expected, onPaths.Theory);
    }

    [Fact]
    public void Snapshot_SmileTab_CarriesSmileAtFortyAndSurfaceAtFortyOne()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(39, int.MaxValue);

        run.Snapshot(39).Smile.ShouldBeNull();
        run.Provisional(41).Smile.ShouldBeNull();

        run.Fill(40, int.MaxValue);
        var forty = run.Snapshot(40);
        forty.Tab.ShouldBe(Lab15Tab.Smile);
        forty.Smile.ShouldNotBeNull();
        forty.Surface.ShouldBeNull();
        run.Snapshot(39).Smile.ShouldBeNull();
        var provisional = run.Provisional(41);
        provisional.Progress.ShouldBe(41);
        provisional.Prefix.ShouldBe(40);
        provisional.IsProvisional.ShouldBeTrue();
        provisional.Smile.ShouldBeSameAs(forty.Smile);
        provisional.Surface.ShouldBeNull();

        run.Fill(41, int.MaxValue);
        var complete = run.Snapshot(41);
        complete.Smile.ShouldBeSameAs(forty.Smile);
        complete.Surface.ShouldNotBeNull();
        complete.Progress.ShouldBe(41);
        complete.Prefix.ShouldBe(41);
        complete.IsProvisional.ShouldBeFalse();
        run.Provisional(41).IsProvisional.ShouldBeFalse();
        run.Snapshot(40).Surface.ShouldBeNull();
    }

    [Fact]
    public void Retarget_ModelChange_ResetsSmileReady()
    {
        Lab15Parameters[] changes =
        [
            Defaults with { Rate = 0.05 },
            Defaults with { InitialVariance = 0.05 },
            Defaults with { LongRunVariance = 0.05 },
            Defaults with { MeanReversion = 3.0 },
            Defaults with { VolOfVol = 0.4 },
            Defaults with { Correlation = -0.5 },
            Defaults with { Maturity = 1.5 },
        ];
        var run = new Lab15Run(Defaults, Seed.Default);

        foreach (var changed in changes)
        {
            run.Update(Defaults, Seed.Default);
            run.Ready.ShouldBe(41);
            var smiles = run.SmilesComputed;

            run.Retarget(changed, Seed.Default);

            run.Ready.ShouldBe(0);
            run.SmilesComputed.ShouldBe(smiles);
            run.Snapshot(0).Smile.ShouldBeNull();
            run.Provisional(41).Surface.ShouldBeNull();
        }
    }

    [Fact]
    public void Retarget_KstarPathsStepsTabSeed_ComputeNothingOnSmile()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        var smile = run.Snapshot(41).Smile;
        var items = run.ItemsComputed;

        run.Retarget(Defaults with { CheckMoneyness = 1.6 }, Seed.Default);
        run.Ready.ShouldBe(41);
        run.Retarget(Defaults with { CheckMoneyness = 1.6, Paths = 100 }, Seed.Default);
        run.Ready.ShouldBe(41);
        run.Retarget(Defaults with { CheckMoneyness = 1.6, Paths = 100, StepsPerYear = 12 }, Seed.Default);
        run.Ready.ShouldBe(41);
        run.Retarget(Defaults with { CheckMoneyness = 1.6, Paths = 100, StepsPerYear = 12 }, OtherSeed);
        run.Ready.ShouldBe(41);
        run.Retarget(Defaults with { Tab = Lab15Tab.Paths }, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Retarget(Defaults, Seed.Default);
        run.Ready.ShouldBe(41);
        run.Fill(41, int.MaxValue);

        run.ItemsComputed.ShouldBe(items);
        run.SmilesComputed.ShouldBe(1);
        run.SurfacesComputed.ShouldBe(1);
        run.Snapshot(41).Smile.ShouldBeSameAs(smile);
    }

    [Fact]
    public void Retarget_SpotChange_ComputesNothingOnSmileAndUpdatesTheory()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        var before = run.Snapshot(41);
        var moved = Defaults with { Spot = 237.5 };

        run.Update(moved, Seed.Default);

        run.SmilesComputed.ShouldBe(1);
        run.SurfacesComputed.ShouldBe(1);
        run.ItemsComputed.ShouldBe(41);
        var after = run.Snapshot(41);
        after.Smile.ShouldBeSameAs(before.Smile);
        after.Surface.ShouldBeSameAs(before.Surface);
        after.Theory.CheckPrice.ShouldNotBe(before.Theory.CheckPrice);
        AssertTheory(Lab15Theory.For(moved), after.Theory);
        after.Theory.AtmVolatility.Value.ShouldBe(before.Theory.AtmVolatility.Value);
    }

    [Fact]
    public void Snapshot_SmileAndSurfaceRebuiltOnlyWhenTheirKeyChanges()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        var first = run.Snapshot(41);

        for (var i = 0; i < 3; i++)
        {
            var again = run.Snapshot(41);
            again.Smile.ShouldBeSameAs(first.Smile);
            again.Surface.ShouldBeSameAs(first.Surface);
        }

        run.Update(Defaults with { Spot = 50.0, CheckMoneyness = 0.8 }, OtherSeed);
        run.Snapshot(41).Smile.ShouldBeSameAs(first.Smile);
        run.SmilesComputed.ShouldBe(1);
        run.SurfacesComputed.ShouldBe(1);

        run.Update(Defaults with { VolOfVol = 0.5 }, Seed.Default);
        var rebuilt = run.Snapshot(41);
        run.SmilesComputed.ShouldBe(2);
        run.SurfacesComputed.ShouldBe(2);
        rebuilt.Smile.ShouldNotBeSameAs(first.Smile);
        rebuilt.Surface.ShouldNotBeSameAs(first.Surface);

        run.Update(Defaults with { VolOfVol = 0.5 }, Seed.Default);
        run.SmilesComputed.ShouldBe(2);
        run.SurfacesComputed.ShouldBe(2);
    }

    [Fact]
    public void PathsTab_MaxIsPaths()
    {
        var run = Lab15Run.Unfilled(SmallPaths, Seed.Default);
        var steps = Lab15.StepCount(SmallPaths.Maturity, SmallPaths.StepsPerYear);

        run.Max.ShouldBe(120);
        run.Ready.ShouldBe(0);
        run.IsComplete.ShouldBeFalse();
        run.ItemsComputed.ShouldBe(0);

        // The work item is the path-step, in whole paths; the ceiling does not bind on Paths.
        run.Fill(120, 3 * steps).ShouldBe(3);
        run.ItemsComputed.ShouldBe(3 * steps);
        run.Fill(120, 2 * steps, 1).ShouldBe(5);
        run.Fill(120, steps - 1).ShouldBe(5);
        run.Fill(200, int.MaxValue).ShouldBe(120);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(120L * steps);
        run.Snapshot(120).Progress.ShouldBe(120);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(121));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(121));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(120, 1, 0));

        // A paths change moves Max; Update fills to it.
        run.Update(SmallPaths with { Paths = 150 }, Seed.Default);
        run.Max.ShouldBe(150);
        run.Ready.ShouldBe(150);
        new Lab15Run(SmallPaths with { Paths = 100 }, Seed.Default).Ready.ShouldBe(100);
    }

    [Fact]
    public void Snapshot_PathsTab_CarriesPathsAndTheory()
    {
        var run = Lab15Run.Unfilled(SmallPaths, Seed.Default);
        var reference = new Lab15PathsRun(SmallPaths, Seed.Default);

        var empty = run.Snapshot(0);
        empty.Tab.ShouldBe(Lab15Tab.Paths);
        empty.Paths.ShouldNotBeNull();
        empty.Paths.Prefix.ShouldBe(0);
        empty.Smile.ShouldBeNull();
        empty.Surface.ShouldBeNull();
        AssertTheory(Lab15Theory.For(SmallPaths), empty.Theory);
        Lab15PathsRunTests.AssertSnapshotEqual(reference.Snapshot(0), empty.Paths);

        var provisional = run.Provisional(120);
        provisional.Paths.ShouldNotBeNull();
        provisional.Prefix.ShouldBe(0);
        provisional.Paths.Progress.ShouldBe(120);
        provisional.Paths.Prefix.ShouldBe(0);
        Lab15PathsRunTests.AssertValuesEqual(reference.Snapshot(0), provisional.Paths);

        run.Fill(70, int.MaxValue);
        foreach (var k in new[] { 0, 1, 2, 49, 50, 70 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Progress.ShouldBe(k);
            snapshot.Prefix.ShouldBe(k);
            snapshot.Paths.ShouldNotBeNull();
            snapshot.Smile.ShouldBeNull();
            snapshot.Surface.ShouldBeNull();
            AssertTheory(Lab15Theory.For(SmallPaths), snapshot.Theory);
            Lab15PathsRunTests.AssertSnapshotEqual(reference.Snapshot(k), snapshot.Paths);
        }

        var filling = run.Provisional(120);
        filling.Progress.ShouldBe(120);
        filling.Prefix.ShouldBe(70);
        filling.IsProvisional.ShouldBeTrue();
        filling.Paths.ShouldNotBeNull();
        filling.Paths.Progress.ShouldBe(120);
        filling.Paths.Prefix.ShouldBe(70);
        Lab15PathsRunTests.AssertValuesEqual(reference.Snapshot(70), filling.Paths);

        // Every snapshot carries a fresh paths snapshot.
        run.Snapshot(70).Paths.ShouldNotBeSameAs(run.Snapshot(70).Paths);
    }

    [Fact]
    public void Snapshot_SmileTab_PathsIsNull()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Snapshot(0).Paths.ShouldBeNull();
        run.Provisional(41).Paths.ShouldBeNull();
        run.Fill(40, int.MaxValue);
        run.Snapshot(40).Paths.ShouldBeNull();
        run.Fill(41, int.MaxValue);
        run.Snapshot(41).Paths.ShouldBeNull();

        // Also after the Paths tab has been active.
        run.Update(SmallPaths, Seed.Default);
        run.Snapshot(120).Paths.ShouldNotBeNull();
        run.Retarget(Defaults, Seed.Default);
        run.Snapshot(41).Paths.ShouldBeNull();
        run.Provisional(41).Paths.ShouldBeNull();
    }

    [Fact]
    public void TabSwitch_KeepsEachTabsReady()
    {
        var smile = SmallPaths with { Tab = Lab15Tab.Smile };
        var run = Lab15Run.Unfilled(SmallPaths, Seed.Default);
        run.Fill(30, int.MaxValue).ShouldBe(30);

        run.Retarget(smile, Seed.Default);
        run.Max.ShouldBe(41);
        run.Ready.ShouldBe(0);
        run.Fill(17, int.MaxValue).ShouldBe(17);
        var items = run.ItemsComputed;

        run.Retarget(SmallPaths, Seed.Default);
        run.Max.ShouldBe(120);
        run.Ready.ShouldBe(30);
        run.ItemsComputed.ShouldBe(items);
        Lab15PathsRunTests.AssertSnapshotEqual(new Lab15PathsRun(SmallPaths, Seed.Default).Snapshot(30), run.Snapshot(30).Paths!);

        run.Retarget(smile, Seed.Default);
        run.Ready.ShouldBe(17);
        run.Fill(41, int.MaxValue).ShouldBe(41);

        run.Retarget(SmallPaths, Seed.Default);
        run.Ready.ShouldBe(30);
        run.Fill(120, int.MaxValue).ShouldBe(120);
        run.Retarget(smile, Seed.Default);
        run.Ready.ShouldBe(41);
        run.ItemsComputed.ShouldBe(41 + 120L * Lab15.StepCount(SmallPaths.Maturity, SmallPaths.StepsPerYear));
    }

    // Spec Q-068, *Contracts*: the page reads the drawn paths from the public sub-run, null until
    // the Paths tab has been active.
    [Fact]
    public void PathsRun_BeforePathsTab_IsNullAndAfterRetargetIsTheActiveSubRun()
    {
        var paths = Defaults with { Tab = Lab15Tab.Paths, Paths = 120, StepsPerYear = 24 };
        var steps = Lab15.StepCount(paths.Maturity, paths.StepsPerYear);
        steps.ShouldBeInRange(12, 52);
        var run = new Lab15Run(Defaults, Seed.Default);
        run.PathsRun.ShouldBeNull();
        run.Update(Defaults with { VolOfVol = 0.5 }, Seed.Default);
        run.PathsRun.ShouldBeNull();

        run.Retarget(paths, Seed.Default);
        var sub = run.PathsRun.ShouldNotBeNull();
        sub.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        sub.Parameters.ShouldBe(paths);
        sub.Ready.ShouldBe(120);
        var expected = new Lab15PathsRun(paths, Seed.Default);
        const int path = 7;
        for (var i = 0; i <= steps; i++)
        {
            sub.Spot(path, i).ShouldBe(expected.Spot(path, i));
            sub.Variance(path, i).ShouldBe(expected.Variance(path, i));
        }

        sub.ReachedZero(path).ShouldBe(expected.ReachedZero(path));

        // Off the Paths tab the run keeps the same sub-run and leaves it as it was until Paths is active.
        run.Update(Defaults with { Correlation = -0.3 }, OtherSeed);
        run.PathsRun.ShouldBeSameAs(sub);
        sub.Parameters.ShouldBe(paths);
        sub.Seed.ShouldBe(Seed.Default);
        sub.Ready.ShouldBe(120);
        run.Retarget(paths with { Correlation = -0.3 }, OtherSeed);
        run.PathsRun.ShouldBeSameAs(sub);
        sub.Seed.ShouldBe(OtherSeed);
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var final = Defaults with { Spot = 80.0, Correlation = -0.3, Maturity = 0.5, CheckMoneyness = 1.2 };
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Fill(17, int.MaxValue);
        run.Retarget(Defaults with { Spot = 150.0 }, Seed.Default);
        run.Fill(41, 5, 300);
        run.Retarget(Defaults with { Spot = 150.0, Correlation = -0.3 }, OtherSeed);
        run.Fill(30, int.MaxValue);
        run.Retarget(final with { Tab = Lab15Tab.Paths }, OtherSeed);
        run.Fill(41, int.MaxValue);
        run.Retarget(final with { Spot = 120.0 }, Seed.Default);
        run.Fill(41, 2);
        run.Update(final, Seed.Default);

        var expected = new Lab15Run(final, Seed.Default).Snapshot(41);
        var actual = run.Snapshot(41);
        Lab15SmileTests.AssertBitwise(expected.Smile!, actual.Smile!, "smile");
        Lab15SmileTests.AssertBitwise(expected.Surface!, actual.Surface!, "surface");
        AssertTheory(expected.Theory, actual.Theory);
        run.Parameters.ShouldBe(final);
        run.Seed.ShouldBe(Seed.Default);
    }

    [Fact]
    public void Snapshot_SameTheoryKey_SameTheoryInstance()
    {
        var run = new Lab15Run(Defaults, Seed.Default);

        var first = run.Snapshot(41);
        var second = run.Snapshot(41);

        second.ShouldNotBeSameAs(first);
        second.Theory.ShouldBeSameAs(first.Theory);
        second.Smile.ShouldBeSameAs(first.Smile);
        second.Surface.ShouldBeSameAs(first.Surface);
        run.Provisional(41).ShouldNotBeSameAs(first);
        run.Provisional(41).Theory.ShouldBeSameAs(first.Theory);

        // The seed, the paths, the steps and the tab are not in the theory key.
        run.Update(Defaults with { Paths = 120, StepsPerYear = 24 }, OtherSeed);
        run.Snapshot(41).Theory.ShouldBeSameAs(first.Theory);
        run.Update(SmallPaths, OtherSeed);
        run.Snapshot(run.Ready).Theory.ShouldBeSameAs(first.Theory);
        run.Update(Defaults, Seed.Default);
        run.Snapshot(41).Theory.ShouldBeSameAs(first.Theory);
    }

    [Fact]
    public void Snapshot_ChangedKey_NewTheory()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        var theory = run.Snapshot(41).Theory;

        foreach (var changed in new[]
                 {
                     Defaults with { Spot = 80.0 },
                     Defaults with { Spot = 80.0, CheckMoneyness = 1.2 },
                     Defaults with { Spot = 80.0, CheckMoneyness = 1.2, VolOfVol = 0.5 },
                     Defaults with { Spot = 80.0, CheckMoneyness = 1.2, VolOfVol = 0.5, Maturity = 2.0 },
                 })
        {
            run.Update(changed, Seed.Default);

            var next = run.Snapshot(41).Theory;
            next.ShouldNotBeSameAs(theory);
            next.ShouldBe(Lab15Theory.For(changed));
            AssertTheory(Lab15Theory.For(changed), next);
            theory = next;
        }
    }

    [Fact]
    public void Snapshot_TheoryReadAfterKeyChange_SameBitsAsFor()
    {
        var moved = Defaults with { VolOfVol = 0.5, Spot = 80.0 };
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(39, int.MaxValue);
        run.Fill(41, int.MaxValue, 1);
        var unread = run.Provisional(41).Theory;

        // A later Retarget, a model change, and a fill to the end before the old theory is read.
        run.Update(moved, OtherSeed);
        var current = run.Snapshot(41).Theory;

        AssertBits(Lab15Theory.For(Defaults), unread);
        AssertBits(Lab15Theory.For(moved), current);
        Bits(current.AtmVolatility).ShouldBe(Bits(run.Snapshot(41).Smile!.AtmVolatility));
    }

    [Fact]
    public void Theory_ReadWhileItem40Partial_CompletesSharedSetOnce()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(39, int.MaxValue);
        run.GridSetsBuilt.ShouldBe(0);
        run.Fill(41, int.MaxValue, 1).ShouldBe(39);
        run.GridSet.IsBuilt.ShouldBeFalse();

        var atm = run.Provisional(41).Theory.AtmVolatility;

        run.GridSetsBuilt.ShouldBe(1);
        run.GridSet.IsBuilt.ShouldBeTrue();
        run.Fill(41, int.MaxValue).ShouldBe(41);
        run.GridSetsBuilt.ShouldBe(1);
        var snapshot = run.Snapshot(41);
        snapshot.Smile!.NodeSets[39].ShouldBeSameAs(run.GridSet.Set);
        Bits(atm).ShouldBe(Bits(snapshot.Smile.AtmVolatility));
        Lab15SmileTests.AssertBitwise(Lab15Smile.For(Defaults), snapshot.Smile, "shared");
        AssertBits(Lab15Theory.For(Defaults), snapshot.Theory);

        // Item 40's phi and the theory's together are the set's count, evaluated once.
        var unit = Lab15Model.From(Defaults).AtUnitSpot;
        run.CharacteristicFunctionsComputed.ShouldBeLessThan(7_973);
        Lab15NodesTests.ShouldBeBitIdentical(run.GridSet.Set, Lab15V1Reference.ForGrid(unit, Defaults.Maturity));
    }

    [Fact]
    public void Retarget_ModelChange_TGridSetBuiltOnce()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        _ = run.Snapshot(41).Theory.AtmVolatility;
        run.GridSetsBuilt.ShouldBe(1);

        // Item 40 first, then the theory.
        run.Update(Defaults with { VolOfVol = 0.5 }, Seed.Default);
        _ = run.Snapshot(41).Theory.AtmVolatility;
        run.GridSetsBuilt.ShouldBe(2);

        // The theory first, then item 40.
        run.Retarget(Defaults with { VolOfVol = 0.6 }, Seed.Default);
        _ = run.Snapshot(0).Theory.AtmVolatility;
        run.GridSetsBuilt.ShouldBe(3);
        run.Fill(41, int.MaxValue).ShouldBe(41);
        run.GridSetsBuilt.ShouldBe(3);
        AssertBits(Lab15Theory.For(Defaults with { VolOfVol = 0.6 }), run.Snapshot(41).Theory);
    }

    [Fact]
    public void Retarget_S0Change_BuildsNoGridSet()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        _ = run.Snapshot(41).Theory.AtmVolatility;
        var holder = run.GridSet;

        foreach (var spot in new[] { 80.0, 237.5, 100.0 })
        {
            run.Update(Defaults with { Spot = spot }, Seed.Default);
            var theory = run.Snapshot(41).Theory;
            AssertBits(Lab15Theory.For(Defaults with { Spot = spot }), theory);
        }

        run.GridSet.ShouldBeSameAs(holder);
        run.GridSetsBuilt.ShouldBe(1);
    }

    [Fact]
    public void Retarget_GridKeyChange_DropsGridSetHolder()
    {
        var run = new Lab15Run(Defaults, Seed.Default);
        var holder = run.GridSet;
        holder.IsBuilt.ShouldBeTrue();

        // Not the grid key: the holder stays.
        run.Retarget(Defaults with { Spot = 80.0, CheckMoneyness = 1.2 }, OtherSeed);
        run.GridSet.ShouldBeSameAs(holder);

        foreach (var changed in new[] { Defaults with { Rate = 0.04 }, Defaults with { Maturity = 2.0 }, Defaults with { Correlation = 0.2 } })
        {
            run.Retarget(changed, Seed.Default);

            run.GridSet.ShouldNotBeSameAs(holder);
            run.GridSet.IsBuilt.ShouldBeFalse();
            run.GridSet.Model.ShouldBe(Lab15Model.From(changed).AtUnitSpot);
            run.GridSet.Maturity.ShouldBe(changed.Maturity);
            run.Ready.ShouldBe(0);
            holder = run.GridSet;
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(1, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 1, 10));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(1, -1, 10));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(42));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(42));

        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);

        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(41);
        run.Fill(0, int.MaxValue).ShouldBe(0);
        run.Fill(41, 0).ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
        run.CharacteristicFunctionsComputed.ShouldBe(0);
        run.SmilesComputed.ShouldBe(0);
        run.SurfacesComputed.ShouldBe(0);
        var snapshot = run.Snapshot(0);
        snapshot.Smile.ShouldBeNull();
        snapshot.Surface.ShouldBeNull();
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.Throw<ArgumentNullException>(() => Lab15Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab15Run.Unfilled(Defaults with { VolOfVol = 0.0 }, Seed.Default));
        Should.Throw<ArgumentException>(() => run.Retarget(Defaults with { Maturity = 0.05 }, Seed.Default));
        run.Parameters.ShouldBe(Defaults);
    }

    private static void AssertTheory(Lab15Theory expected, Lab15Theory actual)
    {
        actual.FellerLeft.ShouldBe(expected.FellerLeft);
        actual.FellerRight.ShouldBe(expected.FellerRight);
        actual.FellerHolds.ShouldBe(expected.FellerHolds);
        actual.CheckPrice.ShouldBe(expected.CheckPrice);
        actual.CheckTruncationBound.ShouldBe(expected.CheckTruncationBound);
        actual.AtmVolatility.Value.ShouldBe(expected.AtmVolatility.Value);
        actual.AverageVariance.ShouldBe(expected.AverageVariance);
    }

    // Asserts the lazy members hold the same doubles bit for bit (spec Q-071 rules 10 and 13).
    private static void AssertBits(Lab15Theory expected, Lab15Theory actual)
    {
        Bits(actual.CheckPrice).ShouldBe(Bits(expected.CheckPrice));
        Bits(actual.CheckTruncationBound).ShouldBe(Bits(expected.CheckTruncationBound));
        Bits(actual.AtmVolatility).ShouldBe(Bits(expected.AtmVolatility));
        actual.ShouldBe(expected);
    }

    // An undefined estimate is the reference's NaN.
    private static long Bits(Estimate estimate) => Bits(estimate.IsDefined ? estimate.Value : double.NaN);

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
