using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// The one place cached values are turned into JSON and back, so that what is written and what
/// is read agree, and so the round trip can be tested without a database.
/// </summary>
/// <remarks>
/// Strict on reading. By default <c>System.Text.Json</c> fills a missing constructor argument
/// with its default and skips a property it does not know, so an entry written by an older
/// shape of a type would read back as a quietly wrong value - a context with no grants, say.
/// Here such a payload is no value at all, which the caller treats as a miss and rebuilds.
/// </remarks>
internal static class CacheValueSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.General)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>
    /// Reads <paramref name="json"/> as <typeparamref name="T"/>; <c>false</c> when it is of
    /// another shape.
    /// </summary>
    public static bool TryDeserialize<T>(string json, out T? value)
    {
        try
        {
            value = JsonSerializer.Deserialize<T>(json, Options);
            return true;
        }
        catch (JsonException)
        {
            value = default;
            return false;
        }
    }
}
