using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Follows a password-reset link: sets the password its owner chose. Returns the user's id, so
/// the BFF can end the sessions that belong with the old password.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> is not an oversight: the person has forgotten
/// their password, so the token is the only proof there is, and any caller identity that comes
/// along is ignored. On the credentials resource because it carries a password, so it is never
/// proxied. An unknown, used or expired token, or one whose address changed, lost its
/// verification or no longer signs in locally, all answer the same not-found.
/// </remarks>
[NoPermissionRequired]
public class ResetPasswordCommand : ICommand<Guid>
{
    /// <summary>The token from the link.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>The password the person chose, held to the environment's password policy.</summary>
    public string Password { get; set; } = string.Empty;
}
