using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB14's y titles (spec Q-066), read from each language's bundle.
internal sealed class Lab14YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab14.ScatterAxisY,
        t => t.Lab14.MapAxisY,
        t => t.Lab14.ResidualsAxisY,
    ];
}
