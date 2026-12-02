using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Application.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests;

public class ConfigureApplicationTests
{
    private static ServiceCollection Configured(params (string Key, string Value)[] values)
    {
        var services = new ServiceCollection();
        services.AddApplication(new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(value => new KeyValuePair<string, string?>(value.Key, value.Value)))
            .Build());
        return services;
    }

    [Fact]
    public void AddApplication_RegistersTheMediator()
    {
        var services = Configured();

        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IMediator));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ISender));
    }

    [Fact]
    public void AddApplication_RegistersTheSearchOptionsAndHandlers()
    {
        var services = Configured(("Search:MaxResults", "40"));

        Type? Registered(Type service) =>
            services.Single(descriptor => descriptor.ServiceType == service).ImplementationType;

        // The options are read from configuration once, at startup.
        services.Single(descriptor => descriptor.ServiceType == typeof(SearchOptions))
            .ImplementationInstance.ShouldBeOfType<SearchOptions>().MaxResults.ShouldBe(40);
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(SourceZone) && descriptor.ImplementationInstance != null);
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(TimeProvider));
        services.Single(descriptor => descriptor.ServiceType == typeof(SourceUsageOptions))
            .ImplementationInstance.ShouldBeOfType<SourceUsageOptions>().GooglePlacesEnabled.ShouldBeFalse();
        var policy = services.Single(descriptor => descriptor.ServiceType == typeof(ISourceUsagePolicy));
        policy.ImplementationType.ShouldBe(typeof(SourceUsagePolicy));
        policy.Lifetime.ShouldBe(ServiceLifetime.Singleton);

        Registered(typeof(IRequestHandler<RunSearchCommand, SearchRunDto>)).ShouldBe(typeof(RunSearch));
        Registered(typeof(IRequestHandler<GetSearchesQuery, PaginatedList<SearchSummaryDto>>)).ShouldBe(typeof(GetAll));
        Registered(typeof(IRequestHandler<GetSearchByIdQuery, SearchDto?>)).ShouldBe(typeof(GetById));
        services.ShouldContain(descriptor =>
            descriptor.ImplementationInstance is MessageHandlerDescriptor
            && ((MessageHandlerDescriptor)descriptor.ImplementationInstance).MessageType == typeof(OrganizationDeletedMessage)
            && ((MessageHandlerDescriptor)descriptor.ImplementationInstance).HandlerType == typeof(RemoveSearchesOfDeletedOrganization));

        // The gate is the BuildingBlocks one; this service fills only where its searches belong.
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IPipelineBehavior<,>)
            && descriptor.ImplementationType == typeof(AuthorizationBehavior<,>));
        Registered(typeof(IRequestAuthorizer)).ShouldBe(typeof(RequestAuthorizer));
        Registered(typeof(ICallerContext)).ShouldBe(typeof(CallerContext));
        Registered(typeof(IUserContextProvider)).ShouldBe(typeof(UserContextProvider));
        Registered(typeof(IOrganizationAncestry)).ShouldBe(typeof(OrganizationAncestry));
        Registered(typeof(ITargetOrganizations)).ShouldBe(typeof(TargetOrganizations));
    }

    // Spec LG-024, R4: invalid search bounds stop composition, before any search can be admitted.
    [Fact]
    public void AddApplication_InvalidSearchBounds_FailsDuringComposition()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Search:MaxSourceRequests"] = "0" })
            .Build();

        var exception = Should.Throw<InvalidOperationException>(() => services.AddApplication(configuration));

        exception.Message.ShouldContain("Search:MaxSourceRequests");
        exception.InnerException.ShouldBeNull();
        services.ShouldNotContain(descriptor => descriptor.ServiceType == typeof(SearchOptions));
    }
}
