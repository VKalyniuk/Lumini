namespace Kmg.Lumini.Tools.RepoLint.UnitTests;

public sealed class RulesTests
{
    [Theory]
    [InlineData("Handle_ReturnsTheId")]
    [InlineData("Handle_WhenMissing_Throws")]
    [InlineData("CallerScope_ActiveOrganization_WhenNoClaim_IsTheMembership")]
    [InlineData("Parse_Tier2_Returns2")]
    public void TestNamePattern_TwoToFourParts_Matches(string name)
    {
        Rules.TestNamePattern.IsMatch(name).ShouldBeTrue();
    }

    [Theory]
    [InlineData("HandleReturnsTheId")]
    [InlineData("handle_WhenMissing_Throws")]
    [InlineData("Handle__Throws")]
    [InlineData("Handle_WhenMissing_Throws_")]
    [InlineData("A_B_C_D_E")]
    public void TestNamePattern_OtherShapes_DoesNotMatch(string name)
    {
        Rules.TestNamePattern.IsMatch(name).ShouldBeFalse();
    }

    [Fact]
    public void TestMethods_AttributesAndInlineData_FindsTheMethodBelow()
    {
        string[] lines =
        [
            "    [Theory]",
            "    [InlineData(1)]",
            "    [InlineData(2)]",
            "    public async Task Run_Value_Works(int value)",
            "    {",
            "    }",
            "    [Fact(Skip = \"later\")]",
            "    public void badName()",
        ];

        Rules.TestMethods(lines).ShouldBe([("Run_Value_Works", 4), ("badName", 8)]);
    }

    [Fact]
    public void CheckTestNames_BadName_ReportsItsLine()
    {
        var violations = Rules.CheckTestNames("test/X/ATests.cs", "[Fact]\npublic void Works()\n{}\n").ToList();

        violations.Single().ToString().ShouldStartWith("test-name: test/X/ATests.cs:2 - test Works");
    }

    [Theory]
    [InlineData("- **Tier:** 1", 1)]
    [InlineData("- **Tier:** 2 - crosses services", 2)]
    public void ParseTier_TierHeader_ReturnsTier(string header, int tier)
    {
        Rules.ParseTier(["# 042 - Title", "", "- **Status:** Draft", header]).ShouldBe(tier);
    }

    [Fact]
    public void ParseTier_NoHeader_ReturnsNull()
    {
        Rules.ParseTier(["# 042 - Title", "Tier 2 is mentioned in prose"]).ShouldBeNull();
    }

    [Theory]
    [InlineData(1, "docs/Specs/042-x.md", 17_500)]
    [InlineData(2, "docs/Specs/Q-042-x.md", 28_000)]
    public void CheckSpecBudget_ExactlyAtLimit_Passes(int tier, string path, int limit)
    {
        Rules.CheckSpecBudget(path, SpecOfBytes(tier, limit)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1, "docs/Specs/042-x.md", 17_500)]
    [InlineData(2, "docs/Specs/Q-042-x.md", 28_000)]
    public void CheckSpecBudget_OneByteOverLimit_Reports(int tier, string path, int limit)
    {
        var violation = Rules.CheckSpecBudget(path, SpecOfBytes(tier, limit + 1)).Single();

        violation.Rule.ShouldBe(Rules.SpecBudget);
        violation.Message.ShouldContain($"{limit + 1} bytes");
        violation.Message.ShouldContain($"limit of {limit}");
        violation.Message.ShouldContain("split the spec or move page copy to <name>.copy.md");
    }

    [Fact]
    public void CheckSpecBudget_BetweenTheTwoLimits_ReportsTier1Only()
    {
        Rules.CheckSpecBudget("docs/Specs/042-x.md", SpecOfBytes(1, 20_000)).ShouldHaveSingleItem();
        Rules.CheckSpecBudget("docs/Specs/042-x.md", SpecOfBytes(2, 20_000)).ShouldBeEmpty();
    }

