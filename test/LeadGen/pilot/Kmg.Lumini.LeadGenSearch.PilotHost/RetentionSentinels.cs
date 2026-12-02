using System.Security.Cryptography;
using System.Text;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The per-run sentinels of the retention check suite (spec LG-036, R1): values that only the live
/// answer of the <see cref="Script"/> script may carry, derived from a nonce the check runner draws
/// for its run and sends as the second word of the search query.
/// </summary>
/// <remarks>
/// <para>
/// The pilot host puts them in the synthetic business's name, phone and website path and in the
/// social candidate it scripts for that website; the check runner derives the same values to look
/// for them. This file is compiled into both, so the derivation cannot drift between them.
/// </para>
/// <para>
/// Each sentinel is a one-way derivation of the nonce, so the stored query, which holds the nonce,
/// never contains one: an occurrence in the database is provider content kept, never user input.
/// </para>
/// </remarks>
/// <param name="Name">The token in the business's name.</param>
/// <param name="Phone">The digits of the business's phone number.</param>
/// <param name="Website">The token that is the path of the business's website.</param>
/// <param name="Social">The token in the social candidate scripted for that website.</param>
internal sealed record RetentionSentinels(string Name, string Phone, string Website, string Social)
{
    /// <summary>The first word of the query that runs the retention script.</summary>
    public const string Script = "pilot-retention";

    /// <summary>The place id of the business that carries every sentinel and is saved as a Lead.</summary>
    public const string LeadPlaceId = "pilot-retention-a";

    /// <summary>The place id of the second business, which carries the name sentinel only.</summary>
    public const string OtherPlaceId = "pilot-retention-b";

    private const int NonceLength = 32;

    private const int TokenLength = 24;

    private const int PhoneDigits = 12;

    /// <summary>Every sentinel, lowercase, as a database or a body is searched for them.</summary>
    public IReadOnlyList<string> All => [Name, Phone, Website, Social];

    public string BusinessName => $"Pilot Retention {Name}";

    public string PhoneNumber => $"+1 {Phone}";

    /// <summary>A nonce: 32 lowercase hexadecimal characters.</summary>
    public static bool IsNonce(string? value) =>
        value is { Length: NonceLength } && value.All(IsLowerHex);

    /// <summary>Whether <paramref name="value"/> has the shape of a website token.</summary>
    public static bool IsWebsiteToken(string? value) =>
        value is { Length: TokenLength } && value.All(IsLowerHex);

    /// <summary>The sentinels of <paramref name="nonce"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="nonce"/> is not a nonce.</exception>
    public static RetentionSentinels For(string nonce)
    {
        if (!IsNonce(nonce))
        {
            throw new ArgumentException("A retention nonce is 32 lowercase hexadecimal characters.", nameof(nonce));
        }

        var website = Token("website", nonce);
        return new RetentionSentinels(Token("name", nonce), Digits("phone", nonce), website, SocialFor(website));
    }

    /// <summary>The social token scripted for the website whose path is <paramref name="websiteToken"/>.</summary>
    public static string SocialFor(string websiteToken) => Token("social", websiteToken);

    private static string Token(string kind, string seed) =>
        Convert.ToHexStringLower(Hash(kind, seed))[..TokenLength];

    private static string Digits(string kind, string seed) =>
        string.Concat(Hash(kind, seed).Take(PhoneDigits).Select(value => (char)('0' + (value % 10))));

    private static byte[] Hash(string kind, string seed) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"lg036:{kind}:{seed}"));

    private static bool IsLowerHex(char c) => c is (>= '0' and <= '9') or (>= 'a' and <= 'f');
}
