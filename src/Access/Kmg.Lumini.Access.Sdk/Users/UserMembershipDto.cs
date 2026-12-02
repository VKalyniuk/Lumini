namespace Kmg.Lumini.Access.Sdk.Users;

/// <summary>
/// The organization a user is a member of in one application. A user has at most one per
/// application.
/// </summary>
/// <param name="ApplicationId">The application instance the membership is for.</param>
/// <param name="ApplicationName">Its name, so a client can show the membership without a second read.</param>
/// <param name="OrganizationId">
/// The membership's organization: where the user stands in that application unless they
/// switched below it, and the root of what they reach there.
/// </param>
/// <param name="OrganizationName">Its name, so a client can show the membership without a second read.</param>
public record UserMembershipDto(Guid ApplicationId, string ApplicationName, Guid OrganizationId, string OrganizationName);
