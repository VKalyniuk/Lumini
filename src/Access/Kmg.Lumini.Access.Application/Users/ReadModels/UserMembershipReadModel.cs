namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of one membership: the organization a user is a member of in one
/// application. At most one per user and application.
/// </summary>
public sealed class UserMembershipReadModel
{
    public Guid UserId { get; init; }

    public Guid ApplicationId { get; init; }

    public Guid OrganizationId { get; init; }

    public DateTimeOffset JoinedAt { get; init; }
}
