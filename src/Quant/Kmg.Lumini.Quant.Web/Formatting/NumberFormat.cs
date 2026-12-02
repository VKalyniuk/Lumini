using System.Globalization;
using System.Text;
using Kmg.Lumini.Quant.LabEngine;

namespace Kmg.Lumini.Quant.Web.Formatting;

/// <summary>
/// The one number format of the Quant UI: the fixed "en" profile (spec Q-006, 2.7). Digits and
/// the decimal point are invariant; an integer part of four or more digits is grouped in threes
/// with a narrow no-break space (U+202F); a negative value carries the minus sign U+2212.
/// <see cref="Real"/> keeps a fixed number of significant digits, trailing zeros included, so a
/// readout keeps its width (UX-41), and writes E notation ("2.972e−6") when the value after
/// rounding is outside 0.0001-9 999 000 in magnitude (DEC-57); <see cref="RealSpoken"/> is its
/// reading for assistive technology, in the caller's words: the class holds no word, a lab text
/// class passes its <see cref="SpokenPowers"/> templates (DEC-446). <see cref="Plain"/> writes
/// the shortest form in fixed notation, never an exponent, for range labels, messages and
/// typed-field values. The current
/// culture is never read, so a number reads the same on the server prerender and in every browser.
/// <see cref="Prose"/> writes the same numbers for sans running text, <see cref="Prose.Real"/>
/// included, grouped with a no-break space (U+00A0) instead, because U+202F is too narrow in the
/// body face to show a gap (DEC-183).
/// </summary>
public static class NumberFormat
{
    /// <summary>The group separator: narrow no-break space.</summary>
    public const char GroupSeparator = '\u202F';

    /// <summary>The group separator of a number inside sans running text: no-break space (DEC-183).</summary>
    public const char ProseGroupSeparator = '\u00A0';

    /// <summary>The minus sign.</summary>
    public const char Minus = '−';

    /// <summary>What an undefined estimate shows: an em dash.</summary>
    public const string Undefined = "—";

    /// <summary>The default number of significant digits of a real value.</summary>
    public const int DefaultSignificantDigits = 4;

    /// <summary>
    /// <paramref name="value"/> with exactly <paramref name="significantDigits"/> significant
    /// digits, trailing zeros kept, in fixed notation: 3.14159 is "3.142", 4 is "4.000", 0.05 is
    /// "0.05000", -0.5 is "−0.5000", 12345.6 is "12 350". Rounding is half away from zero, applied
    /// to the value's shortest decimal digits, so 1234.5 is "1 235" and 0.125 at two digits is
    /// "0.13". When the first digit after rounding is below 10^-4 or above 10^6, E notation
    /// (DEC-57): -0.000002972 is "−2.972e−6", 12340000 is "1.234e7", 3e-6 at one digit is "3e−6".
    /// Zero is "0.000" (as many digits as asked). NaN is "—"; an infinity is "∞" or "−∞".
    /// </summary>
    public static string Real(double value, int significantDigits = DefaultSignificantDigits) =>
        Real(value, significantDigits, GroupSeparator);

    // Real with the group separator of fixed notation; E notation, zero, NaN and an infinity have
    // no group and read the same with either separator.
    private static string Real(double value, int significantDigits, char separator)
    {
        var (digits, exponent, special) = Rounded(value, significantDigits);
        if (special is not null)
        {
            return special;
        }

        return Exponential(exponent)
            ? Mantissa(digits, value < 0) + "e" + Signed(exponent)
            : Layout(digits, exponent, value < 0, separator);
    }

