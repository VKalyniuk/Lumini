using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Asks for a password-reset link to be emailed to an address. Succeeds the same way whether or
/// not the address belongs to anybody, so the answer tells nobody who has an account.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> is not an oversight: whoever asks has forgotten
/// their password, so there is nobody to authorize. A link is issued only for a verified address
/// whose user signs in locally, and requests per address are throttled. On the credentials
/// resource so that it is never proxied: the BFF answers it itself, rate-limited, and hides any
/// refusal but an empty address.
/// </remarks>
[NoPermissionRequired]
public class RequestPasswordResetCommand : ICommand
{
    /// <summary>The address the person signs in with, in any case.</summary>
    public string Email { get; set; } = string.Empty;
}
