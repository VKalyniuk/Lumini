using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Api.Identity;
using Kmg.Lumini.LeadGenSearch.Api.Endpoints;

namespace Kmg.Lumini.LeadGenSearch.Api;

public static class ConfigureApi
{
    /// <summary>
    /// Registers the service's endpoints - every <c>IEndpoint</c> in this assembly - and the
    /// bearer validation every service shares, for the token the BFF mints for
    /// <c>lumini:leadgensearch</c>.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEndpoints(typeof(Program).Assembly);
        services.AddCallerAuthentication(configuration);

        return services;
    }

    public static IApplicationBuilder UseApi(this WebApplication app)
    {
        // Ahead of authentication, so the allowance's refusals are no-store too (spec LG-016).
        app.UseSearchAllowanceNoStore();

        // Authentication populates the principal; nothing here refuses on its own.
        app.UseAuthentication();
        app.UseEndpoints();

        return app;
    }
}
