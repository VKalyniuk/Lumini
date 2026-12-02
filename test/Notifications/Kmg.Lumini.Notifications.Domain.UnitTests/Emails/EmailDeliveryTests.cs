using Kmg.Lumini.Notifications.Domain.Emails;

namespace Kmg.Lumini.Notifications.Domain.UnitTests.Emails;

public class EmailDeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

    private static EmailDelivery Pending(string? htmlBody = "<p>Hello</p>") =>
        EmailDelivery.Create("ada@lumini.local", "Welcome", "Hello", htmlBody, Now);

    [Fact]
    public void Create_WithValidFields_IsPendingAndDueNow()
    {
        var delivery = Pending();

        delivery.Recipient.ShouldBe("ada@lumini.local");
        delivery.Subject.ShouldBe("Welcome");
        delivery.TextBody.ShouldBe("Hello");
        delivery.HtmlBody.ShouldBe("<p>Hello</p>");
        delivery.Status.ShouldBe(EmailDeliveryStatus.Pending);
        delivery.Attempts.ShouldBe(0);
        delivery.NextAttemptAt.ShouldBe(Now);
        delivery.CreatedAt.ShouldBe(Now);
        delivery.SentAt.ShouldBeNull();
        delivery.FailedAt.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("not-an-address")]
    [InlineData("Ada <ada@lumini.local>")]
    public void Create_WithAnInvalidRecipient_Throws(string? recipient)
    {
        Should.Throw<ArgumentException>(() => EmailDelivery.Create(recipient!, "Welcome", "Hello", null, Now));
    }

    [Theory]
    [InlineData("ada@lumini.local, bob@lumini.local")]
    [InlineData("ada@lumini.local;bob@lumini.local")]
    public void Create_WithMoreThanOneRecipient_Throws(string recipient)
    {
        Should.Throw<ArgumentException>(() => EmailDelivery.Create(recipient, "Welcome", "Hello", null, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithAnEmptySubject_Throws(string? subject)
    {
        Should.Throw<ArgumentException>(() => EmailDelivery.Create("ada@lumini.local", subject!, "Hello", null, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithAnEmptyTextBody_Throws(string? textBody)
    {
        Should.Throw<ArgumentException>(() => EmailDelivery.Create("ada@lumini.local", "Welcome", textBody!, "<p>Hello</p>", Now));
    }

    [Fact]
    public void Create_WithoutAnHtmlBody_IsAllowed()
    {
        Pending(htmlBody: null).HtmlBody.ShouldBeNull();
    }

    [Fact]
    public void MarkSent_FromPending_IsSentAtThatTime()
    {
        var delivery = Pending();
        var sentAt = Now.AddSeconds(3);

        delivery.MarkSent(sentAt);

        delivery.Status.ShouldBe(EmailDeliveryStatus.Sent);
        delivery.SentAt.ShouldBe(sentAt);
    }

    [Fact]
    public void MarkSent_ClearsTheSubjectAndBodies()
    {
        var delivery = Pending();

        delivery.MarkSent(Now);

        ShouldHaveNoContent(delivery);
        delivery.Recipient.ShouldBe("ada@lumini.local");
    }

    [Fact]
    public void MarkSent_WhenNotPending_Throws()
    {
        var delivery = Pending();
        delivery.MarkSent(Now);

        Should.Throw<InvalidOperationException>(() => delivery.MarkSent(Now));
    }

    [Fact]
    public void RecordTransientFailure_BelowTheLimit_StaysPendingAndIsDueAfterTheDelay()
    {
        var delivery = Pending();

        delivery.RecordTransientFailure("451 try later", Now, TimeSpan.FromMinutes(2), maxAttempts: 6);

        delivery.Status.ShouldBe(EmailDeliveryStatus.Pending);
        delivery.Attempts.ShouldBe(1);
        delivery.NextAttemptAt.ShouldBe(Now.AddMinutes(2));
        delivery.FailedAt.ShouldBeNull();
    }

    [Fact]
    public void RecordTransientFailure_BelowTheLimit_KeepsTheSubjectAndBodies()
    {
        var delivery = Pending();

        delivery.RecordTransientFailure("451 try later", Now, OneMinute, maxAttempts: 6);

        delivery.Subject.ShouldBe("Welcome");
        delivery.TextBody.ShouldBe("Hello");
        delivery.HtmlBody.ShouldBe("<p>Hello</p>");
    }

    [Fact]
    public void RecordTransientFailure_ReachingTheLimit_IsFailedAndClearsTheSubjectAndBodies()
    {
        var delivery = Pending();
        delivery.RecordTransientFailure("451 try later", Now, OneMinute, maxAttempts: 2);

        var failedAt = Now.AddMinutes(1);
        delivery.RecordTransientFailure("451 try later", failedAt, OneMinute, maxAttempts: 2);

        delivery.Status.ShouldBe(EmailDeliveryStatus.Failed);
        delivery.Attempts.ShouldBe(2);
        delivery.FailedAt.ShouldBe(failedAt);
        ShouldHaveNoContent(delivery);
    }

    [Fact]
    public void RecordTransientFailure_KeepsTheLastError()
    {
        var delivery = Pending();
        delivery.RecordTransientFailure("first", Now, OneMinute, maxAttempts: 6);

        delivery.RecordTransientFailure("second", Now, OneMinute, maxAttempts: 6);

        delivery.LastError.ShouldBe("second");
    }

    [Fact]
    public void RecordPermanentFailure_IsFailedAtOnceAndClearsTheSubjectAndBodies()
    {
        var delivery = Pending();

        delivery.RecordPermanentFailure("550 no such mailbox", Now);

        delivery.Status.ShouldBe(EmailDeliveryStatus.Failed);
        delivery.Attempts.ShouldBe(1);
        delivery.FailedAt.ShouldBe(Now);
        delivery.LastError.ShouldBe("550 no such mailbox");
        ShouldHaveNoContent(delivery);
    }

    [Fact]
    public void RecordFailure_WhenNotPending_Throws()
    {
        var sent = Pending();
        sent.MarkSent(Now);
        var failed = Pending();
        failed.RecordPermanentFailure("550", Now);

        Should.Throw<InvalidOperationException>(() => sent.RecordTransientFailure("451", Now, OneMinute, 6));
        Should.Throw<InvalidOperationException>(() => sent.RecordPermanentFailure("550", Now));
        Should.Throw<InvalidOperationException>(() => failed.RecordTransientFailure("451", Now, OneMinute, 6));
        Should.Throw<InvalidOperationException>(() => failed.RecordPermanentFailure("550", Now));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(5, 16)]
    public void RetryDelay_DoublesWithEachAttempt(int attempts, int expectedMinutes)
    {
        EmailDelivery.RetryDelay(attempts, OneMinute).ShouldBe(TimeSpan.FromMinutes(expectedMinutes));
    }

    private static void ShouldHaveNoContent(EmailDelivery delivery)
    {
        delivery.Subject.ShouldBeNull();
        delivery.TextBody.ShouldBeNull();
        delivery.HtmlBody.ShouldBeNull();
    }

    [Theory]
    [InlineData("alice@example.com")]
    [InlineData("  alice@example.com  ")]
    public void IsValidRecipient_BareAddress_ReturnsTrue(string recipient) =>
        EmailDelivery.IsValidRecipient(recipient).ShouldBeTrue();

    [Theory]
    [InlineData("Alice <alice@example.com>")]
    [InlineData("alice@example.com, bob@example.com")]
    [InlineData("not an address")]
    public void IsValidRecipient_DisplayNameOrList_ReturnsFalse(string recipient) =>
        EmailDelivery.IsValidRecipient(recipient).ShouldBeFalse();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValidRecipient_Empty_ReturnsFalse(string? recipient) =>
        EmailDelivery.IsValidRecipient(recipient).ShouldBeFalse();
}
