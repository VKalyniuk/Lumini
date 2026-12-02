namespace Kmg.Lumini.Platform.Web.Components;

/// <summary>
/// What an entity's page shows and where it goes, decided from its mode and whether the caller
/// may write. Kept in plain C# so the rule is tested; <c>EntityPage</c> only draws it.
/// </summary>
/// <param name="Routes">The entity type's pages.</param>
/// <param name="Mode">What the page is doing.</param>
/// <param name="Key">The entity's key, the route segment that addresses it; <c>null</c> when creating one.</param>
/// <param name="CanWrite">
/// Whether the caller's grants allow writing this entity type. Hiding is a convenience: the
/// service still decides every request.
/// </param>
public sealed record EntityPageModel(EntityRoutes Routes, EntityPageMode Mode, string? Key, bool CanWrite)
{
    /// <summary>"Edit" is offered on the read-only page, to a caller who may write.</summary>
    public bool ShowsEdit => Mode == EntityPageMode.View && CanWrite;

    /// <summary>
    /// Actions that are not editing a field - setting a password, for one - live on the
    /// read-only page only, so an action never meets half-typed changes.
    /// </summary>
    public bool ShowsActions => Mode == EntityPageMode.View && CanWrite;

    /// <summary>Save lands on the entity's detail page: the one edited, or the one just created.</summary>
    /// <param name="savedId">The entity's id; after a create, the new one.</param>
    public string AfterSave(Guid savedId) => Routes.Detail(savedId);

    /// <summary>Save lands on the entity's detail page, for an entity keyed by other than an id.</summary>
    public string AfterSave(string savedKey) => Routes.Detail(savedKey);

    /// <summary>Cancel discards without asking: back to the detail page, or to the list from a create.</summary>
    public string AfterCancel => Key is { } key && Mode != EntityPageMode.Create ? Routes.Detail(key) : Routes.List;

    /// <summary>
    /// Where a caller who may not write is sent from a page that would only show them inputs
    /// leading to a refusal; <c>null</c> when they stay.
    /// </summary>
    public string? RedirectWithoutWrite => CanWrite
        ? null
        : Mode switch
        {
            EntityPageMode.Edit when Key is { } key => Routes.Detail(key),
            EntityPageMode.Create => Routes.List,
            _ => null
        };
}
