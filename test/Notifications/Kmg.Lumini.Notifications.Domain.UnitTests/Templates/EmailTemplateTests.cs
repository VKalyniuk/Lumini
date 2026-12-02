using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Domain.UnitTests.Templates;

// A template that could send a broken email cannot be saved: every rule here is a way an
// administrator's edit would otherwise reach a recipient as a useless or undeliverable email.
public class EmailTemplateTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    private const string Subject = "Welcome, {{FirstName}}";
    private const string TextBody = "Hello {{FirstName}},\n\nOpen {{Link}} before {{ExpiresAt}}.\n";
    private const string HtmlBody = "<p>Hello {{FirstName}},</p><p><a href=\"{{Link}}\">Open</a></p>";

    private static EmailTemplate Create(
        string subject = Subject,
        string textBody = TextBody,
        string? htmlBody = HtmlBody) =>
        EmailTemplate.Create(Acme, TemplateKind.Invitation, subject, textBody, htmlBody);

    [Fact]
    public void Create_ValidTemplate_StoresTheTrimmedSubjectAndTheBodies()
    {
        var template = Create(subject: "  " + Subject + "  ");

        template.Kind.ShouldBe(TemplateKind.Invitation);
        template.Subject.ShouldBe(Subject);
        template.TextBody.ShouldBe(TextBody);
        template.HtmlBody.ShouldBe(HtmlBody);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyOrWhitespaceSubject_Throws(string subject)
    {
        Should.Throw<ArgumentException>(() => Create(subject: subject)).ParamName.ShouldBe("subject");
    }

    [Theory]
    [InlineData("Welcome\nto Lumini")]
    [InlineData("Welcome\rto Lumini")]
    public void Create_SubjectWithALineBreak_Throws(string subject)
    {
        Should.Throw<ArgumentException>(() => Create(subject: subject)).ParamName.ShouldBe("subject");
    }

    [Fact]
    public void Create_SubjectOverTheLimitAfterTrimming_Throws()
    {
        // Padding is trimmed first, so only the subject's own length counts.
        Create(subject: "  " + new string('a', EmailTemplate.SubjectMaxLength) + "  ")
            .Subject.Length.ShouldBe(EmailTemplate.SubjectMaxLength);

        Should.Throw<ArgumentException>(() => Create(subject: new string('a', EmailTemplate.SubjectMaxLength + 1)))
            .ParamName.ShouldBe("subject");
    }

    [Theory]
    [InlineData("Your link: {{Link}}")]
    [InlineData("Sent to {{Email}}")]
    public void Create_SubjectWithLinkOrEmail_Throws(string subject)
    {
        Should.Throw<ArgumentException>(() => Create(subject: subject)).ParamName.ShouldBe("subject");
    }

    [Theory]
    [InlineData("{{FirstName}} {{FirstName}}")]
    [InlineData("Until {{ExpiresAt}} or {{ExpiresAt}}")]
    public void Create_SubjectWithAPlaceholderTwice_Throws(string subject)
    {
        Should.Throw<ArgumentException>(() => Create(subject: subject)).ParamName.ShouldBe("subject");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTextBody_Throws(string textBody)
    {
        Should.Throw<ArgumentException>(() => Create(textBody: textBody)).ParamName.ShouldBe("textBody");
    }

    [Fact]
    public void Create_TextBodyOverTheLimit_Throws()
    {
        var atLimit = "{{Link}}" + new string('a', EmailTemplate.BodyMaxLength - "{{Link}}".Length);
        Create(textBody: atLimit).TextBody.Length.ShouldBe(EmailTemplate.BodyMaxLength);

        Should.Throw<ArgumentException>(() => Create(textBody: atLimit + "a")).ParamName.ShouldBe("textBody");
    }

    [Fact]
    public void Create_HtmlBodyOverTheLimit_Throws()
    {
        var atLimit = "{{Link}}" + new string('a', EmailTemplate.BodyMaxLength - "{{Link}}".Length);
        Create(htmlBody: atLimit).HtmlBody!.Length.ShouldBe(EmailTemplate.BodyMaxLength);

        Should.Throw<ArgumentException>(() => Create(htmlBody: atLimit + "a")).ParamName.ShouldBe("htmlBody");
    }

    [Theory]
    [InlineData("Hello {{LastName}}", null, null)]
    [InlineData(null, "{{Link}} {{Organization}}", null)]
    [InlineData(null, null, "{{Link}} {{Token}}")]
    public void Create_UnknownPlaceholder_Throws(string? subject, string? textBody, string? htmlBody)
    {
        Should.Throw<ArgumentException>(() => Create(subject ?? Subject, textBody ?? TextBody, htmlBody ?? HtmlBody))
            .Message.ShouldContain("unknown placeholder");
    }

    [Theory]
    [InlineData("{{ Link }}")]
    [InlineData("{{Link }}")]
    [InlineData("{{ Link}}")]
    public void Create_PlaceholderWithSpacesInside_Throws(string textBody)
    {
        Should.Throw<ArgumentException>(() => Create(textBody: textBody)).ParamName.ShouldBe("textBody");
    }

    [Theory]
    [InlineData("{{link}}")]
    [InlineData("{{LINK}}")]
    public void Create_PlaceholderInTheWrongCase_Throws(string textBody)
    {
        Should.Throw<ArgumentException>(() => Create(textBody: textBody)).ParamName.ShouldBe("textBody");
    }

    [Theory]
    [InlineData("{{Link}} and {{FirstName")]
    [InlineData("{{Link}} {{")]
    public void Create_UnmatchedOpeningBraces_Throws(string textBody)
    {
        Should.Throw<ArgumentException>(() => Create(textBody: textBody)).ParamName.ShouldBe("textBody");
    }

    [Theory]
    [InlineData("{{Link}} and FirstName}}")]
    [InlineData("}} {{Link}}")]
    public void Create_UnmatchedClosingBraces_Throws(string textBody)
    {
        Should.Throw<ArgumentException>(() => Create(textBody: textBody)).ParamName.ShouldBe("textBody");
    }

    [Fact]
    public void Create_TextBodyWithoutLink_Throws()
    {
        Should.Throw<ArgumentException>(() => Create(textBody: "Hello {{FirstName}}"))
            .ParamName.ShouldBe("textBody");
    }

    [Fact]
    public void Create_HtmlBodyWithoutLink_Throws()
    {
        Should.Throw<ArgumentException>(() => Create(htmlBody: "<p>Hello {{FirstName}}</p>"))
            .ParamName.ShouldBe("htmlBody");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Create_EmptyOrWhitespaceHtmlBody_StoresNone(string? htmlBody)
    {
        Create(htmlBody: htmlBody).HtmlBody.ShouldBeNull();
    }

    [Fact]
    public void Update_InvalidTemplate_ThrowsAndKeepsTheOldText()
    {
        var template = Create();

        // A valid subject with an invalid body: nothing changes, not even the subject.
        Should.Throw<ArgumentException>(() => template.Update("A new subject", "no link here", "<p>{{Link}}</p>"));

        template.Subject.ShouldBe(Subject);
        template.TextBody.ShouldBe(TextBody);
        template.HtmlBody.ShouldBe(HtmlBody);
    }

    [Fact]
    public void Create_EmptyOrganization_Throws()
    {
        Should.Throw<ArgumentException>(() =>
                EmailTemplate.Create(Guid.Empty, TemplateKind.Invitation, Subject, TextBody, HtmlBody))
            .ParamName.ShouldBe("organizationId");
    }

    [Fact]
    public void Create_ValidTemplate_StoresTheOrganizationAndKind()
    {
        var template = EmailTemplate.Create(Acme, TemplateKind.PasswordReset, Subject, TextBody, HtmlBody);

        template.OrganizationId.ShouldBe(Acme);
        template.Kind.ShouldBe(TemplateKind.PasswordReset);
        template.IsBuiltIn.ShouldBeFalse();
    }
}
