using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Auth;

public class ConfigureAuthTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid HeadOffice = new("0a000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("application", "Bff:ApplicationId")]
    [InlineData("connection", "'bff'")]
    public void ConfigureAuth_MissingApplicationOrConnection_RefusesStartup(string missing, string named)
    {
        // Spec LG-006, rule 8. Empty builder on purpose - no appsettings, no environment
        // variables, nothing that could supply a setting behind the test's back. The refusal
        // comes while composing, as in Program.cs, before a host has started.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        var settings = new Dictionary<string, string?>
        {
            ["Bff:ApplicationId"] = LeadGenApplication.ToString(),
            ["ConnectionStrings:bff"] = "Host=localhost;Database=lumini;Username=lumini;Password=password"
        };
        settings.Remove(missing == "application" ? "Bff:ApplicationId" : "ConnectionStrings:bff");
        builder.Configuration.AddInMemoryCollection(settings);

        var thrown = Should.Throw<InvalidOperationException>(() =>
        {
            builder.AddBffInfrastructure();
            builder.AddBffAuth();
        });

        thrown.Message.ShouldContain(named);
    }

    private static Session Session() =>
        SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: LeadGenApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: HeadOffice,
            now: Now);

    [Theory]
    [InlineData(false, "access")]
    [InlineData(true, "access")]
    [InlineData(false, "leadgensearch")]
    [InlineData(true, "leadgensearch")]
    public async Task CallerToken_AnonymousOrSignedIn_StripsBearerAndUsesDestinationClaims(bool signedIn, string clusterId)
    {
        // Spec LG-006, rule 7. The browser's session token is consumed by the BFF and never
        // forwarded: anonymous requests go on with no Authorization at all, signed-in ones with
        // a caller token for the route's own service.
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

        if (signedIn)
        {
            scope.ServiceProvider.GetRequiredService<CurrentSession>().Value = Session();
        }

        var transforms = new TransformBuilderContext
        {
            Services = provider,
            Route = new RouteConfig { RouteId = $"{clusterId}-route", ClusterId = clusterId }
        };
        transforms.AddCallerToken();

        var proxyRequest = new HttpRequestMessage(HttpMethod.Get, "http://destination/api/anything");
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

        if (!signedIn)
        {
            proxyRequest.Headers.Authorization.ShouldBeNull();
            return;
        }

        proxyRequest.Headers.Authorization.ShouldNotBeNull().Parameter.ShouldNotBe("the-browser-session-token");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(proxyRequest.Headers.Authorization.Parameter);
        token.Audiences.ShouldBe([$"lumini:{clusterId}"]);
        token.Subject.ShouldBe(Dana.ToString());
        token.Claims.Single(claim => claim.Type == CallerTokenFactory.ApplicationClaim).Value.ShouldBe(LeadGenApplication.ToString());
        token.Claims.Single(claim => claim.Type == CallerTokenFactory.ActiveOrganizationClaim).Value.ShouldBe(HeadOffice.ToString());
    }
}
