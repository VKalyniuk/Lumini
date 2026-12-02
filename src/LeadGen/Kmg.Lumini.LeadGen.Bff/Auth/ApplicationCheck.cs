using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Refit;

namespace Kmg.Lumini.LeadGen.Bff.Auth;

/// <summary>
/// Asks Access, before the BFF serves anything, whether the application <c>Bff:ApplicationId</c>
/// names exists - as the service <c>leadgen</c>, since at startup there is no person to ask for.
/// </summary>
/// <remarks>
/// <para>
/// A mistyped id used to cost a working sign-in that granted nothing. Now it stops the BFF at
/// once, naming the id.
/// </para>
/// <para>
/// Only a successful <c>true</c> or <c>false</c> is an answer. Anything else - no connection, a
/// timeout, a 5xx, a 401 or 403, the 404 of an Access still on the previous version - is no
/// answer, and is retried every <see cref="RetryInterval"/> until <see cref="Deadline"/>: a
/// failure is not a refusal, and Access and the BFF roll out independently.
/// </para>
/// </remarks>
internal sealed class ApplicationCheck(
    IApplicationApi access,
    BffOptions options,
    TimeProvider clock,
    ILogger<ApplicationCheck> logger)
{
    /// <summary>The named HTTP client the check calls Access through, carrying a service token.</summary>
    public const string ClientName = "access-as-leadgen";

    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(60);

    /// <exception cref="InvalidOperationException">
    /// Access has no such application, or gave no answer before the deadline.
    /// </exception>
    public async Task EnsureApplicationExistsAsync(CancellationToken cancellationToken = default)
    {
        var started = clock.GetUtcNow();
        string lastSeen;

        while (true)
        {
            try
            {
                var result = await access.ExistsAsync(options.ApplicationId, cancellationToken);
                if (result is { IsSuccess: true, Data: var exists })
                {
                    if (exists)
                    {
                        return;
                    }

                    throw new InvalidOperationException(
                        $"{BffOptions.Section}:ApplicationId is '{options.ApplicationId}', and Access has no application with that id.");
                }

                lastSeen = result is null ? "no envelope" : $"{(int)result.StatusCode} ({result.StatusCode})";
            }
            catch (Exception exception) when (exception is not InvalidOperationException and not OperationCanceledException)
            {
                lastSeen = exception is ApiException api ? $"{(int)api.StatusCode} ({api.StatusCode})" : exception.Message;
            }

            if (clock.GetUtcNow() - started >= Deadline)
            {
                throw new InvalidOperationException(
                    $"Access could not be asked whether application '{options.ApplicationId}' exists within {Deadline.TotalSeconds:0} seconds; the last thing it gave was {lastSeen}.");
            }

            logger.LogWarning(
                "Access gave no answer about application {ApplicationId} ({LastSeen}); trying again in {Interval}.",
                options.ApplicationId,
                lastSeen,
                RetryInterval);

            await Task.Delay(RetryInterval, clock, cancellationToken);
        }
    }

    /// <summary>
    /// Registers the check with an Access client of its own: the BFF's registered SDK clients carry
    /// the person's token, and an SDK interface is registered with one handler only. This client
    /// keeps the resilience ServiceDefaults gives every client: the question is a GET, and only
    /// the person's clients, which carry credentials, give it up (spec LG-006, rule 9).
    /// </summary>
    public static IServiceCollection AddApplicationCheck(IServiceCollection services, IConfiguration configuration, string accessAddress)
    {
        services.AddServiceTokens(configuration);
        services
            .AddHttpClient(ClientName, client => client.BaseAddress = new Uri($"{accessAddress.TrimEnd('/')}/api/{ApplicationEndpoints.Resource}"))
            .AddHttpMessageHandler<ServiceTokenHandler<IAccessApi>>();

        services.AddSingleton(provider => new ApplicationCheck(
            RestService.For<IApplicationApi>(
                provider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName),
                HttpClientConfiguration.RefitSettings),
            provider.GetRequiredService<BffOptions>(),
            provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<ILogger<ApplicationCheck>>()));

        return services;
    }
}
