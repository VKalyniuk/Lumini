using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class ParameterValuesTests
{
    [Fact]
    public void With_ChangesOnlyThatParameter()
    {
        var defaults = Lab01.Definition.Defaults();

        var changed = defaults.With(Lab01.MuId, 2.5);

        changed[Lab01.MuId].ShouldBe(2.5);
        defaults[Lab01.MuId].ShouldBe(0);
        foreach (var parameter in Lab01.Definition.Parameters.Where(p => p.Id != Lab01.MuId))
        {
            changed[parameter.Id].ShouldBe(defaults[parameter.Id]);
        }
    }

    [Fact]
    public void Equals_SameValues_AreEqual()
    {
        var first = Lab01.Definition.Defaults().With(Lab01.SigmaId, 2);
        var second = Lab01.Definition.Defaults().With(Lab01.SigmaId, 2);
        var other = Lab01.Definition.Defaults().With(Lab01.SigmaId, 3);

        first.ShouldNotBeSameAs(second);
        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
        first.Equals(other).ShouldBeFalse();
        first.Equals(null).ShouldBeFalse();
    }

    [Fact]
    public void Indexer_UnknownId_Throws()
    {
        var values = Lab01.Definition.Defaults();

        Should.Throw<ArgumentException>(() => values["unknown"]);
        Should.Throw<ArgumentException>(() => values.With("unknown", 1));
        Should.Throw<ArgumentException>(() => values["MU"]);
    }
}
