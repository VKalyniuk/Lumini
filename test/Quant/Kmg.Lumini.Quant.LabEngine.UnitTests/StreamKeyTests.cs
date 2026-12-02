namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class StreamKeyTests
{
    // Pinned engine v1 values for LAB01's observation stream at the default seed. Produced by
    // this implementation and cross-checked against the spike's StreamKey.Base/Item
    // (spike/quant-lab-engine: spikes/quant-lab-engine/src/LabEngine/Random.cs) and an
    // independent Python implementation of the same formulas.
    private const ulong Lab01ObsBase = 0x9c787854d0193f63UL;

    [Fact]
    public void Base_GoldenInputs_MatchesPinnedV1Value()
    {
        StreamKey.Base(Seed.Default, "lab01", "obs").ShouldBe(Lab01ObsBase);
    }

    [Theory]
    [InlineData(0UL, 0xa38855488d10f5cdUL)]
    [InlineData(1UL, 0x2adc88422a14af33UL)]
    [InlineData(2UL, 0x4722000a16d3a2abUL)]
    [InlineData(1000UL, 0x6eb91177a6763fd5UL)]
    [InlineData(ulong.MaxValue, 0xb6f10a432517ebe9UL)]
    public void Item_GoldenInputs_MatchesPinnedV1Values(ulong index, ulong expected)
    {
        StreamKey.Item(Lab01ObsBase, index).ShouldBe(expected);
    }

    [Fact]
    public void Base_DifferentLabOrStreamOrSeed_GivesDifferentKeys()
    {
        ulong[] keys =
        [
            StreamKey.Base(Seed.Default, "lab01", "obs"),
            StreamKey.Base(new Seed(0), "lab01", "obs"),
            StreamKey.Base(new Seed(Seed.Default.Value + 1), "lab01", "obs"),
            StreamKey.Base(Seed.Default, "lab02", "obs"),
            StreamKey.Base(Seed.Default, "lab01", "obs2"),
            // Swapping lab and stream must not collide either.
            StreamKey.Base(Seed.Default, "obs", "lab01"),
        ];

        keys.Distinct().Count().ShouldBe(keys.Length);
    }

    [Theory]
    [InlineData("Lab01")]
    [InlineData("lab 01")]
    [InlineData("lab.01")]
    [InlineData("lab/01")]
    [InlineData("labé01")]
    [InlineData("labс01")]
    public void Base_LabIdOutsideAllowedCharacters_Throws(string labId)
    {
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, labId, "obs"))
            .ParamName.ShouldBe("labId");
    }

    [Theory]
    [InlineData("Obs")]
    [InlineData("obs ")]
    [InlineData("obs:1")]
    [InlineData("öbs")]
    public void Base_StreamNameOutsideAllowedCharacters_Throws(string streamName)
    {
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, "lab01", streamName))
            .ParamName.ShouldBe("streamName");
    }

    [Fact]
    public void Base_EmptyLabIdOrStreamName_Throws()
    {
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, "", "obs")).ParamName.ShouldBe("labId");
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, "lab01", "")).ParamName.ShouldBe("streamName");
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, null!, "obs")).ParamName.ShouldBe("labId");
        Should.Throw<ArgumentException>(() => StreamKey.Base(Seed.Default, "lab01", null!)).ParamName.ShouldBe("streamName");
    }
}
