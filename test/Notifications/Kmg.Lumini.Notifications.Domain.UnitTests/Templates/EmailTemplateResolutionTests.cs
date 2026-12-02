using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Domain.UnitTests.Templates;

// An email is sent with the override nearest to its recipient's organization on the path to the
// root, and the built-in default when nobody on the path overrides it (spec 027).
public class EmailTemplateResolutionTests
{
    // Platform (root) -> Acme -> Acme Netherlands; Globex is Acme's sibling.
    private static readonly Guid Root = EmailTemplateResolution.PlatformRootId;
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");

    private static readonly IReadOnlyList<Guid> FromAcmeNetherlands = [AcmeNetherlands, Acme, Root];

    private static EmailTemplate Override(Guid organization, string subject, TemplateKind kind = TemplateKind.Invitation) =>
        EmailTemplate.Create(organization, kind, subject, "{{Link}}", null);

    [Fact]
    public void Resolve_OverrideOnTheOrganization_ReturnsIt()
    {
        var here = Override(AcmeNetherlands, "Here");

        EmailTemplateResolution.Resolve(TemplateKind.Invitation, FromAcmeNetherlands, [Override(Acme, "Acme"), here])
            .ShouldBeSameAs(here);
    }

    [Fact]
    public void Resolve_NoOverrideOnTheOrganization_ReturnsTheNearestAncestors()
    {
        var acme = Override(Acme, "Acme");

        EmailTemplateResolution.Resolve(TemplateKind.Invitation, FromAcmeNetherlands, [acme])
            .ShouldBeSameAs(acme);
    }

    [Fact]
    public void Resolve_OverridesOnSeveralAncestors_ReturnsTheNearest()
    {
        var acme = Override(Acme, "Acme");

        EmailTemplateResolution.Resolve(TemplateKind.Invitation, FromAcmeNetherlands, [Override(Root, "Root"), acme])
            .ShouldBeSameAs(acme);
    }

    [Fact]
    public void Resolve_NoOverrideOnThePath_ReturnsTheDefault()
    {
        EmailTemplateResolution.Resolve(TemplateKind.Invitation, FromAcmeNetherlands, [])
            .ShouldBeSameAs(EmailTemplateDefaults.For(TemplateKind.Invitation));
    }

    [Fact]
    public void Resolve_OverrideOfAnotherKind_IsIgnored()
    {
        EmailTemplateResolution.Resolve(
                TemplateKind.Invitation,
                FromAcmeNetherlands,
                [Override(AcmeNetherlands, "Reset", TemplateKind.PasswordReset)])
            .ShouldBeSameAs(EmailTemplateDefaults.For(TemplateKind.Invitation));
    }

    [Fact]
    public void Resolve_OverrideOffThePath_IsIgnored()
    {
        // A sibling's override says nothing about Acme Netherlands' emails.
        EmailTemplateResolution.Resolve(TemplateKind.Invitation, FromAcmeNetherlands, [Override(Globex, "Globex")])
            .ShouldBeSameAs(EmailTemplateDefaults.For(TemplateKind.Invitation));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Resolve_EmptyAncestry_UsesThePlatformRootsOverride(bool missing)
    {
        // A message published before spec 027 carries no path: it stands at the root.
        var root = Override(Root, "Root");

        EmailTemplateResolution.Resolve(TemplateKind.Invitation, missing ? null : [], [Override(Acme, "Acme"), root])
            .ShouldBeSameAs(root);
    }

    [Fact]
    public void Resolve_EmptyAncestryAndNoRootOverride_ReturnsTheDefault()
    {
        EmailTemplateResolution.Resolve(TemplateKind.Invitation, [], [Override(Acme, "Acme")])
            .ShouldBeSameAs(EmailTemplateDefaults.For(TemplateKind.Invitation));
    }
}
