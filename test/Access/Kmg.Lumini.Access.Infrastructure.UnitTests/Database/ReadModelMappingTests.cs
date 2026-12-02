using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Database;

// The read side maps the same tables as the write side with its own configurations, and a
// read model that drifts from the table fails only at runtime, as SQL - never in a unit test
// that queries an in-memory list. These read the mapping out of the model instead.
public sealed class ReadModelMappingTests
{
    private static Microsoft.EntityFrameworkCore.Metadata.IEntityType EntityType<TReadModel>()
    {
        var options = new DbContextOptionsBuilder<AccessReadDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessReadDbContext(options);

        return context.Model.FindEntityType(typeof(TReadModel))!;
    }

    [Fact]
    public void ReadModel_UserMemberships_IsKeyedByUserAndApplication()
    {
        var key = EntityType<UserMembershipReadModel>().FindPrimaryKey()!;

        key.Properties.Select(property => property.Name)
            .ShouldBe([nameof(UserMembershipReadModel.UserId), nameof(UserMembershipReadModel.ApplicationId)]);
    }

    [Fact]
    public void ReadModel_UserRoles_CarriesTheApplication()
    {
        var key = EntityType<UserRoleReadModel>().FindPrimaryKey()!;

        key.Properties.Select(property => property.Name)
            .ShouldBe([nameof(UserRoleReadModel.UserId), nameof(UserRoleReadModel.ApplicationId), nameof(UserRoleReadModel.RoleId)]);
    }

    [Fact]
    public void ReadModel_Users_HasNoOrganizationColumn()
    {
        EntityType<UserReadModel>().FindProperty("OrganizationId").ShouldBeNull();
    }
}
