using Kmg.Lumini.BuildingBlocks.Application.Authorization;

namespace Kmg.Lumini.Notifications.Application.Authorization;

/// <summary>
/// Which organization a Notifications entity belongs to, for the gate: none, for every type.
/// </summary>
/// <remarks>
/// The gate asks this only for an <c>IScopedRequest</c>, and Notifications has none: every email
/// template request is an <c>IOrganizationScopedRequest</c> with no named target, so it acts in
/// the caller's active organization. A target this service cannot place resolves to
/// none, which nothing passes.
/// </remarks>
internal sealed class TargetOrganizations : ITargetOrganizations
{
    public Task<IReadOnlyCollection<Guid>> ResolveAsync(
        int entityTypeId,
        Guid targetId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Guid>>([]);
}
