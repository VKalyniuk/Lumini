namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of a user row, queried on the read path and projected into
/// read DTOs. Kept free of domain behavior; the EF mapping lives in Infrastructure.
/// </summary>
public sealed class UserReadModel
{
    public Guid Id { get; init; }

    public string FirstName { get; init; } = string.Empty;

    /// <summary>The user's last name; <c>null</c> when they have none.</summary>
    public string? LastName { get; init; }

    /// <summary>The address the user signs in with; unique across the platform.</summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>When the address was proven by an invitation link; <c>null</c> while it is not.</summary>
    public DateTimeOffset? EmailVerifiedAt { get; init; }
}
