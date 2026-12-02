using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.PasswordResets;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>EF Core write-side repository for the <see cref="PasswordReset"/> aggregate.</summary>
internal sealed class PasswordResetRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, PasswordReset, UserId>(context), IPasswordResetRepository
{
    public Task<PasswordReset?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(reset => reset.TokenHash == tokenHash, cancellationToken);
}
