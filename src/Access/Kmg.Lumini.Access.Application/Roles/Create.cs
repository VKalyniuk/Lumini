using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>
/// Creates a role inside an organization with an initial set of access grants: the
/// organization the request names, or the caller's active organization when it names none.
/// A role can only be created within an organization, so the handler verifies the owning
/// organization exists (and every requested entity type is known) before staging the
/// aggregate.
/// </summary>
internal sealed class Create(IRoleRepository roles, IOrganizationRepository organizations, ICallerScope callerScope)
    : ICommandHandler<CreateRoleCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        // The same per-request scope the gate resolved null from, so both mean one organization.
        var organizationId = request.OrganizationId is { } named
            ? new OrganizationId(named)
            : await callerScope.ActiveOrganizationAsync(cancellationToken)
                ?? throw new ForbiddenException("The caller has no membership in this application.");

        var organization = await organizations.GetByIdAsync(organizationId, cancellationToken)
            ?? throw new NotFoundException($"Organization '{organizationId.Value}' was not found.");

        // Resolve the catalog before the grant guard. An unknown entity type is bad input
        // and deserves to be told so; running the guard first would answer "you may not",
        // which is both the wrong reason and unactionable.
        var requested = GrantGuard.Resolve(request.Accesses);

        await GrantGuard.EnsureCallerHolds(
            callerScope,
            requested.Select(grant => (grant.EntityType.Id, grant.Access)),
            cancellationToken);

        var role = Role.Create(organization.Id, request.Name);

        foreach (var (entityType, access) in requested)
        {
            role.GrantAccess(entityType, access);
        }

        await roles.AddAsync(role, cancellationToken);

        return role.Id.Value;
    }
}
