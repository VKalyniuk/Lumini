using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests;

public sealed class CheckReportTests
{
    private static readonly Guid RunId = new("6f1c2a52-8d0e-4b47-9a3f-0c7d2e5b9a14");

    private static readonly DateTimeOffset CapturedAt = new(2026, 11, 8, 10, 30, 0, TimeSpan.Zero);

    private const string BusinessSentinel = "Sentinel Bakery 7f3a91";
    private const string PhoneSentinel = "+1 555 0147 7f3a91";
    private const string Token = "eyJhbGciOiJIUzI1NiJ9.session-token";
    private const string Connection = "Host=localhost;Port=54012;Username=postgres;Password=Pw7f3a91x;Database=lumini";

    [Fact]
    public void Report_SensitiveFixtureValues_AreOmitted()
    {
        var suite = CheckSuites.Select("retention").Suite.ShouldNotBeNull();
        var results = new[]
        {
            new CaseResult(
                "Retention_LiveResponseSentinels_ArePresent",
                CaseOutcome.Pass,
                new CaseEvidence().Flag("businessNameReturned", true).Count("sentinelsReturned", 4),
                ""),
            new CaseResult(
                "Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage",
                CaseOutcome.Fail,
                new CaseEvidence().Count("sentinelOccurrences", 1),
                $"Column name of row 3 held '{BusinessSentinel.ToUpperInvariant()}' after a write with bearer {Token}."),
        };
        var environment = new ReportEnvironment($"fixture on {Connection}", suite.Scenario, "docker");

        var report = CheckReport.For(suite, RunId, "0123456789abcdef", false, environment, CapturedAt, results, "Not reached.");
        var json = report.ToJson([BusinessSentinel, PhoneSentinel, Token, Connection, "Pw7f3a91x"]);

        foreach (var value in new[] { BusinessSentinel, PhoneSentinel, Token, Connection, "Pw7f3a91x", "7f3a91" })
        {
            json.ShouldNotContain(value, Case.Insensitive);
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        root.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        root.GetProperty("suite").GetString().ShouldBe("retention");
        root.GetProperty("outcome").GetString().ShouldBe(CaseOutcome.Fail);
        root.GetProperty("environment").GetProperty("label").GetString().ShouldBe(CheckReport.Omitted);
        root.GetProperty("cleanupOutstanding").GetArrayLength().ShouldBe(0);

        var cases = root.GetProperty("cases").EnumerateArray().ToList();
        cases.Select(item => item.GetProperty("id").GetString()).ShouldBe(suite.Cases);
        cases[0].GetProperty("evidence").GetProperty("sentinelsReturned").GetInt64().ShouldBe(4);
        cases[1].GetProperty("reason").GetString().ShouldBe(CheckReport.Omitted);
        cases[2].GetProperty("outcome").GetString().ShouldBe(CaseOutcome.NotRun);

        Should.Throw<ArgumentException>(() => new CaseEvidence().Flag(BusinessSentinel, true))
            .Message.ShouldNotContain(BusinessSentinel);
    }

    [Fact]
    public void Report_PhaseRun_ListsOnlyThePhaseCasesAndNamesThePhase()
    {
        var selection = CheckSuites.Select("quota", "quota-monthly");
        var suite = selection.Suite.ShouldNotBeNull();
        var environment = new ReportEnvironment("PilotVerification", suite.Scenario, "docker");

        var report = CheckReport.For(suite, RunId, "0123456789abcdef", false, environment, CapturedAt, [], "Not reached.", selection.Phase);

        using var document = JsonDocument.Parse(report.ToJson([]));
        var root = document.RootElement;
        root.GetProperty("phase").GetString().ShouldBe("quota-monthly");
        root.GetProperty("cases").EnumerateArray().Select(item => item.GetProperty("id").GetString())
            .ShouldBe(["Quota_ConcurrentOrganizations_ShareMonthlyCeiling"]);
        Should.Throw<ArgumentException>(() => CheckReport.For(suite, RunId, "0123456789abcdef", false, environment, CapturedAt,
            [new CaseResult("Quota_AllowanceReads_DoNotReserve", CaseOutcome.Pass, new CaseEvidence(), "")], "Not reached.", selection.Phase));
    }

    [Fact]
    public void Report_SinglePhaseRun_HasNoPhase()
    {
        var suite = CheckSuites.Select("authorization").Suite.ShouldNotBeNull();
        var environment = new ReportEnvironment("PilotVerification", suite.Scenario, "docker");

        var report = CheckReport.For(suite, RunId, "0123456789abcdef", false, environment, CapturedAt, [], "Not reached.");

        using var document = JsonDocument.Parse(report.ToJson([]));
        document.RootElement.TryGetProperty("phase", out _).ShouldBeFalse();
    }
}
