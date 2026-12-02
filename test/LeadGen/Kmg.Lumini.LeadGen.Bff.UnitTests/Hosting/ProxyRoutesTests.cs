using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Kmg.Lumini.LeadGen.Bff.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Model;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Hosting;

// Spec LG-006, rules 7 and 10. The browser reaches exactly the method/path pairs the spec
// declares, and nothing below them: a wildcard would hand it Access resources only the BFF or
// another service may call. Anything else under /api is a 404, never the SPA's index.html.
public class ProxyRoutesTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid HeadOffice = new("0a000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    // The BFF's own appsettings.json, copied next to this assembly by the project reference.
    private static IConfiguration Settings() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
            .Build();

    // Read the way the proxy reads it, so a key the proxy would not bind fails here.
    private static IProxyConfig ProxyConfig()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddReverseProxy().LoadFromConfig(Settings().GetSection("ReverseProxy"));

        return services.BuildServiceProvider().GetRequiredService<IProxyConfigProvider>().GetConfig();
    }

    [Fact]
    public void ProxyRoutes_MethodAndPath_AdmitOnlyDeclaredResources()
    {
        var config = ProxyConfig();

        var routes = config.Routes
            .Select(route => (
                Methods: string.Join(",", route.Match.Methods!.Order()),
                route.Match.Path,
                route.ClusterId))
            .ToList();

        routes.ShouldBe(
            [
                ("GET", "/api/users/me", "access"),
                ("GET", "/api/users/me/organizations", "access"),
                ("GET", "/api/users/me/organizations/children", "access"),
                ("GET", "/api/users/me/organizations/{organizationId:guid}/path", "access"),
                ("GET", "/api/users/me/organizations/search", "access"),
                ("GET,POST", "/api/searches", "leadgensearch"),
                ("GET", "/api/searches/{id:guid}", "leadgensearch"),
                ("POST", "/api/searches/{id:guid}/results/{rank:int}/social-discovery", "leadgensearch"),
                ("GET", "/api/searches/capabilities", "leadgensearch"),
                ("GET", "/api/searches/allowance", "leadgensearch"),
                ("GET,POST", "/api/leads", "leadgensearch"),
                ("DELETE,GET,PUT", "/api/leads/{id:guid}", "leadgensearch")
            ],
            ignoreOrder: true);

        // No wildcard descendants, and no host or header match that could widen a route.
        config.Routes.ShouldAllBe(route => !route.Match.Path!.Contains('*') && route.Match.Hosts == null && route.Match.Headers == null);

        // Each cluster reaches its service's AppHost resource by service discovery; the cluster
        // id is also the caller token's audience.
        config.Clusters.Select(cluster => (cluster.ClusterId, cluster.Destinations!.Single().Value.Address))
            .ShouldBe([("access", "http://accessapi"), ("leadgensearch", "http://leadgensearchapi")], ignoreOrder: true);
    }

    [Fact]
    public void ProxyConfiguration_SearchCluster_Has180SecondActivityTimeoutWithoutReplay()
    {
        var cluster = ProxyConfig().Clusters.Single(cluster => cluster.ClusterId == "leadgensearch");

        // An activity timeout - the longest the proxy waits without a byte - sized for the
        // backend's 120-second default. Not a total deadline.
        cluster.HttpRequest.ShouldNotBeNull().ActivityTimeout.ShouldBe(TimeSpan.FromSeconds(180));

        // YARP forwards each request once, through its own client rather than one from the
        // factory ServiceDefaults gives resilience to. Nothing here adds a second attempt: no
        // client settings, no health checks to fail over on, one destination.
        cluster.HttpClient.ShouldBeNull();
        cluster.HealthCheck.ShouldBeNull();
        cluster.Destinations!.Count.ShouldBe(1);
        cluster.HttpRequest.Version.ShouldBeNull();

        // The Access cluster keeps the proxy's default.
        ProxyConfig().Clusters.Single(cluster => cluster.ClusterId == "access").HttpRequest.ShouldBeNull();
    }

    // Spec LG-009, rule 15. Each declared Lead method and path selects a proxy route to the
    // LeadGenSearch cluster, whose caller token is minted for that service's audience.
    [Theory]
    [InlineData("GET", "/api/leads")]
    [InlineData("POST", "/api/leads")]
    [InlineData("GET", "/api/leads/0c000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", "/api/leads/0c000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/leads/0c000000-0000-0000-0000-000000000001")]
    public async Task ProxyRoutes_LeadMethodsAndPaths_ReachOnlyLeadGenSearch(string method, string path)
    {
        var endpoint = await SelectEndpoint(method, path);

        var route = endpoint.Metadata.GetMetadata<RouteModel>().ShouldNotBeNull().Config;
        route.ClusterId.ShouldBe("leadgensearch");
        CallerTokenAudience.ForRoute(route).ShouldBe("lumini:leadgensearch");
    }

    // Spec LG-009, rule 15. Nothing below or beside the declared Lead paths is forwarded: the
    // /api fallback answers it with a 404, never the SPA.
    [Theory]
    [InlineData("GET", "/api/leads/0c000000-0000-0000-0000-000000000001/notes")]
    [InlineData("GET", "/api/leads/0c000000-0000-0000-0000-000000000001/source/search")]
    [InlineData("GET", "/api/leads/not-a-guid")]
    [InlineData("GET", "/api/leads/batch")]
    [InlineData("POST", "/api/leads/0c000000-0000-0000-0000-000000000001")]
    [InlineData("PATCH", "/api/leads/0c000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", "/api/leads")]
    [InlineData("DELETE", "/api/leads")]
    public async Task ProxyRoutes_UnknownLeadSubpaths_AreNotForwarded(string method, string path)
    {
        var endpoint = await SelectEndpoint(method, path);

        endpoint.Metadata.GetMetadata<RouteModel>().ShouldBeNull();
        endpoint.RoutePattern.RawText.ShouldBe(ApiFallback.Pattern);
    }

    // Spec LG-011, R2 and R8. Exactly GET /api/searches/capabilities is forwarded to the
    // LeadGenSearch cluster, with the browser's bearer replaced by a caller token for that
    // service; no other method and nothing below the path is forwarded.
    [Fact]
    public async Task ProxyRoutes_Capabilities_OnlyExactGetReplacesBearerAndForwards()
    {
        var endpoint = await SelectEndpoint("GET", "/api/searches/capabilities");

        var route = endpoint.Metadata.GetMetadata<RouteModel>().ShouldNotBeNull().Config;
        route.ClusterId.ShouldBe("leadgensearch");

        var services = new ServiceCollection();
        services.AddSingleton(new CallerTokenOptions
        {
            Issuer = "lumini:bff",
            SigningKey = "a signing key long enough for HMAC-SHA256 to accept it"
        });
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        services.AddSingleton<CallerTokenFactory>();
        services.AddScoped<CurrentSession>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentSession>().Value = SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: LeadGenApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: HeadOffice,
            now: Now);

        var transforms = new TransformBuilderContext { Services = provider, Route = route };
        transforms.AddCallerToken();

        var proxyRequest = new HttpRequestMessage(HttpMethod.Get, "http://leadgensearchapi/api/searches/capabilities");
        proxyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "the-browser-session-token");
        var context = new RequestTransformContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider },
            ProxyRequest = proxyRequest
        };

        foreach (var transform in transforms.RequestTransforms)
        {
            await transform.ApplyAsync(context);
        }

        proxyRequest.Headers.Authorization.ShouldNotBeNull().Parameter.ShouldNotBe("the-browser-session-token");
        new JwtSecurityTokenHandler().ReadJwtToken(proxyRequest.Headers.Authorization.Parameter)
            .Audiences.ShouldBe(["lumini:leadgensearch"]);

        // Any other method, or anything below or beside the exact path, reaches the /api fallback.
        foreach (var (method, path) in new[]
                 {
                     ("POST", "/api/searches/capabilities"),
                     ("PUT", "/api/searches/capabilities"),
                     ("DELETE", "/api/searches/capabilities"),
                     ("GET", "/api/searches/capabilities/run"),
                     ("GET", "/api/searches/capabilities/0b000000-0000-0000-0000-000000000001"),
                     ("GET", "/api/searches/capability"),
                     ("GET", "/api/searches/policy")
                 })
        {
            var other = await SelectEndpoint(method, path);

            other.Metadata.GetMetadata<RouteModel>().ShouldBeNull();
            other.RoutePattern.RawText.ShouldBe(ApiFallback.Pattern);
        }
    }

    private const string SocialDiscoveryPath =
        "/api/searches/0b000000-0000-0000-0000-000000000001/results/3/social-discovery";

    // Spec LG-015, R10. Exactly POST on one result's social-discovery path is forwarded to the
    // LeadGenSearch cluster; any other method, and anything below, beside or malformed in the
    // path, reaches the /api fallback.
    [Fact]
    public async Task ProxyRoutes_SocialDiscovery_OnlyExactPostCanForward()
    {
        var endpoint = await SelectEndpoint("POST", SocialDiscoveryPath);

        endpoint.Metadata.GetMetadata<RouteModel>().ShouldNotBeNull().Config.ClusterId.ShouldBe("leadgensearch");

        foreach (var (method, path) in new[]
                 {
                     ("GET", SocialDiscoveryPath),
                     ("PUT", SocialDiscoveryPath),
                     ("PATCH", SocialDiscoveryPath),
                     ("DELETE", SocialDiscoveryPath),
                     ("POST", SocialDiscoveryPath + "/run"),
                     ("POST", "/api/searches/0b000000-0000-0000-0000-000000000001/results/3"),
                     ("POST", "/api/searches/0b000000-0000-0000-0000-000000000001/results/3/social-discoveries"),
                     ("POST", "/api/searches/0b000000-0000-0000-0000-000000000001/results/three/social-discovery"),
                     ("POST", "/api/searches/not-a-guid/results/3/social-discovery"),
                     ("POST", "/api/searches/0b000000-0000-0000-0000-000000000001/social-discovery")
                 })
        {
            var other = await SelectEndpoint(method, path);

            other.Metadata.GetMetadata<RouteModel>().ShouldBeNull();
            other.RoutePattern.RawText.ShouldBe(ApiFallback.Pattern);
        }
    }

    // Spec LG-015, R10. The browser's session bearer is consumed here; the request goes on with
    // a caller token for the existing LeadGenSearch audience, as every Search route does.
    [Fact]
    public async Task ProxyRoutes_SocialDiscovery_ReplacesSessionBearerWithExistingAudienceToken()
    {
        var route = (await SelectEndpoint("POST", SocialDiscoveryPath))
            .Metadata.GetMetadata<RouteModel>().ShouldNotBeNull().Config;
        CallerTokenAudience.ForRoute(route).ShouldBe("lumini:leadgensearch");

        var services = new ServiceCollection();
        services.AddSingleton(new CallerTokenOptions
        {
            Issuer = "lumini:bff",
            SigningKey = "a signing key long enough for HMAC-SHA256 to accept it"
        });
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        services.AddSingleton<CallerTokenFactory>();
        services.AddScoped<CurrentSession>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentSession>().Value = SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: LeadGenApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: HeadOffice,
            now: Now);

        var transforms = new TransformBuilderContext { Services = provider, Route = route };
        transforms.AddCallerToken();

        var proxyRequest = new HttpRequestMessage(HttpMethod.Post, "http://leadgensearchapi" + SocialDiscoveryPath);
        proxyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "the-browser-session-token");
        var context = new RequestTransformContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider },
            ProxyRequest = proxyRequest
        };

        foreach (var transform in transforms.RequestTransforms)
        {
            await transform.ApplyAsync(context);
        }

        var token = proxyRequest.Headers.Authorization.ShouldNotBeNull();
        token.Scheme.ShouldBe("Bearer");
        token.Parameter.ShouldNotBe("the-browser-session-token");
        new JwtSecurityTokenHandler().ReadJwtToken(token.Parameter).Audiences.ShouldBe(["lumini:leadgensearch"]);
    }

    // Spec LG-015, R10. Every answer to the discovery POST leaves the BFF with no-store: a
    // success, a safe error from the service, and the proxy's own answer when the service gave
    // none - even when the service said something else. The diagnostics that would record the
    // destination URL's query string stay off, here and deployed.
    [Theory]
    [InlineData(200)]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(null)]
    public async Task ProxyRoutes_SocialDiscoveryResponse_PreservesNoStoreOnSuccessAndError(int? serviceStatus)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddReverseProxy().LoadFromConfig(Settings().GetSection("ReverseProxy"));
        await using var provider = services.BuildServiceProvider();
        var config = provider.GetRequiredService<IProxyConfigProvider>().GetConfig();
        var route = config.Routes.Single(route => route.RouteId == "leadgensearch-search-social-discovery");
        var cluster = config.Clusters.Single(cluster => cluster.ClusterId == route.ClusterId);
        var transformer = provider.GetRequiredService<ITransformBuilder>().Build(route, cluster);

        var http = new DefaultHttpContext();
        using var serviceResponse = serviceStatus is { } status
            ? new HttpResponseMessage((System.Net.HttpStatusCode)status)
            : null;
        if (serviceResponse is not null)
        {
            serviceResponse.Headers.TryAddWithoutValidation("Cache-Control", "public, max-age=60");
            http.Response.StatusCode = serviceStatus!.Value;
        }
        else
        {
            // No answer from the service: the proxy answers itself.
            http.Response.StatusCode = StatusCodes.Status502BadGateway;
        }

        await transformer.TransformResponseAsync(http, serviceResponse, CancellationToken.None);

        http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");

        // Diagnostics: the hosting request log and the forwarder's per-request log, which carry
        // the query string, stay below the configured level.
        var logging = Settings().GetSection("Logging:LogLevel");
        logging["Microsoft.AspNetCore"].ShouldBe("Warning");
        logging["Yarp.ReverseProxy.Forwarder"].ShouldBe("Warning");

        // Deployed: nothing turns them back on, nor the telemetry's query-value redaction off.
        var values = Deployment.FlatYaml.Parse(Deployment.RepositoryFile.Read("deploy/values/leadgen-dev.yaml"));
        values.Keys.ShouldNotContain(key =>
            key.Contains("Logging", StringComparison.OrdinalIgnoreCase)
            || key.Contains("QUERY_REDACTION", StringComparison.OrdinalIgnoreCase));
    }

    // Spec LG-017, R8. Exactly GET /api/searches/allowance is forwarded to the LeadGenSearch
    // cluster, with the browser's bearer replaced by a caller token for that service's audience;
    // every answer leaves the BFF with no-store, even when the service said otherwise or gave
    // none, and the cluster keeps its selective activity timeout.
    [Fact]
    public async Task AllowanceProxy_ExactGet_UsesLeadGenSearchAudienceAndNoStore()
    {
        var route = (await SelectEndpoint("GET", "/api/searches/allowance"))
            .Metadata.GetMetadata<RouteModel>().ShouldNotBeNull().Config;
        route.ClusterId.ShouldBe("leadgensearch");
        CallerTokenAudience.ForRoute(route).ShouldBe("lumini:leadgensearch");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddReverseProxy().LoadFromConfig(Settings().GetSection("ReverseProxy"));
        services.AddSingleton(new CallerTokenOptions
        {
            Issuer = "lumini:bff",
            SigningKey = "a signing key long enough for HMAC-SHA256 to accept it"
        });
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        services.AddSingleton<CallerTokenFactory>();
        services.AddScoped<CurrentSession>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentSession>().Value = SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: LeadGenApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: HeadOffice,
            now: Now);

        var transforms = new TransformBuilderContext { Services = provider, Route = route };
        transforms.AddCallerToken();

        var proxyRequest = new HttpRequestMessage(HttpMethod.Get, "http://leadgensearchapi/api/searches/allowance");
        proxyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "the-browser-session-token");
        var context = new RequestTransformContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider },
            ProxyRequest = proxyRequest
        };

        foreach (var transform in transforms.RequestTransforms)
        {
            await transform.ApplyAsync(context);
        }

        var token = proxyRequest.Headers.Authorization.ShouldNotBeNull();
        token.Scheme.ShouldBe("Bearer");
        token.Parameter.ShouldNotBe("the-browser-session-token");
        new JwtSecurityTokenHandler().ReadJwtToken(token.Parameter).Audiences.ShouldBe(["lumini:leadgensearch"]);

        // The response transforms the proxy builds for this route: no-store on a success, on a
        // safe error from the service, and on the proxy's own answer when the service gave none.
        var config = provider.GetRequiredService<IProxyConfigProvider>().GetConfig();
        var configured = config.Routes.Single(candidate => candidate.RouteId == route.RouteId);
        var cluster = config.Clusters.Single(candidate => candidate.ClusterId == configured.ClusterId);
        var transformer = provider.GetRequiredService<ITransformBuilder>().Build(configured, cluster);

        foreach (int? serviceStatus in new int?[] { 200, 401, 403, 500, null })
        {
            var http = new DefaultHttpContext();
            using var serviceResponse = serviceStatus is { } status
                ? new HttpResponseMessage((System.Net.HttpStatusCode)status)
                : null;
            serviceResponse?.Headers.TryAddWithoutValidation("Cache-Control", "public, max-age=60");
            http.Response.StatusCode = serviceStatus ?? StatusCodes.Status502BadGateway;

            await transformer.TransformResponseAsync(http, serviceResponse, CancellationToken.None);

            http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        }

        // The Search cluster's activity timeout, not a total deadline, still applies.
        cluster.HttpRequest.ShouldNotBeNull().ActivityTimeout.ShouldBe(TimeSpan.FromSeconds(180));
    }

    // Spec LG-017, R8. Any other method on the allowance path, and anything below, beside or
    // malformed near it, reaches the /api fallback and is never forwarded.
    [Theory]
    [InlineData("POST", "/api/searches/allowance")]
    [InlineData("PUT", "/api/searches/allowance")]
    [InlineData("PATCH", "/api/searches/allowance")]
    [InlineData("DELETE", "/api/searches/allowance")]
    [InlineData("GET", "/api/searches/allowance/0b000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/searches/allowance/today")]
    [InlineData("GET", "/api/searches/allowances")]
    [InlineData("GET", "/api/searches/0b000000-0000-0000-0000-000000000001/allowance")]
    public async Task AllowanceProxy_WrongMethodOrDescendant_FallsBackWithoutForwarding(string method, string path)
    {
        var endpoint = await SelectEndpoint(method, path);

        endpoint.Metadata.GetMetadata<RouteModel>().ShouldBeNull();
        endpoint.RoutePattern.RawText.ShouldBe(ApiFallback.Pattern);
    }

    // The endpoint routing chooses for a request, in Program.cs's endpoint order, without
    // running it.
    private static async Task<RouteEndpoint> SelectEndpoint(string method, string path)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddReverseProxy().LoadFromConfig(Settings().GetSection("ReverseProxy"));
        await using var app = builder.Build();
        app.UseRouting();
        app.MapReverseProxy();
        app.MapApiFallback();
        app.MapSpaEntryPoint();
        app.Use((HttpContext _, RequestDelegate _) => Task.CompletedTask);

        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = method;
        context.Request.Path = path;

        await ((IApplicationBuilder)app).Build()(context);

        return context.GetEndpoint().ShouldBeOfType<RouteEndpoint>();
    }

    [Theory]
    [InlineData("GET", "/api/unknown")]
    [InlineData("GET", "/api/credentials/verify")]
    [InlineData("GET", "/api/authorization/organizations")]
    [InlineData("PUT", "/api/users/me/active-organization")]
    [InlineData("GET", "/api/applications/a2000000-0000-0000-0000-000000000003/exists")]
    [InlineData("GET", "/api/users/me/organizations/not-a-guid/path")]
    [InlineData("GET", "/api/searches/not-a-guid")]
    [InlineData("DELETE", "/api/searches")]
    [InlineData("POST", "/api/searches/0b000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", "/api/users/me")]
    public async Task ApiFallback_UnknownOrWrongMethod_NeverReturnsSpaHtml(string method, string path)
    {
        // Program.cs's endpoint order: the proxy, the /api fallback, then the SPA entry point.
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddReverseProxy().LoadFromConfig(Settings().GetSection("ReverseProxy"));
        await using var app = builder.Build();
        app.UseRouting();
        app.MapReverseProxy();
        app.MapApiFallback();
        app.MapSpaEntryPoint();

        // Stops once routing has chosen; the chosen endpoint is run below, on its own.
        app.Use((HttpContext _, RequestDelegate _) => Task.CompletedTask);

        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = method;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();

        await ((IApplicationBuilder)app).Build()(context);

        // Selected, not forwarded and not the SPA: the fallback answers it.
        var endpoint = context.GetEndpoint().ShouldBeOfType<RouteEndpoint>();
        endpoint.RoutePattern.RawText.ShouldBe(ApiFallback.Pattern);

        await endpoint.RequestDelegate!(context);
        context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        (context.Response.ContentType ?? string.Empty).ShouldNotContain("html");
    }
}
