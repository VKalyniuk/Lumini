using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>
/// Creates an organization under an existing parent: the one the request names, or the
/// caller's active organization when it names none. The handler loads the parent (with its
/// closure ancestors), derives the child from it, and only stages the child; the command
/// pipeline commits the unit of work — and dispatches the domain event — once the handler
/// returns.
/// </summary>
internal sealed class Create(IOrganizationRepository organizations, ICallerScope callerScope)
    : ICommandHandler<CreateOrganizationCommand, Guid>
{
    public async Task<Guid> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        // The same per-request scope the gate resolved null from, so both mean one organization.
        var parentId = request.ParentId is { } named
            ? new OrganizationId(named)
            : await callerScope.ActiveOrganizationAsync(cancellationToken)
                ?? throw new ForbiddenException("The caller has no membership in this application.");

        var parent = await organizations.GetByIdAsync(parentId, cancellationToken)
            ?? throw new NotFoundException($"Parent organization '{parentId.Value}' was not found.");

        var organization = Organization.CreateChild(parent, request.Name);
        await organizations.AddAsync(organization, cancellationToken);

        return organization.Id.Value;
    }
}
