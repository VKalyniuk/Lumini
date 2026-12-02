using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab02RunTests
{
    private static readonly Lab02Parameters Defaults = Lab02Parameters.From(Lab02.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    public static TheoryData<Lab02Distribution> Distributions =>
    [
        Lab02Distribution.Normal,
        Lab02Distribution.Uniform,
        Lab02Distribution.Exponential,
        Lab02Distribution.Binomial,
        Lab02Distribution.Poisson,
        Lab02Distribution.Cauchy,
    ];

    public static TheoryData<Lab02Distribution> AffineDistributions =>
    [
        Lab02Distribution.Normal,
        Lab02Distribution.Uniform,
        Lab02Distribution.Exponential,
        Lab02Distribution.Cauchy,
    ];

    [Fact]
    public void Observation_SequenceJ_ReadsTheLab02ObsStreamJInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var small = Defaults with { Observations = 300, Sequences = 7 };

            // a 0, b 1 gives u exactly; mu 0, sigma 1 gives Phi^-1(u) exactly.
            var uniform = new Lab02Run(small with { Distribution = Lab02Distribution.Uniform }, seed);
            var normal = new Lab02Run(small with { Distribution = Lab02Distribution.Normal }, seed);

            for (var j = 0; j < small.Sequences; j++)
            {
                var u = BaseUniforms(seed, j, small.Observations);
                for (var i = 0; i < small.Observations; i++)
                {
                    uniform.Observation(j, i).ShouldBe(u[i], $"seed {seed}, j = {j}, i = {i}");
                    normal.Observation(j, i).ShouldBe(Normal.InverseCdf(u[i]), $"seed {seed}, j = {j}, i = {i}");
                }
            }
        }

        var run = new Lab02Run(Defaults, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(-1, 0)).ParamName.ShouldBe("sequence");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(run.Sequences, 0)).ParamName.ShouldBe("sequence");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, -1)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, run.Observations)).ParamName.ShouldBe("i");
    }

    [Fact]
    public void Observation_BeyondReady_Throws()
    {
        var run = Empty(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Observation(0, 0));

        run.Fill(10, int.MaxValue).ShouldBe(10);
        for (var j = 0; j < run.Sequences; j++)
        {
            run.Observation(j, 9).ShouldBe(new Lab02Run(Defaults, Seed.Default).Observation(j, 9));
            Should.Throw<InvalidOperationException>(() => run.Observation(j, 10));
        }

        // Beyond Observations stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, run.Observations));
    }

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(2_000);
        run.IsComplete.ShouldBeFalse();
        var items = run.ItemsComputed;

        run.Fill(100, int.MaxValue).ShouldBe(100);
        (run.ItemsComputed - items).ShouldBe(100 * 5);
        run.Fill(50, int.MaxValue).ShouldBe(100);
        run.Fill(2_000, 0).ShouldBe(100);

        // M = 5: a cap of 12 items completes two progress units, and 4 completes none.
        items = run.ItemsComputed;
        run.Fill(2_000, 12).ShouldBe(102);
        (run.ItemsComputed - items).ShouldBe(10);
        run.Fill(2_000, 4).ShouldBe(102);
        run.Fill(1_000, int.MaxValue).ShouldBe(1_000);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(2_000);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(2_000);

        // A sequence already valid costs nothing: after growing M by one, only the new one counts.
        run.Retarget(Defaults with { Sequences = 6 }, Seed.Default);
        run.Ready.ShouldBe(0);
        items = run.ItemsComputed;
        run.Fill(2_000, 10).ShouldBe(10);
        (run.ItemsComputed - items).ShouldBe(10);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Fill_InChunksOfAnySize_EqualsUpdate(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, Observations = 1_517, Sequences = 7 };
        var updated = new Lab02Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 8, 333, 7_000, int.MaxValue })
        {
            var run = Empty(parameters, Seed.Default);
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
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Empty(Defaults, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_DuringPartialFill_SupersedesOldInputs(Lab02Distribution distribution)
    {
        var final = Defaults with { Distribution = distribution, Observations = 1_200, Sequences = 6 };
        var fresh = new Lab02Run(final, Seed.Default);

        var starts = new (Lab02Parameters Parameters, Seed Seed)[]
        {
            (final, OtherSeed),
            (final with { Distribution = Other(distribution) }, Seed.Default),
            (ModelChanged(final), Seed.Default),
            (final with { Observations = 300 }, Seed.Default),
            (final with { Observations = 2_000 }, Seed.Default),
            (final with { Sequences = 2 }, Seed.Default),
            (final with { Sequences = 9 }, Seed.Default),
        };

        foreach (var (parameters, seed) in starts)
        {
            var run = Empty(parameters, seed);
            run.Fill(run.Max, 3 * run.Sequences * 100 + 1);
            run.Ready.ShouldBe(Math.Min(300, run.Max));

            run.Retarget(final, Seed.Default);
            run.Fill(run.Max, 1_001);
            run.Update(final, Seed.Default);
            AssertSameValues(fresh, run);
        }
    }

    [Fact]
    public void Ready_AfterRetarget_IsTheShortestCurrentPrefixOverAllSequences()
    {
        var run = new Lab02Run(Defaults, Seed.Default);
        run.Ready.ShouldBe(2_000);

        // Three new sequences at 0.
        run.Retarget(Defaults with { Sequences = 8 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(2_000, 3 * 100).ShouldBe(100);

        // Dropping the new ones leaves only complete sequences: Ready rises.
        run.Retarget(Defaults with { Sequences = 3 }, Seed.Default);
        run.Ready.ShouldBe(2_000);

        // Growing back to include one of them: its 100 is the shortest prefix.
        run.Retarget(Defaults with { Sequences = 6 }, Seed.Default);
        run.Ready.ShouldBe(100);

        // A smaller n is the bound.
        run.Retarget(Defaults with { Sequences = 6, Observations = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
        run.Retarget(Defaults with { Sequences = 3, Observations = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
    }

    [Theory]
    [MemberData(nameof(AffineDistributions))]
    public void Retarget_AffineFamilyModelChange_KeepsReady(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var changed = ModelChanged(parameters);

        var complete = new Lab02Run(parameters, Seed.Default);
        var items = complete.ItemsComputed;
        var drawn = complete.UniformsDrawn;
        complete.Retarget(changed, Seed.Default);
        complete.Ready.ShouldBe(2_000);
        complete.IsComplete.ShouldBeTrue();
        complete.ItemsComputed.ShouldBe(items);
        complete.UniformsDrawn.ShouldBe(drawn);
        AssertSameValues(new Lab02Run(changed, Seed.Default), complete);

        var partial = Empty(parameters, Seed.Default);
        partial.Fill(250, int.MaxValue);
        partial.Retarget(changed, Seed.Default);
        partial.Ready.ShouldBe(250);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(new Lab02Run(changed, Seed.Default), partial);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_SeedOrDistributionChange_ResetsReadyToZero(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };

        var seedChanged = new Lab02Run(parameters, Seed.Default);
        seedChanged.Retarget(parameters, OtherSeed);
        seedChanged.Ready.ShouldBe(0);
        seedChanged.Fill(seedChanged.Max, int.MaxValue);
        AssertSameValues(new Lab02Run(parameters, OtherSeed), seedChanged);

        var switched = parameters with { Distribution = Other(distribution) };
        var distributionChanged = new Lab02Run(parameters, Seed.Default);
        var drawn = distributionChanged.UniformsDrawn;
        distributionChanged.Retarget(switched, Seed.Default);
        distributionChanged.Ready.ShouldBe(0);
        distributionChanged.Fill(distributionChanged.Max, int.MaxValue);
        distributionChanged.UniformsDrawn.ShouldBe(drawn);
        AssertSameValues(new Lab02Run(switched, Seed.Default), distributionChanged);
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(700, int.MaxValue);
        var expected = Snapshot(run);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        var invalid = new[]
        {
            Defaults with { Observations = 0 },
            Defaults with { Observations = 100_001 },
            Defaults with { Sequences = 0 },
            Defaults with { Sequences = 51 },
            Defaults with { ExponentialRate = 0 },
            Defaults with { Distribution = Lab02Distribution.Normal, Sigma = 0 },
            Defaults with { Distribution = Lab02Distribution.Uniform, A = 1, B = 1.005 },
            Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyScale = 0 },
            Defaults with { Distribution = (Lab02Distribution)6 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            var actual = Snapshot(run);
            actual.Ready.ShouldBe(expected.Ready);
            actual.Max.ShouldBe(expected.Max);
            actual.Values.ShouldBe(expected.Values);
            run.Parameters.ShouldBe(Defaults);
            run.Seed.ShouldBe(Seed.Default);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab02Run(Defaults, Seed.Default), run);
    }

    [Fact]
    public void Retarget_DiscreteModelChange_ResetsReadyToZero()
    {
        var binomial = Defaults with { Distribution = Lab02Distribution.Binomial };
        var poisson = Defaults with { Distribution = Lab02Distribution.Poisson };
        var changes = new (Lab02Parameters From, Lab02Parameters To)[]
        {
            (binomial, binomial with { Probability = 0.7 }),
            (binomial, binomial with { Trials = 50 }),
            (poisson, poisson with { PoissonRate = 12 }),
        };

        foreach (var (start, to) in changes)
        {
            var run = new Lab02Run(start, Seed.Default);
            var drawn = run.UniformsDrawn;
            run.Retarget(to, Seed.Default);
            run.Ready.ShouldBe(0);
            run.Fill(run.Max, int.MaxValue);
            run.UniformsDrawn.ShouldBe(drawn);
            AssertSameValues(new Lab02Run(to, Seed.Default), run);

            // Retained sequences beyond M and n are invalidated too: a regrow recomputes them.
            var shrunk = new Lab02Run(start, Seed.Default);
            shrunk.Retarget(start with { Sequences = 2, Observations = 500 }, Seed.Default);
            shrunk.Retarget(to with { Sequences = 2, Observations = 500 }, Seed.Default);
            shrunk.Ready.ShouldBe(0);
            shrunk.Update(to, Seed.Default);
            AssertSameValues(new Lab02Run(to, Seed.Default), shrunk);
        }
    }

    [Fact]
    public void Retarget_ViewChange_RebuildsNothingAndKeepsReady()
    {
        var views = new[]
        {
            Defaults with { XAxis = Lab02XAxis.Linear },
            Defaults with { ShowBand = false },
            Defaults with { XAxis = Lab02XAxis.Linear, ShowBand = false },
        };

        foreach (var view in views)
        {
            var run = Empty(Defaults, Seed.Default);
            run.Fill(400, int.MaxValue);
            var items = run.ItemsComputed;
            var drawn = run.UniformsDrawn;

            run.Retarget(view, Seed.Default);
            run.Ready.ShouldBe(400);
            run.ItemsComputed.ShouldBe(items);
            run.UniformsDrawn.ShouldBe(drawn);
            run.Parameters.ShouldBe(view);

            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(new Lab02Run(view, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_SequencesGrownThenShrunkBeforeFill_RestoresReady()
    {
        var run = new Lab02Run(Defaults, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(Defaults with { Sequences = 10 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Retarget(Defaults, Seed.Default);
        run.Ready.ShouldBe(2_000);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(items);
        AssertSameValues(new Lab02Run(Defaults, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ObservationsShrunk_ReadyIsMinOfReadyAndN()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(100, int.MaxValue);

        run.Retarget(Defaults with { Observations = 500 }, Seed.Default);
        run.Ready.ShouldBe(100);
        run.Retarget(Defaults with { Observations = 50 }, Seed.Default);
        run.Ready.ShouldBe(50);
        run.IsComplete.ShouldBeTrue();

        var complete = new Lab02Run(Defaults, Seed.Default);
        complete.Retarget(Defaults with { Observations = 1_000 }, Seed.Default);
        complete.Ready.ShouldBe(1_000);
        complete.IsComplete.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Constructor_LeavesRunComplete(Lab02Distribution distribution)
    {
        var run = new Lab02Run(Defaults with { Distribution = distribution }, Seed.Default);
        run.Max.ShouldBe(2_000);
        run.Observations.ShouldBe(2_000);
        run.Sequences.ShouldBe(5);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(2_000L * 5);
        run.UniformsDrawn.ShouldBe(2_000L * 5);
        run.Parameters.ShouldBe(Defaults with { Distribution = distribution });
        run.Seed.ShouldBe(Seed.Default);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void RunningMean_UsesOnlyTheFirstKObservations(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var full = new Lab02Run(parameters, Seed.Default);
        var shorter = new Lab02Run(parameters with { Observations = 30 }, Seed.Default);
        var partial = Empty(parameters, Seed.Default);
        partial.Fill(30, int.MaxValue);

        for (var j = 0; j < parameters.Sequences; j++)
        {
            for (var k = 1; k <= 30; k++)
            {
                shorter.RunningMean(j, k).ShouldBe(full.RunningMean(j, k));
                partial.RunningMean(j, k).ShouldBe(full.RunningMean(j, k));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void RunningMean_StandardisedMean_EqualsRunningStatisticsMeanBitwise(Lab02Distribution distribution)
    {
        // The identity model, so RunningMean is r itself: mu 0 sigma 1, a 0 b 1, rate 1, x0 0 gamma 1;
        // Binomial and Poisson keep their defaults (r is the mean of the observations).
        var parameters = Defaults with { Distribution = distribution, Observations = 3_000, Sequences = 3 };
        var run = new Lab02Run(parameters, Seed.Default);
        var discrete = distribution switch
        {
            Lab02Distribution.Binomial => (DiscreteDistribution)new BinomialDistribution(parameters.Trials, parameters.Probability),
            Lab02Distribution.Poisson => new PoissonDistribution(parameters.PoissonRate),
            _ => null,
        };

        for (var j = 0; j < parameters.Sequences; j++)
        {
            var u = BaseUniforms(Seed.Default, j, parameters.Observations);
            var statistics = new RunningStatistics();
            for (var i = 0; i < parameters.Observations; i++)
            {
                var value = distribution switch
                {
                    Lab02Distribution.Normal => Normal.InverseCdf(u[i]),
                    Lab02Distribution.Uniform => u[i],
                    Lab02Distribution.Exponential => -Math.Log(1.0 - u[i]),
                    Lab02Distribution.Cauchy => Math.Tan(Math.PI * (u[i] - 0.5)),
                    _ => discrete!.FromUniform(u[i]),
                };

                statistics.Add(value);
                run.RunningMean(j, i + 1).ShouldBe(statistics.Mean.Value, $"j = {j}, k = {i + 1}");
            }
        }
    }

    public static TheoryData<Lab02Parameters> RangeCorners =>
    [
        Defaults with { Distribution = Lab02Distribution.Normal, Mu = 10, Sigma = 0.05 },
        Defaults with { Distribution = Lab02Distribution.Uniform, A = -10, B = 10 },
        Defaults with { Distribution = Lab02Distribution.Uniform, A = 9.99, B = 10 },
        Defaults with { Distribution = Lab02Distribution.Exponential, ExponentialRate = 0.1 },
        Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyLocation = 5, CauchyScale = 5 },
    ];

    [Theory]
    [MemberData(nameof(RangeCorners))]
    public void RunningMean_AffineFamiliesAtRangeCorners_EqualsMeanOfObservationsWithinTolerance(Lab02Parameters corner)
    {
        var parameters = corner with { Observations = 100_000, Sequences = 1 };
        var run = new Lab02Run(parameters, Seed.Default);

        var statistics = new RunningStatistics();
        for (var i = 0; i < parameters.Observations; i++)
        {
            statistics.Add(run.Observation(0, i));
        }

        var expected = statistics.Mean.Value;
        run.RunningMean(0, parameters.Observations).ShouldBe(expected, Relative(expected));
    }

    [Fact]
    public void RunningMean_OutOfRange_Throws()
    {
        var run = new Lab02Run(Defaults, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(-1, 1)).ParamName.ShouldBe("sequence");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(run.Sequences, 1)).ParamName.ShouldBe("sequence");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(0, 0)).ParamName.ShouldBe("k");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(0, run.Observations + 1)).ParamName.ShouldBe("k");

        // A sequence kept for a regrow is outside 0..Sequences-1 after a shrink.
        run.Retarget(Defaults with { Sequences = 2 }, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(2, 1)).ParamName.ShouldBe("sequence");
    }

    [Fact]
    public void RunningMean_BeyondReady_Throws()
    {
        var run = Empty(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.RunningMean(0, 1));

        run.Fill(25, int.MaxValue);
        run.RunningMean(4, 25).ShouldBe(new Lab02Run(Defaults, Seed.Default).RunningMean(4, 25));
        Should.Throw<InvalidOperationException>(() => run.RunningMean(4, 26));
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningMean(4, run.Observations + 1));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ModelChange_KeepsTheSameUniforms(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var changed = ModelChanged(parameters);
        var run = new Lab02Run(parameters, Seed.Default);
        var drawn = run.UniformsDrawn;

        run.Update(changed, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn);

        var reference = Reference(changed);
        for (var j = 0; j < run.Sequences; j++)
        {
            var u = BaseUniforms(Seed.Default, j, run.Observations);
            foreach (var i in new[] { 0, 1, 999, 1_999 })
            {
                run.Observation(j, i).ShouldBe(reference(u[i]), $"j = {j}, i = {i}");
            }
        }

        AssertSameValues(new Lab02Run(changed, Seed.Default), run);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ObservationsChange_LeavesRemainingItemsUnchanged(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var original = new Lab02Run(parameters, Seed.Default);
        var run = new Lab02Run(parameters, Seed.Default);
        var drawn = run.UniformsDrawn;

        run.Update(parameters with { Observations = 500 }, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn);
        AssertPrefixEqual(original, run, 500);

        run.Update(parameters, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn);
        AssertPrefixEqual(original, run, 2_000);

        run.Update(parameters with { Observations = 3_000 }, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn + 1_000L * 5);
        AssertPrefixEqual(original, run, 2_000);
        AssertSameValues(new Lab02Run(parameters with { Observations = 3_000 }, Seed.Default), run);
    }

    [Fact]
    public void Update_DistributionSwitch_ReusesTheSameUniforms()
    {
        var run = new Lab02Run(Defaults, Seed.Default);
        var drawn = run.UniformsDrawn;

        foreach (var distribution in new[]
                 {
                     Lab02Distribution.Normal, Lab02Distribution.Cauchy, Lab02Distribution.Binomial,
                     Lab02Distribution.Uniform, Lab02Distribution.Poisson, Lab02Distribution.Exponential,
                 })
        {
            var parameters = Defaults with { Distribution = distribution };
            run.Update(parameters, Seed.Default);
            run.UniformsDrawn.ShouldBe(drawn);

            var reference = Reference(parameters);
            for (var j = 0; j < run.Sequences; j++)
            {
                var u = BaseUniforms(Seed.Default, j, run.Observations);
                foreach (var i in new[] { 0, 1, 1_000, 1_999 })
                {
                    run.Observation(j, i).ShouldBe(reference(u[i]), $"{distribution}, j = {j}, i = {i}");
                }
            }

            AssertSameValues(new Lab02Run(parameters, Seed.Default), run);
        }
    }

    // ---- Task 4: Lab02Snapshot, Lab02Theory, Snapshot and Provisional ----

    public static TheoryData<Lab02Distribution> CatalogueDistributions =>
    [
        Lab02Distribution.Normal,
        Lab02Distribution.Uniform,
        Lab02Distribution.Exponential,
        Lab02Distribution.Binomial,
        Lab02Distribution.Poisson,
    ];

    private static bool NeedsOne(Estimate estimate) => estimate.Reason is NeedsAtLeastObservations { Count: 1 };

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_EachDistributionDefault_MatchesPinnedV1GoldenValues(Lab02Distribution distribution)
    {
        var run = new Lab02Run(Defaults with { Distribution = distribution }, Seed.Default);
        var golden = GoldenOf(distribution);

        // Golden margin first: no base uniform at a CDF step, so every discrete observation is exact.
        if (run.Discrete is { } discrete)
        {
            AssertNoUniformAtCdfStep(run, discrete);
        }

        // Uniform, Binomial and Poisson observations and means use no libm: bit-exact. The others
        // go through Normal.InverseCdf, Math.Log or Math.Tan: the Q-003 tolerance.
        var exact = distribution is Lab02Distribution.Uniform or Lab02Distribution.Binomial or Lab02Distribution.Poisson;
        AssertGolden(run.Observation(1, 1), golden.Observation11, exact, "X_(1,1)");
        AssertGolden(run.Observation(4, 1_999), golden.Observation41999, exact, "X_(4,1999)");

        foreach (var at in golden.At)
        {
            var snapshot = run.Snapshot(at.K);
            snapshot.Progress.ShouldBe(at.K);
            snapshot.Prefix.ShouldBe(at.K);
            snapshot.IsProvisional.ShouldBeFalse();
            snapshot.Means.Count.ShouldBe(5);
            snapshot.Errors.Count.ShouldBe(5);

            for (var j = 0; j < 5; j++)
            {
                AssertGolden(snapshot.Means[j].Value, at.Means[j], exact, $"k = {at.K}, mean {j}");
            }

            if (at.Errors is null)
            {
                // Cauchy: nothing but the means is defined.
                snapshot.Errors.ShouldAllBe(e => e.Reason is NoFiniteMean);
                snapshot.StandardError.Reason.ShouldBeOfType<NoFiniteMean>();
                snapshot.BandHalfWidth.Reason.ShouldBeOfType<NoFiniteMean>();
                snapshot.InsideBandShare.Reason.ShouldBeOfType<NoFiniteMean>();
                continue;
            }

            for (var j = 0; j < 5; j++)
            {
                AssertGolden(snapshot.Errors[j].Value, at.Errors[j], exact, $"k = {at.K}, error {j}");
            }

            // The theory is integer-derived arithmetic and Math.Sqrt (correctly rounded): bit-exact.
            AssertGolden(snapshot.StandardError.Value, at.StandardError, exact: true, $"k = {at.K}, standard error");
            AssertGolden(snapshot.BandHalfWidth.Value, at.BandHalfWidth, exact: true, $"k = {at.K}, band");

            // Golden margin first: no error near the band edge, so the count inside is exact.
            var halfWidth = snapshot.BandHalfWidth.Value;
            foreach (var error in snapshot.Errors)
            {
                Math.Abs(error.Value - halfWidth).ShouldBeGreaterThan(1e-9 * halfWidth, $"k = {at.K}: error {error.Value:R} at the band edge {halfWidth:R}");
            }

            AssertGolden(snapshot.InsideBandShare.Value, at.InsideBandShare, exact: true, $"k = {at.K}, share");
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_ProgressZeroEachCatalogueDistribution_MeansErrorsBandAndShareAreUndefinedNeedingOne(Lab02Distribution distribution)
    {
        var run = new Lab02Run(Defaults with { Distribution = distribution }, Seed.Default);

        foreach (var snapshot in new[] { run.Snapshot(0), run.Provisional(0), Empty(run.Parameters, Seed.Default).Snapshot(0) })
        {
            snapshot.Progress.ShouldBe(0);
            snapshot.Prefix.ShouldBe(0);
            snapshot.IsProvisional.ShouldBeFalse();
            snapshot.Means.Count.ShouldBe(5);
            snapshot.Errors.Count.ShouldBe(5);
            snapshot.Means.ShouldAllBe(e => NeedsOne(e));
            snapshot.Errors.ShouldAllBe(e => NeedsOne(e));
            NeedsOne(snapshot.StandardError).ShouldBeTrue();
            NeedsOne(snapshot.BandHalfWidth).ShouldBeTrue();
            NeedsOne(snapshot.InsideBandShare).ShouldBeTrue();
            snapshot.Theory.Mean.IsDefined.ShouldBeTrue();
            snapshot.Theory.StandardDeviation.IsDefined.ShouldBeTrue();
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab02Run(Defaults with { Observations = 100 }, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(101)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(0));
        Should.NotThrow(() => run.Snapshot(100));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Empty(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(100, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(100));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(101));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(2_000));

        // Beyond Observations stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(2_001)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        foreach (var distribution in new[] { Lab02Distribution.Normal, Lab02Distribution.Poisson, Lab02Distribution.Cauchy })
        {
            var run = new Lab02Run(Defaults with { Distribution = distribution }, Seed.Default);

            var first = run.Snapshot(500);
            var second = run.Snapshot(500);

            first.ShouldNotBeSameAs(second);
            first.Means.ShouldNotBeSameAs(second.Means);
            first.Errors.ShouldNotBeSameAs(second.Errors);
            first.Theory.ShouldNotBeSameAs(second.Theory);
            AssertSnapshotEqual(first, second);

            // The lists are read-only views: the caller cannot write into the run through them.
            ((ICollection<Estimate>)first.Means).IsReadOnly.ShouldBeTrue();
            ((ICollection<Estimate>)first.Errors).IsReadOnly.ShouldBeTrue();

            // A later change of the run leaves an earlier snapshot as it was.
            run.Update(ModelChanged(run.Parameters) with { Sequences = 2 }, OtherSeed);
            AssertSnapshotEqual(second, first);
            first.Means.Count.ShouldBe(5);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_AtOrBelowReady_EqualsSnapshot(Lab02Distribution distribution)
    {
        var run = Empty(Defaults with { Distribution = distribution }, Seed.Default);
        run.Fill(1_234, int.MaxValue);

        foreach (var k in new[] { 0, 1, 2, 999, 1_000, 1_233, 1_234 })
        {
            var provisional = run.Provisional(k);
            AssertSnapshotEqual(run.Snapshot(k), provisional);
            provisional.IsProvisional.ShouldBeFalse();
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_PrefixIsReadyProgressIsK(Lab02Distribution distribution)
    {
        var run = Empty(Defaults with { Distribution = distribution }, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(1_500);
        none.Progress.ShouldBe(1_500);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(1_234, int.MaxValue);
        var atReady = run.Snapshot(1_234);
        foreach (var k in new[] { 1_235, 1_800, 2_000 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(1_234);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(atReady, provisional);
        }

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(1_234);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab02Run(run.Parameters, Seed.Default).Snapshot(2_000), run.Provisional(2_000));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_000, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(2_001)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(2_000));
    }

    [Fact]
    public void Snapshot_DegenerateBinomial_BandZeroMeansExactShareOne()
    {
        foreach (var (probability, value) in new[] { (0.0, 0.0), (1.0, 20.0) })
        {
            var run = new Lab02Run(Defaults with { Distribution = Lab02Distribution.Binomial, Trials = 20, Probability = probability }, Seed.Default);

            foreach (var k in new[] { 1, 2, 1_000, 2_000 })
            {
                var snapshot = run.Snapshot(k);
                snapshot.Theory.Mean.Value.ShouldBe(value);
                snapshot.Theory.StandardDeviation.Value.ShouldBe(0.0);
                snapshot.Means.ShouldAllBe(e => e.Value == value);
                snapshot.Errors.ShouldAllBe(e => e.Value == 0.0);
                snapshot.StandardError.Value.ShouldBe(0.0);
                snapshot.BandHalfWidth.Value.ShouldBe(0.0);

                // The band is closed: an error of 0 is inside a band of half width 0.
                snapshot.InsideBandShare.Value.ShouldBe(1.0);
            }
        }
    }

    [Fact]
    public void Update_SequencesGrown_LeavesExistingSequencesUnchanged()
    {
        var original = new Lab02Run(Defaults, Seed.Default);
        var run = new Lab02Run(Defaults, Seed.Default);
        var items = run.ItemsComputed;
        var drawn = run.UniformsDrawn;

        var grown = Defaults with { Sequences = 12 };
        run.Update(grown, Seed.Default);

        // Only the seven new sequences are computed; the first five are neither redrawn nor recomputed.
        (run.ItemsComputed - items).ShouldBe(7L * 2_000);
        (run.UniformsDrawn - drawn).ShouldBe(7L * 2_000);
        AssertPrefixEqual(original, run, 2_000);

        foreach (var k in new[] { 1, 2, 1_000, 2_000 })
        {
            var before = original.Snapshot(k);
            var after = run.Snapshot(k);
            after.Means.Count.ShouldBe(12);
            for (var j = 0; j < 5; j++)
            {
                Bits(after.Means[j]).ShouldBe(Bits(before.Means[j]), $"k = {k}, mean {j}");
                Bits(after.Errors[j]).ShouldBe(Bits(before.Errors[j]), $"k = {k}, error {j}");
            }

            Bits(after.StandardError).ShouldBe(Bits(before.StandardError));
            AssertSnapshotEqual(new Lab02Run(grown, Seed.Default).Snapshot(k), after);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_SequencesGrownThenShrunk_RestoresIdenticalSnapshots(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var original = new Lab02Run(parameters, Seed.Default);
        var run = new Lab02Run(parameters, Seed.Default);

        run.Update(parameters with { Sequences = 20 }, Seed.Default);
        run.Update(parameters, Seed.Default);
        var drawn = run.UniformsDrawn;
        var items = run.ItemsComputed;

        foreach (var k in new[] { 0, 1, 2, 1_000, 2_000 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }

        // Growing back reuses the retained sequences.
        run.Update(parameters with { Sequences = 20 }, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(new Lab02Run(parameters with { Sequences = 20 }, Seed.Default).Snapshot(2_000), run.Snapshot(2_000));
    }

    [Fact]
    public void Snapshot_CauchyAtAnyProgressIncludingZero_TheoryErrorsBandAndShareAreUndefinedNoFiniteMean()
    {
        var parameters = Defaults with { Distribution = Lab02Distribution.Cauchy };
        var complete = new Lab02Run(parameters, Seed.Default);
        var partial = Empty(parameters, Seed.Default);
        partial.Fill(700, int.MaxValue);

        var snapshots = new[] { 0, 1, 2, 699, 700 }.Select(partial.Snapshot)
            .Concat(new[] { 0, 1, 2, 1_000, 1_999, 2_000 }.Select(complete.Snapshot))
            .Concat(new[] { 0, 1_000, 2_000 }.Select(partial.Provisional));

        foreach (var snapshot in snapshots)
        {
            snapshot.Theory.Mean.Reason.ShouldBeOfType<NoFiniteMean>();
            snapshot.Theory.StandardDeviation.Reason.ShouldBeOfType<NoFiniteMean>();
            snapshot.Errors.Count.ShouldBe(5);
            snapshot.Errors.ShouldAllBe(e => e.Reason is NoFiniteMean);
            snapshot.StandardError.Reason.ShouldBeOfType<NoFiniteMean>();
            snapshot.BandHalfWidth.Reason.ShouldBeOfType<NoFiniteMean>();
            snapshot.InsideBandShare.Reason.ShouldBeOfType<NoFiniteMean>();
        }
    }

    [Fact]
    public void Snapshot_CauchyProgressZero_MeansAreUndefinedNeedingOne()
    {
        var parameters = Defaults with { Distribution = Lab02Distribution.Cauchy };
        var run = new Lab02Run(parameters, Seed.Default);

        foreach (var snapshot in new[] { run.Snapshot(0), run.Provisional(0), Empty(parameters, Seed.Default).Provisional(2_000) })
        {
            snapshot.Prefix.ShouldBe(0);
            snapshot.Means.Count.ShouldBe(5);
            snapshot.Means.ShouldAllBe(e => NeedsOne(e));
        }
    }

    [Fact]
    public void Snapshot_CauchyFromProgressOne_MeansAreDefinedAndFinite()
    {
        var runs = new[]
        {
            new Lab02Run(Defaults with { Distribution = Lab02Distribution.Cauchy }, Seed.Default),
            new Lab02Run(Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyLocation = 5, CauchyScale = 5, Observations = 100_000, Sequences = 1 }, Seed.Default),
            new Lab02Run(Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyLocation = -5, CauchyScale = 0.1, Sequences = 50 }, new Seed(0)),
        };

        foreach (var run in runs)
        {
            for (var k = 1; k <= run.Observations; k++)
            {
                var snapshot = run.Snapshot(k);
                for (var j = 0; j < run.Sequences; j++)
                {
                    var mean = snapshot.Means[j];
                    if (!mean.IsDefined || !double.IsFinite(mean.Value))
                    {
                        mean.IsDefined.ShouldBeTrue($"k = {k}, j = {j}");
                        double.IsFinite(mean.Value).ShouldBeTrue($"k = {k}, j = {j}: {mean.Value:R}");
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_InsideBandShare_CountsClosedBandOverAllSequences(Lab02Distribution distribution)
    {
        var run = new Lab02Run(Defaults with { Distribution = distribution, Observations = 400, Sequences = 50 }, Seed.Default);
        var seen = new HashSet<int>();

        for (var k = 1; k <= run.Observations; k++)
        {
            var snapshot = run.Snapshot(k);
            var halfWidth = snapshot.BandHalfWidth.Value;
            var inside = snapshot.Errors.Count(e => e.Value <= halfWidth);
            Bits(snapshot.InsideBandShare).ShouldBe(BitConverter.DoubleToInt64Bits((double)inside / 50), $"k = {k}");
            seen.Add(inside);
        }

        // Over 400 progress points the count is not stuck at one value.
        seen.Count.ShouldBeGreaterThan(1);

        // M = 1: the share is 0 or 1.
        var single = new Lab02Run(Defaults with { Distribution = distribution, Observations = 400, Sequences = 1 }, Seed.Default);
        for (var k = 1; k <= single.Observations; k++)
        {
            var snapshot = single.Snapshot(k);
            snapshot.InsideBandShare.Value.ShouldBe(snapshot.Errors[0].Value <= snapshot.BandHalfWidth.Value ? 1.0 : 0.0);
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_Errors_AreAbsoluteDistanceToTheMean(Lab02Distribution distribution)
    {
        var run = new Lab02Run(ModelChanged(Defaults with { Distribution = distribution }) with { Observations = 300, Sequences = 7 }, Seed.Default);
        var expected = CatalogueOf(run.Parameters).Mean;

        for (var k = 1; k <= run.Observations; k++)
        {
            var snapshot = run.Snapshot(k);
            for (var j = 0; j < run.Sequences; j++)
            {
                Bits(snapshot.Means[j]).ShouldBe(BitConverter.DoubleToInt64Bits(run.RunningMean(j, k)));
                Bits(snapshot.Errors[j]).ShouldBe(BitConverter.DoubleToInt64Bits(Math.Abs(run.RunningMean(j, k) - expected)), $"k = {k}, j = {j}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_StandardError_IsSigmaOverRootK(Lab02Distribution distribution)
    {
        foreach (var parameters in new[] { Defaults with { Distribution = distribution }, ModelChanged(Defaults with { Distribution = distribution }) })
        {
            var run = new Lab02Run(parameters, Seed.Default);
            var sigma = Math.Sqrt(CatalogueOf(parameters).Variance);

            for (var k = 1; k <= run.Observations; k++)
            {
                Bits(run.Snapshot(k).StandardError).ShouldBe(BitConverter.DoubleToInt64Bits(sigma / Math.Sqrt(k)), $"k = {k}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_BandHalfWidth_IsZTimesSigmaOverRootK(Lab02Distribution distribution)
    {
        Lab02.BandZ.ShouldBe(1.96);
        foreach (var parameters in new[] { Defaults with { Distribution = distribution }, ModelChanged(Defaults with { Distribution = distribution }) })
        {
            var run = new Lab02Run(parameters, Seed.Default);
            var sigma = Math.Sqrt(CatalogueOf(parameters).Variance);

            for (var k = 1; k <= run.Observations; k++)
            {
                Bits(run.Snapshot(k).BandHalfWidth).ShouldBe(BitConverter.DoubleToInt64Bits(1.96 * (sigma / Math.Sqrt(k))), $"k = {k}");
            }
        }
    }

    public static TheoryData<Lab02Parameters> ParameterCorners =>
    [
        Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyLocation = -5, CauchyScale = 5 },
        Defaults with { Distribution = Lab02Distribution.Cauchy, CauchyLocation = 5, CauchyScale = 5 },
        Defaults with { Distribution = Lab02Distribution.Binomial, Trials = 200, Probability = 0 },
        Defaults with { Distribution = Lab02Distribution.Binomial, Trials = 200, Probability = 1 },
        Defaults with { Distribution = Lab02Distribution.Poisson, PoissonRate = 50 },
        Defaults with { Distribution = Lab02Distribution.Uniform, A = -10, B = -9.99 },
        Defaults with { Distribution = Lab02Distribution.Uniform, A = 9.99, B = 10 },
    ];

    [Theory]
    [MemberData(nameof(ParameterCorners))]
    public void Update_ParameterRangeCorners_DoNotThrowAndMeansAreFinite(Lab02Parameters corner)
    {
        foreach (var sequences in new[] { 1, 50 })
        {
            var parameters = corner with { Observations = 1, Sequences = sequences };
            var run = new Lab02Run(Defaults, Seed.Default);
            Should.NotThrow(() => run.Update(parameters, Seed.Default));
            Should.NotThrow(() => new Lab02Run(parameters, Seed.Default));

            var snapshot = run.Snapshot(1);
            snapshot.Means.Count.ShouldBe(sequences);
            snapshot.Means.ShouldAllBe(e => e.IsDefined && double.IsFinite(e.Value));
            if (corner.Distribution != Lab02Distribution.Cauchy)
            {
                snapshot.Errors.ShouldAllBe(e => e.IsDefined && double.IsFinite(e.Value));
                double.IsFinite(snapshot.BandHalfWidth.Value).ShouldBeTrue();
                snapshot.InsideBandShare.Value.ShouldBeInRange(0.0, 1.0);
            }
        }
    }

    [Fact]
    public void Snapshot_Theory_MatchesTheCatalogue()
    {
        var cases = new[]
        {
            Defaults with { Distribution = Lab02Distribution.Normal, Mu = 2, Sigma = 3 },
            Defaults with { Distribution = Lab02Distribution.Uniform, A = -2, B = 6 },
            Defaults with { Distribution = Lab02Distribution.Exponential, ExponentialRate = 2.5 },
            Defaults with { Distribution = Lab02Distribution.Binomial, Trials = 10, Probability = 0.4 },
            Defaults with { Distribution = Lab02Distribution.Poisson, PoissonRate = 3.5 },
        };

        foreach (var parameters in cases)
        {
            var catalogue = CatalogueOf(parameters);
            var run = new Lab02Run(parameters with { Observations = 10 }, Seed.Default);
            foreach (var theory in new[] { run.Snapshot(0).Theory, run.Snapshot(10).Theory })
            {
                Bits(theory.Mean).ShouldBe(BitConverter.DoubleToInt64Bits(catalogue.Mean), $"{parameters.Distribution}");
                Bits(theory.StandardDeviation).ShouldBe(BitConverter.DoubleToInt64Bits(Math.Sqrt(catalogue.Variance)), $"{parameters.Distribution}");
            }
        }

        var normal = new Lab02Run(cases[0], Seed.Default).Snapshot(0).Theory;
        normal.Mean.Value.ShouldBe(2);
        normal.StandardDeviation.Value.ShouldBe(3);
        new Lab02Run(cases[4], Seed.Default).Snapshot(0).Theory.Mean.Value.ShouldBe(3.5);

        var cauchy = new Lab02Run(Defaults with { Distribution = Lab02Distribution.Cauchy }, Seed.Default).Snapshot(2_000).Theory;
        cauchy.Mean.Reason.ShouldBeOfType<NoFiniteMean>();
        cauchy.StandardDeviation.Reason.ShouldBeOfType<NoFiniteMean>();
    }

    [Fact]
    public void Snapshot_CatalogueTransforms_MatchLab01ForTheSameUniform()
    {
        var lab01Defaults = Lab01Parameters.From(Lab01.Definition.Defaults());
        var cases = new[]
        {
            Defaults with { Distribution = Lab02Distribution.Normal },
            Defaults with { Distribution = Lab02Distribution.Normal, Mu = -3.5, Sigma = 2.25 },
            Defaults with { Distribution = Lab02Distribution.Uniform },
            Defaults with { Distribution = Lab02Distribution.Uniform, A = -7, B = 4.5 },
            Defaults with { Distribution = Lab02Distribution.Exponential },
            Defaults with { Distribution = Lab02Distribution.Exponential, ExponentialRate = 3.3 },
            Defaults with { Distribution = Lab02Distribution.Binomial },
            Defaults with { Distribution = Lab02Distribution.Binomial, Trials = 137, Probability = 0.81 },
            Defaults with { Distribution = Lab02Distribution.Poisson },
            Defaults with { Distribution = Lab02Distribution.Poisson, PoissonRate = 31.5 },
        };

        foreach (var p in cases)
        {
            var lab02 = new Lab02Run(p with { Observations = 300, Sequences = 3 }, Seed.Default);
            var lab01 = new Lab01Run(
                lab01Defaults with
                {
                    Distribution = Enum.Parse<Lab01Distribution>(p.Distribution.ToString()),
                    Mu = p.Mu,
                    Sigma = p.Sigma,
                    A = p.A,
                    B = p.B,
                    ExponentialRate = p.ExponentialRate,
                    Trials = p.Trials,
                    Probability = p.Probability,
                    PoissonRate = p.PoissonRate,
                    SampleSize = 300,
                },
                Seed.Default);

            // Each lab's observation is the catalogue transform of its own base uniform, so the two
            // labs map the same uniform to the same value, bitwise.
            var transform = Reference(p);
            for (var i = 0; i < 300; i++)
            {
                var lab01Uniform = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab01", "obs"), (ulong)i)).NextUniform();
                BitConverter.DoubleToInt64Bits(lab01.Observation(i))
                    .ShouldBe(BitConverter.DoubleToInt64Bits(transform(lab01Uniform)), $"{p.Distribution}, LAB01 i = {i}");
            }

            for (var j = 0; j < 3; j++)
            {
                var u = BaseUniforms(Seed.Default, j, 300);
                for (var i = 0; i < 300; i++)
                {
                    BitConverter.DoubleToInt64Bits(lab02.Observation(j, i))
                        .ShouldBe(BitConverter.DoubleToInt64Bits(transform(u[i])), $"{p.Distribution}, LAB02 j = {j}, i = {i}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var original = new Lab02Run(parameters, Seed.Default);
        var run = new Lab02Run(parameters, Seed.Default);

        run.Update(parameters with { Observations = 10_000 }, Seed.Default);
        run.Update(parameters, Seed.Default);
        run.Update(parameters with { Observations = 300 }, Seed.Default);
        run.Update(parameters, Seed.Default);

        foreach (var k in new[] { 0, 1, 2, 299, 300, 1_000, 2_000 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Func<Lab02Parameters, Lab02Parameters> Change, Seed Seed)[]
        {
            (p => p with { ExponentialRate = 2.5 }, Seed.Default),
            (p => p with { Observations = 12_000 }, Seed.Default),
            (p => p with { Sequences = 17 }, new Seed(7)),
            (p => p with { Distribution = Lab02Distribution.Cauchy, CauchyScale = 3 }, new Seed(7)),
            (p => p with { Observations = 300, Sequences = 2 }, new Seed(7)),
            (p => p with { Distribution = Lab02Distribution.Poisson, PoissonRate = 22, Sequences = 30 }, new Seed(7)),
            (p => p with { Observations = 9_000 }, Seed.Default),
            (p => p with { Distribution = Lab02Distribution.Normal, Sigma = 0.4, XAxis = Lab02XAxis.Linear }, Seed.Default),
            (p => p with { Distribution = Lab02Distribution.Uniform, A = -4, B = -3.5, ShowBand = false }, new Seed(0xdeadbeef)),
            (p => p with { Observations = 1, Sequences = 50 }, new Seed(0xdeadbeef)),
            (p => p with { Distribution = Lab02Distribution.Binomial, Trials = 200, Probability = 0.02, Observations = 4_321 }, new Seed(0xdeadbeef)),
            (p => p with { Distribution = Lab02Distribution.Binomial, Probability = 0.5, Sequences = 5 }, new Seed(0xdeadbeef)),
            (p => p with { Distribution = Lab02Distribution.Normal }, new Seed(1)),
            (p => p with { Distribution = Lab02Distribution.Exponential, Observations = 100_000, Sequences = 3 }, Seed.Default),
        };

        var run = new Lab02Run(Defaults, Seed.Default);
        foreach (var (change, seed) in steps)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab02Run(parameters, seed);
            AssertSameValues(fresh, run);
            foreach (var k in new[] { 0, 1, parameters.Observations / 2, parameters.Observations })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var distribution in new[] { Lab02Distribution.Normal, Lab02Distribution.Binomial, Lab02Distribution.Cauchy })
        {
            var parameters = Defaults with { Distribution = distribution };
            var run = new Lab02Run(parameters, Seed.Default);

            foreach (var k in new[] { 2_000, 10, 1_000, 0, 1_999, 1, 1_000, 61 })
            {
                AssertSnapshotEqual(new Lab02Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
                AssertSnapshotEqual(new Lab02Run(parameters, Seed.Default).Snapshot(k), run.Provisional(k));
            }
        }
    }

    [Theory]
    [MemberData(nameof(CatalogueDistributions))]
    public void Snapshot_EachCatalogueDefault_MeanOfEstimatesOver200SeedsWithinFourStandardErrors(Lab02Distribution distribution)
    {
        const int seeds = 200;
        var parameters = Defaults with { Distribution = distribution, Observations = 1_000, Sequences = 1 };
        var run = new Lab02Run(parameters, new Seed(0));
        var means = new double[seeds];
        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            means[s] = run.Snapshot(1_000).Means[0].Value;
        }

        var expected = run.Snapshot(0).Theory.Mean.Value;
        var mean = means.Average();
        var sumOfSquares = means.Sum(e => (e - mean) * (e - mean));
        var standardError = Math.Sqrt(sumOfSquares / (seeds - 1)) / Math.Sqrt(seeds);

        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{distribution}: {mean:R} against {expected:R}");
    }

    [Fact]
    public void Snapshot_NormalDefaults_BandCoverageWithinFourBinomialStandardErrors()
    {
        // For a Normal source the running mean is exactly N(mu, sigma^2 / k), so the closed band's
        // coverage is 2 Phi(1.96) - 1.
        const double coverage = 0.9500042;
        const int seeds = 200;
        var parameters = Defaults with { Distribution = Lab02Distribution.Normal, Observations = 100, Sequences = 50 };
        var run = new Lab02Run(parameters, new Seed(0));
        var inside = 0;
        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var snapshot = run.Snapshot(100);
            var halfWidth = snapshot.BandHalfWidth.Value;
            inside += snapshot.Errors.Count(e => e.Value <= halfWidth);
        }

        const int indicators = seeds * 50;
        var share = (double)inside / indicators;
        var standardError = Math.Sqrt(coverage * (1 - coverage) / indicators);

        Math.Abs(share - coverage).ShouldBeLessThanOrEqualTo(4 * standardError, $"share {share:R} ({inside} of {indicators})");
    }

    // ---- Task 6: Lab02Run.Unfilled and Lab02Theory.For ----

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { Observations = 100_000, Sequences = 50 } })
        {
            var run = Lab02Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Observations.ShouldBe(parameters.Observations);
            run.Sequences.ShouldBe(parameters.Sequences);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.UniformsDrawn.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Observation(0, 0));
            run.Snapshot(0).Means.Count.ShouldBe(parameters.Sequences);
        }

        Should.Throw<ArgumentNullException>(() => Lab02Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab02Run.Unfilled(Defaults with { Observations = 0 }, Seed.Default));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Unfilled_ThenFill_EqualsUpdate(Lab02Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, Observations = 1_517, Sequences = 7 };
        var updated = new Lab02Run(parameters, Seed.Default);

        var run = Lab02Run.Unfilled(parameters, Seed.Default);
        run.Fill(500, int.MaxValue).ShouldBe(500);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.UniformsDrawn.ShouldBe(updated.UniformsDrawn);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        foreach (var k in new[] { 0, 1, 2, 500, 1_000, 1_517 })
        {
            AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void TheoryFor_EqualsSnapshotTheory(Lab02Distribution distribution)
    {
        foreach (var parameters in new[] { Defaults with { Distribution = distribution }, ModelChanged(Defaults with { Distribution = distribution }) })
        {
            var theory = Lab02Theory.For(parameters);
            var run = new Lab02Run(parameters, Seed.Default);

            foreach (var expected in new[] { run.Snapshot(0).Theory, run.Snapshot(run.Max).Theory, Lab02Run.Unfilled(parameters, Seed.Default).Snapshot(0).Theory })
            {
                AssertEstimateEqual(expected.Mean, theory.Mean, $"{distribution}: theory mean");
                AssertEstimateEqual(expected.StandardDeviation, theory.StandardDeviation, $"{distribution}: theory sd");
            }

            if (distribution == Lab02Distribution.Cauchy)
            {
                theory.Mean.Reason.ShouldBeOfType<NoFiniteMean>();
                theory.StandardDeviation.Reason.ShouldBeOfType<NoFiniteMean>();
            }
            else
            {
                var catalogue = CatalogueOf(parameters);
                Bits(theory.Mean).ShouldBe(BitConverter.DoubleToInt64Bits(catalogue.Mean));
                Bits(theory.StandardDeviation).ShouldBe(BitConverter.DoubleToInt64Bits(Math.Sqrt(catalogue.Variance)));
            }
        }

        Should.Throw<ArgumentNullException>(() => Lab02Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab02Theory.For(Defaults with { Observations = 0 }));
    }

    // The golden-margin precondition for Binomial and Poisson: no base uniform any sequence uses
    // lies within 1e-9 of a CDF step, so every observation is the same on every platform.
    private static void AssertNoUniformAtCdfStep(Lab02Run run, DiscreteDistribution distribution)
    {
        var steps = Enumerable.Range(0, distribution.DisplayRange.Upper + 50).Select(distribution.Cdf).ToArray();
        for (var j = 0; j < run.Sequences; j++)
        {
            var u = BaseUniforms(run.Seed, j, run.Observations);
            for (var i = 0; i < u.Length; i++)
            {
                foreach (var step in steps)
                {
                    if (Math.Abs(u[i] - step) <= 1e-9)
                    {
                        Math.Abs(u[i] - step).ShouldBeGreaterThan(1e-9, $"U_({j},{i}) = {u[i]:R} is at a CDF step {step:R}");
                    }
                }
            }
        }
    }

    private static void AssertGolden(double actual, double expected, bool exact, string what)
    {
        if (exact)
        {
            BitConverter.DoubleToInt64Bits(actual).ShouldBe(BitConverter.DoubleToInt64Bits(expected), $"{what}: {actual:R} against {expected:R}");
        }
        else
        {
            actual.ShouldBe(expected, Relative(expected), what);
        }
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab02Snapshot expected, Lab02Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab02Snapshot expected, Lab02Snapshot actual)
    {
        actual.Means.Count.ShouldBe(expected.Means.Count);
        actual.Errors.Count.ShouldBe(expected.Errors.Count);
        for (var j = 0; j < expected.Means.Count; j++)
        {
            AssertEstimateEqual(expected.Means[j], actual.Means[j], $"mean {j}");
            AssertEstimateEqual(expected.Errors[j], actual.Errors[j], $"error {j}");
        }

        AssertEstimateEqual(expected.StandardError, actual.StandardError, "standard error");
        AssertEstimateEqual(expected.BandHalfWidth, actual.BandHalfWidth, "band");
        AssertEstimateEqual(expected.InsideBandShare, actual.InsideBandShare, "share");
        AssertEstimateEqual(expected.Theory.Mean, actual.Theory.Mean, "theory mean");
        AssertEstimateEqual(expected.Theory.StandardDeviation, actual.Theory.StandardDeviation, "theory sd");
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

    // The catalogue distribution of a catalogue parameter set, built independently of the run.
    private static (double Mean, double Variance) CatalogueOf(Lab02Parameters p) =>
        p.Distribution switch
        {
            Lab02Distribution.Normal => (new NormalDistribution(p.Mu, p.Sigma).Mean, new NormalDistribution(p.Mu, p.Sigma).Variance),
            Lab02Distribution.Uniform => (new UniformDistribution(p.A, p.B).Mean, new UniformDistribution(p.A, p.B).Variance),
            Lab02Distribution.Exponential => (new ExponentialDistribution(p.ExponentialRate).Mean, new ExponentialDistribution(p.ExponentialRate).Variance),
            Lab02Distribution.Binomial => (new BinomialDistribution(p.Trials, p.Probability).Mean, new BinomialDistribution(p.Trials, p.Probability).Variance),
            Lab02Distribution.Poisson => (new PoissonDistribution(p.PoissonRate).Mean, new PoissonDistribution(p.PoissonRate).Variance),
            _ => throw new ArgumentOutOfRangeException(nameof(p)),
        };

    private static Golden GoldenOf(Lab02Distribution distribution) =>
        distribution switch
        {
            Lab02Distribution.Normal => new Golden(
                -0.5908076362540345,
                -0.8333532828880523,
                [
                    new GoldenAt(
                        1,
                        [0.24273944414100496, 0.6885525231608381, -1.672828888860878, -2.29132446864705, 1.2858465197877025],
                        [0.24273944414100496, 0.6885525231608381, 1.672828888860878, 2.29132446864705, 1.2858465197877025],
                        1, 1.96, 0.8),
                    new GoldenAt(
                        2,
                        [0.28387026978235497, 0.048872443453401804, -0.6985323050516499, -1.9653437610009077, 0.5426273156025351],
                        [0.28387026978235497, 0.048872443453401804, 0.6985323050516499, 1.9653437610009077, 0.5426273156025351],
                        0.7071067811865475, 1.385929291125633, 0.8),
                    new GoldenAt(
                        1_000,
                        [0.020769727582972953, -0.011625637723559094, 0.04691861409963503, -0.02219777086758263, -0.022915906293521394],
                        [0.020769727582972953, 0.011625637723559094, 0.04691861409963503, 0.02219777086758263, 0.022915906293521394],
                        0.03162277660168379, 0.06198064213930023, 1),
                    new GoldenAt(
                        2_000,
                        [0.002527432698800369, 0.007233047472555953, 0.021045988125523434, -0.022805480483317278, -0.022318887990472012],
                        [0.002527432698800369, 0.007233047472555953, 0.021045988125523434, 0.022805480483317278, 0.022318887990472012],
                        0.022360679774997897, 0.04382693235899588, 1),
                ]),
            Lab02Distribution.Uniform => new Golden(
                0.27732465894213687,
                0.20232275699400726,
                [
                    new GoldenAt(
                        1,
                        [0.5958963754452885, 0.754447546584143, 0.047180493010836266, 0.010972327220535427, 0.9007516843808466],
                        [0.0958963754452885, 0.25444754658414304, 0.45281950698916373, 0.4890276727794646, 0.40075168438084663],
                        0.28867513459481287, 0.5658032638058332, 1),
                    new GoldenAt(
                        2,
                        [0.6116531270642765, 0.51588610276314, 0.32790796609547124, 0.030770581479174774, 0.6606302674741554],
                        [0.11165312706427655, 0.015886102763139953, 0.17209203390452876, 0.4692294185208252, 0.16063026747415543],
                        0.20412414523193148, 0.4000833246545857, 0.8),
                    new GoldenAt(
                        1_000,
                        [0.506777940982564, 0.49488729278934085, 0.5135580742392982, 0.49547496520899287, 0.4925597378115556],
                        [0.0067779409825640125, 0.005112707210659151, 0.013558074239298223, 0.004525034791007132, 0.007440262188444402],
                        0.009128709291752768, 0.017892270211835426, 1),
                    new GoldenAt(
                        2_000,
                        [0.5002801170895704, 0.5023349824451567, 0.5066392977719577, 0.49542224338287166, 0.4935267768617542],
                        [0.0002801170895704308, 0.0023349824451567303, 0.006639297771957708, 0.004577756617128337, 0.006473223138245776],
                        0.006454972243679027, 0.012651745597610894, 1),
                ]),
            Lab02Distribution.Exponential => new Golden(
                0.3247952018538979,
                0.226051220733252,
                [
                    new GoldenAt(
                        1,
                        [0.9060839374880173, 1.4042446950344507, 0.04832978782026591, 0.011032967185186532, 2.3101303306505017],
                        [0.0939160625119827, 0.4042446950344507, 0.9516702121797341, 0.9889670328148135, 1.3101303306505017],
                        1, 1.96, 1),
                    new GoldenAt(
                        2,
                        [0.9466801357458351, 0.8645199484441743, 0.493222780300154, 0.03146260768530669, 1.4278676098673577],
                        [0.053319864254164906, 0.13548005155582565, 0.506777219699846, 0.9685373923146933, 0.4278676098673577],
                        0.7071067811865475, 1.385929291125633, 1),
                    new GoldenAt(
                        1_000,
                        [1.014157273479437, 0.9788055070073707, 1.058130487521432, 0.9814769811362151, 0.974702403816337],
                        [0.014157273479437071, 0.02119449299262932, 0.058130487521431906, 0.018523018863784935, 0.025297596183663007],
                        0.03162277660168379, 0.06198064213930023, 1),
                    new GoldenAt(
                        2_000,
                        [1.0017866598757021, 1.0081767393468366, 1.0212171971702504, 0.9772133954398061, 0.9836522176544913],
                        [0.0017866598757021457, 0.008176739346836603, 0.02121719717025039, 0.02278660456019388, 0.01634778234550871],
                        0.022360679774997897, 0.04382693235899588, 1),
                ]),
            Lab02Distribution.Binomial => new Golden(
                5,
                4,
                [
                    new GoldenAt(
                        1,
                        [6, 7, 3, 2, 9],
                        [0, 1, 3, 4, 3],
                        2.0493901531919194, 4.016804700256162, 1),
                    new GoldenAt(
                        2,
                        [6.5, 6, 5, 2.5, 7.5],
                        [0.5, 0, 1, 3.5, 1.5],
                        1.4491376746189435, 2.840309842253129, 0.8),
                    new GoldenAt(
                        1_000,
                        [6.037999999999987, 5.973000000000001, 6.103999999999999, 5.974000000000005, 5.947000000000005],
                        [0.03799999999998693, 0.026999999999999247, 0.1039999999999992, 0.02599999999999536, 0.05299999999999461],
                        0.0648074069840786, 0.12702251768879405, 1),
                    new GoldenAt(
                        2_000,
                        [6.005500000000014, 6.013499999999986, 6.044999999999996, 5.957500000000003, 5.950999999999994],
                        [0.005500000000013827, 0.0134999999999863, 0.044999999999996376, 0.042499999999996874, 0.049000000000005706],
                        0.04582575694955839, 0.08981848362113445, 1),
                ]),
            Lab02Distribution.Poisson => new Golden(
                3,
                2,
                [
                    new GoldenAt(
                        1,
                        [4, 5, 1, 0, 7],
                        [0, 1, 3, 4, 3],
                        2, 3.92, 0.8),
                    new GoldenAt(
                        2,
                        [4, 4, 2.5, 0.5, 5],
                        [0, 0, 1.5, 3.5, 1],
                        1.414213562373095, 2.771858582251266, 0.8),
                    new GoldenAt(
                        1_000,
                        [4.031, 3.9679999999999924, 4.097000000000001, 3.981, 3.949999999999996],
                        [0.030999999999999694, 0.03200000000000758, 0.09700000000000131, 0.019000000000000128, 0.05000000000000382],
                        0.06324555320336758, 0.12396128427860045, 1),
                    new GoldenAt(
                        2_000,
                        [4.000499999999999, 4.0174999999999965, 4.03999999999999, 3.961500000000005, 3.9524999999999935],
                        [0.0004999999999988347, 0.01749999999999652, 0.039999999999990266, 0.038499999999995094, 0.04750000000000654],
                        0.044721359549995794, 0.08765386471799176, 1),
                ]),
            Lab02Distribution.Cauchy => new Golden(
                -0.8415283285952055,
                -1.3554704892645304,
                [
                    new GoldenAt(1, [0.3107254147754618, 1.0283426176071435, -6.697161984899117, -28.998752555399253, 3.102594437382429], null, 0, 0, 0),
                    new GoldenAt(2, [0.3669184306934561, 0.09340714450596899, -3.17098747157196, -17.620146846061534, 1.4237706832325208], null, 0, 0, 0),
                    new GoldenAt(1_000, [0.26301770153994397, 6.552271878579936, 1.1438418946854425, 1.145135422448046, -1.146545667514099], null, 0, 0, 0),
                    new GoldenAt(2_000, [0.8979103628120506, 2.900717597604164, 0.5465032853175111, -0.2102343266475274, -0.31297586564685387], null, 0, 0, 0),
                ]),
            _ => throw new ArgumentOutOfRangeException(nameof(distribution)),
        };

    // Engine v1 LAB02 golden values for one distribution's defaults, seed 3f9a01c2, n = 2 000,
    // M = 5: the observations X_(1,1) and X_(4,1999), and the snapshot at each pinned progress.
    private sealed record Golden(double Observation11, double Observation41999, GoldenAt[] At);

    // The snapshot at progress K: Means and Errors per sequence (Errors null under Cauchy, where
    // the standard error, band and share are undefined and their fields unused).
    private sealed record GoldenAt(
        int K,
        double[] Means,
        double[]? Errors,
        double StandardError,
        double BandHalfWidth,
        double InsideBandShare);

    // A run at Ready 0 for the inputs: built complete for another seed, then retargeted.
    private static Lab02Run Empty(Lab02Parameters parameters, Seed seed)
    {
        var run = new Lab02Run(parameters, seed == OtherSeed ? Seed.Default : OtherSeed);
        run.Retarget(parameters, seed);
        run.Ready.ShouldBe(0);
        return run;
    }

    private static double[] BaseUniforms(Seed seed, int j, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab02", "obs"), (ulong)j));
        var u = new double[count];
        for (var i = 0; i < count; i++)
        {
            u[i] = generator.NextUniform();
        }

        return u;
    }

    // The engine v1 transform of one base uniform, through the catalogue types.
    private static Func<double, double> Reference(Lab02Parameters p) =>
        p.Distribution switch
        {
            Lab02Distribution.Normal => new NormalDistribution(p.Mu, p.Sigma).FromUniform,
            Lab02Distribution.Uniform => new UniformDistribution(p.A, p.B).FromUniform,
            Lab02Distribution.Exponential => new ExponentialDistribution(p.ExponentialRate).FromUniform,
            Lab02Distribution.Binomial => u => new BinomialDistribution(p.Trials, p.Probability).FromUniform(u),
            Lab02Distribution.Poisson => u => new PoissonDistribution(p.PoissonRate).FromUniform(u),
            _ => new CauchyDistribution(p.CauchyLocation, p.CauchyScale).FromUniform,
        };

    // Another distribution than the given one.
    private static Lab02Distribution Other(Lab02Distribution distribution) =>
        distribution == Lab02Distribution.Normal ? Lab02Distribution.Cauchy : Lab02Distribution.Normal;

    // The same distribution with a different model.
    private static Lab02Parameters ModelChanged(Lab02Parameters p) =>
        p.Distribution switch
        {
            Lab02Distribution.Normal => p with { Mu = 2.5, Sigma = 0.3 },
            Lab02Distribution.Uniform => p with { A = -3, B = 7 },
            Lab02Distribution.Exponential => p with { ExponentialRate = 2.5 },
            Lab02Distribution.Binomial => p with { Trials = 40, Probability = 0.65 },
            Lab02Distribution.Poisson => p with { PoissonRate = 9 },
            _ => p with { CauchyLocation = -1.5, CauchyScale = 3 },
        };

    // Every observation and running mean the run reports, bitwise, and Ready.
    private static (int Ready, int Max, double[] Values) Snapshot(Lab02Run run)
    {
        var values = new List<double>();
        for (var j = 0; j < run.Sequences; j++)
        {
            for (var i = 0; i < run.Ready; i++)
            {
                values.Add(run.Observation(j, i));
                values.Add(run.RunningMean(j, i + 1));
            }
        }

        return (run.Ready, run.Max, values.ToArray());
    }

    private static void AssertSameValues(Lab02Run expected, Lab02Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Sequences.ShouldBe(expected.Sequences);
        actual.Observations.ShouldBe(expected.Observations);
        actual.Ready.ShouldBe(expected.Ready);
        AssertPrefixEqual(expected, actual, expected.Ready);
    }

    private static void AssertPrefixEqual(Lab02Run expected, Lab02Run actual, int count)
    {
        for (var j = 0; j < expected.Sequences; j++)
        {
            for (var i = 0; i < count; i++)
            {
                if (actual.Observation(j, i) != expected.Observation(j, i)
                    || actual.RunningMean(j, i + 1) != expected.RunningMean(j, i + 1))
                {
                    actual.Observation(j, i).ShouldBe(expected.Observation(j, i), $"X_({j},{i})");
                    actual.RunningMean(j, i + 1).ShouldBe(expected.RunningMean(j, i + 1), $"mean_({j},{i + 1})");
                }
            }
        }
    }

    // Relative 1e-12, or absolute 1e-12 near zero: whichever is the wider. A mean near zero of
    // values of order 10 (Uniform -10..10) is near zero on the values' scale.
    private static double Relative(double expected) => Math.Max(1e-12 * Math.Abs(expected), 1e-12);
}
