namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// A statistic that is either a value or undefined with a reason (UX-42, ENG-54). An undefined
/// value is never <c>0</c> and never <c>NaN</c>. A class, so that no <c>default</c> value can be
/// "undefined without a reason".
/// </summary>
public sealed class Estimate
{
    private readonly double _value;

    private Estimate(double value, UndefinedReason? reason)
    {
        _value = value;
        Reason = reason;
    }

    /// <summary><c>true</c> when the estimate has a value; <c>false</c> when it is undefined.</summary>
    public bool IsDefined => Reason is null;

    /// <summary>The value. Throws <see cref="InvalidOperationException"/> when undefined.</summary>
    public double Value => IsDefined
        ? _value
        : throw new InvalidOperationException($"The estimate is undefined: {Reason}.");

    /// <summary>Why the estimate is undefined; non-null exactly when <see cref="IsDefined"/> is <c>false</c>.</summary>
    public UndefinedReason? Reason { get; }

    /// <summary>A defined estimate. <paramref name="value"/> must not be NaN.</summary>
    public static Estimate Of(double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException("An estimate's value must not be NaN.", nameof(value));
        }

        return new Estimate(value, null);
    }

    /// <summary>An undefined estimate carrying <paramref name="reason"/>, which must not be null.</summary>
    public static Estimate Undefined(UndefinedReason reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new Estimate(0, reason);
    }
}
