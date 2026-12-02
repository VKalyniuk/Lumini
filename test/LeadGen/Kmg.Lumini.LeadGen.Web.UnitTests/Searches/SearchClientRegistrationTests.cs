using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.UnitTests.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchClientRegistrationTests
{
    private const string Origin = "https://leadgen.test/";

    // The end of every pipeline: counts what arrives and fails in transport, as a dropped
    // connection would.
    private sealed class FailingPrimary : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            throw new HttpRequestException("The connection was reset.");
        }
    }

    // Wraps the container's factory to see which named client each SDK client is built on.
    private sealed class RecordingFactory(IHttpClientFactory inner) : IHttpClientFactory
    {
        public List<(string Name, HttpClient Client)> Created { get; } = [];

        public HttpClient CreateClient(string name)
        {
            var client = inner.CreateClient(name);
            Created.Add((name, client));
            return client;
        }
    }

    [Fact]
    public async Task SearchClient_Callback_Uses210SecondTimeoutAndSessionHandlerOnly()
    {
        var primary = new FailingPrimary();
        var services = new ServiceCollection();
        services.AddSingleton<ISessionTokenStore>(new InMemorySessionTokenStore("the-token"));
        services.AddTransient<SessionTokenHandler>();
        services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => primary));

        // As Program.cs wires them.
        services.AddAccessSdk<SessionTokenHandler>(Origin);
        services.AddSearchPages(Origin);

        // One Search client, one run state.
        services.Count(descriptor => descriptor.ServiceType == typeof(ISearchApi)).ShouldBe(1);
        services.Count(descriptor => descriptor.ServiceType == typeof(SearchRunState)).ShouldBe(1);

        var factory = services.Last(descriptor => descriptor.ServiceType == typeof(IHttpClientFactory));
        RecordingFactory? recording = null;
        services.AddSingleton<IHttpClientFactory>(sp =>
            recording = new RecordingFactory((IHttpClientFactory)factory.ImplementationFactory!(sp)));
        using var provider = services.BuildServiceProvider();

        // The run's timeout on the Search client; the Access clients keep the default.
        var search = provider.GetRequiredService<ISearchApi>();
        var (searchName, searchClient) = recording.ShouldNotBeNull().Created.Last();
        searchClient.Timeout.ShouldBe(TimeSpan.FromSeconds(210));
        SearchClientRegistration.Timeout.ShouldBe(TimeSpan.FromSeconds(210));

        provider.GetRequiredService<IUserApi>();
        recording.Created.Last().Client.Timeout.ShouldBe(TimeSpan.FromSeconds(100));

        // Between the client and the network: the session handler and nothing else - no retry.
        var handlers = new List<Type>();
        HttpMessageHandler? handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(searchName);
        while (handler is DelegatingHandler delegating)
        {
            handlers.Add(delegating.GetType());
            handler = delegating.InnerHandler;
        }

        handlers.Where(type => type.Assembly != typeof(IHttpClientFactory).Assembly).ShouldBe([typeof(SessionTokenHandler)]);
        handler.ShouldBeSameAs(primary);

        // A run that fails in transport reaches the network once, with the session token.
        await Should.ThrowAsync<Exception>(() => search.RunAsync(
            new RunSearchCommand { Query = "bakery", Location = "Lviv" },
            TestContext.Current.CancellationToken));

        var sent = primary.Requests.ShouldHaveSingleItem();
        sent.Method.ShouldBe(HttpMethod.Post);
        sent.RequestUri.ShouldBe(new Uri("https://leadgen.test/api/searches"));
        sent.Headers.Authorization.ShouldNotBeNull().Parameter.ShouldBe("the-token");
    }

    [Fact]
    public async Task ResourceClients_SearchAndLead_ApplyTimeoutOnlyToSearchAndKeepSessionHandler()
    {
        var primary = new FailingPrimary();
        var services = new ServiceCollection();
        services.AddSingleton<ISessionTokenStore>(new InMemorySessionTokenStore("the-token"));
        services.AddTransient<SessionTokenHandler>();
        services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => primary));

        // As Program.cs wires them: one registration covers both resources, each once.
        services.AddAccessSdk<SessionTokenHandler>(Origin);
        services.AddSearchPages(Origin);
        services.Count(descriptor => descriptor.ServiceType == typeof(ISearchApi)).ShouldBe(1);
        services.Count(descriptor => descriptor.ServiceType == typeof(ILeadApi)).ShouldBe(1);

        var factory = services.Last(descriptor => descriptor.ServiceType == typeof(IHttpClientFactory));
        RecordingFactory? recording = null;
        services.AddSingleton<IHttpClientFactory>(sp =>
            recording = new RecordingFactory((IHttpClientFactory)factory.ImplementationFactory!(sp)));
        using var provider = services.BuildServiceProvider();

        // The run's timeout on the Search client, chosen by its resource address ...
        provider.GetRequiredService<ISearchApi>();
        var (_, searchClient) = recording.ShouldNotBeNull().Created.Last();
        searchClient.BaseAddress.ShouldBe(new Uri("https://leadgen.test/api/searches"));
        searchClient.Timeout.ShouldBe(TimeSpan.FromSeconds(210));

        // ... and the factory default on the Lead client.
        var leads = provider.GetRequiredService<ILeadApi>();
        var (leadName, leadClient) = recording.Created.Last();
        leadClient.BaseAddress.ShouldBe(new Uri("https://leadgen.test/api/leads"));
        leadClient.Timeout.ShouldBe(TimeSpan.FromSeconds(100));

        // Between the Lead client and the network: the session handler and nothing else - no retry.
        var handlers = new List<Type>();
        HttpMessageHandler? handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(leadName);
        while (handler is DelegatingHandler delegating)
        {
            handlers.Add(delegating.GetType());
            handler = delegating.InnerHandler;
        }

        handlers.Where(type => type.Assembly != typeof(IHttpClientFactory).Assembly).ShouldBe([typeof(SessionTokenHandler)]);
        handler.ShouldBeSameAs(primary);

        // A save that fails in transport reaches the network once, with the session token.
        await Should.ThrowAsync<Exception>(() => leads.SaveAsync(
            new SaveLeadCommand { SourceSearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001"), Rank = 1 },
            TestContext.Current.CancellationToken));

        var sent = primary.Requests.ShouldHaveSingleItem();
        sent.Method.ShouldBe(HttpMethod.Post);
        sent.RequestUri.ShouldBe(new Uri("https://leadgen.test/api/leads"));
        sent.Headers.Authorization.ShouldNotBeNull().Parameter.ShouldBe("the-token");
    }
}