    /// <summary>
    /// <see cref="Real"/> as assistive technology reads it: the same text in fixed notation and
    /// for zero, NaN and an infinity; for E notation the caller's template, never an "e"
    /// (DEC-57, DEC-446): <see cref="SpokenPowers.Negative"/> for a negative exponent, else
    /// <see cref="SpokenPowers.Positive"/>, {0} the mantissa as <see cref="Real"/> writes it and
    /// {1} the absolute exponent - in English "2.972 times 10 to the power minus 6".
    /// </summary>
    public static string RealSpoken(double value, SpokenPowers powers, int significantDigits = DefaultSignificantDigits)
    {
        var (digits, exponent, special) = Rounded(value, significantDigits);
        if (special is not null || !Exponential(exponent))
        {
            return Real(value, significantDigits);
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            exponent < 0 ? powers.Negative : powers.Positive,
            Mantissa(digits, value < 0),
            Math.Abs(exponent).ToString(CultureInfo.InvariantCulture));
    }

    // Outside fixed notation's range: the first digit below 10^-4 or above 10^6 (DEC-57).
    private static bool Exponential(int exponent) => exponent is < -4 or > 6;

    // d.ddd of E notation, trailing zeros kept, with the minus sign of a negative value.
    private static string Mantissa(string digits, bool negative) =>
        (negative ? Minus.ToString() : string.Empty)
        + digits[0]
        + (digits.Length > 1 ? "." + digits[1..] : string.Empty);

