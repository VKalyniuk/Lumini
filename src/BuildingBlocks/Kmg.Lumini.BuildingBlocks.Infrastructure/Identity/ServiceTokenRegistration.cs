using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;

public static class ServiceTokenRegistration
{
    /// <summary>
    /// Lets this service mint caller tokens for itself, from the <c>CallerToken</c> section, and
    /// registers <see cref="ServiceTokenHandler{TClient}"/> for any SDK client that carries one.
    /// </summary>
    public static IServiceCollection AddServiceTokens(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new ServiceTokenOptions();
        configuration.GetSection(ServiceTokenOptions.Section).Bind(options);

        services.AddSingleton(options);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ServiceTokenFactory>();
        services.TryAddTransient(typeof(ServiceTokenHandler<>));

        return services;
    }
}
