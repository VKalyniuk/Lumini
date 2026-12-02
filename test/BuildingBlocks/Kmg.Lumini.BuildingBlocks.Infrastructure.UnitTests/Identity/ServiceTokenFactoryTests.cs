using System.IdentityModel.Tokens.Jwt;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Identity;

// A service calling on its own behalf says who it is and where it is going, and nothing a
// receiving service could mistake for a person, an application or an organization.
public class ServiceTokenFactoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 11, 9, 0, 0, TimeSpan.Zero);

    private static ServiceTokenOptions Options(string signingKey = "a signing key long enough for HMAC-SHA256 to accept it") =>
        new() { ServiceName = "platform", SigningKey = signingKey };

    private static JwtSecurityToken Minted(ServiceTokenOptions? options = null, string audience = "lumini:access") =>
        new JwtSecurityTokenHandler().ReadJwtToken(
            new ServiceTokenFactory(options ?? Options(), new FakeTimeProvider(Now)).Mint(audience));

    [Fact]
    public void Mint_CarriesTheServiceNameAndItsIssuer()
    {
        var token = Minted();

        token.Claims.Single(claim => claim.Type == "svc").Value.ShouldBe("platform");
        token.Issuer.ShouldBe("lumini:platform");
    }

    [Fact]
    public void Mint_CarriesTheDestinationAudience()
    {
        Minted(audience: "lumini:customer").Audiences.ShouldBe(["lumini:customer"]);
    }

    [Fact]
    public void Mint_CarriesNoPersonApplicationOrOrganization()
    {
        var types = Minted().Claims.Select(claim => claim.Type).ToList();

        types.ShouldNotContain("sub");
        types.ShouldNotContain("idp");
        types.ShouldNotContain("app");
        types.ShouldNotContain("org");
    }

    [Fact]
    public void Mint_ExpiresAfterTheConfiguredLifetime()
    {
        var token = Minted();

        token.ValidTo.ShouldBe(Now.AddMinutes(2).UtcDateTime);
    }

    [Fact]
    public void Mint_WithNoSigningKey_Throws()
    {
        Should.Throw<InvalidOperationException>(() => Minted(Options(signingKey: "")));
    }
}
