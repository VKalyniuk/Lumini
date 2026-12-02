using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.Access.Application.Applications.Contexts;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.PasswordResets;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.Access.Application;

public static class ConfigureApplication
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(mediator =>
            mediator.RegisterServicesFromAssembly(typeof(ConfigureApplication).Assembly));

        // What a password may be is this environment's decision, and an absent section is a
        // strict one: Stage and Prod keep the platform default by configuring nothing, so a
        // lost Secret or a misspelled key cannot quietly lower the floor.
        var passwordPolicy = configuration.GetSection(PasswordPolicy.Section).Get<PasswordPolicy>()
            ?? new PasswordPolicy();

        if (passwordPolicy.MinimumLength > PasswordPolicy.MaximumLength)
        {
            // Every password there is would be refused, and nobody would find out until
            // somebody tried to change one.
            throw new InvalidOperationException(
                $"{PasswordPolicy.Section}:MinimumLength is {passwordPolicy.MinimumLength}, above the "
                + $"fixed maximum of {PasswordPolicy.MaximumLength}, so no password could ever be accepted.");
        }

        services.AddSingleton(passwordPolicy);

        // How long an invitation link works. Read at composition, so a lifetime that would
        // expire every link at once stops the service rather than every invitation.
        services.AddSingleton(InvitationOptions.Read(configuration));

        // How long a password-reset link works, read at composition for the same reason.
        services.AddSingleton(PasswordResetOptions.Read(configuration));

        // Registered here, and this layer is composed before Infrastructure, so this runs
        // ahead of CommitUnitOfWorkBehavior: a refused command never opens a transaction.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped<ICallerScope, CallerScope>();
        services.AddScoped<IRequestAuthorizer, RequestAuthorizer>();

        // The shared gate's ports, filled from Access's own tables. Access owns the
        // authorization data, so it reads it directly; the cache sits in front of every one.
        // The gate only reads the cache. Access is the one writer of these entries, so its
        // sources are wrapped in the decorators that write what they answer.
        services.AddScoped<UserContextSource>();
        services.AddScoped<OrganizationAncestrySource>();
        services.AddScoped<IUserContextSource, CachingUserContextSource>();
        services.AddScoped<IOrganizationAncestrySource, CachingOrganizationAncestrySource>();
        services.AddScoped<ITargetOrganizations, TargetOrganizations>();
        services.AddScoped<IUserContextProvider, UserContextProvider>();
        services.AddScoped<IOrganizationAncestry, OrganizationAncestry>();
        services.AddScoped<ICallerContext, CallerContext>();

        // Resolves "the caller's own credential" for the two commands that name no user.
        services.AddScoped<CallerCredential>();

        // Writes every application's context to the shared cache; run by Access.Infrastructure (spec Q-058).
        services.AddScoped<IApplicationContextRefresh, RefreshApplicationContexts>();

        // When a membership started. Injected rather than read, so what it records is testable
        // against a fixed instant.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
