namespace Kmg.Lumini.Quant.Web.Localisation;

/// <summary>
/// The languages Quant's settings enable (spec Q-059, R2): English always, in the settings' order,
/// first when the settings leave it out (DEC-435). A page is
/// offered in the intersection of these and the languages its text has
/// (<see cref="QuantText.Offered(Type, IOfferedLanguages)"/>). The list can change at run time
/// (spec Q-058), so a caller reads it per request and never caches it.
/// </summary>
public interface IOfferedLanguages
{
    /// <summary>The enabled languages, English always among them.</summary>
    IReadOnlyList<QuantLanguage> Offered { get; }
}
