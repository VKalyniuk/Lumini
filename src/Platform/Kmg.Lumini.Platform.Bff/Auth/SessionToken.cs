using System.Buffers.Text;
using System.Security.Cryptography;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// The session token a browser holds, and the hash the BFF keeps in its place.
/// </summary>
/// <remarks>
/// The token is 32 random bytes, base64url without padding. Only its SHA-256 is stored, so a
/// read of the <c>bff</c> schema yields nothing that can be presented as a session. No salt:
/// the input is 256 bits drawn at random, not something a person chose, so there is no
/// dictionary to precompute. The random draw itself is the sign-in endpoint's, which keeps
/// everything here deterministic.
/// </remarks>
internal static class SessionToken
{
    /// <summary>How many random bytes a token carries.</summary>
    public const int ByteLength = 32;

    /// <summary>How long the encoded token is: 32 bytes, base64url, no padding.</summary>
    public const int EncodedLength = 43;

    /// <summary>Turns freshly drawn random bytes into the token handed to the browser.</summary>
    public static string Encode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != ByteLength)
        {
            throw new ArgumentException($"A session token is exactly {ByteLength} bytes.", nameof(bytes));
        }

        return Base64Url.EncodeToString(bytes);
    }

    /// <summary>
    /// The hash a presented token is looked up by, or <see langword="null"/> when the value
    /// is not a token this BFF could have issued - which then never reaches the store.
    /// </summary>
    public static byte[]? Hash(string token)
    {
        // Checked here rather than left to the decoder, which throws on a character outside
        // the alphabet instead of answering false - and a request header is exactly where
        // such characters arrive.
        if (token.Length != EncodedLength || !token.All(IsBase64UrlCharacter))
        {
            return null;
        }

        Span<byte> bytes = stackalloc byte[ByteLength];

        try
        {
            if (!Base64Url.TryDecodeFromChars(token, bytes, out var written) || written != ByteLength)
            {
                return null;
            }
        }
        catch (FormatException)
        {
            return null;
        }

        // The last character carries two bits of padding, and a lenient decoder accepts them
        // set. Requiring the canonical spelling keeps one token to one string, so what the
        // browser was given is the only thing that resolves.
        if (!string.Equals(Base64Url.EncodeToString(bytes), token, StringComparison.Ordinal))
        {
            return null;
        }

        return SHA256.HashData(bytes);
    }

    private static bool IsBase64UrlCharacter(char c) => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_';
}
