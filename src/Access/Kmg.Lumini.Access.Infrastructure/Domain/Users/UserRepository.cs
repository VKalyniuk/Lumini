using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// EF Core write-side repository for the <see cref="User"/> aggregate. Loads a user together
/// with every collection the aggregate owns, because each of its rules is decided from the
/// whole set: a user loaded without its roles removes none and assigns one it already holds,
/// one loaded without its identities adds a local identity it already has, and one loaded
/// without its memberships makes every membership look like the first.
/// </summary>
internal sealed class UserRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, User, UserId>(context), IUserRepository
{
    public override async Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default) =>
        await WithOwnedCollections(Set).FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<bool> AnyHoldingRoleAsync(RoleId roleId, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(user => user.Roles.Any(assignment => assignment.RoleId == roleId), cancellationToken);

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        await WithOwnedCollections(Set).FirstOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);

    /// <summary>
    /// Users as the aggregate needs them: with its identities, roles, memberships and
    /// remembered organizations. Separate from <see cref="GetByIdAsync"/> so the shape of the
    /// load can be checked without a database.
    /// </summary>
    internal static IQueryable<User> WithOwnedCollections(IQueryable<User> users) =>
        users
            .Include(user => user.Identities)
            .Include(user => user.Roles)
            .Include(user => user.Memberships)
            .Include(user => user.LastActiveOrganizations);
}
