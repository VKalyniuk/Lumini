using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB13's y titles (spec Q-064), read from each language's bundle.
internal sealed class Lab13YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab13.ScatterAxisY,
        t => t.Lab13.SliceAxisY,
    ];
}
