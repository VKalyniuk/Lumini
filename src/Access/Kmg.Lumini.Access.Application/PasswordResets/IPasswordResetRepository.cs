using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.PasswordResets;

/// <summary>Write-side repository for the <see cref="PasswordReset"/> aggregate.</summary>
public interface IPasswordResetRepository : IRepository<PasswordReset, UserId>
{
    /// <summary>The reset whose current link carries the token hashed to <paramref name="tokenHash"/>.</summary>
    Task<PasswordReset?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
}
