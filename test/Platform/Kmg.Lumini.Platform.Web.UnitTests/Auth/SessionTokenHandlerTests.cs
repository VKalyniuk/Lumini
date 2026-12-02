using System.Net;
using Kmg.Lumini.Platform.Web.Auth;

namespace Kmg.Lumini.Platform.Web.UnitTests.Auth;

public class SessionTokenHandlerTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static async Task<HttpRequestMessage> SendThrough(ISessionTokenStore store)
    {
        var inner = new CapturingHandler();
        using var invoker = new HttpMessageInvoker(new SessionTokenHandler(store) { InnerHandler = inner });

        await invoker.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "https://bff.test/api/users/me"),
            TestContext.Current.CancellationToken);

        return inner.Request.ShouldNotBeNull();
    }

    [Fact]
    public async Task SessionTokenHandler_SendAsync_WhenATokenIsHeld_AddsBearerAuthorization()
    {
        var request = await SendThrough(new InMemorySessionTokenStore("the-token"));

        request.Headers.Authorization.ShouldNotBeNull();
        request.Headers.Authorization.Scheme.ShouldBe("Bearer");
        request.Headers.Authorization.Parameter.ShouldBe("the-token");
    }

    [Fact]
    public async Task SessionTokenHandler_SendAsync_WhenNoTokenIsHeld_SendsNoAuthorization()
    {
        var request = await SendThrough(new InMemorySessionTokenStore());

        request.Headers.Authorization.ShouldBeNull();
    }
}
