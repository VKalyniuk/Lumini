using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>
/// Which uses of the business source the deployment owner has recorded as permitted, from the
/// <c>LeadGenSources</c> section (spec LG-011, rule 1). Every switch is off unless configured on:
/// an unresolved or prohibited use stays disabled.
/// </summary>
public sealed class SourceUsageOptions
{
    public const string Section = "LeadGenSources";

    /// <summary>Whether searches may run against Google Places.</summary>
    public bool GooglePlacesEnabled { get; set; }

    /// <summary>
    /// Whether clients may transform live Google Places results locally. Effective only when
    /// <see cref="GooglePlacesEnabled"/> is on.
    /// </summary>
    public bool GooglePlacesLocalTransformsEnabled { get; set; }

    /// <summary>Reads the <c>LeadGenSources</c> section, keeping every switch off it leaves out.</summary>
    public static SourceUsageOptions Read(IConfiguration configuration)
    {
        var options = new SourceUsageOptions();
        configuration.GetSection(Section).Bind(options);
        return options;
    }
}
