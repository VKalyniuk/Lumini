namespace Kmg.Lumini.Quant.Web.Localisation;

/// <summary>
/// Names every text class whose copy a routable page renders, the layout's included (spec Q-059,
/// R3; DEC-437). A page has a language only when every class named here has a translation in it
/// (<see cref="QuantText.PageLanguages(Type)"/>). A lab card's live preview is decorative, not
/// page copy (DEC-442), so its lab's text class is not named.
/// </summary>
/// <param name="textTypes">The text classes, for example <c>typeof(SiteText)</c>.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class PageTextAttribute(params Type[] textTypes) : Attribute
{
    /// <summary>The text classes the page renders.</summary>
    public IReadOnlyList<Type> TextTypes { get; } = textTypes;
}
