using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation;

// The languages Quant is written in (spec Q-059, R1; DEC-434).
public class QuantLanguageTests
{
    [Fact]
    public void Supported_Always_IsEnglishSpanishUkrainianInOrder()
    {
        QuantLanguage.Supported.ShouldBe([QuantLanguage.En, QuantLanguage.Es, QuantLanguage.Uk]);
        QuantLanguage.Supported.Select(language => language.Code).ShouldBe(["en", "es", "uk"]);
        QuantLanguage.Supported.Select(language => language.Endonym).ShouldBe(["English", "Español", "Українська"]);
    }
}
