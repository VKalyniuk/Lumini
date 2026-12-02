using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>EF Core write-side repository for the <see cref="LocalCredential"/> aggregate.</summary>
internal sealed class LocalCredentialRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, LocalCredential, UserId>(context), ILocalCredentialRepository
{
}
