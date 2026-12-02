using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchLinksTests
{
    [Theory]
    [InlineData("https://www.google.com/maps/place/?q=place_id:abc", "https://www.google.com/maps/place/?q=place_id:abc")]
    [InlineData("http://bakery.example/menu", "http://bakery.example/menu")]
    [InlineData("HTTPS://Bakery.Example", "https://bakery.example/")]
    public void SearchLinks_ValidHttpOrHttps_ProducesSafeExternalNavigation(string value, string expected)
    {
        var link = SearchLinks.For(value, "Result 1 in Maps");

        link.IsExternal.ShouldBeTrue();
        link.Href.ShouldBe(expected);
        link.Text.ShouldBe("Result 1 in Maps");

        // A new tab, without a handle on this page or its address, named as leaving the page.
        SearchLink.Target.ShouldBe("_blank");
        SearchLink.Rel.ShouldBe("noopener noreferrer");
        link.AccessibleName.ShouldBe("Result 1 in Maps (opens in a new tab)");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript:alert(document.cookie)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://bakery.example/")]
    [InlineData("/searches/new")]
    [InlineData("//evil.example/x")]
    [InlineData("https:evil.example")]
    [InlineData("https://")]
    [InlineData(" https://bakery.example")]
    [InlineData("https://bakery.example/\njavascript:alert(1)")]
    [InlineData("<a href=\"https://bakery.example\">Bakery</a>")]
    [InlineData("not an address")]
    [InlineData("")]
    [InlineData(null)]
    public void SearchLinks_ExecutableOrInvalidInput_RendersInertText(string? value)
    {
        var link = SearchLinks.For(value, "Result 1 in Maps");

        link.IsExternal.ShouldBeFalse();
        link.Href.ShouldBeNull();
        SearchLinks.Safe(value).ShouldBeNull();

        // The value is shown as it is, as text: the page encodes it, so it never becomes markup.
        link.Text.ShouldBe(value?.Trim() ?? string.Empty);
        link.AccessibleName.ShouldNotContain(SearchMessages.OpensInNewTab);
    }
}
