using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;

/// <summary>
/// Mints the caller token a service sends when it calls another on its own behalf - from a
/// background worker or a startup check, where no person's request is being relayed.
/// </summary>
/// <remarks>
/// It carries <c>svc</c>, the service's name, under the issuer <c>lumini:&lt;svc&gt;</c>, and
/// nothing else: no <c>sub</c> or <c>idp</c>, because a service is nobody's identity; no
/// <c>app</c> or <c>org</c>, because it belongs to no application and stands in no organization.
/// The receiving service admits it by name, per request type, and only there.
/// </remarks>
public sealed class ServiceTokenFactory(ServiceTokenOptions options, TimeProvider clock)
{
    /// <summary>The claim naming the service.</summary>
    public const string ServiceClaim = "svc";

    /// <summary>Mints a token for the service whose audience is given.</summary>
    /// <param name="audience">The destination's audience, <c>lumini:&lt;cluster id&gt;</c>.</param>
    /// <exception cref="InvalidOperationException">No signing key or no service name is configured.</exception>
    public string Mint(string audience)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            throw new InvalidOperationException(
                $"No {ServiceTokenOptions.Section}:SigningKey is configured, so no service token can be minted.");
        }

        if (string.IsNullOrWhiteSpace(options.ServiceName))
        {
            throw new InvalidOperationException(
                $"No {ServiceTokenOptions.Section}:ServiceName is configured, so no service token can be minted.");
        }

        var now = clock.GetUtcNow();
        var token = new JwtSecurityToken(
            issuer: ServiceCaller.IssuerFor(options.ServiceName),
            audience: audience,
            claims: [new Claim(ServiceClaim, options.ServiceName)],
            notBefore: now.UtcDateTime,
            expires: now.Add(options.Lifetime).UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
