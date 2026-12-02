using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class MessagingOptionsTests
{
    private static MessagingOptions Bind(Dictionary<string, string?> values) =>
        MessagingOptions.From(new ConfigurationBuilder().AddInMemoryCollection(values).Build());

    [Fact]
    public void Bind_WithNothingConfigured_UsesTheDefaults()
    {
        var options = Bind([]);

        options.Exchange.ShouldBe("lumini");
        options.Retention.ShouldBe(TimeSpan.FromDays(7));
        options.Reconnect.Delay.ShouldBe(TimeSpan.FromSeconds(5));
        options.Retry.Attempts.ShouldBe(5);
        options.Retry.Delay.ShouldBe(TimeSpan.FromSeconds(30));
        options.Outbox.RetryDelay.ShouldBe(TimeSpan.FromSeconds(30));
        options.Outbox.PollingInterval.ShouldBe(TimeSpan.FromSeconds(1));
        options.Outbox.BatchSize.ShouldBe(100);
        options.Cleanup.Interval.ShouldBe(TimeSpan.FromHours(1));
    }

    [Fact]
    public void Bind_WithValuesConfigured_UsesThem()
    {
        var options = Bind(new()
        {
            ["Messaging:Exchange"] = "other",
            ["Messaging:Retention"] = "2.00:00:00",
            ["Messaging:Reconnect:Delay"] = "00:00:10",
            ["Messaging:Retry:Attempts"] = "3",
            ["Messaging:Retry:Delay"] = "00:01:00",
            ["Messaging:Outbox:RetryDelay"] = "00:00:45",
            ["Messaging:Outbox:PollingInterval"] = "00:00:02",
            ["Messaging:Outbox:BatchSize"] = "20",
            ["Messaging:Cleanup:Interval"] = "00:10:00",
        });

        options.Exchange.ShouldBe("other");
        options.Retention.ShouldBe(TimeSpan.FromDays(2));
        options.Reconnect.Delay.ShouldBe(TimeSpan.FromSeconds(10));
        options.Retry.Attempts.ShouldBe(3);
        options.Retry.Delay.ShouldBe(TimeSpan.FromMinutes(1));
        options.Outbox.RetryDelay.ShouldBe(TimeSpan.FromSeconds(45));
        options.Outbox.PollingInterval.ShouldBe(TimeSpan.FromSeconds(2));
        options.Outbox.BatchSize.ShouldBe(20);
        options.Cleanup.Interval.ShouldBe(TimeSpan.FromMinutes(10));
    }
}
