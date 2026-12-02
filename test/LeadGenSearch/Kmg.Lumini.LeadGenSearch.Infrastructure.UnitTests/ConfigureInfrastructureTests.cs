using System.Diagnostics.Metrics;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests;

public sealed class ConfigureInfrastructureTests
{
    private static HostApplicationBuilder Builder(Action<HostApplicationBuilder>? before = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:leadgensearch"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=leadgensearch",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672"
        });

        before?.Invoke(builder);
        builder.AddInfrastructure();

        return builder;
    }

    [Fact]
    public async Task AddInfrastructure_MissingApiKey_LogsWarningAndStarts()
    {
        // Spec LG-005, rule 15: no Places:ApiKey is configured, and the service still composes and
        // starts; it only warns. The check is started on its own: the host's other services
        // (the bus, the cache) would need a broker and a server.
        var logs = new CapturingLoggerProvider();
        using var host = Builder(builder => builder.Logging.ClearProviders().AddProvider(logs)).Build();

        var check = host.Services.GetServices<IHostedService>().OfType<PlacesApiKeyCheck>().ShouldHaveSingleItem();
        await check.StartAsync(TestContext.Current.CancellationToken);

        logs.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("Places:ApiKey"));
    }

    [Fact]
    public void PlacesHttpClient_HasNoResilienceHandler()
    {
        // ServiceDefaults gives every client the standard resilience handler; the Places client
        // takes it off, because a retried request would be billed twice (spec LG-005, rule 5).
        using var host = Builder(builder =>
            builder.Services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler())).Build();
        var factory = host.Services.GetRequiredService<IHttpMessageHandlerFactory>();

        Handlers(factory.CreateHandler("any-other-client")).ShouldContain(handler => handler is ResilienceHandler);
        Handlers(factory.CreateHandler(GooglePlacesTextSearch.HttpClientName)).ShouldNotContain(handler => handler is ResilienceHandler);

        var client = host.Services.GetRequiredService<IHttpClientFactory>().CreateClient(GooglePlacesTextSearch.HttpClientName);
        client.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
        client.BaseAddress.ShouldBe(new Uri("https://places.googleapis.com/"));
    }

    [Fact]
    public void WebsiteClient_PrimaryHandler_UsesUnexportedMeterFactory()
    {
        // Spec LG-041, rule 1: the website handler keeps its own factory; HttpClientFactory, which
        // sets the host's factory on a handler that has none, does not replace it.
        using var host = Builder().Build();
        var factory = host.Services.GetRequiredService<IHttpMessageHandlerFactory>();

        var primary = Handlers(factory.CreateHandler(SafeWebsiteHttpClient.HttpClientName)).Last().ShouldBeOfType<SocketsHttpHandler>();

        primary.MeterFactory.ShouldBeSameAs(host.Services.GetRequiredService<UnexportedMeterFactory>());
    }

    [Fact]
    public void UnexportedMeterFactory_IsNotRegisteredAsIMeterFactory()
    {
        // Spec LG-041, rules 1 and 3: as IMeterFactory it would take every client's metrics off.
        using var host = Builder().Build();

        host.Services.GetRequiredService<UnexportedMeterFactory>().ShouldNotBeNull();
        host.Services.GetRequiredService<IMeterFactory>().ShouldNotBeOfType<UnexportedMeterFactory>();
        host.Services.GetServices<IMeterFactory>().ShouldNotContain(meterFactory => meterFactory is UnexportedMeterFactory);
    }

    [Fact]
    public void OtherClient_PrimaryHandler_KeepsFactoryMeterFactory()
    {
        // Spec LG-041, rule 3: any other client still records on the host's factory.
        using var host = Builder().Build();
        var factory = host.Services.GetRequiredService<IHttpMessageHandlerFactory>();

        var primary = Handlers(factory.CreateHandler("any-other-client")).Last().ShouldBeOfType<SocketsHttpHandler>();

        primary.MeterFactory.ShouldBeSameAs(host.Services.GetRequiredService<IMeterFactory>());
    }

    [Fact]
    public void AddInfrastructure_MeterProvider_AppliesDnsLookupView()
    {
        // Spec LG-041, rule 2: a meter provider built over the service's registrations exports
        // dns.lookup.duration with error.type and without the looked-up host. The registrations
        // ConfigureOpenTelemetryMeterProvider adds are copied by name: their type is internal.
        var builder = Builder();
        var configurations = builder.Services
            .Where(service => service.ServiceType.FullName == "OpenTelemetry.Metrics.IConfigureMeterProviderBuilder")
            .ToList();
        configurations.ShouldNotBeEmpty();
        var exporter = new CapturingMetricExporter();

        using (var provider = OpenTelemetry.Sdk.CreateMeterProviderBuilder()
            .ConfigureServices(services =>
            {
                foreach (var configuration in configurations)
                    services.Add(configuration);
            })
            .AddMeter("System.Net.NameResolution")
            .AddReader(new BaseExportingMetricReader(exporter))
            .Build())
        {
            using var meter = new Meter("System.Net.NameResolution");
            var lookups = meter.CreateHistogram<double>("dns.lookup.duration", unit: "s");
            lookups.Record(
                0.25,
                new KeyValuePair<string, object?>("dns.question.name", "shop.example.com"),
                new KeyValuePair<string, object?>("error.type", "host_not_found"));

            provider.ForceFlush().ShouldBeTrue();
        }

        var points = exporter.Points.Where(point => point.Instrument == "dns.lookup.duration").ToList();
        points.ShouldNotBeEmpty();
        points.ShouldAllBe(point => point.TagKeys.All(key => key == "error.type"));
        points.ShouldContain(point => point.TagKeys.SequenceEqual(new[] { "error.type" }));
    }

    private sealed class CapturingMetricExporter : BaseExporter<Metric>
    {
        public List<(string Instrument, string[] TagKeys)> Points { get; } = [];

        public override ExportResult Export(in Batch<Metric> batch)
        {
            foreach (var metric in batch)
            {
                foreach (ref readonly var point in metric.GetMetricPoints())
                {
                    var keys = new List<string>();
                    foreach (var tag in point.Tags)
                        keys.Add(tag.Key);

                    Points.Add((metric.Name, keys.ToArray()));
                }
            }

            return ExportResult.Success;
        }
    }

    private static List<HttpMessageHandler> Handlers(HttpMessageHandler handler)
    {
        var chain = new List<HttpMessageHandler>();
        for (HttpMessageHandler? current = handler; current is not null; current = (current as DelegatingHandler)?.InnerHandler)
        {
            chain.Add(current);
        }

        return chain;
    }
}
