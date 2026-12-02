using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Assigns a role on a user's membership in an application. The gate has checked the caller
/// may write the role, which keeps it at or below the caller's own membership; this handler
/// checks the membership: it must exist and lie within the caller's reach, answered
/// not-found either way. The aggregate then decides whether the role lies on the
/// membership's line.
/// </summary>
/// <remarks>
/// Deliberately not guarded by <see cref="GrantGuard"/>: a caller may assign a role granting
/// more than they hold themselves. That escalation was accepted knowingly; the guard still
/// stands where roles are created and their grants changed.
/// </remarks>
internal sealed class AssignRole(
    IUserRepository users,
    IRoleRepository roles,
    IOrganizationRepository organizations,
    ICallerScope callerScope)
    : ICommandHandler<AssignRoleToUserCommand>
{
    public async Task Handle(AssignRoleToUserCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        var role = await roles.GetByIdAsync(new RoleId(request.RoleId), cancellationToken)
            ?? throw new NotFoundException($"Role '{request.RoleId}' was not found.");

        var applicationId = new ApplicationId(request.ApplicationId);
        var membership = await RoleMembership.ReachedAsync(user, applicationId, callerScope, cancellationToken);

        user.AssignRole(
            applicationId,
            role,
            await AncestryOf(role.OrganizationId, cancellationToken),
            await AncestryOf(membership.OrganizationId, cancellationToken));
    }

    private async Task<IReadOnlyCollection<OrganizationId>> AncestryOf(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        var organization = await organizations.GetByIdAsync(organizationId, cancellationToken)
            ?? throw new NotFoundException($"Organization '{organizationId.Value}' was not found.");

        return organization.Ancestors.Select(path => path.AncestorId).ToList();
    }
}
