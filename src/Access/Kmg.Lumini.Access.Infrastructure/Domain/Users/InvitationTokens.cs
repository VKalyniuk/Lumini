using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Kmg.Lumini.Access.Application.Invitations;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Invitation tokens: 32 random bytes, base64url so a link carries them as they are, and stored
/// as their SHA-256.
/// </summary>
/// <remarks>
/// A plain hash rather than a slow one, unlike a password: the token is 256 bits drawn by the
/// operating system's generator, so there is nothing to guess, and the lookup by hash has to be
/// an index seek.
/// </remarks>
internal sealed class InvitationTokens : IInvitationTokens
{
    public const int ByteLength = 32;

    public string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(ByteLength));

    public string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
