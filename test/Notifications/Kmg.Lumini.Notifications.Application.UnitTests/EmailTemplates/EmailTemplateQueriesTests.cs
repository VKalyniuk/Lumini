using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.Notifications.Application.Database;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Application.EmailTemplates.ReadModels;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

namespace Kmg.Lumini.Notifications.Application.UnitTests.EmailTemplates;

// The pages show what the caller's active organization sends: the override nearest to it on its
// path to the root, or the default (spec 027).
public class EmailTemplateQueriesTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly Guid Root = EmailTemplateResolution.PlatformRootId;
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static EmailTemplateReadModel Row(Guid organization, string subject, TemplateKind kind = TemplateKind.Invitation) => new()
    {
        Id = Guid.Parse($"{(int)kind:x8}{organization.ToString("N")[8..]}"),
        OrganizationId = organization,
        Kind = kind,
        Subject = subject,
        TextBody = "{{Link}}",
        HtmlBody = null,
    };

    private static IReadDb Db(params EmailTemplateReadModel[] rows)
    {
        var db = Substitute.For<IReadDb>();
        db.EmailTemplates.Returns(rows.AsQueryable());
        return db;
    }

    // Standing in Acme Netherlands, under Acme, under the root.
    private static ICallerContext StandingInAcmeNetherlands()
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(AcmeNetherlands);
        return context;
    }

    private static IOrganizationAncestry Ancestry()
    {
        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme, Root]);
        return ancestry;
    }

    private static GetAll List(params EmailTemplateReadModel[] rows) => new(Db(rows), StandingInAcmeNetherlands(), Ancestry());

    private static Get One(params EmailTemplateReadModel[] rows) => new(Db(rows), StandingInAcmeNetherlands(), Ancestry());

    [Fact]
    public async Task GetEmailTemplates_OverrideHere_IsOverridden()
    {
        var list = await List(Row(AcmeNetherlands, "Here"), Row(Acme, "Acme")).Handle(new GetEmailTemplatesQuery(), Token);

        list[0].ShouldBe(new EmailTemplateSummaryDto(
            EmailTemplateKind.Invitation, "Invitation", EmailTemplateSource.Overridden, AcmeNetherlands));
    }

    [Fact]
    public async Task GetEmailTemplates_OverrideOnAnAncestor_IsInheritedFromIt()
    {
        // Acme is nearer than the root, so Acme Netherlands inherits Acme's.
        var list = await List(Row(Root, "Root"), Row(Acme, "Acme")).Handle(new GetEmailTemplatesQuery(), Token);

        list[0].ShouldBe(new EmailTemplateSummaryDto(
            EmailTemplateKind.Invitation, "Invitation", EmailTemplateSource.Inherited, Acme));
    }

    [Fact]
    public async Task GetEmailTemplates_NoOverrideOnThePath_IsDefault()
    {
        var globex = new Guid("0b000000-0000-0000-0000-000000000001");

        var list = await List(Row(globex, "Globex")).Handle(new GetEmailTemplatesQuery(), Token);

        list.ShouldBe(
        [
            new EmailTemplateSummaryDto(EmailTemplateKind.Invitation, "Invitation", EmailTemplateSource.Default, null),
            new EmailTemplateSummaryDto(EmailTemplateKind.PasswordReset, "Password reset", EmailTemplateSource.Default, null),
        ]);
    }

    [Fact]
    public async Task GetEmailTemplate_NotStored_ReturnsTheDefault()
    {
        var template = await One(Row(AcmeNetherlands, "Here"))
            .Handle(new GetEmailTemplateQuery { Kind = EmailTemplateKind.PasswordReset }, Token);

        var fallback = EmailTemplateDefaults.For(TemplateKind.PasswordReset);
        template.ShouldNotBeNull();
        template.Kind.ShouldBe(EmailTemplateKind.PasswordReset);
        template.Name.ShouldBe("Password reset");
        template.Subject.ShouldBe(fallback.Subject);
        template.TextBody.ShouldBe(fallback.TextBody);
        template.HtmlBody.ShouldBe(fallback.HtmlBody);
        template.Source.ShouldBe(EmailTemplateSource.Default);
        template.SourceOrganizationId.ShouldBeNull();
    }

    [Fact]
    public async Task GetEmailTemplate_Stored_ReturnsTheStoredText()
    {
        var template = await One(Row(Acme, "Acme"), Row(AcmeNetherlands, "Here"))
            .Handle(new GetEmailTemplateQuery { Kind = EmailTemplateKind.Invitation }, Token);

        template.ShouldNotBeNull();
        template.Subject.ShouldBe("Here");
        template.TextBody.ShouldBe("{{Link}}");
        template.HtmlBody.ShouldBeNull();
        template.Source.ShouldBe(EmailTemplateSource.Overridden);
    }

    [Fact]
    public async Task GetEmailTemplate_InheritedOverride_ReturnsItsTextAndSource()
    {
        var template = await One(Row(Root, "Root"), Row(Acme, "Acme"))
            .Handle(new GetEmailTemplateQuery { Kind = EmailTemplateKind.Invitation }, Token);

        template.ShouldNotBeNull();
        template.Subject.ShouldBe("Acme");
        template.Source.ShouldBe(EmailTemplateSource.Inherited);
        template.SourceOrganizationId.ShouldBe(Acme);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public async Task GetEmailTemplate_UndefinedKind_ReturnsNull(int kind)
    {
        var template = await One().Handle(new GetEmailTemplateQuery { Kind = (EmailTemplateKind)kind }, Token);

        template.ShouldBeNull();
    }

    [Theory]
    [InlineData(EmailTemplateKind.Invitation)]
    [InlineData(EmailTemplateKind.PasswordReset)]
    public async Task GetEmailTemplate_Any_ListsThePlaceholders(EmailTemplateKind kind)
    {
        var template = await One(Row(AcmeNetherlands, "Here")).Handle(new GetEmailTemplateQuery { Kind = kind }, Token);

        template.ShouldNotBeNull().Placeholders.ShouldBe(["FirstName", "Email", "Link", "ExpiresAt"]);
    }

    [Fact]
    public void KindNames_EveryKind_HasADisplayName()
    {
        foreach (var kind in Enum.GetValues<TemplateKind>())
        {
            TemplateKinds.NameOf(kind).ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void PlatformRootLiteral_EqualsPlatformRoot()
    {
        // The Domain names the root by a literal of its own; a Domain does not reference an Sdk.
        EmailTemplateResolution.PlatformRootId.ShouldBe(BuildingBlocks.Sdk.Authorization.PlatformRoot.OrganizationId);
    }
}
