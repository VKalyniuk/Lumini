using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Kmg.Lumini.BuildingBlocks.Api.Identity;

public static class CallerAuthentication
{
    /// <summary>Configuration section holding the settings for the token the BFF mints.</summary>
    public const string Section = "CallerToken";

    /// <summary>
    /// Validates the bearer token the BFF mints, so the request arrives carrying a principal
    /// the caller-identity port can read.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Authentication only - deliberately no <c>AddAuthorization</c> and no
    /// <c>RequireAuthorization()</c>. ASP.NET's authorization short-circuits before the
    /// endpoint filter that wraps every outcome in the <c>Result</c> envelope, so a refusal
    /// there would be a bare 401 with no envelope: the one failure shape the SDK cannot read
    /// like the others. Refusing is the pipeline behaviour's job, inside the envelope.
    /// </para>
    /// <para>
    /// <c>MapInboundClaims = false</c> is not optional. With the default mapping ASP.NET
    /// renames <c>sub</c> to <c>ClaimTypes.NameIdentifier</c>, no caller is ever found, and
    /// every request is denied - a misconfiguration indistinguishable from a working
    /// fail-closed system.
    /// </para>
    /// <para>
    /// <c>CallerToken:Issuer</c> is the BFF's, for tokens minted from a session;
    /// <c>CallerToken:ServiceIssuers</c> lists the services this one accepts calling on their own
    /// behalf (<c>lumini:&lt;svc&gt;</c>). Any other issuer is refused.
    /// </para>
    /// <para>
    /// <c>CallerToken:Audience</c> is this service's own audience. A service another one
    /// forwards tokens to lists those services' audiences under
    /// <c>CallerToken:AdditionalAudiences</c>; the bearer handler accepts them, and
    /// <see cref="HttpCallerIdentity"/> then counts one only on an endpoint that declares
    /// <see cref="AcceptsAudienceAttribute"/> for it.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddCallerAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);
        var validation = new CallerTokenValidation(section["Audience"]);

        // Replaces the empty default AddEndpoints registers, whichever of the two runs first.
        services.Replace(ServiceDescriptor.Singleton(validation));

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = ValidationParameters(section);
            });

        return services;
    }

    private static TokenValidationParameters ValidationParameters(IConfigurationSection section)
    {
        var signingKey = section["SigningKey"];
        var additional = section.GetSection("AdditionalAudiences").Get<string[]>() ?? [];
        var serviceIssuers = section.GetSection("ServiceIssuers").Get<string[]>() ?? [];

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = new[] { section["Issuer"] }
                .Concat(serviceIssuers)
                .Where(issuer => !string.IsNullOrWhiteSpace(issuer))
                .Select(issuer => issuer!)
                .ToArray(),
            ValidateAudience = true,
            ValidAudiences = new[] { section["Audience"] }
                .Concat(additional)
                .Where(audience => !string.IsNullOrWhiteSpace(audience))
                .Select(audience => audience!)
                .ToArray(),
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = string.IsNullOrWhiteSpace(signingKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }
}
