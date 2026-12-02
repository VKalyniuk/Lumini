using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB04's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab04YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab04.StackAxisY,
        t => t.Lab04.CoverageAxisY,
        t => t.Lab04.BiasAxisY,
    ];
}
