using Kmg.Lumini.LeadGenSearch.Api.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Kmg.Lumini.LeadGenSearch.Api.UnitTests.Endpoints;

public class SearchAllowanceNoStoreTests
{
    /// <summary>A response feature that keeps the start callbacks, so a test can start the response.</summary>
    private sealed class StartableResponse : HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];

        public override void OnStarting(Func<object, Task> callback, object state) => _onStarting.Add((callback, state));

        /// <summary>Runs the callbacks as the server does: in reverse order of registration.</summary>
        public async Task StartAsync()
        {
            for (var i = _onStarting.Count - 1; i >= 0; i--)
            {
                await _onStarting[i].Callback(_onStarting[i].State);
            }
        }
    }

    private static (DefaultHttpContext Http, StartableResponse Response) Http(string method, string path)
    {
        var response = new StartableResponse();
        var features = new FeatureCollection();
        features.Set<IHttpRequestFeature>(new HttpRequestFeature());
        features.Set<IHttpResponseFeature>(response);
        features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(Stream.Null));

        var http = new DefaultHttpContext(features);
        http.Request.Method = method;
        http.Request.Path = path;
        return (http, response);
    }

    [Fact]
    public async Task InvokeAsync_AllowancePathFailures_MarkNoStoreBeforeAuthenticationAndAtStart()
    {
        foreach (var (method, path) in new[]
                 {
                     (HttpMethods.Get, "/api/searches/allowance"),
                     (HttpMethods.Get, "/API/Searches/Allowance/"),
                     (HttpMethods.Post, "/api/searches/allowance"),
                     (HttpMethods.Delete, "/api/searches/allowance"),
                 })
        {
            var (http, response) = Http(method, path);
            string? seenByNext = null;

            await SearchAllowanceNoStore.InvokeAsync(http, context =>
            {
                // Authentication, authorization, binding and the endpoint all run behind this
                // point; one that answers with a failure may first clear the headers.
                seenByNext = context.Response.Headers.CacheControl;
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.CacheControl = "public, max-age=60";
                return Task.CompletedTask;
            });
            await response.StartAsync();

            seenByNext.ShouldBe("no-store");
            http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        }
    }

    [Fact]
    public async Task InvokeAsync_OtherPaths_LeaveCacheControlAlone()
    {
        foreach (var path in new[]
                 {
                     "/api/searches",
                     "/api/searches/capabilities",
                     "/api/searches/5e000000-0000-0000-0000-000000000001",
                     "/api/searches/allowance/extra",
                     "/api/searches/allowances",
                 })
        {
            var (http, response) = Http(HttpMethods.Get, path);

            await SearchAllowanceNoStore.InvokeAsync(http, context =>
            {
                context.Response.Headers.CacheControl = "private";
                return Task.CompletedTask;
            });
            await response.StartAsync();

            http.Response.Headers.CacheControl.ToString().ShouldBe("private");
        }
    }
}
