namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// An organization's ancestry - itself and everything above it - for the gate and for
/// resolving the active organization: from the cache, or from the service's
/// <see cref="IOrganizationAncestrySource"/> and then cached.
/// </summary>
public interface IOrganizationAncestry
{
    /// <summary>
    /// The organization and every organization above it; empty when it does not exist, which
    /// no scope reaches.
    /// </summary>
    Task<IReadOnlyList<Guid>> AncestryOfAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
