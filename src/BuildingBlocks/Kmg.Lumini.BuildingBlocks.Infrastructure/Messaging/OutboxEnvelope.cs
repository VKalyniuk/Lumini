namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// A message as the outbox holds it: its id, its name, its serialized body and when it was raised.
/// The envelope, not the contract, carries the id and the time.
/// </summary>
public sealed record OutboxEnvelope(Guid Id, string Type, string Payload, DateTimeOffset OccurredAt);
