using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// Where each Access entity sits in the tree, for the gate. The gate refuses on an empty
// answer without saying why, so "unknown" must come back empty and never as an error.
public class TargetOrganizationsTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid RoleId = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid ApplicationId = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");

    private static TargetOrganizations Targets()
    {
        var db = Substitute.For<IReadDb>();
        db.Roles.Returns(new[] { new RoleReadModel { Id = RoleId, OrganizationId = Acme, Name = "Auditor" } }.AsQueryable());
        db.Applications.Returns(new[] { new ApplicationReadModel { Id = ApplicationId, OrganizationId = Globex, Name = "Platform" } }.AsQueryable());
        db.UserMemberships.Returns(new[]
        {
            new UserMembershipReadModel { UserId = DanaId, ApplicationId = ApplicationId, OrganizationId = Acme },
            new UserMembershipReadModel { UserId = DanaId, ApplicationId = BillingApp, OrganizationId = Globex }
        }.AsQueryable());

        return new TargetOrganizations(db);
    }

    private static Task<IReadOnlyCollection<Guid>> Resolve(EntityType entityType, Guid targetId) =>
        Targets().ResolveAsync((int)entityType, targetId, TestContext.Current.CancellationToken);

    [Fact]
    public async Task ResolveAsync_ForAnOrganization_IsTheOrganizationItself()
    {
        (await Resolve(EntityType.Organization, Acme)).ShouldBe([Acme]);
    }

    [Fact]
    public async Task ResolveAsync_ForARole_IsTheRolesOrganization()
    {
        (await Resolve(EntityType.Role, RoleId)).ShouldBe([Acme]);
    }

    [Fact]
    public async Task ResolveAsync_ForAnApplication_IsTheApplicationsOrganization()
    {
        (await Resolve(EntityType.Application, ApplicationId)).ShouldBe([Globex]);
    }

    [Fact]
    public async Task ResolveAsync_ForAUser_IsEveryMembershipsOrganizationInEveryApplication()
    {
        // That is what lets an administrator here manage somebody who is a member elsewhere too.
        (await Resolve(EntityType.User, DanaId)).ShouldBe([Acme, Globex], ignoreOrder: true);
    }

    [Theory]
    [InlineData(EntityType.Role)]
    [InlineData(EntityType.Application)]
    [InlineData(EntityType.User)]
    public async Task ResolveAsync_ForAnUnknownRoleApplicationOrUser_IsEmpty(EntityType entityType)
    {
        (await Resolve(entityType, Unknown)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ResolveAsync_ForAnUnknownOrganization_IsTheIdUnchecked()
    {
        // Refused further on, because its ancestry is empty - not here.
        (await Resolve(EntityType.Organization, Unknown)).ShouldBe([Unknown]);
    }
}
