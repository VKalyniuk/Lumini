using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class ProductLimitTests
{
    private const int On = 0;
    private const int Off = 1;

    // A synthetic definition: k in 1..10 (default 2) always applies, m in 1..20 (default 10)
    // applies only while mode is "on", and k * m <= 40.
    private static readonly LabDefinition Definition = new LabDefinition(
        "test",
        "test",
        "item",
        "k",
        [
            new ParameterDefinition("mode", "mode", ParameterKind.Choice, ParameterClass.Structure, 0, 1, On, ["on", "off"], null),
            new ParameterDefinition("k", "k", ParameterKind.Integer, ParameterClass.Size, 1, 10, 2, [], null),
            new ParameterDefinition("m", "m", ParameterKind.Integer, ParameterClass.Model, 1, 20, 10, [], new AppliesWhen("mode", [On])),
        ],
        [],
        [],
        [])
    {
        ProductLimits = [new ProductLimit("k", "m", 40)],
    };

    private static ParameterValues Values(double k, double m, int mode = On) =>
        Definition.Defaults().With("mode", mode).With("k", k).With("m", m);

    [Fact]
    public void Holds_ProductAtOrBelowMax_IsTrue()
    {
        var limit = new ProductLimit("k", "m", 40);

        limit.Holds(5, 8).ShouldBeTrue();
        limit.Holds(3, 7).ShouldBeTrue();
        limit.Holds(5, 9).ShouldBeFalse();
        LabDefinitionInvariants.AssertHold(Definition);
    }

    [Fact]
    public void Check_ProductOverTheLimit_IsConstraintViolated()
    {
        var values = Values(4, 10);

        Definition.Check("k", 5, values).ShouldBe(ParameterCheck.ConstraintViolated);
        Definition.Check("m", 11, values).ShouldBe(ParameterCheck.ConstraintViolated);
        Definition.Check("k", 4, values).ShouldBe(ParameterCheck.Valid);
        Definition.Check("m", 10, values).ShouldBe(ParameterCheck.Valid);
    }

    [Fact]
    public void Check_NonApplyingEnd_LimitNotChecked()
    {
        var values = Values(2, 20, Off);

        Definition.Check("k", 10, values).ShouldBe(ParameterCheck.Valid);
        Definition.Violations(values.With("k", 10)).ShouldBeEmpty();
    }

    [Fact]
    public void Violations_ProductOverTheLimit_ReportsBothEnds()
    {
        Definition.Violations(Values(5, 9)).ShouldBe(["k", "m"]);
    }

    [Fact]
    public void EffectiveMax_LowersToFloorOfLimitOverTheOther()
    {
        Definition.EffectiveMax("k", Values(2, 7)).ShouldBe(5);
        Definition.EffectiveMax("m", Values(3, 1)).ShouldBe(13);
        Definition.EffectiveMax("k", Values(2, 4)).ShouldBe(10);
    }

    [Fact]
    public void EffectiveMax_WithoutLimits_IsTheParameterMax()
    {
        var definition = Definition with { ProductLimits = [] };

        definition.EffectiveMax("k", Values(2, 20)).ShouldBe(10);
        definition.EffectiveMax("m", Values(10, 1)).ShouldBe(20);
    }

    [Fact]
    public void EffectiveMax_LimitEndNotApplying_IsTheParameterMax()
    {
        var values = Values(10, 20, Off);

        Definition.EffectiveMax("k", values).ShouldBe(10);
        Definition.EffectiveMax("m", values).ShouldBe(20);
    }

    [Fact]
    public void EffectiveMax_UnknownId_Throws()
    {
        Should.Throw<ArgumentException>(() => Definition.EffectiveMax("unknown", Definition.Defaults()));
    }

    [Fact]
    public void Parse_LimitBrokenFirstFromQuerySecondDefault_ResetsFirst()
    {
        var result = LabLink.Parse(Definition, "v=1&k=10");

        result.Values.ShouldBe(Definition.Defaults());
        result.RejectedKeys.ShouldBe(["k"]);
    }
}
