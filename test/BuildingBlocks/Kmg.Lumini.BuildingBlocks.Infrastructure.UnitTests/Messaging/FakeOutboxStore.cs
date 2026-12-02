using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

// An outbox table in memory: what the EF Core store does, without the database.
internal sealed class FakeOutboxStore : IOutboxStore
{
    public sealed class Row(OutboxEnvelope message)
    {
        public OutboxEnvelope Message { get; } = message;

        public DateTimeOffset? SentAt { get; set; }

        public int Attempts { get; set; }

        public string? LastError { get; set; }
    }

    public List<Row> Rows { get; } = [];

    public int Completions { get; private set; }

    public Row this[Guid id] => Rows.Single(row => row.Message.Id == id);

    public void Stage(OutboxEnvelope message) => Rows.Add(new Row(message));

    public Task<IReadOnlyList<OutboxEnvelope>> ClaimPendingAsync(int batchSize, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OutboxEnvelope>>(Rows
            .Where(row => row.SentAt is null)
            .OrderBy(row => row.Message.OccurredAt)
            .Take(batchSize)
            .Select(row => row.Message)
            .ToList());

    public void MarkSent(Guid id, DateTimeOffset sentAt) => this[id].SentAt = sentAt;

    public void MarkFailed(Guid id, string error)
    {
        this[id].Attempts++;
        this[id].LastError = error;
    }

    public Task CompleteAsync(CancellationToken cancellationToken)
    {
        Completions++;
        return Task.CompletedTask;
    }

    public Task DeleteSentBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        Rows.RemoveAll(row => row.SentAt < cutoff);
        return Task.CompletedTask;
    }
}