    [Fact]
    public void CheckSpecBudget_CrlfLineEndings_CountedAsLf()
    {
        var lf = "- **Tier:** 1\n" + string.Concat(Enumerable.Repeat("x\n", 8_743)); // 14 + 17,486 = 17,500
        var crlf = lf.Replace("\n", "\r\n");

        Rules.CheckSpecBudget("docs/Specs/042-x.md", lf).ShouldBeEmpty();
        Rules.CheckSpecBudget("docs/Specs/042-x.md", crlf).ShouldBeEmpty();
    }

    [Fact]
    public void CheckSpecBudget_MultiByteCharacters_CountedAsUtf8Bytes()
    {
        // 14 header bytes + 5,829 * 3 bytes = 17,501
        var content = "- **Tier:** 1\n" + new string('\u20AC', 5_829);

        Rules.CheckSpecBudget("docs/Specs/042-x.md", content).ShouldHaveSingleItem();
    }

    [Fact]
    public void CheckSpecBudget_NoTierHeader_Reports()
    {
        Rules.CheckSpecBudget("docs/Specs/042-x.md", "# 042\n").Single().Message.ShouldContain("Tier");
    }

    // 20,000 lines of "x" are 40,000 bytes: over both budgets on their own.
    private static string Big(int lines) => string.Concat(Enumerable.Repeat("x\n", lines));

    private static string Spec(params string[] parts) => "- **Tier:** 1\n" + string.Concat(parts);

    [Theory]
    [InlineData("Plan")]
    [InlineData("Tasks")]
    [InlineData("Review")]
    public void CheckSpecBudget_BigExcludedSection_Passes(string name)
    {
        var content = Spec("## Design\nshort\n", $"## {name}  \n", Big(20_000));

        Rules.CheckSpecBudget("docs/Specs/042-x.md", content).ShouldBeEmpty();
    }

    [Fact]
    public void CheckSpecBudget_SameBytesInAnotherSection_Reports()
    {
        var content = Spec("## Design\n", Big(20_000), "## Plan\nshort\n");

        var violation = Rules.CheckSpecBudget("docs/Specs/042-x.md", content).Single();

        violation.Message.ShouldContain("design (without Plan, Tasks and Review)");
    }

    [Fact]
    public void CheckSpecBudget_PlanHeadingInCodeFence_IsNotAHeading()
    {
        var content = Spec("## Design\n```\n## Plan\n```\n", Big(20_000));

        Rules.CheckSpecBudget("docs/Specs/042-x.md", content).ShouldHaveSingleItem();
    }

    [Fact]
    public void CheckSpecBudget_OpenQuestionsAfterReview_StillCounts()
    {
        var content = Spec("## Review\n", Big(20_000), "## Open questions\n", Big(9_000));

        Rules.CheckSpecBudget("docs/Specs/042-x.md", content).ShouldHaveSingleItem();
    }

    [Fact]
    public void CheckSpecBudget_LevelThreeAndNearMissHeadings_AreNotExcluded()
    {
        var content = Spec("### Plan\n", Big(5_000), "## Plans\n", Big(5_000), "## Plan B\n", Big(5_000));

        Rules.CheckSpecBudget("docs/Specs/042-x.md", content).ShouldHaveSingleItem();
    }

    private static string SpecOfBytes(int tier, int bytes)
    {
        var header = $"- **Tier:** {tier}\n";
        return header + new string('x', bytes - header.Length);
    }

    [Theory]
    [InlineData("docs/Specs/042-thing.md", true)]
    [InlineData("docs/Specs/Q-042-thing.md", true)]
    [InlineData("docs/Specs/Q-042-thing.copy.md", false)]
    [InlineData("docs/Specs/README.md", false)]
    [InlineData("docs/Specs/archive/quant/Q-001-x.md", false)]
    [InlineData("docs/Specs/LG-001-thing.md", true)]
    [InlineData("docs/Specs/LG-001-thing.copy.md", false)]
    [InlineData("docs/Specs/archive/leadgen/LG-001-x.md", false)]
    public void IsActiveSpec_Path_ClassifiesIt(string path, bool expected)
    {
        Rules.IsActiveSpec(path).ShouldBe(expected);
    }

