using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB10's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab10YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab10.PriceAxisY,
        t => t.Lab10.ConvergenceAxisY,
        t => t.Lab10.DistributionAxisY,
        t => t.Lab10.HedgePriceAxisY,
        t => t.Lab10.HedgeValueAxisY,
        t => t.Lab10.HedgeDeltaAxisY,
        t => t.Lab10.HedgeErrorAxisY,
        t => t.Lab10.SpreadAxisY,
    ];
}
