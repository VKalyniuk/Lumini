using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Access.Sdk.Gate;

public static class ConfigureGateSources
{
    /// <summary>
    /// Registers the gate's two sources for a cache miss, backed by Access: Access owns users,
    /// roles and the organization tree, so the service asks it - with the token the request
    /// arrived with - and Access writes the cache while answering.
    /// </summary>
    /// <param name="accessAddress">
    /// Where the service reaches Access: its AppHost resource name, which service discovery
    /// resolves.
    /// </param>
    public static IServiceCollection AddAccessGateSources(this IServiceCollection services, string accessAddress)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<ForwardCallerTokenHandler>();
        services.AddAccessSdk<ForwardCallerTokenHandler>(accessAddress);
        services.AddScoped<IUserContextSource, AccessUserContextSource>();
        services.AddScoped<IOrganizationAncestrySource, AccessOrganizationAncestrySource>();

        return services;
    }
}
