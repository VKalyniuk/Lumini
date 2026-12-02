using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Customer.Sdk;

namespace Kmg.Lumini.Customer.Application.UnitTests.Subscriptions;

// A contract with no attribute is refused at runtime, which is the right default but a
// miserable way to find out. Every Customer contract names Subscription, at Read for a query
// and Write for a command.
public class SubscriptionContractsTests
{
    private static IEnumerable<Type> Contracts(Type kind) =>
        typeof(ICustomerApi).Assembly
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && type.IsAssignableTo(kind));

    [Fact]
    public void SubscriptionContracts_DeclareReadForQueriesAndWriteForCommands()
    {
        var queries = Contracts(typeof(IBaseQuery)).ToList();
        var commands = Contracts(typeof(IBaseCommand)).ToList();

        queries.Count.ShouldBe(2);
        commands.Count.ShouldBe(3);

        queries.ShouldAllBe(type =>
            type.GetCustomAttribute<RequiresPermissionAttribute>()!.EntityType == EntityType.Subscription
            && type.GetCustomAttribute<RequiresPermissionAttribute>()!.Access == AccessType.Read);
        commands.ShouldAllBe(type =>
            type.GetCustomAttribute<RequiresPermissionAttribute>()!.EntityType == EntityType.Subscription
            && type.GetCustomAttribute<RequiresPermissionAttribute>()!.Access == AccessType.Write);
    }

    [Fact]
    public void CustomerApi_DeclaresTheCustomerAudience() =>
        typeof(ICustomerApi).GetCustomAttribute<ServiceAudienceAttribute>()!.Audience.ShouldBe("lumini:customer");
}
