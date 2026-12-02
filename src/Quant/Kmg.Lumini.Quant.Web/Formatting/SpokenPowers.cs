namespace Kmg.Lumini.Quant.Web.Formatting;

/// <summary>
/// The two templates <see cref="NumberFormat.RealSpoken"/> reads E notation with, in the page's
/// language (spec Q-061, DEC-446): <see cref="Positive"/> for a positive exponent,
/// <see cref="Negative"/> for a negative one; {0} is the mantissa, {1} the absolute exponent. It
/// holds no words: a lab text class supplies them through its <c>Powers</c>.
/// </summary>
public readonly record struct SpokenPowers(string Positive, string Negative);
