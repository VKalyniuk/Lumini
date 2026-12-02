using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.LeadGenSearch.Application.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.LeadGenSearch.Application;

public static class ConfigureApplication
{
    /// <summary>
    /// Wires the LeadGenSearch service's application layer: the mediator over this assembly, the
    /// handlers of the messages it consumes, the search options, the source's zone and usage
    /// policy (spec LG-011), and the
    /// shared permission gate with the one port only this service can fill - which organization
    /// its searches belong to (spec LG-005).
    /// </summary>
    /// <remarks>
    /// The caller's context and organization ancestries are read from the shared cache, and on a
    /// miss from Access through the two sources Infrastructure registers. A message handler is
    /// dispatched by the bus, not through the gate: a message has no caller to authorize.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The host has no data for the source's zone: the monthly allowance would be counted in the
    /// wrong month, so the service refuses to start instead.
    /// </exception>
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(mediator =>
            mediator.RegisterServicesFromAssembly(typeof(ConfigureApplication).Assembly));

        services.AddMessageHandlersFromAssembly(typeof(ConfigureApplication).Assembly);

        // Registered here, and this layer is composed before Infrastructure, so this runs
        // ahead of CommitUnitOfWorkBehavior: a refused command never opens a transaction.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped<IRequestAuthorizer, RequestAuthorizer>();
        services.AddScoped<ICallerContext, CallerContext>();
        services.AddScoped<IUserContextProvider, UserContextProvider>();
        services.AddScoped<IOrganizationAncestry, OrganizationAncestry>();
        services.AddScoped<ITargetOrganizations, TargetOrganizations>();

        services.AddSingleton(SearchOptions.Read(configuration));
        services.AddSingleton(SourceZone.Resolve());

        // Configuration only, so a singleton captures no caller or database (spec LG-011).
        services.AddSingleton(SourceUsageOptions.Read(configuration));
        services.AddSingleton<ISourceUsagePolicy, SourceUsagePolicy>();
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
