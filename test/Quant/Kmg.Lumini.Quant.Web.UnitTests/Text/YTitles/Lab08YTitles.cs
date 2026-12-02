using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB08's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab08YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab08.PathsAxisY,
        t => t.Lab08.DistributionAxisY,
        t => t.Lab08.IncrementsAxisY,
        t => t.Lab08.MomentsAxisY,
    ];
}
