using Kmg.Lumini.Quant.Bff.Languages;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Languages;

// The settings are raw JSON an administrator edits by hand (DEC-435): nothing in them may break
// Quant, English is always offered, and the list's order is the switcher's.
public class QuantLanguagesParserTests
{
    private static readonly QuantLanguage En = QuantLanguage.En;
    private static readonly QuantLanguage Es = QuantLanguage.Es;
    private static readonly QuantLanguage Uk = QuantLanguage.Uk;

    [Fact]
    public void Parse_ThreeCodes_KeepsOrder()
    {
        var parse = QuantLanguagesParser.Parse("""{"languages":["uk","en","es"]}""");

        parse.Offered.ShouldBe([Uk, En, Es]);
        parse.Ignored.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_EnglishMissing_PutsEnglishFirst()
    {
        QuantLanguagesParser.Parse("""{"languages":["uk","es"]}""").Offered.ShouldBe([En, Uk, Es]);
    }

    [Fact]
    public void Parse_UnknownCode_IsIgnoredAndReported()
    {
        var parse = QuantLanguagesParser.Parse("""{"languages":["en","fr","uk"]}""");

        parse.Offered.ShouldBe([En, Uk]);
        parse.Ignored.ShouldBe(["fr"]);
    }

    [Fact]
    public void Parse_NonStringElement_IsSkippedAndReported()
    {
        var parse = QuantLanguagesParser.Parse("""{"languages":["en",7,{"code":"uk"}]}""");

        parse.Offered.ShouldBe([En]);
        parse.Ignored.ShouldBe(["7", """{"code":"uk"}"""]);
    }

    [Fact]
    public void Parse_UpperCaseCode_Matches()
    {
        QuantLanguagesParser.Parse("""{"languages":["EN","Uk"]}""").Offered.ShouldBe([En, Uk]);
    }

    [Fact]
    public void Parse_Duplicates_AreDropped()
    {
        QuantLanguagesParser.Parse("""{"languages":["en","uk","UK","en"]}""").Offered.ShouldBe([En, Uk]);
    }

    [Fact]
    public void Parse_OtherKeys_AreIgnored()
    {
        QuantLanguagesParser.Parse("""{"theme":"dark","languages":["en","es"],"other":{"a":1}}""")
            .Offered.ShouldBe([En, Es]);
    }

    [Fact]
    public void Parse_NoLanguagesKey_ReturnsEnglishOnly()
    {
        QuantLanguagesParser.Parse("""{"theme":"dark"}""").Offered.ShouldBe([En]);
    }

    [Fact]
    public void Parse_LanguagesNotArray_ReturnsEnglishOnly()
    {
        QuantLanguagesParser.Parse("""{"languages":"en,es,uk"}""").Offered.ShouldBe([En]);
    }

    [Fact]
    public void Parse_MalformedJson_ReturnsEnglishOnly()
    {
        QuantLanguagesParser.Parse("""{"languages":["en","uk" """).Offered.ShouldBe([En]);
    }

    [Fact]
    public void Parse_Null_ReturnsEnglishOnly()
    {
        QuantLanguagesParser.Parse(null).Offered.ShouldBe([En]);
    }

    [Fact]
    public void Parse_EmptySettings_ReturnsEnglishOnly()
    {
        QuantLanguagesParser.Parse("{}").Offered.ShouldBe([En]);
        QuantLanguagesParser.Parse("  ").Offered.ShouldBe([En]);
    }
}
