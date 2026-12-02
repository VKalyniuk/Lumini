using System.Globalization;

namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// An sRGB colour as a token writes it (#rgb, #rrggbb, #rrggbbaa, rgb(), rgba()), and the WCAG 2.2
// contrast ratio. A translucent colour is first composited over its opaque background
// (source-over, in gamma-encoded sRGB, as browsers blend), then compared.
public readonly record struct CssColor(double R, double G, double B, double A)
{
    public bool IsOpaque => A >= 1.0;

    public static CssColor Parse(string value)
    {
        var text = value.Trim();
        if (text.StartsWith('#'))
        {
            return ParseHex(text[1..], value);
        }

        var open = text.IndexOf('(');
        if (open > 0 && text.EndsWith(')'))
        {
            var function = text[..open].Trim().ToLowerInvariant();
            if (function is "rgb" or "rgba")
            {
                return ParseRgb(text[(open + 1)..^1], value);
            }
        }

        throw new FormatException($"'{value}' is not a literal sRGB colour (hex, rgb() or rgba()).");
    }

    // Source-over: this colour painted over an opaque background.
    public CssColor Over(CssColor background)
    {
        if (!background.IsOpaque)
        {
            throw new ArgumentException($"The background {background} is not opaque.", nameof(background));
        }

        return new CssColor(
            (A * R) + ((1 - A) * background.R),
            (A * G) + ((1 - A) * background.G),
            (A * B) + ((1 - A) * background.B),
            1.0);
    }

    // WCAG 2.2 relative luminance of an opaque colour.
    public double RelativeLuminance()
    {
        static double Channel(double value)
        {
            var c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(R)) + (0.7152 * Channel(G)) + (0.0722 * Channel(B));
    }

    // The WCAG 2.2 contrast ratio of a foreground over an opaque background.
    public static double ContrastRatio(CssColor foreground, CssColor background)
    {
        var a = foreground.Over(background).RelativeLuminance();
        var b = background.RelativeLuminance();
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static CssColor ParseHex(string hex, string value)
    {
        if (hex.Length is 3 or 4)
        {
            hex = string.Concat(hex.Select(c => $"{c}{c}"));
        }

        if (hex.Length is not (6 or 8) || !hex.All(Uri.IsHexDigit))
        {
            throw new FormatException($"'{value}' is not a hex colour.");
        }

        int Byte(int index) => int.Parse(hex.AsSpan(index * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        return new CssColor(Byte(0), Byte(1), Byte(2), hex.Length == 8 ? Byte(3) / 255.0 : 1.0);
    }

    private static CssColor ParseRgb(string arguments, string value)
    {
        // Both the legacy "r, g, b, a" and the modern "r g b / a" syntax.
        var parts = arguments
            .Replace("/", " ", StringComparison.Ordinal)
            .Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is not (3 or 4))
        {
            throw new FormatException($"'{value}' is not an rgb() colour.");
        }

        double Channel(string part) => part.EndsWith('%')
            ? Number(part[..^1]) * 255.0 / 100.0
            : Number(part);

        double Alpha(string part) => part.EndsWith('%')
            ? Number(part[..^1]) / 100.0
            : Number(part);

        return new CssColor(
            Channel(parts[0]),
            Channel(parts[1]),
            Channel(parts[2]),
            parts.Length == 4 ? Alpha(parts[3]) : 1.0);
    }

    private static double Number(string text) =>
        double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
