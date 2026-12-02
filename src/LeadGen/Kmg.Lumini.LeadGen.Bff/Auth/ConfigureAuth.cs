using System.Threading.RateLimiting;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.AspNetCore.RateLimiting;
using Yarp.ReverseProxy.Transforms;

namespace Kmg.Lumini.LeadGen.Bff.Auth;

/// <summary>
/// Everything the BFF needs to turn a password into a session, and a session into the token a
/// proxied request carries: the Platform BFF's session lifecycle, for the LeadGen application
/// (spec LG-006, rules 2, 3, 7-9).
/// </summary>
/// <remarks>
/// Mapped inline rather than through <c>IEndpoint</c>/<c>AddEndpoints</c>. That machinery
/// exists to wrap outcomes in the <c>Result</c> envelope for typed SDK clients; these routes
/// face a browser, answer a real 401, and would have to undo it.
/// </remarks>
internal static class ConfigureAuth
{
    /// <summary>The rate-limiting policy in front of sign-in.</summary>
    public const string SignInPolicy = "sign-in";

    /// <summary>
    /// The rate-limiting policy in front of following an invitation link: sign-in's numbers, in a
    /// bucket of its own, so neither can use up the other's attempts.
    /// </summary>
    public const string InvitationPolicy = "invitation";

    /// <summary>
    /// The rate-limiting policy in front of asking for a password-reset link and following one:
    /// sign-in's numbers, in a bucket of its own that the two routes share.
    /// </summary>
    public const string PasswordResetPolicy = "password-reset";

    /// <summary>
    /// Where the BFF reaches the Access service: its AppHost resource name, which service
    /// discovery resolves - the AppHost's reference locally, `Services__accessapi__http__0` in k3s.
    /// </summary>
    public const string AccessAddress = "http://accessapi";

    /// <summary>
    /// Attempts allowed per source address per minute. Generous for a person, useless for a
    /// script, and per address rather than global so one office behind one NAT cannot lock
    /// out another.
    /// </summary>
    public const int SignInAttemptsPerMinute = 20;

    private static RateLimitPartition<string> PerSourceAddress(HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = SignInAttemptsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });

    public static IHostApplicationBuilder AddBffAuth(this IHostApplicationBuilder builder)
    {
        var tokenOptions = builder.Configuration.GetSection(CallerTokenOptions.Section).Get<CallerTokenOptions>()
            ?? new CallerTokenOptions();
        var bffOptions = builder.Configuration.GetSection(BffOptions.Section).Get<BffOptions>()
            ?? new BffOptions();

        // Here rather than at startup: it reads configuration and nothing else, so it can
        // fail while the host is still being composed instead of aborting a host that has
        // already begun to start.
        bffOptions.EnsureConfigured();

        builder.Services.AddSingleton(tokenOptions);
        builder.Services.AddSingleton(bffOptions);
        builder.Services.AddSingleton<CallerTokenFactory>();
        builder.Services.AddScoped<CurrentSession>();

        // The credential routes are not proxied, so the BFF reaches them the way any other
        // consumer would: through the typed SDK, server to server. Without the resilience
        // handler ServiceDefaults gives every client: these requests carry passwords and
        // one-time tokens, and a replayed one could be applied twice (spec LG-006, rule 9).
        // Service discovery stays, so `accessapi` still resolves.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<CallerTokenHandler>();
#pragma warning disable EXTEXP0001 // Experimental: the one way to take off the handler ServiceDefaults adds to every client.
        builder.Services.AddAccessSdk<CallerTokenHandler>(AccessAddress, client => client.RemoveAllResilienceHandlers());
#pragma warning restore EXTEXP0001

        // Asked once at startup, as the service "leadgen": does Access have the application
        // Bff:ApplicationId names? See ApplicationCheck. Its client is its own, and keeps its
        // configuration.
        ApplicationCheck.AddApplicationCheck(builder.Services, builder.Configuration, AccessAddress);

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(SignInPolicy, PerSourceAddress);
            options.AddPolicy(InvitationPolicy, PerSourceAddress);
            options.AddPolicy(PasswordResetPolicy, PerSourceAddress);
        });

        return builder;
    }

    /// <summary>
    /// Resolves the session from the bearer token the browser presents, slides it when it is
    /// running out, and makes it available to everything downstream. Registered before the
    /// proxy, because the token a proxied request carries is minted from what this finds.
    /// </summary>
    /// <remarks>
    /// A missing, malformed or unknown token is a request with no session, answered as an
    /// anonymous one. A malformed token never reaches the store, and nothing is written back:
    /// forgetting a dead token is the browser's job.
    /// </remarks>
    public static IApplicationBuilder UseBffSession(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var presented = BearerToken.Read(context.Request);
            var tokenHash = presented is null ? null : SessionToken.Hash(presented);

            if (tokenHash is not null)
            {
                var sessions = context.RequestServices.GetRequiredService<ISessionStore>();
                var session = await sessions.FindByTokenHashAsync(tokenHash, context.RequestAborted);

                var applicationId = context.RequestServices.GetRequiredService<BffOptions>().ApplicationId;

                // A session issued for another application is not this application's, however
                // it arrived. Treated as no session at all rather than refused, so it reads
                // like being signed out - which is what it is here.
                if (session is not null && !SessionPolicy.BelongsTo(session, applicationId))
                {
                    session = null;
                }

                if (session is not null)
                {
                    var clock = context.RequestServices.GetRequiredService<TimeProvider>();
                    var slid = SessionPolicy.SlideTo(session, clock.GetUtcNow());

                    if (slid is not null)
                    {
                        await sessions.SlideAsync(session.Id, slid.Value, context.RequestAborted);
                        session = session with { IdleExpiresAt = slid.Value };
                    }

                    context.RequestServices.GetRequiredService<CurrentSession>().Value = session;

                    if (!MustChangePasswordGate.Allows(context.Request.Path, session.MustChangePassword))
                    {
                        // Somebody else chose this password, so nothing else happens until
                        // its owner replaces it. 403 rather than 401: they are signed in,
                        // and signing in again would not help.
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return;
                    }
                }
            }

            await next();
        });

    /// <summary>
    /// Adds the caller token to every proxied request, and removes the <c>Authorization</c>
    /// header the browser sent. That header carries the browser's session token: it is
    /// consumed here and never forwarded, so a service only ever sees the caller token this
    /// BFF minted.
    /// </summary>
    public static void AddCallerToken(this Yarp.ReverseProxy.Transforms.Builder.TransformBuilderContext transforms)
    {
        // Decided once per route, when the proxy builds its transforms: the token is for the
        // service this route's cluster reaches, and for no other.
        var audience = CallerTokenAudience.ForRoute(transforms.Route);

        transforms.AddRequestTransform(context =>
        {
            context.ProxyRequest.Headers.Authorization = null;

            var session = context.HttpContext.RequestServices.GetRequiredService<CurrentSession>().Value;
            if (session is not null)
            {
                var token = context.HttpContext.RequestServices.GetRequiredService<CallerTokenFactory>().Mint(session, audience);
                context.ProxyRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            return ValueTask.CompletedTask;
        });
    }
}
