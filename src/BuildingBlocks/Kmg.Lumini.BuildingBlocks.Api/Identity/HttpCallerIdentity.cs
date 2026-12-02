using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.BuildingBlocks.Api.Identity;

/// <summary>
/// Reads the caller from the authenticated <see cref="System.Security.Claims.ClaimsPrincipal"/>
/// on the current request. Same layers and same reason as
/// <see cref="DataBinder.HttpDataBinder"/>: the port is declared where handlers can see it,
/// the HTTP detail stays here.
/// </summary>
/// <remarks>
/// <para>
/// Two issuers are in play and they are not the same value. The token's own <c>iss</c> is
/// the BFF, which mints it and whose signature the bearer handler validates. The
/// <em>identity</em> issuer is the provider that vouched for the person — <c>lumini:local</c>
/// today, another one later — and it arrives in <see cref="IssuerClaimType"/>. Reading
/// <c>iss</c> here would make every user look as though they came from the BFF.
/// </para>
/// <para>
/// The bearer handler must be configured with <c>MapInboundClaims = false</c>. Otherwise
/// ASP.NET renames <c>sub</c> to <c>ClaimTypes.NameIdentifier</c>, no caller is ever found,
/// and every request is denied.
/// </para>
/// <para>
/// A token minted for another service's audience - accepted by the bearer handler because that
/// service forwards tokens here - names a caller only on an endpoint that declares
/// <see cref="AcceptsAudienceAttribute"/> for it. Anywhere else there is no caller, and the gate
/// answers 401 inside the <c>Result</c> envelope. Decided here rather than in a middleware,
/// whose refusal would be the bare 401 the SDK cannot read.
/// </para>
/// </remarks>
public sealed class HttpCallerIdentity(
    IHttpContextAccessor httpContextAccessor,
    CallerTokenValidation validation) : ICallerIdentity
{
    /// <summary>Claim carrying the audience the token was minted for.</summary>
    public const string AudienceClaimType = "aud";

    /// <summary>Claim carrying the identity provider the subject came from.</summary>
    public const string IssuerClaimType = "idp";

    /// <summary>Claim carrying the provider's stable, opaque handle for the person.</summary>
    public const string SubjectClaimType = "sub";

    /// <summary>Claim carrying the application the caller signed in to.</summary>
    public const string ApplicationClaimType = "app";

    /// <summary>Claim carrying the organization the caller's session stands in.</summary>
    public const string ActiveOrganizationClaimType = "org";

    /// <summary>Claim naming the service that calls on its own behalf.</summary>
    public const string ServiceClaimType = "svc";

    /// <summary>Claim carrying the token's own issuer, which a service token must match to its name.</summary>
    public const string TokenIssuerClaimType = "iss";

    public Caller? Current
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;

            if (principal?.Identity is not { IsAuthenticated: true })
            {
                return null;
            }

            if (!IsForThisEndpoint(httpContextAccessor.HttpContext!, principal))
            {
                return null;
            }

            // A token naming a service is no person's, whatever else it carries.
            if (!string.IsNullOrWhiteSpace(principal.FindFirst(ServiceClaimType)?.Value))
            {
                return null;
            }

            var issuer = principal.FindFirst(IssuerClaimType)?.Value;
            var subject = principal.FindFirst(SubjectClaimType)?.Value;

            // Half an identity is not an identity. Returning a Caller with a blank half
            // would hand the permission check something that compares equal to nothing and
            // looks like somebody.
            if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject))
            {
                return null;
            }

            // Context rather than identity: missing or malformed, it is simply not known, and
            // the caller is still a caller. Whatever needs it refuses without it.
            return new Caller(
                issuer,
                subject,
                GuidClaim(principal, ApplicationClaimType),
                GuidClaim(principal, ActiveOrganizationClaimType));
        }
    }

    public ServiceCaller? Service
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;

            if (principal?.Identity is not { IsAuthenticated: true }
                || !IsForThisEndpoint(httpContextAccessor.HttpContext!, principal))
            {
                return null;
            }

            var service = principal.FindFirst(ServiceClaimType)?.Value;
            if (string.IsNullOrWhiteSpace(service))
            {
                return null;
            }

            // A person and a service at once is a forgery or a bug; either way, neither.
            if (principal.FindFirst(SubjectClaimType) is not null || principal.FindFirst(IssuerClaimType) is not null)
            {
                return null;
            }

            // The name has to be the one the token is signed as. With one shared key this binds
            // by configuration, not cryptography: it stops a misconfigured service, not a hostile one.
            return string.Equals(principal.FindFirst(TokenIssuerClaimType)?.Value, ServiceCaller.IssuerFor(service), StringComparison.Ordinal)
                ? new ServiceCaller(service)
                : null;
        }
    }

    private bool IsForThisEndpoint(HttpContext httpContext, System.Security.Claims.ClaimsPrincipal principal)
    {
        if (string.IsNullOrWhiteSpace(validation.Audience))
        {
            return true;
        }

        var audiences = principal.FindAll(AudienceClaimType).Select(claim => claim.Value).ToList();
        if (audiences.Contains(validation.Audience, StringComparer.Ordinal))
        {
            return true;
        }

        var accepted = httpContext.GetEndpoint()?.Metadata.GetOrderedMetadata<AcceptsAudienceAttribute>() ?? [];

        return accepted.Any(attribute => audiences.Contains(attribute.Audience, StringComparer.Ordinal));
    }

    private static Guid? GuidClaim(System.Security.Claims.ClaimsPrincipal principal, string claimType) =>
        Guid.TryParse(principal.FindFirst(claimType)?.Value, out var value) ? value : null;
}
