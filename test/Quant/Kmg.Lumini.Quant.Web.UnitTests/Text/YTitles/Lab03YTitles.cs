using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB03's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab03YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab03.HistogramAxisY,
        t => t.Lab03.SourceAxisY(isDiscrete: false),
        t => t.Lab03.SourceAxisY(isDiscrete: true),
    ];
}
