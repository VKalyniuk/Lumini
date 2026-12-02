using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;

namespace Kmg.Lumini.Access.Application.ActiveOrganizations;

/// <summary>
/// Remembers the organization the caller switched to, so their next sign-in starts there.
/// Where the current session stands is the BFF's to move, once this has been accepted.
/// </summary>
/// <remarks>
/// Reach is checked here, and refused as not-found, before the aggregate is asked: an
/// organization outside reach is answered exactly like one that does not exist, the rule a
/// by-id read outside the subtree follows. The aggregate's own refusal is the backstop, never
/// the answer.
/// </remarks>
internal sealed class SetActiveOrganization(
    ICallerIdentity callerIdentity,
    CallerCredential callerCredential,
    IUserRepository users,
    IReadDb db) : ICommandHandler<SetActiveOrganizationCommand>
{
    public async Task Handle(SetActiveOrganizationCommand request, CancellationToken cancellationToken)
    {
        var caller = callerIdentity.Current
            ?? throw new NotAuthenticatedException("The request carries no identity.");

        var applicationId = caller.ApplicationId
            ?? throw new ForbiddenException("Switching organization requires the application it is for.");

        var userId = await callerCredential.IdAsync(cancellationToken);
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId.Value}' was not found.");

        var ancestry = await db.OrganizationClosures
            .Where(closure => closure.DescendantId == request.OrganizationId)
            .Select(closure => closure.AncestorId)
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        var path = ancestry.Items.Select(id => new OrganizationId(id)).ToList();
        var target = new OrganizationId(request.OrganizationId);

        if (!path.Contains(target) || !user.Reaches(new ApplicationId(applicationId), path))
        {
            throw new NotFoundException($"Organization '{request.OrganizationId}' was not found.");
        }

        user.ActivateOrganization(new ApplicationId(applicationId), target, path);
    }
}
