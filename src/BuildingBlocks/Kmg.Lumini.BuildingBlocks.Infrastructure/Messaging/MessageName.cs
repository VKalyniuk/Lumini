namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The name a message travels under: the record's own name. It is the routing key on the broker and
/// the <c>type</c> of an outbox row, which is why a message is never renamed once published.
/// </summary>
public static class MessageName
{
    public static string Of(Type messageType)
    {
        ArgumentNullException.ThrowIfNull(messageType);

        return messageType.Name;
    }

    public static string Of<TMessage>() => Of(typeof(TMessage));
}
