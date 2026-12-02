using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Emails;
using MimeKit;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Emails;

public sealed class EmailComposerTests
{
    private static readonly EmailOptions Options = new() { From = "Lumini <no-reply@lumini.local>" };

    [Fact]
    public void Compose_TakesTheSenderFromTheOptions()
    {
        var mime = EmailComposer.Compose(new EmailMessage("ada@lumini.local", "Welcome", "Hello", null), Options);

        var sender = mime.From.Mailboxes.ShouldHaveSingleItem();
        sender.Name.ShouldBe("Lumini");
        sender.Address.ShouldBe("no-reply@lumini.local");
        mime.To.Mailboxes.ShouldHaveSingleItem().Address.ShouldBe("ada@lumini.local");
        mime.Subject.ShouldBe("Welcome");
    }

    [Fact]
    public void Compose_WithoutHtml_IsPlainTextOnly()
    {
        var mime = EmailComposer.Compose(new EmailMessage("ada@lumini.local", "Welcome", "Hello", null), Options);

        var text = mime.Body.ShouldBeOfType<TextPart>();
        text.IsPlain.ShouldBeTrue();
        text.Text.ShouldBe("Hello");
    }

    [Fact]
    public void Compose_WithHtml_HasBothParts()
    {
        var mime = EmailComposer.Compose(
            new EmailMessage("ada@lumini.local", "Welcome", "Hello", "<p>Hello</p>"),
            Options);

        var alternative = mime.Body.ShouldBeOfType<MultipartAlternative>();
        alternative.TextBody.ShouldBe("Hello");
        alternative.HtmlBody.ShouldBe("<p>Hello</p>");
    }
}
