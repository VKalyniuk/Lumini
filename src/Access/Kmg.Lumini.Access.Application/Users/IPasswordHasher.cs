namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Turns a password into a hash and checks one against it. The port is here so the domain
/// never does cryptography and the algorithm can be replaced - Argon2id, say - by swapping
/// one class in Infrastructure.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// A hash of a password nobody knows, to verify against when there is no credential to
    /// check. Verifying it costs what verifying a real one costs, which is what stops
    /// response time from telling a caller which addresses have accounts.
    /// </summary>
    string DummyHash { get; }

    /// <summary>Hashes a password with the current algorithm and parameters.</summary>
    string Hash(string password);

    /// <summary>Checks a password against a stored hash.</summary>
    PasswordVerification Verify(string passwordHash, string password);
}

/// <summary>The outcome of checking a password against a stored hash.</summary>
public enum PasswordVerification
{
    /// <summary>Wrong password, or a hash nobody can sign in with.</summary>
    Failed = 0,

    /// <summary>Correct, and stored with the parameters current policy asks for.</summary>
    Succeeded = 1,

    /// <summary>
    /// Correct, but stored below current policy: the caller re-hashes and stores it, which is
    /// how raising the cost later upgrades accounts as people sign in.
    /// </summary>
    SucceededNeedsRehash = 2
}
