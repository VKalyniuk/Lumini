using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Customer.Application.Authorization;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;

namespace Kmg.Lumini.Customer.Application.UnitTests.Authorization;

// The organization a subscription belongs to lives in Access, so Customer cannot check it
// exists. The gate does it instead: an organization's ancestry is what reach is compared
// against, and one that does not exist - never did, or was deleted since - has none.
public class CustomerGateTests
{
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");
    private static readonly Guid Deleted = new("0d000000-0000-0000-0000-0000000000de");

    private static readonly Guid GoldId = new("51000000-0000-0000-0000-000000000001");
    private static readonly Guid OrphanId = new("51000000-0000-0000-0000-000000000002");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IReadDb Db()
    {
        var db = Substitute.For<IReadDb>();
        db.Subscriptions.Returns(new[]
        {
            new SubscriptionReadModel { Id = GoldId, OrganizationId = AcmeNetherlands, Name = "Gold" },
            new SubscriptionReadModel { Id = OrphanId, OrganizationId = Deleted, Name = "Orphan" }
        }.AsQueryable());
        return db;
    }

    // An administrator with Subscription / Write at Acme, standing in Acme.
    private static RequestAuthorizer Authorizer()
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(Acme);
        context.PermissionsAsync(Arg.Any<CancellationToken>()).Returns(
            EffectivePermissions.From(Acme, [((int)EntityType.Subscription, DomainAccessType.Write)]));

        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Guid>());
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme, Root]);
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme, Root]);
        ancestry.AncestryOfAsync(Globex, Arg.Any<CancellationToken>()).Returns([Globex, Root]);

        return new RequestAuthorizer(Substitute.For<ICallerIdentity>(), context, ancestry, new TargetOrganizations(Db()));
    }

    [Fact]
    public async Task TargetOrganizations_ForASubscription_ResolvesItsOrganization()
    {
        var organizations = await new TargetOrganizations(Db())
            .ResolveAsync((int)EntityType.Subscription, GoldId, Token);

        organizations.ShouldBe([AcmeNetherlands]);
    }

    [Fact]
    public async Task TargetOrganizations_ForAnUnknownSubscription_ResolvesNone()
    {
        var organizations = await new TargetOrganizations(Db())
            .ResolveAsync((int)EntityType.Subscription, Unknown, Token);

        organizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task TargetOrganizations_ForAnotherEntityType_ResolvesNone()
    {
        // A subscription's id asked about as a role resolves to nothing, rather than to the
        // subscription's organization.
        var organizations = await new TargetOrganizations(Db())
            .ResolveAsync((int)EntityType.Role, GoldId, Token);

        organizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task Authorize_CreateInAnOrganizationWithinReach_IsAllowed()
    {
        // The control for the refusals below: the same caller, a reachable organization.
        await Authorizer().AuthorizeAsync(
            new CreateSubscriptionCommand { OrganizationId = AcmeNetherlands, Name = "Gold" }, Token);
    }

    [Fact]
    public async Task Authorize_CreateInAnOrganizationWithNoAncestry_IsForbidden()
    {
        await Should.ThrowAsync<ForbiddenException>(() => Authorizer().AuthorizeAsync(
            new CreateSubscriptionCommand { OrganizationId = Unknown, Name = "Gold" }, Token));
    }

    [Fact]
    public async Task Authorize_CreateInAnOrganizationOutsideReach_IsForbidden()
    {
        await Should.ThrowAsync<ForbiddenException>(() => Authorizer().AuthorizeAsync(
            new CreateSubscriptionCommand { OrganizationId = Globex, Name = "Gold" }, Token));
    }

    [Fact]
    public async Task Authorize_UpdateOfASubscriptionWhoseOrganizationWasDeleted_IsForbidden()
    {
        // Access cannot see subscriptions, so deleting the organization leaves this one behind.
        // Its ancestry is gone with it, and nobody reaches it any more.
        await Should.ThrowAsync<ForbiddenException>(() => Authorizer().AuthorizeAsync(
            new UpdateSubscriptionCommand { Id = OrphanId, Name = "Renamed" }, Token));
    }
}
