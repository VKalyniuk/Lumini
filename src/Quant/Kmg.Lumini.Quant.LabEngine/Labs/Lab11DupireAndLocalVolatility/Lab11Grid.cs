namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB11's grids (spec Q-037 Domain item 1). The fine grid has <see cref="StrikeCount"/> strikes
/// <c>K_i = 25 + i dK</c>, <c>dK = 1.125</c>, and <see cref="MaturityStepCount"/> + 1 maturities
/// <c>T_j = j dT</c>, <c>dT = 0.02</c>. The quote grid is every fourth strike (51 strikes, spacing
/// 4.5) and the odd maturity steps 1, 3, .., 99 (50 maturities 0.02, 0.06, .., 1.98; DEC-334).
/// Quote cell <c>(m, q)</c> is at maturity index <c>m</c> and strike index <c>q</c>.
/// </summary>
public static class Lab11Grid
{
    /// <summary>The number of fine strikes, <c>i = 0..200</c>.</summary>
    public const int StrikeCount = 201;

    /// <summary>The number of maturity steps; the maturities are <c>j = 0..100</c>, <c>T_0 = 0</c>.</summary>
    public const int MaturityStepCount = 100;

    /// <summary>The lowest strike, a boundary of the forward solve.</summary>
    public const double StrikeMin = 25;

    /// <summary>The highest strike, a boundary of the forward solve.</summary>
    public const double StrikeMax = 250;

    /// <summary>The last maturity, <c>T_100</c>.</summary>
    public const double MaturityMax = 2;

    /// <summary>The fine strike step between two quote strikes.</summary>
    public const int QuoteStrikeStride = 4;

    /// <summary>The number of quote maturities, <c>m = 0..49</c>.</summary>
    public const int QuoteMaturityCount = 50;

    /// <summary>
    /// The work items of a whole run (spec Q-037 Domain item 8): 100 forward steps, 50 quote rows,
    /// 50 recovered rows, 100 repricing steps and 2 550 implied-volatility inversions.
    /// </summary>
    public const int WorkItems = 2_850;

    /// <summary>The number of quote strikes, <c>q = 0..50</c>.</summary>
    internal const int QuoteStrikeCount = (StrikeCount - 1) / QuoteStrikeStride + 1;

    /// <summary>The fine strike step dK, 1.125.</summary>
    internal const double StrikeStep = (StrikeMax - StrikeMin) / (StrikeCount - 1);

    /// <summary>The maturity step dT, 0.02.</summary>
    internal const double MaturityStep = MaturityMax / MaturityStepCount;

    // The interior region (doc 05, LAB11-1): K in [60, 160] is quote strikes 8..30, T >= 0.1 is
    // quote maturities from 2; the top row, an edge row, is left out.
    private const int InteriorStrikeFirst = 8;
    private const int InteriorStrikeLast = 30;
    private const int InteriorMaturityFirst = 2;
    private const int InteriorMaturityLast = QuoteMaturityCount - 2;

    /// <summary>The fine strike <c>K_i = 25 + i dK</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="i"/> is outside <c>0..200</c>.</exception>
    public static double Strike(int i)
    {
        if (i < 0 || i >= StrikeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, $"Must be in 0..{StrikeCount - 1}.");
        }

        return StrikeMin + i * StrikeStep;
    }

    /// <summary>The fine maturity <c>T_j = j dT</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="j"/> is outside <c>0..100</c>.</exception>
    public static double Maturity(int j)
    {
        if (j < 0 || j > MaturityStepCount)
        {
            throw new ArgumentOutOfRangeException(nameof(j), j, $"Must be in 0..{MaturityStepCount}.");
        }

        return j * MaturityStep;
    }

    /// <summary>The quote strike <c>q</c>, the fine strike <c>4q</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="q"/> is outside <c>0..50</c>.</exception>
    public static double QuoteStrike(int q)
    {
        EnsureQuoteStrike(q);
        return Strike(q * QuoteStrikeStride);
    }

    /// <summary>The quote maturity <c>m</c>, the fine maturity <c>2m + 1</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="m"/> is outside <c>0..49</c>.</exception>
    public static double QuoteMaturity(int m)
    {
        EnsureQuoteMaturity(m);
        return Maturity(2 * m + 1);
    }

    /// <summary>
    /// The quote maturity nearest <paramref name="tStar"/>: the lowest <c>m</c> with
    /// <c>|t - T_m| &lt;= |t - T_(m+1)|</c> in real arithmetic, so a tie goes to the lower: the lowest
    /// <c>m</c> in 0..48 with <c>tStar &lt;= (m + 1) * 4 / 100.0</c>, else 49. A value below 0.02
    /// gives 0 and one above 1.98 gives 49.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tStar"/> is not finite.</exception>
    public static int QuoteMaturityIndexOf(double tStar)
    {
        if (!double.IsFinite(tStar))
        {
            throw new ArgumentOutOfRangeException(nameof(tStar), tStar, "Must be finite.");
        }

        // The midpoint of quote maturities m and m + 1 is 0.04 (m + 1). The exact integer numerator
        // over a double literal rounds once, to the double nearest that decimal - the value a
        // typed or linked 0.04, 0.08, .. parses to - so such a value ties as in real arithmetic.
        // Distances in double would put 0.04 nearer 0.06 than 0.02, and a decimal-to-double
        // conversion is not guaranteed correctly rounded.
        for (var m = 0; m < QuoteMaturityCount - 1; m++)
        {
            if (tStar <= (m + 1) * 4 / 100.0)
            {
                return m;
            }
        }

        return QuoteMaturityCount - 1;
    }

    /// <summary>
    /// Whether quote cell <c>(m, q)</c> is in the interior region: <c>K</c> in <c>[60, 160]</c>
    /// (<c>q</c> 8..30) and <c>T</c> in <c>[0.10, 1.94]</c> (<c>m</c> 2..48).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="m"/> is outside <c>0..49</c> or <paramref name="q"/> outside <c>0..50</c>.
    /// </exception>
    public static bool IsInterior(int m, int q)
    {
        EnsureQuoteMaturity(m);
        EnsureQuoteStrike(q);
        return m >= InteriorMaturityFirst && m <= InteriorMaturityLast
            && q >= InteriorStrikeFirst && q <= InteriorStrikeLast;
    }

    private static void EnsureQuoteStrike(int q)
    {
        if (q < 0 || q >= QuoteStrikeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(q), q, $"Must be in 0..{QuoteStrikeCount - 1}.");
        }
    }

    private static void EnsureQuoteMaturity(int m)
    {
        if (m < 0 || m >= QuoteMaturityCount)
        {
            throw new ArgumentOutOfRangeException(nameof(m), m, $"Must be in 0..{QuoteMaturityCount - 1}.");
        }
    }
}
