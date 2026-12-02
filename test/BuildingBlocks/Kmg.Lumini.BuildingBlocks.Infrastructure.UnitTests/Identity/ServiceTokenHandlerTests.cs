using System.IdentityModel.Tokens.Jwt;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Identity;

// The SDK says where it goes; the handler only reads it. A client registered for an SDK whose
// marker says nothing fails loudly, naming the marker, rather than sending a token for nowhere.
public class ServiceTokenHandlerTests
{
    [ServiceAudience("access")]
    public interface IAccessLikeApi : IKmgHttpClient;

    public interface IUndeclaredApi : IKmgHttpClient;

    private sealed class Recorder : HttpMessageHandler
    {
        public List<HttpRequestMessage> Sent { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add(request);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private static (HttpClient Client, Recorder Recorder, FakeTimeProvider Clock) Client<TClient>()
        where TClient : IKmgHttpClient
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 10, 11, 9, 0, 0, TimeSpan.Zero));
        var factory = new ServiceTokenFactory(
            new ServiceTokenOptions { ServiceName = "platform", SigningKey = "a signing key long enough for HMAC-SHA256 to accept it" },
            clock);
        var recorder = new Recorder();
        var handler = new ServiceTokenHandler<TClient>(factory) { InnerHandler = recorder };

        return (new HttpClient(handler) { BaseAddress = new Uri("http://accessapi/") }, recorder, clock);
    }

    private static JwtSecurityToken TokenOf(HttpRequestMessage request) =>
        new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);

    [Fact]
    public async Task SendAsync_AttachesAServiceTokenForTheAudienceItsMarkerDeclares()
    {
        var (client, recorder, _) = Client<IAccessLikeApi>();

        await client.GetAsync("api/applications", TestContext.Current.CancellationToken);

        var request = recorder.Sent.Single();
        request.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        TokenOf(request).Audiences.ShouldBe(["lumini:access"]);
        TokenOf(request).Claims.Single(claim => claim.Type == "svc").Value.ShouldBe("platform");
    }

    [Fact]
    public async Task SendAsync_MintsAFreshTokenForEachRequest()
    {
        var (client, recorder, clock) = Client<IAccessLikeApi>();

        await client.GetAsync("api/applications", TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromMinutes(5));
        await client.GetAsync("api/applications", TestContext.Current.CancellationToken);

        TokenOf(recorder.Sent[1]).ValidTo.ShouldBeGreaterThan(TokenOf(recorder.Sent[0]).ValidTo);
    }

    [Fact]
    public async Task SendAsync_WithAMarkerDeclaringNoAudience_ThrowsNamingTheMarker()
    {
        var (client, _, _) = Client<IUndeclaredApi>();

        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => client.GetAsync("api/anything", TestContext.Current.CancellationToken));

        thrown.Message.ShouldContain(nameof(IUndeclaredApi));
    }
}
