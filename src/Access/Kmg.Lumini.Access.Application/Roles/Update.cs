using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>
/// Renames a role and reconciles its access grants to exactly the supplied set:
/// requested entity types are granted (or their level updated) and any grant not in the
/// request is revoked. The pipeline commits the change.
/// </summary>
internal sealed class Update(IRoleRepository roles, ICallerScope callerScope) : ICommandHandler<UpdateRoleCommand>
{
    public async Task Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var id = new RoleId(request.Id);
        var role = await roles.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Role '{request.Id}' was not found.");

        var grants = GrantGuard.Resolve(request.Accesses);

        await GrantGuard.EnsureCallerHolds(
            callerScope,
            grants.Select(grant => (grant.EntityType.Id, grant.Access)),
            cancellationToken);

        role.Rename(request.Name);

        foreach (var (entityType, access) in grants)
        {
            role.GrantAccess(entityType, access);
        }

        var requested = grants.Select(grant => grant.EntityType.Id).ToHashSet();
        var toRevoke = role.Accesses
            .Where(grant => !requested.Contains(grant.EntityTypeAccessId))
            .Select(grant => grant.EntityTypeAccessId)
            .ToList();

        foreach (var entityTypeAccessId in toRevoke)
        {
            role.RevokeAccess(EntityTypeAccess.FromId(entityTypeAccessId)!);
        }
    }
}
