using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Access.Sdk.Gate.UnitTests;

// Customer and Notifications wire their gate's cache-miss sources with this one call, so what
// it registers is what both services ask Access with.
public class ConfigureGateSourcesTests
{
    [Fact]
    public void AddAccessGateSources_RegistersBothSourcesAndTheForwardingHandler()
    {
        var services = new ServiceCollection().AddAccessGateSources("http://accessapi");

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IUserContextSource)
            && descriptor.ImplementationType == typeof(AccessUserContextSource)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IOrganizationAncestrySource)
            && descriptor.ImplementationType == typeof(AccessOrganizationAncestrySource)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ForwardCallerTokenHandler));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IAuthorizationApi));
    }
}
