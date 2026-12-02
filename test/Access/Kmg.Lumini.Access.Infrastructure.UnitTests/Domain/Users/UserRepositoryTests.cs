using Kmg.Lumini.Access.Infrastructure.Domain;
using Kmg.Lumini.Access.Infrastructure.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Users;

// The User aggregate decides every rule from the collections it owns. Loaded without one, the
// rule runs over an empty list and is wrong without failing: RemoveRole finds nothing to remove
// and quietly does nothing, EnsureLocalIdentity adds a local identity the user already has,
// and every membership looks like the first. The SQL is built, never run, so no database is
// involved.
public sealed class UserRepositoryTests
{
    private static string LoadSql()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        return UserRepository.WithOwnedCollections(context.Users).ToQueryString();
    }

    [Theory]
    [InlineData("user_identities")]
    [InlineData("user_roles")]
    [InlineData("user_memberships")]
    [InlineData("user_last_active_organizations")]
    public void GetById_LoadsEveryCollectionTheAggregateOwns(string table)
    {
        LoadSql().ShouldContain(table);
    }
}
