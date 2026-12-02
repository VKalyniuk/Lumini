using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>Write-side repository for the <see cref="User"/> aggregate.</summary>
public interface IUserRepository : IRepository<User, UserId>
{
    /// <summary>True when any user still holds the role.</summary>
    /// <remarks>
    /// Asked before deleting a role: the database refuses to orphan an assignment, so
    /// without this check the delete comes back as a concurrency conflict that names the
    /// wrong reason.
    /// </remarks>
    Task<bool> AnyHoldingRoleAsync(RoleId roleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The user holding <paramref name="normalizedEmail"/>, an address already normalized by
    /// <see cref="User.NormalizeEmail"/>; <c>null</c> when nobody does.
    /// </summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}
