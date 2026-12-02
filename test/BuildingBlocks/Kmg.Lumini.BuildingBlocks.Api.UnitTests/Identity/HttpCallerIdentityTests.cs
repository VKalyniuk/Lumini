using System.Security.Claims;
using Kmg.Lumini.BuildingBlocks.Api.Identity;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.BuildingBlocks.Api.UnitTests.Identity;

// Every permission decision starts by asking this class who is calling, so "absent" has to
// mean absent. A blank or default caller here would be a caller the permission check treats
// as somebody, which is the difference between refusing an anonymous request and serving it.
public class HttpCallerIdentityTests
{
    private static HttpCallerIdentity For(ClaimsPrincipal principal)
    {
        var httpContext = new DefaultHttpContext { User = principal };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        return new HttpCallerIdentity(accessor, new CallerTokenValidation(Audience: null));
    }

    private static ClaimsPrincipal Authenticated(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "TestBearer"));

    [Fact]
    public void CallerIdentity_WhenPrincipalCarriesIssuerAndSubject_ReadsBoth()
    {
        var principal = Authenticated(
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "8f1c0f6e"),
            // The token's own issuer is the BFF, and is deliberately not the identity.
            new Claim("iss", "https://bff.lumini.internal"));

        var caller = For(principal).Current;

        caller.ShouldNotBeNull();
        caller.Issuer.ShouldBe("lumini:local");
        caller.Subject.ShouldBe("8f1c0f6e");
    }

    [Fact]
    public void CallerIdentity_WhenRequestIsUnauthenticated_IsAbsent()
    {
        // An identity with no authentication type is what ASP.NET hands you when nothing
        // authenticated the request. It can still carry claims, so the claims alone are not
        // enough to trust it.
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "8f1c0f6e")
        ]));

        For(principal).Current.ShouldBeNull();
    }

    [Fact]
    public void CallerIdentity_WhenSubjectClaimIsMissing_IsAbsent()
    {
        // Half an identity is not an identity. This is also what a misconfigured bearer
        // handler produces: with MapInboundClaims left on, `sub` arrives renamed and every
        // caller looks like this one.
        var principal = Authenticated(new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"));

        For(principal).Current.ShouldBeNull();
    }

    private static readonly Guid Application = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Organization = new("0e000000-0000-0000-0000-000000000007");

    private static Claim[] Identity(params Claim[] context) =>
    [
        new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
        new Claim(HttpCallerIdentity.SubjectClaimType, "8f1c0f6e"),
        .. context
    ];

    [Fact]
    public void CallerIdentity_WhenPrincipalCarriesAnApplication_ReadsIt()
    {
        var caller = For(Authenticated(Identity(
            new Claim(HttpCallerIdentity.ApplicationClaimType, Application.ToString())))).Current;

        caller.ShouldNotBeNull();
        caller.ApplicationId.ShouldBe(Application);
    }

    [Fact]
    public void CallerIdentity_WhenApplicationClaimIsMissing_IsPresentWithNoApplication()
    {
        // The application is the request's context, not part of who the person is: the
        // credential routes need neither, so its absence must not turn a caller into nobody.
        var caller = For(Authenticated(Identity())).Current;

        caller.ShouldNotBeNull();
        caller.ApplicationId.ShouldBeNull();
    }

    [Fact]
    public void CallerIdentity_WhenApplicationClaimIsNotAGuid_IsPresentWithNoApplication()
    {
        var caller = For(Authenticated(Identity(
            new Claim(HttpCallerIdentity.ApplicationClaimType, "platform")))).Current;

        caller.ShouldNotBeNull();
        caller.ApplicationId.ShouldBeNull();
    }

    [Fact]
    public void CallerIdentity_WhenPrincipalCarriesAnActiveOrganization_ReadsIt()
    {
        var caller = For(Authenticated(Identity(
            new Claim(HttpCallerIdentity.ActiveOrganizationClaimType, Organization.ToString())))).Current;

        caller.ShouldNotBeNull();
        caller.ActiveOrganizationId.ShouldBe(Organization);
    }

    [Fact]
    public void CallerIdentity_WhenActiveOrganizationClaimIsMissing_IsPresentWithNoActiveOrganization()
    {
        // A session opened before sessions carried an organization mints no `org`; the
        // service places it on the Default rather than refusing it.
        var caller = For(Authenticated(Identity())).Current;

        caller.ShouldNotBeNull();
        caller.ActiveOrganizationId.ShouldBeNull();
    }

    [Fact]
    public void CallerIdentity_WhenActiveOrganizationClaimIsNotAGuid_IsPresentWithNoActiveOrganization()
    {
        var caller = For(Authenticated(Identity(
            new Claim(HttpCallerIdentity.ActiveOrganizationClaimType, "head-office")))).Current;

        caller.ShouldNotBeNull();
        caller.ActiveOrganizationId.ShouldBeNull();
    }

    [Fact]
    public void CallerIdentity_WhenActiveOrganizationClaimIsBlank_IsPresentWithNoActiveOrganization()
    {
        var caller = For(Authenticated(Identity(
            new Claim(HttpCallerIdentity.ActiveOrganizationClaimType, "  ")))).Current;

        caller.ShouldNotBeNull();
        caller.ActiveOrganizationId.ShouldBeNull();
    }

    // A service calling on its own behalf: named by svc, bound to the issuer it is signed as,
    // and never a person at the same time.
    private static Claim Svc(string name) => new(HttpCallerIdentity.ServiceClaimType, name);

    private static Claim TokenIssuer(string issuer) => new(HttpCallerIdentity.TokenIssuerClaimType, issuer);

    [Fact]
    public void Service_WithASvcClaimAndItsOwnIssuer_IsTheService()
    {
        var service = For(Authenticated(Svc("platform"), TokenIssuer("lumini:platform"))).Service;

        service.ShouldBe(new Kmg.Lumini.BuildingBlocks.Application.Identity.ServiceCaller("platform"));
    }

    [Fact]
    public void Service_WithASvcClaimUnderAnotherIssuer_IsNull()
    {
        // Claims to be the platform, signed as somebody else.
        For(Authenticated(Svc("platform"), TokenIssuer("lumini:customer"))).Service.ShouldBeNull();
    }

    [Fact]
    public void Service_WithBothSvcAndSub_IsNull()
    {
        var principal = Authenticated(
            Svc("platform"),
            TokenIssuer("lumini:platform"),
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "dana"));

        For(principal).Service.ShouldBeNull();
    }

    [Fact]
    public void Current_WithBothSvcAndSub_IsNull()
    {
        var principal = Authenticated(
            Svc("platform"),
            TokenIssuer("lumini:platform"),
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "dana"));

        For(principal).Current.ShouldBeNull();
    }

    [Fact]
    public void Service_WithoutASvcClaim_IsNull()
    {
        var principal = Authenticated(
            TokenIssuer("lumini:bff"),
            new Claim(HttpCallerIdentity.IssuerClaimType, "lumini:local"),
            new Claim(HttpCallerIdentity.SubjectClaimType, "dana"));

        For(principal).Service.ShouldBeNull();
    }

    [Fact]
    public void Service_ForAnotherAudienceOnAnEndpointThatDoesNotAcceptIt_IsNull()
    {
        var principal = Authenticated(
            Svc("platform"),
            TokenIssuer("lumini:platform"),
            new Claim(HttpCallerIdentity.AudienceClaimType, "lumini:customer"));
        var httpContext = new DefaultHttpContext { User = principal };
        httpContext.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(), "test"));

        var identity = new HttpCallerIdentity(
            new HttpContextAccessor { HttpContext = httpContext },
            new CallerTokenValidation("lumini:access"));

        identity.Service.ShouldBeNull();
    }
}
