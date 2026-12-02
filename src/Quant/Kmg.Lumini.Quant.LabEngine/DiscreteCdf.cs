namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The table lookup shared by the discrete inverse CDFs (engine v1 item 8): <c>F</c> is
/// accumulated in ascending <c>x</c> from <c>x = 0</c>, and the result is the smallest <c>x</c>
/// with <c>F(x) &gt;= u</c>, or the last <c>x</c> of the table if none reaches <c>u</c>.
/// </summary>
internal static class DiscreteCdf
{
    /// <summary>The engine's display-range quantiles (engine v1 item 9).</summary>
    internal const double DisplayLowerQuantile = 0.0005;

    internal const double DisplayUpperQuantile = 0.9995;

    /// <summary>Accumulates <paramref name="pmf"/> in place into <c>F</c>, in ascending order.</summary>
    internal static double[] Accumulate(double[] pmf)
    {
        var sum = 0.0;
        for (var x = 0; x < pmf.Length; x++)
        {
            sum += pmf[x];
            pmf[x] = sum;
        }

        return pmf;
    }

    /// <summary>The smallest <c>x</c> with <c>cdf[x] &gt;= u</c>; the last index if none.</summary>
    internal static int Search(double[] cdf, double u)
    {
        var lo = 0;
        var hi = cdf.Length - 1;
        while (lo < hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            if (cdf[mid] >= u)
            {
                hi = mid;
            }
            else
            {
                lo = mid + 1;
            }
        }

        return lo;
    }

    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is NaN or outside (0, 1).</exception>
    internal static void EnsureOpenUnit(double u, string paramName)
    {
        if (!(u > 0.0 && u < 1.0))
        {
            throw new ArgumentOutOfRangeException(paramName, u, "Must be in the open interval (0, 1).");
        }
    }
}
