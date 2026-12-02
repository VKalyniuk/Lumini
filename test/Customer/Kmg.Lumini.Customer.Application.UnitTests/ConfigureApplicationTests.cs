using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.Customer.Application.Authorization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Customer.Application.UnitTests;

public class ConfigureApplicationTests
{
    [Fact]
    public void AddApplication_RegistersTheMediator()
    {
        // The first handler this service gets is dispatched without further wiring.
        var services = new ServiceCollection();

        services.AddApplication();

        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IMediator));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ISender));
    }

    [Fact]
    public void AddApplication_RegistersTheAuthorizationBehavior()
    {
        // Silence is refusal only if the gate runs: without the behavior every request would
        // pass unchecked.
        var services = new ServiceCollection();

        services.AddApplication();

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IPipelineBehavior<,>)
            && descriptor.ImplementationType == typeof(AuthorizationBehavior<,>));
    }

    [Fact]
    public void AddApplication_RegistersTheGateAndItsPorts()
    {
        // The gate is the BuildingBlocks one; this service fills only where its targets belong.
        var services = new ServiceCollection();
        services.AddApplication();

        Type? Registered(Type service) =>
            services.Single(descriptor => descriptor.ServiceType == service).ImplementationType;

        Registered(typeof(IRequestAuthorizer)).ShouldBe(typeof(RequestAuthorizer));
        Registered(typeof(ICallerContext)).ShouldBe(typeof(CallerContext));
        Registered(typeof(IUserContextProvider)).ShouldBe(typeof(UserContextProvider));
        Registered(typeof(IOrganizationAncestry)).ShouldBe(typeof(OrganizationAncestry));
        Registered(typeof(ITargetOrganizations)).ShouldBe(typeof(TargetOrganizations));
    }
}
