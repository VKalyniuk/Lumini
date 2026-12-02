using System.Diagnostics.Metrics;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// The meter factory of the website client's handler (spec LG-041, rule 1): every
/// <see cref="Create"/> returns the one <see cref="Meter"/> it owns, named <see cref="MeterName"/>
/// whatever name is asked, so the client's <c>http.client.*</c> instruments record on a meter
/// nothing subscribes to and are never exported.
/// </summary>
/// <remarks>
/// Registered as a singleton under its own type, never as <see cref="IMeterFactory"/>: as that it
/// would replace the host's factory for every client. No service that runs discovery subscribes
/// <see cref="MeterName"/>, by name or by a wildcard.
/// </remarks>
internal sealed class UnexportedMeterFactory : IMeterFactory
{
    /// <summary>The name of the one meter this factory hands out.</summary>
    public const string MeterName = "Kmg.Lumini.LeadGenSearch.SocialDiscovery.Transport";

    private readonly Meter meter;

    public UnexportedMeterFactory()
    {
        meter = new Meter(new MeterOptions(MeterName) { Scope = this });
    }

    /// <summary>Returns the factory's one meter; <paramref name="options"/>' name is ignored.</summary>
    public Meter Create(MeterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return meter;
    }

    /// <summary>Disposes the factory's meter.</summary>
    public void Dispose() => meter.Dispose();
}
