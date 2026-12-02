namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// A request that acts on one identified thing. The authorizer resolves
/// <see cref="TargetId"/> to the organization it belongs to — using the entity type the
/// permission attribute already names — and refuses when the caller's subtree does not
/// reach it.
/// </summary>
/// <remarks>
/// A request without this is gated on access level alone. That is not a gap: such a request
/// acts on no particular thing, and confining which rows it returns is the query's own job.
/// </remarks>
public interface IScopedRequest
{
    Guid TargetId { get; }
}
