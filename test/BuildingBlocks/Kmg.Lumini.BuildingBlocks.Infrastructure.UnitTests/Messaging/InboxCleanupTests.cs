using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class InboxCleanupTests
{
    [Fact]
    public async Task CleanOnce_DeletesHandledRowsOlderThanTheRetention()
    {
        var now = new DateTimeOffset(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);
        var inbox = Substitute.For<IInboxStore>();
        var options = new MessagingOptions { Retention = TimeSpan.FromDays(3) };

        await new InboxCleanup(inbox, options, new FakeTimeProvider(now)).CleanOnce(CancellationToken.None);

        await inbox.Received(1).DeleteHandledBeforeAsync(now.AddDays(-3), Arg.Any<CancellationToken>());
    }
}