    [Theory]
    [InlineData("docs/LeadGen/specs/LG-006-thing.md", true)]
    [InlineData("docs/Specs/LG-001-thing.md", true)]
    [InlineData("docs/LeadGen/specs/LG-006-thing.copy.md", false)]
    [InlineData("docs/Specs/LG-001-thing.copy.md", false)]
    [InlineData("docs/LeadGen/specs/README.md", false)]
    [InlineData("docs/LeadGen/specs/006-thing.md", false)]
    [InlineData("docs/LeadGen/specs/Q-006-thing.md", false)]
    [InlineData("docs/LeadGen/specs/sub/LG-006-thing.md", false)]
    [InlineData("docs/Specs/archive/leadgen/LG-001-x.md", false)]
    public void IsActiveSpec_NewLeadGenAndLegacyPaths_RecognizesSpecsButNotCopyFiles(string path, bool expected)
    {
        Rules.IsActiveSpec(path).ShouldBe(expected);
    }

    [Theory]
    [InlineData(1, 17_500)]
    [InlineData(2, 28_000)]
    public void CheckSpecBudget_NewLeadGenPath_EnforcesDeclaredTierLimit(int tier, int limit)
    {
        const string path = "docs/LeadGen/specs/LG-006-x.md";

        Rules.CheckSpecBudget(path, SpecOfBytes(tier, limit)).ShouldBeEmpty();
        var violation = Rules.CheckSpecBudget(path, SpecOfBytes(tier, limit + 1)).Single();
        violation.Rule.ShouldBe(Rules.SpecBudget);
        violation.Path.ShouldBe(path);
        violation.Message.ShouldContain($"limit of {limit}");
    }

    [Fact]
    public void CheckDecisionRows_RowOver600Chars_Reports()
    {
        var content = "| DEC-12 | 2026-10-14 | " + new string('x', 600) + " | PO |\n| DEC-13 | short | PO |\n";

        var violation = Rules.CheckDecisionRows(Rules.DecisionsPath, content).Single();

        violation.Line.ShouldBe(1);
        violation.Message.ShouldStartWith("DEC-12 row");
    }

    [Fact]
    public void CheckSectionSize_IdRowsDoNotCount_OnlyProseOverLimitReports()
    {
        var idRows = string.Concat(Enumerable.Range(1, 200).Select(i => $"| DEC-{i} | {new string('x', 100)} |\n"));
        var prose = new string('y', 8001);

        Rules.CheckSectionSize("docs/Architecture/a.md", "## Log\n" + idRows).ShouldBeEmpty();
        Rules.CheckSectionSize("docs/Architecture/a.md", "## Prose\n" + prose + "\n").Single().Line.ShouldBe(1);
    }

    [Theory]
    [InlineData("<PackageReference Include=\"Moq\" Version=\"4.20.0\" />")]
    [InlineData("<PackageVersion Include=\"FluentAssertions\" Version=\"6.0.0\" />")]
    [InlineData("<PackageReference Update=\"fluentassertions.web\" />")]
    public void CheckBannedPackages_BannedPackage_Reports(string line)
    {
        Rules.CheckBannedPackages("test/Directory.Build.props", line).ShouldHaveSingleItem();
    }

    [Fact]
    public void CheckBannedPackages_AllowedPackages_Pass()
    {
        Rules.CheckBannedPackages("x.csproj", "<PackageReference Include=\"NSubstitute\" />\n<PackageReference Include=\"Shouldly\" />")
            .ShouldBeEmpty();
    }

