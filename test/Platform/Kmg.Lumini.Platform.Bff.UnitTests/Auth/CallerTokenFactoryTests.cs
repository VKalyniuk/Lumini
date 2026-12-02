using System.IdentityModel.Tokens.Jwt;
using Kmg.Lumini.Platform.Bff.Auth;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class CallerTokenFactoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid PlatformApplication = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");

    private static readonly CallerTokenOptions Options = new()
    {
        Issuer = "lumini:bff",
        SigningKey = "a signing key long enough for HMAC-SHA256 to accept it"
    };

    private static readonly Guid HeadOffice = new("0a000000-0000-0000-0000-000000000001");

    private static Session Session(Guid? activeOrganizationId = null) =>
        SessionPolicy.Start(
            sessionId: Guid.Empty,
            userId: Dana,
            applicationId: PlatformApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: activeOrganizationId,
            now: Now);

    private static JwtSecurityToken Minted(
        CallerTokenOptions? options = null,
        Session? session = null,
        string audience = "lumini:access")
    {
        var clock = new FakeTimeProvider(Now);
        var factory = new CallerTokenFactory(options ?? Options, clock);

        return new JwtSecurityTokenHandler().ReadJwtToken(factory.Mint(session ?? Session(), audience));
    }

    [Fact]
    public void CallerTokenFactory_Mint_WhenTheSessionHasAnActiveOrganization_CarriesIt()
    {
        var token = Minted(session: Session(HeadOffice));

        token.Claims.Single(claim => claim.Type == CallerTokenFactory.ActiveOrganizationClaim).Value
            .ShouldBe(HeadOffice.ToString());
    }

    [Fact]
    public void CallerTokenFactory_Mint_WhenTheSessionHasNoActiveOrganization_CarriesNoOrganizationClaim()
    {
        // Absent, not blank: the service reads a missing org as "place me on the Default".
        var token = Minted();

        token.Claims.ShouldNotContain(claim => claim.Type == CallerTokenFactory.ActiveOrganizationClaim);
    }

    [Fact]
    public void MintedToken_CarriesSubjectIssuerAndApplication()
    {
        var token = Minted();

        token.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Sub).Value
            .ShouldBe(Dana.ToString());
        token.Claims.Single(claim => claim.Type == CallerTokenFactory.IdentityProviderClaim).Value
            .ShouldBe("lumini:local");
        token.Claims.Single(claim => claim.Type == CallerTokenFactory.ApplicationClaim).Value
            .ShouldBe(PlatformApplication.ToString());
    }

    [Fact]
    public void MintedToken_CarriesNothingElse()
    {
        // No roles, no grants, nothing a service could mistake for a decision it should not
        // be making. This is what makes a role change take effect on the next request rather
        // than at the next sign-in.
        var token = Minted();

        token.Claims.Select(claim => claim.Type).OrderBy(type => type).ShouldBe(
            ["app", "aud", "exp", "idp", "iss", "nbf", "sub"],
            ignoreOrder: false);
    }

    [Fact]
    public void MintedToken_LivesForTheConfiguredLifetime()
    {
        var token = Minted();

        token.ValidTo.ShouldBe(Now.Add(Options.Lifetime).UtcDateTime, TimeSpan.FromSeconds(1));
        token.Issuer.ShouldBe(Options.Issuer);
        token.Audiences.ShouldHaveSingleItem().ShouldBe("lumini:access");
    }

    [Fact]
    public void MintedToken_CarriesTheAudienceItWasMintedFor()
    {
        // A token for one service is refused by every other: the audience is the destination.
        Minted(audience: "lumini:customer").Audiences.ShouldHaveSingleItem().ShouldBe("lumini:customer");
    }

    [Fact]
    public void MintedToken_WithNoSigningKeyConfigured_Throws()
    {
        // Minting an unsigned token would be refused by the service anyway, but as a
        // startup-shaped mistake it deserves a message that names the setting.
        var options = new CallerTokenOptions { Issuer = "lumini:bff" };

        Should.Throw<InvalidOperationException>(() => Minted(options));
    }
}
