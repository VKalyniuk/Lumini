using System.Net.Sockets;
using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Emails;
using MailKit.Net.Smtp;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Emails;

public sealed class SmtpFailureTests
{
    [Theory]
    [InlineData(SmtpStatusCode.MailboxUnavailable)]          // 550
    [InlineData(SmtpStatusCode.TransactionFailed)]           // 554
    public void Classify_A5xxReply_IsPermanent(SmtpStatusCode status)
    {
        var result = SmtpFailure.Classify(new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, status, "refused"));

        result.ShouldBeOfType<EmailSendResult.Permanent>().Reason.ShouldStartWith(((int)status).ToString());
    }

    [Theory]
    [InlineData(SmtpStatusCode.MailboxBusy)]                 // 450
    [InlineData(SmtpStatusCode.ErrorInProcessing)]           // 451
    public void Classify_A4xxReply_IsTransient(SmtpStatusCode status)
    {
        var result = SmtpFailure.Classify(new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, status, "later"));

        // The server answered: it is reachable, so the relay goes on with the next email.
        result.ShouldBeOfType<EmailSendResult.Transient>().ServerUnreachable.ShouldBeFalse();
    }

    [Fact]
    public void Classify_AConnectionFailure_IsTransientAndUnreachable()
    {
        var result = SmtpFailure.Classify(new SocketException((int)SocketError.ConnectionRefused));

        result.ShouldBeOfType<EmailSendResult.Transient>().ServerUnreachable.ShouldBeTrue();
    }

    [Fact]
    public void Classify_ATimeout_IsTransientAndUnreachable()
    {
        var result = SmtpFailure.Classify(new TimeoutException("The operation has timed out."));

        result.ShouldBeOfType<EmailSendResult.Transient>().ServerUnreachable.ShouldBeTrue();
    }
}
