
namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// The permission a request needs: an <see cref="AccessType"/> over an
/// <see cref="EntityType"/>. Declared on the contract rather than the route, so the same
/// rule governs every caller of the handler and a client can read it to hide what a user
/// may not do.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class RequiresPermissionAttribute(EntityType entityType, AccessType access) : Attribute
{
    public EntityType EntityType { get; } = entityType;

    public AccessType Access { get; } = access;
}
