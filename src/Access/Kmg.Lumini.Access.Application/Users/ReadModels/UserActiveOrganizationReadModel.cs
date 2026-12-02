namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of the organization a user last switched to in one application:
/// where their next sign-in starts.
/// </summary>
public sealed class UserActiveOrganizationReadModel
{
    public Guid UserId { get; init; }

    public Guid ApplicationId { get; init; }

    public Guid OrganizationId { get; init; }
}
