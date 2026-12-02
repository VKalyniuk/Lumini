namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// A message as a consumer receives it: its id, its name, its serialized body, and the headers the
/// broker delivered it with - among them <c>x-death</c>, from which its retries are counted.
/// </summary>
public sealed record IncomingMessage(
    Guid MessageId,
    string Type,
    string Payload,
    IReadOnlyDictionary<string, object?>? Headers = null);

/// <summary>What the consumer does with a message once the dispatcher has tried it.</summary>
public enum Disposition
{
    /// <summary>Handled, or handled before: acknowledge it.</summary>
    Acknowledge,

    /// <summary>The handler threw: reject it into the retry queue, to come back after the delay.</summary>
    Retry,

    /// <summary>The handler threw and its retries are used up: move it to the dead-letter queue.</summary>
    DeadLetter,
}
