using System.Diagnostics.Metrics;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-041, rule 1: the website handler's factory hands out one meter of its own, under a
// name nothing subscribes to, and disposes it.
public sealed class UnexportedMeterFactoryTests
{
    [Fact]
    public void Create_AnyName_ReturnsMeterNamedSocialDiscoveryTransport()
    {
        using var factory = new UnexportedMeterFactory();

        var meter = factory.Create(new MeterOptions("System.Net.Http"));

        meter.Name.ShouldBe("Kmg.Lumini.LeadGenSearch.SocialDiscovery.Transport");
        meter.Scope.ShouldBeSameAs(factory);
    }

    [Fact]
    public void Create_CalledTwice_ReturnsSameMeter()
    {
        using var factory = new UnexportedMeterFactory();

        var first = factory.Create(new MeterOptions("System.Net.Http"));
        var second = factory.Create(new MeterOptions("System.Net.NameResolution"));

        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void Dispose_DisposesItsMeter()
    {
        var factory = new UnexportedMeterFactory();
        var meter = factory.Create(new MeterOptions("System.Net.Http"));
        var counter = meter.CreateCounter<long>("probe");
        var completed = new List<Instrument>();

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (ReferenceEquals(instrument.Meter, meter))
                l.EnableMeasurementEvents(instrument);
        };
        listener.MeasurementsCompleted = (instrument, _) => completed.Add(instrument);
        listener.Start();
        counter.Enabled.ShouldBeTrue();

        factory.Dispose();

        completed.ShouldBe([counter]);
        counter.Enabled.ShouldBeFalse();
    }
}
