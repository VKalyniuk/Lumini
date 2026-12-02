using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>
/// The public Terms of Use and Privacy Policy the shell links to, read from the client's normal
/// configuration (spec LG-011, R7). They are public addresses and carry no credentials.
/// </summary>
/// <remarks>
/// An address is kept only when it is an absolute HTTP(S) address with a host, by the same rule
/// as any other link out of the application (<see cref="SearchLinks.Safe"/>); in a deployment it
/// must also be HTTPS. Anything else is dropped, never repaired. Without both notices the Web
/// offers no provider run and no live provider content - sign-in, the stored history and Lead
/// triage do not depend on them.
/// </remarks>
/// <param name="TermsOfUseUrl">The Terms of Use address, or <c>null</c> when none valid is configured.</param>
/// <param name="PrivacyPolicyUrl">The Privacy Policy address, or <c>null</c> when none valid is configured.</param>
public sealed record ProviderNotices(string? TermsOfUseUrl, string? PrivacyPolicyUrl)
{
    /// <summary>The configuration section the notices are read from.</summary>
    public const string SectionName = "ProviderNotices";

    /// <summary>No notices: provider presentation unavailable.</summary>
    public static readonly ProviderNotices None = new(null, null);

    /// <summary>Whether both notices are valid, so provider run and display may be offered.</summary>
    public bool IsValid => TermsOfUseUrl is not null && PrivacyPolicyUrl is not null;

    /// <summary>
    /// The notices in <see cref="SectionName"/> of <paramref name="configuration"/>; HTTPS is
    /// required when <paramref name="requireHttps"/>, which a deployment sets.
    /// </summary>
    public static ProviderNotices Read(IConfiguration configuration, bool requireHttps)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(SectionName);
        return From(section[nameof(TermsOfUseUrl)], section[nameof(PrivacyPolicyUrl)], requireHttps);
    }

    /// <summary>The notices from two configured values, each kept only when it is a valid address.</summary>
    public static ProviderNotices From(string? termsOfUseUrl, string? privacyPolicyUrl, bool requireHttps) =>
        new(Valid(termsOfUseUrl, requireHttps), Valid(privacyPolicyUrl, requireHttps));

    private static string? Valid(string? value, bool requireHttps)
    {
        if (SearchLinks.Safe(value) is not { } address)
        {
            return null;
        }

        return requireHttps && !address.StartsWith(Uri.UriSchemeHttps + "://", StringComparison.Ordinal) ? null : address;
    }
}
