using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>Write-side repository for the <see cref="LocalCredential"/> aggregate.</summary>
public interface ILocalCredentialRepository : IRepository<LocalCredential, UserId>
{
}
