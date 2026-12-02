using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Commands;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>
/// Deletes an application. The built-in Quant and LeadGen applications, recognised by their
/// fixed ids, are rejected before anything else. One that anybody is a member of is rejected: memberships restrict
/// application deletes, and reaching that constraint would come back as a concurrency
/// conflict - a 409 that names the wrong reason.
/// </summary>
internal sealed class Delete(IApplicationRepository applications, IReadDb db) : ICommandHandler<DeleteApplicationCommand>
{
    public async Task Handle(DeleteApplicationCommand request, CancellationToken cancellationToken)
    {
        var id = new ApplicationId(request.Id);
        var application = await applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Application '{request.Id}' was not found.");

        if (id == Kmg.Lumini.Access.Domain.Applications.Application.QuantApplicationId)
        {
            throw new BusinessRuleException($"{application.Name} is built in and cannot be deleted.");
        }

        if (id == Kmg.Lumini.Access.Domain.Applications.Application.LeadGenApplicationId)
        {
            throw new BusinessRuleException($"{application.Name} is built in and cannot be deleted.");
        }

        if (await db.UserMemberships.Where(membership => membership.ApplicationId == request.Id).AnyAsync(cancellationToken))
        {
            throw new BusinessRuleException("An application with members cannot be deleted.");
        }

        application.MarkDeleted();
        applications.Remove(application);
    }
}
