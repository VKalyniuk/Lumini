using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.Access.Domain.Roles;

/// <summary>
/// A single grant on a <see cref="Role"/>: it records that the role is allowed the
/// given <see cref="Access"/> level over the entity type identified by
/// <see cref="EntityTypeAccessId"/> (a value from the hardcoded
/// <see cref="EntityTypeAccess"/> catalog). A role owns its grants; the pair
/// (<see cref="RoleId"/>, <see cref="EntityTypeAccessId"/>) is unique, so a role has
/// at most one grant per entity type.
/// </summary>
public sealed class RoleAccess
{
    public RoleId RoleId { get; private set; }

    /// <summary>The id of the granted <see cref="EntityTypeAccess"/> from the hardcoded catalog.</summary>
    public int EntityTypeAccessId { get; private set; }

    public AccessType Access { get; private set; }

    private RoleAccess(RoleId roleId, int entityTypeAccessId, AccessType access)
    {
        RoleId = roleId;
        EntityTypeAccessId = entityTypeAccessId;
        Access = access;
    }

    // Required by EF Core to materialize the row before setting its state.
    private RoleAccess()
    {
    }

    internal static RoleAccess Grant(RoleId roleId, EntityTypeAccess entityType, AccessType access) =>
        new(roleId, entityType.Id, access);

    internal void ChangeAccess(AccessType access) => Access = access;
}
