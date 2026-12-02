using System.Globalization;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The control display scale (spec Q-044, rules 1-3, 5 and 6): a fraction stored as 0.006 shows
// "0.6 %" at scale 100, typed display text is stored divided by the scale, and the refusals name
// the display bounds and unit. A spec at scale 1 with no unit is today's plain number format.
public class ControlSpecTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly string Minus = NumberFormat.Minus.ToString();
    private static readonly string Nbsp = NumberFormat.ProseGroupSeparator.ToString();

    private static readonly ControlSpec Plain = new(0.01, 0.1, 2, null);
    private static readonly ControlSpec Percent = new(0.0005, 0.005, 4, null, 100, "%");

    [Fact]
    public void ToDisplay_ScaleOne_ReturnsValue()
    {
        // 0.1 + 0.2 is not 0.3 in double; at scale 1 nothing rounds it.
        foreach (var value in new[] { 0.1 + 0.2, -7.5, 0, 1e-25, 1e27, double.NaN, double.PositiveInfinity })
        {
            Plain.ToDisplay(value).ShouldBe(value);
            Plain.FromDisplay(value).ShouldBe(value);
        }
    }

    [Fact]
    public void ToDisplay_FloatNoiseProduct_IsExact()
    {
        Percent.ToDisplay(0.006).ShouldBe(0.6);
        NumberFormat.Plain(Percent.ToDisplay(0.006)).ShouldBe("0.6");
        Percent.ToDisplay(0.07).ShouldBe(7);
    }

    [Fact]
    public void FromDisplay_PercentValue_ReturnsFraction()
    {
        var stored = Percent.FromDisplay(0.6);

        stored.ShouldBe(0.006);
        NumberFormat.Plain(stored).ShouldBe("0.006");
        stored.ToString("R", CultureInfo.InvariantCulture).ShouldBe("0.006");
    }

    [Fact]
    public void FromDisplay_ToDisplay_RoundTripsGridValues()
    {
        // Every multiple of the step 0.0005 in [-0.05, 0.05] shows and stores back to itself.
        for (var k = -100; k <= 100; k++)
        {
            var stored = Math.Round(k * 0.0005, 4);
            Percent.FromDisplay(Percent.ToDisplay(stored)).ShouldBe(stored, $"k = {k}");
        }
    }

    [Fact]
    public void FromDisplay_BeyondDecimalRange_DoesNotThrow()
    {
        Percent.FromDisplay(1e30).ShouldBe(1e30 / 100);
        Percent.FromDisplay(-double.MaxValue).ShouldBe(-double.MaxValue / 100);
        new ControlSpec(1, 1, 0, null, 1e-6).FromDisplay(1e25).ShouldBe(1e25 / 1e-6);
    }

    [Fact]
    public void ToDisplay_ExtremeArgument_FallsBackToDouble()
    {
        Percent.ToDisplay(1e27).ShouldBe(1e27 * 100);
        Percent.ToDisplay(1e-25).ShouldBe(1e-25 * 100);
        Percent.ToDisplay(1e-25).ShouldNotBe(0);
        double.IsNaN(Percent.ToDisplay(double.NaN)).ShouldBeTrue();
        Percent.ToDisplay(double.PositiveInfinity).ShouldBe(double.PositiveInfinity);
        Percent.ToDisplay(double.NegativeInfinity).ShouldBe(double.NegativeInfinity);
    }

    [Fact]
    public void DisplayText_WithUnit_AppendsNoBreakSpaceAndUnit()
    {
        Percent.DisplayText(-0.02).ShouldBe(Minus + "2" + Nbsp + "%");
        Percent.DisplayText(0.006).ShouldBe("0.6" + Nbsp + "%");
        new ControlSpec(1, 1, 0, null, 1, "bp").DisplayText(25).ShouldBe("25" + Nbsp + "bp");
    }

    [Fact]
    public void DisplayText_ScaleOneNoUnit_EqualsPlain()
    {
        foreach (var value in new[] { -12_500, -0.05, 0, 0.1 + 0.2, 1_000_000 })
        {
            Plain.DisplayText(value).ShouldBe(NumberFormat.Plain(value));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1e-7)]
    [InlineData(1e7)]
    public void Ctor_ScaleOutOfRange_Throws(double scale) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ControlSpec(1, 1, 0, null, scale));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Ctor_ScaleNotFinite_Throws(double scale) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ControlSpec(1, 1, 0, null, scale));

    [Fact]
    public void With_ScaleOutOfRange_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Plain with { DisplayScale = 0 });
        Should.Throw<ArgumentOutOfRangeException>(() => Plain with { DisplayScale = double.NaN });
        (Plain with { DisplayScale = 1e6 }).DisplayScale.ShouldBe(1e6);
        (Plain with { DisplayScale = 1e-6 }).DisplayScale.ShouldBe(1e-6);
    }

    [Fact]
    public void Ctor_EmptyUnit_Throws()
    {
        Should.Throw<ArgumentException>(() => new ControlSpec(1, 1, 0, null, 100, string.Empty));
        Should.Throw<ArgumentException>(() => Percent with { DisplayUnit = string.Empty });
        (Percent with { DisplayUnit = null }).DisplayUnit.ShouldBeNull();
    }

    [Fact]
    public void TryParseDisplay_ScaledText_ReturnsFraction()
    {
        Percent.TryParseDisplay("0.6", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.006);

        // Unsnapped: 0.61 % is off the 0.05 % grid and stays 0.0061.
        Percent.TryParseDisplay("0.61", out stored).ShouldBeTrue();
        stored.ShouldBe(0.0061);
    }

    [Fact]
    public void TryParseDisplay_TrailingUnit_IsStripped()
    {
        Percent.TryParseDisplay("0.6%", out var stored).ShouldBeTrue();
        stored.ShouldBe(0.006);
        Percent.TryParseDisplay("0.6 %", out stored).ShouldBeTrue();
        stored.ShouldBe(0.006);
        Percent.TryParseDisplay(Minus + "2" + Nbsp + "%", out stored).ShouldBeTrue();
        stored.ShouldBe(-0.02);
        Percent.TryParseDisplay(Minus + "2 % ", out stored).ShouldBeTrue();
        stored.ShouldBe(-0.02);
    }

    [Theory]
    [InlineData("%0.6")]
    [InlineData("0.6 %%")]
    [InlineData("0.6 bp")]
    [InlineData("%")]
    [InlineData(null)]
    public void TryParseDisplay_UnitElsewhere_ReturnsFalse(string? text) =>
        Percent.TryParseDisplay(text, out _).ShouldBeFalse();

    [Fact]
    public void TryParseDisplay_NoUnitPercent_ReturnsFalse()
    {
        Plain.TryParseDisplay("0.6%", out _).ShouldBeFalse();
        Plain.TryParseDisplay("0.6 %", out _).ShouldBeFalse();
        (Percent with { DisplayUnit = null }).TryParseDisplay("0.6 %", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("-2")]
    [InlineData("1 000")]
    [InlineData("1,5")]
    [InlineData("1e3")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParseDisplay_ScaleOneNoUnit_MatchesNumberFormatTryParse(string? text)
    {
        var expected = NumberFormat.TryParse(text, out var expectedValue);

        Plain.TryParseDisplay(text, out var stored).ShouldBe(expected);
        stored.ShouldBe(expectedValue);
    }

    [Fact]
    public void StripDisplayUnit_CommaText_KeepsNumberForCommaCheck()
    {
        Percent.StripDisplayUnit("0,6 %").ShouldBe("0,6");
        Percent.StripDisplayUnit("0,6%").ShouldBe("0,6");
        Percent.StripDisplayUnit("0,6").ShouldBe("0,6");
        Plain.StripDisplayUnit("0,6 %").ShouldBe("0,6 %");
    }

    [Fact]
    public void NumberMessage_Scaled_NamesDisplayBoundsAndUnit() =>
        Percent.NumberMessage(En.Lab, "r", -0.05, 0.05)
            .ShouldBe("r must be a number between " + Minus + "5" + Nbsp + "% and 5" + Nbsp + "%.");

    [Fact]
    public void RangeMessage_Scaled_NamesDisplayBoundsAndUnit() =>
        Percent.RangeMessage(En.Lab, "r", 0.001, 0.025)
            .ShouldBe("r must be between 0.1" + Nbsp + "% and 2.5" + Nbsp + "%.");

    [Fact]
    public void NumberMessage_ScaleOneNoUnit_EqualsLabTextNumberMessage()
    {
        Plain.NumberMessage(En.Lab, "x", -12_500, 0.1 + 0.2).ShouldBe(En.Lab.NumberMessage("x", -12_500, 0.1 + 0.2));
        Plain.RangeMessage(En.Lab, "x", -12_500, 0.1 + 0.2).ShouldBe(En.Lab.RangeMessage("x", -12_500, 0.1 + 0.2));
    }
}
