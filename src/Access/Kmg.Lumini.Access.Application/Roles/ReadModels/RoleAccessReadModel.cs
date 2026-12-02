using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.Access.Application.Roles.ReadModels;

/// <summary>
/// Read-side projection of a role's access grant. The entity-type name is not stored;
/// it is resolved from the hardcoded catalog by <see cref="EntityTypeAccessId"/> on the
/// read path.
/// </summary>
public sealed class RoleAccessReadModel
{
    public Guid RoleId { get; init; }

    public int EntityTypeAccessId { get; init; }

    public AccessType Access { get; init; }
}
