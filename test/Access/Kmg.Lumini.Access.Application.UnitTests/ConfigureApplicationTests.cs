using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Credentials;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Access.Application.UnitTests;

public class ConfigureApplicationTests
{
    private static IConfiguration Configuration(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting =>
                new KeyValuePair<string, string?>(setting.Key, setting.Value)))
            .Build();

    // Read off the descriptor rather than out of a built provider: what is being checked is
    // the value composition settled on, and resolving it would drag MediatR's whole
    // registration along for no extra assurance.
    private static PasswordPolicy RegisteredPolicy(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddApplication(configuration);

        return (PasswordPolicy)services
            .Single(descriptor => descriptor.ServiceType == typeof(PasswordPolicy))
            .ImplementationInstance!;
    }

    [Fact]
    public void AddApplication_WithNoPasswordPolicySection_RegistersTheStrictDefault()
    {
        // Strict by omission: Stage and Prod keep today's rule by configuring nothing, so a
        // missing overlay or a lost Secret cannot lower the floor.
        RegisteredPolicy(Configuration()).MinimumLength.ShouldBe(PasswordPolicy.DefaultMinimumLength);
    }

    [Fact]
    public void AddApplication_WithAConfiguredMinimum_RegistersIt()
    {
        // The shape Dev sets, as the chart renders it: PasswordPolicy__MinimumLength=1.
        RegisteredPolicy(Configuration(($"{PasswordPolicy.Section}:MinimumLength", "1")))
            .MinimumLength.ShouldBe(1);
    }

    [Fact]
    public void AddApplication_RegistersCustomersUserContextAncestryAndTargetSources()
    {
        // Access owns the authorization data, so the shared gate's ports are filled from its
        // own tables, and the gate is the BuildingBlocks one.
        var services = new ServiceCollection();
        services.AddApplication(Configuration());

        Type? Registered(Type service) =>
            services.Single(descriptor => descriptor.ServiceType == service).ImplementationType;

        Registered(typeof(UserContextSource)).ShouldBe(typeof(UserContextSource));
        Registered(typeof(OrganizationAncestrySource)).ShouldBe(typeof(OrganizationAncestrySource));
        Registered(typeof(ITargetOrganizations)).ShouldBe(typeof(TargetOrganizations));
        Registered(typeof(IUserContextProvider)).ShouldBe(typeof(UserContextProvider));
        Registered(typeof(IOrganizationAncestry)).ShouldBe(typeof(OrganizationAncestry));
        Registered(typeof(ICallerContext)).ShouldBe(typeof(CallerContext));
        Registered(typeof(IRequestAuthorizer)).ShouldBe(typeof(RequestAuthorizer));
    }

    [Fact]
    public void AddApplication_DecoratesBothSourcesWithTheCache()
    {
        // The gate only reads the cache; Access, the owner of the data, is its one writer, so
        // what the gate's ports resolve to is the writing decorator around its own source.
        var services = new ServiceCollection();
        services.AddApplication(Configuration());

        services.Single(descriptor => descriptor.ServiceType == typeof(IUserContextSource))
            .ImplementationType.ShouldBe(typeof(CachingUserContextSource));
        services.Single(descriptor => descriptor.ServiceType == typeof(IOrganizationAncestrySource))
            .ImplementationType.ShouldBe(typeof(CachingOrganizationAncestrySource));
    }

    [Fact]
    public void AddApplication_WhenTheMinimumExceedsTheMaximum_Throws()
    {
        // Refused while the host is being composed. Left standing, it would refuse every
        // password there is, and nobody would find out until somebody tried to change one.
        var configuration = Configuration(
            ($"{PasswordPolicy.Section}:MinimumLength", (PasswordPolicy.MaximumLength + 1).ToString()));

        Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddApplication(configuration));
    }
}
