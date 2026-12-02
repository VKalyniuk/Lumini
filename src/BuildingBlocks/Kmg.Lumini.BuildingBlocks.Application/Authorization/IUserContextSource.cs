namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Where a <see cref="UserContext"/> comes from when the cache does not have it: the service
/// that owns users, memberships and roles reads its tables, any other service asks that one.
/// </summary>
public interface IUserContextSource
{
    /// <summary>
    /// The context of the user <paramref name="issuer"/>/<paramref name="subject"/> maps to, in
    /// <paramref name="applicationId"/>; <c>null</c> when the identity maps to no user.
    /// </summary>
    /// <remarks>
    /// Grants for an entity type the source does not know are dropped here, before anything
    /// holds them: <see cref="Domain.Authorization.EffectivePermissions"/> knows no catalog.
    /// </remarks>
    Task<UserContext?> LoadAsync(
        Guid? applicationId,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default);
}
