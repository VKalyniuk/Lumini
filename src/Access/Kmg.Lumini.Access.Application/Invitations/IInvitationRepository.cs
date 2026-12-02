using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>Write-side repository for the <see cref="Invitation"/> aggregate.</summary>
public interface IInvitationRepository : IRepository<Invitation, UserId>
{
    /// <summary>The invitation whose current link carries the token hashed to <paramref name="tokenHash"/>.</summary>
    Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
}
