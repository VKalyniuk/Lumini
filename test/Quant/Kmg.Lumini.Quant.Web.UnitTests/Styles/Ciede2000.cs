namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// A colour in CIELAB (D65 white, the sRGB reference white).
public readonly record struct CieLab(double L, double A, double B);

// The CIEDE2000 colour difference (spec Q-042, DEC-296), as Sharma, Wu and Dalal (2005) state it,
// with kL = kC = kH = 1. An opaque CssColor is converted sRGB -> linear -> XYZ (D65) -> CIELAB.
// Test-only: it measures how far the measure tokens stand from the data roles drawn beside them.
public static class Ciede2000
{
    private const double WhiteX = 0.95047;
    private const double WhiteY = 1.0;
    private const double WhiteZ = 1.08883;

    public static double Between(CssColor first, CssColor second) => Delta(ToLab(first), ToLab(second));

    public static CieLab ToLab(CssColor color)
    {
        if (!color.IsOpaque)
        {
            throw new ArgumentException($"The colour {color} is not opaque.", nameof(color));
        }

        static double Linear(double value)
        {
            var c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        var r = Linear(color.R);
        var g = Linear(color.G);
        var b = Linear(color.B);

        var x = ((0.4124564 * r) + (0.3575761 * g) + (0.1804375 * b)) / WhiteX;
        var y = ((0.2126729 * r) + (0.7151522 * g) + (0.0721750 * b)) / WhiteY;
        var z = ((0.0193339 * r) + (0.1191920 * g) + (0.9503041 * b)) / WhiteZ;

        static double F(double t) =>
            t > 216.0 / 24389.0 ? Math.Cbrt(t) : ((24389.0 / 27.0 * t) + 16.0) / 116.0;

        var fx = F(x);
        var fy = F(y);
        var fz = F(z);
        return new CieLab((116.0 * fy) - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
    }

    public static double Delta(CieLab first, CieLab second)
    {
        var c1 = Math.Sqrt((first.A * first.A) + (first.B * first.B));
        var c2 = Math.Sqrt((second.A * second.A) + (second.B * second.B));
        var cMean7 = Math.Pow((c1 + c2) / 2.0, 7);
        var g = 0.5 * (1.0 - Math.Sqrt(cMean7 / (cMean7 + Math.Pow(25.0, 7))));

        var a1 = (1.0 + g) * first.A;
        var a2 = (1.0 + g) * second.A;
        var c1p = Math.Sqrt((a1 * a1) + (first.B * first.B));
        var c2p = Math.Sqrt((a2 * a2) + (second.B * second.B));
        var h1 = Hue(first.B, a1);
        var h2 = Hue(second.B, a2);

        var deltaL = second.L - first.L;
        var deltaC = c2p - c1p;
        var chromaProduct = c1p * c2p;

        double deltaHue;
        if (chromaProduct == 0)
        {
            deltaHue = 0;
        }
        else
        {
            deltaHue = h2 - h1;
            if (deltaHue > 180)
            {
                deltaHue -= 360;
            }
            else if (deltaHue < -180)
            {
                deltaHue += 360;
            }
        }

        var deltaH = 2.0 * Math.Sqrt(chromaProduct) * Math.Sin(Radians(deltaHue / 2.0));

        var lMean = (first.L + second.L) / 2.0;
        var cpMean = (c1p + c2p) / 2.0;

        double hMean;
        if (chromaProduct == 0)
        {
            hMean = h1 + h2;
        }
        else if (Math.Abs(h1 - h2) <= 180)
        {
            hMean = (h1 + h2) / 2.0;
        }
        else if (h1 + h2 < 360)
        {
            hMean = (h1 + h2 + 360) / 2.0;
        }
        else
        {
            hMean = (h1 + h2 - 360) / 2.0;
        }

        var t = 1.0
            - (0.17 * Math.Cos(Radians(hMean - 30)))
            + (0.24 * Math.Cos(Radians(2 * hMean)))
            + (0.32 * Math.Cos(Radians((3 * hMean) + 6)))
            - (0.20 * Math.Cos(Radians((4 * hMean) - 63)));

        var deltaTheta = 30.0 * Math.Exp(-Math.Pow((hMean - 275.0) / 25.0, 2));
        var cpMean7 = Math.Pow(cpMean, 7);
        var rC = 2.0 * Math.Sqrt(cpMean7 / (cpMean7 + Math.Pow(25.0, 7)));
        var lOffset = (lMean - 50) * (lMean - 50);
        var sL = 1.0 + (0.015 * lOffset / Math.Sqrt(20.0 + lOffset));
        var sC = 1.0 + (0.045 * cpMean);
        var sH = 1.0 + (0.015 * cpMean * t);
        var rT = -Math.Sin(Radians(2.0 * deltaTheta)) * rC;

        var l = deltaL / sL;
        var c = deltaC / sC;
        var h = deltaH / sH;
        return Math.Sqrt((l * l) + (c * c) + (h * h) + (rT * c * h));
    }

    private static double Hue(double b, double a)
    {
        if (a == 0 && b == 0)
        {
            return 0;
        }

        var degrees = Math.Atan2(b, a) * 180.0 / Math.PI;
        return degrees < 0 ? degrees + 360.0 : degrees;
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180.0;
}
