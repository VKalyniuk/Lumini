using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// The organization a user last switched to in one application: where their next sign-in
/// starts. At most one per (<see cref="UserId"/>, <see cref="ApplicationId"/>).
/// </summary>
/// <remarks>
/// Not where a session <em>is</em> - that belongs to the session, so two devices can stand in
/// different organizations - and not a membership: it holds nothing up, and an organization
/// that has left the user's reach is simply not honoured (<see cref="ActiveOrganization"/>).
/// </remarks>
public sealed class UserActiveOrganization
{
    public UserId UserId { get; private set; }

    public ApplicationId ApplicationId { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    private UserActiveOrganization(UserId userId, ApplicationId applicationId, OrganizationId organizationId)
    {
        UserId = userId;
        ApplicationId = applicationId;
        OrganizationId = organizationId;
    }

    // Required by EF Core to materialize the row before setting its state.
    private UserActiveOrganization()
    {
    }

    internal static UserActiveOrganization Remember(
        UserId userId,
        ApplicationId applicationId,
        OrganizationId organizationId) =>
        new(userId, applicationId, organizationId);

    internal void MoveTo(OrganizationId organizationId) => OrganizationId = organizationId;
}
