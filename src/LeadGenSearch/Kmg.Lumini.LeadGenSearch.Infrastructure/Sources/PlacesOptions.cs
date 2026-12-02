using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;

/// <summary>
/// How the service reaches Google Places, from the <c>Places</c> section (spec LG-005, rule 15).
/// Every value has a default that applies when it is absent.
/// </summary>
public sealed class PlacesOptions
{
    public const string Section = "Places";

    /// <summary>The default of <see cref="MaxResponseBytes"/>: 1 MiB, a defensive bound, not a measured answer size.</summary>
    public const int DefaultMaxResponseBytes = 1024 * 1024;

    /// <summary>
    /// The API key, sent in <c>X-Goog-Api-Key</c> only. Empty by default: the service still starts,
    /// warns, and every search fails as its source being unavailable.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Where Places API (New) answers.</summary>
    public Uri BaseAddress { get; set; } = new("https://places.googleapis.com/");

    /// <summary>
    /// The most one page request may take, its headers and its body together; the search's own
    /// deadline covers all its pages together.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The most bytes of one page's answer read, as the content stream presents them - after any
    /// decompression (spec LG-022, R1). A larger answer fails the page as its source being unavailable.
    /// </summary>
    public int MaxResponseBytes { get; set; } = DefaultMaxResponseBytes;

    /// <summary>Whether a key is configured at all.</summary>
    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>Reads and validates the <c>Places</c> section, keeping the default of anything it leaves out.</summary>
    /// <exception cref="InvalidOperationException">A configured value is invalid; the message names the setting, not its value.</exception>
    public static PlacesOptions Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        // Checked before binding: the binder's own error would carry the configured value.
        if (section[nameof(MaxResponseBytes)] is { } budget
            && !int.TryParse(budget, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            throw new InvalidOperationException(BudgetError);
        }

        if (section[nameof(RequestTimeout)] is { } timeout
            && !TimeSpan.TryParse(timeout, CultureInfo.InvariantCulture, out _))
        {
            throw new InvalidOperationException(RequestTimeoutError);
        }

        var options = new PlacesOptions();
        section.Bind(options);
        options.Validate();
        return options;
    }

    /// <summary>
    /// Checks the response budget and the page deadline (spec LG-024, R2): the deadline may be
    /// longer than the search's, whose own deadline then ends the page first.
    /// </summary>
    /// <exception cref="InvalidOperationException">A value is invalid; the message names the setting, not its value.</exception>
    public void Validate()
    {
        if (MaxResponseBytes <= 0)
        {
            throw new InvalidOperationException(BudgetError);
        }

        if (RequestTimeout <= TimeSpan.Zero || RequestTimeout > MaxRequestTimeout)
        {
            throw new InvalidOperationException(RequestTimeoutError);
        }
    }

    /// <summary>The longest <see cref="RequestTimeout"/>: Int32.MaxValue milliseconds, the most HttpClient.Timeout accepts.</summary>
    public static readonly TimeSpan MaxRequestTimeout = TimeSpan.FromTicks(int.MaxValue * TimeSpan.TicksPerMillisecond);

    private const string BudgetError = $"{Section}:{nameof(MaxResponseBytes)} must be a positive whole number of bytes.";

    private const string RequestTimeoutError =
        $"{Section}:{nameof(RequestTimeout)} must be a duration greater than zero and at most 2147483647 milliseconds.";
}
