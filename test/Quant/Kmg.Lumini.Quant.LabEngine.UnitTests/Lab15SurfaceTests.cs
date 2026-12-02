using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's surface built in steps (spec Q-071 rules 6 and 18): any step sizes give rows bit-identical
// to the frozen v1 reference, the defaults whole and the capped corner's row 1 on item 2's set.
public class Lab15SurfaceTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    // The capped corner of Lab15NodesTests at unit spot, T 3.
    private static readonly Lab15Model Capped = new(1.0, 0.03, 0.0025, 0.0025, 0.1, 1.5, -0.95);

    // The phi-equivalents of one strike sum at the corner (8192 nodes when capped).
    private static readonly int CornerSumCost =
        (Lab15Nodes.ForGrid(Capped, 3.0 * (2 / 40.0)).Abscissas.Length + Lab15Run.StrikeFixedCost)
        / Lab15Run.StrikeNodesPerCharacteristicFunction;

    // Budget sequences, cycled through until the work is done: below one sum, one sum, just above
    // it, several rows, unbounded and mixed.
    public static TheoryData<int[]> StepSizes => new()
    {
        new[] { 0 },
        new[] { 1 },
        new[] { CornerSumCost },
        new[] { CornerSumCost + 1 },
        new[] { int.MaxValue },
        new[] { 3, 5000, 0, 40, 1 },
    };

    [Theory]
    [MemberData(nameof(StepSizes))]
    public void Builder_AnyStepSizes_RowsBitIdenticalToReference(int[] budgets)
    {
        // The defaults, whole: every row on the smile's even-j grid set.
        var smile = Lab15Smile.For(Defaults);
        var builder = new Lab15Surface.Builder(smile);
        Run(builder, budgets, Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount);
        var built = builder.Build();
        var whole = Lab15Surface.For(smile);
        for (var j = 1; j <= Lab15.SurfaceMaturityCount; j++)
        {
            var maturity = smile.Maturity * (j / 20.0);
            var reference = ReferenceRow(smile.Model, maturity, Lab15V1Reference.ForGrid(smile.Model, maturity));
            Bits(built.SurfaceMaturities[j - 1]).ShouldBe(Bits(maturity));
            Row(built, j - 1).ShouldBe(reference);
            Row(whole, j - 1).ShouldBe(reference);
        }

        // The capped corner, row 1 only, from item 2's set: T / 20 is the term maturity T (2 / 40).
        var cornerMaturity = 3.0 * (2 / 40.0);
        var cornerSet = Lab15Nodes.ForGrid(Capped, cornerMaturity);
        var corner = new Lab15Surface.Builder(Capped, 3.0, [.. Enumerable.Repeat(cornerSet, Lab15.SurfaceMaturityCount)]);
        Run(corner, budgets, Lab15.SurfaceStrikeCount);

        var cornerRow = corner.Volatilities.Take(Lab15.SurfaceStrikeCount).Select(ToBits).ToArray();
        cornerRow.ShouldBe(ReferenceRow(Capped, cornerMaturity, Lab15V1Reference.ForGrid(Capped, cornerMaturity)));
    }

    // Steps until at least the first `sums` strike sums are done; every step does at least one.
    private static void Run(Lab15Surface.Builder builder, int[] budgets, int sums)
    {
        for (var n = 0; builder.Computed < sums; n++)
        {
            var before = builder.Computed;
            builder.Step(budgets[n % budgets.Length]).ShouldBeGreaterThan(0);
            builder.Computed.ShouldBeGreaterThan(before);
        }
    }

    private static long[] ReferenceRow(in Lab15Model m, double maturity, Lab15V1Reference.NodeSet nodes)
    {
        var row = new long[Lab15.SurfaceStrikeCount];
        for (var i = 0; i < row.Length; i++)
        {
            row[i] = Bits(Lab15V1Reference.ImpliedVolatility(m, (28 + i) / 40.0, maturity, nodes));
        }

        return row;
    }

    private static long[] Row(Lab15Surface surface, int maturity) =>
        [.. Enumerable.Range(0, Lab15.SurfaceStrikeCount).Select(i => ToBits(surface.Volatility(maturity, i)))];

    // An undefined estimate is the reference's NaN.
    private static long ToBits(Estimate estimate) => Bits(estimate.IsDefined ? estimate.Value : double.NaN);

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
