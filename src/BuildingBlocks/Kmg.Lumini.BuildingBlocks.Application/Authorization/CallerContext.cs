using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// <see cref="ICallerContext"/> over the cached user context. The active organization is not
/// part of what is cached: the session's <c>org</c> claim is a request, decided here on every
/// request against the membership as it is now.
/// </summary>
public sealed class CallerContext(
    ICallerIdentity callerIdentity,
    IUserContextProvider userContext,
    IOrganizationAncestry ancestry) : ICallerContext
{
    private Task<Guid?>? _activeOrganization;
    private Task<EffectivePermissions>? _permissions;

    public Task<Guid?> ActiveOrganizationAsync(CancellationToken cancellationToken = default) =>
        _activeOrganization ??= ResolveActiveOrganizationAsync(cancellationToken);

    public Task<EffectivePermissions> PermissionsAsync(CancellationToken cancellationToken = default) =>
        _permissions ??= ResolvePermissionsAsync(cancellationToken);

    private async Task<Guid?> ResolveActiveOrganizationAsync(CancellationToken cancellationToken)
    {
        var context = await userContext.GetAsync(cancellationToken);
        if (context.ApplicationId is null || context.MembershipOrganizationId is not { } membership)
        {
            return null;
        }

        var requested = callerIdentity.Current?.ActiveOrganizationId;
        var requestedAncestry = requested is { } asked
            ? await ancestry.AncestryOfAsync(asked, cancellationToken)
            : [];

        return ActiveOrganization.Resolve(membership, requested, requestedAncestry);
    }

    // Which roles count is decided by where the caller stands now, so the active organization
    // comes first; with nowhere to stand, nothing counts.
    private async Task<EffectivePermissions> ResolvePermissionsAsync(CancellationToken cancellationToken)
    {
        if (await ActiveOrganizationAsync(cancellationToken) is not { } active)
        {
            return EffectivePermissions.None;
        }

        var context = await userContext.GetAsync(cancellationToken);
        var activeAncestry = await ancestry.AncestryOfAsync(active, cancellationToken);

        return context.Permissions(activeAncestry);
    }
}
