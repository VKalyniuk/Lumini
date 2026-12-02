namespace Kmg.Lumini.Platform.Web.Components;

/// <summary>
/// The addresses of one entity type's pages, all derived from its list page: the list, the
/// create page, and each entity's detail and edit pages.
/// </summary>
/// <remarks>
/// An entity is addressed by its key, the route segment after the list. For most types that is
/// a <see cref="Guid"/> id, formatted as it always was; an email template's key is its kind's
/// name (spec 026).
/// </remarks>
/// <param name="list">The list page's path relative to the base, e.g. <c>users</c>.</param>
public sealed class EntityRoutes(string list)
{
    private const string NewSegment = "new";
    private const string EditSegment = "edit";

    public string List { get; } = list.Trim('/');

    public string New => $"{List}/{NewSegment}";

    public string Detail(string key) => $"{List}/{key}";

    public string Detail(Guid id) => Detail(id.ToString());

    public string Edit(string key) => $"{Detail(key)}/{EditSegment}";

    public string Edit(Guid id) => Edit(id.ToString());

    /// <summary>
    /// The mode a page is in, from the key its route bound and the path it is on. Re-read on
    /// every navigation: Blazor keeps the same component between the detail and the edit page.
    /// </summary>
    /// <param name="key">The key the route bound; <c>null</c> on the create page.</param>
    /// <param name="relativePath">
    /// The path relative to the base, as <c>NavigationManager.ToBaseRelativePath</c> gives it -
    /// query string and fragment included, which are dropped here.
    /// </param>
    public static EntityPageMode ModeOf(string? key, string relativePath)
    {
        if (key is null)
        {
            return EntityPageMode.Create;
        }

        var path = relativePath;
        var end = path.IndexOfAny(['?', '#']);
        if (end >= 0)
        {
            path = path[..end];
        }

        var last = path.TrimEnd('/').Split('/')[^1];

        return string.Equals(last, EditSegment, StringComparison.OrdinalIgnoreCase)
            ? EntityPageMode.Edit
            : EntityPageMode.View;
    }
}
