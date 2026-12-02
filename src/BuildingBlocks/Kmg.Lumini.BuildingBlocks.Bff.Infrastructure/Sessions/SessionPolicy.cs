namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

/// <summary>
/// How long a session lives, when it slides, and which application it belongs to. Every
/// decision takes the current instant rather than reading a clock, so all of it is testable
/// and none of it is a surprise on a slow day.
/// </summary>
public static class SessionPolicy
{
    /// <summary>How long a session survives without being used.</summary>
    public static readonly TimeSpan IdleWindow = TimeSpan.FromMinutes(30);

    /// <summary>
    /// How long a session lives at the most, however busy it is. Without it a stolen token
    /// that is being used stays useful forever, which is exactly the case worth bounding.
    /// </summary>
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(12);

    /// <summary>Starts a session for somebody who has just proved who they are.</summary>
    public static Session Start(
        Guid sessionId,
        Guid userId,
        Guid applicationId,
        string issuer,
        string subject,
        bool mustChangePassword,
        Guid? activeOrganizationId,
        DateTimeOffset now) =>
        new(
            sessionId,
            userId,
            applicationId,
            issuer,
            subject,
            CreatedAt: now,
            IdleExpiresAt: now.Add(IdleWindow),
            AbsoluteExpiresAt: now.Add(AbsoluteLifetime),
            mustChangePassword,
            activeOrganizationId);

    /// <summary>Whether this session is over, by either limit.</summary>
    public static bool IsExpired(Session session, DateTimeOffset now) =>
        session.IdleExpiresAt <= now || session.AbsoluteExpiresAt <= now;

    /// <summary>
    /// The new idle expiry to store, or <c>null</c> when the session does not need one yet.
    /// </summary>
    /// <remarks>
    /// Written only once less than half the idle window is left. Sliding on every request
    /// would mean a database write per request for no behavioural difference; leaving it
    /// until the last moment would sign somebody out during a slow page.
    ///
    /// Never past the absolute deadline: an active session ends there and the row should not
    /// claim otherwise.
    /// </remarks>
    public static DateTimeOffset? SlideTo(Session session, DateTimeOffset now)
    {
        if (IsExpired(session, now))
        {
            return null;
        }

        var remaining = session.IdleExpiresAt - now;
        if (remaining > IdleWindow / 2)
        {
            return null;
        }

        var slid = now.Add(IdleWindow);

        return slid > session.AbsoluteExpiresAt ? session.AbsoluteExpiresAt : slid;
    }

    /// <summary>
    /// Whether this session was issued for the given application.
    /// </summary>
    /// <remarks>
    /// A session belongs to one application: signing in to one is not signing in to another.
    /// Checked per request rather than trusted from the token's origin alone, so that a
    /// deployment which puts two applications behind one host cannot quietly turn every
    /// session into a shared one.
    /// </remarks>
    public static bool BelongsTo(Session session, Guid applicationId) =>
        session.ApplicationId == applicationId;
}
