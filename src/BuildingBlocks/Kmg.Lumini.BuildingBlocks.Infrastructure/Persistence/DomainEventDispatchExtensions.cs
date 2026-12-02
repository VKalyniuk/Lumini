using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

public static class DomainEventDispatchExtensions
{
    /// <summary>
    /// Registers the <see cref="DispatchDomainEventsInterceptor"/> so it can be
    /// added to a service's <c>DbContext</c> options. The interceptor is scoped
    /// because it depends on the scoped MediatR publisher.
    /// </summary>
    /// <remarks>
    /// Wire it into the DbContext from the resolved provider, e.g.:
    /// <code>
    /// services.AddDomainEventDispatch();
    /// services.AddDbContext&lt;MyDbContext&gt;((sp, options) =>
    ///     options.UseNpgsql(connectionString)
    ///            .AddInterceptors(sp.GetRequiredService&lt;DispatchDomainEventsInterceptor&gt;()));
    /// </code>
    /// </remarks>
    public static IServiceCollection AddDomainEventDispatch(this IServiceCollection services)
    {
        services.AddScoped<DispatchDomainEventsInterceptor>();
        return services;
    }
}
