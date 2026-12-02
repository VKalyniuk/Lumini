using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>EF Core write-side repository for the <see cref="Invitation"/> aggregate.</summary>
internal sealed class InvitationRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, Invitation, UserId>(context), IInvitationRepository
{
    public Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(invitation => invitation.TokenHash == tokenHash, cancellationToken);
}
