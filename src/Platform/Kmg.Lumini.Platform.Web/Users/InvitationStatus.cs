using System.Globalization;
using Kmg.Lumini.Access.Sdk.Users;

namespace Kmg.Lumini.Platform.Web.Users;

/// <summary>What the user page says about a user's address: proven, or where its invitation stands.</summary>
public static class InvitationStatus
{
    public const string Verified = "Verified";

    /// <summary>Unverified with no invitation: every user who existed before invitations did.</summary>
    public const string NotVerified = "Not verified";

    public const string Expired = "Invitation expired";

    public static string Describe(UserDto user, DateTimeOffset now) => user switch
    {
        { EmailVerified: true } => Verified,
        { InvitationExpiresAt: null } => NotVerified,
        { InvitationExpiresAt: { } expiresAt } when expiresAt <= now => Expired,
        { InvitationExpiresAt: { } expiresAt } =>
            $"Invitation pending until {expiresAt.UtcDateTime.ToString("d MMMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture)}"
    };
}
