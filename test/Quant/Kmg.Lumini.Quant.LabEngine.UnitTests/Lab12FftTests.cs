using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB12's radix-2 FFT (spec Q-039 Contracts): against a naive DFT at absolute 1e-12 times
// sum |x_j|, the round trip, the length rule and the one twiddle table read with a stride.
public class Lab12FftTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void Forward_MatchesNaiveDft_ForNEightToSixtyFour(int n)
    {
        var (re, im) = Input(n);
        var scale = 0.0;
        for (var j = 0; j < n; j++)
        {
            scale += Math.Sqrt(re[j] * re[j] + im[j] * im[j]);
        }

        var expectedRe = new double[n];
        var expectedIm = new double[n];
        for (var u = 0; u < n; u++)
        {
            for (var j = 0; j < n; j++)
            {
                var angle = -2 * Math.PI * ((long)j * u % n) / n;
                expectedRe[u] += re[j] * Math.Cos(angle) - im[j] * Math.Sin(angle);
                expectedIm[u] += re[j] * Math.Sin(angle) + im[j] * Math.Cos(angle);
            }
        }

        Lab12Fft.Forward(re, im);

        for (var u = 0; u < n; u++)
        {
            re[u].ShouldBe(expectedRe[u], 1e-12 * scale);
            im[u].ShouldBe(expectedIm[u], 1e-12 * scale);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(64)]
    [InlineData(4096)]
    public void Inverse_OfForward_RoundTrips(int n)
    {
        var (re, im) = Input(n);
        var (originalRe, originalIm) = Input(n);

        Lab12Fft.Forward(re, im);
        Lab12Fft.Inverse(re, im);

        for (var j = 0; j < n; j++)
        {
            re[j].ShouldBe(originalRe[j], 1e-12 * Math.Max(1, Math.Abs(originalRe[j])));
            im[j].ShouldBe(originalIm[j], 1e-12 * Math.Max(1, Math.Abs(originalIm[j])));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(12)]
    [InlineData(1000)]
    [InlineData(1 << 17)]
    public void Forward_LengthNotPowerOfTwoOrAboveTwoToSixteen_Throws(int n)
    {
        Should.Throw<ArgumentException>(() => Lab12Fft.Forward(new double[n], new double[n]));
        Should.Throw<ArgumentException>(() => Lab12Fft.Inverse(new double[n], new double[n]));
    }

    [Fact]
    public void Twiddles_AreCosAndSinPerIndex()
    {
        for (var n = 8; n <= 1 << 16; n <<= 1)
        {
            for (var j = 0; j < n / 2; j++)
            {
                var (re, im) = Lab12Fft.Twiddle(j, n);

                re.ShouldBe(Math.Cos(2 * Math.PI * j / n));
                im.ShouldBe(-Math.Sin(2 * Math.PI * j / n));
            }
        }
    }

    // A deterministic, uneven complex input.
    private static (double[] Re, double[] Im) Input(int n)
    {
        var re = new double[n];
        var im = new double[n];
        for (var j = 0; j < n; j++)
        {
            re[j] = Math.Sin(1.3 * j + 0.2) + 0.5 * Math.Cos(0.7 * j * j) - 0.1 * j / n;
            im[j] = Math.Cos(2.1 * j) - 0.3 * Math.Sin(0.11 * j * j + 1);
        }

        return (re, im);
    }
}
