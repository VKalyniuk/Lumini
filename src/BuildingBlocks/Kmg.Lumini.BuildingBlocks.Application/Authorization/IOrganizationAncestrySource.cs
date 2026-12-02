namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Where an organization's ancestry comes from when the cache does not have it: the service
/// that owns the organization tree reads its closure table, any other service asks that one.
/// </summary>
public interface IOrganizationAncestrySource
{
    /// <summary>
    /// The organization and every organization above it, itself first; empty when the
    /// organization does not exist.
    /// </summary>
    Task<IReadOnlyList<Guid>> LoadAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
