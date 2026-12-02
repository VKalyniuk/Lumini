using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

namespace Kmg.Lumini.BuildingBlocks.Bff.UnitTests.Sessions;

public class SessionPolicyTests
{
    private static readonly DateTimeOffset SignedInAt = new(2026, 9, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid PlatformApplication = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");

    private static readonly Guid HeadOffice = new("0a000000-0000-0000-0000-000000000001");

    private static Session Started(Guid? applicationId = null, Guid? activeOrganizationId = null) =>
        SessionPolicy.Start(
            sessionId: new Guid("11111111-1111-1111-1111-111111111111"),
            userId: Dana,
            applicationId: applicationId ?? PlatformApplication,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: false,
            activeOrganizationId: activeOrganizationId,
            now: SignedInAt);

    [Fact]
    public void SessionPolicy_Start_CarriesTheActiveOrganization()
    {
        // Where sign-in resolved the person to start is where the session stands, until they
        // switch.
        Started(activeOrganizationId: HeadOffice).ActiveOrganizationId.ShouldBe(HeadOffice);
        Started().ActiveOrganizationId.ShouldBeNull();
    }

    [Fact]
    public void SessionPolicy_WithLessThanHalfTheIdleWindowLeft_SlidesAndAsksForAWrite()
    {
        var session = Started();
        var now = SignedInAt.AddMinutes(20);

        var slid = SessionPolicy.SlideTo(session, now);

        slid.ShouldBe(now.Add(SessionPolicy.IdleWindow));
    }

    [Fact]
    public void SessionPolicy_WithMoreThanHalfTheIdleWindowLeft_DoesNotWrite()
    {
        // Sliding on every request would be a database write per request for no behavioural
        // difference.
        var session = Started();

        SessionPolicy.SlideTo(session, SignedInAt.AddMinutes(5)).ShouldBeNull();
    }

    [Fact]
    public void SessionPolicy_AfterTheIdleWindow_IsExpired()
    {
        var session = Started();

        SessionPolicy.IsExpired(session, SignedInAt.Add(SessionPolicy.IdleWindow)).ShouldBeTrue();
        SessionPolicy.SlideTo(session, SignedInAt.Add(SessionPolicy.IdleWindow)).ShouldBeNull();
    }

    [Fact]
    public void SessionPolicy_AtTheAbsoluteDeadline_IsExpiredEvenWhenActive()
    {
        // The case the deadline exists for: a stolen token that is being used would
        // otherwise slide forever and never die.
        var session = Started() with { IdleExpiresAt = SignedInAt.AddHours(12).AddMinutes(20) };

        SessionPolicy.IsExpired(session, SignedInAt.Add(SessionPolicy.AbsoluteLifetime)).ShouldBeTrue();
    }

    [Fact]
    public void SessionPolicy_SlidingNearTheDeadline_DoesNotReachPastIt()
    {
        var session = Started();
        var now = SignedInAt.Add(SessionPolicy.AbsoluteLifetime).AddMinutes(-10);

        SessionPolicy.SlideTo(session with { IdleExpiresAt = now.AddMinutes(5) }, now)
            .ShouldBe(session.AbsoluteExpiresAt);
    }

    [Fact]
    public void Session_ForAnotherApplication_IsNotAccepted()
    {
        // A session belongs to one application: signing in to one is not signing in to
        // another, and a deployment that puts two behind one host must not turn every
        // session into a shared one.
        var session = Started(applicationId: new Guid("a2000000-0000-0000-0000-000000000002"));

        SessionPolicy.BelongsTo(session, PlatformApplication).ShouldBeFalse();
        SessionPolicy.BelongsTo(session, session.ApplicationId).ShouldBeTrue();
    }

    [Fact]
    public void SessionPolicy_Start_SetsBothLimits()
    {
        var session = Started();

        session.CreatedAt.ShouldBe(SignedInAt);
        session.IdleExpiresAt.ShouldBe(SignedInAt.Add(SessionPolicy.IdleWindow));
        session.AbsoluteExpiresAt.ShouldBe(SignedInAt.Add(SessionPolicy.AbsoluteLifetime));
    }

    [Fact]
    public void SessionPolicy_ExistingCases_PreserveLifecycleAndApplicationIsolation()
    {
        // The extracted owner keeps the lifecycle every application's BFF relies on.
        var leadGen = new Guid("a2000000-0000-0000-0000-000000000003");
        var session = Started();

        session.IdleExpiresAt.ShouldBe(SignedInAt.Add(SessionPolicy.IdleWindow));
        session.AbsoluteExpiresAt.ShouldBe(SignedInAt.Add(SessionPolicy.AbsoluteLifetime));
        SessionPolicy.IsExpired(session, SignedInAt.Add(SessionPolicy.IdleWindow)).ShouldBeTrue();
        SessionPolicy.SlideTo(session, SignedInAt.AddMinutes(5)).ShouldBeNull();
        SessionPolicy.SlideTo(session, SignedInAt.AddMinutes(20))
            .ShouldBe(SignedInAt.AddMinutes(20).Add(SessionPolicy.IdleWindow));
        SessionPolicy.BelongsTo(session, PlatformApplication).ShouldBeTrue();
        SessionPolicy.BelongsTo(session, leadGen).ShouldBeFalse();
    }
}
