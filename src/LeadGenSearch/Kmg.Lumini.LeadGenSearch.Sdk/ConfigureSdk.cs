using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGenSearch.Sdk;

public static class ConfigureSdk
{
    /// <summary>Registers a Refit client for every interface deriving from <see cref="ILeadGenSearchApi"/>.</summary>
    public static IServiceCollection AddLeadGenSearchSdk(this IServiceCollection services, string baseUrl)
        => services.AddApiHttpClientsFor<ILeadGenSearchApi>(baseUrl);

    /// <summary>The same, with <typeparamref name="TDelegatingHandler"/> in every client's pipeline.</summary>
    public static IServiceCollection AddLeadGenSearchSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<ILeadGenSearchApi, TDelegatingHandler>(baseUrl);

    /// <summary>
    /// The same, then hands each client's builder to <paramref name="configure"/>, once per client
    /// and after <typeparamref name="TDelegatingHandler"/> is attached.
    /// </summary>
    public static IServiceCollection AddLeadGenSearchSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<ILeadGenSearchApi, TDelegatingHandler>(baseUrl, configure);
}
