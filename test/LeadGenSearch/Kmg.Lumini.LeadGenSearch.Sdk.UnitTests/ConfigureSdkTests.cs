using System.Net;
using System.Text;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGenSearch.Sdk.UnitTests;

public class ConfigureSdkTests
{
    private const string BaseUrl = "http://leadgensearchapi/";

    private static readonly Guid SearchId = Guid.Parse("6f1c2a8e-3b4d-4e5f-8a9b-0c1d2e3f4a5b");

    // Records every request that reaches the end of the pipeline and answers with a partial run.
    private sealed class RecordingPrimary(List<string> trail) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add("primary");
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!, body));

            var json = $$"""{"isSuccess":true,"data":{"id":"{{SearchId}}","status":"partial","incompleteReason":"timeout","results":[]},"statusCode":200}""";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }

    // The handler the overload attaches by type, resolved from the container.
    private sealed class SessionHandler(List<string> trail) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add("delegating");
            return base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class CallbackHandler(List<string> trail) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            trail.Add("callback");
            return base.SendAsync(request, cancellationToken);
        }
    }

    [Fact]
    public async Task RegisterSearchClient_Callback_PreservesResourcePathSerializationAndSingleRegistration()
    {
        var trail = new List<string>();
        var primary = new RecordingPrimary(trail);
        var services = new ServiceCollection();
        services.AddSingleton(trail);
        services.AddTransient<SessionHandler>();
        services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => primary));
        var configured = new List<string>();

        services.AddLeadGenSearchSdk<SessionHandler>(BaseUrl, builder =>
        {
            configured.Add(builder.Name);
            builder.AddHttpMessageHandler(() => new CallbackHandler(trail));
        });

        // One callback per resource client (searches and leads), each its own named client, and
        // the Search client registered exactly once.
        configured.Count.ShouldBe(2);
        configured.Distinct().Count().ShouldBe(2);
        services.Count(descriptor => descriptor.ServiceType == typeof(ISearchApi)).ShouldBe(1);
        services.Count(descriptor => descriptor.ServiceType == typeof(ILeadApi)).ShouldBe(1);

        using var provider = services.BuildServiceProvider();
        var search = provider.GetRequiredService<ISearchApi>();

        var run = await search.RunAsync(
            new RunSearchCommand { Query = "bakery", Location = "Lviv" },
            TestContext.Current.CancellationToken);

        primary.Requests.Count.ShouldBe(1);
        primary.Requests[0].Method.ShouldBe(HttpMethod.Post);
        primary.Requests[0].Uri.ToString().ShouldBe("http://leadgensearchapi/api/searches");
        primary.Requests[0].Body.ShouldBe("{\"organizationId\":null,\"query\":\"bakery\",\"location\":\"Lviv\"}");

        // Shared serialization: camelCase string enums read back into the SDK's own types.
        run.IsSuccess.ShouldBeTrue();
        run.Data.ShouldNotBeNull();
        run.Data.Id.ShouldBe(SearchId);
        run.Data.Status.ShouldBe(SearchStatus.Partial);
        run.Data.IncompleteReason.ShouldBe(IncompleteReason.Timeout);

        // The session handler runs once, before the callback's handler.
        trail.ShouldBe(["delegating", "callback", "primary"]);
    }
}
