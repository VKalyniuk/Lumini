using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab11GridTests
{
    [Fact]
    public void StrikesAndMaturities_AreTheStatedNodes()
    {
        (Lab11Grid.StrikeCount, Lab11Grid.MaturityStepCount).ShouldBe((201, 100));
        (Lab11Grid.StrikeMin, Lab11Grid.StrikeMax, Lab11Grid.MaturityMax).ShouldBe((25.0, 250.0, 2.0));

        for (var i = 0; i < Lab11Grid.StrikeCount; i++)
        {
            Lab11Grid.Strike(i).ShouldBe(25 + i * 1.125);
        }

        for (var j = 0; j <= Lab11Grid.MaturityStepCount; j++)
        {
            Lab11Grid.Maturity(j).ShouldBe(j * 0.02);
        }

        Lab11Grid.Strike(0).ShouldBe(25);
        Lab11Grid.Strike(200).ShouldBe(250);
        Lab11Grid.Maturity(0).ShouldBe(0);
        Lab11Grid.Maturity(100).ShouldBe(2);

        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.Strike(-1)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.Strike(201)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.Maturity(-1)).ParamName.ShouldBe("j");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.Maturity(101)).ParamName.ShouldBe("j");
    }

    [Fact]
    public void QuoteGrid_IsEveryFourthStrikeAndOddMaturitySteps()
    {
        (Lab11Grid.QuoteStrikeStride, Lab11Grid.QuoteMaturityCount).ShouldBe((4, 50));

        for (var q = 0; q <= 50; q++)
        {
            Lab11Grid.QuoteStrike(q).ShouldBe(Lab11Grid.Strike(4 * q));
            Lab11Grid.QuoteStrike(q).ShouldBe(25 + 4.5 * q, 1e-12);
        }

        for (var m = 0; m < 50; m++)
        {
            Lab11Grid.QuoteMaturity(m).ShouldBe(Lab11Grid.Maturity(2 * m + 1));
            Lab11Grid.QuoteMaturity(m).ShouldBe(0.02 + 0.04 * m, 1e-12);
        }

        Lab11Grid.QuoteStrike(0).ShouldBe(25);
        Lab11Grid.QuoteStrike(50).ShouldBe(250);
        Lab11Grid.QuoteMaturity(0).ShouldBe(0.02);
        Lab11Grid.QuoteMaturity(49).ShouldBe(1.98, 1e-15);

        // No quote strike is 100; the nearest is 101.5 at q = 17.
        Enumerable.Range(0, 51).Select(Lab11Grid.QuoteStrike).ShouldNotContain(100);
        Lab11Grid.QuoteStrike(17).ShouldBe(101.5);

        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteStrike(-1)).ParamName.ShouldBe("q");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteStrike(51)).ParamName.ShouldBe("q");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteMaturity(-1)).ParamName.ShouldBe("m");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteMaturity(50)).ParamName.ShouldBe("m");
    }

    [Fact]
    public void QuoteMaturityIndexOf_SnapsToNearestTiesLower()
    {
        for (var m = 0; m < 50; m++)
        {
            Lab11Grid.QuoteMaturityIndexOf(Lab11Grid.QuoteMaturity(m)).ShouldBe(m);
        }

        // Midpoints between two quote maturities go to the lower one.
        Lab11Grid.QuoteMaturityIndexOf(0.04).ShouldBe(0);
        Lab11Grid.QuoteMaturityIndexOf(0.08).ShouldBe(1);
        for (var m = 0; m < 49; m++)
        {
            var midpoint = double.Parse((0.04m * (m + 1)).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            Lab11Grid.QuoteMaturityIndexOf(midpoint).ShouldBe(m, $"{midpoint}");
            Lab11Grid.QuoteMaturityIndexOf(midpoint + 1e-9).ShouldBe(m + 1, $"{midpoint}+");
        }

        Lab11Grid.QuoteMaturityIndexOf(0.0401).ShouldBe(1);
        Lab11Grid.QuoteMaturityIndexOf(0.5).ShouldBe(12);
        Lab11Grid.QuoteMaturityIndexOf(0.51).ShouldBe(12);
        Lab11Grid.QuoteMaturityIndexOf(1.96).ShouldBe(48);

        // A finite value outside [0.02, 1.98] clamps.
        Lab11Grid.QuoteMaturityIndexOf(0).ShouldBe(0);
        Lab11Grid.QuoteMaturityIndexOf(-5).ShouldBe(0);
        Lab11Grid.QuoteMaturityIndexOf(double.MinValue).ShouldBe(0);
        Lab11Grid.QuoteMaturityIndexOf(2).ShouldBe(49);
        Lab11Grid.QuoteMaturityIndexOf(double.MaxValue).ShouldBe(49);

        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteMaturityIndexOf(double.NaN)).ParamName.ShouldBe("tStar");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteMaturityIndexOf(double.PositiveInfinity));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.QuoteMaturityIndexOf(double.NegativeInfinity));
    }

    [Fact]
    public void IsInterior_IsStrike60To160AndMaturityFromPointOne()
    {
        for (var m = 0; m < 50; m++)
        {
            for (var q = 0; q <= 50; q++)
            {
                var strike = Lab11Grid.QuoteStrike(q);
                var maturity = Lab11Grid.QuoteMaturity(m);
                var expected = strike >= 60 && strike <= 160 && maturity >= 0.1 - 1e-12 && m < 49;

                Lab11Grid.IsInterior(m, q).ShouldBe(expected, $"({m}, {q})");
            }
        }

        Enumerable.Range(0, 51).Where(q => Lab11Grid.IsInterior(10, q)).ShouldBe(Enumerable.Range(8, 23));
        Enumerable.Range(0, 50).Where(m => Lab11Grid.IsInterior(m, 17)).ShouldBe(Enumerable.Range(2, 47));

        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.IsInterior(-1, 10)).ParamName.ShouldBe("m");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.IsInterior(50, 10)).ParamName.ShouldBe("m");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.IsInterior(10, -1)).ParamName.ShouldBe("q");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab11Grid.IsInterior(10, 51)).ParamName.ShouldBe("q");
    }

    [Fact]
    public void WorkItems_Is2850()
    {
        // 100 forward steps, 50 quote rows, 50 recovered rows, 100 repricing steps, 50 x 51 inversions.
        Lab11Grid.WorkItems.ShouldBe(2_850);
        Lab11Grid.WorkItems.ShouldBe(100 + 50 + 50 + 100 + 50 * 51);
    }
}
