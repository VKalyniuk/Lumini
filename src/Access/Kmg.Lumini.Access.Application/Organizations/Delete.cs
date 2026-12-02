using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>
/// Deletes an organization. The root and the built-in Quant and LeadGen Platforms, recognised
/// by their fixed ids, cannot be deleted, a node with descendants is rejected so the closure table
/// never leaves orphaned subtrees, and a node that still owns applications or has members
/// is rejected because the database refuses to orphan them.
/// </summary>
internal sealed class Delete(IOrganizationRepository organizations, IApplicationRepository applications, IReadDb db)
    : ICommandHandler<DeleteOrganizationCommand>
{
    public async Task Handle(DeleteOrganizationCommand request, CancellationToken cancellationToken)
    {
        var id = new OrganizationId(request.Id);
        var organization = await organizations.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Organization '{request.Id}' was not found.");

        if (organization.IsRoot)
        {
            throw new BusinessRuleException("The root organization cannot be deleted.");
        }

        if (id == Organization.QuantPlatformId)
        {
            throw new BusinessRuleException($"{organization.Name} is built in and cannot be deleted.");
        }

        if (id == Organization.LeadGenPlatformId)
        {
            throw new BusinessRuleException($"{organization.Name} is built in and cannot be deleted.");
        }

        if (await organizations.HasDescendantsAsync(id, cancellationToken))
        {
            throw new BusinessRuleException("An organization with child organizations cannot be deleted.");
        }

        // The applications foreign key restricts organization deletes, so without this
        // the delete would reach the database and come back as a concurrency conflict -
        // a 409 that names the wrong reason and tells the caller to retry what never works.
        if (await applications.ExistsForOrganizationAsync(id, cancellationToken))
        {
            throw new BusinessRuleException("An organization with applications cannot be deleted.");
        }

        // Same reason, one table over: memberships restrict organization deletes. A remembered
        // last organization is not a membership and cascades away instead.
        if (await db.UserMemberships.Where(membership => membership.OrganizationId == request.Id).AnyAsync(cancellationToken))
        {
            throw new BusinessRuleException("An organization with members cannot be deleted.");
        }

        organization.MarkDeleted();
        organizations.Remove(organization);
    }
}
