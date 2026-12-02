using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Takes a role off a user's membership in an application. The membership must exist and lie
/// within the caller's reach; the role itself is not loaded, because removing needs no check
/// against it. Removing a role the membership does not hold is a no-op.
/// </summary>
internal sealed class RemoveRole(IUserRepository users, ICallerScope callerScope)
    : ICommandHandler<RemoveRoleFromUserCommand>
{
    public async Task Handle(RemoveRoleFromUserCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        var applicationId = new ApplicationId(request.ApplicationId);
        await RoleMembership.ReachedAsync(user, applicationId, callerScope, cancellationToken);

        user.RemoveRole(applicationId, new RoleId(request.RoleId));
    }
}
