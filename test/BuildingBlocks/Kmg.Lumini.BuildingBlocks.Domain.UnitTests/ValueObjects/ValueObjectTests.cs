namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.ValueObjects;

public class ValueObjectTests
{
    [Fact]
    public void Equals_WhenAllComponentsEqual_ReturnsTrue()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, "EUR");

        left.Equals(right).ShouldBeTrue();
        (left == right).ShouldBeTrue();
        (left != right).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenAComponentDiffers_ReturnsFalse()
    {
        new Money(10m, "EUR").Equals(new Money(10m, "USD")).ShouldBeFalse();
        new Money(10m, "EUR").Equals(new Money(11m, "EUR")).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenDifferentTypesWithSameComponents_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");
        var discount = new Discount(10m, "EUR");

        money.Equals(discount).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenComparedToNull_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");

        money.Equals(null).ShouldBeFalse();
        money.Equals((object?)null).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenSameReference_ReturnsTrue()
    {
        var money = new Money(10m, "EUR");

        money.Equals(money).ShouldBeTrue();
    }

    [Fact]
    public void EqualityOperators_WhenBothNull_TreatNullsAsEqual()
    {
        Money? left = null;
        Money? right = null;

        (left == right).ShouldBeTrue();
        (left != right).ShouldBeFalse();
    }

    [Fact]
    public void GetHashCode_ForEqualValueObjects_IsEqual()
    {
        new Money(10m, "EUR").GetHashCode().ShouldBe(new Money(10m, "EUR").GetHashCode());
    }

    [Fact]
    public void GetHashCode_WhenAComponentDiffers_Differs()
    {
        new Money(10m, "EUR").GetHashCode().ShouldNotBe(new Money(10m, "USD").GetHashCode());
    }

    [Fact]
    public void GetHashCode_ForDifferentTypesWithSameComponents_Differs()
    {
        new Money(10m, "EUR").GetHashCode().ShouldNotBe(new Discount(10m, "EUR").GetHashCode());
    }
}
