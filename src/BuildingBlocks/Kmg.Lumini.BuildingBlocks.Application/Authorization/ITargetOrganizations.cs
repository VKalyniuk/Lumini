namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Which organizations a request's target belongs to. Only the service that owns the target
/// knows, so each service supplies its own; the gate takes it from there.
/// </summary>
public interface ITargetOrganizations
{
    /// <summary>
    /// The organization ids the target belongs to: one for most entity types, every
    /// membership's organization for a user, none when the target is unknown - which nothing
    /// passes, so a refusal never reveals whether the target exists.
    /// </summary>
    /// <param name="entityTypeId">The catalog id of the target's entity type.</param>
    /// <param name="targetId">The target's id.</param>
    Task<IReadOnlyCollection<Guid>> ResolveAsync(
        int entityTypeId,
        Guid targetId,
        CancellationToken cancellationToken = default);
}
