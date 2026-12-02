using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Api.Identity;

namespace Kmg.Lumini.Notifications.Api;

public static class ConfigureApi
{
    /// <summary>
    /// Registers the service's endpoints - every <c>IEndpoint</c> in this assembly - and the
    /// bearer validation every service shares, for the token the BFF mints for
    /// <c>lumini:notifications</c>.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEndpoints(typeof(Program).Assembly);
        services.AddCallerAuthentication(configuration);

        return services;
    }

    public static IApplicationBuilder UseApi(this WebApplication app)
    {
        // Authentication populates the principal; nothing here refuses on its own.
        app.UseAuthentication();
        app.UseEndpoints();

        return app;
    }
}
