using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// The caller's place in the organization tree, for Access's handlers: their membership in
/// the application the request is for, which is where their rights apply and the root of
/// everything they reach and see.
/// </summary>
/// <remarks>
/// Who the caller is and what they hold come from the cached <see cref="UserContext"/>, through
/// the same <see cref="ICallerContext"/> the gate decides with, so a handler and the gate can
/// never disagree about either. Only reach stays a query here, composed into the handler's own.
/// </remarks>
internal sealed class CallerScope(ICallerContext callerContext, IUserContextProvider userContext, IReadDb db)
    : ICallerScope
{
    public Task<EffectivePermissions> PermissionsAsync(CancellationToken cancellationToken = default) =>
        callerContext.PermissionsAsync(cancellationToken);

    public async Task<OrganizationId?> ActiveOrganizationAsync(CancellationToken cancellationToken = default) =>
        await callerContext.ActiveOrganizationAsync(cancellationToken) is { } active
            ? new OrganizationId(active)
            : null;

    public async Task<IQueryable<Guid>> ReachableOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        var context = await userContext.GetAsync(cancellationToken);
        List<Guid> memberOf = context.MembershipOrganizationId is { } membership ? [membership] : [];

        return db.OrganizationClosures
            .Where(closure => memberOf.Contains(closure.AncestorId))
            .Select(closure => closure.DescendantId)
            .Distinct();
    }
}
