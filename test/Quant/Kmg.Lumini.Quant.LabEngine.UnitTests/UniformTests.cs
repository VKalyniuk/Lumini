namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class UniformTests
{
    private const double TwoToMinus52 = 1.0 / (1UL << 52);
    private const double TwoToMinus53 = 1.0 / (1UL << 53);

    [Fact]
    public void FromBits_ZeroBits_IsTwoToMinus53()
    {
        Uniform.FromBits(0).ShouldBe(TwoToMinus53);
        // Every input whose top 52 bits are zero maps to the same smallest uniform.
        Uniform.FromBits(0xFFFUL).ShouldBe(TwoToMinus53);
    }

    [Fact]
    public void FromBits_AllOnes_IsOneMinusTwoToMinus53()
    {
        var u = Uniform.FromBits(ulong.MaxValue);

        u.ShouldBe(1.0 - TwoToMinus53);
        u.ShouldBeLessThan(1.0);
        BitConverter.DoubleToInt64Bits(u).ShouldBe(BitConverter.DoubleToInt64Bits(1.0) - 1);
    }

    [Fact]
    public void FromBits_AnyInput_IsExactlyRepresentableAndInsideOpenInterval()
    {
        ulong[] edges =
        [
            0UL,
            1UL,
            0x1000UL,
            0x7FFFFFFFFFFFFFFFUL,
            0x8000000000000000UL,
            0xFFFFFFFFFFFFEFFFUL,
            0xFFFFFFFFFFFFF000UL,
            ulong.MaxValue,
        ];
        foreach (var x in edges)
        {
            AssertExactAndInside(x);
        }

        var generator = new Xoshiro256StarStar(0x0123456789abcdefUL);
        for (var i = 0; i < 10_000; i++)
        {
            AssertExactAndInside(generator.NextUInt64());
        }
    }

    private static void AssertExactAndInside(ulong x)
    {
        var u = Uniform.FromBits(x);
        var k = x >> 12;

        u.ShouldBeGreaterThan(0.0);
        u.ShouldBeLessThan(1.0);
        // u * 2^52 and the subtraction of 0.5 are exact, so this holds only if u is exactly
        // (k + 0.5) / 2^52 - no rounding happened.
        (u / TwoToMinus52 - 0.5).ShouldBe((double)k);
    }
}
