using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Application.PasswordResets;
using Kmg.Lumini.Notifications.Domain.Emails;
using Kmg.Lumini.Notifications.Domain.Templates;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.Notifications.Application.UnitTests.PasswordResets;

public class SendPasswordResetEmailTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000002");

    private static readonly Guid Root = EmailTemplateResolution.PlatformRootId;
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static PasswordResetRequestedMessage Message(string email, IReadOnlyList<Guid>? ancestry = null) =>
        new(DanaId, email, "Dana", "raw-token", Now.AddHours(1), ancestry);

    private static EmailTemplateValues ValuesFor(PasswordResetRequestedMessage message) =>
        new(message.FirstName, message.Email, "https://lumini.example/reset-password#raw-token", message.ExpiresAt);

    // A repository holding the given overrides; it answers each search with those on the path.
    private static IEmailTemplateRepository Templates(params EmailTemplate[] overrides)
    {
        var templates = Substitute.For<IEmailTemplateRepository>();
        templates.ListForAsync(Arg.Any<TemplateKind>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => overrides
                .Where(candidate => candidate.Kind == call.Arg<TemplateKind>()
                    && call.Arg<IReadOnlyCollection<Guid>>().Contains(candidate.OrganizationId))
                .ToList());
        return templates;
    }

    private static SendPasswordResetEmail Handler(IEmailDeliveryRepository deliveries, IEmailTemplateRepository? templates = null)
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(Now);

        return new SendPasswordResetEmail(
            deliveries,
            templates ?? Templates(),
            new FrontendOptions { BaseUrl = new Uri("https://lumini.example") },
            clock,
            NullLogger<SendPasswordResetEmail>.Instance);
    }

    [Fact]
    public async Task SendPasswordResetEmail_ValidMessage_RecordsOneDeliveryToTheAddress()
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();

        await Handler(deliveries).Handle(Message("dana@example.com"), CancellationToken.None);

        deliveries.Received(1).Add(Arg.Is<EmailDelivery>(delivery =>
            delivery.Recipient == "dana@example.com"
            && delivery.Subject == "Reset your Lumini password"
            && delivery.TextBody!.Contains("https://lumini.example/reset-password#raw-token")
            && delivery.Status == EmailDeliveryStatus.Pending));
    }

    [Theory]
    [InlineData("not an address")]
    [InlineData("Dana <dana@example.com>")]
    public async Task SendPasswordResetEmail_InvalidAddress_RecordsNothingAndDoesNotThrow(string email)
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();

        await Should.NotThrowAsync(() => Handler(deliveries).Handle(Message(email), CancellationToken.None));

        deliveries.DidNotReceive().Add(Arg.Any<EmailDelivery>());
    }

    [Fact]
    public async Task SendPasswordResetEmail_NoStoredTemplate_RecordsTheDefaultRendering()
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();
        var message = Message("dana@example.com", [AcmeNetherlands, Acme, Root]);
        var expected = EmailTemplateDefaults.For(TemplateKind.PasswordReset).Render(ValuesFor(message));

        await Handler(deliveries).Handle(message, CancellationToken.None);

        deliveries.Received(1).Add(Arg.Is<EmailDelivery>(delivery =>
            delivery.Subject == expected.Subject
            && delivery.TextBody == expected.TextBody
            && delivery.HtmlBody == expected.HtmlBody));
    }

    [Fact]
    public async Task SendPasswordResetEmail_StoredTemplate_RecordsItsRendering()
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();
        var stored = EmailTemplate.Create(
            AcmeNetherlands,
            TemplateKind.PasswordReset,
            "Reset, {{FirstName}}",
            "Hi {{FirstName}} ({{Email}}): {{Link}} until {{ExpiresAt}}",
            "<a href=\"{{Link}}\">Join</a>");

        await Handler(deliveries, Templates(stored))
            .Handle(Message("dana@example.com", [AcmeNetherlands, Acme, Root]), CancellationToken.None);

        deliveries.Received(1).Add(Arg.Is<EmailDelivery>(delivery =>
            delivery.Subject == "Reset, Dana"
            && delivery.TextBody == "Hi Dana (dana@example.com): https://lumini.example/reset-password#raw-token until 12 October 2026, 11:00 UTC"
            && delivery.HtmlBody == "<a href=\"https://lumini.example/reset-password#raw-token\">Join</a>"));
    }

    [Fact]
    public async Task SendPasswordResetEmail_AncestorOverride_RecordsItsRendering()
    {
        // Acme Netherlands overrides nothing; Acme does, and so does the root. Acme is nearer.
        var deliveries = Substitute.For<IEmailDeliveryRepository>();
        var templates = Templates(
            EmailTemplate.Create(Root, TemplateKind.PasswordReset, "Root", "{{Link}}", null),
            EmailTemplate.Create(Acme, TemplateKind.PasswordReset, "Acme", "{{Link}}", null));

        await Handler(deliveries, templates)
            .Handle(Message("dana@example.com", [AcmeNetherlands, Acme, Root]), CancellationToken.None);

        deliveries.Received(1).Add(Arg.Is<EmailDelivery>(delivery => delivery.Subject == "Acme"));
    }

    [Fact]
    public async Task SendPasswordResetEmail_NoAncestry_RecordsTheRootOverrideOrTheDefault()
    {
        // A message from before spec 027: it stands at the root, so Acme's override does not apply.
        var withRoot = Substitute.For<IEmailDeliveryRepository>();
        var withoutRoot = Substitute.For<IEmailDeliveryRepository>();
        var acme = EmailTemplate.Create(Acme, TemplateKind.PasswordReset, "Acme", "{{Link}}", null);

        await Handler(withRoot, Templates(acme, EmailTemplate.Create(Root, TemplateKind.PasswordReset, "Root", "{{Link}}", null)))
            .Handle(Message("dana@example.com"), CancellationToken.None);
        await Handler(withoutRoot, Templates(acme)).Handle(Message("dana@example.com"), CancellationToken.None);

        withRoot.Received(1).Add(Arg.Is<EmailDelivery>(delivery => delivery.Subject == "Root"));
        withoutRoot.Received(1).Add(Arg.Is<EmailDelivery>(delivery => delivery.Subject == "Reset your Lumini password"));
    }

    [Fact]
    public async Task SendPasswordResetEmail_InvalidRecipient_RecordsNothingAndReadsNoTemplate()
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();
        var templates = Templates();

        await Handler(deliveries, templates).Handle(Message("not an address"), CancellationToken.None);

        deliveries.DidNotReceive().Add(Arg.Any<EmailDelivery>());
        await templates.DidNotReceive().ListForAsync(
            Arg.Any<TemplateKind>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendPasswordResetEmail_Link_PointsAtTheResetPageWithTheTokenInTheFragment()
    {
        var deliveries = Substitute.For<IEmailDeliveryRepository>();
        var stored = EmailTemplate.Create(Root, TemplateKind.PasswordReset, "Hi", "{{Link}}", null);

        await Handler(deliveries, Templates(stored)).Handle(Message("dana@example.com"), CancellationToken.None);

        deliveries.Received(1).Add(Arg.Is<EmailDelivery>(delivery =>
            delivery.TextBody == "https://lumini.example/reset-password#raw-token"));
    }
}
