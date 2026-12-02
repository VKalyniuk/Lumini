using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class SearchOptionsTests
{
    private static IConfiguration Configuration(string key, string value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

    [Fact]
    public void SearchOptions_Read_Defaults_AreSixtyThreeTwoMinutesFiftyNineHundred()
    {
        var options = SearchOptions.Read(new ConfigurationBuilder().Build());

        options.MaxResults.ShouldBe(60);
        options.MaxSourceRequests.ShouldBe(3);
        options.Timeout.ShouldBe(TimeSpan.FromMinutes(2));
        options.DailySearchesPerOrganization.ShouldBe(50);
        options.MonthlySourceRequests.ShouldBe(900);
    }

    // Spec LG-024, R1/R4: a search that may keep or ask for nothing stops startup, naming the setting.
    [Theory]
    [InlineData("Search:MaxResults", "0")]
    [InlineData("Search:MaxResults", "-5")]
    [InlineData("Search:MaxSourceRequests", "0")]
    [InlineData("Search:MaxSourceRequests", "-2147483648")]
    public void Read_NonpositiveSearchBounds_RejectsNamedKey(string key, string value)
    {
        var exception = Should.Throw<InvalidOperationException>(() => SearchOptions.Read(Configuration(key, value)));

        exception.Message.ShouldContain(key);
        exception.Message.ShouldNotContain(value);
        exception.InnerException.ShouldBeNull();
    }

    // Spec LG-024, R1: zero, negative, infinite and past the timer's bound all stop startup; the
    // exact bound and the smallest positive duration do not.
    [Fact]
    public void Read_SearchTimeoutOutsideTimerRange_RejectsNamedKey()
    {
        string[] invalid =
        [
            "00:00:00",
            "-00:00:01",
            "-00:00:00.001",
            "49.17:02:47.2940001",
            "49.17:02:47.295",
            "10675199.02:48:05.4775807",
        ];

        foreach (var value in invalid)
        {
            var exception = Should.Throw<InvalidOperationException>(
                () => SearchOptions.Read(Configuration("Search:Timeout", value)));

            exception.Message.ShouldContain("Search:Timeout");
            exception.Message.ShouldNotContain(value);
            exception.InnerException.ShouldBeNull();
        }

        SearchOptions.Read(Configuration("Search:Timeout", "49.17:02:47.294")).Timeout
            .ShouldBe(TimeSpan.FromMilliseconds(4294967294L));
        SearchOptions.Read(Configuration("Search:Timeout", "00:00:00.0000001")).Timeout
            .ShouldBe(TimeSpan.FromTicks(1));
    }

    // Spec LG-024, R3: a zero or negative allowance means disabled and is kept, not rejected.
    [Theory]
    [InlineData("Search:DailySearchesPerOrganization", "0", 0)]
    [InlineData("Search:DailySearchesPerOrganization", "-2147483648", int.MinValue)]
    [InlineData("Search:MonthlySourceRequests", "0", 0)]
    [InlineData("Search:MonthlySourceRequests", "-1", -1)]
    [InlineData("Search:MonthlySourceRequests", "2147483647", int.MaxValue)]
    public void Read_NonpositiveAllowance_PreservesDisabledValue(string key, string value, int expected)
    {
        var options = SearchOptions.Read(Configuration(key, value));

        var actual = key.EndsWith("DailySearchesPerOrganization", StringComparison.Ordinal)
            ? options.DailySearchesPerOrganization
            : options.MonthlySourceRequests;
        actual.ShouldBe(expected);
    }

    // Spec LG-024, R3: a section that sets one value keeps every default it leaves out.
    [Fact]
    public void Read_OmittedSearchSettings_PreservesDefaults()
    {
        var options = SearchOptions.Read(Configuration("Search:MaxResults", "20"));

        options.MaxResults.ShouldBe(20);
        options.MaxSourceRequests.ShouldBe(3);
        options.Timeout.ShouldBe(TimeSpan.FromMinutes(2));
        options.DailySearchesPerOrganization.ShouldBe(50);
        options.MonthlySourceRequests.ShouldBe(900);
    }

    // Spec LG-024, R4: a value the binder cannot convert stops startup without its value or the binder's error.
    [Theory]
    [InlineData("Search:MaxResults", "sixty-secret")]
    [InlineData("Search:MaxSourceRequests", "99999999999")]
    [InlineData("Search:DailySearchesPerOrganization", "5O")]
    [InlineData("Search:MonthlySourceRequests", "9.5")]
    [InlineData("Search:Timeout", "two-minutes-secret")]
    public void Read_InvalidSearchConversion_ExcludesValueAndInnerException(string key, string value)
    {
        var exception = Should.Throw<InvalidOperationException>(() => SearchOptions.Read(Configuration(key, value)));

        exception.Message.ShouldContain(key);
        exception.Message.ShouldNotContain(value);
        exception.InnerException.ShouldBeNull();
    }
}
