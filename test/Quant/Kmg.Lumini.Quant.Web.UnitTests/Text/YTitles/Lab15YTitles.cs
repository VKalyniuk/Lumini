using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB15's y titles (spec Q-069), read from each language's bundle: the smile's and the term
// structure's implied volatility, the surface's maturity; on the Paths tab (spec Q-070) the spot
// paths' spot and the variance paths' variance.
internal sealed class Lab15YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab15.VolatilityAxisY,
        t => t.Lab15.MaturityAxis,
        t => t.Lab15.SpotAxisY,
        t => t.Lab15.VarianceAxisY,
    ];
}
