using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Where the caller stands and what they hold, for the request at hand, built from the cached
/// <see cref="UserContext"/> and ancestries. What the gate decides with, in every service.
/// </summary>
public interface ICallerContext
{
    /// <summary>
    /// The organization the caller stands in now: the one their session asks for while it is
    /// within their reach, otherwise their membership's in the application they entered.
    /// <c>null</c> when the request names no application or the caller has no membership in it.
    /// </summary>
    Task<Guid?> ActiveOrganizationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// What the caller effectively holds: the grants of the roles defined at their active
    /// organization or above it, scoped at their membership's organization;
    /// <see cref="EffectivePermissions.None"/> with no application or no membership in it.
    /// </summary>
    Task<EffectivePermissions> PermissionsAsync(CancellationToken cancellationToken = default);
}
