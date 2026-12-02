using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Refit;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Auth;

// Spec LG-006, rule 9. ServiceDefaults gives every factory client the standard resilience
// handler, which retries a POST that met a 5xx. The BFF's Access clients carry passwords and
// one-time tokens, so they take it off - and keep the caller token and service discovery.
public class CredentialClientTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    // Every request answered with the transient failure a retry policy acts on.
    private sealed class Recorder : HttpMessageHandler
    {
        public List<HttpRequestMessage> Sent { get; } = [];

        // As sent: service discovery puts the logical address back once the call returns.
        public List<Uri> Addresses { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add(request);
            Addresses.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { RequestMessage = request });
        }
    }

    // Composed as Program.cs composes it: ServiceDefaults first, then the BFF's auth. Access is
    // found through configuration-based service discovery, as in k3s.
    private static ServiceProvider Compose(Recorder recorder)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:ApplicationId"] = LeadGenApplication.ToString(),
            ["CallerToken:Issuer"] = "lumini:bff",
            ["CallerToken:SigningKey"] = "a signing key long enough for HMAC-SHA256 to accept it",
            ["Services:accessapi:http:0"] = "http://access.test:8080"
        });
        builder.AddServiceDefaults();
        builder.AddBffAuth();
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        builder.Services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => recorder));

        return builder.Services.BuildServiceProvider();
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

    [Fact]
    public async Task CredentialClient_TransientFailure_DoesNotReplayPost()
    {
        var recorder = new Recorder();
        await using var services = Compose(recorder);
        var credentials = services.GetRequiredService<ICredentialApi>();

        try
        {
            await credentials.VerifyAsync(
                new VerifyCredentialCommand { Email = "dana@example.test", Password = "a password", ApplicationId = LeadGenApplication },
                TestContext.Current.CancellationToken);
        }
        catch (ApiException)
        {
            // The 503 itself is the caller's to report; only how often it was sent matters here.
        }

        recorder.Sent.Count.ShouldBe(1);
        recorder.Sent[0].Method.ShouldBe(HttpMethod.Post);
    }

    [Fact]
    public async Task CredentialClient_ResilienceRemoved_RetainsCallerTokenHandlerAndServiceDiscovery()
    {
        var recorder = new Recorder();
        await using var services = Compose(recorder);
        var factory = services.GetRequiredService<IHttpMessageHandlerFactory>();

        // Off every one of the person's Access clients - found by the names their registrations
        // configure, which Refit derives from the interface; still on the startup check's own
        // client, which keeps its configuration.
        var accessClients = services.GetServices<IConfigureOptions<HttpClientFactoryOptions>>()
            .OfType<ConfigureNamedOptions<HttpClientFactoryOptions>>()
            .Select(options => options.Name ?? string.Empty)
            .Where(name => name.Contains(typeof(IAccessApi).Namespace!))
            .Distinct()
            .ToList();
        accessClients.ShouldContain(name => name.Contains(nameof(ICredentialApi)));

        foreach (var name in accessClients)
        {
            var chain = Handlers(factory.CreateHandler(name));
            chain.ShouldNotContain(handler => handler is ResilienceHandler, name);
            chain.ShouldContain(handler => handler is CallerTokenHandler, name);
            // Service discovery's handler is internal; it is known by name.
            chain.ShouldContain(handler => handler.GetType().Name == "ResolvingHttpDelegatingHandler", name);
        }

        Handlers(factory.CreateHandler(ApplicationCheck.ClientName)).ShouldContain(handler => handler is ResilienceHandler);

        // A request made on somebody's behalf carries their caller token for Access, and goes to
        // the address service discovery resolved for accessapi.
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentSession>().Value = SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: LeadGenApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: null,
            now: Now);
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        try
        {
            await services.GetRequiredService<ICredentialApi>().ChangePasswordAsync(
                new ChangePasswordCommand(),
                TestContext.Current.CancellationToken);
        }
        catch (ApiException)
        {
        }

        var sent = recorder.Sent.ShouldHaveSingleItem();
        recorder.Addresses.Single().Authority.ShouldBe("access.test:8080");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(sent.Headers.Authorization.ShouldNotBeNull().Parameter);
        token.Audiences.ShouldBe(["lumini:access"]);
        token.Subject.ShouldBe(Dana.ToString());
    }
}
