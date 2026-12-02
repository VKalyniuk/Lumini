namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The xoshiro256** generator (Blackman and Vigna 2018), the engine's sequential generator
/// within one item's stream (ENG-30). Its state is seeded from the item key by SplitMix64:
/// <c>s_j = Mix(itemKey + (j + 1) * Gamma)</c> for <c>j = 0..3</c>.
/// </summary>
/// <remarks>
/// A mutable struct: pass it by <c>ref</c>. A copy carries the same state, so it replays the
/// same stream instead of continuing it.
/// </remarks>
public struct Xoshiro256StarStar
{
    private ulong _s0;
    private ulong _s1;
    private ulong _s2;
    private ulong _s3;

    /// <summary>Seeds the generator from an item key (<see cref="StreamKey.Item"/>).</summary>
    /// <remarks>
    /// No all-zero guard is needed: <c>Mix</c> is a bijection and its four inputs differ
    /// because <c>Gamma</c> is odd, so at most one state word can be 0.
    /// </remarks>
    public Xoshiro256StarStar(ulong itemKey)
    {
        _s0 = StateWord(itemKey, 0);
        _s1 = StateWord(itemKey, 1);
        _s2 = StateWord(itemKey, 2);
        _s3 = StateWord(itemKey, 3);
    }

    /// <summary>Starts from an explicit state, for known-answer tests.</summary>
    internal Xoshiro256StarStar(ulong s0, ulong s1, ulong s2, ulong s3)
    {
        _s0 = s0;
        _s1 = s1;
        _s2 = s2;
        _s3 = s3;
    }

    /// <summary>The next raw 64-bit output: <c>rotl(s1 * 5, 7) * 9</c>, then the reference state update.</summary>
    public ulong NextUInt64()
    {
        var result = ulong.RotateLeft(_s1 * 5, 7) * 9;
        var t = _s1 << 17;

        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = ulong.RotateLeft(_s3, 45);

        return result;
    }

    /// <summary>The next uniform in (0, 1), from one raw output (<see cref="Uniform.FromBits"/>).</summary>
    public double NextUniform() => Uniform.FromBits(NextUInt64());

    /// <summary>The next standard normal: <c>Phi^-1</c> of one uniform (<see cref="Normal.InverseCdf"/>).</summary>
    public double NextNormal() => Normal.InverseCdf(NextUniform());

    // The j-th output of a SplitMix64 sequence started at itemKey; wrapping arithmetic.
    private static ulong StateWord(ulong itemKey, ulong j) => SplitMix64.Mix(unchecked(itemKey + (j + 1) * SplitMix64.Gamma));
}
