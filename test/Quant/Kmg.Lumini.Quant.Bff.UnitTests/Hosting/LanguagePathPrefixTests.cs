using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Hosting;

// The language prefix (spec Q-059, R4, R5, R7): what the rest of the pipeline sees of the URL
// and the request's language.
public class LanguagePathPrefixTests
{
    private sealed record Seen(PathString PathBase, PathString Path, IQuantLanguageFeature? Feature);

    private static DefaultHttpContext Request(string path, string query = "") =>
        new() { Request = { Path = path, QueryString = new QueryString(query) } };

    // Runs the middleware and answers what the next component saw, or null when it was not called.
    private static async Task<Seen?> Run(HttpContext context)
    {
        Seen? seen = null;
        await LanguagePathPrefix.InvokeAsync(context, inner =>
        {
            seen = new Seen(inner.Request.PathBase, inner.Request.Path, inner.Features.Get<IQuantLanguageFeature>());
            return Task.CompletedTask;
        });
        return seen;
    }

    [Fact]
    public async Task LanguagePathPrefix_EsSegment_MovesToPathBase()
    {
        var seen = await Run(Request("/es/labs/distributions"));

        seen.ShouldNotBeNull();
        seen.PathBase.Value.ShouldBe("/es");
        seen.Path.Value.ShouldBe("/labs/distributions");
        seen.Feature.ShouldNotBeNull();
        seen.Feature.Requested.ShouldBeSameAs(QuantLanguage.Es);
        seen.Feature.Language.ShouldBeSameAs(QuantLanguage.Es);
    }

    [Fact]
    public async Task LanguagePathPrefix_NoPrefix_IsEnglishUntouched()
    {
        var seen = await Run(Request("/labs/distributions"));

        seen.ShouldNotBeNull();
        seen.PathBase.HasValue.ShouldBeFalse();
        seen.Path.Value.ShouldBe("/labs/distributions");
        seen.Feature.ShouldNotBeNull();
        seen.Feature.Requested.ShouldBeSameAs(QuantLanguage.En);
        seen.Feature.Language.ShouldBeSameAs(QuantLanguage.En);
    }

    [Fact]
    public async Task LanguagePathPrefix_UpperCasePrefix_IsNotALanguage()
    {
        var seen = await Run(Request("/ES/labs"));

        seen.ShouldNotBeNull();
        seen.PathBase.HasValue.ShouldBeFalse();
        seen.Path.Value.ShouldBe("/ES/labs");
        seen.Feature.ShouldNotBeNull();
        seen.Feature.Requested.ShouldBeSameAs(QuantLanguage.En);
    }

    [Fact]
    public async Task LanguagePathPrefix_AfterNext_RestoresPathBaseAndPath()
    {
        var context = Request("/uk/about");
        context.Request.PathBase = "/base";

        var seen = await Run(context);

        seen.ShouldNotBeNull();
        seen.PathBase.Value.ShouldBe("/base/uk");
        seen.Path.Value.ShouldBe("/about");
        context.Request.PathBase.Value.ShouldBe("/base");
        context.Request.Path.Value.ShouldBe("/uk/about");
    }

    [Fact]
    public async Task LanguagePathPrefix_TwoLetterUnsupported_LeavesPathFor404()
    {
        var seen = await Run(Request("/fr/labs"));

        seen.ShouldNotBeNull();
        seen.PathBase.HasValue.ShouldBeFalse();
        seen.Path.Value.ShouldBe("/fr/labs");
        seen.Feature.ShouldNotBeNull();
        seen.Feature.Requested.ShouldBeSameAs(QuantLanguage.En);
    }

    [Theory]
    [InlineData("/en", "/?mode=a&n=3")]
    [InlineData("/en/labs/distributions", "/labs/distributions?mode=a&n=3")]
    public async Task LanguagePathPrefix_EnPrefix_Redirects301WithQuery(string path, string location)
    {
        var context = Request(path, "?mode=a&n=3");

        var seen = await Run(context);

        seen.ShouldBeNull();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status301MovedPermanently);
        context.Response.Headers.Location.ToString().ShouldBe(location);
    }

    [Theory]
    [InlineData("/en//evil.example/phish", "/evil.example/phish")]
    [InlineData("/en///evil.example", "/evil.example")]
    [InlineData("/en/\\evil.example", "/evil.example")]
    public async Task LanguagePathPrefix_EnDoubleSlash_RedirectsSameOrigin(string path, string location)
    {
        var context = Request(path);

        var seen = await Run(context);

        seen.ShouldBeNull();
        var actual = context.Response.Headers.Location.ToString();
        actual.ShouldBe(location);
        actual.StartsWith("//", StringComparison.Ordinal).ShouldBeFalse();
        actual.StartsWith("/\\", StringComparison.Ordinal).ShouldBeFalse();
    }

    [Theory]
    [InlineData("/es//evil.example/phish", "/evil.example/phish")]
    [InlineData("/es/\\evil.example", "/evil.example")]
    public async Task LanguagePathPrefix_EsDoubleSlash_PathStartsWithSingleSlash(string path, string expected)
    {
        var seen = await Run(Request(path));

        seen.ShouldNotBeNull();
        seen.Path.Value.ShouldBe(expected);
    }
}
