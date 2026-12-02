using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Users;

// The Platform Admin role has been seeded since it was added and nobody could hold it,
// because there was no user and no way to assign one. These assert the row that closes
// that gap. They read the seed data out of the model rather than a database, so they catch
// a seed that stops matching the aggregate — a renamed column, a changed id, a dropped
// assignment — at build time instead of on a deployment nobody can then administer.
public sealed class SeededPlatformAdministratorTests
{
    private static IReadOnlyList<IDictionary<string, object?>> SeedFor<TEntity>()
        where TEntity : class
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        // Seed data lives in the design-time model, not the read-optimized runtime one.
        return context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(TEntity))!
            .GetSeedData()
            .ToList();
    }

    [Fact]
    public void Seeded_PlatformAdministrator_HoldsThePlatformAdminRole()
    {
        var assignment = SeedFor<UserRole>().ShouldHaveSingleItem();

        assignment["UserId"].ShouldBe(User.PlatformAdministratorId);
        assignment["RoleId"].ShouldBe(Role.PlatformAdminId);
    }

    // A role is held on a membership: the administrator's is on their Platform membership,
    // or it would count for nothing when they sign in to the Platform.
    [Fact]
    public void Seed_PlatformAdminAssignment_CarriesThePlatformApplication()
    {
        var assignment = SeedFor<UserRole>().ShouldHaveSingleItem();

        assignment["ApplicationId"].ShouldBe(Kmg.Lumini.Access.Domain.Applications.Application.PlatformApplicationId);
    }

    [Fact]
    public void Model_UserRoles_IsKeyedByUserApplicationAndRole()
    {
        var key = WriteModel().FindEntityType(typeof(UserRole))!.FindPrimaryKey()!;

        key.Properties.Select(property => property.Name)
            .ShouldBe([nameof(UserRole.UserId), nameof(UserRole.ApplicationId), nameof(UserRole.RoleId)]);
    }

    // An assignment lives on its membership, so removing the membership removes it.
    [Fact]
    public void Model_UserRoles_CascadesFromItsMembership()
    {
        var foreignKey = WriteModel().FindEntityType(typeof(UserRole))!.GetForeignKeys()
            .Single(key => key.PrincipalEntityType.ClrType == typeof(UserMembership));

        foreignKey.Properties.Select(property => property.Name)
            .ShouldBe([nameof(UserRole.UserId), nameof(UserRole.ApplicationId)]);
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }

    // A user is placed in the tree only by their memberships.
    [Fact]
    public void Model_Users_HasNoOrganizationColumn()
    {
        var users = WriteModel().FindEntityType(typeof(User))!;

        users.FindProperty("OrganizationId").ShouldBeNull();
        users.GetForeignKeys().ShouldNotContain(key => key.PrincipalEntityType.ClrType == typeof(Organization));
    }

    private static IModel WriteModel()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        return context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void Seeded_PlatformAdministrator_HasTheFallbackEmail()
    {
        // The address is required and the row predates the column, so the seed has to carry
        // a literal. It is deliberately a .local address: usable as a handle, useless as a
        // way to reach anybody, and replaceable from configuration at first start.
        var user = SeedFor<User>().ShouldHaveSingleItem();

        user["Email"].ShouldBe(User.PlatformAdministratorEmail);
    }

    [Fact]
    public void SeededAdministrator_HasFirstAndLastName()
    {
        var user = SeedFor<User>().ShouldHaveSingleItem();

        user["FirstName"].ShouldBe(User.PlatformAdministratorFirstName);
        user["LastName"].ShouldBe(User.PlatformAdministratorLastName);
        user.ContainsKey("Name").ShouldBeFalse();
    }

    [Fact]
    public void Seeded_PlatformAdministrator_HasALocalIdentity()
    {
        var user = SeedFor<User>().ShouldHaveSingleItem();
        user["Id"].ShouldBe(User.PlatformAdministratorId);

        var identity = SeedFor<UserIdentity>().ShouldHaveSingleItem();
        identity["UserId"].ShouldBe(User.PlatformAdministratorId);
        identity["Issuer"].ShouldBe(UserIdentity.LocalIssuer);

        // The subject is the user's own id, not a sign-in name: it has to stay put while the
        // handle somebody types can change.
        identity["Subject"].ShouldBe(User.PlatformAdministratorSubject);
    }

    [Fact]
    public void SeededPlatformAdministrator_IsTheMemberOfThePlatformAtTheRoot()
    {
        // Sign-in requires a membership in the application being entered. Without this row
        // the one account that can administer a fresh environment could not sign in to it.
        var membership = SeedFor<UserMembership>().ShouldHaveSingleItem();

        membership["UserId"].ShouldBe(User.PlatformAdministratorId);
        membership["ApplicationId"].ShouldBe(Kmg.Lumini.Access.Domain.Applications.Application.PlatformApplicationId);
        membership["OrganizationId"].ShouldBe(Organization.RootId);
        membership.ContainsKey("IsDefault").ShouldBeFalse();
    }

    // One membership per user and application is the key itself, and the organization is an
    // ordinary column, so a membership can move without changing its identity.
    [Fact]
    public void Model_UserMemberships_IsKeyedByUserAndApplication()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        var key = context.Model.FindEntityType(typeof(UserMembership))!.FindPrimaryKey()!;

        key.Properties.Select(property => property.Name)
            .ShouldBe([nameof(UserMembership.UserId), nameof(UserMembership.ApplicationId)]);
    }

    [Fact]
    public void UserVersion_IsMappedAsAConcurrencyToken()
    {
        // The whole of the optimistic-concurrency guard: without the token the users row is
        // updated whatever version it holds, and two membership changes from the same read
        // both commit.
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        var version = context.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Version))!;

        version.IsConcurrencyToken.ShouldBeTrue();
    }
}
