using System.Diagnostics.Metrics;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-041, rules 2 and 3: the View strips the host from DNS lookups and leaves every other
// instrument, the HTTP client's included, as it is.
public sealed class SocialDiscoveryTelemetryTests
{
    [Fact]
    public void DnsLookupView_DnsLookupDuration_KeepsOnlyErrorType()
    {
        using var meter = new Meter("System.Net.NameResolution");
        var lookups = meter.CreateHistogram<double>("dns.lookup.duration");

        var configuration = SocialDiscoveryTelemetry.DnsLookupView(lookups);

        configuration.ShouldNotBeNull().TagKeys.ShouldBe(["error.type"]);
    }

    [Fact]
    public void DnsLookupView_OtherInstrument_ReturnsNull()
    {
        using var dns = new Meter("System.Net.NameResolution");
        using var other = new Meter("Kmg.Lumini.Tests.Other");

        SocialDiscoveryTelemetry.DnsLookupView(dns.CreateUpDownCounter<long>("dns.lookups.active")).ShouldBeNull();
        SocialDiscoveryTelemetry.DnsLookupView(other.CreateHistogram<double>("dns.lookup.duration")).ShouldBeNull();
    }

    [Fact]
    public void DnsLookupView_HttpMeterInstrument_ReturnsNull()
    {
        using var meter = new Meter("System.Net.Http");

        SocialDiscoveryTelemetry.DnsLookupView(meter.CreateHistogram<double>("http.client.request.duration")).ShouldBeNull();
        SocialDiscoveryTelemetry.DnsLookupView(meter.CreateUpDownCounter<long>("http.client.open_connections")).ShouldBeNull();
    }
}
