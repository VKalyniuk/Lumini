using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>What social discovery changes in the service's exported telemetry (spec LG-041).</summary>
internal static class SocialDiscoveryTelemetry
{
    /// <summary>The runtime's meter for name resolution.</summary>
    public const string NameResolutionMeter = "System.Net.NameResolution";

    /// <summary>The runtime's instrument that records every DNS lookup.</summary>
    public const string DnsLookupDuration = "dns.lookup.duration";

    /// <summary>
    /// The View that keeps only <c>error.type</c> on <c>dns.lookup.duration</c>, so the looked-up
    /// host (<c>dns.question.name</c>) is never exported (rule 2); every other instrument is left
    /// as it is. It applies to every lookup of the service, not only the website's: the runtime
    /// offers no per-client switch.
    /// </summary>
    public static readonly Func<Instrument, MetricStreamConfiguration?> DnsLookupView = instrument =>
        instrument.Meter.Name == NameResolutionMeter && instrument.Name == DnsLookupDuration
            ? new MetricStreamConfiguration { TagKeys = ["error.type"] }
            : null;
}
