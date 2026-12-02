namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// Which text a kind of email is sent with for an organization: the override nearest to it on
/// its path to the root, or the built-in default when none of them has one (spec 027).
/// </summary>
/// <remarks>
/// One rule for the email a handler records and for the page an administrator reads, so the page
/// shows exactly what an email would say.
/// </remarks>
public static class EmailTemplateResolution
{
    /// <summary>
    /// The Platform root organization. A path that is unknown - a message published before spec 027,
    /// or an organization gone by the time it was published - stands here.
    /// </summary>
    /// <remarks>
    /// The same value as the Sdk's <c>PlatformRoot.OrganizationId</c>; a Domain does not reference
    /// an Sdk, so a unit test pins the two together.
    /// </remarks>
    public static readonly Guid PlatformRootId = new("00000000-0000-0000-0000-000000000001");

    /// <summary>
    /// The path to search, nearest first: <paramref name="ancestry"/>, or the root alone when it
    /// is missing or empty.
    /// </summary>
    public static IReadOnlyList<Guid> PathOf(IReadOnlyList<Guid>? ancestry) =>
        ancestry is { Count: > 0 } ? ancestry : [PlatformRootId];

    /// <summary>
    /// The text <paramref name="kind"/> is sent with along <paramref name="ancestry"/>: the override
    /// of that kind whose organization comes first on the path, or the default.
    /// </summary>
    /// <param name="ancestry">The organization and every one above it, nearest first.</param>
    /// <param name="overrides">Any overrides; those of other kinds or off the path are ignored.</param>
    public static EmailTemplate Resolve(
        TemplateKind kind,
        IReadOnlyList<Guid>? ancestry,
        IReadOnlyCollection<EmailTemplate> overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        return Nearest(PathOf(ancestry), overrides.Where(candidate => candidate.Kind == kind), candidate => candidate.OrganizationId)
            ?? EmailTemplateDefaults.For(kind);
    }

    /// <summary>
    /// Of <paramref name="items"/>, the one whose organization comes first on
    /// <paramref name="path"/>; <c>null</c> when none of them is on it.
    /// </summary>
    public static T? Nearest<T>(IReadOnlyList<Guid> path, IEnumerable<T> items, Func<T, Guid> organizationOf)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(items);

        var candidates = items.ToList();
        foreach (var organization in path)
        {
            var match = candidates.FirstOrDefault(item => organizationOf(item) == organization);
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }
}
