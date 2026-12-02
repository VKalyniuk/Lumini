using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB02's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab02YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab02.RunningMeansAxisY,
        t => t.Lab02.ErrorAxisY,
    ];
}
