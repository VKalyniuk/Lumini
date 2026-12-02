namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>What one discovery inspects, and by when it must stop.</summary>
/// <remarks>
/// <see cref="WebsiteUrl"/> is untrusted: it is trimmed and bounded here, and its origin is
/// checked against the allowlist by the inspection itself.
/// </remarks>
public sealed record SocialDiscoveryInput
{
    /// <summary>The longest website URL accepted, after trimming.</summary>
    public const int MaxWebsiteUrlLength = 2048;

    private SocialDiscoveryInput(string websiteUrl, DateTimeOffset deadline)
    {
        WebsiteUrl = websiteUrl;
        Deadline = deadline;
    }

    /// <summary>The submitted website URL, trimmed and nonblank.</summary>
    public string WebsiteUrl { get; }

    /// <summary>The one deadline, started before admission, that the whole inspection must meet.</summary>
    public DateTimeOffset Deadline { get; }

    /// <summary>Builds the input from a submitted, nonblank website URL.</summary>
    /// <exception cref="ArgumentException">The URL is blank or longer than <see cref="MaxWebsiteUrlLength"/>.</exception>
    public static SocialDiscoveryInput Create(string websiteUrl, DateTimeOffset deadline)
    {
        var trimmed = websiteUrl?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new ArgumentException("A website URL is required.", nameof(websiteUrl));
        if (trimmed.Length > MaxWebsiteUrlLength)
            throw new ArgumentException($"A website URL is at most {MaxWebsiteUrlLength} characters.", nameof(websiteUrl));

        return new SocialDiscoveryInput(trimmed, deadline);
    }
}
