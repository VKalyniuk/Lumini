using System.Text.RegularExpressions;
using Kmg.Lumini.LeadGen.Bff.UnitTests.Deployment;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Hosting;

// Spec LG-006, rule 13. Signing in changes what the BFF serves, not how: the Content Security
// Policy still comes first, so every response carries it - the session token is readable by
// script on the page; no part of the pipeline sets or reads a cookie; and the entry point still
// asks not to be indexed. The policy itself and the entry point's caching are tested in
// EntryPointContentSecurityPolicyTests and SpaEntryPointTests.
public class AuthenticatedShellHostingTests
{
    [Fact]
    public void Hosting_AuthenticatedShell_PreservesCspNoCookiesAndNoindex()
    {
        var program = WithoutComments(RepositoryFile.Read("src/LeadGen/Kmg.Lumini.LeadGen.Bff/Program.cs"));

        // The policy before anything that answers; the session before the proxy that mints from it.
        string[] pipeline =
        [
            "app.UseContentSecurityPolicy();",
            "app.MapDefaultEndpoints();",
            "app.UseBffSession();",
            "app.MapStaticAssets();",
            "app.MapReverseProxy();",
            "app.MapApiFallback();",
            "app.MapSpaEntryPoint();",
        ];
        var positions = pipeline.Select(step => program.IndexOf(step, StringComparison.Ordinal)).ToList();

        positions.ShouldAllBe(position => position >= 0);
        positions.ShouldBeInOrder(SortDirection.Ascending);

        // No cookie, for any purpose: no cookie authentication, server session or antiforgery.
        program.ShouldNotContain("Cookie", Case.Insensitive);
        program.ShouldNotContain("AddSession(");
        program.ShouldNotContain("UseSession(");
        program.ShouldNotContain("Antiforgery", Case.Insensitive);

        // The shell asks not to be indexed, and loads no script it does not serve itself.
        var index = RepositoryFile.Read("src/LeadGen/Kmg.Lumini.LeadGen.Web/wwwroot/index.html");

        index.ShouldContain("<meta name=\"robots\" content=\"noindex\" />");
        Regex.Matches(index, "<script[^>]*\\ssrc=\"(?<src>[^\"]+)\"")
            .Select(match => match.Groups["src"].Value)
            .ShouldAllBe(source => !source.Contains("//") && !source.StartsWith('/'));
    }

    private static string WithoutComments(string source) =>
        string.Join('\n', source.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
}
