using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Changes a user's first and last name; the pipeline commits the change. The address, the
/// password, the identities, the memberships and the roles are untouched.
/// </summary>
/// <remarks>
/// The gate admits the caller through any one of the user's memberships within reach, and
/// that is enough: renaming is as wide as reading the user. A name grants nothing, so unlike
/// a password it does not need every membership - the accepted cost is that a name shown in
/// another application can be changed from here. Two renames at once: the last write wins; a
/// name is not what <see cref="User.Version"/> guards.
/// </remarks>
internal sealed class Update(IUserRepository users) : ICommandHandler<UpdateUserCommand>
{
    public async Task Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.Id), cancellationToken)
            ?? throw new NotFoundException($"User '{request.Id}' was not found.");

        user.Rename(request.FirstName, request.LastName);
    }
}