    // An exponent in ASCII digits, U+2212 when negative, no '+' and no leading zeros.
    private static string Signed(int exponent) =>
        (exponent < 0 ? Minus.ToString() : string.Empty)
        + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);

    // The value's significantDigits digits after rounding and the power of ten of the first, or
    // the whole text of zero, NaN or an infinity.
    private static (string Digits, int Exponent, string? Special) Rounded(double value, int significantDigits)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(significantDigits, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(significantDigits, 17);

        if (NonFinite(value) is { } special)
        {
            return (string.Empty, 0, special);
        }

        var (digits, exponent) = Decompose(Math.Abs(value));
        if (digits.Length == 0)
        {
            return (string.Empty, 0, Layout(new string('0', significantDigits), 0, negative: false, GroupSeparator));
        }

        var (rounded, roundedExponent) = Round(digits, exponent, significantDigits);
        return (rounded, roundedExponent, null);
    }

    // Shortest digits, the first at 10^exponent, rounded half away from zero to exactly
    // significantDigits digits, trailing zeros kept.
    private static (string Digits, int Exponent) Round(string digits, int exponent, int significantDigits)
    {
        if (digits.Length > significantDigits)
        {
            var roundUp = digits[significantDigits] >= '5';
            digits = digits[..significantDigits];
            if (roundUp)
            {
                (digits, var carried) = Increment(digits);
                if (carried)
                {
                    // 9.9996 -> 10.00: one more leading digit, keeping the count.
                    digits = digits[..significantDigits];
                    exponent++;
                }
            }
        }
        else
        {
            digits = digits.PadRight(significantDigits, '0');
        }

        return (digits, exponent);
    }

    /// <summary>
    /// <paramref name="value"/> in its shortest round-trip form, in fixed notation, trailing zeros
    /// dropped: 4 is "4", 0.05 is "0.05", -10 is "−10", 100000 is "100 000". For range labels,
    /// messages and typed-field values, not for readouts. NaN is "—"; an infinity is "∞" or "−∞".
    /// </summary>
    public static string Plain(double value) => Plain(value, GroupSeparator);

    private static string Plain(double value, char separator)
    {
        if (NonFinite(value) is { } special)
        {
            return special;
        }

        var (digits, exponent) = Decompose(Math.Abs(value));
        return digits.Length == 0 ? "0" : Layout(digits, exponent, value < 0, separator);
    }

    private static string? NonFinite(double value) =>
        double.IsNaN(value) ? Undefined
        : double.IsPositiveInfinity(value) ? "∞"
        : double.IsNegativeInfinity(value) ? Minus + "∞"
        : null;

    // The shortest round-trip decimal digits of a non-negative finite value, without leading or
    // trailing zeros, and the power of ten of the first digit; zero has no digits.
    private static (string Digits, int Exponent) Decompose(double magnitude)
    {
        var text = magnitude.ToString("R", CultureInfo.InvariantCulture);
        var exponentAt = text.IndexOfAny(['E', 'e']);
        var power = 0;
        if (exponentAt >= 0)
        {
            power = int.Parse(text[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            text = text[..exponentAt];
        }

        var pointAt = text.IndexOf('.');
        var integerLength = pointAt >= 0 ? pointAt : text.Length;
        var all = text.Replace(".", string.Empty, StringComparison.Ordinal);
        var exponent = integerLength - 1 + power;

        var leading = 0;
        while (leading < all.Length && all[leading] == '0')
        {
            leading++;
        }

        all = all[leading..].TrimEnd('0');
        return (all, exponent - leading);
    }

    // digits + 1 in the last place; carried is true when the result gained a leading digit.
    private static (string Digits, bool Carried) Increment(string digits)
    {
        var chars = digits.ToCharArray();
        for (var i = chars.Length - 1; i >= 0; i--)
        {
            if (chars[i] != '9')
            {
                chars[i]++;
                return (new string(chars), false);
            }

            chars[i] = '0';
        }

        return ("1" + new string(chars), true);
    }

    // Fixed notation of digits d1 d2 ... with d1 at 10^exponent; no digit is added or dropped
    // except the zeros fixed notation needs.
    private static string Layout(string digits, int exponent, bool negative, char separator)
    {
        string integerPart;
        string fractionPart;
        if (exponent >= 0)
        {
            var integerLength = exponent + 1;
            integerPart = integerLength >= digits.Length
                ? digits + new string('0', integerLength - digits.Length)
                : digits[..integerLength];
            fractionPart = integerLength >= digits.Length ? string.Empty : digits[integerLength..];
        }
        else
        {
            integerPart = "0";
            fractionPart = new string('0', -exponent - 1) + digits;
        }

        var builder = new StringBuilder();
        if (negative && digits.Any(c => c != '0'))
        {
            builder.Append(Minus);
        }

        AppendGrouped(builder, integerPart, separator);
        if (fractionPart.Length > 0)
        {
            builder.Append('.').Append(fractionPart);
        }

        return builder.ToString();
    }

    /// <summary><paramref name="value"/> with its digits grouped: 5000 is "5 000", 999 is "999".</summary>
    public static string Integer(long value) => Integer(value, GroupSeparator);

    private static string Integer(long value, char separator)
    {
        var builder = new StringBuilder();
        if (value < 0)
        {
            builder.Append(Minus);
        }

        // The magnitude as an unsigned value, so long.MinValue has one too.
        var magnitude = value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value;
        AppendGrouped(builder, magnitude.ToString(CultureInfo.InvariantCulture), separator);
        return builder.ToString();
    }

    /// <summary>The estimate's value as <see cref="Real"/>, or "—" when it is undefined.</summary>
    public static string Estimate(Estimate estimate, int significantDigits = DefaultSignificantDigits)
    {
        ArgumentNullException.ThrowIfNull(estimate);
        return estimate.IsDefined ? Real(estimate.Value, significantDigits) : Undefined;
    }

    /// <summary>The estimate's value as <see cref="RealSpoken"/>, or "—" when it is undefined.</summary>
    public static string EstimateSpoken(Estimate estimate, SpokenPowers powers, int significantDigits = DefaultSignificantDigits)
    {
        ArgumentNullException.ThrowIfNull(estimate);
        return estimate.IsDefined ? RealSpoken(estimate.Value, powers, significantDigits) : Undefined;
    }

    /// <summary>Progress <paramref name="k"/> of <paramref name="n"/>: "1 234 / 5 000".</summary>
    public static string Progress(long k, long n) => Progress(k, n, GroupSeparator);

    private static string Progress(long k, long n, char separator) =>
        $"{Integer(k, separator)} / {Integer(n, separator)}";

    /// <summary>
    /// The work-warning total (spec Q-011, DEC-49): below 1 000 000 the exact total as
    /// <see cref="Integer"/> ("500 000", "999 999"); from 1 000 000 millions with exactly one
    /// decimal, ".0" kept, and a no-break space (U+00A0) before "M" ("1.0 M", "2.5 M", "5.0 M"),
    /// rounded half away from zero (1 250 000 is "1.3 M"). Never "k" and never "0.x M".
    /// </summary>
    public static string WorkTotal(long total) => WorkTotal(total, GroupSeparator);

    private static string WorkTotal(long total, char separator)
    {
        if (total > -1_000_000 && total < 1_000_000)
        {
            return Integer(total, separator);
        }

        // Tenths of a million, rounded half away from zero, in unsigned arithmetic so
        // long.MinValue has a magnitude too.
        var magnitude = total < 0 ? (ulong)(-(total + 1)) + 1 : (ulong)total;
        var tenths = (magnitude + 50_000) / 100_000;
        var whole = tenths / 10;
        var fraction = tenths % 10;

        var builder = new StringBuilder();
        if (total < 0)
        {
            builder.Append(Minus);
        }

        AppendGrouped(builder, whole.ToString(CultureInfo.InvariantCulture), separator);
        builder.Append('.')
            .Append(fraction.ToString(CultureInfo.InvariantCulture))
            .Append(' ')
            .Append('M');
        return builder.ToString();
    }

    /// <summary>
    /// The numbers of sans running text - a sentence, message, tooltip, caption, summary or Try
    /// this text: the same as <see cref="NumberFormat"/>'s members of the same name, grouped with
    /// <see cref="ProseGroupSeparator"/> (U+00A0) instead of U+202F (DEC-183). A number in a mono
    /// place - a readout, tick label, slider end label, typed field, the progress output - keeps
    /// <see cref="NumberFormat"/>'s own members.
    /// </summary>
    public static class Prose
    {
        /// <summary><see cref="NumberFormat.Plain"/> grouped with U+00A0: 100000 is "100 000".</summary>
        public static string Plain(double value) => NumberFormat.Plain(value, ProseGroupSeparator);

        /// <summary><see cref="NumberFormat.Real"/> grouped with U+00A0: 2236.07 is "2 236".</summary>
        public static string Real(double value, int significantDigits = DefaultSignificantDigits) =>
            NumberFormat.Real(value, significantDigits, ProseGroupSeparator);

        /// <summary><see cref="NumberFormat.Integer"/> grouped with U+00A0: 5000 is "5 000".</summary>
        public static string Integer(long value) => NumberFormat.Integer(value, ProseGroupSeparator);

        /// <summary><see cref="NumberFormat.Progress"/> grouped with U+00A0: "1 234 / 5 000".</summary>
        public static string Progress(long k, long n) => NumberFormat.Progress(k, n, ProseGroupSeparator);

        /// <summary><see cref="NumberFormat.WorkTotal"/> grouped with U+00A0: "500 000", "1 234.6 M".</summary>
        public static string WorkTotal(long total) => NumberFormat.WorkTotal(total, ProseGroupSeparator);
    }

    /// <summary>
    /// Reads a typed number. Every whitespace character (U+202F and the no-break space included)
    /// is ignored; the decimal separator is "."; the sign is "-", "+" or U+2212. A comma is
    /// refused, never read as a decimal or a group separator, so "1,5" is not 15. An exponent,
    /// NaN and an infinity are refused too.
    /// </summary>
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (text is null)
        {
            return false;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                continue;
            }

            builder.Append(c == Minus ? '-' : c);
        }

        var compact = builder.ToString();
        if (compact.Length == 0)
        {
            return false;
        }

        foreach (var c in compact)
        {
            if (!(char.IsAsciiDigit(c) || c is '.' or '-' or '+'))
            {
                return false;
            }
        }

        if (!double.TryParse(
                compact,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var parsed)
            || !double.IsFinite(parsed))
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static void AppendGrouped(StringBuilder builder, string digits, char separator)
    {
        if (digits.Length < 4)
        {
            builder.Append(digits);
            return;
        }

        var head = digits.Length % 3;
        if (head > 0)
        {
            builder.Append(digits, 0, head);
        }

        for (var i = head; i < digits.Length; i += 3)
        {
            if (i > 0)
            {
                builder.Append(separator);
            }

            builder.Append(digits, i, 3);
        }
    }
}