    [Fact]
    public void CheckStaticCredentials_PipelineWithClientSecret_Reports()
    {
        var content = "steps:\n  - script: terraform plan\n    env:\n      ARM_CLIENT_SECRET: $(deployerSecret)\n";

        var violation = Rules.CheckStaticCredentials("pipelines/templates/terraform-plan-apply.yml", content).ShouldHaveSingleItem();

        violation.Rule.ShouldBe(Rules.StaticCredential);
        violation.Line.ShouldBe(4);
        violation.Message.ShouldContain("ARM_CLIENT_SECRET");
    }

    [Fact]
    public void CheckStaticCredentials_TerraformWithServicePrincipalKey_Reports()
    {
        var content = "credentials {\n  serviceprincipalid  = var.client_id\n  serviceprincipalkey = var.client_secret\n}\n";

        var violation = Rules.CheckStaticCredentials("terraform/azure-devops/modules/x/main.tf", content).ShouldHaveSingleItem();

        violation.Line.ShouldBe(3);
        violation.Message.ShouldContain("serviceprincipalkey");
    }

    [Theory]
    [InlineData("ARM_CLIENT_SECRET")]
    [InlineData("AZDO_PERSONAL_ACCESS_TOKEN")]
    [InlineData("serviceprincipalkey")]
    [InlineData("service_connection_sp_client_secret")]
    public void CheckStaticCredentials_EachBannedName_Reports(string name)
    {
        Rules.CheckStaticCredentials("terraform/x.tf", $"value = {name}\n").ShouldHaveSingleItem().Line.ShouldBe(1);
    }

    [Fact]
    public void CheckStaticCredentials_PrefixedName_Reports()
    {
        Rules.CheckStaticCredentials("pipelines/x.yml", "      TF_VAR_service_connection_sp_client_secret: $(secret)\n")
            .ShouldHaveSingleItem().Message.ShouldContain("service_connection_sp_client_secret");
    }

    [Fact]
    public void CheckStaticCredentials_TwoOccurrences_ReportsEachLine()
    {
        var content = "env:\n  ARM_CLIENT_SECRET: $(a)\n  ARM_CLIENT_ID: $(b)\n  AZDO_PERSONAL_ACCESS_TOKEN: $(c)\n";

        Rules.CheckStaticCredentials("pipelines/x.yml", content).Select(v => v.Line).ShouldBe([2, 4]);
    }

    [Fact]
    public void CheckStaticCredentials_OidcStep_Passes()
    {
        var content =
            "- task: AzureCLI@2\n" +
            "  inputs:\n" +
            "    azureSubscription: lumini-terraform-deployer\n" +
            "    addSpnToEnvironment: true\n" +
            "    inlineScript: |\n" +
            "      export ARM_USE_OIDC=true\n" +
            "      export ARM_OIDC_TOKEN=$idToken\n" +
            "      export ARM_CLIENT_ID=$servicePrincipalId\n";

        Rules.CheckStaticCredentials("pipelines/templates/terraform-plan-apply.yml", content).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("pipelines/azure-devops.yml")]
    [InlineData("pipelines/templates/terraform-plan-apply.yaml")]
    [InlineData("terraform/azure-devops/project/main.tf")]
    [InlineData("terraform/azure-devops/environments/dev.tfvars")]
    [InlineData("terraform/azure-infra/environments/.terraform.lock.hcl")]
    public void IsStaticCredentialFile_ExtensionsAndFolders_ReturnsTrue(string path)
    {
        Rules.IsStaticCredentialFile(path).ShouldBeTrue();
    }

    [Theory]
    [InlineData("deploy/values.yml")]
    [InlineData("src/Host/x.tf")]
    [InlineData("docs/pipelines/a.yml")]
    [InlineData("pipelines/README.md")]
    public void IsStaticCredentialFile_FileOutsidePipelinesAndTerraform_ReturnsFalse(string path)
    {
        Rules.IsStaticCredentialFile(path).ShouldBeFalse();
    }
}
