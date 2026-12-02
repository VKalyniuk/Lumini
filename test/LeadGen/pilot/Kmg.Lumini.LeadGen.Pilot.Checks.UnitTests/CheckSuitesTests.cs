namespace Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests;

public sealed class CheckSuitesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("unknown")]
    [InlineData("Retention")]
    [InlineData("retention ")]
    public void Suite_UnknownName_RefusesExecution(string? name)
    {
        var selection = CheckSuites.Select(name);

        selection.Refused.ShouldBeTrue();
        selection.Suite.ShouldBeNull();
        selection.Refusal.ShouldNotBeNull().ShouldContain("retention");
    }

    [Fact]
    public void Suite_Authorization_SelectsItsSixCasesInSyntheticEnabled()
    {
        var selection = CheckSuites.Select("authorization");

        selection.Refused.ShouldBeFalse();
        selection.Suite.ShouldNotBeNull().Scenario.ShouldBe("synthetic-enabled");
        selection.Suite.Cases.ShouldBe(
        [
            "Authorization_ListRoutes_ExcludeOtherOrganizationsAndDescendants",
            "Authorization_ForeignDetail_DoesNotDiscloseEntity",
            "Authorization_MissingMalformedAndWrongApplicationBearer_AreDenied",
            "Authorization_ReadOnlyAndNoAccessMutations_HaveNoSideEffects",
            "Authorization_WrongMethodAndSubpath_DoNotReturnSpaSuccess",
            "Authorization_SignedOutBearer_CannotBeReused",
        ]);
    }

    [Fact]
    public void Suite_Quota_HasDailyMonthlyThenBoundaryPhasesInSyntheticEnabled()
    {
        var suite = CheckSuites.Known.Single(known => known.Name == "quota");

        suite.Scenario.ShouldBe("synthetic-enabled");
        suite.Phases.Select(phase => phase.Name).ShouldBe(
            ["quota-daily", "quota-monthly", "quota-boundary-1", "quota-boundary-2", "quota-boundary-3"]);
        suite.Cases.ShouldBe(
        [
            "Quota_ConcurrentDailyAdmissions_NeverExceedThree",
            "Quota_FailedSourceAttempt_RemainsReserved",
            "Quota_AllowanceReads_DoNotReserve",
            "Quota_ConcurrentOrganizations_ShareMonthlyCeiling",
            "Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys",
        ]);
    }

    [Theory]
    [InlineData("quota-boundary-1")]
    [InlineData("quota-boundary-2")]
    [InlineData("quota-boundary-3")]
    public void Phase_QuotaBoundary_SelectsOnlyTheBoundaryCase(string phase)
    {
        var selection = CheckSuites.Select("quota", phase);

        selection.Refused.ShouldBeFalse();
        selection.Phase.ShouldNotBeNull().Name.ShouldBe(phase);
        selection.Cases.ShouldBe(["Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys"]);
    }

    [Theory]
    [InlineData("quota-boundary-1", "2026-01-31", "2026-01-01")]
    [InlineData("quota-boundary-2", "2026-02-01", "2026-01-01")]
    [InlineData("quota-boundary-3", "2026-02-01", "2026-02-01")]
    public void BoundaryPhases_ExpectedKeys_AreTheSpecifiedLiterals(string phase, string day, string month)
    {
        var keys = QuotaChecks.BoundaryPhases.Single(known => known.Phase == phase);

        keys.Day.ShouldBe(DateOnly.ParseExact(day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        keys.Month.ShouldBe(DateOnly.ParseExact(month, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Phase_QuotaDaily_SelectsOnlyItsThreeCases()
    {
        var selection = CheckSuites.Select("quota", "quota-daily");

        selection.Refused.ShouldBeFalse();
        selection.Phase.ShouldNotBeNull().Name.ShouldBe("quota-daily");
        selection.Cases.ShouldBe(
        [
            "Quota_ConcurrentDailyAdmissions_NeverExceedThree",
            "Quota_FailedSourceAttempt_RemainsReserved",
            "Quota_AllowanceReads_DoNotReserve",
        ]);
    }

    [Fact]
    public void Phase_QuotaMonthly_SelectsOnlyTheSharedMonthlyCeilingCase()
    {
        var selection = CheckSuites.Select("quota", "quota-monthly");

        selection.Refused.ShouldBeFalse();
        selection.Phase.ShouldNotBeNull().Name.ShouldBe("quota-monthly");
        selection.Cases.ShouldBe(["Quota_ConcurrentOrganizations_ShareMonthlyCeiling"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Quota-daily")]
    [InlineData("quota-monthly ")]
    [InlineData("quota-boundary-4")]
    [InlineData("Quota-boundary-1")]
    public void Phase_MultiPhaseSuiteWithoutKnownPhase_RefusesExecution(string? phase)
    {
        var selection = CheckSuites.Select("quota", phase);

        selection.Refused.ShouldBeTrue();
        selection.Phase.ShouldBeNull();
        selection.Refusal.ShouldNotBeNull().ShouldContain("quota-daily");
    }

    [Theory]
    [InlineData("retention", "quota-daily")]
    [InlineData("authorization", "")]
    public void Phase_SinglePhaseSuiteGivenAPhase_RefusesExecution(string suite, string phase)
    {
        CheckSuites.Select(suite, phase).Refused.ShouldBeTrue();
    }

    [Fact]
    public void Phase_SinglePhaseSuiteWithoutPhase_SelectsEveryCase()
    {
        var selection = CheckSuites.Select("retention", null);

        selection.Refused.ShouldBeFalse();
        selection.Phase.ShouldBeNull();
        selection.Cases.ShouldBe(selection.Suite.ShouldNotBeNull().Cases);
    }

    [Theory]
    [InlineData("Quota")]
    [InlineData("quota ")]
    [InlineData("quota-daily")]
    public void Suite_QuotaMisspelledOrPhaseName_RefusesExecution(string name)
    {
        CheckSuites.Select(name, "quota-daily").Refused.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Authorization")]
    [InlineData("authorization ")]
    public void Suite_AuthorizationMisspelled_RefusesExecution(string name)
    {
        CheckSuites.Select(name).Refused.ShouldBeTrue();
    }
}
