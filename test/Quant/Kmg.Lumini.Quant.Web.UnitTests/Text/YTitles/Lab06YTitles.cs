using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB06's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab06YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab06.StageAxisY,
        t => t.Lab06.PositionsAxisY,
        t => t.Lab06.TimeAxisY,
    ];
}
