namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>
/// Draws one-time link tokens - for invitations and password resets alike - and hashes them. A
/// port so that what decides about a token stays deterministic in tests; the randomness and the
/// hash function live in Infrastructure.
/// </summary>
public interface IInvitationTokens
{
    /// <summary>A new token: unguessable, and safe to put in a URL as it is.</summary>
    string NewToken();

    /// <summary>The value stored for <paramref name="token"/> and looked up by.</summary>
    string Hash(string token);
}
