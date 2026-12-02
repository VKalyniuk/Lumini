using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB01's chart strings, moved from Lab01Text into an instance class (spec Q-059, R16): the
// English values are the ones Lab01Text held, and every y title keeps its measured width.
public class Lab01ChartTextTests
{
    [Fact]
    public void Lab01ChartText_ChartLabelAndAxisTitles_MatchFormerLab01Text()
    {
        var chart = QuantText.For(QuantLanguage.En).Lab01Chart;

        chart.ChartLabel.ShouldBe("Histogram of the sample with the theory");
        chart.AxisX.ShouldBe("Value x");
        chart.AxisYDensity.ShouldBe("Density");
        chart.AxisYFrequency.ShouldBe("Frequency (share of observations)");
        chart.AxisYProbabilityMass.ShouldBe("Probability mass");

        // Lab01Text no longer holds them.
        string[] moved = ["ChartLabel", "AxisX", "AxisYDensity", "AxisYFrequency", "AxisYProbabilityMass"];
        typeof(Lab01Text).GetMembers().Select(member => member.Name).ShouldNotContain(name => moved.Contains(name));

        // The English y titles are the width table's keys.
        ChartTitleWidths.For(chart.AxisYDensity).ShouldBe(new ChartTitleWidth(3.55, 3.55, 3.55));
        ChartTitleWidths.For(chart.AxisYFrequency).ShouldBe(new ChartTitleWidth(15.85, 8.05, 6.45));
        ChartTitleWidths.For(chart.AxisYProbabilityMass).ShouldBe(new ChartTitleWidth(7.6, 4.9, 4.9));
    }
}
