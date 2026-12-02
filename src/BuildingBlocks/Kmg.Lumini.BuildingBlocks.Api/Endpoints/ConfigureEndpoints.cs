using Kmg.Lumini.BuildingBlocks.Api.DataBinder;
using Kmg.Lumini.BuildingBlocks.Api.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kmg.Lumini.BuildingBlocks.Api.Endpoints;

public static class ConfigureEndpoints
{
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        var endpointsServiceDescriptor = assembly
            .DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                           type.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))
            .ToArray();

        services.TryAddEnumerable(endpointsServiceDescriptor);

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        });

        services.AddHttpContextAccessor();
        services.AddScoped<IDataBinder, HttpDataBinder>();
        services.AddScoped<ICallerIdentity, HttpCallerIdentity>();

        // No audience to check until AddCallerAuthentication says which one is this service's.
        services.TryAddSingleton(new CallerTokenValidation(Audience: null));

        return services;
    }

    public static IApplicationBuilder UseEndpoints(this WebApplication app, RouteGroupBuilder? routeGroupBuilder = null)
    {
        IEnumerable<IEndpoint> endpoints = app.Services.GetRequiredService<IEnumerable<IEndpoint>>();

        IEndpointRouteBuilder builder = routeGroupBuilder is null ? app : routeGroupBuilder;

        foreach (var endpoint in endpoints)
        {
            endpoint.MapEndpoint(builder);
        }

        return app;
    }
}
