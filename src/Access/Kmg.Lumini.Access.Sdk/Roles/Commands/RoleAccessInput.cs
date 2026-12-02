using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.Access.Sdk.Roles.Commands;

/// <summary>
/// A requested access grant when creating or updating a role: an <see cref="Access"/>
/// level over the entity type identified by <see cref="EntityTypeAccessId"/>.
/// </summary>
public class RoleAccessInput
{
    public int EntityTypeAccessId { get; set; }

    public AccessType Access { get; set; }
}
