using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// The contract names the root by a literal of its own, because a Domain does not reference an
// Sdk. Drift would aim every platform-wide request at an organization that does not exist.
public class PlatformRootTests
{
    [Fact]
    public void PlatformRoot_OrganizationId_EqualsOrganizationRootId()
    {
        PlatformRoot.OrganizationId.ShouldBe(Organization.RootId.Value);
    }
}
