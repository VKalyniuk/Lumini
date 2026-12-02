using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Roles;

/// <summary>
/// <see cref="EffectivePermissions"/> worked out from <see cref="Role"/> aggregates, for the
/// write path, which loads roles rather than projecting their rows. The read path builds
/// the same type from raw grant pairs; both end in <see cref="EffectivePermissions.From"/>.
/// </summary>
public static class RolePermissions
{
    /// <summary>
    /// The effective permissions of somebody in <paramref name="scope"/> holding
    /// <paramref name="roles"/>. Where two roles grant the same entity type, the higher
    /// level wins.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="roles"/> is null.</exception>
    public static EffectivePermissions For(OrganizationId scope, IEnumerable<Role> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        return EffectivePermissions.From(scope.Value, roles.SelectMany(role => role.Accesses)
            .Select(access => (access.EntityTypeAccessId, access.Access)));
    }
}
