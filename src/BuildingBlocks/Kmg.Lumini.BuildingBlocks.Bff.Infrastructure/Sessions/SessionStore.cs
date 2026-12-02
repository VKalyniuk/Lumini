using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

/// <summary>EF Core implementation of <see cref="ISessionStore"/> over the <c>bff</c> schema.</summary>
/// <remarks>
/// Every method writes immediately. There is no unit of work here: a sign-in, a slide and a
/// revocation are each complete on their own, and there is no command pipeline to commit
/// them for us.
/// </remarks>
internal sealed class SessionStore(BffDbContext context, TimeProvider clock) : ISessionStore
{
    public async Task AddAsync(Session session, byte[] tokenHash, CancellationToken cancellationToken = default)
    {
        context.Sessions.Add(SessionRow.From(session, tokenHash));
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Session?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();

        var row = await context.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

        if (row is null)
        {
            return null;
        }

        // An expired row is answered as absent and deleted on the way past, so nothing has to
        // own a sweeper for the common case.
        if (row.IdleExpiresAt <= now || row.AbsoluteExpiresAt <= now)
        {
            await RemoveAsync(row.Id, cancellationToken);
            return null;
        }

        return row.ToSession();
    }

    public Task SlideAsync(Guid sessionId, DateTimeOffset idleExpiresAt, CancellationToken cancellationToken = default) =>
        context.Sessions
            .Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(session => session.IdleExpiresAt, idleExpiresAt),
                cancellationToken);

    public Task ClearMustChangePasswordAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        context.Sessions
            .Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(session => session.MustChangePassword, false),
                cancellationToken);

    public Task SetActiveOrganizationAsync(
        Guid sessionId,
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        context.Sessions
            .Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(session => session.ActiveOrganizationId, organizationId),
                cancellationToken);

    public Task RemoveAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        context.Sessions
            .Where(session => session.Id == sessionId)
            .ExecuteDeleteAsync(cancellationToken);

    public Task RemoveForUserAsync(
        Guid userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default) =>
        context.Sessions
            .Where(session => session.UserId == userId)
            .Where(session => exceptSessionId == null || session.Id != exceptSessionId)
            .ExecuteDeleteAsync(cancellationToken);
}
