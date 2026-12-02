using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

/// <summary>
/// Compares two LAB01 snapshots by value - histograms and statistics have reference equality.
/// Both come from the same build on the same machine, so every value must match exactly.
/// </summary>
internal static class SnapshotAssert
{
    public static void Equal(Lab01Snapshot expected, Lab01Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress, "progress");
        actual.IsDiscrete.ShouldBe(expected.IsDiscrete, "is discrete");

        if (expected.Continuous is { } e)
        {
            var a = actual.Continuous.ShouldNotBeNull("continuous histogram");
            a.Counts.ToArray().ShouldBe(e.Counts.ToArray(), "counts");
            for (var i = 0; i <= e.Counts.Length; i++)
            {
                a.Edge(i).ShouldBe(e.Edge(i), $"edge {i}");
            }

            a.Below.ShouldBe(e.Below, "below");
            a.Above.ShouldBe(e.Above, "above");
            actual.Discrete.ShouldBeNull("discrete histogram");
        }
        else
        {
            var ed = expected.Discrete.ShouldNotBeNull();
            var ad = actual.Discrete.ShouldNotBeNull("discrete histogram");
            ad.Counts.ToArray().ShouldBe(ed.Counts.ToArray(), "counts");
            ad.Below.ShouldBe(ed.Below, "below");
            ad.Above.ShouldBe(ed.Above, "above");
            actual.Continuous.ShouldBeNull("continuous histogram");
        }

        actual.Statistics.Count.ShouldBe(expected.Statistics.Count, "count");
        EqualEstimate(expected.Statistics.Mean, actual.Statistics.Mean, "mean");
        EqualEstimate(expected.Statistics.Variance, actual.Statistics.Variance, "variance");

        actual.Theory.Mean.ShouldBe(expected.Theory.Mean, "theoretical mean");
        actual.Theory.Variance.ShouldBe(expected.Theory.Variance, "theoretical variance");
        actual.Theory.BelowRangeProbability.ShouldBe(expected.Theory.BelowRangeProbability, "below probability");
        actual.Theory.AboveRangeProbability.ShouldBe(expected.Theory.AboveRangeProbability, "above probability");

        actual.Recent.ToArray().ShouldBe(expected.Recent.ToArray(), "recent");
    }

    /// <summary>
    /// <see cref="Equal"/>, plus every double compared by its bits (spec Q-009: bit-identical),
    /// the totals, the shares, the readout range counts and both prefixes.
    /// </summary>
    public static void BitIdentical(Lab01Snapshot expected, Lab01Snapshot actual)
    {
        Equal(expected, actual);
        actual.Prefix.ShouldBe(expected.Prefix, "prefix");
        actual.StatisticsPrefix.ShouldBe(expected.StatisticsPrefix, "statistics prefix");

        if (expected.Continuous is { } e)
        {
            var a = actual.Continuous!;
            a.Total.ShouldBe(e.Total, "total");
            for (var i = 0; i <= e.Counts.Length; i++)
            {
                Bits(a.Edge(i)).ShouldBe(Bits(e.Edge(i)), $"edge {i} bits");
            }

            BitEstimate(e.BelowShare, a.BelowShare, "below share");
            BitEstimate(e.AboveShare, a.AboveShare, "above share");
        }
        else
        {
            var ed = expected.Discrete!;
            var ad = actual.Discrete!;
            ad.Total.ShouldBe(ed.Total, "total");
            BitEstimate(ed.BelowShare, ad.BelowShare, "below share");
            BitEstimate(ed.AboveShare, ad.AboveShare, "above share");
        }

        actual.RangeCounts.Below.ShouldBe(expected.RangeCounts.Below, "range below");
        actual.RangeCounts.Above.ShouldBe(expected.RangeCounts.Above, "range above");
        actual.RangeCounts.Total.ShouldBe(expected.RangeCounts.Total, "range total");
        BitEstimate(expected.RangeCounts.BelowShare, actual.RangeCounts.BelowShare, "range below share");
        BitEstimate(expected.RangeCounts.AboveShare, actual.RangeCounts.AboveShare, "range above share");

        BitEstimate(expected.Statistics.Mean, actual.Statistics.Mean, "mean");
        BitEstimate(expected.Statistics.Variance, actual.Statistics.Variance, "variance");
        BitEstimate(expected.Statistics.StandardDeviation, actual.Statistics.StandardDeviation, "standard deviation");
        actual.Recent.Select(Bits).ToArray().ShouldBe(expected.Recent.Select(Bits).ToArray(), "recent bits");
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static void BitEstimate(Estimate expected, Estimate actual, string what)
    {
        EqualEstimate(expected, actual, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), $"{what} bits");
        }
    }

    private static void EqualEstimate(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            actual.Value.ShouldBe(expected.Value, what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }
}
