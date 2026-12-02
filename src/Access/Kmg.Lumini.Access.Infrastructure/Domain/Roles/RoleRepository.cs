using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Domain.Roles;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Roles;

/// <summary>
/// EF Core write-side repository for the <see cref="Role"/> aggregate. Loads a role
/// together with its access grants so the aggregate is fully materialized before it is
/// mutated.
/// </summary>
internal sealed class RoleRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, Role, RoleId>(context), IRoleRepository
{
    public override async Task<Role?> GetByIdAsync(RoleId id, CancellationToken cancellationToken = default) =>
        await Set
            .Include(role => role.Accesses)
            .FirstOrDefaultAsync(role => role.Id == id, cancellationToken);
}
