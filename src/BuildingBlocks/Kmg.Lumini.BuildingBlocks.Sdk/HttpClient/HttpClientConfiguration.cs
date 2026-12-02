using Microsoft.Extensions.DependencyInjection;
using Refit;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

public static class HttpClientConfiguration
{
    public static IServiceCollection AddApiHttpClientsFor<TIClient>(this IServiceCollection services, string baseUrl)
        where TIClient : IKmgHttpClient
        => services.RegisterApiHttpClients<TIClient>(baseUrl, configure: null);

    public static IServiceCollection AddApiHttpClientsFor<TIClient, TDelegatingHandler>(this IServiceCollection services, string baseUrl)
        where TIClient : IKmgHttpClient
        where TDelegatingHandler : DelegatingHandler
        => services.RegisterApiHttpClients<TIClient>(
            baseUrl,
            builder => builder.AddHttpMessageHandler<TDelegatingHandler>());

    /// <summary>
    /// Registers the clients like <see cref="AddApiHttpClientsFor{TIClient}(IServiceCollection, string)"/>,
    /// then hands each resource client's builder to <paramref name="configure"/>, once per client.
    /// </summary>
    public static IServiceCollection AddApiHttpClientsFor<TIClient>(this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure)
        where TIClient : IKmgHttpClient
        => services.RegisterApiHttpClients<TIClient>(baseUrl, configure);

    /// <summary>
    /// Registers the clients like <see cref="AddApiHttpClientsFor{TIClient, TDelegatingHandler}(IServiceCollection, string)"/>,
    /// then hands each resource client's builder to <paramref name="configure"/>, once per client and
    /// after the delegating handler is attached.
    /// </summary>
    public static IServiceCollection AddApiHttpClientsFor<TIClient, TDelegatingHandler>(this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure)
        where TIClient : IKmgHttpClient
        where TDelegatingHandler : DelegatingHandler
        => services.RegisterApiHttpClients<TIClient>(
            baseUrl,
            builder =>
            {
                builder.AddHttpMessageHandler<TDelegatingHandler>();
                configure(builder);
            });

    private static IServiceCollection RegisterApiHttpClients<TIClient>(this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder>? configure)
        where TIClient : IKmgHttpClient
    {
        var clientInterfaces = typeof(TIClient).Assembly.GetTypes()
            .Where(type => type.IsInterface
                && type.IsAssignableTo(typeof(TIClient))
                && type != typeof(TIClient));

        foreach (var client in clientInterfaces)
        {
            var resource = client.GetCustomAttribute<RestResourceAttribute>()?.Resource
                ?? throw new InvalidOperationException(
                    $"Interface {client.Name} does not have a {nameof(RestResourceAttribute)}.");

            var url = $"{baseUrl.TrimEnd('/')}/api/{resource}";

            var builder = services.AddRefitClient(client, RefitSettings)
                .ConfigureHttpClient(c => c.BaseAddress = new Uri(url));

            configure?.Invoke(builder);
        }

        return services;
    }

    /// <summary>The settings every SDK client is built with: web JSON, enums as camelCase strings.</summary>
    public static RefitSettings RefitSettings => new()
    {
        ContentSerializer = new SystemTextJsonContentSerializer(
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
            })
    };
}
