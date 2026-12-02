using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Application.UnitTests.EmailTemplates;

// An organization that no longer exists overrides nothing; its rows would only ever be dead weight.
public class RemoveEmailTemplatesOfDeletedOrganizationTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task RemoveEmailTemplatesOfDeletedOrganization_RemovesItsOverridesOnly()
    {
        var invitation = EmailTemplate.Create(Acme, TemplateKind.Invitation, "Hi", "{{Link}}", null);
        var reset = EmailTemplate.Create(Acme, TemplateKind.PasswordReset, "Reset", "{{Link}}", null);
        var templates = Substitute.For<IEmailTemplateRepository>();
        templates.ListByOrganizationAsync(Acme, Arg.Any<CancellationToken>()).Returns([invitation, reset]);

        await new RemoveEmailTemplatesOfDeletedOrganization(templates)
            .Handle(new OrganizationDeletedMessage(Acme), TestContext.Current.CancellationToken);

        templates.Received(1).Remove(invitation);
        templates.Received(1).Remove(reset);
        templates.Received(2).Remove(Arg.Any<EmailTemplate>());
        await templates.Received(1).ListByOrganizationAsync(Acme, Arg.Any<CancellationToken>());
    }
}
