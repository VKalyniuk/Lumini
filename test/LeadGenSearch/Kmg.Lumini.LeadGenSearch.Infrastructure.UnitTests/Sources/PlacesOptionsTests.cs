using Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Sources;

public sealed class PlacesOptionsTests
{
    [Fact]
    public void PlacesOptions_Read_Defaults_BaseAddressIsPlacesApiTimeoutThirtySecondsKeyEmpty()
    {
        var options = PlacesOptions.Read(new ConfigurationBuilder().Build());

        options.BaseAddress.ShouldBe(new Uri("https://places.googleapis.com/"));
        options.RequestTimeout.ShouldBe(TimeSpan.FromSeconds(30));
        options.ApiKey.ShouldBeEmpty();
        options.HasApiKey.ShouldBeFalse();
    }

    // Spec LG-022, R1: the page budget is 1 MiB unless configured.
    [Fact]
    public void Read_ResponseBudgetMissing_UsesOneMiBDefault()
    {
        var options = PlacesOptions.Read(new ConfigurationBuilder().Build());

        options.MaxResponseBytes.ShouldBe(1048576);
    }

    // Spec LG-022, R1: an invalid budget stops startup, naming the setting and never its value.
    [Theory]
    [InlineData("0")]
    [InlineData("-7340033")]
    [InlineData("7340033x")]
    [InlineData("99999999999")]
    public void Read_NonpositiveResponseBudget_RejectsConfigurationSafely(string value)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Places:MaxResponseBytes"] = value })
            .Build();

        var exception = Should.Throw<InvalidOperationException>(() => PlacesOptions.Read(configuration));

        exception.Message.ShouldContain("Places:MaxResponseBytes");
        exception.Message.ShouldNotContain(value);
        exception.InnerException.ShouldBeNull();
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(value => new KeyValuePair<string, string?>(value.Key, value.Value)))
            .Build();

    // Spec LG-024, R2: zero, negative, infinite and past HttpClient's bound stop startup; the exact
    // bound and the smallest positive duration do not.
    [Fact]
    public void Read_RequestTimeoutOutsideClientRange_RejectsNamedKey()
    {
        string[] invalid =
        [
            "00:00:00",
            "-00:00:01",
            "-00:00:00.001",
            "24.20:31:23.6470001",
            "24.20:31:23.648",
            "10675199.02:48:05.4775807",
        ];

        foreach (var value in invalid)
        {
            var exception = Should.Throw<InvalidOperationException>(
                () => PlacesOptions.Read(Configuration(("Places:RequestTimeout", value))));

            exception.Message.ShouldContain("Places:RequestTimeout");
            exception.Message.ShouldNotContain(value);
            exception.InnerException.ShouldBeNull();
        }

        PlacesOptions.Read(Configuration(("Places:RequestTimeout", "24.20:31:23.647"))).RequestTimeout
            .ShouldBe(TimeSpan.FromMilliseconds(int.MaxValue));
        PlacesOptions.Read(Configuration(("Places:RequestTimeout", "00:00:00.0000001"))).RequestTimeout
            .ShouldBe(TimeSpan.FromTicks(1));
    }

    // Spec LG-024, R2: a page deadline longer than the search's is valid; the shorter one ends the page.
    [Fact]
    public void Read_RequestTimeoutLongerThanRunTimeout_RemainsValid()
    {
        var options = PlacesOptions.Read(Configuration(
            ("Search:Timeout", "00:00:10"),
            ("Places:RequestTimeout", "00:05:00")));

        options.RequestTimeout.ShouldBe(TimeSpan.FromMinutes(5));
    }

    // Spec LG-024, R4: a deadline the binder cannot convert stops startup without its value or the binder's error.
    [Theory]
    [InlineData("thirty-seconds-secret")]
    [InlineData("00:00:61")]
    [InlineData("30s")]
    public void Read_InvalidPageTimeoutConversion_ExcludesValueAndInnerException(string value)
    {
        var exception = Should.Throw<InvalidOperationException>(
            () => PlacesOptions.Read(Configuration(("Places:RequestTimeout", value))));

        exception.Message.ShouldContain("Places:RequestTimeout");
        exception.Message.ShouldNotContain(value);
        exception.InnerException.ShouldBeNull();
    }

    // Spec LG-024, R5: a missing or blank key still starts the service, which only warns.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Read_MissingApiKey_PreservesExistingStartupBehavior(string? key)
    {
        var configuration = key is null ? Configuration() : Configuration(("Places:ApiKey", key));
        var logs = new CapturingLoggerProvider();

        var options = PlacesOptions.Read(configuration);
        await new PlacesApiKeyCheck(options, logs.CreateLogger<PlacesApiKeyCheck>()).StartAsync(TestContext.Current.CancellationToken);

        options.HasApiKey.ShouldBeFalse();
        logs.Entries.ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    // Spec LG-024, R3/R5: a section that sets one value keeps every default it leaves out.
    [Fact]
    public void Read_OmittedPlacesSettings_PreservesDefaults()
    {
        var options = PlacesOptions.Read(Configuration(("Places:ApiKey", "configured")));

        options.ApiKey.ShouldBe("configured");
        options.BaseAddress.ShouldBe(new Uri("https://places.googleapis.com/"));
        options.RequestTimeout.ShouldBe(TimeSpan.FromSeconds(30));
        options.MaxResponseBytes.ShouldBe(PlacesOptions.DefaultMaxResponseBytes);
        PlacesOptions.Read(Configuration()).ApiKey.ShouldBeEmpty();
    }
}