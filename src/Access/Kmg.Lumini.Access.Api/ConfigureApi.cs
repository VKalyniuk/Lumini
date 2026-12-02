using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Api.Identity;

namespace Kmg.Lumini.Access.Api;

public static class ConfigureApi
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEndpoints(typeof(Program).Assembly);

        // The bearer validation every service shares; see its remarks for why it authenticates
        // and never authorizes.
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
