namespace Kmg.Lumini.BuildingBlocks.Domain.Authorization;

/// <summary>
/// Which organization a user stands in: the one somebody asked for while it lies within the
/// subtree of their membership, otherwise the membership's own organization. Pure, so
/// sign-in and every request decide it the same way.
/// </summary>
public static class ActiveOrganization
{
    /// <summary>
    /// Resolves where a user stands in one application.
    /// </summary>
    /// <param name="membership">
    /// The organization of the user's membership in that application, or <c>null</c> when
    /// they have none there.
    /// </param>
    /// <param name="requested">
    /// The organization asked for - remembered at sign-in, carried by the session afterwards -
    /// or <c>null</c>. A request, not a fact: one that has fallen out of reach since, the
    /// membership moved say, quietly falls back to the membership's organization.
    /// </param>
    /// <param name="requestedAncestry">
    /// The requested organization's path to the root, itself included; empty when nothing is
    /// requested or it no longer exists.
    /// </param>
    /// <returns>
    /// The requested organization, the membership's organization, or <c>null</c> when the
    /// user has no membership in the application.
    /// </returns>
    public static Guid? Resolve(
        Guid? membership,
        Guid? requested,
        IReadOnlyCollection<Guid> requestedAncestry)
    {
        ArgumentNullException.ThrowIfNull(requestedAncestry);

        if (membership is not { } memberOf)
        {
            return null;
        }

        // Both conditions: the ancestry has to be the requested organization's own - an empty
        // one, for an organization that no longer exists, never passes - and the membership
        // has to sit on it, which is what reaching it means.
        if (requested is { } asked
            && requestedAncestry.Contains(asked)
            && requestedAncestry.Contains(memberOf))
        {
            return asked;
        }

        return memberOf;
    }
}
