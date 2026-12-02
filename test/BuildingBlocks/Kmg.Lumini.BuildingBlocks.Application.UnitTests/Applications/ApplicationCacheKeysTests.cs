using Kmg.Lumini.BuildingBlocks.Application.Applications;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Applications;

public class ApplicationCacheKeysTests
{
    [Fact]
    public void Context_Guid_IsPrefixedPlainKey()
    {
        // The k3s ACL names Quant's key exactly (spec 030), so the key is the GUID as written.
        ApplicationCacheKeys.Context(new Guid("a2000000-0000-0000-0000-000000000002"))
            .ShouldBe("app-context:a2000000-0000-0000-0000-000000000002");
    }
}
