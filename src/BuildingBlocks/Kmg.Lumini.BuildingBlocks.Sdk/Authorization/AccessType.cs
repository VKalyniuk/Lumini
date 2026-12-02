namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// The level of access a role is granted over an entity type. <see cref="Write"/> is a
/// superset of <see cref="Read"/>. The contract mirror of the domain access level;
/// serialized as its camelCase name (e.g. <c>"read"</c>, <c>"write"</c>).
/// </summary>
public enum AccessType
{
    Read = 1,

    Write = 2,
}
