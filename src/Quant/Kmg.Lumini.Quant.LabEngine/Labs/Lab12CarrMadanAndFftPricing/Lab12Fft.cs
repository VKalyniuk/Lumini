namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12's in-place radix-2 FFT on split real and imaginary arrays (spec Q-039 Contracts): bit
/// reversal, then butterflies. <see cref="Forward"/> computes
/// <c>X_u = sum_j x_j e^(-2 pi i j u / N)</c>; <see cref="Inverse"/> uses the sign <c>+</c> and divides
/// by <c>N</c>. The length is a power of two at most <c>2^16</c>. Every twiddle comes from one
/// immutable table of <c>e^(-2 pi i j / 2^16)</c>, <c>j = 0..2^15-1</c>, read with stride
/// <c>2^16 / size</c>; each entry is computed from its own index, so a strided entry is bit-identical
/// to <c>Math.Cos(2 pi j / N)</c> and <c>-Math.Sin(2 pi j / N)</c> computed for that <c>N</c>.
/// </summary>
internal static class Lab12Fft
{
    /// <summary>The largest length, <c>2^16</c>.</summary>
    internal const int MaxLength = 1 << 16;

    /// <summary>The forward transform, in place.</summary>
    internal static void Forward(double[] re, double[] im) => Transform(re, im, inverse: false);

    /// <summary>The inverse transform, in place, divided by the length.</summary>
    internal static void Inverse(double[] re, double[] im)
    {
        Transform(re, im, inverse: true);
        var n = re.Length;
        for (var u = 0; u < n; u++)
        {
            re[u] /= n;
            im[u] /= n;
        }
    }

    /// <summary>
    /// The forward twiddle <c>e^(-2 pi i j / n)</c> as the butterflies read it: the table entry at
    /// <c>j * 2^16 / n</c>. <paramref name="n"/> is a power of two in <c>2..2^16</c> and
    /// <paramref name="j"/> in <c>0..n/2-1</c>.
    /// </summary>
    internal static (double Re, double Im) Twiddle(int j, int n)
    {
        if (n < 2 || n > MaxLength || (n & (n - 1)) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(n), n, "The length must be a power of two in 2..65536.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(j);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(j, n / 2);
        var index = j * (MaxLength / n);
        return (Table.Cos[index], Table.Sin[index]);
    }

    private static void Transform(double[] re, double[] im, bool inverse)
    {
        ArgumentNullException.ThrowIfNull(re);
        ArgumentNullException.ThrowIfNull(im);
        var n = re.Length;
        if (im.Length != n)
        {
            throw new ArgumentException("The real and imaginary arrays must have the same length.", nameof(im));
        }

        if (n == 0 || n > MaxLength || (n & (n - 1)) != 0)
        {
            throw new ArgumentException("The length must be a power of two at most 65536.", nameof(re));
        }

        BitReverse(re, im);

        var cos = Table.Cos;
        var sin = Table.Sin;
        for (var size = 2; size <= n; size <<= 1)
        {
            var half = size / 2;
            var stride = MaxLength / size;
            for (var start = 0; start < n; start += size)
            {
                for (var k = 0; k < half; k++)
                {
                    var wr = cos[k * stride];
                    var wi = inverse ? -sin[k * stride] : sin[k * stride];
                    var top = start + k;
                    var bottom = top + half;
                    var tr = wr * re[bottom] - wi * im[bottom];
                    var ti = wr * im[bottom] + wi * re[bottom];
                    re[bottom] = re[top] - tr;
                    im[bottom] = im[top] - ti;
                    re[top] += tr;
                    im[top] += ti;
                }
            }
        }
    }

    private static void BitReverse(double[] re, double[] im)
    {
        var n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            var bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }
    }

    /// <summary>
    /// The one twiddle table, built on first use by the static initialiser (thread-safe, never
    /// written after it): <c>Cos[j] = Math.Cos(2 pi j / 2^16)</c>, <c>Sin[j] = -Math.Sin(2 pi j / 2^16)</c>,
    /// each per index, never by recurrence (2 x 2^15 doubles, 512 KiB).
    /// </summary>
    private static class Table
    {
        internal static readonly double[] Cos;
        internal static readonly double[] Sin;

        static Table()
        {
            const int count = MaxLength / 2;
            var cos = new double[count];
            var sin = new double[count];
            for (var j = 0; j < count; j++)
            {
                cos[j] = Math.Cos(2 * Math.PI * j / MaxLength);
                sin[j] = -Math.Sin(2 * Math.PI * j / MaxLength);
            }

            Cos = cos;
            Sin = sin;
        }
    }
}
