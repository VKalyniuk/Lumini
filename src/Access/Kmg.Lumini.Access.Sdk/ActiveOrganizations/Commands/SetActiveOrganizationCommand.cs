using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;

/// <summary>
/// Switches the caller to another organization within their reach, and remembers it as where
/// their next sign-in starts.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> for the reason <c>ChangePasswordCommand</c>
/// gives: there is no parameter naming a user, so it can only ever act on the caller. An
/// organization outside the caller's reach, or one that does not exist, is answered as
/// not-found. Sent only by the BFF, which moves its session once this is accepted: the
/// resource has no proxy route, so a browser cannot move the remembered organization while
/// leaving its session where it was.
/// </remarks>
[NoPermissionRequired]
public class SetActiveOrganizationCommand : ICommand
{
    public Guid OrganizationId { get; set; }
}
