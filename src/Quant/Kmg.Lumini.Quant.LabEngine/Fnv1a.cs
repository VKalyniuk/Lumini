namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// FNV-1a 64 over a string's characters in order. Callers pass only ASCII text, whose UTF-16
/// code units equal its UTF-8 bytes, so this is FNV-1a over the UTF-8 bytes. Never
/// <see cref="string.GetHashCode()"/>, which is randomised per process.
/// </summary>
internal static class Fnv1a
{
    private const ulong OffsetBasis = 0xCBF29CE484222325UL;
    private const ulong Prime = 0x100000001B3UL;

    public static ulong Hash(string s)
    {
        var h = OffsetBasis;
        foreach (var c in s)
        {
            h ^= c;
            h *= Prime;
        }

        return h;
    }
}
