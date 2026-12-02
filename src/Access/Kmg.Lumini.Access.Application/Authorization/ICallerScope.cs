using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Where the caller stands in the organization tree, and which organizations that lets them
/// see. Every scoped query asks this rather than resolving the caller for itself. All of it
/// comes from one place: the caller's membership in the application the request is for.
/// </summary>
/// <remarks>
/// One resolver, resolved once per request, for two reasons. Every scoped handler looking
/// the caller up would be one round trip each for one answer. More importantly, a copy per
/// handler of "which organizations can this person see" would eventually stop agreeing, and
/// the copy that disagreed quietly would be the one deciding what somebody is shown.
/// </remarks>
internal interface ICallerScope
{
    /// <summary>
    /// What the caller effectively holds, unioned over the roles defined at their active
    /// organization or above it, and scoped at their membership's organization;
    /// <see cref="EffectivePermissions.None"/> with no application or no membership in it. The answer the gate decides with, asked here by the handlers
    /// that must refuse to hand out more than the caller has.
    /// </summary>
    Task<EffectivePermissions> PermissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The organization the caller stands in now: the one their session asks for while it is
    /// within their reach, otherwise their membership's in the application they entered.
    /// Decided here from the memberships as they are now, not trusted from the token: the
    /// claim is a request. <c>null</c> when the request names no application or the caller
    /// has no membership in it.
    /// </summary>
    Task<OrganizationId?> ActiveOrganizationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The ids of every organization within the caller's reach in the application they
    /// entered: the subtree of their membership there. What every scoped query filters on,
    /// so what a caller sees and what they reach are one set. Composable into a larger query
    /// rather than materialized, so the filtering happens in the database; empty with no
    /// application or no membership.
    /// </summary>
    Task<IQueryable<Guid>> ReachableOrganizationsAsync(CancellationToken cancellationToken = default);
}
