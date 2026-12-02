using System.Security.Claims;
using Kmg.Lumini.BuildingBlocks.Api.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kmg.Lumini.BuildingBlocks.Api.UnitTests.Identity;

// Each service accepts only tokens minted for it. The one exception - a token another service
// forwards when it asks this one for facts - counts only on the endpoints declared for it, so a
// token minted for Customer opens nothing else in Access.
public class CallerAudienceTests
{
    private const string Access = "lumini:access";
    private const string Customer = "lumini:customer";

    private static JwtBearerOptions BearerOptions(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting =>
                new KeyValuePair<string, string?>(setting.Key, setting.Value)))
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCallerAuthentication(configuration);

        return services.BuildServiceProvider()
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
    }

    private static HttpCallerIdentity IdentityFor(string audience, params AcceptsAudienceAttribute[] accepted)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "dana"),
            new Claim(HttpCallerIdentity.AudienceClaimType, audience)
        ], authenticationType: "TestBearer"));

        var httpContext = new DefaultHttpContext { User = principal };
        httpContext.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(accepted), "test"));

        return new HttpCallerIdentity(
            new HttpContextAccessor { HttpContext = httpContext },
            new CallerTokenValidation(Access));
    }

    [Fact]
    public void AddCallerAuthentication_ValidatesTheConfiguredAudience()
    {
        var parameters = BearerOptions(("CallerToken:Audience", Access)).TokenValidationParameters;

        parameters.ValidateAudience.ShouldBeTrue();
        parameters.ValidAudiences.ShouldContain(Access);
    }

    [Fact]
    public void AddCallerAuthentication_AlsoAcceptsTheAdditionalAudiences()
    {
        var parameters = BearerOptions(
            ("CallerToken:Audience", Access),
            ("CallerToken:AdditionalAudiences:0", Customer)).TokenValidationParameters;

        parameters.ValidAudiences.ShouldBe([Access, Customer], ignoreOrder: true);
    }

    [Fact]
    public void AddCallerAuthentication_WithNoAdditionalAudiences_AcceptsOnlyItsOwn()
    {
        var parameters = BearerOptions(("CallerToken:Audience", Customer)).TokenValidationParameters;

        parameters.ValidAudiences.ShouldBe([Customer]);
    }

    [Fact]
    public void AddCallerAuthentication_DoesNotMapInboundClaims()
    {
        // With the mapping on, `sub` arrives renamed, no caller is ever found, and every request
        // is denied - indistinguishable from a working fail-closed system.
        BearerOptions(("CallerToken:Audience", Access)).MapInboundClaims.ShouldBeFalse();
    }

    [Fact]
    public void Current_WithTheOwnAudience_ReturnsTheCaller()
    {
        IdentityFor(Access).Current.ShouldNotBeNull();
    }

    [Fact]
    public void Current_WithAnAdditionalAudienceOnAnEndpointAcceptingIt_ReturnsTheCaller()
    {
        IdentityFor(Customer, new AcceptsAudienceAttribute(Customer)).Current.ShouldNotBeNull();
    }

    [Fact]
    public void Current_WithAnAdditionalAudienceOnAnEndpointNotAcceptingIt_ReturnsNull()
    {
        IdentityFor(Customer).Current.ShouldBeNull();
    }

    [Fact]
    public void AddCallerAuthentication_WithServiceIssuers_AcceptsThemBesideTheBffIssuer()
    {
        var parameters = BearerOptions(
            ("CallerToken:Issuer", "lumini:bff"),
            ("CallerToken:Audience", Access),
            ("CallerToken:ServiceIssuers:0", "lumini:platform")).TokenValidationParameters;

        parameters.ValidateIssuer.ShouldBeTrue();
        parameters.ValidIssuers.ShouldBe(["lumini:bff", "lumini:platform"], ignoreOrder: true);
    }

    [Fact]
    public void AddCallerAuthentication_WithNoServiceIssuers_AcceptsOnlyTheBffIssuer()
    {
        var parameters = BearerOptions(
            ("CallerToken:Issuer", "lumini:bff"),
            ("CallerToken:Audience", Customer)).TokenValidationParameters;

        parameters.ValidIssuers.ShouldBe(["lumini:bff"]);
    }
}
