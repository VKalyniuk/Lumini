using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// What is cached is what this reads. Every rule the old per-request resolution kept - only the
// application the request is for, only grants the catalog knows - has to hold here, because
// from now on a wrong answer is kept for an hour rather than for one request.
public class UserContextSourceTests
{
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditorId = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid OperatorId = new("0e000000-0000-0000-0000-000000000002");

    private static IReadDb Db(params UserMembershipReadModel[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { new UserReadModel { Id = DanaId, FirstName = "Dana" } }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns(memberships.AsQueryable());

        // An Auditor role on Dana's Platform membership granting User Read, plus a grant for an
        // entity type this build does not know; an Operator role on Billing granting Role Write.
        db.UserRoles.Returns(new[]
        {
            new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = AuditorId },
            new UserRoleReadModel { UserId = DanaId, ApplicationId = BillingApp, RoleId = OperatorId }
        }.AsQueryable());
        db.RoleAccesses.Returns(new[]
        {
            new RoleAccessReadModel { RoleId = AuditorId, EntityTypeAccessId = 2, Access = SdkAccessType.Read },
            new RoleAccessReadModel { RoleId = AuditorId, EntityTypeAccessId = 9999, Access = SdkAccessType.Write },
            new RoleAccessReadModel { RoleId = OperatorId, EntityTypeAccessId = 4, Access = SdkAccessType.Write }
        }.AsQueryable());
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" },
            new RoleReadModel { Id = OperatorId, OrganizationId = Globex, Name = "Operator" }
        }.AsQueryable());

        return db;
    }

    private static UserMembershipReadModel Member(Guid organization, Guid application) =>
        new() { UserId = DanaId, ApplicationId = application, OrganizationId = organization };

    private static Task<UserContext?> Load(IReadDb db, Guid? application = null, string subject = "dana") =>
        new UserContextSource(db).LoadAsync(
            application ?? PlatformApp, UserIdentity.LocalIssuer, subject, TestContext.Current.CancellationToken);

    [Fact]
    public async Task LoadAsync_WithAKnownIdentityAndMembership_ReturnsTheMembershipAndTheApplicationsGrants()
    {
        var context = (await Load(Db(Member(Acme, PlatformApp)))).ShouldNotBeNull();

        context.UserId.ShouldBe(DanaId);
        context.ApplicationId.ShouldBe(PlatformApp);
        context.MembershipOrganizationId.ShouldBe(Acme);
        context.Grants.ShouldBe([new Grant(2, AccessType.Read, Acme)]);
    }

    [Fact]
    public async Task LoadAsync_WithRolesOnTwoApplications_ReturnsOnlyTheRequestsApplication()
    {
        var db = Db(Member(Acme, PlatformApp), Member(Globex, BillingApp));

        var inBilling = (await Load(db, BillingApp)).ShouldNotBeNull();

        inBilling.MembershipOrganizationId.ShouldBe(Globex);
        inBilling.Grants.ShouldBe([new Grant(4, AccessType.Write, Globex)]);
    }

    [Fact]
    public async Task LoadAsync_WithRoles_CarriesEachGrantsRoleOrganization()
    {
        // Every role is kept, wherever it was defined, each grant saying where: which of them
        // count is decided per request from where the caller stands, not here.
        var db = Db(Member(Acme, PlatformApp));
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = AuditorId, OrganizationId = Globex, Name = "Auditor" }
        }.AsQueryable());

        var context = (await Load(db)).ShouldNotBeNull();

        context.Grants.ShouldAllBe(grant => grant.RoleOrganizationId == Globex);
        context.Grants.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task LoadAsync_WithAGrantForAnUnknownEntityType_DropsIt()
    {
        // It cannot be checked, so it cannot be honoured - and EffectivePermissions no longer
        // knows the catalog, so nothing downstream would drop it.
        var context = (await Load(Db(Member(Acme, PlatformApp)))).ShouldNotBeNull();

        context.Grants.ShouldNotContain(grant => grant.EntityTypeId == 9999);
    }

    [Fact]
    public async Task LoadAsync_WithNoMembershipInTheApplication_ReturnsNoMembershipAndNoGrants()
    {
        var context = (await Load(Db(Member(Globex, BillingApp)))).ShouldNotBeNull();

        context.UserId.ShouldBe(DanaId);
        context.MembershipOrganizationId.ShouldBeNull();
        context.Grants.ShouldBeEmpty();
        context.Permissions([Globex]).ShouldBeSameAs(EffectivePermissions.None);
    }

    [Fact]
    public async Task LoadAsync_WithAnUnknownIdentity_ReturnsNull()
    {
        (await Load(Db(Member(Acme, PlatformApp)), subject: "nobody")).ShouldBeNull();
    }
}
