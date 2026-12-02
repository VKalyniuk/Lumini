using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB12's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab12YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab12.PriceAxisY,
        t => t.Lab12.ErrorAxisY,
        _ => Lab12Text.IntegrandAxisY,
    ];
}
