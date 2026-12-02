namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// <c>ln(n!)</c> for integers (engine v1 item 7): a table summed once in ascending order for
/// <c>n &lt;= 255</c>, Stirling's series for <c>ln Gamma(n + 1)</c> above.
/// </summary>
public static class LogFactorial
{
    // The last n served by the table; Stirling's series takes over at TableSize.
    private const int TableSize = 256;

    // 0.5 * ln(2 pi), as a literal so it does not depend on the platform's Math.Log.
    private const double HalfLogTwoPi = 0.91893853320467274178032973640562;

    private static readonly double[] Table = BuildTable();

    /// <summary>
    /// <c>ln(n!)</c>. <c>Of(0)</c> and <c>Of(1)</c> are exactly 0; for <c>2 &lt;= n &lt;= 255</c>
    /// the sum of <c>Math.Log(i)</c> for <c>i = 2..n</c> in ascending order; for <c>n &gt;= 256</c>,
    /// with <c>z = n + 1</c>,
    /// <c>(z - 0.5) ln z - z + 0.5 ln(2 pi) + 1/(12z) - 1/(360z^3) + 1/(1260z^5) - 1/(1680z^7)</c>.
    /// </summary>
    /// <param name="n">A non-negative integer.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n"/> is negative.</exception>
    public static double Of(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        if (n < TableSize)
        {
            return Table[n];
        }

        var z = (double)n + 1.0;
        var z2 = z * z;
        var z3 = z2 * z;
        var z5 = z3 * z2;
        var z7 = z5 * z2;
        return (z - 0.5) * Math.Log(z) - z + HalfLogTwoPi
               + 1.0 / (12.0 * z) - 1.0 / (360.0 * z3) + 1.0 / (1260.0 * z5) - 1.0 / (1680.0 * z7);
    }

    private static double[] BuildTable()
    {
        var table = new double[TableSize];
        table[0] = 0.0;
        table[1] = 0.0;
        for (var i = 2; i < TableSize; i++)
        {
            table[i] = table[i - 1] + Math.Log(i);
        }

        return table;
    }
}
