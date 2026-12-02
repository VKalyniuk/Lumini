using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Queries;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;
using Kmg.Lumini.Access.Sdk.Roles.Queries;
using ApplicationsGet = Kmg.Lumini.Access.Application.Applications.Get;
using ApplicationsGetById = Kmg.Lumini.Access.Application.Applications.GetById;
using ApplicationsGetTypes = Kmg.Lumini.Access.Application.Applications.GetTypes;
using OrganizationsGet = Kmg.Lumini.Access.Application.Organizations.Get;
using OrganizationsGetById = Kmg.Lumini.Access.Application.Organizations.GetById;
using RolesGet = Kmg.Lumini.Access.Application.Roles.Get;
using RolesGetById = Kmg.Lumini.Access.Application.Roles.GetById;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// The gate says what a caller may do; this says what they may see. Without it a child
// organization is refused every write outside its branch and can still read the whole tree —
// the door shut and the window open. What a caller sees is what they reach: the subtree of
// their membership in the application they entered.
public class ReadScopingTests
{
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");

    private static IReadDb Tree()
    {
        var db = Substitute.For<IReadDb>();
        db.Organizations.Returns(new[]
        {
            new OrganizationReadModel { Id = Root, Name = "Platform", Level = 1 },
            new OrganizationReadModel { Id = Acme, Name = "Acme", Level = 2 },
            new OrganizationReadModel { Id = AcmeNetherlands, Name = "Acme NL", Level = 3 },
            new OrganizationReadModel { Id = Elsewhere, Name = "Other", Level = 2 }
        }.AsQueryable());
        db.OrganizationClosures.Returns(Array.Empty<OrganizationClosureReadModel>().AsQueryable());
        db.Applications.Returns(new[]
        {
            new ApplicationReadModel { Id = Guid.NewGuid(), OrganizationId = Elsewhere, Name = "Theirs", TypeId = Guid.NewGuid() }
        }.AsQueryable());
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = Guid.NewGuid(), OrganizationId = Acme, Name = "Acme Auditor" },
            new RoleReadModel { Id = Guid.NewGuid(), OrganizationId = Root, Name = "Platform Admin" }
        }.AsQueryable());
        db.RoleAccesses.Returns(Array.Empty<RoleAccessReadModel>().AsQueryable());

        return db;
    }

    // Root -> { Acme -> Acme NL, Other }, for the queries that read one level of the tree.
    private static IReadDb TreeWithClosures()
    {
        var db = Tree();
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Acme, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Elsewhere, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = AcmeNetherlands, Depth = 2 }
        }.AsQueryable());

        return db;
    }

    [Fact]
    public async Task GetOrganizations_WithAMembershipInAChild_RefusesAParentAboveIt()
    {
        var handler = new OrganizationsGet(TreeWithClosures(), CallerScopes.Seeing(Acme, AcmeNetherlands));

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(new GetOrganizationsQuery { ParentId = Root }, CancellationToken.None));
    }

    [Fact]
    public async Task GetOrganizations_WhenCallerIsInTheRootOrganization_ListsTheRootsChildren()
    {
        var handler = new OrganizationsGet(TreeWithClosures(), CallerScopes.Seeing(Root, Acme, AcmeNetherlands, Elsewhere));

        var page = await handler.Handle(new GetOrganizationsQuery(), CancellationToken.None);

        page.Items.Select(organization => organization.Id).ShouldBe([Acme, Elsewhere], ignoreOrder: true);
    }

    // A detail page is not a list page: standing below one's membership, the organizations above
    // it, up to the membership's, are still in reach and still shown.
    [Fact]
    public async Task GetOrganizationById_ForAnAncestorOfTheActiveOrganizationInReach_ReturnsIt()
    {
        var scope = CallerScopes.Seeing(Acme, AcmeNetherlands);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>())
            .Returns((OrganizationId?)new OrganizationId(AcmeNetherlands));
        var handler = new OrganizationsGetById(TreeWithClosures(), scope);

        var organization = await handler.Handle(new GetOrganizationByIdQuery { Id = Acme }, CancellationToken.None);

        organization.ShouldNotBeNull().Name.ShouldBe("Acme");
    }

    [Fact]
    public async Task GetRoles_WithAMembershipInAChild_ExcludesAncestorOrganizationsRoles()
    {
        // A grant reaches downwards, never up: standing in Acme does not let you read the
        // roles of the organization above you.
        var db = Tree();
        var handler = new RolesGet(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var page = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        page.Items.ShouldHaveSingleItem().Name.ShouldBe("Acme Auditor");
    }

    [Fact]
    public async Task GetApplicationById_OutsideTheMembershipSubtree_ReturnsNotFound()
    {
        // Not-found rather than forbidden: "it exists but is none of your business" answers
        // the question it refused.
        var db = Tree();
        var theirs = db.Applications.Single().Id;
        var handler = new ApplicationsGetById(db, CallerScopes.Seeing(Acme));

        var application = await handler.Handle(
            new GetApplicationByIdQuery { Id = theirs },
            CancellationToken.None);

        application.ShouldBeNull();
    }

    // A detail page is not a list page: it shows anything in reach, not only what belongs to
    // the organization the caller stands in.
    [Fact]
    public async Task GetApplicationById_InADescendantOfTheActiveOrganization_ReturnsIt()
    {
        var below = new Guid("aaaaaaaa-0000-0000-0000-000000000002");
        var db = Tree();
        db.Applications.Returns(new[]
        {
            new ApplicationReadModel { Id = below, OrganizationId = AcmeNetherlands, Name = "Billing", TypeId = Guid.Empty }
        }.AsQueryable());
        var handler = new ApplicationsGetById(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var application = await handler.Handle(new GetApplicationByIdQuery { Id = below }, CancellationToken.None);

        application.ShouldNotBeNull().Name.ShouldBe("Billing");
    }

    [Fact]
    public async Task GetApplicationTypes_ForAnyCaller_IsNotScoped()
    {
        // A hardcoded catalog belongs to no organization, so there is nothing to scope it
        // by. It is gated on access level, like any other read.
        var handler = new ApplicationsGetTypes();

        var types = await handler.Handle(new GetApplicationTypesQuery(), CancellationToken.None);

        types.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task GetOrganizationById_OutsideTheMembershipSubtree_ReturnsNotFound()
    {
        var db = Tree();
        var handler = new OrganizationsGetById(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var organization = await handler.Handle(new GetOrganizationByIdQuery { Id = Elsewhere }, CancellationToken.None);

        organization.ShouldBeNull();
    }

    [Fact]
    public async Task GetApplications_WithAMembershipInAChild_ExcludesApplicationsAbove()
    {
        var db = Tree();
        var handler = new ApplicationsGet(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var page = await handler.Handle(new GetApplicationsQuery(), CancellationToken.None);

        page.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetRoleById_InADescendantOfTheActiveOrganization_ReturnsIt()
    {
        var below = new Guid("b1000000-0000-0000-0000-000000000002");
        var db = Tree();
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = below, OrganizationId = AcmeNetherlands, Name = "Acme NL Auditor" }
        }.AsQueryable());
        var handler = new RolesGetById(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var role = await handler.Handle(new GetRoleByIdQuery { Id = below }, CancellationToken.None);

        role.ShouldNotBeNull().Name.ShouldBe("Acme NL Auditor");
    }

    [Fact]
    public async Task GetRoleById_OutsideTheMembershipSubtree_ReturnsNotFound()
    {
        var db = Tree();
        var platformAdmin = db.Roles.Single(role => role.Name == "Platform Admin").Id;
        var handler = new RolesGetById(db, CallerScopes.Seeing(Acme, AcmeNetherlands));

        var role = await handler.Handle(new GetRoleByIdQuery { Id = platformAdmin }, CancellationToken.None);

        role.ShouldBeNull();
    }
}
