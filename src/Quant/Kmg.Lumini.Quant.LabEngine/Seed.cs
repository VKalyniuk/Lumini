using System.Buffers.Binary;
using System.Globalization;

namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// A lab's 32-bit seed (ENG-35). Its text is always 8 lowercase hex digits, zero-padded
/// (DEC-20); the default is <c>3f9a01c2</c> for every lab unless the lab's document states
/// another (DEC-21).
/// </summary>
public readonly record struct Seed(uint Value)
{
    /// <summary>The engine-wide default seed, <c>3f9a01c2</c>.</summary>
    public static Seed Default { get; } = new(0x3f9a01c2u);

    /// <summary>The seed as 8 lowercase hex digits, zero-padded, with no prefix.</summary>
    public override string ToString() => Value.ToString("x8", CultureInfo.InvariantCulture);

    /// <summary>
    /// A new seed from 4 bytes that <paramref name="fill"/> writes, read as a little-endian
    /// <c>uint</c> ("New seed", ENG-35). The caller passes a non-deterministic source such as
    /// <c>RandomNumberGenerator.Fill</c>; the engine itself never reads one.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="fill"/> is null.</exception>
    public static Seed New(Action<Span<byte>> fill)
    {
        ArgumentNullException.ThrowIfNull(fill);

        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        fill(bytes);
        return new Seed(BinaryPrimitives.ReadUInt32LittleEndian(bytes));
    }

    /// <summary>
    /// Parses a seed's text: surrounding whitespace is trimmed, letter case is ignored, an
    /// optional <c>0x</c> or <c>0X</c> prefix is accepted, then 1 to 8 characters from
    /// <c>0-9a-f</c> are required. On refusal returns <c>false</c> and <c>default</c>.
    /// </summary>
    public static bool TryParse(string? text, out Seed seed)
    {
        seed = default;
        if (text is null)
        {
            return false;
        }

        var digits = text.AsSpan().Trim();
        if (digits.Length >= 2 && digits[0] == '0' && digits[1] is 'x' or 'X')
        {
            digits = digits[2..];
        }

        if (digits.Length is < 1 or > 8)
        {
            return false;
        }

        uint value = 0;
        foreach (var c in digits)
        {
            uint digit;
            if (c is >= '0' and <= '9')
            {
                digit = (uint)(c - '0');
            }
            else if (c is >= 'a' and <= 'f')
            {
                digit = (uint)(c - 'a' + 10);
            }
            else if (c is >= 'A' and <= 'F')
            {
                digit = (uint)(c - 'A' + 10);
            }
            else
            {
                return false;
            }

            value = (value << 4) | digit;
        }

        seed = new Seed(value);
        return true;
    }
}
