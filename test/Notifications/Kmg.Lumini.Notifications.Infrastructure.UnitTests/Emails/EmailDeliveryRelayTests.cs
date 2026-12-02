using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Domain.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Emails;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Emails;

public sealed class EmailDeliveryRelayTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);

    // The table: claims the pending delivery due longest ago, and logs every claim and completion,
    // so a test can see that each delivery is completed before the next is claimed.
    private sealed class FakeStore : IEmailDeliveryStore
    {
        public List<EmailDelivery> Rows { get; } = [];

        public List<string> Log { get; } = [];

        private EmailDelivery? _claimed;

        public Task<EmailDelivery?> ClaimNextDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
        {
            _claimed.ShouldBeNull("a delivery was claimed while another was still held");
            _claimed = Rows
                .Where(row => row.Status == EmailDeliveryStatus.Pending && row.NextAttemptAt <= now)
                .OrderBy(row => row.NextAttemptAt)
                .FirstOrDefault();
            if (_claimed is not null)
            {
                Log.Add($"claim {_claimed.Recipient}");
            }

            return Task.FromResult(_claimed);
        }

        public Task CompleteAsync(CancellationToken cancellationToken)
        {
            Log.Add($"complete {_claimed!.Recipient}");
            _claimed = null;
            return Task.CompletedTask;
        }

        public Task DeleteFinishedAsync(DateTimeOffset sentBefore, DateTimeOffset failedBefore, CancellationToken cancellationToken)
        {
            Rows.RemoveAll(row =>
                (row.Status == EmailDeliveryStatus.Sent && row.SentAt < sentBefore)
                || (row.Status == EmailDeliveryStatus.Failed && row.FailedAt < failedBefore));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];

        public Func<EmailMessage, EmailSendResult> Reply { get; set; } = _ => EmailSendResult.Sent;

        public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);
            return Task.FromResult(Reply(message));
        }
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception) + exception);
    }

    private readonly FakeStore _store = new();
    private readonly FakeSender _sender = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly CapturingLogger<EmailDeliveryRelay> _logger = new();
    private readonly EmailOptions _options = new() { From = "Lumini <no-reply@lumini.local>" };

    private Task DeliverOnce() =>
        new EmailDeliveryRelay(_store, _sender, _options, _time, _logger).DeliverOnce(CancellationToken.None);

    private EmailDelivery Due(string recipient, int minutesAgo = 0)
    {
        var delivery = EmailDelivery.Create(recipient, "Your invitation", "Open the link", "<a>link</a>", Start.AddMinutes(-minutesAgo));
        _store.Rows.Add(delivery);
        return delivery;
    }

    [Fact]
    public async Task DeliverOnce_SendsEachDueDelivery()
    {
        Due("ada@lumini.local", minutesAgo: 2);
        Due("bob@lumini.local", minutesAgo: 1);

        await DeliverOnce();

        _sender.Sent.Select(message => message.To).ShouldBe(["ada@lumini.local", "bob@lumini.local"]);
        var first = _sender.Sent[0];
        first.Subject.ShouldBe("Your invitation");
        first.TextBody.ShouldBe("Open the link");
        first.HtmlBody.ShouldBe("<a>link</a>");
    }

    [Fact]
    public async Task DeliverOnce_WithNothingDue_SendsNothing()
    {
        var later = Due("ada@lumini.local");
        later.RecordTransientFailure("451", Start, TimeSpan.FromMinutes(1), maxAttempts: 6);

        await DeliverOnce();

        _sender.Sent.ShouldBeEmpty();
        _store.Log.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeliverOnce_StopsAtTheConfiguredBatchSize()
    {
        _options.Delivery.BatchSize = 2;
        Due("ada@lumini.local", minutesAgo: 3);
        Due("bob@lumini.local", minutesAgo: 2);
        var third = Due("cyd@lumini.local", minutesAgo: 1);

        await DeliverOnce();

        _sender.Sent.Count.ShouldBe(2);
        third.Status.ShouldBe(EmailDeliveryStatus.Pending);
    }

    [Fact]
    public async Task DeliverOnce_WhenTheSenderSucceeds_MarksTheDeliverySent()
    {
        var delivery = Due("ada@lumini.local");

        await DeliverOnce();

        delivery.Status.ShouldBe(EmailDeliveryStatus.Sent);
        delivery.SentAt.ShouldBe(Start);
        delivery.Subject.ShouldBeNull();
    }

    [Fact]
    public async Task DeliverOnce_OnATransientFailure_SchedulesTheNextAttempt()
    {
        var delivery = Due("ada@lumini.local");
        delivery.RecordTransientFailure("451", Start.AddMinutes(-5), TimeSpan.FromMinutes(1), maxAttempts: 6);
        _sender.Reply = _ => EmailSendResult.TransientFailure("451 try later", serverUnreachable: false);

        await DeliverOnce();

        // The second failed attempt waits twice the initial delay.
        delivery.Status.ShouldBe(EmailDeliveryStatus.Pending);
        delivery.Attempts.ShouldBe(2);
        delivery.LastError.ShouldBe("451 try later");
        delivery.NextAttemptAt.ShouldBe(Start + 2 * _options.Delivery.InitialRetryDelay);
    }

    [Fact]
    public async Task DeliverOnce_OnATransientFailureAtTheLimit_MarksTheDeliveryFailed()
    {
        _options.Delivery.MaxAttempts = 2;
        var delivery = Due("ada@lumini.local");
        delivery.RecordTransientFailure("451", Start.AddMinutes(-5), TimeSpan.FromMinutes(1), maxAttempts: 2);
        _sender.Reply = _ => EmailSendResult.TransientFailure("451 try later", serverUnreachable: false);

        await DeliverOnce();

        delivery.Status.ShouldBe(EmailDeliveryStatus.Failed);
        delivery.FailedAt.ShouldBe(Start);
    }

    [Fact]
    public async Task DeliverOnce_OnAPermanentFailure_MarksTheDeliveryFailed()
    {
        var delivery = Due("ada@lumini.local");
        _sender.Reply = _ => EmailSendResult.PermanentFailure("550 no such mailbox");

        await DeliverOnce();

        delivery.Status.ShouldBe(EmailDeliveryStatus.Failed);
        delivery.LastError.ShouldBe("550 no such mailbox");
    }

    [Fact]
    public async Task DeliverOnce_CompletesEachDeliveryBeforeClaimingTheNext()
    {
        Due("ada@lumini.local", minutesAgo: 2);
        Due("bob@lumini.local", minutesAgo: 1);

        await DeliverOnce();

        _store.Log.ShouldBe(["claim ada@lumini.local", "complete ada@lumini.local", "claim bob@lumini.local", "complete bob@lumini.local"]);
    }

    [Fact]
    public async Task DeliverOnce_AfterAFailureForOneDelivery_ContinuesWithTheNext()
    {
        var refused = Due("ada@lumini.local", minutesAgo: 3);
        var busy = Due("bob@lumini.local", minutesAgo: 2);
        var fine = Due("cyd@lumini.local", minutesAgo: 1);
        _sender.Reply = message => message.To switch
        {
            "ada@lumini.local" => EmailSendResult.PermanentFailure("550"),
            "bob@lumini.local" => EmailSendResult.TransientFailure("452", serverUnreachable: false),
            _ => EmailSendResult.Sent,
        };

        await DeliverOnce();

        refused.Status.ShouldBe(EmailDeliveryStatus.Failed);
        busy.Status.ShouldBe(EmailDeliveryStatus.Pending);
        fine.Status.ShouldBe(EmailDeliveryStatus.Sent);
    }

    [Fact]
    public async Task DeliverOnce_WhenTheServerIsUnreachable_EndsThePass()
    {
        var first = Due("ada@lumini.local", minutesAgo: 2);
        var second = Due("bob@lumini.local", minutesAgo: 1);
        _sender.Reply = _ => EmailSendResult.TransientFailure("connection refused", serverUnreachable: true);

        await DeliverOnce();

        _sender.Sent.ShouldHaveSingleItem();
        first.Attempts.ShouldBe(1);
        _store.Log.ShouldBe(["claim ada@lumini.local", "complete ada@lumini.local"]);
        second.Attempts.ShouldBe(0);
    }

    [Fact]
    public async Task DeliverOnce_WhenTheSenderThrows_TreatsItAsUnreachable()
    {
        var first = Due("ada@lumini.local", minutesAgo: 2);
        var second = Due("bob@lumini.local", minutesAgo: 1);
        _sender.Reply = _ => throw new InvalidOperationException("boom");

        await DeliverOnce();

        first.Status.ShouldBe(EmailDeliveryStatus.Pending);
        first.Attempts.ShouldBe(1);
        first.LastError.ShouldNotBeNull().ShouldContain("boom");
        second.Attempts.ShouldBe(0);
    }

    [Fact]
    public async Task DeliverOnce_NeverLogsTheSubjectOrBody()
    {
        Due("ada@lumini.local", minutesAgo: 3);
        Due("bob@lumini.local", minutesAgo: 2);
        Due("cyd@lumini.local", minutesAgo: 1);
        _sender.Reply = message => message.To switch
        {
            "ada@lumini.local" => EmailSendResult.PermanentFailure("550"),
            "bob@lumini.local" => EmailSendResult.TransientFailure("452", serverUnreachable: false),
            _ => EmailSendResult.Sent,
        };

        await DeliverOnce();

        _logger.Messages.ShouldNotBeEmpty();
        _logger.Messages.ShouldAllBe(message =>
            !message.Contains("Your invitation") && !message.Contains("Open the link") && !message.Contains("<a>link</a>"));
    }

    [Fact]
    public async Task DeliverOnce_DeletesSentDeliveriesOlderThanTheirRetention()
    {
        var old = Due("ada@lumini.local");
        old.MarkSent(Start - _options.Retention.Sent - TimeSpan.FromMinutes(1));
        var recent = Due("bob@lumini.local");
        recent.MarkSent(Start - _options.Retention.Sent + TimeSpan.FromMinutes(1));

        await DeliverOnce();

        _store.Rows.ShouldBe([recent]);
    }

    [Fact]
    public async Task DeliverOnce_DeletesFailedDeliveriesOlderThanTheirRetention()
    {
        // Older than a sent one would be kept, younger than the failed retention: it stays.
        var kept = Due("ada@lumini.local");
        kept.RecordPermanentFailure("550", Start - _options.Retention.Sent - TimeSpan.FromDays(1));
        var old = Due("bob@lumini.local");
        old.RecordPermanentFailure("550", Start - _options.Retention.Failed - TimeSpan.FromMinutes(1));

        await DeliverOnce();

        _store.Rows.ShouldBe([kept]);
    }
}
