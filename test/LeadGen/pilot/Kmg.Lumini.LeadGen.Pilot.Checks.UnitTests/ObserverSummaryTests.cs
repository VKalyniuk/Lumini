using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests;

public sealed class ObserverSummaryTests
{
    private const string Phase = "quota-daily";

    private static readonly Guid RunId = new("6f1c2a52-8d0e-4b47-9a3f-0c7d2e5b9a14");

    private static readonly Guid FirstCall = new("0b6f3d0e-4a7c-4f5e-9d21-3c8a7e1f2b40");

    private static readonly Guid SecondCall = new("9e2d7c41-15b3-4c6a-8f0e-7a4b2d9c1e53");

    [Fact]
    public void Accept_SettledSummaryOfRunAndPhase_ReturnsEveryCall()
    {
        var json = Summary(RunId, Phase, Call(FirstCall, 1, settled: true), Call(SecondCall, 2, settled: true, cancelled: true));

        var acceptance = ObserverSummary.Accept(json, RunId, Phase, [FirstCall, SecondCall]);

        acceptance.Accepted.ShouldBeTrue();
        acceptance.Refusal.ShouldBeNull();
        acceptance.TotalSourceCalls.ShouldBe(3);
        acceptance.Calls.ShouldNotBeNull()[FirstCall].ShouldBe(new ObservedCall(FirstCall, 1, false, true));
        acceptance.Calls[SecondCall].CancellationAcknowledged.ShouldBeTrue();
    }

    [Fact]
    public void Accept_EmptySummary_AcceptsWithNoCalls()
    {
        var acceptance = ObserverSummary.Accept(Summary(RunId, Phase), RunId, Phase, []);

        acceptance.Accepted.ShouldBeTrue();
        acceptance.TotalSourceCalls.ShouldBe(0);
    }

    [Fact]
    public void Accept_RunIdMismatch_Refuses()
    {
        var otherRun = new Guid("2c4e6a8b-0d1f-4a3c-8e5b-7d9f1a3c5e70");
        var json = Summary(otherRun, Phase, Call(FirstCall, 1, settled: true));

        var acceptance = ObserverSummary.Accept(json, RunId, Phase, [FirstCall]);

        acceptance.Accepted.ShouldBeFalse();
        acceptance.Calls.ShouldBeNull();
        acceptance.Refusal.ShouldNotBeNull().ShouldNotContain(otherRun.ToString("D"), Case.Insensitive);
    }

    [Fact]
    public void Accept_PhaseMismatch_Refuses()
    {
        var json = Summary(RunId, "quota-monthly", Call(FirstCall, 1, settled: true));

        ObserverSummary.Accept(json, RunId, Phase, [FirstCall]).Accepted.ShouldBeFalse();
    }

    [Fact]
    public void Accept_MissingSummary_Refuses()
    {
        var acceptance = ObserverSummary.Accept(null, RunId, Phase, []);

        acceptance.Accepted.ShouldBeFalse();
        acceptance.TotalSourceCalls.ShouldBe(0);
    }

    [Theory]
    [InlineData("""{"sourceCalls":1,"cancellationAcknowledged":false,"settled":true}""")]
    [InlineData("""{"callId":"","sourceCalls":1,"cancellationAcknowledged":false,"settled":true}""")]
    [InlineData("""{"callId":"00000000-0000-0000-0000-000000000000","sourceCalls":1,"cancellationAcknowledged":false,"settled":true}""")]
    public void Accept_CallWithoutCallId_Refuses(string call)
    {
        var json = Summary(RunId, Phase, call);

        ObserverSummary.Accept(json, RunId, Phase, []).Accepted.ShouldBeFalse();
    }

    [Fact]
    public void Accept_RequiredCallMissing_Refuses()
    {
        var json = Summary(RunId, Phase, Call(FirstCall, 1, settled: true));

        var acceptance = ObserverSummary.Accept(json, RunId, Phase, [FirstCall, SecondCall]);

        acceptance.Accepted.ShouldBeFalse();
        acceptance.Refusal.ShouldNotBeNull().ShouldNotContain(SecondCall.ToString("D"), Case.Insensitive);
    }

    [Fact]
    public void Accept_DuplicateCallId_Refuses()
    {
        var json = Summary(RunId, Phase, Call(FirstCall, 1, settled: true), Call(FirstCall, 1, settled: true));

        ObserverSummary.Accept(json, RunId, Phase, [FirstCall]).Accepted.ShouldBeFalse();
    }

    [Fact]
    public void Accept_UnsettledCall_Refuses()
    {
        var json = Summary(RunId, Phase, Call(FirstCall, 1, settled: true), Call(SecondCall, 1, settled: false));

        // Even when the case needs only the settled call: an unsettled one means the phase is not over.
        ObserverSummary.Accept(json, RunId, Phase, [FirstCall]).Accepted.ShouldBeFalse();
    }

    [Theory]
    [InlineData("""{"runId":"6f1c2a52-8d0e-4b47-9a3f-0c7d2e5b9a14","phase":"quota-daily","calls":[]}""")]
    [InlineData("""{"schemaVersion":2,"runId":"6f1c2a52-8d0e-4b47-9a3f-0c7d2e5b9a14","phase":"quota-daily","calls":[]}""")]
    [InlineData("""{"schemaVersion":1,"runId":"6f1c2a52-8d0e-4b47-9a3f-0c7d2e5b9a14","phase":"quota-daily"}""")]
    [InlineData("not json")]
    public void Accept_MalformedSummary_Refuses(string json)
    {
        ObserverSummary.Accept(json, RunId, Phase, []).Accepted.ShouldBeFalse();
    }

    private static string Call(Guid callId, int sourceCalls, bool settled, bool cancelled = false) =>
        JsonSerializer.Serialize(new
        {
            callId = callId.ToString("D"),
            sourceCalls,
            cancellationAcknowledged = cancelled,
            settled,
        });

    private static string Summary(Guid runId, string phase, params string[] calls) =>
        $$"""{"schemaVersion":1,"runId":"{{runId:D}}","phase":"{{phase}}","calls":[{{string.Join(",", calls)}}]}""";
}
