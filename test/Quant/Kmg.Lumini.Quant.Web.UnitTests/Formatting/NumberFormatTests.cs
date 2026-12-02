using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.UnitTests.Formatting;

// The fixed "en" profile (spec Q-006): invariant digits, U+202F grouping of integer parts of four
// or more digits, U+2212 minus, four significant digits, "—" for undefined; never the culture.
public class NumberFormatTests
{
    private const string Nnbsp = "\u202F";
    private const string Nbsp = "\u00A0";
    private const string Minus = "−";

    [Theory]
    [InlineData(3.14159265, "3.142")]
    [InlineData(0.000123456, "0.0001235")]
    [InlineData(2.5, "2.500")]
    [InlineData(4.0, "4.000")]
    [InlineData(0.05, "0.05000")]
    [InlineData(9.99996, "10.00")]
    [InlineData(0.0, "0.000")]
    [InlineData(1000.0, "1" + Nnbsp + "000")]
    [InlineData(12345.678, "12" + Nnbsp + "350")]
    [InlineData(1234.5678, "1" + Nnbsp + "235")]
    public void Real_FourSignificantDigits_IsTabularText(double value, string expected)
    {
        var text = NumberFormat.Real(value);

        text.ShouldBe(expected);
        text.ShouldAllBe(c => char.IsAsciiDigit(c) || c == '.' || c == '\u202F');
    }

    [Fact]
    public void Real_NegativeValue_UsesUnicodeMinus()
    {
        NumberFormat.Real(-0.5).ShouldBe(Minus + "0.5000");
        NumberFormat.Real(-10).ShouldBe(Minus + "10.00");
        NumberFormat.Plain(-10).ShouldBe(Minus + "10");
        NumberFormat.Real(-1234.6).ShouldBe(Minus + "1" + Nnbsp + "235");
        NumberFormat.Integer(-42).ShouldBe(Minus + "42");
        NumberFormat.Real(-0.5).Contains('-', StringComparison.Ordinal).ShouldBeFalse();
    }

    [Theory]
    [InlineData(1234.5, 4, "1" + Nnbsp + "235")]
    [InlineData(-1234.5, 4, Minus + "1" + Nnbsp + "235")]
    [InlineData(0.125, 2, "0.13")]
    [InlineData(2.5, 1, "3")]
    [InlineData(0.00025, 1, "0.0003")]
    [InlineData(9.9995, 4, "10.00")]
    public void Real_MidpointRoundsAwayFromZero(double value, int significantDigits, string expected) =>
        NumberFormat.Real(value, significantDigits).ShouldBe(expected);

    [Theory]
    [InlineData(4.0, "4")]
    [InlineData(0.05, "0.05")]
    [InlineData(0.0, "0")]
    [InlineData(-10.0, Minus + "10")]
    [InlineData(100000.0, "100" + Nnbsp + "000")]
    [InlineData(1.23456789, "1.23456789")]
    [InlineData(0.1, "0.1")]
    [InlineData(1e-7, "0.0000001")]
    public void Plain_DropsTrailingZeros(double value, string expected) =>
        NumberFormat.Plain(value).ShouldBe(expected);

    [Theory]
    [InlineData(1000L, "1" + Nnbsp + "000")]
    [InlineData(5000L, "5" + Nnbsp + "000")]
    [InlineData(100000L, "100" + Nnbsp + "000")]
    [InlineData(1234567L, "1" + Nnbsp + "234" + Nnbsp + "567")]
    public void Integer_FourDigits_GroupsWithNarrowNoBreakSpace(long value, string expected) =>
        NumberFormat.Integer(value).ShouldBe(expected);

    [Theory]
    [InlineData(0L, "0")]
    [InlineData(7L, "7")]
    [InlineData(999L, "999")]
    public void Integer_ThreeDigits_IsNotGrouped(long value, string expected) =>
        NumberFormat.Integer(value).ShouldBe(expected);

    [Fact]
    public void Estimate_Undefined_ReturnsEmDash()
    {
        NumberFormat.Estimate(Estimate.Undefined(new NeedsAtLeastObservations(2))).ShouldBe("—");
        NumberFormat.Estimate(Estimate.Of(0.123456)).ShouldBe("0.1235");
    }

    // DEC-57: E notation when the first digit after rounding is below 10^-4 or above 10^6.
    [Theory]
    [InlineData(2.972e-6, 4, "2.972e" + Minus + "6")]
    [InlineData(-1.234e7, 4, Minus + "1.234e7")]
    [InlineData(-8.888e-18, 4, Minus + "8.888e" + Minus + "18")]
    [InlineData(1.2e-17, 4, "1.200e" + Minus + "17")]
    [InlineData(1e100, 4, "1.000e100")]
    [InlineData(3e-6, 1, "3e" + Minus + "6")]
    public void Real_ExponentOutsideFixedRange_WritesENotation(double value, int significantDigits, string expected) =>
        NumberFormat.Real(value, significantDigits).ShouldBe(expected);

