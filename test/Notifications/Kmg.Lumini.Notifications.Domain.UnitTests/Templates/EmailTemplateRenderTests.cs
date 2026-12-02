using System.Globalization;
using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Domain.UnitTests.Templates;

// Rendering is plain substitution. The HTML body encodes what it substitutes, because a first
// name is whatever an administrator typed; the subject and the text body are not HTML.
public class EmailTemplateRenderTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    private static readonly DateTimeOffset ExpiresAt = new(2026, 10, 20, 9, 30, 0, TimeSpan.Zero);

    private static readonly EmailTemplateValues Values = new(
        "Ada",
        "ada@lumini.local",
        "https://lumini.local/invitation#token",
        ExpiresAt);

    private static EmailTemplate Template(string subject, string textBody, string? htmlBody = null) =>
        EmailTemplate.Create(Acme, TemplateKind.Invitation, subject, textBody, htmlBody);

    [Fact]
    public void Render_EveryPlaceholder_IsReplacedInEveryPart()
    {
        var email = Template(
                "{{FirstName}}, until {{ExpiresAt}}",
                "{{FirstName}} {{Email}} {{Link}} {{ExpiresAt}}",
                "<p>{{FirstName}} {{Email}} {{Link}} {{ExpiresAt}}</p>")
            .Render(Values);

        email.Subject.ShouldBe("Ada, until 20 October 2026, 09:30 UTC");
        email.TextBody.ShouldBe("Ada ada@lumini.local https://lumini.local/invitation#token 20 October 2026, 09:30 UTC");
        email.HtmlBody.ShouldBe("<p>Ada ada@lumini.local https://lumini.local/invitation#token 20 October 2026, 09:30 UTC</p>");
    }

    [Fact]
    public void Render_HtmlBody_EncodesTheValues()
    {
        var values = Values with { FirstName = "<b>Ada</b> & co", Link = "https://lumini.local/invitation#a&b" };

        var email = Template("Hi", "{{Link}}", "<p>{{FirstName}}</p><a href=\"{{Link}}\">Open</a>").Render(values);

        // The template's own markup stays; only the values are encoded.
        email.HtmlBody.ShouldBe(
            "<p>&lt;b&gt;Ada&lt;/b&gt; &amp; co</p><a href=\"https://lumini.local/invitation#a&amp;b\">Open</a>");
    }

    [Fact]
    public void Render_SubjectAndTextBody_DoNotEncodeTheValues()
    {
        var values = Values with { FirstName = "<b>Ada</b> & co" };

        var email = Template("Hi {{FirstName}}", "Hello {{FirstName}}, {{Link}}").Render(values);

        email.Subject.ShouldBe("Hi <b>Ada</b> & co");
        email.TextBody.ShouldBe("Hello <b>Ada</b> & co, https://lumini.local/invitation#token");
        email.HtmlBody.ShouldBeNull();
    }

    [Fact]
    public void Render_PlaceholderUsedTwice_IsReplacedBothTimes()
    {
        var email = Template("Hi", "{{Link}}\n\nAgain: {{Link}}").Render(Values);

        email.TextBody.ShouldBe("https://lumini.local/invitation#token\n\nAgain: https://lumini.local/invitation#token");
    }

    [Fact]
    public void Render_Email_IsTheRecipientAddress()
    {
        var email = Template("Hi", "This was sent to {{Email}}. {{Link}}").Render(Values);

        email.TextBody.ShouldBe("This was sent to ada@lumini.local. https://lumini.local/invitation#token");
    }

    [Fact]
    public void Render_ExpiresAt_IsFormattedInUtcWithTheInvariantCulture()
    {
        // An expiry two hours ahead of UTC is stated in UTC; the month name is English
        // whatever culture the process runs in.
        var values = Values with { ExpiresAt = new DateTimeOffset(2026, 3, 5, 11, 7, 0, TimeSpan.FromHours(2)) };
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("uk-UA");
        try
        {
            Template("Hi", "{{Link}} {{ExpiresAt}}").Render(values)
                .TextBody.ShouldEndWith(" 5 March 2026, 09:07 UTC");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Render_LongestAllowedSubject_StaysUnderTheDeliveryColumnOf1000()
    {
        // The worst a valid subject can do: 200 characters holding both placeholders it may
        // hold, once each, filled with the longest first name Access stores (200) and the
        // longest expiry.
        const string placeholders = "{{FirstName}}{{ExpiresAt}}";
        var subject = placeholders + new string('a', EmailTemplate.SubjectMaxLength - placeholders.Length);
        var values = Values with
        {
            FirstName = new string('n', 200),
            ExpiresAt = new DateTimeOffset(2026, 9, 30, 23, 59, 0, TimeSpan.Zero),
        };

        var rendered = Template(subject, "{{Link}}").Render(values).Subject;

        rendered.Length.ShouldBeLessThan(1000);
    }
}
