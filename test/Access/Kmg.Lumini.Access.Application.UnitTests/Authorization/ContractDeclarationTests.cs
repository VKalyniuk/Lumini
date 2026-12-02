using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// A contract with no attribute is refused at runtime, which is the right default but a
// miserable way to find out. This turns "somebody added a contract and did not decide" into
// a build failure with the type's name in it.
public class ContractDeclarationTests
{
    private static IEnumerable<Type> Contracts =>
        typeof(IAccessApi).Assembly
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .Where(type => type.IsAssignableTo(typeof(IBaseCommand)) || type.IsAssignableTo(typeof(IBaseQuery)));

    [Fact]
    public void EveryContract_DeclaresExactlyOnePermissionDecision()
    {
        // A contract only services may call decides nothing for people on purpose: by silence it
        // refuses every person, and names the services it admits instead.
        var undecided = Contracts
            .Where(type => type.GetCustomAttribute<RequiresPermissionAttribute>() is null
                           && type.GetCustomAttribute<NoPermissionRequiredAttribute>() is null
                           && !type.GetCustomAttributes<AllowsServiceAttribute>().Any())
            .Select(type => type.Name)
            .OrderBy(name => name)
            .ToList();

        undecided.ShouldBeEmpty();

        var both = Contracts
            .Where(type => type.GetCustomAttribute<RequiresPermissionAttribute>() is not null
                           && type.GetCustomAttribute<NoPermissionRequiredAttribute>() is not null)
            .Select(type => type.Name)
            .ToList();

        both.ShouldBeEmpty();
    }

    [Fact]
    public void EveryContract_IsActuallyChecked()
    {
        // Guards the guard: if the reflection above ever matches nothing, the test passes
        // while checking nothing at all.
        Contracts.Count().ShouldBeGreaterThan(20);
    }

    [Fact]
    public void ContractDeclaration_EveryAccessResource_DerivesFromIAccessApi()
    {
        // AddAccessSdk registers every interface that derives from the marker and no other: a
        // resource that forgot it would compile and then fail at the first call, in the BFF.
        var resources = typeof(IAccessApi).Assembly
            .GetTypes()
            .Where(type => type.IsInterface && type.GetCustomAttribute<RestResourceAttribute>() is not null)
            .ToList();

        resources.ShouldNotBeEmpty();
        resources.Where(type => !type.IsAssignableTo(typeof(IAccessApi)))
            .Select(type => type.Name)
            .ShouldBeEmpty();
    }

    [Fact]
    public void AccessApi_DeclaresTheAccessAudience() =>
        typeof(IAccessApi).GetCustomAttribute<ServiceAudienceAttribute>()!.Audience.ShouldBe("lumini:access");
}
