using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The membership a role command works on, answered only when it exists and lies within the
/// caller's reach. The gate admits a user through any one of their memberships; this is what
/// keeps that from opening the others.
/// </summary>
internal static class RoleMembership
{
    /// <exception cref="NotFoundException">
    /// The user has no membership in the application, or it lies outside the caller's reach -
    /// answered alike, so the answer never tells the two apart.
    /// </exception>
    public static async Task<UserMembership> ReachedAsync(
        User user,
        ApplicationId applicationId,
        ICallerScope callerScope,
        CancellationToken cancellationToken)
    {
        var notFound = NotFound(user.Id.Value, applicationId.Value);

        var membership = user.Memberships.FirstOrDefault(held => held.ApplicationId == applicationId)
            ?? throw new NotFoundException(notFound);

        await MemberOrganization.EnsureVisibleAsync(callerScope, membership.OrganizationId.Value, notFound, cancellationToken);

        return membership;
    }

    public static string NotFound(Guid userId, Guid applicationId) =>
        $"User '{userId}' has no membership in application '{applicationId}'.";
}
