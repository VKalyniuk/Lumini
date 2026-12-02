using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Resolves the calling identity to the user it belongs to, with their roles and the union
/// of those roles' grants.
/// </summary>
/// <remarks>
/// The caller is resolved by looking up (issuer, subject) in <c>user_identities</c> rather
/// than by a column on the user, which is what lets one person sign in through more than
/// one provider and arrive as the same user.
///
/// Where the caller stands is asked of <see cref="ICallerScope"/>, not worked out here: what
/// the client is told has to be what the gate uses. The scope is asked only once this lookup
/// has found the user, so an identity with no user stays a not-found rather than becoming the
/// scope's refusal.
/// </remarks>
internal sealed class GetCurrent(ICallerIdentity callerIdentity, IReadDb db, ICallerScope callerScope)
    : IQueryHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<CurrentUserDto> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var caller = callerIdentity.Current
            ?? throw new NotAuthenticatedException("The request carries no identity.");

        var identities = db.UserIdentities
            .Where(identity => identity.Issuer == caller.Issuer && identity.Subject == caller.Subject);

        var users = await db.Users
            .Where(user => identities.Any(identity => identity.UserId == user.Id))
            .Select(user => new UserProjection(user.Id, user.FirstName, user.LastName, user.Email))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var found = users.Items.FirstOrDefault()
            ?? throw new NotFoundException(
                $"Identity '{caller.Subject}' from '{caller.Issuer}' is authenticated but belongs to no user.");

        // The roles on the membership of the application entered; with none entered, there is
        // nowhere the roles would apply.
        var enteredApplication = caller.ApplicationId;
        var assigned = db.UserRoles.Where(assignment =>
            assignment.UserId == found.Id && assignment.ApplicationId == enteredApplication);

        var rolePage = await db.Roles
            .Where(role => assigned.Any(assignment => assignment.RoleId == role.Id))
            .Select(role => new Roles.Get.RoleProjection(
                role.Id,
                role.OrganizationId,
                role.Name,
                db.RoleAccesses
                    .Where(access => access.RoleId == role.Id)
                    .Select(access => new Roles.Get.AccessProjection(access.EntityTypeAccessId, access.Access))
                    .ToList()))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        var roles = rolePage.Items.Select(Roles.Get.ToDto).ToList();

        // What the gate holds, not a second computation of it: one answer decides both what a
        // caller is told they may do and what they are actually allowed to do. Two would
        // eventually disagree.
        var effective = await callerScope.PermissionsAsync(cancellationToken);

        // Every held id is a known one: the scope dropped the unknown before holding them.
        var effectiveAccesses = effective.Grants
            .Select(grant => new RoleAccessDto(
                grant.Key,
                EntityTypeAccess.FromId(grant.Key)!.Name,
                AccessTypeMap.ToContract(grant.Value)))
            .OrderBy(access => access.EntityTypeAccessId)
            .ToList();

        var active = await callerScope.ActiveOrganizationAsync(cancellationToken);

        IReadOnlyList<UserMembershipDto> memberships = [];
        if (caller.ApplicationId is { } applicationId)
        {
            var page = await db.UserMemberships
                .Where(membership => membership.UserId == found.Id && membership.ApplicationId == applicationId)
                .Join(
                    db.Organizations,
                    membership => membership.OrganizationId,
                    organization => organization.Id,
                    (membership, organization) => new { membership, OrganizationName = organization.Name })
                .Join(
                    db.Applications,
                    joined => joined.membership.ApplicationId,
                    application => application.Id,
                    (joined, application) => new { joined.membership, joined.OrganizationName, ApplicationName = application.Name })
                .OrderBy(joined => joined.OrganizationName)
                .Select(joined => new UserMembershipDto(
                    joined.membership.ApplicationId,
                    joined.ApplicationName,
                    joined.membership.OrganizationId,
                    joined.OrganizationName))
                .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

            memberships = page.Items;
        }

        // Named from the organization the scope resolved, so the name shown is always the one
        // the gate stands the caller in.
        string? activeName = null;
        if (active?.Value is { } activeId)
        {
            var names = await db.Organizations
                .Where(organization => organization.Id == activeId)
                .Select(organization => organization.Name)
                .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

            activeName = names.Items.FirstOrDefault();
        }

        return new CurrentUserDto(
            found.Id,
            found.FirstName,
            found.LastName,
            found.Email,
            roles,
            effectiveAccesses,
            active?.Value,
            activeName,
            memberships);
    }

    private sealed record UserProjection(Guid Id, string FirstName, string? LastName, string Email);
}
