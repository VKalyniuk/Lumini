namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class EstimateTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.5)]
    [InlineData(2.25)]
    [InlineData(double.PositiveInfinity)]
    public void Value_Defined_ReturnsValue(double value)
    {
        var estimate = Estimate.Of(value);

        estimate.IsDefined.ShouldBeTrue();
        estimate.Value.ShouldBe(value);
        estimate.Reason.ShouldBeNull();
    }

    [Fact]
    public void Value_Undefined_Throws()
    {
        var estimate = Estimate.Undefined(new NeedsAtLeastObservations(1));

        Should.Throw<InvalidOperationException>(() => estimate.Value);
    }

    [Fact]
    public void Undefined_CarriesReason()
    {
        var estimate = Estimate.Undefined(new NeedsAtLeastObservations(2));

        estimate.IsDefined.ShouldBeFalse();
        estimate.Reason.ShouldBe(new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void Of_NaN_Throws()
    {
        Should.Throw<ArgumentException>(() => Estimate.Of(double.NaN));
    }

    [Fact]
    public void Undefined_NullReason_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Estimate.Undefined(null!));
    }
}
