using Kmg.Lumini.BuildingBlocks.Domain.ValueObjects;

namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.ValueObjects;

// Concrete value objects used only by the tests in this namespace.

internal sealed class Money(decimal amount, string currency) : ValueObject
{
    public decimal Amount { get; } = amount;

    public string Currency { get; } = currency;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

// Same component values as Money but a different type, to prove equality is
// type-sensitive.
internal sealed class Discount(decimal amount, string currency) : ValueObject
{
    public decimal Amount { get; } = amount;

    public string Currency { get; } = currency;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}
