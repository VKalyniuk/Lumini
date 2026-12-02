using Kmg.Lumini.Access.Application.Users;
using Microsoft.AspNetCore.Identity;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// <see cref="IPasswordHasher"/> over ASP.NET Core Identity's <see cref="PasswordHasher{T}"/>
/// (PBKDF2). Chosen because its v3 format records its own iteration count inside the hash and
/// <c>VerifyHashedPassword</c> reports when a stored hash is below current policy - so
/// "record the parameters" and "re-hash on sign-in" are the framework's behaviour rather than
/// ours to write and get subtly wrong.
/// </summary>
/// <remarks>
/// The generic parameter is only a type tag for Identity's interface; nothing about the user
/// is read, which is why a single shared sentinel is passed for it.
/// </remarks>
internal sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object Anybody = new();

    private readonly PasswordHasher<object> hasher = new();

    /// <summary>
    /// Hashed once from a value generated at startup, so it is a real hash at the current
    /// parameters and nobody - including whoever reads this code - knows the password behind
    /// it.
    /// </summary>
    public string DummyHash { get; } = new PasswordHasher<object>().HashPassword(Anybody, Guid.NewGuid().ToString());

    public string Hash(string password) => hasher.HashPassword(Anybody, password);

    public PasswordVerification Verify(string passwordHash, string password)
    {
        // An unusable hash is not a hash Identity can parse, and it must read as a wrong
        // password rather than as an exception: verification answers the same way for every
        // failure, including this one.
        if (string.IsNullOrEmpty(passwordHash))
        {
            return PasswordVerification.Failed;
        }

        return hasher.VerifyHashedPassword(Anybody, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordVerification.Succeeded,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.SucceededNeedsRehash,
            _ => PasswordVerification.Failed
        };
    }
}
