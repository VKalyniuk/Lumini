using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Domain.UnitTests.Templates;

// Every email sent before anybody edits a template must read exactly as it did before
// templates existed. The expected texts below are what InvitationEmail.Compose and
// PasswordResetEmail.Compose produced (specs 024 and 025), copied literally.
public class EmailTemplateDefaultsTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    private static readonly EmailTemplateValues Values = new(
        "Ada <&>",
        "ada@lumini.local",
        "https://lumini.local/invitation#tok&en",
        new DateTimeOffset(2026, 10, 20, 11, 30, 0, TimeSpan.FromHours(2)));

    [Fact]
    public void Defaults_EveryKind_HasADefault()
    {
        foreach (var kind in Enum.GetValues<TemplateKind>())
        {
            EmailTemplateDefaults.For(kind).Kind.ShouldBe(kind);
        }
    }

    [Fact]
    public void Defaults_EveryDefault_IsAValidTemplate()
    {
        // Re-creating each default through the checks a saved template passes: a default an
        // administrator could not save would be one they could not restore and then edit.
        foreach (var kind in Enum.GetValues<TemplateKind>())
        {
            var template = EmailTemplateDefaults.For(kind);

            Should.NotThrow(() => EmailTemplate.Create(Acme, kind, template.Subject, template.TextBody, template.HtmlBody));
        }
    }

    [Fact]
    public void Defaults_Invitation_RendersTodaysInvitationEmail()
    {
        var email = EmailTemplateDefaults.For(TemplateKind.Invitation).Render(Values);

        email.Subject.ShouldBe("You're invited to Lumini");
        email.TextBody.ShouldBe(
            "Hello Ada <&>,\n\n"
            + "You have been invited to Lumini. Open the link below to choose your password:\n\n"
            + "https://lumini.local/invitation#tok&en\n\n"
            + "The link works once and expires on 20 October 2026, 09:30 UTC. If it has expired, ask your administrator "
            + "to send a new one.\n\n"
            + "If you did not expect this email, you can ignore it.\n");
        email.HtmlBody.ShouldBe(
            "<p>Hello Ada &lt;&amp;&gt;,</p>"
            + "<p>You have been invited to Lumini. Open the link below to choose your password:</p>"
            + "<p><a href=\"https://lumini.local/invitation#tok&amp;en\">Choose your password</a></p>"
            + "<p>The link works once and expires on 20 October 2026, 09:30 UTC. If it has expired, ask your administrator "
            + "to send a new one.</p>"
            + "<p>If you did not expect this email, you can ignore it.</p>");
    }

    [Fact]
    public void Defaults_PasswordReset_RendersTodaysPasswordResetEmail()
    {
        var values = Values with { Link = "https://lumini.local/reset-password#tok&en" };

        var email = EmailTemplateDefaults.For(TemplateKind.PasswordReset).Render(values);

        email.Subject.ShouldBe("Reset your Lumini password");
        email.TextBody.ShouldBe(
            "Hello Ada <&>,\n\n"
            + "Somebody asked to reset your Lumini password. Open the link below to choose a new one:\n\n"
            + "https://lumini.local/reset-password#tok&en\n\n"
            + "The link works once and expires on 20 October 2026, 09:30 UTC. If it has expired, ask for a new one on "
            + "the sign-in page.\n\n"
            + "If you did not ask for this, ignore this email; your password has not changed.\n");
        email.HtmlBody.ShouldBe(
            "<p>Hello Ada &lt;&amp;&gt;,</p>"
            + "<p>Somebody asked to reset your Lumini password. Open the link below to choose a new one:</p>"
            + "<p><a href=\"https://lumini.local/reset-password#tok&amp;en\">Choose a new password</a></p>"
            + "<p>The link works once and expires on 20 October 2026, 09:30 UTC. If it has expired, ask for a new one on "
            + "the sign-in page.</p>"
            + "<p>If you did not ask for this, ignore this email; your password has not changed.</p>");
    }
}
