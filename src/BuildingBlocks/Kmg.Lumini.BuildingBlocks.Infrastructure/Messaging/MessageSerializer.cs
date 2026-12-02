using System.Text.Json;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// How a message body is written to the outbox and read back by a consumer: JSON, web defaults.
/// One place, so the two sides never disagree.
/// </summary>
internal static class MessageSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(object message) =>
        JsonSerializer.Serialize(message, message.GetType(), Options);

    public static object Deserialize(string payload, Type messageType) =>
        JsonSerializer.Deserialize(payload, messageType, Options)
        ?? throw new JsonException($"The payload of a {messageType.Name} is empty.");
}
