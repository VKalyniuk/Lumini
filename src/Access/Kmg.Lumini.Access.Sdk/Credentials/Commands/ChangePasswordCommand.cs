using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Replaces the caller's own password, which is also what clears a forced change.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> because the caller comes from the request's
/// identity and the command acts only on them. A permission over <c>User</c> would be the
/// wrong question - it would let anybody holding <c>User</c> / <c>Write</c> change somebody
/// else's password without knowing it, which is what
/// <see cref="SetInitialPasswordCommand"/> is for and should look different.
/// </remarks>
[NoPermissionRequired]
public class ChangePasswordCommand : ICommand
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
