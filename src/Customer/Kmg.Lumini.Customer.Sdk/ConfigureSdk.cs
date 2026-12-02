using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Customer.Sdk;

public static class ConfigureSdk
{
    /// <summary>Registers a Refit client for every interface deriving from <see cref="ICustomerApi"/>.</summary>
    public static IServiceCollection AddCustomerSdk(this IServiceCollection services, string baseUrl)
        => services.AddApiHttpClientsFor<ICustomerApi>(baseUrl);

    /// <summary>The same, with <typeparamref name="TDelegatingHandler"/> in every client's pipeline.</summary>
    public static IServiceCollection AddCustomerSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<ICustomerApi, TDelegatingHandler>(baseUrl);
}
