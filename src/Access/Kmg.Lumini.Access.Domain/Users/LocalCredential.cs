using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// What a user proves a local sign-in with: a password hash and the policy around it.
/// Keyed by <see cref="UserId"/>, so a user has at most one, and a user who signs in only
/// through an external provider has none.
/// </summary>
/// <remarks>
/// An aggregate of its own rather than part of <see cref="User"/>: a password hash is not
/// what the user aggregate is a consistency boundary for, and loading a user to read their
/// roles should not drag a secret into memory with it.
///
/// There is deliberately **no lockout state** here - no failure count, no locked-until
/// instant. Guessing is bounded by rate (per address at the edge, per email in the
/// verification handler), not by locking an account that anybody who knows the address can
/// lock on its owner's behalf.
///
/// The hash is an opaque string produced and checked by an <c>IPasswordHasher</c> port. The
/// domain never sees a password and never does cryptography; it holds the result.
/// </remarks>
public sealed class LocalCredential : AggregateRoot<UserId>
{
    /// <summary>
    /// The hash of a credential nobody can sign in with. The seeded administrator starts
    /// here, and so would anybody whose row exists before a password is chosen for them.
    /// </summary>
    /// <remarks>
    /// Empty rather than null so the column stays required: an unusable password is a value,
    /// not a missing one, and verification against it fails the way a wrong password does.
    /// </remarks>
    public const string NoUsableHash = "";

    /// <summary>Maximum length of a stored hash, with room for a longer format later.</summary>
    public const int PasswordHashMaxLength = 500;

    public string PasswordHash { get; private set; }

    /// <summary>
    /// Whether the owner has to replace this password before doing anything else. Set when
    /// somebody other than the owner chose it - an administrator issuing a first password,
    /// or the configured value the seeded administrator starts with - and cleared when the
    /// owner changes it themselves.
    /// </summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>Whether this credential can be signed in with at all.</summary>
    public bool HasUsablePassword => PasswordHash.Length > 0;

    private LocalCredential(UserId userId, string passwordHash, bool mustChangePassword)
        : base(userId)
    {
        PasswordHash = passwordHash;
        MustChangePassword = mustChangePassword;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private LocalCredential()
    {
        PasswordHash = null!;
    }

    /// <summary>
    /// Creates a credential for a user who has none, with a password somebody else chose.
    /// The owner must replace it before doing anything else.
    /// </summary>
    /// <exception cref="ArgumentException">The hash is empty or too long.</exception>
    public static LocalCredential Issue(UserId userId, string passwordHash)
    {
        var credential = new LocalCredential(userId, Validate(passwordHash), mustChangePassword: true);
        credential.RaiseDomainEvent(new PasswordChangedDomainEvent(userId, ChangedByTheOwner: false));

        return credential;
    }

    /// <summary>
    /// Creates a credential for a user who has none, with a password they chose themselves -
    /// by accepting an invitation. Nobody else knows it, so nothing has to be replaced.
    /// </summary>
    /// <exception cref="ArgumentException">The hash is empty or too long.</exception>
    public static LocalCredential Choose(UserId userId, string passwordHash)
    {
        var credential = new LocalCredential(userId, Validate(passwordHash), mustChangePassword: false);
        credential.RaiseDomainEvent(new PasswordChangedDomainEvent(userId, ChangedByTheOwner: true));

        return credential;
    }

    /// <summary>
    /// Replaces the password on the owner's own instruction, which is also what clears
    /// <see cref="MustChangePassword"/> - nobody else's choice can.
    /// </summary>
    /// <exception cref="ArgumentException">The hash is empty or too long.</exception>
    public void ChangePassword(string passwordHash)
    {
        PasswordHash = Validate(passwordHash);
        MustChangePassword = false;
        RaiseDomainEvent(new PasswordChangedDomainEvent(Id, ChangedByTheOwner: true));
    }

    /// <summary>
    /// Replaces the password on somebody else's instruction - an administrator issuing one,
    /// or the configured value at first start - leaving the owner to change it.
    /// </summary>
    /// <exception cref="ArgumentException">The hash is empty or too long.</exception>
    public void SetPassword(string passwordHash)
    {
        PasswordHash = Validate(passwordHash);
        MustChangePassword = true;
        RaiseDomainEvent(new PasswordChangedDomainEvent(Id, ChangedByTheOwner: false));
    }

    /// <summary>
    /// Replaces the stored hash with one of the **same** password at stronger parameters.
    /// </summary>
    /// <remarks>
    /// Raises no event and touches <see cref="MustChangePassword"/> not at all: from the
    /// owner's point of view nothing happened, and treating a re-hash as a password change
    /// would clear a forced change that nobody satisfied and file an audit record for an act
    /// nobody performed.
    /// </remarks>
    /// <exception cref="ArgumentException">The hash is empty or too long.</exception>
    public void Rehash(string passwordHash) => PasswordHash = Validate(passwordHash);

    private static string Validate(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash must not be empty.", nameof(passwordHash));
        }

        if (passwordHash.Length > PasswordHashMaxLength)
        {
            throw new ArgumentException(
                $"Password hash must be at most {PasswordHashMaxLength} characters.",
                nameof(passwordHash));
        }

        return passwordHash;
    }
}
