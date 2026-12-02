using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// CatalogueText's arguments (spec Q-060, R12): estimated times as the lab registry gives them.
internal sealed class CatalogueTextSamples : TextSamples
{
    public override Type Text => typeof(CatalogueText);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("Time", "minutes", [1, 20, 45]),
    ];
}
