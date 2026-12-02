using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Makes a user a member of an organization in an application. The gate has checked the
/// caller reaches the user; the rest is decided here, in order: the application must exist,
/// the organization must be visible to the caller, and the aggregate decides the rest: a
/// second membership in the application first, then the application's organization.
/// </summary>
internal sealed class AddMembership(
    IUserRepository users,
    IApplicationRepository applications,
    IOrganizationRepository organizations,
    ICallerScope callerScope,
    TimeProvider clock) : ICommandHandler<AddUserMembershipCommand>
{
    public async Task Handle(AddUserMembershipCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        // Existence only: the Platform lives in the root, so requiring the application to be
        // visible would leave only root administrators able to add a Platform membership.
        var application = await applications.GetByIdAsync(new ApplicationId(request.ApplicationId), cancellationToken)
            ?? throw new NotFoundException($"Application '{request.ApplicationId}' was not found.");

        var organization = await MemberOrganization.VisibleAsync(
            callerScope,
            organizations,
            request.OrganizationId,
            cancellationToken);

        user.AddMembership(
            application,
            organization.Id,
            organization.Ancestors.Select(path => path.AncestorId).ToList(),
            clock.GetUtcNow());
    }
}
