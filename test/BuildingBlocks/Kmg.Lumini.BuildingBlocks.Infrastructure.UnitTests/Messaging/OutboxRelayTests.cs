using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class OutboxRelayTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);

    // A broker that records what it confirmed, and refuses what it is told to refuse.
    private sealed class FakeTransport : IMessageTransport
    {
        public List<Guid> Sent { get; } = [];

        public Func<OutboxEnvelope, Task>? OnSend { get; set; }

        public async Task SendAsync(OutboxEnvelope message, CancellationToken cancellationToken)
        {
            if (OnSend is not null)
            {
                await OnSend(message);
            }

            Sent.Add(message.Id);
        }
    }

    private readonly FakeOutboxStore _outbox = new();
    private readonly FakeTransport _transport = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly MessagingOptions _options = new();

    private OutboxRelay Relay() => new(_outbox, _transport, _options, _time, NullLogger<OutboxRelay>.Instance);

    private Guid Stage(int minutesAfterStart)
    {
        var id = new Guid(minutesAfterStart + 1, 0, 0, new byte[8]);
        _outbox.Stage(new OutboxEnvelope(id, "SomethingHappenedMessage", "{}", Start.AddMinutes(minutesAfterStart)));
        return id;
    }

    [Fact]
    public async Task RelayOnce_SendsPendingMessagesInTheOrderWritten()
    {
        var second = Stage(2);
        var first = Stage(1);
        var third = Stage(3);

        var allSent = await Relay().RelayOnce(CancellationToken.None);

        allSent.ShouldBeTrue();
        _transport.Sent.ShouldBe([first, second, third]);
        _outbox.Rows.ShouldAllBe(row => row.SentAt != null);
    }

    [Fact]
    public async Task RelayOnce_MarksAMessageSentOnlyAfterTheBrokerConfirms()
    {
        var id = Stage(0);
        var confirm = new TaskCompletionSource();
        _transport.OnSend = _ => confirm.Task;

        var pass = Relay().RelayOnce(CancellationToken.None);

        _outbox[id].SentAt.ShouldBeNull();

        _time.Advance(TimeSpan.FromSeconds(1));
        confirm.SetResult();
        await pass;

        _outbox[id].SentAt.ShouldBe(Start.AddSeconds(1));
    }

    [Fact]
    public async Task RelayOnce_WhenTheBrokerRefuses_LeavesTheMessagePendingAndCountsTheAttempt()
    {
        var id = Stage(0);
        _transport.OnSend = _ => throw new InvalidOperationException("nack");

        var allSent = await Relay().RelayOnce(CancellationToken.None);

        allSent.ShouldBeFalse();
        _outbox[id].SentAt.ShouldBeNull();
        _outbox[id].Attempts.ShouldBe(1);
        _outbox[id].LastError.ShouldBe("nack");
    }

    // The outbox never gives a message up: however many passes the broker refuses, the next pass
    // tries again, and the first that is confirmed sends it.
    [Fact]
    public async Task RelayOnce_KeepsRetryingAMessageTheBrokerRefuses()
    {
        var id = Stage(0);
        _transport.OnSend = _ => throw new InvalidOperationException("nack");

        for (var pass = 0; pass < 20; pass++)
        {
            await Relay().RelayOnce(CancellationToken.None);
        }

        _outbox[id].Attempts.ShouldBe(20);
        _outbox[id].SentAt.ShouldBeNull();

        _transport.OnSend = null;
        await Relay().RelayOnce(CancellationToken.None);

        _transport.Sent.ShouldBe([id]);
        _outbox[id].SentAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task RelayOnce_WithNothingPending_SendsNothing()
    {
        var allSent = await Relay().RelayOnce(CancellationToken.None);

        allSent.ShouldBeTrue();
        _transport.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task RelayOnce_WhileTheBrokerIsUnreachable_LeavesEveryMessagePending()
    {
        Stage(0);
        Stage(1);
        Stage(2);
        _transport.OnSend = _ => throw new InvalidOperationException("The broker is unreachable.");

        var allSent = await Relay().RelayOnce(CancellationToken.None);

        allSent.ShouldBeFalse();
        _transport.Sent.ShouldBeEmpty();
        _outbox.Rows.ShouldAllBe(row => row.SentAt == null);
        _outbox.Completions.ShouldBe(1);
    }

    [Fact]
    public async Task RelayOnce_DeletesSentRowsOlderThanTheRetention()
    {
        _options.Retention = TimeSpan.FromDays(2);
        var old = Stage(0);
        var recent = Stage(1);
        var pending = Stage(2);
        _outbox[old].SentAt = Start;
        _outbox[recent].SentAt = Start.AddDays(1);
        _transport.OnSend = _ => throw new InvalidOperationException("nack");
        _time.Advance(TimeSpan.FromDays(2) + TimeSpan.FromHours(1));

        await Relay().RelayOnce(CancellationToken.None);

        _outbox.Rows.Select(row => row.Message.Id).ShouldBe([recent, pending]);
    }
}
