using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.Access.Sdk.Gate.UnitTests;

// Access answers about the caller the token names, so the call a service makes on a cache miss
// has to carry the token the request arrived with - and nothing when it arrived with none.
public class ForwardCallerTokenHandlerTests
{
    private sealed class Capturing : HttpMessageHandler
    {
        public HttpRequestMessage? Sent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent = request;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private static async Task<HttpRequestMessage> Send(string? inboundAuthorization)
    {
        var httpContext = new DefaultHttpContext();
        if (inboundAuthorization is not null)
        {
            httpContext.Request.Headers.Authorization = inboundAuthorization;
        }

        var capturing = new Capturing();
        var handler = new ForwardCallerTokenHandler(new HttpContextAccessor { HttpContext = httpContext })
        {
            InnerHandler = capturing
        };

        using var invoker = new HttpMessageInvoker(handler);
        await invoker.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "http://accessapi/api/authorization/me/context"),
            TestContext.Current.CancellationToken);

        return capturing.Sent!;
    }

    [Fact]
    public async Task ForwardCallerTokenHandler_CopiesTheInboundAuthorizationHeader()
    {
        var sent = await Send("Bearer the.minted.token");

        sent.Headers.Authorization.ShouldNotBeNull();
        sent.Headers.Authorization.Scheme.ShouldBe("Bearer");
        sent.Headers.Authorization.Parameter.ShouldBe("the.minted.token");
    }

    [Fact]
    public async Task ForwardCallerTokenHandler_WithNoInboundHeader_SendsNone()
    {
        var sent = await Send(inboundAuthorization: null);

        sent.Headers.Authorization.ShouldBeNull();
    }
}
