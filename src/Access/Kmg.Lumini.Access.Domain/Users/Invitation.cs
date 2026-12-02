using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// A one-time link that lets a person choose their first password, and by following it prove
/// that the address it was sent to reaches them. Keyed by <see cref="UserId"/>, so a user has
/// at most one; sending a new one replaces the old.
/// </summary>
/// <remarks>
/// An aggregate of its own rather than part of <see cref="User"/>, for the reason
/// <see cref="LocalCredential"/> is: loading a user should not drag a secret's hash with it.
///
/// Only the token's hash is stored. The raw token leaves in <see cref="UserInvitedDomainEvent"/>
/// and nowhere else in this aggregate, so reading the table does not hand anybody a working
/// link. The address is stored as it was at issue, because the link proves that one address:
/// accepting it after the user moved to another must not verify the new one.
/// </remarks>
public sealed class Invitation : AggregateRoot<UserId>
{
    /// <summary>Maximum length of a stored token hash.</summary>
    public const int TokenHashMaxLength = 100;

    /// <summary>
    /// The hash of the token the current link carries. Changes on every reissue, which is what
    /// lets it guard against an old link being accepted while a new one is issued.
    /// </summary>
    public string TokenHash { get; private set; }

    /// <summary>The normalized address the link was sent to.</summary>
    public string Email { get; private set; }

    public DateTimeOffset IssuedAt { get; private set; }

    /// <summary>The first instant at which the link no longer works.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    private Invitation(UserId userId, string tokenHash, string email, DateTimeOffset issuedAt, DateTimeOffset expiresAt)
        : base(userId)
    {
        TokenHash = tokenHash;
        Email = email;
        IssuedAt = issuedAt;
        ExpiresAt = expiresAt;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Invitation()
    {
        TokenHash = null!;
        Email = null!;
    }

    /// <summary>
    /// Invites a user who has none yet. Raises <see cref="UserInvitedDomainEvent"/> with
    /// everything the email needs, because the user may not be stored yet when it is handled.
    /// </summary>
    /// <param name="email">The user's address, already normalized.</param>
    /// <exception cref="ArgumentException">
    /// The address, first name, token or hash is empty, the hash is too long, or the lifetime is
    /// not positive.
    /// </exception>
    /// <param name="organizationId">
    /// The organization of the user's first membership, which picks the email's template (spec
    /// 027). Carried on the event only; nothing stores it.
    /// </param>
    public static Invitation Issue(
        UserId userId,
        OrganizationId organizationId,
        string email,
        string firstName,
        string token,
        string tokenHash,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        var invitation = new Invitation(userId, ValidateHash(tokenHash), ValidateEmail(email), now, now + ValidateLifetime(lifetime));
        invitation.Announce(organizationId, firstName, token);

        return invitation;
    }

    /// <summary>
    /// Sends a new link in place of this one: the old token stops working, and the address and
    /// the expiry are taken afresh.
    /// </summary>
    /// <exception cref="ArgumentException">As for <see cref="Issue"/>.</exception>
    public void Reissue(
        OrganizationId organizationId,
        string email,
        string firstName,
        string token,
        string tokenHash,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        var hash = ValidateHash(tokenHash);
        var address = ValidateEmail(email);
        var expiresAt = now + ValidateLifetime(lifetime);

        TokenHash = hash;
        Email = address;
        IssuedAt = now;
        ExpiresAt = expiresAt;
        Announce(organizationId, firstName, token);
    }

    /// <summary>Whether the link no longer works at <paramref name="now"/>.</summary>
    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    /// <summary>Whether the link was sent to <paramref name="email"/>, a normalized address.</summary>
    public bool IsFor(string email) => string.Equals(Email, email, StringComparison.Ordinal);

    private void Announce(OrganizationId organizationId, string firstName, string token)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("An invitation needs the first name it greets.", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("An invitation needs a token.", nameof(token));
        }

        RaiseDomainEvent(new UserInvitedDomainEvent(Id, organizationId, Email, firstName, token, ExpiresAt));
    }

    private static string ValidateHash(string tokenHash)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Token hash must not be empty.", nameof(tokenHash));
        }

        if (tokenHash.Length > TokenHashMaxLength)
        {
            throw new ArgumentException($"Token hash must be at most {TokenHashMaxLength} characters.", nameof(tokenHash));
        }

        return tokenHash;
    }

    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("An invitation must be sent to an address.", nameof(email));
        }

        return email;
    }

    private static TimeSpan ValidateLifetime(TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentException("An invitation's lifetime must be positive.", nameof(lifetime));
        }

        return lifetime;
    }
}
