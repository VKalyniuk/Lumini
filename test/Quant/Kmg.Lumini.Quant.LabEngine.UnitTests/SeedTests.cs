namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class SeedTests
{
    [Fact]
    public void Default_IsThe3f9a01c2Constant()
    {
        Seed.Default.Value.ShouldBe(0x3f9a01c2u);
        Seed.Default.ToString().ShouldBe("3f9a01c2");
    }

    [Fact]
    public void ToString_SmallValue_IsEightLowercaseZeroPaddedHexDigits()
    {
        new Seed(0xa).ToString().ShouldBe("0000000a");
        new Seed(0).ToString().ShouldBe("00000000");
        new Seed(0xABCDEF).ToString().ShouldBe("00abcdef");
    }

    [Fact]
    public void ToString_MaxValue_IsFfffffff()
    {
        new Seed(uint.MaxValue).ToString().ShouldBe("ffffffff");
    }

    [Fact]
    public void New_FillBytes_ReadsLittleEndianUInt()
    {
        var requestedLength = -1;

        var seed = Seed.New(bytes =>
        {
            requestedLength = bytes.Length;
            bytes[0] = 0xc2;
            bytes[1] = 0x01;
            bytes[2] = 0x9a;
            bytes[3] = 0x3f;
        });

        requestedLength.ShouldBe(4);
        seed.Value.ShouldBe(0x3f9a01c2u);
    }

    [Fact]
    public void New_NullFill_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Seed.New(null!)).ParamName.ShouldBe("fill");
    }

    [Theory]
    [InlineData("a", 0xau)]
    [InlineData("0", 0u)]
    [InlineData("10", 0x10u)]
    [InlineData("3f9a01c2", 0x3f9a01c2u)]
    [InlineData("ffffffff", 0xffffffffu)]
    [InlineData("00000001", 1u)]
    public void TryParse_OneToEightHexDigits_ParsesValue(string text, uint expected)
    {
        Seed.TryParse(text, out var seed).ShouldBeTrue();
        seed.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("3F9A01C2", 0x3f9a01c2u)]
    [InlineData("AbCdEf", 0xabcdefu)]
    public void TryParse_UppercaseDigits_ParsesCaseInsensitively(string text, uint expected)
    {
        Seed.TryParse(text, out var seed).ShouldBeTrue();
        seed.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(" 3f9a01c2")]
    [InlineData("3f9a01c2 ")]
    [InlineData("\t 3f9a01c2 \n")]
    [InlineData(" 0x3f9a01c2 ")]
    public void TryParse_SurroundingWhitespace_IsTrimmed(string text)
    {
        Seed.TryParse(text, out var seed).ShouldBeTrue();
        seed.Value.ShouldBe(0x3f9a01c2u);
    }

    [Theory]
    [InlineData("0x3f9a01c2", 0x3f9a01c2u)]
    [InlineData("0X3F9A01C2", 0x3f9a01c2u)]
    [InlineData("0xa", 0xau)]
    [InlineData("0Xa", 0xau)]
    public void TryParse_ZeroXPrefixEitherCase_IsAccepted(string text, uint expected)
    {
        Seed.TryParse(text, out var seed).ShouldBeTrue();
        seed.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(0xau)]
    [InlineData(0x3f9a01c2u)]
    [InlineData(0x80000000u)]
    [InlineData(uint.MaxValue)]
    public void TryParse_FormattedSeed_RoundTrips(uint value)
    {
        var original = new Seed(value);

        Seed.TryParse(original.ToString(), out var parsed).ShouldBeTrue();

        parsed.ShouldBe(original);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n ")]
    public void TryParse_NullEmptyOrWhitespace_ReturnsFalse(string? text)
    {
        Seed.TryParse(text, out var seed).ShouldBeFalse();
        seed.ShouldBe(default);
    }

    [Theory]
    [InlineData("0x")]
    [InlineData("0X")]
    [InlineData(" 0x ")]
    public void TryParse_ZeroXAlone_ReturnsFalse(string text)
    {
        Seed.TryParse(text, out var seed).ShouldBeFalse();
        seed.ShouldBe(default);
    }

    [Theory]
    [InlineData("100000000")]
    [InlineData("0x100000000")]
    [InlineData("000000000")]
    public void TryParse_NineHexDigits_ReturnsFalse(string text)
    {
        Seed.TryParse(text, out var seed).ShouldBeFalse();
        seed.ShouldBe(default);
    }

    [Theory]
    [InlineData("3f9a 01c2")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("#3f9a01c2")]
    [InlineData("g")]
    [InlineData("3f9a01cz")]
    [InlineData("0x-1")]
    [InlineData("x3f")]
    [InlineData("0x0x1")]
    public void TryParse_NonHexOrInnerSpaceOrSignOrHash_ReturnsFalse(string text)
    {
        Seed.TryParse(text, out var seed).ShouldBeFalse();
        seed.ShouldBe(default);
    }
}
