using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery.Parsing;

public sealed class HomepageLinkTokenizerTests
{
    private static readonly Uri Origin = new("https://example.com/");

    [Fact]
    public void HomepageLinkTokenizer_CommentsRawTextEntitiesAndBaseTag_ExtractsOnlyQuotedAnchors()
    {
        const string html = """
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <base href="https://evil.example/">
              <title><a href="https://instagram.com/intitle"></title>
              <style>a::after { content: '<a href="https://instagram.com/instyle">'; }</style>
              <script type="text/javascript">document.write('<a href="https://instagram.com/inscript">');</script >
            </head>
            <body class=home data-x = 'y'>
              <!-- <a href="https://instagram.com/incomment"> -->
              <!-->
              <p>1 < 2 and <br/> text</p>
              <textarea><a href="https://instagram.com/intextarea"></TEXTAREA>
              <a HREF="https://www.instagram.com/acme">Instagram</a>
              <a class="x" href='//facebook.com/acme?ref=a&amp;utm_source=b'>Facebook</a>
              <a href="/about">About</a>
              <a href=" https://youtube.com/@acme&#x2F; ">YouTube</a>
              <a href="https://linkedin.com/company/acme?trk=x&utm=y">LinkedIn</a>
              <a href="https://example.org/?q=&amp;amp;">Once</a>
              <a href="mailto:hi@example.com">Mail</a>
              <a href="contact.html">Contact</a>
              <a href="#top">Top</a>
              <a name="no-href">Anchor</a>
              <link href="https://instagram.com/inlink">
              <img src="https://instagram.com/inimg" alt="logo"/>
            </body>
            </html>
            """;

        var ok = HomepageLinkTokenizer.TryExtract(html, Origin, out var links);

        ok.ShouldBeTrue();
        links.ShouldBe(
        [
            "https://www.instagram.com/acme",
            "https://facebook.com/acme?ref=a&utm_source=b",
            "https://example.com/about",
            "https://youtube.com/@acme/",
            "https://linkedin.com/company/acme?trk=x&utm=y",
            "https://example.org/?q=&amp;",
        ]);
    }

    public static TheoryData<string> MalformedDocuments => new()
    {
        // Unterminated skipped markup.
        "<p>ok</p><!-- never closed <a href=\"https://instagram.com/acme\">",
        "<a href=\"https://instagram.com/acme\"></a><script>var a = 1;",
        "<a href=\"https://instagram.com/acme\"></a><title>Acme",
        "<a href=\"https://instagram.com/acme\"></a><style>p{}</styles>",
        "<a href=\"https://instagram.com/acme\"></a><plaintext>",
        // Unterminated tags and values.
        "<a href=\"https://instagram.com/acme\"></a><div class=\"x",
        "<a href=\"https://instagram.com/acme\"></a><div",
        "<a href=\"https://instagram.com/acme\"></a></div",
        "<a href=\"https://instagram.com/acme\"></a><!DOCTYPE html",
        // Unsupported or malformed anchors.
        "<a href=\"https://instagram.com/acme\"></a><a href=https://instagram.com/other>x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href>x</a>",
        "<a href=\"https://instagram.com/acme\" href=\"https://instagram.com/other\">x</a>",
        "<a href=\"https://instagram.com/acme\"class=\"x\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a \"href\"=\"x\">x</a>",
        // Ambiguous or invalid character references.
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&copy\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&bogus;\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&#;\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&#65\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&#xD800;\">x</a>",
        "<a href=\"https://instagram.com/acme\"></a><a href=\"https://instagram.com/x&#0;\">x</a>",
        // Unsupported declarations and characters.
        "<?xml version=\"1.0\"?><a href=\"https://instagram.com/acme\"></a>",
        "<![CDATA[x]]><a href=\"https://instagram.com/acme\"></a>",
        "<a href=\"https://instagram.com/acme\"></a>\0",
        // A document over the homepage bound.
        "<a href=\"https://instagram.com/acme\"></a>" + new string(' ', 512 * 1024),
    };

    [Theory]
    [MemberData(nameof(MalformedDocuments))]
    public void HomepageLinkTokenizer_MalformedOrUnsupportedMarkup_FailsWithoutPartialCandidates(string html)
    {
        var ok = HomepageLinkTokenizer.TryExtract(html, Origin, out var links);

        ok.ShouldBeFalse();
        links.ShouldBeEmpty();
    }
}
