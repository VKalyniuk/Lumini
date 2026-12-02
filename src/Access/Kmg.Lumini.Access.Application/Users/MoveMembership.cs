using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Moves a user's membership in an application to another organization. Answers in this
/// order: an unknown application, no membership there, a membership outside the caller's
/// reach, and a target outside it are all not-found; moving to the organization already held
/// is a no-op; a target outside the application's organization is a business-rule failure;
/// and the two role checks below are forbidden.
/// </summary>
/// <remarks>
/// <para>
/// A move that keeps roles changes where those roles apply - moving somebody up widens every
/// role they keep - which is the power to hand roles out. So it needs <c>Role</c>
/// <c>Write</c> over the target, the right assigning a role needs.
/// </para>
/// <para>
/// That alone is not enough for a role from above the caller: moving its holder up or
/// sideways would carry it over organizations the caller could never have assigned it on, nor
/// created it in. So a move whose target is not at or below the current organization is
/// refused while it would keep such a role. Moving down only narrows where it applies.
/// </para>
/// </remarks>
internal sealed class MoveMembership(
    IUserRepository users,
    IApplicationRepository applications,
    IOrganizationRepository organizations,
    IRoleRepository roles,
    ICallerScope callerScope) : ICommandHandler<MoveUserMembershipCommand>
{
    public async Task Handle(MoveUserMembershipCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        var applicationId = new ApplicationId(request.ApplicationId);
        var application = await applications.GetByIdAsync(applicationId, cancellationToken)
            ?? throw new NotFoundException($"Application '{request.ApplicationId}' was not found.");

        var membership = await RoleMembership.ReachedAsync(user, applicationId, callerScope, cancellationToken);
        var current = membership.OrganizationId;

        var target = await MemberOrganization.VisibleAsync(callerScope, organizations, request.OrganizationId, cancellationToken);
        var targetAncestry = Path(target);

        if (target.Id == current)
        {
            return;
        }

        if (!targetAncestry.Contains(application.OrganizationId))
        {
            throw new BusinessRuleException(
                "A membership must be in an organization at or below the application's own organization.");
        }

        var held = new Dictionary<RoleId, (OrganizationId Organization, IReadOnlyCollection<OrganizationId> Ancestry)>();
        foreach (var assignment in user.Roles.Where(assignment => assignment.ApplicationId == applicationId))
        {
            var role = await roles.GetByIdAsync(assignment.RoleId, cancellationToken)
                ?? throw new NotFoundException($"Role '{assignment.RoleId.Value}' was not found.");
            var organization = await organizations.GetByIdAsync(role.OrganizationId, cancellationToken)
                ?? throw new NotFoundException($"Organization '{role.OrganizationId.Value}' was not found.");

            held[assignment.RoleId] = (role.OrganizationId, Path(organization));
        }

        var heldRoleAncestries = held.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Ancestry);
        var kept = User.RolesKeptOnMove(targetAncestry, heldRoleAncestries);

        if (kept.Count > 0)
        {
            var permissions = await callerScope.PermissionsAsync(cancellationToken);
            if (!permissions.Allows(
                    EntityTypeAccess.Role.Id,
                    AccessType.Write,
                    targetAncestry.Select(organization => organization.Value).ToList()))
            {
                throw new ForbiddenException("Moving a membership that keeps roles requires Write access over Role.");
            }

            var downward = targetAncestry.Contains(current);
            if (!downward && await KeepsARoleFromOutsideReachAsync(kept, held, cancellationToken))
            {
                throw new ForbiddenException(
                    "A membership keeping a role from above the caller can only be moved down.");
            }
        }

        user.MoveMembership(application, target.Id, targetAncestry, heldRoleAncestries);
    }

    private async Task<bool> KeepsARoleFromOutsideReachAsync(
        IReadOnlyCollection<RoleId> kept,
        Dictionary<RoleId, (OrganizationId Organization, IReadOnlyCollection<OrganizationId> Ancestry)> held,
        CancellationToken cancellationToken)
    {
        var reachable = await callerScope.ReachableOrganizationsAsync(cancellationToken);

        foreach (var roleId in kept)
        {
            var organizationId = held[roleId].Organization.Value;
            if (!await reachable.Where(id => id == organizationId).AnyAsync(cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyCollection<OrganizationId> Path(Organization organization) =>
        organization.Ancestors.Select(path => path.AncestorId).ToList();
}
