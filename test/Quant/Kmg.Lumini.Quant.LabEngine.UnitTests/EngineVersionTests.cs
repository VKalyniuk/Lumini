namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class EngineVersionTests
{
    [Fact]
    public void Current_IsOne()
    {
        EngineVersion.Current.ShouldBe(1);
    }
}
