using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// How far a search goes and how many may run, from the <c>Search</c> section (spec LG-005,
/// rules 3, 5, 7 and 8). Every value has a default that applies when it is absent.
/// </summary>
public sealed class SearchOptions
{
    public const string Section = "Search";

    /// <summary>The most results one search keeps.</summary>
    public int MaxResults { get; set; } = 60;

    /// <summary>The most requests one search makes to its source.</summary>
    public int MaxSourceRequests { get; set; } = 3;

    /// <summary>The one deadline of a search, over all its source requests.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>How many searches one organization may run on one UTC day.</summary>
    public int DailySearchesPerOrganization { get; set; } = 50;

    /// <summary>
    /// How many requests all searches together may make to the source in one
    /// <see cref="SourceMonth"/>: 90% of the 1,000 free Text Search Enterprise events.
    /// </summary>
    public int MonthlySourceRequests { get; set; } = 900;

    /// <summary>
    /// The longest <see cref="Timeout"/>: 4294967294 milliseconds, the most a timer accepts.
    /// </summary>
    public static readonly TimeSpan MaxTimeout = TimeSpan.FromTicks(4294967294L * TimeSpan.TicksPerMillisecond);

    /// <summary>
    /// Reads and validates the <c>Search</c> section, keeping the default of anything it leaves out
    /// (spec LG-024). A nonpositive allowance is kept as it is: it means the allowance is disabled.
    /// </summary>
    /// <exception cref="InvalidOperationException">A configured value is invalid; the message names the setting, not its value.</exception>
    public static SearchOptions Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        // Checked before binding: the binder's own error would carry the configured value.
        RequireInteger(section, nameof(MaxResults));
        RequireInteger(section, nameof(MaxSourceRequests));
        RequireInteger(section, nameof(DailySearchesPerOrganization));
        RequireInteger(section, nameof(MonthlySourceRequests));
        if (section[nameof(Timeout)] is { } timeout
            && !TimeSpan.TryParse(timeout, CultureInfo.InvariantCulture, out _))
        {
            throw new InvalidOperationException(TimeoutError);
        }

        var options = new SearchOptions();
        section.Bind(options);
        options.Validate();
        return options;
    }

    /// <summary>Checks the bounds of one search; the two allowances have none.</summary>
    /// <exception cref="InvalidOperationException">A value is invalid; the message names the setting, not its value.</exception>
    public void Validate()
    {
        if (MaxResults <= 0)
            throw new InvalidOperationException(PositiveError(nameof(MaxResults)));

        if (MaxSourceRequests <= 0)
            throw new InvalidOperationException(PositiveError(nameof(MaxSourceRequests)));

        // Compared as TimeSpan values, so no fraction of a millisecond is lost; an infinite
        // timeout is negative and fails too.
        if (Timeout <= TimeSpan.Zero || Timeout > MaxTimeout)
            throw new InvalidOperationException(TimeoutError);
    }

    private static void RequireInteger(IConfigurationSection section, string name)
    {
        if (section[name] is { } value
            && !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            throw new InvalidOperationException($"{Section}:{name} must be a whole number.");
        }
    }

    private static string PositiveError(string name) => $"{Section}:{name} must be a whole number greater than zero.";

    private const string TimeoutError =
        $"{Section}:{nameof(Timeout)} must be a duration greater than zero and at most 4294967294 milliseconds.";
}
