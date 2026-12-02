using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB05's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab05YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab05.StageAxisY,
        t => t.Lab05.PowerAxisY,
    ];
}
