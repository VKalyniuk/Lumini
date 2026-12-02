namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Xoshiro256StarStarTests
{
    // The item key of LAB01's observation 0 at the default seed (see StreamKeyTests).
    private static readonly ulong GoldenItemKey =
        StreamKey.Item(StreamKey.Base(Seed.Default, "lab01", "obs"), 0);

    // Pinned engine v1 values for GoldenItemKey. Produced by this implementation and
    // cross-checked against the spike's Xoshiro256StarStar, Uniform.FromBits and Normal.InvCdf
    // (spike/quant-lab-engine: spikes/quant-lab-engine/src/LabEngine/Random.cs, Normal.cs) and
    // an independent Python implementation of the same formulas; the normals also agree with
    // mpmath (60 digits) to within 2e-16 relative.
    private static readonly ulong[] GoldenRaw =
    [
        0x3c57e432cc191547UL,
        0x54cff1e057020f5fUL,
        0xe7f728037001196dUL,
        0x71696193ae40d210UL,
        0x57be7be9289eb64eUL,
        0xc789d31ca856404bUL,
        0x21d1793558f00964UL,
        0x0d91f1798061a86bUL,
    ];

    private static readonly double[] GoldenUniforms =
    [
        0.23571611633460454,
        0.3312979862885258,
        0.9061150558845877,
        0.4430142388866928,
        0.342750305579666,
        0.7794467873539698,
        0.13210256149699273,
        0.05300816742272352,
    ];

    private static readonly double[] GoldenNormals =
    [
        -0.7201506700365061,
        -0.4363318555600435,
        1.3172050899821557,
        -0.14333137525717404,
        -0.40496857388076546,
        0.7703261886641184,
        -1.1165071228193695,
        -1.616360770523638,
    ];

    private const int StatisticalDraws = 100_000;

    [Fact]
    public void NextUInt64_ReferenceState1234_MatchesPublishedOutputs()
    {
        // xoshiro256starstar.c (https://prng.di.unimi.it/xoshiro256starstar.c) from state
        // {1, 2, 3, 4}: the published test vector of the rand_xoshiro crate
        // (Xoshiro256StarStar reference test), recomputed independently in Python.
        ulong[] expected =
        [
            11520UL,
            0UL,
            1509978240UL,
            1215971899390074240UL,
            1216172134540287360UL,
            607988272756665600UL,
            16172922978634559625UL,
            8476171486693032832UL,
            10595114339597558777UL,
            2904607092377533576UL,
        ];
        var generator = new Xoshiro256StarStar(1, 2, 3, 4);

        var actual = new ulong[expected.Length];
        for (var i = 0; i < actual.Length; i++)
        {
            actual[i] = generator.NextUInt64();
        }

        actual.ShouldBe(expected);
    }

    [Fact]
    public void Constructor_ItemKey_SeedsStateFromSplitMix64Outputs()
    {
        // s_j = Mix(itemKey + (j + 1) * Gamma). The pinned words for GoldenItemKey were
        // recomputed independently in Python.
        var key = GoldenItemKey;
        var s0 = SplitMix64.Mix(unchecked(key + 1 * SplitMix64.Gamma));
        var s1 = SplitMix64.Mix(unchecked(key + 2 * SplitMix64.Gamma));
        var s2 = SplitMix64.Mix(unchecked(key + 3 * SplitMix64.Gamma));
        var s3 = SplitMix64.Mix(unchecked(key + 4 * SplitMix64.Gamma));
        s0.ShouldBe(0x1f6c8db2b37b293fUL);
        s1.ShouldBe(0xec7475af1eb3bcd9UL);
        s2.ShouldBe(0xb0336f6b7b0ddfeaUL);
        s3.ShouldBe(0xbae5acd8ed30b099UL);

        var fromKey = new Xoshiro256StarStar(key);
        var fromState = new Xoshiro256StarStar(s0, s1, s2, s3);

        for (var i = 0; i < 16; i++)
        {
            fromKey.NextUInt64().ShouldBe(fromState.NextUInt64());
        }
    }

    [Fact]
    public void NextUInt64_GoldenItemKey_MatchesPinnedV1Sequence()
    {
        var generator = new Xoshiro256StarStar(GoldenItemKey);

        var actual = new ulong[GoldenRaw.Length];
        for (var i = 0; i < actual.Length; i++)
        {
            actual[i] = generator.NextUInt64();
        }

        actual.ShouldBe(GoldenRaw);
    }

    [Fact]
    public void NextUniform_GoldenItemKey_MatchesPinnedV1Sequence()
    {
        var generator = new Xoshiro256StarStar(GoldenItemKey);

        for (var i = 0; i < GoldenUniforms.Length; i++)
        {
            // Bit-exact: integer arithmetic and exact scaling only.
            BitConverter.DoubleToInt64Bits(generator.NextUniform())
                .ShouldBe(BitConverter.DoubleToInt64Bits(GoldenUniforms[i]));
        }
    }

    [Fact]
    public void NextNormal_GoldenItemKey_MatchesPinnedV1SequenceWithinTolerance()
    {
        var generator = new Xoshiro256StarStar(GoldenItemKey);

        for (var i = 0; i < GoldenNormals.Length; i++)
        {
            // Through System.Math (Log, Sqrt): relative 1e-12, since libm differs by 1-2 ulp
            // between platforms.
            var expected = GoldenNormals[i];
            generator.NextNormal().ShouldBe(expected, 1e-12 * Math.Abs(expected));
        }
    }

    [Fact]
    public void NextUniform_ManyDraws_MeanAndVarianceWithinFourStandardErrors()
    {
        var generator = new Xoshiro256StarStar(GoldenItemKey);
        var draws = new double[StatisticalDraws];
        for (var i = 0; i < draws.Length; i++)
        {
            draws[i] = generator.NextUniform();
        }

        var (mean, variance) = MeanAndVariance(draws);

        // U(0, 1): mean 1/2, variance 1/12, fourth central moment 1/80.
        const double n = StatisticalDraws;
        Math.Abs(mean - 0.5).ShouldBeLessThan(4 * Math.Sqrt(1.0 / 12 / n));
        Math.Abs(variance - 1.0 / 12).ShouldBeLessThan(4 * Math.Sqrt((1.0 / 80 - 1.0 / 144) / n));
    }

    [Fact]
    public void NextNormal_ManyDraws_MeanAndVarianceWithinFourStandardErrors()
    {
        var generator = new Xoshiro256StarStar(GoldenItemKey);
        var draws = new double[StatisticalDraws];
        for (var i = 0; i < draws.Length; i++)
        {
            draws[i] = generator.NextNormal();
        }

        var (mean, variance) = MeanAndVariance(draws);

        // N(0, 1): mean 0, variance 1, fourth central moment 3.
        const double n = StatisticalDraws;
        Math.Abs(mean).ShouldBeLessThan(4 * Math.Sqrt(1.0 / n));
        Math.Abs(variance - 1.0).ShouldBeLessThan(4 * Math.Sqrt(2.0 / n));
    }

    private static (double Mean, double Variance) MeanAndVariance(double[] values)
    {
        var mean = values.Average();
        var sumOfSquares = 0.0;
        foreach (var v in values)
        {
            sumOfSquares += (v - mean) * (v - mean);
        }

        return (mean, sumOfSquares / (values.Length - 1));
    }
}
