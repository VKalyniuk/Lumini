using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.IdentityModel.Tokens;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// Mints the short-lived token a proxied request carries to an internal service.
/// </summary>
/// <remarks>
/// It carries the identity seam's key - <c>sub</c> and <c>idp</c> - plus <c>app</c>, the
/// application the session belongs to, and <c>org</c>, the organization the session stands
/// in when it names one. Nothing else: no roles, no grants, nothing a service could mistake
/// for a decision it should not be making; the service re-checks <c>org</c> against reach. That is what makes a role change
/// take effect on the next request rather than at the next sign-in.
/// </remarks>
internal sealed class CallerTokenFactory(CallerTokenOptions options, TimeProvider clock)
{
    /// <summary>The claim carrying the identity provider that vouched for the caller.</summary>
    public const string IdentityProviderClaim = "idp";

    /// <summary>The claim carrying the application the caller signed in to.</summary>
    public const string ApplicationClaim = "app";

    /// <summary>The claim carrying the organization the session stands in.</summary>
    public const string ActiveOrganizationClaim = "org";

    /// <summary>Mints a token for <paramref name="session"/>, for the service whose audience is given.</summary>
    /// <param name="audience">From <see cref="CallerTokenAudience"/>: the service the request goes to.</param>
    public string Mint(Session session, string audience)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            throw new InvalidOperationException(
                $"No {CallerTokenOptions.Section}:SigningKey is configured, so no caller token can be minted.");
        }

        var now = clock.GetUtcNow();

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, session.Subject),
            new Claim(IdentityProviderClaim, session.Issuer),
            new Claim(ApplicationClaim, session.ApplicationId.ToString())
        ];

        // Absent rather than empty: a session opened before sessions carried an organization
        // names none, and the service places it on the caller's membership.
        if (session.ActiveOrganizationId is { } organizationId)
        {
            claims.Add(new Claim(ActiveOrganizationClaim, organizationId.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.Add(options.Lifetime).UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
