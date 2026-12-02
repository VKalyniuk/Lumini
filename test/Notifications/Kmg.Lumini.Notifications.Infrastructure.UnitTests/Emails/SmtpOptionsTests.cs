using Kmg.Lumini.Notifications.Infrastructure.Emails;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Emails;

public sealed class SmtpOptionsTests
{
    private static SmtpOptions Bind(Dictionary<string, string?> values) =>
        SmtpOptions.Read(new ConfigurationBuilder().AddInMemoryCollection(values).Build());

    [Fact]
    public void Bind_WithNothingConfigured_UsesTheDefaults()
    {
        var options = Bind([]);

        options.Port.ShouldBe(25);
        options.Security.ShouldBe(SmtpSecurity.StartTls);
        options.Username.ShouldBeNull();
        options.Password.ShouldBeNull();
        options.Timeout.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Bind_WithValuesConfigured_UsesThem()
    {
        var options = Bind(new()
        {
            ["Smtp:Host"] = "mailpit",
            ["Smtp:Port"] = "1025",
            ["Smtp:Security"] = "None",
            ["Smtp:Username"] = "lumini",
            ["Smtp:Password"] = "secret",
            ["Smtp:Timeout"] = "00:00:10",
        });

        options.Host.ShouldBe("mailpit");
        options.Port.ShouldBe(1025);
        options.Security.ShouldBe(SmtpSecurity.None);
        options.Username.ShouldBe("lumini");
        options.Password.ShouldBe("secret");
        options.Timeout.ShouldBe(TimeSpan.FromSeconds(10));
    }
}
