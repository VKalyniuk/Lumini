namespace Kmg.Lumini.Access.Sdk.Users;

/// <param name="LastName"><c>null</c> when the user has none.</param>
/// <param name="EmailVerified">Whether the user proved the address by following an invitation.</param>
/// <param name="InvitationExpiresAt">
/// When the pending invitation's link stops working, or <c>null</c> when none is pending. In the
/// past for an invitation that expired unused.
/// </param>
public record UserDto(
    Guid Id,
    string FirstName,
    string? LastName,
    string Email,
    bool EmailVerified = false,
    DateTimeOffset? InvitationExpiresAt = null);
