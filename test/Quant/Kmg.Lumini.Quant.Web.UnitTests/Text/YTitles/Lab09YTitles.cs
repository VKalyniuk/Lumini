using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

// LAB09's y titles (spec Q-060, R12), read from each language's bundle.
internal sealed class Lab09YTitles : YTitleSelectors
{
    public override IReadOnlyList<Func<QuantText, string>> Titles { get; } =
    [
        t => t.Lab09.ScatterAxisY(raw: false),
        t => t.Lab09.ScatterAxisY(raw: true),
        t => t.Lab09.DecompositionAxisY,
        t => t.Lab09.SmlAxisY(raw: false),
        t => t.Lab09.SmlAxisY(raw: true),
    ];
}
