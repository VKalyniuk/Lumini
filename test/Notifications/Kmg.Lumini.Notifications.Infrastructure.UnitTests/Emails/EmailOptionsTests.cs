using Kmg.Lumini.Notifications.Infrastructure.Emails;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Emails;

public sealed class EmailOptionsTests
{
    private const string From = "Lumini <no-reply@lumini.local>";

    private static EmailOptions Bind(Dictionary<string, string?> values) =>
        EmailOptions.Read(new ConfigurationBuilder().AddInMemoryCollection(values).Build());

    [Fact]
    public void Bind_WithNothingConfigured_UsesTheDefaults()
    {
        // Everything but the sender, which has no default.
        var options = Bind(new() { ["Email:From"] = From });

        options.From.ShouldBe(From);
        options.Retention.Sent.ShouldBe(TimeSpan.FromDays(7));
        options.Retention.Failed.ShouldBe(TimeSpan.FromDays(30));
        options.Delivery.PollingInterval.ShouldBe(TimeSpan.FromSeconds(5));
        options.Delivery.BatchSize.ShouldBe(50);
        options.Delivery.MaxAttempts.ShouldBe(6);
        options.Delivery.InitialRetryDelay.ShouldBe(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Bind_WithValuesConfigured_UsesThem()
    {
        var options = Bind(new()
        {
            ["Email:From"] = From,
            ["Email:Retention:Sent"] = "1.00:00:00",
            ["Email:Retention:Failed"] = "3.00:00:00",
            ["Email:Delivery:PollingInterval"] = "00:00:01",
            ["Email:Delivery:BatchSize"] = "10",
            ["Email:Delivery:MaxAttempts"] = "3",
            ["Email:Delivery:InitialRetryDelay"] = "00:00:30",
        });

        options.Retention.Sent.ShouldBe(TimeSpan.FromDays(1));
        options.Retention.Failed.ShouldBe(TimeSpan.FromDays(3));
        options.Delivery.PollingInterval.ShouldBe(TimeSpan.FromSeconds(1));
        options.Delivery.BatchSize.ShouldBe(10);
        options.Delivery.MaxAttempts.ShouldBe(3);
        options.Delivery.InitialRetryDelay.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Bind_WithoutAFromAddress_Throws(string? from)
    {
        Should.Throw<InvalidOperationException>(() => Bind(new() { ["Email:From"] = from }));
    }
}
