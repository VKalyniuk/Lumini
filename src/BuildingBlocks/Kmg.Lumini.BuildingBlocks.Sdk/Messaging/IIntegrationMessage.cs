namespace Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

/// <summary>
/// Marks a record as an integration message: a fact one service reports to others over the bus,
/// after the command that produced it has committed.
/// </summary>
/// <remarks>
/// Declared in the publishing service's <c>*.Sdk</c>, so a consumer references the publisher's SDK
/// as it does for calls. The record's name is the message's name and its routing key, so a message
/// is never renamed once published, and changes only by adding optional fields. No members: the
/// message id and the time it was raised belong to the envelope the outbox writes.
/// </remarks>
public interface IIntegrationMessage;
