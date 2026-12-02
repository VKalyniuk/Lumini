using System.Net;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kmg.Lumini.BuildingBlocks.Sdk.UnitTests.HttpClient;

// Registration scans the marker's assembly, so this test assembly is the SDK under test: two
// resources derive from the marker, and every request ends at a recording primary handler, not
// the network.
public interface ITestApi : IKmgHttpClient;

public enum Shade
{
    DeepBlue
}

public sealed record Swatch(string DisplayName, Shade Shade);

[RestResource("swatches")]
public interface ISwatchesApi : ITestApi
{
    [Get("/{id}")]
    Task<Swatch> GetAsync(int id);

    [Post("")]
    Task CreateAsync([Body] Swatch swatch);
}

[RestResource("palettes")]
public interface IPalettesApi : ITestApi
{
    [Get("")]
    Task<Swatch> ListAsync();
}

public class HttpClientConfigurationTests
{
    private const string BaseUrl = "http://accessapi/";

    // Records every request that reaches the end of the pipeline and answers with a swatch.
    private sealed class RecordingPrimary(List<string> trail) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add("primary");
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!, body));

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"displayName\":\"Navy\",\"shade\":\"deepBlue\"}", Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class TrailHandler(List<string> trail, string name) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add(name);
            return base.SendAsync(request, cancellationToken);
        }
    }

    // The handler the overloads attach by type, resolved from the container.
    private sealed class OverloadHandler(List<string> trail) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add("delegating");
            return base.SendAsync(request, cancellationToken);
        }
    }

    private static (ServiceCollection Services, RecordingPrimary Primary, List<string> Trail) Container()
    {
        var trail = new List<string>();
        var primary = new RecordingPrimary(trail);
        var services = new ServiceCollection();
        services.AddSingleton(trail);
        services.AddTransient<OverloadHandler>();
        services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => primary));

        return (services, primary, trail);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RegisterClients_ExistingOverloads_PreserveResourceAddressesAndSerialization(bool withHandler)
    {
        var (services, primary, trail) = Container();
        if (withHandler)
        {
            services.AddApiHttpClientsFor<ITestApi, OverloadHandler>(BaseUrl);
        }
        else
        {
            services.AddApiHttpClientsFor<ITestApi>(BaseUrl);
        }

        using var provider = services.BuildServiceProvider();
        var swatches = provider.GetRequiredService<ISwatchesApi>();
        var palettes = provider.GetRequiredService<IPalettesApi>();

        var read = await swatches.GetAsync(7);
        await swatches.CreateAsync(new Swatch("Navy", Shade.DeepBlue));
        await palettes.ListAsync();

        read.ShouldBe(new Swatch("Navy", Shade.DeepBlue));
        primary.Requests.Select(request => (request.Method, request.Uri.ToString())).ShouldBe(
        [
            (HttpMethod.Get, "http://accessapi/api/swatches/7"),
            (HttpMethod.Post, "http://accessapi/api/swatches"),
            (HttpMethod.Get, "http://accessapi/api/palettes")
        ]);
        primary.Requests[1].Body.ShouldBe("{\"displayName\":\"Navy\",\"shade\":\"deepBlue\"}");
        trail.Count(step => step == "delegating").ShouldBe(withHandler ? 3 : 0);
    }

    [Fact]
    public async Task RegisterClients_Callback_ExecutesOnceAfterDelegatingHandlerRegistration()
    {
        var (services, _, trail) = Container();
        var configured = new List<string>();

        services.AddApiHttpClientsFor<ITestApi, OverloadHandler>(BaseUrl, builder =>
        {
            configured.Add(builder.Name);
            builder.AddHttpMessageHandler(() => new TrailHandler(trail, "callback"));
        });

        // Once per resource client, each its own named client.
        configured.Count.ShouldBe(2);
        configured.Distinct().Count().ShouldBe(2);

        using var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<ISwatchesApi>().GetAsync(7);

        // Handlers run in the order they were added: the delegating handler before the callback's.
        trail.ShouldBe(["delegating", "callback", "primary"]);
    }
}
