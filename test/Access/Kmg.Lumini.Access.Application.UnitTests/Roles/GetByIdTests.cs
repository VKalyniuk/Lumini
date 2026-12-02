using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;
using AccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class GetByIdTests
{
    private static readonly Guid OrgA = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AdminId = new("b1000000-0000-0000-0000-000000000001");

    private static GetById CreateHandler()
    {
        var roles = new[]
        {
            new RoleReadModel { Id = AdminId, OrganizationId = OrgA, Name = "Admin" }
        };

        var accesses = new[]
        {
            new RoleAccessReadModel { RoleId = AdminId, EntityTypeAccessId = EntityTypeAccess.User.Id, Access = AccessType.Write }
        };

        var db = Substitute.For<IReadDb>();
        db.Roles.Returns(roles.AsQueryable());
        db.RoleAccesses.Returns(accesses.AsQueryable());
        return new GetById(db, CallerScopes.Seeing(OrgA));
    }

    [Fact]
    public async Task Handle_ReturnsTheRoleWithItsGrants()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(new GetRoleByIdQuery { Id = AdminId }, CancellationToken.None);

        result.ShouldNotBeNull();
        result.Name.ShouldBe("Admin");
        result.OrganizationId.ShouldBe(OrgA);
        var access = result.Accesses.ShouldHaveSingleItem();
        access.EntityTypeAccessName.ShouldBe("User");
        access.Access.ShouldBe(AccessType.Write);
    }

    [Fact]
    public async Task Handle_WhenNotFound_ReturnsNull()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetRoleByIdQuery { Id = new Guid("99999999-9999-9999-9999-999999999999") },
            CancellationToken.None);

        result.ShouldBeNull();
    }
}
