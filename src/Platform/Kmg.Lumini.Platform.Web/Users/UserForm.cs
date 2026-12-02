using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.Users;

/// <summary>
/// The user page's fields as typed, and what is sent from them. Kept in plain C# so the
/// trimming and the required fields are tested without rendering.
/// </summary>
public sealed class UserForm
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    /// <summary>Typed on the create page only: an administrator never changes somebody's address.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The edit page's starting point: the user's names as they are now.</summary>
    public static UserForm FromUser(UserDto user) => new()
    {
        FirstName = user.FirstName,
        LastName = user.LastName ?? string.Empty
    };

    /// <summary>Whether Save can be pressed: a first name, and on a create an address too.</summary>
    public bool CanSave(EntityPageMode mode) =>
        !string.IsNullOrWhiteSpace(FirstName)
        && (mode != EntityPageMode.Create || !string.IsNullOrWhiteSpace(Email));

    public UpdateUserCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        FirstName = FirstName.Trim(),
        LastName = LastNameOrNull()
    };

    /// <summary>
    /// The invitation the create page sends. No organization: the user is created where the
    /// administrator stands, and no password - the person chooses their own through the link.
    /// </summary>
    public InviteUserCommand ToInviteCommand() => new()
    {
        OrganizationId = null,
        FirstName = FirstName.Trim(),
        LastName = LastNameOrNull(),
        Email = Email.Trim()
    };

    private string? LastNameOrNull() => string.IsNullOrWhiteSpace(LastName) ? null : LastName.Trim();
}
