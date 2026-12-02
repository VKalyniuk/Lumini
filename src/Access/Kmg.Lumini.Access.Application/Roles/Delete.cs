using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>
/// Deletes a role (and, by cascade, its access grants). The built-in Quant Admin and LeadGen
/// Admin roles, recognised by their fixed ids, are rejected before anything else. A role somebody still holds
/// is rejected, because the database refuses to orphan the assignment.
/// </summary>
internal sealed class Delete(IRoleRepository roles, IUserRepository users) : ICommandHandler<DeleteRoleCommand>
{
    public async Task Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var id = new RoleId(request.Id);
        var role = await roles.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Role '{request.Id}' was not found.");

        if (id == Role.QuantAdminId)
        {
            throw new BusinessRuleException($"{role.Name} is built in and cannot be deleted.");
        }

        if (id == Role.LeadGenAdminId)
        {
            throw new BusinessRuleException($"{role.Name} is built in and cannot be deleted.");
        }

        // The user_roles foreign key restricts role deletes, so without this the delete
        // would reach the database and come back as a concurrency conflict - a 409 that
        // names the wrong reason, the same defect organizations had before their owned
        // applications were checked here.
        if (await users.AnyHoldingRoleAsync(id, cancellationToken))
        {
            throw new BusinessRuleException("A role assigned to a user cannot be deleted.");
        }

        role.MarkDeleted();
        roles.Remove(role);
    }
}
