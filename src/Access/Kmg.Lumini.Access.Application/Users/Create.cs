using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Registers a new user with their first identity, as a member of the caller's application
/// at the requested organization, or at the caller's active organization when the request
/// names none - so a user created from the Platform can sign in to the Platform. The
/// organization must lie within the caller's reach, which the gate checks before this runs.
/// The user is given no roles. The handler only stages the aggregate; the command pipeline
/// commits the unit of work (and dispatches the domain events) once the handler returns.
/// </summary>
/// <remarks>
/// The identity and email guards stand in front of unique indexes. Reaching either at commit
/// is a lost race, answered with the generic 409 "reload and try again" (spec 028), which
/// does not say what was taken. Checked first, they are a 409 that names the problem. The 404 for an unknown organization cannot be reached through the
/// gate, which refuses one first; it stays as a guard.
/// </remarks>
internal sealed class Create(
    IUserRepository users,
    IOrganizationRepository organizations,
    IApplicationRepository applications,
    ICallerIdentity callerIdentity,
    ICallerScope callerScope,
    IReadDb db,
    TimeProvider clock)
    : ICommandHandler<CreateUserCommand, Guid>
{
    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var placement = await Registration.PlaceAsync(
            request.OrganizationId, callerIdentity, callerScope, applications, organizations, cancellationToken);

        // Build the aggregate first so the identity is normalized by the domain, then check
        // that normalized pair. Checking the raw request instead would let "  alice  " past
        // a lookup for "alice" and straight into the unique index. The first membership is
        // made through the aggregate too, so an organization outside the application's own
        // is refused here exactly as it is when an administrator adds a membership.
        var user = User.Register(
            placement.Application,
            placement.OrganizationId,
            placement.Ancestry,
            request.FirstName,
            request.LastName,
            request.Email,
            request.Issuer,
            request.Subject,
            clock.GetUtcNow());
        var identity = user.Identities.Single();

        var alreadyRegistered = await db.UserIdentities
            .Where(held => held.Issuer == identity.Issuer && held.Subject == identity.Subject)
            .AnyAsync(cancellationToken);

        if (alreadyRegistered)
        {
            throw new BusinessRuleException(
                $"Identity '{identity.Subject}' from '{identity.Issuer}' is already registered to a user.");
        }

        await Registration.EnsureEmailIsFreeAsync(db, user, cancellationToken);

        await users.AddAsync(user, cancellationToken);

        return user.Id.Value;
    }
}
