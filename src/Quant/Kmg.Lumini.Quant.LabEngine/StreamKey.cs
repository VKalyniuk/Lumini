namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// Deterministic stream derivation (ENG-31): a stream's key is a function of the seed, the lab,
/// the stream's name and the item index, and of nothing else.
/// </summary>
public static class StreamKey
{
    // ASCII "QUANT", a domain separator.
    private const ulong DomainSeparator = 0x5155414E54UL;

    /// <summary>
    /// The part of a stream's key that does not depend on the item index:
    /// <c>Mix(Mix(Mix(seed ^ "QUANT") ^ Fnv(labId)) ^ Fnv(streamName))</c>.
    /// </summary>
    /// <param name="seed">The lab's seed.</param>
    /// <param name="labId">The lab's id; non-empty, ASCII <c>[a-z0-9_-]</c> only.</param>
    /// <param name="streamName">The stream's name; non-empty, ASCII <c>[a-z0-9_-]</c> only.</param>
    public static ulong Base(Seed seed, string labId, string streamName)
    {
        EnsureName(labId, nameof(labId));
        EnsureName(streamName, nameof(streamName));

        var h = SplitMix64.Mix(seed.Value ^ DomainSeparator);
        h = SplitMix64.Mix(h ^ Fnv1a.Hash(labId));
        return SplitMix64.Mix(h ^ Fnv1a.Hash(streamName));
    }

    /// <summary>The key of item <paramref name="index"/>: <c>Mix(baseKey ^ Mix(index + Gamma))</c>.</summary>
    public static ulong Item(ulong baseKey, ulong index) =>
        SplitMix64.Mix(baseKey ^ SplitMix64.Mix(index + SplitMix64.Gamma));

    private static void EnsureName(string value, string paramName)
    {
        ArgumentException.ThrowIfNullOrEmpty(value, paramName);
        foreach (var c in value)
        {
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' or '-'))
            {
                throw new ArgumentException("Must contain only the ASCII characters a-z, 0-9, '_' and '-'.", paramName);
            }
        }
    }
}