    [Theory]
    [InlineData(9_999_499.0, "9" + Nnbsp + "999" + Nnbsp + "000")]
    [InlineData(9_999_500.0, "1.000e7")]
    [InlineData(0.000099995, "0.0001000")]
    [InlineData(0.00009999, "9.999e" + Minus + "5")]
    public void Real_ExponentAfterRounding_DecidesNotation(double value, string expected) =>
        NumberFormat.Real(value).ShouldBe(expected);

    // Stub templates (spec Q-061, R3): the words are the caller's, NumberFormat only fills them.
    private static readonly SpokenPowers Stub = new("[{0}|{1}]", "[{0}|-{1}]");

    [Theory]
    [InlineData(2.972e-6, "[2.972|-6]")]
    [InlineData(1.2e-17, "[1.200|-17]")]
    public void RealSpoken_NegativeExponent_FillsNegativeTemplate(double value, string expected)
    {
        var spoken = NumberFormat.RealSpoken(value, Stub);

        spoken.ShouldBe(expected);
        spoken.ShouldNotMatch(@"\de");
    }

    [Theory]
    [InlineData(1.234e7, "[1.234|7]")]
    [InlineData(9_999_500.0, "[1.000|7]")]
    public void RealSpoken_PositiveExponent_FillsPositiveTemplate(double value, string expected) =>
        NumberFormat.RealSpoken(value, Stub).ShouldBe(expected);

    [Theory]
    [InlineData(-1.234e7, "[" + Minus + "1.234|7]")]
    [InlineData(-2.972e-6, "[" + Minus + "2.972|-6]")]
    public void RealSpoken_NegativeMantissa_KeepsMinusSign(double value, string expected) =>
        NumberFormat.RealSpoken(value, Stub).ShouldBe(expected);

