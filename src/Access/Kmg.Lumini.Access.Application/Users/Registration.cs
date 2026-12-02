using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// What every way of registering a user decides the same way: where the first membership is,
/// and whether the address is free. One copy, so a user created with an identity and one
/// created with a password cannot drift apart on either.
/// </summary>
internal static class Registration
{
    /// <summary>Where a new user's first membership goes.</summary>
    /// <param name="Ancestry">The organization's path to the root, itself included.</param>
    public sealed record Placement(
        Kmg.Lumini.Access.Domain.Applications.Application Application,
        OrganizationId OrganizationId,
        IReadOnlyCollection<OrganizationId> Ancestry);

    /// <summary>
    /// The caller's application, at the requested organization, or at the caller's active
    /// organization when the request names none.
    /// </summary>
    /// <exception cref="ForbiddenException">
    /// The request comes from no application, or the caller stands nowhere in it.
    /// </exception>
    /// <exception cref="NotFoundException">The application or the organization does not exist.</exception>
    public static async Task<Placement> PlaceAsync(
        Guid? requestedOrganizationId,
        ICallerIdentity callerIdentity,
        ICallerScope callerScope,
        IApplicationRepository applications,
        IOrganizationRepository organizations,
        CancellationToken cancellationToken)
    {
        // The new user becomes a member of the application they were created from. A request
        // that names none has nowhere to make them a member of, and a user who is a member of
        // nothing cannot sign in anywhere.
        var applicationId = callerIdentity.Current?.ApplicationId
            ?? throw new ForbiddenException("Creating a user requires the application it is created from.");

        var application = await applications.GetByIdAsync(new ApplicationId(applicationId), cancellationToken)
            ?? throw new NotFoundException($"Application '{applicationId}' was not found.");

        // The same per-request scope the gate resolved null from, so both mean one organization.
        var organizationId = requestedOrganizationId is { } named
            ? new OrganizationId(named)
            : await callerScope.ActiveOrganizationAsync(cancellationToken)
                ?? throw new ForbiddenException("The caller has no membership in this application.");

        var organization = await organizations.GetByIdAsync(organizationId, cancellationToken)
            ?? throw new NotFoundException($"Organization '{organizationId.Value}' was not found.");

        return new Placement(
            application,
            organizationId,
            organization.Ancestors.Select(path => path.AncestorId).ToList());
    }

    /// <summary>
    /// Refuses an address another user already holds. Asked with the user the domain built, so
    /// the lookup uses the normalized address: checking the raw request would let
    /// "Alice@..." past a lookup for "alice@..." and straight into the unique index.
    /// </summary>
    /// <remarks>
    /// The guard stands in front of the unique index. Reaching the index at commit is a lost
    /// race, answered with the generic 409 "reload and try again" (spec 028), which does not
    /// say the address is taken. Checked first, it is a 409 that names the problem.
    /// </remarks>
    /// <exception cref="BusinessRuleException">The address is taken.</exception>
    public static async Task EnsureEmailIsFreeAsync(IReadDb db, User user, CancellationToken cancellationToken)
    {
        var taken = await db.Users
            .Where(held => held.Email == user.Email)
            .AnyAsync(cancellationToken);

        if (taken)
        {
            throw new BusinessRuleException($"Email '{user.Email}' is already registered to a user.");
        }
    }
}
