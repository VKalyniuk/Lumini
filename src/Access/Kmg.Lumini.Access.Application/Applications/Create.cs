using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Commands;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>
/// Creates an application of a hardcoded type inside an organization: the one the request
/// names, or the caller's active organization when it names none. An application can only
/// be created within an organization, so the handler verifies the owning organization exists
/// (and the type is known) before staging the aggregate. A single-instance type has exactly
/// its seeded application, so creating another one is refused before anything else is resolved.
/// </summary>
internal sealed class Create(
    IApplicationRepository applications,
    IOrganizationRepository organizations,
    ICallerScope callerScope)
    : ICommandHandler<CreateApplicationCommand, Guid>
{
    public async Task<Guid> Handle(CreateApplicationCommand request, CancellationToken cancellationToken)
    {
        var type = ApplicationType.FromId(request.TypeId)
            ?? throw new NotFoundException($"Application type '{request.TypeId}' is not a known type.");

        if (type.IsSingleInstance)
        {
            throw new BusinessRuleException($"{type.Name} is a built-in application; another one cannot be created.");
        }

        // The same per-request scope the gate resolved null from, so both mean one organization.
        var organizationId = request.OrganizationId is { } named
            ? new OrganizationId(named)
            : await callerScope.ActiveOrganizationAsync(cancellationToken)
                ?? throw new ForbiddenException("The caller has no membership in this application.");

        var organization = await organizations.GetByIdAsync(organizationId, cancellationToken)
            ?? throw new NotFoundException($"Organization '{organizationId.Value}' was not found.");

        var application = Kmg.Lumini.Access.Domain.Applications.Application.Create(
            organization.Id, type, request.Name, request.Settings);
        await applications.AddAsync(application, cancellationToken);

        return application.Id.Value;
    }
}
