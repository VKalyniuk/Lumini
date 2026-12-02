using System.Text.RegularExpressions;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>The content rules of `check`, each a pure function of a path and its text.</summary>
internal static class Rules
{
    public const string IndexStale = "index-stale";
    public const string SectionSize = "section-size";
    public const string SpecBudget = "spec-budget";
    public const string DecisionRow = "decision-row";
    public const string SlnxMirror = "slnx-mirror";
    public const string BannedPackage = "banned-package";
    public const string TestName = "test-name";
    public const string ZoneMap = "zone-map";
    public const string StaticCredential = "static-credential";

    public static readonly IReadOnlyList<string> All =
        [IndexStale, SectionSize, SpecBudget, DecisionRow, SlnxMirror, BannedPackage, TestName, ZoneMap, StaticCredential];

    public const int SectionByteLimit = 8000;
    public const int Tier1ByteBudget = 17_500;
    public const int Tier2ByteBudget = 28_000;
    public const int DecisionRowCharLimit = 600;
    public const string DecisionsPath = "docs/Quant/spec/07-decisions.md";

    private static readonly Regex SectionSizeFile = new(
        @"^docs/(Architecture/.+|Quant/spec/.+)\.md$", RegexOptions.CultureInvariant);

    // An active spec: docs/Specs/NNN-*.md, docs/Specs/Q-NNN-*.md, docs/Specs/LG-NNN-*.md
    // (legacy LeadGen) or docs/LeadGen/specs/LG-NNN-*.md, not a .copy.md sibling.
    private static readonly Regex ActiveSpecFile = new(
        @"^docs/(Specs/(Q-|LG-)?|LeadGen/specs/LG-)\d{3}-[^/]*(?<!\.copy)\.md$", RegexOptions.CultureInvariant);

    private static readonly Regex TierHeader = new(
        @"^\s*[-*]\s*\*\*Tier:\*\*\s*(?<tier>\d)", RegexOptions.CultureInvariant);

    private static readonly Regex DecisionRowRegex = new(@"^\s*\|\s*DEC-\d+\s*\|", RegexOptions.CultureInvariant);

    private static readonly Regex PackageFile = new(@"\.(csproj|props|targets)$", RegexOptions.CultureInvariant);

