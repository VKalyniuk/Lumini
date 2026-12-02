using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Replaces the address the caller signs in with. Gated on their current password, because
/// changing what you type to sign in deserves the same proof as changing the password.
/// </summary>
/// <remarks>
/// Sessions survive it: they are keyed by person, not by handle. An administrator changing
/// somebody else's address is deliberately not offered - there would be no password to gate
/// it with.
/// </remarks>
[NoPermissionRequired]
public class ChangeEmailCommand : ICommand
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewEmail { get; set; } = string.Empty;
}
