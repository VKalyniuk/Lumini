using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>
/// Refuses to let a caller hand out access they do not themselves hold.
/// </summary>
/// <remarks>
/// Applied in two places: creating a role with grants beyond the caller's own, and raising an
/// existing role's grants beyond them. Assigning a role is deliberately not guarded - an
/// assigner may hand out a role granting more than they hold, an escalation accepted
/// knowingly - so what this guard protects is the content of roles, not who holds them.
/// </remarks>
internal static class GrantGuard
{
    /// <remarks>
    /// Takes raw ids rather than resolved catalog entries so that a grant naming an entity
    /// type this build does not know reaches <see cref="EffectivePermissions.Covers"/> and is
    /// refused there. Resolving first and skipping what does not resolve would let exactly
    /// the grants nobody can evaluate through.
    /// </remarks>
    public static async Task EnsureCallerHolds(
        ICallerScope callerScope,
        IEnumerable<(int EntityTypeAccessId, Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType Access)> grants,
        CancellationToken cancellationToken)
    {
        var permissions = await callerScope.PermissionsAsync(cancellationToken);

        if (!permissions.Covers(grants))
        {
            // Names the rule, not which grant fell short: enumerating what the caller is
            // missing turns a refusal into a readout of somebody else's permissions.
            throw new ForbiddenException("A role cannot grant access the caller does not hold.");
        }
    }

    /// <summary>
    /// Resolves requested grants against the hardcoded catalog, throwing
    /// <see cref="NotFoundException"/> for an id it does not know.
    /// </summary>
    /// <remarks>
    /// Called before <see cref="EnsureCallerHolds"/> on purpose. An unknown entity type is
    /// bad input and the caller can fix it; the guard would answer "you may not", which is
    /// the wrong reason and nothing they can act on.
    /// </remarks>
    public static IReadOnlyList<(EntityTypeAccess EntityType, Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType Access)> Resolve(
        IEnumerable<RoleAccessInput> accesses) =>
        accesses
            .Select(access => (
                EntityType: EntityTypeAccess.FromId(access.EntityTypeAccessId)
                    ?? throw new NotFoundException($"Entity type access '{access.EntityTypeAccessId}' is not known."),
                Access: AccessTypeMap.ToDomain(access.Access)))
            .ToList();
}
