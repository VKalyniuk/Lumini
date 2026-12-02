using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB07's y titles (spec Q-060, R12), read from each language's bundle. LAB07 ConvergenceAxisY is a symbol, the same in every language.
internal sealed class Lab07YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab07.SquareAxisY(Lab07Estimator.HitOrMiss),
        t => t.Lab07.SquareAxisY(Lab07Estimator.MeanValue),
        _ => Lab07Text.ConvergenceAxisY,
        t => t.Lab07.SpreadAxisY,
    ];
}
