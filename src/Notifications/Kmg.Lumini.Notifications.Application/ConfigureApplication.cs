using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.Notifications.Application.Authorization;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.Notifications.Application;

public static class ConfigureApplication
{
    /// <summary>
    /// Wires the Notifications service's application layer: the mediator over this assembly, the
    /// handlers of the messages it consumes, what the emails they record link to, and the shared
    /// permission gate for its requests - the email templates (spec 026).
    /// </summary>
    /// <remarks>
    /// The caller's context and organization ancestries are read from the shared cache, and on a
    /// miss from Access through the two sources Infrastructure registers. A message handler is
    /// dispatched by the bus, not through the gate: a message has no caller to authorize.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// <c>Frontend:BaseUrl</c> is missing or not an absolute URL: every email would
    /// carry a link that goes nowhere, so the service refuses to start instead.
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

        services.AddSingleton(FrontendOptions.Read(configuration));
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
