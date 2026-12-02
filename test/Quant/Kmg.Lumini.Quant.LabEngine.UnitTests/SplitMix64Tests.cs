namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class SplitMix64Tests
{
    [Fact]
    public void Mix_ReferenceSequence_MatchesPublishedSplitMix64Outputs()
    {
        // splitmix64.c (https://prng.di.unimi.it/splitmix64.c): next() is x += Gamma; return Mix(x).
        // The expected outputs for x = 1477776061723855037 are the published test vector of the
        // rand_xoshiro crate (SplitMix64 reference test); recomputed independently in Python.
        ulong state = 1477776061723855037UL;
        ulong[] expected =
        [
            1985237415132408290UL,
            2979275885539914483UL,
            13511426838097143398UL,
            8488337342461049707UL,
            15141737807933549159UL,
        ];

        var actual = new ulong[expected.Length];
        for (var i = 0; i < actual.Length; i++)
        {
            state += SplitMix64.Gamma;
            actual[i] = SplitMix64.Mix(state);
        }

        actual.ShouldBe(expected);
    }
}
