using Kmg.Lumini.Access.Domain.Applications;

namespace Kmg.Lumini.Access.Domain.UnitTests.Applications;

public class ApplicationTypeTests
{
    [Fact]
    public void Platform_IsInTheHardcodedCatalog()
    {
        ApplicationType.All.ShouldContain(ApplicationType.Platform);
        ApplicationType.Platform.Name.ShouldBe("Platform");
    }

    [Fact]
    public void FromId_WithKnownId_ReturnsTheType()
    {
        ApplicationType.FromId(ApplicationType.Platform.Id).ShouldBe(ApplicationType.Platform);
    }

    [Fact]
    public void FromId_WithUnknownId_ReturnsNull()
    {
        ApplicationType.FromId(new Guid("ffffffff-ffff-ffff-ffff-ffffffffffff")).ShouldBeNull();
    }

    [Fact]
    public void Quant_IsInTheHardcodedCatalog()
    {
        ApplicationType.All.ShouldContain(ApplicationType.Quant);
        ApplicationType.Quant.Name.ShouldBe("Quant");
    }

    [Fact]
    public void FromId_WithQuantId_ReturnsQuant()
    {
        ApplicationType.FromId(new Guid("a1000000-0000-0000-0000-000000000002")).ShouldBe(ApplicationType.Quant);
    }

    [Fact]
    public void IsSingleInstance_ForQuant_IsTrue()
    {
        ApplicationType.Quant.IsSingleInstance.ShouldBeTrue();
    }

    [Fact]
    public void LeadGen_IsInTheHardcodedCatalog()
    {
        ApplicationType.All.ShouldContain(ApplicationType.LeadGen);
        ApplicationType.LeadGen.Name.ShouldBe("LeadGen");
    }

    [Fact]
    public void FromId_WithLeadGenId_ReturnsLeadGen()
    {
        ApplicationType.FromId(new Guid("a1000000-0000-0000-0000-000000000003")).ShouldBe(ApplicationType.LeadGen);
    }

    [Fact]
    public void IsSingleInstance_ForLeadGen_IsTrue()
    {
        ApplicationType.LeadGen.IsSingleInstance.ShouldBeTrue();
    }

    [Fact]
    public void IsSingleInstance_ForPlatform_IsFalse()
    {
        ApplicationType.Platform.IsSingleInstance.ShouldBeFalse();
    }
}
