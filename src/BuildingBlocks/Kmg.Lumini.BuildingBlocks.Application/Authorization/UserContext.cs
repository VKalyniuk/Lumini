using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Who a caller is in one application, as the gate needs it: their user, their membership's
/// organization there, and the grants of the roles they hold there. What is cached between
/// requests, so it holds only what changes when an administrator changes something - never
/// the active organization, which every request asks for afresh.
/// </summary>
/// <param name="UserId">The user the caller's identity maps to.</param>
/// <param name="ApplicationId">The application the context is for; <c>null</c> when the request names none.</param>
/// <param name="MembershipOrganizationId">
/// The organization of the user's membership in <paramref name="ApplicationId"/>; <c>null</c>
/// when they have none there.
/// </param>
/// <param name="Grants">
/// The grants of every role the user holds in that application, unmerged, each with the
/// organization of its role, and only for entity types the loader knows. Every role is kept,
/// wherever it was defined: which of them count depends on where the caller stands, which is
/// decided per request and never cached.
/// </param>
public sealed record UserContext(
    Guid UserId,
    Guid? ApplicationId,
    Guid? MembershipOrganizationId,
    IReadOnlyList<Grant> Grants)
{
    /// <summary>
    /// What the caller effectively holds while standing in the organization whose ancestry is
    /// <paramref name="activeAncestry"/>: the grants of the roles defined there or above it,
    /// scoped at their membership's organization; <see cref="EffectivePermissions.None"/> with
    /// no membership.
    /// </summary>
    /// <param name="activeAncestry">
    /// The active organization and every organization above it. A role defined below the
    /// active organization, or in another branch, is not on it and counts for nothing.
    /// </param>
    /// <remarks>
    /// <para>
    /// Which roles count follows where the caller stands; where they apply does not. The scope
    /// stays the membership's organization, so a counted role reaches the whole membership
    /// subtree.
    /// </para>
    /// <para>
    /// A method rather than a property on purpose: the context is serialized into the cache,
    /// and a property would write the derived permissions into every entry beside the grants
    /// they are derived from.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="activeAncestry"/> is null.</exception>
    public EffectivePermissions Permissions(IReadOnlyCollection<Guid> activeAncestry)
    {
        ArgumentNullException.ThrowIfNull(activeAncestry);

        if (MembershipOrganizationId is not { } membership)
        {
            return EffectivePermissions.None;
        }

        // A grant that does not say where its role was defined predates the rule and counts as
        // it did then; see Grant.
        var counted = Grants.Where(grant =>
            grant.RoleOrganizationId is not { } roleOrganization || activeAncestry.Contains(roleOrganization));

        return EffectivePermissions.From(membership, counted.Select(grant => (grant.EntityTypeId, grant.Access)));
    }
}
