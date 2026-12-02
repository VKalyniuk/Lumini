using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB11's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab11YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab11.HeatmapAxisY,
        t => t.Lab11.SliceAxisY,
        t => t.Lab11.VolatilityScaleTitle,
        t => t.Lab11.PriceScaleTitle,
        t => t.Lab11.ErrorScaleTitle,
    ];
}
