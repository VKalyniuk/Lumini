using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// Two enums for one ladder, one in the contract and one in the domain. A level added to one
// and not the other must fail here, not on the first request that names it.
public class AccessTypeMapTests
{
    [Fact]
    public void ToDomain_MapsEveryContractAccessType()
    {
        foreach (var access in Enum.GetValues<SdkAccessType>())
        {
            var domain = AccessTypeMap.ToDomain(access);

            domain.ToString().ShouldBe(access.ToString());
            ((int)domain).ShouldBe((int)access);
            AccessTypeMap.ToContract(domain).ShouldBe(access);
        }

        Enum.GetValues<DomainAccessType>().Length.ShouldBe(Enum.GetValues<SdkAccessType>().Length);
    }
}
