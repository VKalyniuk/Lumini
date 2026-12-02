using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab06RunTests
{
    private static readonly Lab06Parameters Defaults = Lab06Parameters.From(Lab06.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-021, Acceptance): K <= 300 and M <= 50 for the sequence, chunk and
    // retarget tests.
    private static readonly Lab06Parameters Small = Defaults with { Steps = 200, Paths = 30 };

    // ---- Positions ----

    [Fact]
    public void Position_PathJ_ReadsTheLab06StepsStreamJInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var parameters = Defaults with { UpProbability = 0.37, Steps = 300, Paths = 7 };
            var run = new Lab06Run(parameters, seed);

            for (var j = 0; j < parameters.Paths; j++)
            {
                var expected = ReferencePositions(seed, parameters.UpProbability, j, parameters.Steps);
                for (var i = 0; i <= parameters.Steps; i++)
                {
                    run.Position(j, i).ShouldBe(expected[i], $"seed {seed}, j = {j}, i = {i}");
                }
            }
        }
    }

    [Fact]
    public void Position_EveryIncrementIsPlusOrMinusOne()
    {
        foreach (var p in new[] { 0.0, 0.3, 0.5, 0.9, 1.0 })
        {
            var run = new Lab06Run(Small with { UpProbability = p }, Seed.Default);
            for (var j = 0; j < run.Paths; j++)
            {
                for (var i = 1; i <= run.Steps; i++)
                {
                    Math.Abs(run.Position(j, i) - run.Position(j, i - 1)).ShouldBe(1, $"p {p}, j = {j}, i = {i}");
                }
            }
        }
    }

    [Fact]
    public void Position_HasTheParityOfTheStep()
    {
        foreach (var p in new[] { 0.0, 0.5, 0.75, 1.0 })
        {
            var run = new Lab06Run(Small with { UpProbability = p }, Seed.Default);
            for (var j = 0; j < run.Paths; j++)
            {
                for (var i = 0; i <= run.Steps; i++)
                {
                    ((run.Position(j, i) - i) % 2).ShouldBe(0, $"p {p}, j = {j}, i = {i}");
                    Math.Abs(run.Position(j, i)).ShouldBeLessThanOrEqualTo(i);
                }
            }
        }
    }

    [Fact]
    public void Position_StepZero_IsZero()
    {
        foreach (var p in new[] { 0.0, 0.5, 1.0 })
        {
            var complete = new Lab06Run(Small with { UpProbability = p }, Seed.Default);
            var unfilled = Lab06Run.Unfilled(Small with { UpProbability = p }, Seed.Default);
            for (var j = 0; j < Small.Paths; j++)
            {
                complete.Position(j, 0).ShouldBe(0);
                unfilled.Position(j, 0).ShouldBe(0);
            }
        }
    }

    [Fact]
    public void Position_UpIsStrictUniformBelowP()
    {
        var parameters = Small with { Paths = 3 };
        var u = BaseUniforms(Seed.Default, 0, parameters.Steps);

        // p equal to step 6's uniform: that step is down (strict), one ulp above it is up.
        var tie = u[5];
        var atTie = new Lab06Run(parameters with { UpProbability = tie }, Seed.Default);
        (atTie.Position(0, 6) - atTie.Position(0, 5)).ShouldBe(-1);
        var above = new Lab06Run(parameters with { UpProbability = Math.BitIncrement(tie) }, Seed.Default);
        (above.Position(0, 6) - above.Position(0, 5)).ShouldBe(1);

        foreach (var p in new[] { tie, 0.5, 0.2 })
        {
            var run = new Lab06Run(parameters with { UpProbability = p }, Seed.Default);
            for (var i = 1; i <= parameters.Steps; i++)
            {
                (run.Position(0, i) - run.Position(0, i - 1)).ShouldBe(u[i - 1] < p ? 1 : -1, $"p {p:R}, i = {i}");
            }
        }
    }

    [Fact]
    public void Position_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Position(-1, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Position(Small.Paths, 0)).ParamName.ShouldBe("path");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Position(0, -1)).ParamName.ShouldBe("step");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Position(0, Small.Steps + 1)).ParamName.ShouldBe("step");
        Should.Throw<InvalidOperationException>(() => run.Position(0, 1));

        run.Fill(10, int.MaxValue).ShouldBe(10);
        var complete = new Lab06Run(Small, Seed.Default);
        for (var j = 0; j < run.Paths; j++)
        {
            run.Position(j, 10).ShouldBe(complete.Position(j, 10));
            Should.Throw<InvalidOperationException>(() => run.Position(j, 11));
            Should.Throw<InvalidOperationException>(() => run.Position(j, Small.Steps));
        }

        // Beyond Steps stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => complete.Position(0, Small.Steps + 1)).ParamName.ShouldBe("step");
    }

    // ---- Snapshot values ----

    [Fact]
    public void Snapshot_PZero_EveryPathIsMinusKAndVarianceIsZero()
    {
        var run = new Lab06Run(Small with { UpProbability = 0 }, Seed.Default);
        for (var j = 0; j < run.Paths; j++)
        {
            for (var i = 0; i <= run.Steps; i++)
            {
                run.Position(j, i).ShouldBe(-i);
            }
        }

        foreach (var k in new[] { 1, 2, 199, 200 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Mean.Value.ShouldBe(-k);
            snapshot.Variance.Value.ShouldBe(0.0);
            snapshot.PositiveCount.ShouldBe(0);
            snapshot.PositiveShare.Value.ShouldBe(0.0);
            snapshot.Positions.Counts.ToArray().ShouldBe([(long)run.Paths]);
            snapshot.Positions.Below.ShouldBe(0);
            snapshot.Positions.Above.ShouldBe(0);
            snapshot.PositionMasses.ShouldBe([1.0]);
            snapshot.TimeAboveCounts[0].ShouldBe(run.Paths);
            snapshot.TimeAboveCounts.Sum().ShouldBe(run.Paths);
        }
    }

    [Fact]
    public void Snapshot_POne_EveryPathIsPlusKAndVarianceIsZero()
    {
        var run = new Lab06Run(Small with { UpProbability = 1 }, Seed.Default);
        for (var j = 0; j < run.Paths; j++)
        {
            for (var i = 0; i <= run.Steps; i++)
            {
                run.Position(j, i).ShouldBe(i);
            }
        }

        foreach (var k in new[] { 1, 2, 199, 200 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Mean.Value.ShouldBe(k);
            snapshot.Variance.Value.ShouldBe(0.0);
            snapshot.PositiveCount.ShouldBe(run.Paths);
            snapshot.PositiveShare.Value.ShouldBe(1.0);
            snapshot.Positions.Counts.ToArray().ShouldBe([(long)run.Paths]);
            snapshot.Positions.Below.ShouldBe(0);
            snapshot.Positions.Above.ShouldBe(0);
            snapshot.Positions.Mass(k).Value.ShouldBe(1.0);
            snapshot.PositionMasses.ShouldBe([1.0]);
            snapshot.TimeAboveCounts[Lab06.TimeAboveBinCount - 1].ShouldBe(run.Paths);
            snapshot.TimeAboveCounts.Sum().ShouldBe(run.Paths);
        }
    }

    [Fact]
    public void Snapshot_StatisticsUseAllPaths_NotTheFirst200()
    {
        // LAB06-2: M 400, more than the 200 paths the page draws.
        var parameters = Defaults with { Steps = 20, Paths = 400 };
        var run = new Lab06Run(parameters, Seed.Default);
        var differs = false;

        for (var k = 1; k <= parameters.Steps; k++)
        {
            var all = Enumerable.Range(0, 400).Select(j => run.Position(j, k)).ToArray();
            var expected = Reference(all);
            var snapshot = run.Snapshot(k);

            snapshot.Paths.ShouldBe(400);
            Bits(snapshot.Mean).ShouldBe(BitConverter.DoubleToInt64Bits(expected.Mean), $"k {k} mean");
            Bits(snapshot.Variance).ShouldBe(BitConverter.DoubleToInt64Bits(expected.Variance), $"k {k} variance");
            snapshot.PositiveCount.ShouldBe(expected.Positive, $"k {k} positive");
            snapshot.Positions.Total.ShouldBe(400);
            snapshot.TimeAboveCounts.Sum().ShouldBe(400);

            var first = Reference(all.Take(200).ToArray());
            differs |= first.Mean != expected.Mean;
        }

        differs.ShouldBeTrue("the first 200 paths alone give other values");
    }

    [Fact]
    public void Snapshot_MeanAndVariance_AreExactIntegerSumsOverPaths()
    {
        foreach (var (p, seed) in new[] { (0.5, Seed.Default), (0.55, new Seed(7)), (0.1, new Seed(0xffffffff)) })
        {
            var parameters = Defaults with { UpProbability = p, Steps = 300, Paths = 50 };
            var run = new Lab06Run(parameters, seed);

            foreach (var k in new[] { 1, 2, 3, 100, 299, 300 })
            {
                long sum = 0;
                long sumSquares = 0;
                for (var j = 0; j < parameters.Paths; j++)
                {
                    long s = ReferencePositions(seed, p, j, k)[k];
                    sum += s;
                    sumSquares += s * s;
                }

                const long m = 50;
                var snapshot = run.Snapshot(k);
                Bits(snapshot.Mean).ShouldBe(BitConverter.DoubleToInt64Bits((double)sum / m), $"p {p}, k {k}");
                Bits(snapshot.Variance).ShouldBe(
                    BitConverter.DoubleToInt64Bits((double)(m * sumSquares - sum * sum) / ((double)m * (m - 1))),
                    $"p {p}, k {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_OnePath_VarianceNeedsTwo()
    {
        var run = new Lab06Run(Small with { Paths = 1 }, Seed.Default);

        foreach (var k in new[] { 1, 2, 100, 200 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Variance.IsDefined.ShouldBeFalse();
            snapshot.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            snapshot.Mean.Value.ShouldBe(run.Position(0, k));
            snapshot.PositiveShare.Value.ShouldBe(run.Position(0, k) > 0 ? 1.0 : 0.0);
        }

        // At step 0 the step rule comes first.
        run.Snapshot(0).Variance.Reason.ShouldBe(new NeedsAtLeastObservations(1));
    }

    [Fact]
    public void Snapshot_AtZero_MeanVarianceAndShareNeedOne()
    {
        foreach (var run in new[] { new Lab06Run(Small, Seed.Default), Lab06Run.Unfilled(Small, Seed.Default) })
        {
            var snapshot = run.Snapshot(0);
            snapshot.Progress.ShouldBe(0);
            snapshot.Prefix.ShouldBe(0);
            snapshot.Mean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            snapshot.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            snapshot.PositiveShare.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            snapshot.PositiveCount.ShouldBe(0);
            snapshot.Theory.MeanAt(0).ShouldBe(0.0);
            snapshot.Theory.VarianceAt(0).ShouldBe(0.0);
        }
    }

    [Fact]
    public void Snapshot_AtZero_PositionsHoldEveryPathAtZeroAndTimeAboveIsEmpty()
    {
        foreach (var p in new[] { 0.0, 0.5, 1.0 })
        {
            var snapshot = new Lab06Run(Small with { UpProbability = p }, Seed.Default).Snapshot(0);
            snapshot.Positions.Counts.ToArray().ShouldBe([(long)Small.Paths]);
            snapshot.Positions.Mass(0).Value.ShouldBe(1.0);
            snapshot.Positions.Below.ShouldBe(0);
            snapshot.Positions.Above.ShouldBe(0);
            snapshot.PositionMasses.ShouldBe([1.0]);
            snapshot.TimeAboveCounts.Count.ShouldBe(Lab06.TimeAboveBinCount);
            snapshot.TimeAboveCounts.ShouldAllBe(c => c == 0);
        }
    }

    [Fact]
    public void Snapshot_Positions_AreUpCountsOverTheBinomialDisplayRange()
    {
        long below = 0;
        long above = 0;
        foreach (var (p, seed) in new[] { (0.5, Seed.Default), (0.8, new Seed(3)), (0.2, new Seed(11)) })
        {
            var parameters = Defaults with { UpProbability = p, Steps = 300, Paths = 50 };
            var run = new Lab06Run(parameters, seed);

            for (var k = 1; k <= parameters.Steps; k++)
            {
                var (lower, upper) = new Binomial(k, p).DisplayRange;
                var counts = new long[upper - lower + 1];
                long expectedBelow = 0;
                long expectedAbove = 0;
                for (var j = 0; j < parameters.Paths; j++)
                {
                    var up = (run.Position(j, k) + k) / 2;
                    if (up < lower)
                    {
                        expectedBelow += 1;
                    }
                    else if (up > upper)
                    {
                        expectedAbove += 1;
                    }
                    else
                    {
                        counts[up - lower] += 1;
                    }
                }

                var positions = run.Snapshot(k).Positions;
                positions.Counts.ToArray().ShouldBe(counts, $"p {p}, k {k}");
                positions.Below.ShouldBe(expectedBelow, $"p {p}, k {k}");
                positions.Above.ShouldBe(expectedAbove, $"p {p}, k {k}");
                positions.Total.ShouldBe(parameters.Paths);
                Should.NotThrow(() => positions.Mass(lower));
                Should.NotThrow(() => positions.Mass(upper));
                Should.Throw<ArgumentOutOfRangeException>(() => positions.Mass(lower - 1));
                Should.Throw<ArgumentOutOfRangeException>(() => positions.Mass(upper + 1));
                below += expectedBelow;
                above += expectedAbove;
            }
        }

        below.ShouldBeGreaterThan(0, "some up-count falls below the display range");
        above.ShouldBeGreaterThan(0, "some up-count falls above the display range");
    }

    [Fact]
    public void Snapshot_PositionMasses_AreBinomialMassesOverTheRange()
    {
        foreach (var p in new[] { 0.0, 0.3, 0.5, 0.55, 1.0 })
        {
            var run = new Lab06Run(Defaults with { UpProbability = p, Steps = 300, Paths = 5 }, Seed.Default);
            foreach (var k in new[] { 0, 1, 2, 7, 100, 300 })
            {
                var binomial = new Binomial(k, p);
                var (lower, upper) = binomial.DisplayRange;
                var masses = run.Snapshot(k).PositionMasses;

                masses.Count.ShouldBe(upper - lower + 1, $"p {p}, k {k}");
                for (var x = lower; x <= upper; x++)
                {
                    BitConverter.DoubleToInt64Bits(masses[x - lower]).ShouldBe(
                        BitConverter.DoubleToInt64Bits(binomial.Mass(x)), $"p {p}, k {k}, x {x}");
                }

                // DEC-22's range holds at least 99.9 % of the mass.
                masses.Sum().ShouldBeGreaterThanOrEqualTo(0.999 - 1e-12);
            }
        }
    }

    [Fact]
    public void Snapshot_TimeAbove_CountsStepsWithStrictlyPositivePosition()
    {
        var parameters = Defaults with { Steps = 300, Paths = 50 };
        var run = new Lab06Run(parameters, Seed.Default);
        var tieMatters = false;

        foreach (var k in new[] { 1, 2, 3, 20, 99, 100, 300 })
        {
            var expected = new int[Lab06.TimeAboveBinCount];
            for (var j = 0; j < parameters.Paths; j++)
            {
                var s = ReferencePositions(Seed.Default, parameters.UpProbability, j, k);
                var strict = Enumerable.Range(1, k).Count(i => s[i] > 0);
                var atOrAbove = Enumerable.Range(1, k).Count(i => s[i] >= 0);
                tieMatters |= Bin(strict, k) != Bin(atOrAbove, k);
                expected[Bin(strict, k)] += 1;
            }

            run.Snapshot(k).TimeAboveCounts.ShouldBe(expected, $"k {k}");
        }

        tieMatters.ShouldBeTrue("a step ending at 0 would change some bin if it counted");
    }

    [Fact]
    public void Snapshot_TimeAbove_EdgeFractionGoesToUpperBinAndOneToLast()
    {
        var parameters = Defaults with { Steps = 300, Paths = 50 };
        var run = new Lab06Run(parameters, Seed.Default);

        // At step 1 the fraction is 0 or 1: an up first step is in the last, closed bin.
        var first = run.Snapshot(1);
        first.TimeAboveCounts[Lab06.TimeAboveBinCount - 1].ShouldBe(first.PositiveCount);
        first.TimeAboveCounts[0].ShouldBe(parameters.Paths - first.PositiveCount);

        // Fractions on an inner edge b / 20 go to bin b, not b - 1.
        var edges = 0;
        foreach (var k in new[] { 20, 40, 100, 200, 300 })
        {
            var expected = new int[Lab06.TimeAboveBinCount];
            for (var j = 0; j < parameters.Paths; j++)
            {
                var s = ReferencePositions(Seed.Default, parameters.UpProbability, j, k);
                var a = Enumerable.Range(1, k).Count(i => s[i] > 0);
                var onEdge = a * Lab06.TimeAboveBinCount % k == 0;
                var bin = a == k ? Lab06.TimeAboveBinCount - 1 : a * Lab06.TimeAboveBinCount / k;
                if (onEdge && a > 0 && a < k)
                {
                    edges += 1;
                    bin.ShouldBe(a * Lab06.TimeAboveBinCount / k);
                }

                expected[bin] += 1;
            }

            run.Snapshot(k).TimeAboveCounts.ShouldBe(expected, $"k {k}");
        }

        edges.ShouldBeGreaterThan(0, "some path lies on an inner bin edge");

        // p = 1: every fraction is 1, in the last bin; p = 0: every fraction is 0, in the first.
        new Lab06Run(parameters with { UpProbability = 1 }, Seed.Default).Snapshot(300)
            .TimeAboveCounts[Lab06.TimeAboveBinCount - 1].ShouldBe(parameters.Paths);
        new Lab06Run(parameters with { UpProbability = 0 }, Seed.Default).Snapshot(300)
            .TimeAboveCounts[0].ShouldBe(parameters.Paths);
    }

    [Fact]
    public void Snapshot_PositiveShare_IsStrictlyAboveZeroOverAllPaths()
    {
        var parameters = Defaults with { Steps = 300, Paths = 50 };
        var run = new Lab06Run(parameters, Seed.Default);
        var tieMatters = false;

        for (var k = 1; k <= parameters.Steps; k++)
        {
            var positions = Enumerable.Range(0, parameters.Paths).Select(j => run.Position(j, k)).ToArray();
            var strict = positions.Count(s => s > 0);
            tieMatters |= positions.Count(s => s >= 0) != strict;

            var snapshot = run.Snapshot(k);
            snapshot.PositiveCount.ShouldBe(strict, $"k {k}");
            Bits(snapshot.PositiveShare).ShouldBe(BitConverter.DoubleToInt64Bits((double)strict / parameters.Paths), $"k {k}");
        }

        tieMatters.ShouldBeTrue("some path is at 0 at an even step");
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab06Run(Small, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Steps + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(0));
        Should.NotThrow(() => run.Snapshot(Small.Steps));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(100, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(100));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(101));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Steps));

        // Beyond Steps stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Steps + 1)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab06Run(Small, Seed.Default);

        var first = run.Snapshot(100);
        var second = run.Snapshot(100);

        first.ShouldNotBeSameAs(second);
        first.Positions.ShouldNotBeSameAs(second.Positions);
        first.PositionMasses.ShouldNotBeSameAs(second.PositionMasses);
        first.TimeAboveCounts.ShouldNotBeSameAs(second.TimeAboveCounts);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        AssertSnapshotEqual(first, second);

        // The lists are read-only views: the caller cannot write into the run through them.
        ((ICollection<double>)first.PositionMasses).IsReadOnly.ShouldBeTrue();
        ((ICollection<int>)first.TimeAboveCounts).IsReadOnly.ShouldBeTrue();

        // The histogram is the caller's: adding to it changes no later snapshot.
        first.Positions.Add(50);
        AssertSnapshotEqual(second, run.Snapshot(100));

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { UpProbability = 0.8, Paths = 2 }, OtherSeed);
        second.Paths.ShouldBe(Small.Paths);
        second.Positions.Total.ShouldBe(Small.Paths);
        AssertSnapshotEqual(new Lab06Run(Small, Seed.Default).Snapshot(100), second);
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var p in new[] { 0.5, 0.55 })
        {
            var parameters = Small with { UpProbability = p };
            var run = new Lab06Run(parameters, Seed.Default);

            foreach (var k in new[] { 200, 10, 100, 0, 199, 1, 100, 61 })
            {
                AssertSnapshotEqual(new Lab06Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
                AssertSnapshotEqual(new Lab06Run(parameters, Seed.Default).Snapshot(k), run.Provisional(k));
            }
        }
    }

    // ---- Provisional ----

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(123, int.MaxValue);

        foreach (var k in new[] { 0, 1, 2, 99, 100, 122, 123 })
        {
            var provisional = run.Provisional(k);
            AssertSnapshotEqual(run.Snapshot(k), provisional);
            provisional.IsProvisional.ShouldBeFalse();
        }
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(150);
        none.Progress.ShouldBe(150);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(123, int.MaxValue);
        var atReady = run.Snapshot(123);
        foreach (var k in new[] { 124, 180, 200 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(123);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(atReady, provisional);
        }

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(123);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab06Run(Small, Seed.Default).Snapshot(200), run.Provisional(200));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(100, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(Small.Steps + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(Small.Steps));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var parameters = Small with { Steps = 300, Paths = 5 };
        var run = Lab06Run.Unfilled(parameters, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(300);
        run.IsComplete.ShouldBeFalse();
        var items = run.ItemsComputed;

        run.Fill(100, int.MaxValue).ShouldBe(100);
        (run.ItemsComputed - items).ShouldBe(100 * 5);
        run.Fill(50, int.MaxValue).ShouldBe(100);
        run.Fill(300, 0).ShouldBe(100);

        // M = 5: a cap of 12 items completes two steps, and 4 completes none.
        items = run.ItemsComputed;
        run.Fill(300, 12).ShouldBe(102);
        (run.ItemsComputed - items).ShouldBe(10);
        run.Fill(300, 4).ShouldBe(102);
        run.Fill(250, int.MaxValue).ShouldBe(250);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(300);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(300);

        // A path already valid costs nothing: after growing M by one, only the new one counts.
        run.Retarget(parameters with { Paths = 6 }, Seed.Default);
        run.Ready.ShouldBe(0);
        items = run.ItemsComputed;
        run.Fill(300, 10).ShouldBe(10);
        (run.ItemsComputed - items).ShouldBe(10);

        // The five complete paths cost nothing up to K: the remaining 290 steps cost 1 each.
        run.Fill(300, 290).ShouldBe(300);
        (run.ItemsComputed - items).ShouldBe(300);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Small with { Steps = 257, Paths = 7 };
        var updated = new Lab06Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 8, 333, 7_000, int.MaxValue })
        {
            var run = Lab06Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                if (chunk < 7)
                {
                    ready.ShouldBe(before, $"chunk {chunk}");
                    break;
                }

                (ready - before).ShouldBe((int)Math.Min(chunk / 7, (long)run.Max - before), $"chunk {chunk}");
            }

            if (chunk < 7)
            {
                continue;
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
            foreach (var k in new[] { 0, 1, 100, 257 })
            {
                AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
            }
        }

        // Chunks after a paths change, where the per-step cost varies (3, then 10), give the same
        // values too.
        var grown = parameters with { Paths = 10 };
        foreach (var chunk in new[] { 10, 11, 29, 50 })
        {
            var run = Lab06Run.Unfilled(parameters, Seed.Default);
            run.Fill(120, int.MaxValue);
            run.Retarget(grown, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBeGreaterThan(before, $"chunk {chunk}");
            }

            AssertSameValues(new Lab06Run(grown, Seed.Default), run);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOneStepCost_ComputesNothing()
    {
        var parameters = Small with { Paths = 7 };
        var run = Lab06Run.Unfilled(parameters, Seed.Default);

        foreach (var maxItems in new[] { 0, 1, 6 })
        {
            run.Fill(run.Max, maxItems).ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Position(0, 1));
        }

        // With two new paths behind five complete ones a step costs 2: a cap of 1 computes nothing.
        run.Fill(run.Max, int.MaxValue);
        run.Retarget(parameters with { Paths = 9 }, Seed.Default);
        var items = run.ItemsComputed;
        run.Fill(run.Max, 1).ShouldBe(0);
        run.ItemsComputed.ShouldBe(items);
        run.Fill(run.Max, 3).ShouldBe(1);
        (run.ItemsComputed - items).ShouldBe(2);
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab06Run(Small, Seed.Default);
        run.Max.ShouldBe(Small.Steps);
        run.Steps.ShouldBe(Small.Steps);
        run.Paths.ShouldBe(Small.Paths);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe((long)Small.Steps * Small.Paths);
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Snapshot(run.Max).Prefix.ShouldBe(Small.Steps);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        // The product limit itself: an unfilled run holds no path buffer, so it is cheap.
        foreach (var parameters in new[] { Small, Defaults with { Steps = 10_000, Paths = 500 }, Defaults with { Steps = 1_000, Paths = 5_000 } })
        {
            var run = Lab06Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Steps.ShouldBe(parameters.Steps);
            run.Paths.ShouldBe(parameters.Paths);
            run.Max.ShouldBe(parameters.Steps);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Position(0, 1));
            run.Snapshot(0).Paths.ShouldBe(parameters.Paths);
        }

        Should.Throw<ArgumentNullException>(() => Lab06Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab06Run.Unfilled(Small with { Steps = 0 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab06Run.Unfilled(Defaults with { Steps = 10_000, Paths = 501 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var parameters = Small with { UpProbability = 0.45, Steps = 257, Paths = 7 };
        var updated = new Lab06Run(parameters, Seed.Default);

        var run = Lab06Run.Unfilled(parameters, Seed.Default);
        run.Fill(100, int.MaxValue).ShouldBe(100);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        foreach (var k in new[] { 0, 1, 2, 100, 200, 257 })
        {
            AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
        }
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { UpProbability = -0.1 },
            Small with { UpProbability = 1.1 },
            Small with { UpProbability = double.NaN },
            Small with { Steps = 0 },
            Small with { Steps = 10_001 },
            Small with { Paths = 0 },
            Small with { Paths = 5_001 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(run, expected, items);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        foreach (var parameters in new[] { Small with { Steps = 10_000, Paths = 501 }, Small with { Steps = 1_001, Paths = 5_000 }, Small with { Steps = 10_000, Paths = 5_000 } })
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, Seed.Default));
            Should.Throw<ArgumentException>(() => run.Update(parameters, Seed.Default));
            AssertUnchanged(run, expected, items);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_PChange_ResetsReadyAndRefillEqualsNewRun()
    {
        var changed = Small with { UpProbability = 0.55 };

        var complete = new Lab06Run(Small, Seed.Default);
        var items = complete.ItemsComputed;
        complete.Retarget(changed, Seed.Default);
        complete.Ready.ShouldBe(0);
        complete.ItemsComputed.ShouldBe(items);
        complete.Fill(complete.Max, int.MaxValue);
        (complete.ItemsComputed - items).ShouldBe((long)Small.Steps * Small.Paths);
        AssertSameValues(new Lab06Run(changed, Seed.Default), complete);

        var partial = Lab06Run.Unfilled(Small, Seed.Default);
        partial.Fill(50, int.MaxValue);
        partial.Retarget(changed, Seed.Default);
        partial.Ready.ShouldBe(0);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(changed, Seed.Default), partial);

        // Retained paths beyond M and steps beyond K are re-read too: a regrow equals a new run.
        var shrunk = new Lab06Run(Small, Seed.Default);
        shrunk.Update(Small with { Steps = 80, Paths = 4 }, Seed.Default);
        shrunk.Update(changed with { Steps = 80, Paths = 4 }, Seed.Default);
        shrunk.Update(changed, Seed.Default);
        AssertSameValues(new Lab06Run(changed, Seed.Default), shrunk);

        // Every p that differs counts, down to one ulp.
        var ulp = new Lab06Run(Small, Seed.Default);
        ulp.Retarget(Small with { UpProbability = Math.BitIncrement(0.5) }, Seed.Default);
        ulp.Ready.ShouldBe(0);
    }

    [Fact]
    public void Retarget_SameP_KeepsReadyAndComputesNothing()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(80, int.MaxValue);
        var items = run.ItemsComputed;

        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(80);
        run.ItemsComputed.ShouldBe(items);
        run.Retarget(Small with { UpProbability = 0.25 + 0.25 }, Seed.Default);
        run.Ready.ShouldBe(80);

        // 0 and -0 are one value: U < p cannot tell them apart.
        var zero = new Lab06Run(Small with { UpProbability = 0.0 }, Seed.Default);
        items = zero.ItemsComputed;
        zero.Retarget(Small with { UpProbability = -0.0 }, Seed.Default);
        zero.Ready.ShouldBe(Small.Steps);
        zero.ItemsComputed.ShouldBe(items);
        AssertSameValues(new Lab06Run(Small with { UpProbability = 0.0 }, Seed.Default), zero);
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab06Run(Small, Seed.Default);
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(Small, OtherSeed), run);

        // With the size changing at the same time, the seed still wins.
        var shrunk = new Lab06Run(Small, Seed.Default);
        shrunk.Update(Small with { Steps = 50, Paths = 3 }, Seed.Default);
        shrunk.Retarget(Small, OtherSeed);
        shrunk.Ready.ShouldBe(0);
        shrunk.Fill(shrunk.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(Small, OtherSeed), shrunk);
    }

    [Fact]
    public void Retarget_StepsGrown_KeepsReady()
    {
        var complete = new Lab06Run(Small, Seed.Default);
        var items = complete.ItemsComputed;
        complete.Retarget(Small with { Steps = 300 }, Seed.Default);
        complete.Ready.ShouldBe(200);
        complete.IsComplete.ShouldBeFalse();
        complete.ItemsComputed.ShouldBe(items);

        var partial = Lab06Run.Unfilled(Small, Seed.Default);
        partial.Fill(70, int.MaxValue);
        partial.Retarget(Small with { Steps = 300 }, Seed.Default);
        partial.Ready.ShouldBe(70);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(new Lab06Run(Small with { Steps = 300 }, Seed.Default), partial);
    }

    [Fact]
    public void Retarget_StepsShrunk_ReadyIsMinOfReadyAndK()
    {
        var run = Lab06Run.Unfilled(Small, Seed.Default);
        run.Fill(100, int.MaxValue);

        run.Retarget(Small with { Steps = 150 }, Seed.Default);
        run.Ready.ShouldBe(100);
        run.Retarget(Small with { Steps = 50 }, Seed.Default);
        run.Ready.ShouldBe(50);
        run.IsComplete.ShouldBeTrue();

        // The steps kept beyond K count again on a regrow: Ready rises back to them.
        run.Retarget(Small with { Steps = 200 }, Seed.Default);
        run.Ready.ShouldBe(100);

        var complete = new Lab06Run(Small, Seed.Default);
        complete.Retarget(Small with { Steps = 120 }, Seed.Default);
        complete.Ready.ShouldBe(120);
        complete.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void Retarget_PathsGrown_ReadyIsZeroUntilNewPathsCatchUp()
    {
        var run = new Lab06Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(Small with { Paths = 40 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(items);

        // Only the ten new paths are computed, and Ready follows them.
        run.Fill(60, int.MaxValue).ShouldBe(60);
        (run.ItemsComputed - items).ShouldBe(60L * 10);
        run.Fill(run.Max, int.MaxValue).ShouldBe(Small.Steps);
        (run.ItemsComputed - items).ShouldBe((long)Small.Steps * 10);
        AssertSameValues(new Lab06Run(Small with { Paths = 40 }, Seed.Default), run);
    }

    [Fact]
    public void Retarget_PathsShrunk_ReadyIsMinOverRemainingPaths()
    {
        var run = new Lab06Run(Small, Seed.Default);
        run.Ready.ShouldBe(200);

        // Five new paths at 0, then filled to 60.
        run.Retarget(Small with { Paths = 35 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(60, int.MaxValue).ShouldBe(60);

        // Dropping the new ones leaves only complete paths: Ready rises.
        run.Retarget(Small with { Paths = 20 }, Seed.Default);
        run.Ready.ShouldBe(200);
        run.IsComplete.ShouldBeTrue();

        // Growing back to include one of them: its 60 is the shortest prefix.
        run.Retarget(Small with { Paths = 31 }, Seed.Default);
        run.Ready.ShouldBe(60);

        // A smaller K is the bound.
        run.Retarget(Small with { Paths = 31, Steps = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Small with { UpProbability = 0.45, Steps = 240, Paths = 12 };
        var fresh = new Lab06Run(final, Seed.Default);

        var starts = new (Lab06Parameters Parameters, Seed Seed)[]
        {
            (final, OtherSeed),
            (final with { UpProbability = 0.5 }, Seed.Default),
            (final with { Steps = 60 }, Seed.Default),
            (final with { Steps = 300 }, Seed.Default),
            (final with { Paths = 4 }, Seed.Default),
            (final with { Paths = 30 }, Seed.Default),
        };

        foreach (var (parameters, seed) in starts)
        {
            var run = Lab06Run.Unfilled(parameters, seed);
            run.Fill(run.Max, 3 * run.Paths * 20 + 1);
            run.Ready.ShouldBe(Math.Min(60, run.Max));

            run.Retarget(final, Seed.Default);
            run.Fill(run.Max, 101);
            run.Update(final, Seed.Default);
            AssertSameValues(fresh, run);
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_StepsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var original = new Lab06Run(Small, Seed.Default);
        var run = new Lab06Run(Small, Seed.Default);

        run.Update(Small with { Steps = 300 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.Update(Small with { Steps = 30 }, Seed.Default);
        run.Update(Small, Seed.Default);

        foreach (var k in new[] { 0, 1, 2, 29, 30, 100, 200 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_StepsGrown_LeavesExistingStepsUnchanged()
    {
        var original = new Lab06Run(Small, Seed.Default);
        var run = new Lab06Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Steps = 300 }, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(100L * Small.Paths);
        for (var j = 0; j < Small.Paths; j++)
        {
            for (var i = 0; i <= Small.Steps; i++)
            {
                run.Position(j, i).ShouldBe(original.Position(j, i));
            }
        }

        foreach (var k in new[] { 0, 1, 100, 200 })
        {
            AssertValuesEqual(original.Snapshot(k), run.Snapshot(k), sameSteps: false);
        }

        AssertSameValues(new Lab06Run(Small with { Steps = 300 }, Seed.Default), run);
    }

    [Fact]
    public void Update_StepsShrunkThenGrown_ComputesOnlyNewSteps()
    {
        var run = new Lab06Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Steps = 100 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small with { Steps = 300 }, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(100L * Small.Paths);

        AssertSameValues(new Lab06Run(Small with { Steps = 300 }, Seed.Default), run);
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var original = new Lab06Run(Small, Seed.Default);
        var run = new Lab06Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Paths = 50 }, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(20L * Small.Steps);
        for (var j = 0; j < Small.Paths; j++)
        {
            run.Position(j, Small.Steps).ShouldBe(original.Position(j, Small.Steps));
        }

        items = run.ItemsComputed;
        run.Update(Small, Seed.Default);
        run.Update(Small with { Paths = 3 }, Seed.Default);
        run.Update(Small with { Paths = 50 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.ItemsComputed.ShouldBe(items);

        foreach (var k in new[] { 0, 1, 2, 100, 200 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_PChangeThenBack_RestoresIdenticalSnapshots()
    {
        var original = new Lab06Run(Small, Seed.Default);
        var run = new Lab06Run(Small, Seed.Default);

        run.Update(Small with { UpProbability = 0.55 }, Seed.Default);
        run.Update(Small with { UpProbability = 0 }, Seed.Default);
        run.Update(Small, Seed.Default);

        AssertSameValues(original, run);
        foreach (var k in new[] { 0, 1, 2, 100, 200 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab06Parameters, Lab06Parameters> Change, Seed Seed)[]
        {
            (p => p with { UpProbability = 0.55 }, Seed.Default),
            (p => p with { Steps = 300 }, Seed.Default),
            (p => p with { Paths = 47 }, new Seed(7)),
            (p => p with { UpProbability = 0.3, Steps = 120 }, new Seed(7)),
            (p => p with { Steps = 30, Paths = 2 }, new Seed(7)),
            (p => p with { UpProbability = 1, Paths = 50 }, new Seed(7)),
            (p => p with { Steps = 280 }, Seed.Default),
            (p => p with { UpProbability = 0, Steps = 1, Paths = 1 }, new Seed(0xdeadbeef)),
            (p => p with { UpProbability = 0.5, Steps = 211, Paths = 13 }, new Seed(0xdeadbeef)),
            (p => p with { Paths = 40, Steps = 299 }, new Seed(0xdeadbeef)),
            (p => p with { UpProbability = 0.75 }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab06Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab06Run(parameters, seed);
            AssertSameValues(fresh, run);
            foreach (var k in new[] { 0, 1, parameters.Steps / 2, parameters.Steps })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite()
    {
        foreach (var (steps, paths) in new[] { (1, 1), (10_000, 1), (1, 5_000), (1_000, 50) })
        {
            var run = Lab06Run.Unfilled(Defaults with { Steps = steps, Paths = paths }, Seed.Default);
            foreach (var p in new[] { 0.0, 0.5, 1.0 })
            {
                var parameters = Defaults with { UpProbability = p, Steps = steps, Paths = paths };
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();

                foreach (var k in new[] { 0, 1, steps / 2, steps })
                {
                    var snapshot = run.Snapshot(k);
                    AssertFiniteOrUndefined(snapshot.Mean, $"({steps}, {paths}, {p}) k {k} mean");
                    AssertFiniteOrUndefined(snapshot.Variance, $"({steps}, {paths}, {p}) k {k} variance");
                    AssertFiniteOrUndefined(snapshot.PositiveShare, $"({steps}, {paths}, {p}) k {k} share");
                    snapshot.PositionMasses.ShouldAllBe(m => double.IsFinite(m));
                    snapshot.Positions.Total.ShouldBe(paths);
                    snapshot.TimeAboveCounts.Sum().ShouldBe(k == 0 ? 0 : paths);

                    var theory = snapshot.Theory;
                    double.IsFinite(theory.MeanAt(k)).ShouldBeTrue();
                    double.IsFinite(theory.VarianceAt(k)).ShouldBeTrue();
                    double.IsFinite(theory.BandHalfWidthAt(k)).ShouldBeTrue();
                    double.IsFinite(theory.PositiveShareAt(k)).ShouldBeTrue();
                }
            }
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-021).
    // Every value is an integer or one IEEE operation on integers, so no margin is needed (Domain,
    // item 2); for the record, the nearest base uniform to p was 1.8e-6 away at pinning.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            new Lab06Parameters(UpProbability: 0.5, Steps: 500, Paths: 500), // the defaults at pinning (M 200 since DEC-151)
            [
                new GoldenPath(0, [-1, -2, -8, -18]),
                new GoldenPath(1, [1, 0, -2, -2]),
                new GoldenPath(499, [1, 2, 8, 20]),
            ],
            [
                new GoldenAt(
                    1, 0.084, 0.994933867735471, 271,
                    0, [229, 271], 0, 0,
                    [229, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 271]),
                new GoldenAt(
                    2, 0.132, 1.9464689378757516, 139,
                    0, [106, 255, 139], 0, 0,
                    [229, 0, 0, 0, 0, 0, 0, 0, 0, 0, 132, 0, 0, 0, 0, 0, 0, 0, 0, 139]),
                new GoldenAt(
                    100, 0.624, 110.9685611222445, 239,
                    34, [0, 0, 1, 1, 1, 6, 7, 4, 9, 19, 17, 28, 30, 31, 32, 34, 41, 39, 42, 27, 27, 20, 21, 13, 14, 10, 12, 6, 3, 2, 2, 0, 0], 0, 1,
                    [81, 34, 21, 17, 13, 12, 18, 20, 17, 13, 21, 14, 14, 18, 16, 16, 22, 36, 31, 66]),
                new GoldenAt(
                    500, 0.58, 525.6829659318637, 255,
                    213, [0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 2, 1, 6, 6, 3, 3, 3, 5, 1, 6, 9, 12, 6, 17, 12, 14, 4, 12, 19, 8, 17, 13, 14, 18, 16, 15, 19, 21, 17, 17, 15, 14, 16, 10, 16, 14, 14, 10, 14, 7, 1, 11, 8, 6, 4, 6, 2, 2, 4, 2, 1, 1, 0, 0, 0, 0, 1, 0, 0, 2, 0, 0, 0], 1, 0,
                    [83, 34, 23, 18, 23, 14, 13, 15, 15, 15, 10, 14, 20, 11, 12, 20, 18, 28, 31, 83]),
            ]);
    }

    // p 0.55, K 200, M 300 over the defaults. The nearest base uniform to p was 1.1e-5 away at
    // pinning.
    [Fact]
    public void Snapshot_PDriftShortRun_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults with { UpProbability = 0.55, Steps = 200, Paths = 300 },
            [
                new GoldenPath(0, [-1, -2, 0, 0]),
                new GoldenPath(1, [1, 0, 2, 0]),
                new GoldenPath(299, [-1, 0, 10, 26]),
            ],
            [
                new GoldenAt(
                    1, 0.11333333333333333, 0.9904570791527313, 167,
                    0, [133, 167], 0, 0,
                    [133, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 167]),
                new GoldenAt(
                    2, 0.2733333333333333, 1.8915942028985506, 94,
                    0, [53, 153, 94], 0, 0,
                    [133, 0, 0, 0, 0, 0, 0, 0, 0, 0, 73, 0, 0, 0, 0, 0, 0, 0, 0, 94]),
                new GoldenAt(
                    100, 10.386666666666667, 109.57574136008918, 245,
                    39, [0, 1, 0, 3, 2, 1, 1, 8, 5, 9, 6, 19, 15, 26, 19, 21, 19, 19, 27, 21, 16, 15, 8, 13, 12, 2, 7, 3, 0, 1, 0, 0, 1], 0, 0,
                    [12, 7, 6, 6, 8, 2, 10, 6, 6, 3, 9, 7, 13, 6, 10, 10, 23, 29, 29, 98]),
                new GoldenAt(
                    200, 20.433333333333334, 235.51727982162765, 268,
                    87, [0, 0, 0, 0, 0, 1, 1, 1, 5, 4, 4, 3, 9, 4, 9, 6, 10, 11, 10, 21, 17, 14, 8, 18, 12, 13, 15, 16, 17, 10, 9, 11, 5, 8, 9, 5, 3, 4, 0, 1, 0, 1, 1, 1, 2, 0, 1], 0, 0,
                    [7, 5, 4, 4, 6, 3, 3, 5, 3, 2, 3, 11, 7, 12, 7, 13, 15, 19, 50, 121]),
            ]);
    }

    // ---- Statistics ----

    // 3.8: S_100 over K 100, M 500 and seeds 0..9 (5 000 paths per p); its mean is 100 (2p - 1).
    [Fact]
    public void Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors()
    {
        foreach (var pooled in Pools)
        {
            var p = pooled.Value.UpProbability;
            var expected = PooledSteps * (2 * p - 1);
            var standardError = Math.Sqrt(TwoBinomialVariance(p) / pooled.Value.Count);
            Math.Abs(pooled.Value.Mean - expected).ShouldBeLessThanOrEqualTo(
                4 * standardError, $"p {p}: mean {pooled.Value.Mean:R} against {expected:R}");
        }
    }

    // The sample variance of the pooled S_100 within 4 SE of 400 p (1 - p); the SE from the exact
    // fourth central moment of 2 Bin(100, p): Var(s^2) = mu4 / N - sigma^4 (N - 3) / (N (N - 1)).
    [Fact]
    public void Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors()
    {
        foreach (var pooled in Pools)
        {
            var p = pooled.Value.UpProbability;
            var q = 1 - p;
            double n = PooledSteps;
            double count = pooled.Value.Count;
            var variance = TwoBinomialVariance(p);
            variance.ShouldBe(400 * p * q, 1e-12 * variance);
            var fourthMoment = 16 * n * p * q * (1 + 3 * (n - 2) * p * q);
            var standardError = Math.Sqrt(fourthMoment / count - variance * variance * (count - 3) / (count * (count - 1)));
            Math.Abs(pooled.Value.Variance - variance).ShouldBeLessThanOrEqualTo(
                4 * standardError, $"p {p}: variance {pooled.Value.Variance:R} against {variance:R}");
        }
    }

    // The pooled share of paths with S_100 > 0 within 4 binomial SE of PositiveShareAt(100).
    [Fact]
    public void Snapshot_PooledPositiveShareWithinFourBinomialStandardErrors()
    {
        foreach (var pooled in Pools)
        {
            var p = pooled.Value.UpProbability;
            var expected = Lab06Theory.For(PooledParameters(p)).PositiveShareAt(PooledSteps);
            var share = (double)pooled.Value.Positive / pooled.Value.Count;
            var standardError = Math.Sqrt(expected * (1 - expected) / pooled.Value.Count);
            Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(
                4 * standardError, $"p {p}: share {share:R} against {expected:R}");
        }
    }

    // ---- Helpers ----

    // Pinned positions of path J at progress 1, 2, 100 and K.
    private sealed record GoldenPath(int Path, int[] Positions);

    // The pinned statistics, position histogram (from Lower, the binomial display range's) and
    // time-above counts at progress P.
    private sealed record GoldenAt(
        int P, double Mean, double Variance, int PositiveCount,
        int Lower, long[] Counts, long Below, long Above, int[] TimeAbove);

    private static void AssertMatchesGolden(Lab06Parameters parameters, GoldenPath[] paths, GoldenAt[] at)
    {
        var run = new Lab06Run(parameters, Seed.Default);
        int[] progress = [1, 2, 100, parameters.Steps];

        foreach (var golden in paths)
        {
            for (var n = 0; n < progress.Length; n++)
            {
                run.Position(golden.Path, progress[n]).ShouldBe(golden.Positions[n], $"j = {golden.Path}, i = {progress[n]}");
            }
        }

        at.Select(g => g.P).ShouldBe(progress);
        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"k = {golden.P}";
            snapshot.Prefix.ShouldBe(golden.P, what);
            snapshot.Mean.IsDefined.ShouldBeTrue($"{what}, mean");
            BitConverter.DoubleToInt64Bits(snapshot.Mean.Value).ShouldBe(BitConverter.DoubleToInt64Bits(golden.Mean), $"{what}, mean");
            snapshot.Variance.IsDefined.ShouldBeTrue($"{what}, variance");
            BitConverter.DoubleToInt64Bits(snapshot.Variance.Value).ShouldBe(BitConverter.DoubleToInt64Bits(golden.Variance), $"{what}, variance");
            snapshot.PositiveCount.ShouldBe(golden.PositiveCount, $"{what}, positive count");
            new Binomial(golden.P, parameters.UpProbability).DisplayRange.Lower.ShouldBe(golden.Lower, $"{what}, lower");
            snapshot.Positions.Counts.ToArray().ShouldBe(golden.Counts, $"{what}, counts");
            snapshot.Positions.Below.ShouldBe(golden.Below, $"{what}, below");
            snapshot.Positions.Above.ShouldBe(golden.Above, $"{what}, above");
            snapshot.Positions.Total.ShouldBe(parameters.Paths, $"{what}, total");
            snapshot.TimeAboveCounts.ToArray().ShouldBe(golden.TimeAbove, $"{what}, time above");
        }
    }

    private const int PooledSteps = 100;

    private const int PooledPaths = 500;

    private const int PooledSeeds = 10;

    private static Lab06Parameters PooledParameters(double p) =>
        Defaults with { UpProbability = p, Steps = PooledSteps, Paths = PooledPaths };

    // One pool per p (500 000 steps each, paid once), shared by the statistical tests.
    private static readonly Lazy<PooledRun>[] Pools = [new(() => RunPooled(0.5)), new(() => RunPooled(0.55))];

    private sealed record PooledRun(double UpProbability, long Count, double Mean, double Variance, int Positive);

    // S_100 of every path of K 100, M 500 over seeds 0..9, pooled by exact long sums.
    private static PooledRun RunPooled(double p)
    {
        var parameters = PooledParameters(p);
        var run = Lab06Run.Unfilled(parameters, new Seed(0));
        long count = 0, sum = 0, sumSquares = 0;
        var positive = 0;

        for (var s = 0; s < PooledSeeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            positive += run.Snapshot(PooledSteps).PositiveCount;
            for (var j = 0; j < PooledPaths; j++)
            {
                long position = run.Position(j, PooledSteps);
                count += 1;
                sum += position;
                sumSquares += position * position;
            }
        }

        var mean = (double)sum / count;
        var variance = (double)(count * sumSquares - sum * sum) / ((double)count * (count - 1));
        return new PooledRun(p, count, mean, variance, positive);
    }

    // The variance of S_100 = 2 Bin(100, p) - 100: 4 n p (1 - p).
    private static double TwoBinomialVariance(double p) => 4.0 * PooledSteps * p * (1 - p);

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

    // A failed Retarget left the inputs, the ready prefix and every value as they were.
    private static void AssertUnchanged(Lab06Run run, Lab06Snapshot expected, long items)
    {
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Steps.ShouldBe(Small.Steps);
        run.Paths.ShouldBe(Small.Paths);
        run.Ready.ShouldBe(expected.Prefix);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(expected, run.Snapshot(expected.Prefix));
    }

    // The same inputs, ready prefix and every ready position of every path.
    private static void AssertSameValues(Lab06Run expected, Lab06Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Steps.ShouldBe(expected.Steps);
        actual.Paths.ShouldBe(expected.Paths);
        actual.Ready.ShouldBe(expected.Ready);
        for (var j = 0; j < expected.Paths; j++)
        {
            for (var i = 0; i <= expected.Ready; i++)
            {
                actual.Position(j, i).ShouldBe(expected.Position(j, i), $"path {j}, step {i}");
            }
        }

        AssertSnapshotEqual(expected.Snapshot(expected.Ready), actual.Snapshot(actual.Ready));
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab06Snapshot expected, Lab06Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress; the theory too unless the
    // two runs have a different K.
    private static void AssertValuesEqual(Lab06Snapshot expected, Lab06Snapshot actual, bool sameSteps = true)
    {
        actual.Paths.ShouldBe(expected.Paths);
        AssertEstimateEqual(expected.Mean, actual.Mean, "mean");
        AssertEstimateEqual(expected.Variance, actual.Variance, "variance");
        actual.PositiveCount.ShouldBe(expected.PositiveCount, "positive count");
        AssertEstimateEqual(expected.PositiveShare, actual.PositiveShare, "positive share");
        actual.Positions.Counts.ToArray().ShouldBe(expected.Positions.Counts.ToArray(), "positions");
        actual.Positions.Below.ShouldBe(expected.Positions.Below, "below");
        actual.Positions.Above.ShouldBe(expected.Positions.Above, "above");
        actual.Positions.Total.ShouldBe(expected.Positions.Total, "total");
        actual.PositionMasses.Select(BitConverter.DoubleToInt64Bits).ShouldBe(
            expected.PositionMasses.Select(BitConverter.DoubleToInt64Bits), "masses");
        actual.TimeAboveCounts.ShouldBe(expected.TimeAboveCounts, "time above");
        actual.Theory.UpProbability.ShouldBe(expected.Theory.UpProbability, "theory p");
        if (sameSteps)
        {
            actual.Theory.ShouldBe(expected.Theory, "theory");
        }
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual).ShouldBe(Bits(expected), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static long Bits(Estimate estimate) => BitConverter.DoubleToInt64Bits(estimate.Value);

    // The mean, the sample variance (M - 1) and the count above zero of the given positions, by
    // the stated formula over exact long sums.
    private static (double Mean, double Variance, int Positive) Reference(int[] positions)
    {
        long m = positions.Length;
        var sum = positions.Sum(s => (long)s);
        var sumSquares = positions.Sum(s => (long)s * s);
        var variance = (double)(m * sumSquares - sum * sum) / ((double)m * (m - 1));
        return ((double)sum / m, variance, positions.Count(s => s > 0));
    }

    // The time-above bin of a / k: the largest b in 0..19 with b / 20 <= a / k.
    private static int Bin(int a, int k)
    {
        var bin = 0;
        while (bin + 1 < Lab06.TimeAboveBinCount && (bin + 1) * k <= Lab06.TimeAboveBinCount * a)
        {
            bin += 1;
        }

        return bin;
    }

    private static double[] BaseUniforms(Seed seed, int j, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab06", "steps"), (ulong)j));
        var u = new double[count];
        for (var i = 0; i < count; i++)
        {
            u[i] = generator.NextUniform();
        }

        return u;
    }

    // S_0 .. S_count of path j by the engine v1 transform, from the stream directly.
    private static int[] ReferencePositions(Seed seed, double p, int j, int count)
    {
        var u = BaseUniforms(seed, j, count);
        var s = new int[count + 1];
        for (var i = 1; i <= count; i++)
        {
            s[i] = s[i - 1] + (u[i - 1] < p ? 1 : -1);
        }

        return s;
    }
}
