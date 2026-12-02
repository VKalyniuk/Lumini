using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Application.Database;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Which organizations an Access entity belongs to, for the gate. One query each; only the
/// ancestry of the answer is cached.
/// </summary>
internal sealed class TargetOrganizations(IReadDb db) : ITargetOrganizations
{
    public async Task<IReadOnlyCollection<Guid>> ResolveAsync(
        int entityTypeId,
        Guid targetId,
        CancellationToken cancellationToken = default) =>
        (EntityType)entityTypeId switch
        {
            // Unchecked, as before: an organization that does not exist is refused because its
            // ancestry is empty, not because it resolves to nothing.
            EntityType.Organization => [targetId],
            EntityType.Role => await OwnerOf(
                db.Roles.Where(role => role.Id == targetId).Select(role => role.OrganizationId),
                cancellationToken),
            EntityType.Application => await OwnerOf(
                db.Applications.Where(application => application.Id == targetId).Select(application => application.OrganizationId),
                cancellationToken),
            EntityType.User => await MembershipOrganizationsOf(targetId, cancellationToken),
            _ => []
        };

    /// <summary>
    /// Every organization the user holds a membership in, in any application: that is what lets
    /// an administrator here manage somebody who is only a member elsewhere. Passing through one
    /// membership opens only that membership - the handlers that touch a particular one check
    /// it again. An unknown user, or one with no membership, yields none.
    /// </summary>
    private async Task<IReadOnlyCollection<Guid>> MembershipOrganizationsOf(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var memberships = await db.UserMemberships
            .Where(membership => membership.UserId == userId)
            .Select(membership => membership.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return memberships.Items.Distinct().ToList();
    }

    private static async Task<IReadOnlyCollection<Guid>> OwnerOf(IQueryable<Guid> query, CancellationToken cancellationToken)
    {
        var page = await query.ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.Count == 0 ? [] : [page.Items[0]];
    }
}
