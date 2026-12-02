namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// Settings for the token the BFF mints per proxied request. The issuer and the key are the
/// same section every service validates against, so a mismatch is a configuration error in one
/// place rather than two. The audience is not a setting: it is the destination's, from
/// <see cref="CallerTokenAudience"/>.
/// </summary>
internal sealed class CallerTokenOptions
{
    public const string Section = "CallerToken";

    public string Issuer { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// How long a minted token is good for. Short because it is minted per request: there is
    /// nothing cached to go stale, so "the token expired mid-session" is not a state that
    /// exists.
    /// </summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(2);
}
