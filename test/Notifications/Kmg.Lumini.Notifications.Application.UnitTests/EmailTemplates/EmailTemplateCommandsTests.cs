using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

namespace Kmg.Lumini.Notifications.Application.UnitTests.EmailTemplates;

// Saving stores the active organization's override, or changes it; an ancestor's is never touched.
// Removing it reveals the next one up. Nothing is staged for a template that could send a broken
// email, or for a kind that does not exist (specs 026, 027).
public class EmailTemplateCommandsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static ICallerContext StandingIn(Guid organization)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(organization);
        return context;
    }

    private static IEmailTemplateRepository Holding(params EmailTemplate[] stored)
    {
        var templates = Substitute.For<IEmailTemplateRepository>();
        foreach (var template in stored)
        {
            templates.GetAsync(template.OrganizationId, template.Kind, Arg.Any<CancellationToken>()).Returns(template);
        }

        return templates;
    }

    private static EmailTemplate Stored(Guid organization) =>
        EmailTemplate.Create(organization, TemplateKind.Invitation, "Old subject", "Old {{Link}}", null);

    private static UpdateEmailTemplateCommand Command(
        EmailTemplateKind kind = EmailTemplateKind.Invitation,
        string textBody = "New {{Link}}") =>
        new() { Kind = kind, Subject = "New subject", TextBody = textBody, HtmlBody = "<a href=\"{{Link}}\">Go</a>" };

    [Fact]
    public async Task UpdateEmailTemplate_NoOverrideHere_AddsOneAtTheActiveOrganization()
    {
        var templates = Holding();

        await new Update(templates, StandingIn(AcmeNetherlands)).Handle(Command(), Token);

        await templates.Received(1).AddAsync(
            Arg.Is<EmailTemplate>(template =>
                template.OrganizationId == AcmeNetherlands
                && template.Kind == TemplateKind.Invitation
                && template.Subject == "New subject"
                && template.TextBody == "New {{Link}}"
                && template.HtmlBody == "<a href=\"{{Link}}\">Go</a>"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateEmailTemplate_OverrideHere_ChangesIt()
    {
        var here = Stored(AcmeNetherlands);
        var templates = Holding(here);

        await new Update(templates, StandingIn(AcmeNetherlands)).Handle(Command(), Token);

        here.Subject.ShouldBe("New subject");
        here.TextBody.ShouldBe("New {{Link}}");
        await templates.DidNotReceive().AddAsync(Arg.Any<EmailTemplate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateEmailTemplate_OnlyAnAncestorOverrides_AddsOneHereAndLeavesTheAncestorsAlone()
    {
        var acme = Stored(Acme);
        var templates = Holding(acme);

        await new Update(templates, StandingIn(AcmeNetherlands)).Handle(Command(), Token);

        acme.Subject.ShouldBe("Old subject");
        await templates.Received(1).AddAsync(
            Arg.Is<EmailTemplate>(template => template.OrganizationId == AcmeNetherlands),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateEmailTemplate_InvalidTemplate_ThrowsAndStagesNothing()
    {
        var here = Stored(AcmeNetherlands);
        var templates = Holding(here);
        var fresh = Holding();

        await Should.ThrowAsync<ArgumentException>(() =>
            new Update(templates, StandingIn(AcmeNetherlands)).Handle(Command(textBody: "no link"), Token));
        await Should.ThrowAsync<ArgumentException>(() =>
            new Update(fresh, StandingIn(AcmeNetherlands)).Handle(Command(EmailTemplateKind.PasswordReset, "no link"), Token));

        here.TextBody.ShouldBe("Old {{Link}}");
        await fresh.DidNotReceive().AddAsync(Arg.Any<EmailTemplate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateEmailTemplate_UndefinedKind_ThrowsNotFound()
    {
        var templates = Holding();

        await Should.ThrowAsync<NotFoundException>(() =>
            new Update(templates, StandingIn(Acme)).Handle(Command((EmailTemplateKind)0), Token));

        await templates.DidNotReceive().AddAsync(Arg.Any<EmailTemplate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveEmailTemplateOverride_OverrideHere_RemovesOnlyIt()
    {
        var here = Stored(AcmeNetherlands);
        var templates = Holding(here, Stored(Acme));

        await new RemoveOverride(templates, StandingIn(AcmeNetherlands))
            .Handle(new RemoveEmailTemplateOverrideCommand { Kind = EmailTemplateKind.Invitation }, Token);

        templates.Received(1).Remove(here);
        templates.Received(1).Remove(Arg.Any<EmailTemplate>());
    }

    [Fact]
    public async Task RemoveEmailTemplateOverride_NoOverrideHere_DoesNothing()
    {
        var templates = Holding(Stored(Acme));

        await new RemoveOverride(templates, StandingIn(AcmeNetherlands))
            .Handle(new RemoveEmailTemplateOverrideCommand { Kind = EmailTemplateKind.Invitation }, Token);

        templates.DidNotReceive().Remove(Arg.Any<EmailTemplate>());
    }

    [Fact]
    public async Task RemoveEmailTemplateOverride_UndefinedKind_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => new RemoveOverride(Holding(), StandingIn(Acme))
            .Handle(new RemoveEmailTemplateOverrideCommand { Kind = (EmailTemplateKind)42 }, Token));
    }
}
