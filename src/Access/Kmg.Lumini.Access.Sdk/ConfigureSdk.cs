using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Access.Sdk;

public static class ConfigureSdk
{
    public static IServiceCollection AddAccessSdk(this IServiceCollection services, string baseUrl)
        => services.AddApiHttpClientsFor<IAccessApi>(baseUrl);

    public static IServiceCollection AddAccessSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<IAccessApi, TDelegatingHandler>(baseUrl);

    public static IServiceCollection AddAccessSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<IAccessApi, TDelegatingHandler>(baseUrl, configure);
}
