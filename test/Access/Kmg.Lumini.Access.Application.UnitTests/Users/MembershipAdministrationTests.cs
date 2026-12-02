using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// An administrator gives a user reach. Three things keep that honest: nobody hands a user
// reach into a branch they cannot see themselves, a membership stays inside the application's
// own part of the tree, and a user is a member of at most one organization per application.
// The application itself need only exist.
public class MembershipAdministrationTests
{
    private readonly MembershipAdministrationFixture fixture = new();

    private Task Add(Guid applicationId, Guid organizationId, Guid? userId = null) =>
        fixture.AddHandler().Handle(
            new AddUserMembershipCommand
            {
                UserId = userId ?? fixture.Dana.Id.Value,
                ApplicationId = applicationId,
                OrganizationId = organizationId
            },
            CancellationToken.None);

    [Fact]
    public async Task AddUserMembership_ForAnUnknownApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Add(new Guid("44444444-4444-4444-4444-444444444444"), fixture.AcmeNetherlands.Id.Value));
    }

    [Fact]
    public async Task AddUserMembership_ForAnApplicationTheCallerCannotSee_Succeeds()
    {
        // Billing lives in the root, which this administrator cannot see. Requiring it to be
        // visible would leave only root administrators able to add memberships there.
        await Add(fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value);

        fixture.Dana.Memberships.ShouldContain(membership => membership.OrganizationId == fixture.AcmeNetherlands.Id);
    }

    [Fact]
    public async Task AddMembership_ForAnOrganizationOutsideTheCallersReach_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Add(fixture.BillingApp.Id.Value, fixture.Globex.Id.Value));

        fixture.Dana.Memberships.ShouldNotContain(membership => membership.OrganizationId == fixture.Globex.Id);
    }

    [Fact]
    public async Task AddUserMembership_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule()
    {
        // The Globex application is installed in Globex; Acme NL is visible, but not below it.
        await Should.ThrowAsync<BusinessRuleException>(() => Add(fixture.GlobexApp.Id.Value, fixture.AcmeNetherlands.Id.Value));
    }

    [Fact]
    public async Task AddUserMembership_ForAnUnknownUser_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Add(fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value, Guid.NewGuid()));
    }

    [Fact]
    public async Task AddUserMembership_WhenValid_StampsJoinedAtFromTheClock()
    {
        await Add(fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value);

        fixture.Dana.Memberships.Single(membership => membership.OrganizationId == fixture.AcmeNetherlands.Id)
            .JoinedAt.ShouldBe(MembershipAdministrationFixture.Now);
    }

    // Dana is a member of the Globex application in Globex, beyond this administrator's
    // reach. The refusal says she is a member, and not where.
    [Fact]
    public async Task AddMembership_WhenTheExistingMembershipIsOutsideTheCallersReach_ThrowsBusinessRuleWithoutNamingIt()
    {
        fixture.Dana.AddMembership(
            fixture.GlobexApp, fixture.Globex.Id, MembershipAdministrationFixture.Path(fixture.Globex), MembershipAdministrationFixture.Now);

        var thrown = await Should.ThrowAsync<BusinessRuleException>(
            () => Add(fixture.GlobexApp.Id.Value, fixture.AcmeNetherlands.Id.Value));

        thrown.Message.ShouldBe("The user is already a member of this application.");
        thrown.Message.ShouldNotContain("Globex");
    }

    // Reach is checked before the duplicate: an organization the caller cannot reach is
    // not-found whatever else is true of the request.
    [Fact]
    public async Task AddMembership_OutsideTheCallersReachForAnExistingMember_ThrowsNotFoundNotBusinessRule()
    {
        await Should.ThrowAsync<NotFoundException>(() => Add(fixture.PlatformApp.Id.Value, fixture.Globex.Id.Value));
    }

    [Fact]
    public async Task AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRuleAndStagesNothing()
    {
        var thrown = await Should.ThrowAsync<BusinessRuleException>(
            () => Add(fixture.PlatformApp.Id.Value, fixture.AcmeNetherlands.Id.Value));

        thrown.Message.ShouldBe("The user is already a member of this application.");
        fixture.Dana.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.Acme.Id);
    }

    private IReadDb MembershipsOfDana(params (Guid ApplicationId, Guid OrganizationId)[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.UserMemberships.Returns(memberships.Select(membership => new UserMembershipReadModel
        {
            UserId = fixture.Dana.Id.Value,
            ApplicationId = membership.ApplicationId,
            OrganizationId = membership.OrganizationId
        }).AsQueryable());
        db.Organizations.Returns(new[] { fixture.Platform, fixture.Acme, fixture.AcmeNetherlands, fixture.Globex }
            .Select(organization => new OrganizationReadModel
            {
                Id = organization.Id.Value,
                Name = organization.Name,
                Level = organization.Level
            })
            .AsQueryable());
        db.Applications.Returns(new[] { fixture.PlatformApp, fixture.GlobexApp, fixture.BillingApp }
            .Select(application => new ApplicationReadModel
            {
                Id = application.Id.Value,
                OrganizationId = application.OrganizationId.Value,
                Name = application.Name
            })
            .AsQueryable());

        return db;
    }

    private Task<List<Kmg.Lumini.Access.Sdk.Users.UserMembershipDto>> Memberships(IReadDb db) =>
        new GetMemberships(db, fixture.Scope)
            .Handle(new GetUserMembershipsQuery { UserId = fixture.Dana.Id.Value }, CancellationToken.None);

    [Fact]
    public async Task GetUserMemberships_ReturnsEveryApplicationsMemberships()
    {
        var billing = fixture.BillingApp.Id.Value;
        var db = MembershipsOfDana(
            (fixture.PlatformApp.Id.Value, fixture.Acme.Id.Value),
            (billing, fixture.AcmeNetherlands.Id.Value));

        var memberships = await Memberships(db);

        memberships.Count.ShouldBe(2);
        memberships.Single(membership => membership.ApplicationId == billing).OrganizationName.ShouldBe("Acme Netherlands");
        memberships.Single(membership => membership.ApplicationId == fixture.PlatformApp.Id.Value).OrganizationName.ShouldBe("Acme");
    }

    // A page shows the membership by its application's name, not its id.
    [Fact]
    public async Task GetUserMemberships_ReturnsTheApplicationName()
    {
        var db = MembershipsOfDana((fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value));

        var memberships = await Memberships(db);

        memberships.ShouldHaveSingleItem().ApplicationName.ShouldBe("Billing");
    }

    [Fact]
    public async Task GetUserMemberships_OrdersByApplicationName()
    {
        // Listed Platform first, and Platform's id would put it either side: only the name
        // decides.
        var db = MembershipsOfDana(
            (fixture.PlatformApp.Id.Value, fixture.Acme.Id.Value),
            (fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value));

        var memberships = await Memberships(db);

        memberships.Select(membership => membership.ApplicationName).ShouldBe(["Billing", "Platform"]);
    }

    [Fact]
    public async Task GetMemberships_WithAMembershipOutsideTheCallersReach_OmitsIt()
    {
        var db = MembershipsOfDana(
            (fixture.PlatformApp.Id.Value, fixture.Acme.Id.Value),
            (fixture.GlobexApp.Id.Value, fixture.Globex.Id.Value));

        var memberships = await Memberships(db);

        memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.Acme.Id.Value);
    }

    private static readonly Guid Unknown = new("44444444-4444-4444-4444-444444444444");

    private Task Remove(Guid applicationId) =>
        fixture.RemoveHandler().Handle(
            new RemoveUserMembershipCommand
            {
                UserId = fixture.Dana.Id.Value,
                ApplicationId = applicationId
            },
            CancellationToken.None);

    [Fact]
    public async Task RemoveUserMembership_WhenHeldInAVisibleOrganization_RemovesIt()
    {
        await Add(fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value);

        await Remove(fixture.BillingApp.Id.Value);

        fixture.Dana.Memberships.ShouldHaveSingleItem().ApplicationId.ShouldBe(fixture.PlatformApp.Id);
    }

    [Fact]
    public async Task RemoveMembership_ForAnUnknownApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Remove(Unknown));

        fixture.Dana.Memberships.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RemoveMembership_WhenTheMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        fixture.Dana.AddMembership(
            fixture.GlobexApp, fixture.Globex.Id, MembershipAdministrationFixture.Path(fixture.Globex), MembershipAdministrationFixture.Now);

        await Should.ThrowAsync<NotFoundException>(() => Remove(fixture.GlobexApp.Id.Value));

        fixture.Dana.Memberships.Count.ShouldBe(2);
    }

    // Answered like a membership the caller cannot see, so neither answer tells the two apart.
    [Fact]
    public async Task RemoveMembership_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Remove(fixture.BillingApp.Id.Value));

        fixture.Dana.Memberships.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RemoveMembership_ByUserAndApplication_RemovesItAndItsRoles()
    {
        await Add(fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value);
        var auditor = Kmg.Lumini.Access.Domain.Roles.Role.Create(fixture.Acme.Id, "Auditor");
        fixture.Dana.AssignRole(
            fixture.BillingApp.Id, auditor,
            MembershipAdministrationFixture.Path(fixture.Acme), MembershipAdministrationFixture.Path(fixture.AcmeNetherlands));
        fixture.Dana.AssignRole(
            fixture.PlatformApp.Id, auditor,
            MembershipAdministrationFixture.Path(fixture.Acme), MembershipAdministrationFixture.Path(fixture.Acme));

        await Remove(fixture.BillingApp.Id.Value);

        fixture.Dana.Memberships.ShouldHaveSingleItem().ApplicationId.ShouldBe(fixture.PlatformApp.Id);
        fixture.Dana.Roles.ShouldHaveSingleItem().ApplicationId.ShouldBe(fixture.PlatformApp.Id);
    }

    // ---- Move

    private Task Move(User user, Guid applicationId, Guid organizationId, Kmg.Lumini.Access.Application.Authorization.ICallerScope? scope = null) =>
        fixture.MoveHandler(scope).Handle(
            new MoveUserMembershipCommand
            {
                UserId = user.Id.Value,
                ApplicationId = applicationId,
                OrganizationId = organizationId
            },
            CancellationToken.None);

    private Task Move(User user, Kmg.Lumini.Access.Domain.Organizations.Organization target, Kmg.Lumini.Access.Application.Authorization.ICallerScope? scope = null) =>
        Move(user, fixture.PlatformApp.Id.Value, target.Id.Value, scope);

    // Reaches Acme and below, holding User Write but no Role Write.
    private Kmg.Lumini.Access.Application.Authorization.ICallerScope UserWriterOnly()
    {
        var scope = TestDoubles.CallerScopes.Seeing(fixture.Acme.Id.Value, fixture.AcmeNetherlands.Id.Value, fixture.AcmeBelgium.Id.Value);
        scope.PermissionsAsync(Arg.Any<CancellationToken>()).Returns(
            Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions.From(
                fixture.Acme.Id.Value,
                [(Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id, Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType.Write)]));
        return scope;
    }

    [Fact]
    public async Task MoveMembership_WithinTheCallersReach_Moves()
    {
        await Move(fixture.Dana, fixture.AcmeNetherlands);

        fixture.Dana.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeNetherlands.Id);
    }

    [Fact]
    public async Task MoveMembership_WithAHeldRoleOffTheNewLine_RemovesIt()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        var local = fixture.RoleIn(fixture.AcmeNetherlands, "Local clerk");
        fixture.Holds(user, local);

        await Move(user, fixture.AcmeBelgium);

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeBelgium.Id);
        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task MoveMembership_ToAnOrganizationOutsideTheCallersReach_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Move(fixture.Dana, fixture.Globex));

        fixture.Dana.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.Acme.Id);
    }

    [Fact]
    public async Task MoveMembership_WhenTheCurrentMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        var user = fixture.MemberAt(fixture.Platform);

        await Should.ThrowAsync<NotFoundException>(() => Move(user, fixture.AcmeNetherlands));

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.Platform.Id);
    }

    [Fact]
    public async Task MoveMembership_WithoutAMembershipInTheApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Move(fixture.Dana, fixture.BillingApp.Id.Value, fixture.AcmeNetherlands.Id.Value));
    }

    [Fact]
    public async Task MoveMembership_ForAnUnknownApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Move(fixture.Dana, Unknown, fixture.AcmeNetherlands.Id.Value));
    }

    [Fact]
    public async Task MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule()
    {
        // The Globex application lives in Globex; the caller reaches Acme NL, which is not
        // below it.
        var user = fixture.MemberAt(fixture.Acme);
        user.AddMembership(fixture.GlobexApp, fixture.Globex.Id, MembershipAdministrationFixture.Path(fixture.Globex), MembershipAdministrationFixture.Now);
        var scope = TestDoubles.CallerScopes.Seeing(
            fixture.Platform.Id.Value, fixture.Acme.Id.Value, fixture.AcmeNetherlands.Id.Value, fixture.AcmeBelgium.Id.Value, fixture.Globex.Id.Value);

        await Should.ThrowAsync<BusinessRuleException>(
            () => Move(user, fixture.GlobexApp.Id.Value, fixture.AcmeNetherlands.Id.Value, scope));
    }

    [Fact]
    public async Task MoveMembership_KeepingRolesWithoutRoleWrite_ThrowsForbidden()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        fixture.Holds(user, fixture.RoleIn(fixture.Acme, "Auditor"));

        await Should.ThrowAsync<ForbiddenException>(() => Move(user, fixture.AcmeBelgium, UserWriterOnly()));

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeNetherlands.Id);
        user.Roles.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task MoveMembership_KeepingNoRolesWithOnlyUserWrite_Moves()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        fixture.Holds(user, fixture.RoleIn(fixture.AcmeNetherlands, "Local clerk"));

        await Move(user, fixture.AcmeBelgium, UserWriterOnly());

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeBelgium.Id);
        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task MoveMembership_ToTheSameOrganizationWithoutRoleWrite_IsANoOp()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        fixture.Holds(user, fixture.RoleIn(fixture.Acme, "Auditor"));
        user.ClearDomainEvents();

        await Move(user, fixture.AcmeNetherlands, UserWriterOnly());

        user.DomainEvents.ShouldBeEmpty();
        user.Roles.ShouldHaveSingleItem();
    }

    // The root's Chief sits above this caller: moving its holder up would carry it over
    // Acme, where the caller could never have given it.
    [Fact]
    public async Task MoveMembership_UpKeepingARoleAboveTheMover_ThrowsForbidden()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        fixture.Holds(user, fixture.RoleIn(fixture.Platform, "Chief"));

        await Should.ThrowAsync<ForbiddenException>(() => Move(user, fixture.Acme));

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeNetherlands.Id);
    }

    [Fact]
    public async Task MoveMembership_SidewaysKeepingARoleAboveTheMover_ThrowsForbidden()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        fixture.Holds(user, fixture.RoleIn(fixture.Platform, "Chief"));

        await Should.ThrowAsync<ForbiddenException>(() => Move(user, fixture.AcmeBelgium));

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeNetherlands.Id);
    }

    // Down only narrows where the role applies: it already covered the whole target subtree.
    [Fact]
    public async Task MoveMembership_DownKeepingARoleAboveTheMover_KeepsIt()
    {
        var user = fixture.MemberAt(fixture.Acme);
        var chief = fixture.RoleIn(fixture.Platform, "Chief");
        fixture.Holds(user, chief);

        await Move(user, fixture.AcmeNetherlands);

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.AcmeNetherlands.Id);
        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(chief.Id);
    }

    [Fact]
    public async Task MoveMembership_UpKeepingOnlyRolesWithinReach_Moves()
    {
        var user = fixture.MemberAt(fixture.AcmeNetherlands);
        var auditor = fixture.RoleIn(fixture.Acme, "Auditor");
        fixture.Holds(user, auditor);

        await Move(user, fixture.Acme);

        user.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(fixture.Acme.Id);
        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(auditor.Id);
    }

    // Checked in order: outside the application's organization is a business rule, before
    // the right to keep roles is asked about.
    [Fact]
    public async Task MoveMembership_OutsideTheApplicationsOrganizationWithoutRoleWrite_ThrowsBusinessRuleNotForbidden()
    {
        var user = fixture.MemberAt(fixture.Acme);
        user.AddMembership(fixture.GlobexApp, fixture.Globex.Id, MembershipAdministrationFixture.Path(fixture.Globex), MembershipAdministrationFixture.Now);
        // The root's Chief would stay on Acme's line, so the Role Write check would refuse -
        // were it asked before the application's organization is.
        var chief = fixture.RoleIn(fixture.Platform, "Chief");
        user.AssignRole(fixture.GlobexApp.Id, chief,
            MembershipAdministrationFixture.Path(fixture.Platform), MembershipAdministrationFixture.Path(fixture.Globex));
        var scope = TestDoubles.CallerScopes.Seeing(
            fixture.Platform.Id.Value, fixture.Acme.Id.Value, fixture.AcmeNetherlands.Id.Value, fixture.AcmeBelgium.Id.Value, fixture.Globex.Id.Value);
        scope.PermissionsAsync(Arg.Any<CancellationToken>()).Returns(
            Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions.From(
                fixture.Platform.Id.Value,
                [(Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id, Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType.Write)]));

        await Should.ThrowAsync<BusinessRuleException>(
            () => Move(user, fixture.GlobexApp.Id.Value, fixture.Acme.Id.Value, scope));
    }

    // Checked in order: the membership is looked at before the target, so the not-found is
    // the membership's.
    [Fact]
    public async Task MoveMembership_WhenBothCurrentAndTargetAreOutsideReach_ThrowsNotFoundForTheCurrent()
    {
        var user = fixture.MemberAt(fixture.Platform);

        var thrown = await Should.ThrowAsync<NotFoundException>(() => Move(user, fixture.Globex));

        thrown.Message.ShouldContain("has no membership in application");
    }

    [Fact]
    public async Task RemoveMembership_TheLastOne_ThrowsBusinessRule()
    {
        await Should.ThrowAsync<BusinessRuleException>(() => Remove(fixture.PlatformApp.Id.Value));

        fixture.Dana.Memberships.ShouldHaveSingleItem();
    }
}
