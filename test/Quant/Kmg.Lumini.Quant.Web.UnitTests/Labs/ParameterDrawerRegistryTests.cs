using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The drawers the stage module can close through the bridge (spec Q-055, Contracts; rule 1).
public class ParameterDrawerRegistryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dismiss_Registered_ReturnsItsResult(bool result)
    {
        var registry = new ParameterDrawerRegistry();
        var calls = 0;
        registry.Register("lab02-params", () => { calls++; return result; });

        registry.Dismiss("lab02-params").ShouldBe(result);

        calls.ShouldBe(1);
    }

    [Fact]
    public void Dismiss_UnknownId_ReturnsFalse()
    {
        var registry = new ParameterDrawerRegistry();
        registry.Register("lab02-params", () => true);

        registry.Dismiss("lab11-params").ShouldBeFalse();
    }

    [Fact]
    public void Register_SameIdTwice_LaterWins()
    {
        var registry = new ParameterDrawerRegistry();
        var earlier = 0;
        var later = 0;
        registry.Register("lab02-params", () => { earlier++; return true; });
        registry.Register("lab02-params", () => { later++; return true; });

        registry.Dismiss("lab02-params").ShouldBeTrue();

        earlier.ShouldBe(0);
        later.ShouldBe(1);
    }

    [Fact]
    public void Unregister_SameDelegate_RemovesIt()
    {
        var registry = new ParameterDrawerRegistry();
        Func<bool> dismiss = () => true;
        registry.Register("lab02-params", dismiss);

        registry.Unregister("lab02-params", dismiss);

        registry.Dismiss("lab02-params").ShouldBeFalse();
    }

    [Fact]
    public void Unregister_OtherDelegate_KeepsCurrent()
    {
        var registry = new ParameterDrawerRegistry();
        Func<bool> earlier = () => true;
        var later = 0;
        registry.Register("lab02-params", earlier);
        registry.Register("lab02-params", () => { later++; return true; });

        registry.Unregister("lab02-params", earlier);

        registry.Dismiss("lab02-params").ShouldBeTrue();
        later.ShouldBe(1);
    }
}
