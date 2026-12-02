using Kmg.Lumini.Quant.Bff.Hosting;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Hosting;

public class NoAntiforgeryStateProviderTests
{
    [Fact]
    public void GetAntiforgeryToken_Always_ReturnsNull()
    {
        new NoAntiforgeryStateProvider().GetAntiforgeryToken().ShouldBeNull();
    }
}
