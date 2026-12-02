using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>Renames an existing organization; the pipeline commits the change.</summary>
internal sealed class Update(IOrganizationRepository organizations) : ICommandHandler<UpdateOrganizationCommand>
{
    public async Task Handle(UpdateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var id = new OrganizationId(request.Id);
        var organization = await organizations.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Organization '{request.Id}' was not found.");

        organization.Rename(request.Name);
    }
}
