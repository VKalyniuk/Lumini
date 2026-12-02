namespace Kmg.Lumini.Quant.Bff.Languages;

/// <summary>
/// The <c>Bff</c> configuration section (spec Q-058, R6): which application this frontend serves,
/// so it knows whose context to read from the shared cache.
/// </summary>
public sealed class QuantBffOptions
{
    /// <summary>The configuration section.</summary>
    public const string Section = "Bff";

    /// <summary>
    /// The Quant application, <c>a2000000-0000-0000-0000-000000000002</c>. Must equal the key the
    /// <c>quant</c> cache user may read (spec 030); any other id is refused and Quant serves English
    /// only.
    /// </summary>
    public Guid ApplicationId { get; set; }
}
