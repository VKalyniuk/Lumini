using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Builds the caller's <see cref="UserContext"/> from Access's own tables, which is what the
/// cache holds between requests: who the identity is, their membership in the application the
/// request is for, and the grants of the roles they hold there, each with the organization its
/// role was defined in. Every role is kept: which of them count depends on where the caller
/// stands, decided per request from that organization, never cached.
/// </summary>
internal sealed class UserContextSource(IReadDb db) : IUserContextSource
{
    public async Task<UserContext?> LoadAsync(
        Guid? applicationId,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default)
    {
        var identities = db.UserIdentities
            .Where(identity => identity.Issuer == issuer && identity.Subject == subject);

        var users = await db.Users
            .Where(user => identities.Any(identity => identity.UserId == user.Id))
            .Select(user => user.Id)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (users.Items.Count == 0)
        {
            return null;
        }

        var userId = users.Items[0];

        // Only the application this request is for: a membership elsewhere reaches nothing here.
        if (applicationId is not { } application)
        {
            return new UserContext(userId, null, null, []);
        }

        var memberships = await db.UserMemberships
            .Where(membership => membership.UserId == userId && membership.ApplicationId == application)
            .Select(membership => membership.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        // No membership in the application: nowhere to stand, so nothing to hold.
        if (memberships.Items.Count == 0)
        {
            return new UserContext(userId, application, null, []);
        }

        // Only the roles on the membership of this application: a role assigned in another
        // application counts for nothing here.
        var assigned = db.UserRoles.Where(assignment =>
            assignment.UserId == userId && assignment.ApplicationId == application);

        var grants = await db.RoleAccesses
            .Where(access => assigned.Any(assignment => assignment.RoleId == access.RoleId))
            .Join(
                db.Roles,
                access => access.RoleId,
                role => role.Id,
                (access, role) => new { access.EntityTypeAccessId, access.Access, role.OrganizationId })
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        // A grant for an entity type this build does not know is dropped here, before anything
        // holds it: it cannot be checked, so it cannot be honoured. EffectivePermissions knows no
        // catalog, so the filtering is the loader's job.
        return new UserContext(
            userId,
            application,
            memberships.Items[0],
            grants.Items
                .Where(grant => EntityTypeAccess.FromId(grant.EntityTypeAccessId) is not null)
                .Select(grant => new Grant(
                    grant.EntityTypeAccessId,
                    AccessTypeMap.ToDomain(grant.Access),
                    grant.OrganizationId))
                .ToList());
    }
}
