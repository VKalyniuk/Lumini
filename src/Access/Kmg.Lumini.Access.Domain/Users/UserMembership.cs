using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// The organization a user is a member of in one application. A user owns their
/// memberships and holds at most one per application, so the pair
/// (<see cref="UserId"/>, <see cref="ApplicationId"/>) identifies it.
/// </summary>
/// <remarks>
/// A membership says where a user stands in an application and what they reach from there,
/// not what they may do: what they may do is still read from their roles.
/// </remarks>
public sealed class UserMembership
{
    public UserId UserId { get; private set; }

    /// <summary>The application instance this membership is for - not its type.</summary>
    public ApplicationId ApplicationId { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    /// <summary>When the user joined, stamped by the caller from a clock rather than read here.</summary>
    public DateTimeOffset JoinedAt { get; private set; }

    private UserMembership(
        UserId userId,
        ApplicationId applicationId,
        OrganizationId organizationId,
        DateTimeOffset joinedAt)
    {
        UserId = userId;
        ApplicationId = applicationId;
        OrganizationId = organizationId;
        JoinedAt = joinedAt;
    }

    // Required by EF Core to materialize the row before setting its state.
    private UserMembership()
    {
    }

    internal void MoveTo(OrganizationId organizationId) => OrganizationId = organizationId;

    internal static UserMembership Join(
        UserId userId,
        ApplicationId applicationId,
        OrganizationId organizationId,
        DateTimeOffset joinedAt) =>
        new(userId, applicationId, organizationId, joinedAt);
}
