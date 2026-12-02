using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Notifications.Sdk;

public static class ConfigureSdk
{
    /// <summary>Registers a Refit client for every interface deriving from <see cref="INotificationsApi"/>.</summary>
    public static IServiceCollection AddNotificationsSdk(this IServiceCollection services, string baseUrl)
        => services.AddApiHttpClientsFor<INotificationsApi>(baseUrl);

    /// <summary>The same, with <typeparamref name="TDelegatingHandler"/> in every client's pipeline.</summary>
    public static IServiceCollection AddNotificationsSdk<TDelegatingHandler>(this IServiceCollection services, string baseUrl)
        where TDelegatingHandler : DelegatingHandler
        => services.AddApiHttpClientsFor<INotificationsApi, TDelegatingHandler>(baseUrl);
}
