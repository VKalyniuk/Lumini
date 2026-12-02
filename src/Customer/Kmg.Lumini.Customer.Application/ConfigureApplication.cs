using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.Customer.Application.Authorization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Customer.Application;

public static class ConfigureApplication
{
    /// <summary>
    /// Wires the Customer service's application layer: the mediator over this assembly, and the
    /// shared permission gate with the one port only this service can fill - which organization
    /// its targets belong to.
    /// </summary>
    /// <remarks>
    /// The caller's context and organization ancestries are read from the shared cache, and on a
    /// miss from Access through the two sources Infrastructure registers. This service only reads
    /// those entries: Access, which owns the authorization data, is their one writer.
    /// </remarks>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(mediator =>
            mediator.RegisterServicesFromAssembly(typeof(ConfigureApplication).Assembly));

        // What this service does with the messages other services publish. Dispatched by the bus,
        // not through the gate below: a message has no caller to authorize.
        services.AddMessageHandlersFromAssembly(typeof(ConfigureApplication).Assembly);

        // Registered here, and this layer is composed before Infrastructure, so this runs
        // ahead of CommitUnitOfWorkBehavior: a refused command never opens a transaction.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped<IRequestAuthorizer, RequestAuthorizer>();
        services.AddScoped<ICallerContext, CallerContext>();
        services.AddScoped<IUserContextProvider, UserContextProvider>();
        services.AddScoped<IOrganizationAncestry, OrganizationAncestry>();
        services.AddScoped<ITargetOrganizations, TargetOrganizations>();

        return services;
    }
}
