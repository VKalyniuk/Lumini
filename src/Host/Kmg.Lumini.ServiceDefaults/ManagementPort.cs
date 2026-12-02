using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.ServiceDefaults;

/// <summary>
/// The service's <b>management port</b>: an extra in-container HTTP port that carries
/// operational endpoints (health probes) and is deliberately never published by the
/// Kubernetes Service or the ingress. Probes reach it from inside the pod; public
/// traffic arriving on the app port cannot.
/// </summary>
/// <remarks>
/// The port itself is opened by the host (the Helm chart passes both ports in
/// <c>ASPNETCORE_HTTP_PORTS</c>); this class only decides which requests an endpoint
/// answers. When no management port is configured — a local run or the Aspire AppHost —
/// the restriction is a no-op and endpoints stay on the app's normal port.
/// </remarks>
public static class ManagementPort
{
    /// <summary>Configuration key carrying the management port, e.g. <c>ManagementPort=8081</c>.</summary>
    public const string ConfigurationKey = "ManagementPort";

    /// <summary>
    /// Reads the configured management port, or <see langword="null"/> when none is set.
    /// </summary>
    public static int? Read(IConfiguration configuration) =>
        configuration.GetValue<int?>(ConfigurationKey);

    /// <summary>
    /// Restricts the endpoint(s) to <paramref name="managementPort"/>. A request that
    /// arrives on any other port gets 404 — the endpoint is invisible, not forbidden.
    /// A <see langword="null"/> port leaves the endpoint(s) untouched.
    /// </summary>
    public static TBuilder RequireManagementPort<TBuilder>(this TBuilder builder, int? managementPort)
        where TBuilder : IEndpointConventionBuilder
    {
        if (managementPort is not int port)
        {
            return builder;
        }

        builder.Add(endpoint =>
        {
            // Conventions run at endpoint build time, after the Map* call has set the
            // delegate, so wrapping it here composes on top of the health middleware.
            var next = endpoint.RequestDelegate
                ?? throw new InvalidOperationException(
                    $"Cannot restrict '{endpoint.DisplayName}' to the management port: it has no request delegate.");

            endpoint.RequestDelegate = RestrictToPort(next, port);
        });

        return builder;
    }

    /// <summary>
    /// Wraps <paramref name="next"/> so it only runs for requests received on
    /// <paramref name="port"/>. Matches on the connection's local port rather than the
    /// Host header, so a forged header cannot reach the endpoint from the app port.
    /// </summary>
    public static RequestDelegate RestrictToPort(RequestDelegate next, int port) =>
        context =>
        {
            if (context.Connection.LocalPort != port)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            }

            return next(context);
        };
}
