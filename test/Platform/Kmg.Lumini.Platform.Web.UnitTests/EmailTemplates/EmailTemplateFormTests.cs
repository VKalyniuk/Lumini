using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Platform.Web.EmailTemplates;

namespace Kmg.Lumini.Platform.Web.UnitTests.EmailTemplates;

// The email template page's fields: what is sent from what was typed, what is offered, and which
// kind a route names.
public class EmailTemplateFormTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    private static EmailTemplateDto Template(
        EmailTemplateSource source = EmailTemplateSource.Overridden,
        string? htmlBody = "<p>{{Link}}</p>") =>
        new(
            EmailTemplateKind.Invitation,
            "Invitation",
            "Welcome, {{FirstName}}",
            "Open {{Link}}",
            htmlBody,
            source,
            source == EmailTemplateSource.Default ? null : Acme,
            ["FirstName", "Email", "Link", "ExpiresAt"]);

    [Fact]
    public void FromDto_Always_CopiesTheThreeFields()
    {
        var form = EmailTemplateForm.FromDto(Template());

        form.Subject.ShouldBe("Welcome, {{FirstName}}");
        form.TextBody.ShouldBe("Open {{Link}}");
        form.HtmlBody.ShouldBe("<p>{{Link}}</p>");

        // A template with no HTML body edits as an empty field.
        EmailTemplateForm.FromDto(Template(htmlBody: null)).HtmlBody.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void ToCommand_EmptyOrWhitespaceHtmlBody_SendsNone(string htmlBody)
    {
        var form = new EmailTemplateForm { Subject = "Hi", TextBody = "{{Link}}", HtmlBody = htmlBody };

        var command = form.ToCommand(EmailTemplateKind.PasswordReset);

        command.Kind.ShouldBe(EmailTemplateKind.PasswordReset);
        command.Subject.ShouldBe("Hi");
        command.TextBody.ShouldBe("{{Link}}");
        command.HtmlBody.ShouldBeNull();
    }

    [Fact]
    public void CanRemoveOverride_OnlyForAnOverrideHereWithWrite()
    {
        EmailTemplateForm.CanRemoveOverride(Template(EmailTemplateSource.Overridden), canWrite: true).ShouldBeTrue();
        EmailTemplateForm.CanRemoveOverride(Template(EmailTemplateSource.Inherited), canWrite: true).ShouldBeFalse();
        EmailTemplateForm.CanRemoveOverride(Template(EmailTemplateSource.Default), canWrite: true).ShouldBeFalse();
        EmailTemplateForm.CanRemoveOverride(Template(EmailTemplateSource.Overridden), canWrite: false).ShouldBeFalse();
    }

    [Fact]
    public void SourceText_Inherited_NamesTheOrganization()
    {
        EmailTemplateForm.SourceText(EmailTemplateSource.Inherited, "Acme").ShouldBe("Inherited from Acme");
        EmailTemplateForm.SourceText(EmailTemplateSource.Inherited, null).ShouldBe("Inherited from an organization above");
        EmailTemplateForm.SourceText(EmailTemplateSource.Overridden, "Acme").ShouldBe("Overridden here");
        EmailTemplateForm.SourceText(EmailTemplateSource.Default, null).ShouldBe("Default");
    }

    [Theory]
    [InlineData("Invitation", EmailTemplateKind.Invitation)]
    [InlineData("PasswordReset", EmailTemplateKind.PasswordReset)]
    [InlineData("passwordreset", EmailTemplateKind.PasswordReset)]
    public void TryParseKind_MemberName_ReturnsTheKind(string value, EmailTemplateKind expected)
    {
        EmailTemplateForm.TryParseKind(value, out var kind).ShouldBeTrue();
        kind.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Welcome")]
    [InlineData("1")]
    [InlineData("99")]
    [InlineData("-1")]
    public void TryParseKind_UnknownValue_ReturnsFalse(string? value)
    {
        EmailTemplateForm.TryParseKind(value, out _).ShouldBeFalse();
    }
}
