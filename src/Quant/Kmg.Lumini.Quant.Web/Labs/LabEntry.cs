namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One built lab in the catalogue (spec Q-007, lab registry): the engine's id and slug, its
/// group, the estimated time, and the query of the state its preview shows. Its title, question
/// and prerequisites are read from <see cref="Text.CatalogueText"/> by <see cref="Id"/>, in the
/// page's language (spec Q-059, R14).
/// </summary>
/// <param name="Id">The engine's lab id, for example <c>lab01</c>.</param>
/// <param name="Slug">The engine's URL slug, for example <c>distributions</c>.</param>
/// <param name="Group">The catalogue group the lab is listed under.</param>
/// <param name="Minutes">The estimated time, in minutes.</param>
/// <param name="HeroQuery">The canonical query, without <c>?</c>, of the state the previews show.</param>
public sealed record LabEntry(
    string Id,
    string Slug,
    LabGroup Group,
    int Minutes,
    string HeroQuery)
{
    /// <summary>The lab page's path, <c>/labs/</c> + <see cref="Slug"/>.</summary>
    public string Path => "/labs/" + Slug;
}
