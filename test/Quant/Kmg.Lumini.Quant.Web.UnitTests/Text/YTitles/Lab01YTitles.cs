using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB01's y titles (spec Q-059, R19; spec Q-060, R12), read from the bundle's Lab01ChartText.
internal sealed class Lab01YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab01Chart.AxisYDensity,
        t => t.Lab01Chart.AxisYFrequency,
        t => t.Lab01Chart.AxisYProbabilityMass,
    ];
}
