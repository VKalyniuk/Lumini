using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.ActiveOrganizations;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.ActiveOrganizations;

// The switch the BFF sends before it moves its session. Anything outside reach is answered as
// not-found, like an organization that does not exist, so the answer never confirms that a
// branch the caller cannot reach is there.
public class SetActiveOrganizationTests
{
    // Platform -> Acme -> Acme NL; Platform -> Globex.
    private static readonly Guid Platform = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");

    private static readonly DomainApplication PlatformApp =
        DomainApplication.Create(new OrganizationId(Platform), ApplicationType.Platform, "Platform", null);

    private static readonly DomainApplication ElsewhereApp =
        DomainApplication.Create(new OrganizationId(Platform), ApplicationType.Platform, "Elsewhere", null);

    private static readonly DateTimeOffset Monday = new(2026, 9, 21, 9, 0, 0, TimeSpan.Zero);

    private static User Dana(bool member = true)
    {
        // Not a member of the Platform means a member of some other application only: a user
        // is always a member of something.
        var user = User.Register(
            member ? PlatformApp : ElsewhereApp,
            new OrganizationId(Acme),
            [new OrganizationId(Acme), new OrganizationId(Platform)],
            "Dana", null,
            "dana@example.com",
            UserIdentity.LocalIssuer,
            "dana",
            Monday);

        return user;
    }

    private static SetActiveOrganization Handler(User user, Guid? applicationId)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(UserIdentity.LocalIssuer, "dana", applicationId));

        var db = Substitute.For<IReadDb>();
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = user.Id.Value, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Platform, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Acme, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = AcmeNetherlands, Depth = 2 },
            new OrganizationClosureReadModel { AncestorId = Globex, DescendantId = Globex, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Globex, Depth = 1 }
        }.AsQueryable());

        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        return new SetActiveOrganization(identity, new CallerCredential(identity, db), users, db);
    }

    private static Task Switch(SetActiveOrganization handler, Guid organization) =>
        handler.Handle(new SetActiveOrganizationCommand { OrganizationId = organization }, CancellationToken.None);

    [Fact]
    public async Task SetActiveOrganization_WithinReach_RemembersIt()
    {
        var dana = Dana();

        await Switch(Handler(dana, PlatformApp.Id.Value), AcmeNetherlands);

        var remembered = dana.LastActiveOrganizations.ShouldHaveSingleItem();
        remembered.ApplicationId.ShouldBe(PlatformApp.Id);
        remembered.OrganizationId.Value.ShouldBe(AcmeNetherlands);
    }

    [Fact]
    public async Task SetActiveOrganization_OutsideReach_ThrowsNotFound()
    {
        var dana = Dana();

        await Should.ThrowAsync<NotFoundException>(() => Switch(Handler(dana, PlatformApp.Id.Value), Globex));
        await Should.ThrowAsync<NotFoundException>(() => Switch(Handler(dana, PlatformApp.Id.Value), Platform));

        dana.LastActiveOrganizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task SetActiveOrganization_ForAnUnknownOrganization_ThrowsNotFound()
    {
        var dana = Dana();

        await Should.ThrowAsync<NotFoundException>(
            () => Switch(Handler(dana, PlatformApp.Id.Value), new Guid("44444444-4444-4444-4444-444444444444")));
    }

    [Fact]
    public async Task SetActiveOrganization_WhenCallerHasNoApplication_ThrowsForbidden()
    {
        await Should.ThrowAsync<ForbiddenException>(() => Switch(Handler(Dana(), applicationId: null), Acme));
    }

    [Fact]
    public async Task SetActiveOrganization_WhenCallerHasNoMembership_ThrowsNotFound()
    {
        // Entered the application, a member of nothing in it: nothing is within reach.
        var dana = Dana(member: false);

        await Should.ThrowAsync<NotFoundException>(() => Switch(Handler(dana, PlatformApp.Id.Value), Acme));
    }
}