    private static readonly Regex BannedPackageRegex = new(
        @"<Package(?:Reference|Version)\b[^>]*?\b(?:Include|Update)\s*=\s*""(?<name>(?:Moq|FluentAssertions)(?:\.[^""]*)?)""",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex StaticCredentialFile = new(
        @"^(pipelines|terraform)/.+\.(yml|yaml|tf|tfvars|hcl)$", RegexOptions.CultureInvariant);

    // Case-sensitive substrings, so a TF_VAR_ prefix still matches (spec 032, R16).
    private static readonly Regex StaticCredentialRegex = new(
        "ARM_CLIENT_SECRET|AZDO_PERSONAL_ACCESS_TOKEN|serviceprincipalkey|service_connection_sp_client_secret",
        RegexOptions.CultureInvariant);

    private static readonly Regex TestFile = new(@"^test/.+\.cs$", RegexOptions.CultureInvariant);

    private static readonly Regex TestAttribute = new(@"^\s*\[\s*(?:Xunit\.)?(?:Fact|Theory)\b", RegexOptions.CultureInvariant);

    private static readonly Regex MethodDeclaration = new(
        @"^\s*(?:(?:public|private|internal|protected|static|async|override|virtual|new)\s+)*" +
        @"(?:void|Task|ValueTask|Task<[^>]+>|ValueTask<[^>]+>)\s+(?<name>\w+)\s*[(<]",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// Method_Scenario_ExpectedOutcome, with the scenario optional and at most one extra part:
    /// PascalCase parts joined by single underscores, two to four of them. Today's tests use
    /// Method_Outcome (about a fifth), Method_Scenario_Outcome (most) and
    /// Method_Subject_Scenario_Outcome (a few).
    /// </summary>
    public static readonly Regex TestNamePattern = new(
        @"^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+){1,3}$", RegexOptions.CultureInvariant);

    public static bool IsSectionSizeFile(string path) => SectionSizeFile.IsMatch(path);

    public static bool IsActiveSpec(string path) => ActiveSpecFile.IsMatch(path);

    public static bool IsPackageFile(string path) => PackageFile.IsMatch(path);

    public static bool IsTestFile(string path) => TestFile.IsMatch(path);

    public static bool IsStaticCredentialFile(string path) => StaticCredentialFile.IsMatch(path);

    /// <summary>Sections over 8000 bytes, not counting table rows that start with an ID.</summary>
    public static IEnumerable<Violation> CheckSectionSize(string path, string content)
    {
        foreach (var section in Markdown.Sections(Markdown.Lines(content)))
        {
            if (section.BytesWithoutIdRows > SectionByteLimit)
            {
                yield return new Violation(SectionSize, path, section.StartLine,
                    $"section \"{section.Heading}\" (lines {section.StartLine}-{section.EndLine}) is " +
                    $"{section.BytesWithoutIdRows} bytes without ID table rows, over {SectionByteLimit}");
            }
        }
    }

    /// <summary>The tier in a spec's "- **Tier:** N" header, or null when there is none.</summary>
    public static int? ParseTier(IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            var match = TierHeader.Match(line);
            if (match.Success)
            {
                return match.Groups["tier"].Value[0] - '0';
            }
        }

        return null;
    }

    /// <summary>
    /// An active spec whose design is over its tier's byte budget (Tier 1: 17,500, Tier 2: 28,000),
    /// counted with LF line endings and without the Plan, Tasks and Review sections, or with no tier.
    /// </summary>
    public static IEnumerable<Violation> CheckSpecBudget(string path, string content)
    {
        var tier = ParseTier(Markdown.Lines(content));
        int? budget = tier switch
        {
            1 => Tier1ByteBudget,
            2 => Tier2ByteBudget,
            _ => null,
        };

        if (budget is null)
        {
            yield return new Violation(SpecBudget, path, null,
                "no \"- **Tier:** 1|2\" header, so no byte budget applies; add the tier");
            yield break;
        }

        var bytes = System.Text.Encoding.UTF8.GetByteCount(DesignText(content));
        if (bytes > budget)
        {
            yield return new Violation(SpecBudget, path, null,
                $"Tier {tier} spec design (without Plan, Tasks and Review) is {bytes} bytes, over its limit of {budget}; " +
                "split the spec or move page copy to <name>.copy.md");
        }
    }

    private static readonly Regex ExcludedSpecSection = new(
        @"^## (Plan|Tasks|Review) *$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The spec with LF line endings and without the "## Plan", "## Tasks" and "## Review"
    /// sections (heading line up to the next "## " heading or the end), headings in code fences ignored.
    /// </summary>
    private static string DesignText(string content)
    {
        var lines = content.Replace("\r", "").Split('\n');
        var fenced = Markdown.FencedLines(lines);
        var kept = new List<string>(lines.Length);
        var excluding = false;
        for (var i = 0; i < lines.Length; i++)
        {
            if (!fenced[i])
            {
                if (ExcludedSpecSection.IsMatch(lines[i]))
                {
                    excluding = true;
                }
                else if (lines[i].StartsWith("## ", StringComparison.Ordinal))
                {
                    excluding = false;
                }
            }

            if (!excluding)
            {
                kept.Add(lines[i]);
            }
        }

        return string.Join("\n", kept);
    }

    /// <summary>A "| DEC-NN |" row longer than 600 characters.</summary>
    public static IEnumerable<Violation> CheckDecisionRows(string path, string content)
    {
        var lines = Markdown.Lines(content);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd();
            if (DecisionRowRegex.IsMatch(line) && line.Length > DecisionRowCharLimit)
            {
                var id = line.Split('|', StringSplitOptions.TrimEntries)[1];
                yield return new Violation(DecisionRow, path, i + 1,
                    $"{id} row is {line.Length} characters, over {DecisionRowCharLimit}; keep one or two sentences citing the spec");
            }
        }
    }

    /// <summary>A PackageReference or PackageVersion to Moq or FluentAssertions.</summary>
    public static IEnumerable<Violation> CheckBannedPackages(string path, string content)
    {
        var lines = Markdown.Lines(content);
        for (var i = 0; i < lines.Length; i++)
        {
            foreach (Match match in BannedPackageRegex.Matches(lines[i]))
            {
                yield return new Violation(BannedPackage, path, i + 1,
                    $"package {match.Groups["name"].Value} is banned (CLAUDE.md Testing: no Moq, no FluentAssertions); use NSubstitute and Shouldly");
            }
        }
    }

    /// <summary>A static Azure credential in a pipeline or Terraform file, one per occurrence.</summary>
    public static IEnumerable<Violation> CheckStaticCredentials(string path, string content)
    {
        var lines = Markdown.Lines(content);
        for (var i = 0; i < lines.Length; i++)
        {
            foreach (Match match in StaticCredentialRegex.Matches(lines[i]))
            {
                yield return new Violation(StaticCredential, path, i + 1,
                    $"static credential {match.Value}; pipelines and Terraform authenticate through workload identity federation");
            }
        }
    }

    /// <summary>The name and 1-based line of every [Fact]/[Theory] method in a C# file.</summary>
    public static IReadOnlyList<(string Name, int Line)> TestMethods(IReadOnlyList<string> lines)
    {
        var methods = new List<(string, int)>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!TestAttribute.IsMatch(lines[i]))
            {
                continue;
            }

            // The method follows its attributes ([InlineData], [Trait], ...) and comments.
            for (var j = i + 1; j < lines.Count; j++)
            {
                var match = MethodDeclaration.Match(lines[j]);
                if (match.Success)
                {
                    methods.Add((match.Groups["name"].Value, j + 1));
                    i = j;
                    break;
                }

                if (TestAttribute.IsMatch(lines[j]))
                {
                    i = j - 1;
                    break;
                }
            }
        }

        return methods;
    }

    /// <summary>A test method whose name is not Method_Scenario_ExpectedOutcome (see <see cref="TestNamePattern"/>).</summary>
    public static IEnumerable<Violation> CheckTestNames(string path, string content)
    {
        foreach (var (name, line) in TestMethods(Markdown.Lines(content)))
        {
            if (!TestNamePattern.IsMatch(name))
            {
                yield return new Violation(TestName, path, line,
                    $"test {name} is not Method_Scenario_ExpectedOutcome (2 to 4 parts of letters and digits, first upper-case, joined by single '_')");
            }
        }
    }
}