    [Theory]
    [InlineData(3.14159265)]
    [InlineData(-0.000123456)]
    [InlineData(9_999_499.0)]
    [InlineData(0.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RealSpoken_FixedOrSpecial_EqualsReal(double value) =>
        NumberFormat.RealSpoken(value, Stub).ShouldBe(NumberFormat.Real(value));

    [Fact]
    public void EstimateSpoken_Undefined_IsDash() =>
        NumberFormat.EstimateSpoken(Estimate.Undefined(new NeedsAtLeastObservations(2)), Stub).ShouldBe("—");

    [Fact]
    public void EstimateSpoken_Defined_FillsTemplate()
    {
        NumberFormat.EstimateSpoken(Estimate.Of(2.972e-6), Stub).ShouldBe("[2.972|-6]");
        NumberFormat.EstimateSpoken(Estimate.Of(2.972e-6), Stub, 2).ShouldBe("[3.0|-6]");
    }

    [Fact]
    public void Progress_FormatsBothSidesGrouped()
    {
        NumberFormat.Progress(1234, 5000).ShouldBe("1" + Nnbsp + "234 / 5" + Nnbsp + "000");
        NumberFormat.Progress(0, 5000).ShouldBe("0 / 5" + Nnbsp + "000");
    }

    [Theory]
    [InlineData("-1.5", -1.5)]
    [InlineData(" 2.25 ", 2.25)]
    [InlineData("100 000", 100000)]
    [InlineData("- 3", -3)]
    [InlineData("+4", 4)]
    [InlineData(".5", 0.5)]
    public void TryParse_AsciiHyphenAndSpaces_Parses(string text, double expected)
    {
        NumberFormat.TryParse(text, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("−1.5", -1.5)]
    [InlineData("100\u202F000", 100000)]
    [InlineData("−\u202F10", -10)]
    [InlineData("1\u00A0000.5", 1000.5)]
    public void TryParse_UnicodeMinusAndNarrowSpace_Parses(string text, double expected)
    {
        NumberFormat.TryParse(text, out var value).ShouldBeTrue();
        value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("1,000")]
    [InlineData("0,25")]
    public void TryParse_CommaDecimal_IsRefused(string text) =>
        NumberFormat.TryParse(text, out _).ShouldBeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("1e3")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1.2.3")]
    public void TryParse_NotANumber_IsRefused(string? text) =>
        NumberFormat.TryParse(text, out _).ShouldBeFalse();

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("ar-SA")]
    public void Format_IndependentOfCurrentCulture(string cultureName)
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            NumberFormat.Real(-1234.5678).ShouldBe(Minus + "1" + Nnbsp + "235");
            NumberFormat.Real(0.5).ShouldBe("0.5000");
            NumberFormat.Plain(-0.25).ShouldBe(Minus + "0.25");
            NumberFormat.Integer(5000).ShouldBe("5" + Nnbsp + "000");
            NumberFormat.Progress(12, 100000).ShouldBe("12 / 100" + Nnbsp + "000");
            NumberFormat.TryParse("2.5", out var parsed).ShouldBeTrue();
            parsed.ShouldBe(2.5);
            NumberFormat.TryParse("2,5", out _).ShouldBeFalse();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    [Theory]
    [InlineData(0L, "0")]
    [InlineData(999L, "999")]
    [InlineData(500_000L, "500" + Nnbsp + "000")]
    [InlineData(999_999L, "999" + Nnbsp + "999")]
    public void WorkTotal_BelowOneMillion_IsGroupedInteger(long total, string expected)
    {
        NumberFormat.WorkTotal(total).ShouldBe(expected);
        NumberFormat.WorkTotal(total).ShouldBe(NumberFormat.Integer(total));
    }

    [Fact]
    public void WorkTotal_OneMillion_IsOnePointZeroM() =>
        NumberFormat.WorkTotal(1_000_000).ShouldBe("1.0" + Nbsp + "M");

    [Theory]
    [InlineData(2_500_000L, "2.5" + Nbsp + "M")]
    [InlineData(5_000_000L, "5.0" + Nbsp + "M")]
    public void WorkTotal_TwoAndAHalfMillion_IsTwoPointFiveM(long total, string expected) =>
        NumberFormat.WorkTotal(total).ShouldBe(expected);

    [Theory]
    [InlineData(1_250_000L, "1.3" + Nbsp + "M")]
    [InlineData(1_249_999L, "1.2" + Nbsp + "M")]
    [InlineData(1_050_000L, "1.1" + Nbsp + "M")]
    [InlineData(9_950_000L, "10.0" + Nbsp + "M")]
    [InlineData(1_999_999L, "2.0" + Nbsp + "M")]
    [InlineData(1_234_567_890L, "1" + Nnbsp + "234.6" + Nbsp + "M")]
    public void WorkTotal_RoundsHalfAwayFromZero(long total, string expected) =>
        NumberFormat.WorkTotal(total).ShouldBe(expected);

    [Fact]
    public void WorkTotal_NoBreakSpaceBeforeM()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            var text = NumberFormat.WorkTotal(2_500_000);

            text.ShouldBe("2.5 M");
            text[^2].ShouldBe(' ');
            text.ShouldNotContain(" ");
            NumberFormat.WorkTotal(999_999).ShouldBe("999" + Nnbsp + "999");
            NumberFormat.WorkTotal(999_999).ShouldNotContain("M");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    // Prose (DEC-183): the same numbers for sans running text, grouped with U+00A0.
    [Theory]
    [InlineData(1000.0, "1" + Nbsp + "000")]
    [InlineData(100000.0, "100" + Nbsp + "000")]
    [InlineData(1234567.25, "1" + Nbsp + "234" + Nbsp + "567.25")]
    [InlineData(999.0, "999")]
    public void ProsePlain_FourOrMoreDigits_GroupsWithNoBreakSpace(double value, string expected)
    {
        var text = NumberFormat.Prose.Plain(value);

        text.ShouldBe(expected);
        text.ShouldNotContain(Nnbsp);
    }

    [Fact]
    public void ProseInteger_Negative_GroupsWithNoBreakSpace() =>
        NumberFormat.Prose.Integer(-5000).ShouldBe(Minus + "5" + Nbsp + "000");

    [Fact]
    public void ProseProgress_GroupsBothSides() =>
        NumberFormat.Prose.Progress(1234, 5000).ShouldBe("1" + Nbsp + "234 / 5" + Nbsp + "000");

    [Theory]
    [InlineData(2236.07, "2" + Nbsp + "236")]
    [InlineData(-12345.6, Minus + "12" + Nbsp + "350")]
    [InlineData(1234567.0, "1" + Nbsp + "235" + Nbsp + "000")]
    public void ProseReal_GroupedValue_UsesNoBreakSpace(double value, string expected)
    {
        var text = NumberFormat.Prose.Real(value);

        text.ShouldBe(expected);
        text.ShouldNotContain(Nnbsp);
    }

    [Theory]
    [InlineData(3.14159)]
    [InlineData(0.05)]
    [InlineData(-0.5)]
    [InlineData(0.0)]
    [InlineData(12340000.0)]
    [InlineData(double.NaN)]
    public void ProseReal_UngroupedOrExponential_MatchesReal(double value) =>
        NumberFormat.Prose.Real(value).ShouldBe(NumberFormat.Real(value));

    [Theory]
    [InlineData(500_000L, "500" + Nbsp + "000")]
    [InlineData(999_999L, "999" + Nbsp + "999")]
    [InlineData(1_234_567_890L, "1" + Nbsp + "234.6" + Nbsp + "M")]
    public void ProseWorkTotal_BelowMillion_UsesNoBreakSpace(long total, string expected)
    {
        var text = NumberFormat.Prose.WorkTotal(total);

        text.ShouldBe(expected);
        text.ShouldNotContain(Nnbsp);
    }

    [Fact]
    public void Plain_FourOrMoreDigits_StillNarrowNoBreakSpace()
    {
        NumberFormat.ProseGroupSeparator.ShouldBe(' ');
        NumberFormat.Plain(5000).ShouldBe("5" + Nnbsp + "000");
        NumberFormat.Integer(5000).ShouldBe("5" + Nnbsp + "000");
        NumberFormat.Plain(5000).ShouldNotContain(Nbsp);
    }
}
