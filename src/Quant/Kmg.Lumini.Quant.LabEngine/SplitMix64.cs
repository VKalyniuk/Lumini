namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The SplitMix64 finaliser (Steele, Lea, Flood 2014), used to derive stream keys (ENG-31) and
/// to seed xoshiro256**. All arithmetic is on <see cref="ulong"/>, wrapping.
/// </summary>
internal static class SplitMix64
{
    /// <summary>The SplitMix64 increment: odd, 2^64 divided by the golden ratio.</summary>
    public const ulong Gamma = 0x9E3779B97F4A7C15UL;

    /// <summary>The finaliser, a bijection on 64-bit values.</summary>
    public static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
