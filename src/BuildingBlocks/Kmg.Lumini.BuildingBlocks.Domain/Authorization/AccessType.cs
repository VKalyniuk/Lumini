namespace Kmg.Lumini.BuildingBlocks.Domain.Authorization;

/// <summary>
/// The level of access a role grants over an entity type. The levels form a ladder:
/// <see cref="Write"/> is a superset of <see cref="Read"/> (a role that may write may also
/// read), so a role holds at most one access level per entity type.
/// </summary>
public enum AccessType
{
    /// <summary>May read entities of the granted type.</summary>
    Read = 1,

    /// <summary>May read and modify entities of the granted type. Implies <see cref="Read"/>.</summary>
    Write = 2,
}
