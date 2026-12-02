using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Notifications.Application.Authorization;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;

namespace Kmg.Lumini.Notifications.Application.UnitTests.Authorization;

// Template requests act in the caller's active organization (spec 027), so the ordinary reach rule
// applies: the right counts there when the caller's membership is on the active organization's
// path. An administrator at Acme manages Acme and below, never Platform above.
public class NotificationsGateTests
{
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Root = PlatformRoot.OrganizationId;
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IReadOnlyList<Guid> AncestryOf(Guid organization) =>
        organization == Root ? [Root]
        : organization == Acme ? [Acme, Root]
        : organization == AcmeNetherlands ? [AcmeNetherlands, Acme, Root]
        : [];

    // A caller with the given membership, standing in the given organization, holding one role
    // with EmailTemplate at the given level, defined at their membership.
    private static RequestAuthorizer Authorizer(Guid membership, Guid active, DomainAccessType access)
    {
        var user = new UserContext(
            DanaId,
            PlatformApp,
            membership,
            [new Grant((int)EntityType.EmailTemplate, access, membership)]);

        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        context.PermissionsAsync(Arg.Any<CancellationToken>()).Returns(user.Permissions(AncestryOf(active)));

        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => AncestryOf(call.Arg<Guid>()));

        return new RequestAuthorizer(Substitute.For<ICallerIdentity>(), context, ancestry, new TargetOrganizations());
    }

    private static UpdateEmailTemplateCommand Update() =>
        new() { Kind = EmailTemplateKind.Invitation, Subject = "Hi", TextBody = "{{Link}}" };

    [Fact]
    public async Task RequestAuthorizer_WriteWithMembershipAboveTheActiveOrganization_Allows()
    {
        // A member of Acme standing in Acme, and in Acme Netherlands below it.
        await Authorizer(Acme, Acme, DomainAccessType.Write).AuthorizeAsync(Update(), Token);
        await Authorizer(Acme, AcmeNetherlands, DomainAccessType.Write).AuthorizeAsync(Update(), Token);
        await Authorizer(Acme, AcmeNetherlands, DomainAccessType.Write)
            .AuthorizeAsync(new RemoveEmailTemplateOverrideCommand { Kind = EmailTemplateKind.Invitation }, Token);
    }

    [Fact]
    public async Task RequestAuthorizer_WriteWithMembershipBelowTheActiveOrganization_Refuses()
    {
        // The switcher never offers an organization above the membership; were the caller to stand
        // there anyway, the right would not reach it.
        var authorizer = Authorizer(Acme, Root, DomainAccessType.Write);

        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(Update(), Token));
        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(new GetEmailTemplatesQuery(), Token));
    }

    [Fact]
    public async Task RequestAuthorizer_ReadOnly_RefusesAnUpdate()
    {
        var authorizer = Authorizer(Acme, Acme, DomainAccessType.Read);

        await authorizer.AuthorizeAsync(new GetEmailTemplateQuery { Kind = EmailTemplateKind.Invitation }, Token);
        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(Update(), Token));
    }
}
