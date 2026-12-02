using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Checks an email address and a password, answering with the caller's seam key or
/// <c>null</c>. A command rather than a query because verifying has effects: it counts the
/// attempt, and a correct password stored below current policy is re-hashed.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> is not an oversight: this is what produces an
/// identity, so it cannot require one.
/// </remarks>
[NoPermissionRequired]
public class VerifyCredentialCommand : ICommand<VerifiedCallerDto?>
{
    /// <summary>The address somebody typed. Matched case-insensitively.</summary>
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// The application being entered. A person with a working password and no membership in
    /// it verifies, and is answered with no organization to start in.
    /// </summary>
    public Guid ApplicationId { get; set; }
}
