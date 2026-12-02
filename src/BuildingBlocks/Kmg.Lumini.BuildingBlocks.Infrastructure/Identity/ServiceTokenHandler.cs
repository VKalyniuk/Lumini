using System.Net.Http.Headers;
using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;

/// <summary>
/// Puts a fresh service token on every request an SDK client sends, for the service the SDK says
/// it goes to. Register a client with <c>AddApiHttpClientsFor&lt;TClient, ServiceTokenHandler&lt;TClient&gt;&gt;</c>.
/// </summary>
/// <remarks>
/// The audience is read off <typeparamref name="TClient"/>'s <see cref="ServiceAudienceAttribute"/>,
/// so nothing is configured per client and a registration cannot name the wrong service.
/// </remarks>
/// <typeparam name="TClient">The SDK's marker interface, e.g. <c>IAccessApi</c>.</typeparam>
public sealed class ServiceTokenHandler<TClient>(ServiceTokenFactory factory) : DelegatingHandler
    where TClient : IKmgHttpClient
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var audience = typeof(TClient).GetCustomAttribute<ServiceAudienceAttribute>()?.Audience
            ?? throw new InvalidOperationException(
                $"{typeof(TClient).Name} declares no {nameof(ServiceAudienceAttribute)}, so no service token can be minted for it.");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", factory.Mint(audience));

        return base.SendAsync(request, cancellationToken);
    }
}
