using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Notifications.Application.UnitTests;

public class ConfigureApplicationTests
{
    [Fact]
    public void AddApplication_RegistersTheGate()
    {
        // The email templates are the service's first requests (spec 026); every one of them
        // goes through the gate. A message handler still does not: the bus dispatches it.
        var services = new ServiceCollection();

        services.AddApplication(new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("Frontend:BaseUrl", "https://lumini.example")])
            .Build());

        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IMediator));
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IPipelineBehavior<,>)
            && descriptor.ImplementationType == typeof(AuthorizationBehavior<,>));
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IRequestAuthorizer) && descriptor.ImplementationType == typeof(RequestAuthorizer));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ICallerContext));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IUserContextProvider));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IOrganizationAncestry));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ITargetOrganizations));
    }
}
