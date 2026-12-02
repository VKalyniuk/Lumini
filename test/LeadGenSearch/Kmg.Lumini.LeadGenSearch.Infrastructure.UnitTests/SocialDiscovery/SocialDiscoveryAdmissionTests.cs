using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-014, rule 10: per-instance admission over a fake clock.
public sealed class SocialDiscoveryAdmissionTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 6, 9, 30, 15, TimeSpan.Zero);

    private static Guid Organization(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    [Fact]
    public void SocialDiscoveryAdmission_ConcurrentStartsOrKeyCapacity_EnforcesAtomicPerInstanceBounds()
    {
        var clock = new ManualClock(Start);

        // Many simultaneous attempts for one organization admit exactly its one in-flight slot.
        var admission = new SocialDiscoveryAdmission(new SocialDiscoveryOptions(), clock);
        var leases = new IDisposable?[16];
        using (var ready = new Barrier(leases.Length))
        {
            var threads = Enumerable.Range(0, leases.Length)
                .Select(i => new Thread(() =>
                {
                    ready.SignalAndWait();
                    leases[i] = admission.TryAdmit(Organization(1));
                }))
                .ToList();
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());
        }

        leases.Count(l => l is not null).ShouldBe(1);

        // Four organizations fill the global slots; a fifth is refused, and that refusal takes
        // no start: once a slot frees, it is admitted without the refused attempt counting.
        var held = new List<IDisposable> { leases.Single(l => l is not null)! };
        for (var n = 2; n <= 4; n++)
            held.Add(admission.TryAdmit(Organization(n)).ShouldNotBeNull());

        admission.TryAdmit(Organization(5)).ShouldBeNull();
        held[0].Dispose();
        var fifth = admission.TryAdmit(Organization(5)).ShouldNotBeNull();
        fifth.Dispose();
        for (var i = 0; i < 4; i++)
            admission.TryAdmit(Organization(5)).ShouldNotBeNull().Dispose();

        admission.TryAdmit(Organization(5)).ShouldBeNull();

        // Key capacity: a full table refuses a new organization while every key is busy or in
        // its current minute; past the minute only idle keys are evicted.
        var keyed = new SocialDiscoveryAdmission(new SocialDiscoveryOptions { OrganizationKeys = 2 }, clock);
        var busy = keyed.TryAdmit(Organization(1)).ShouldNotBeNull();
        keyed.TryAdmit(Organization(2)).ShouldNotBeNull().Dispose();

        keyed.TryAdmit(Organization(3)).ShouldBeNull();

        clock.Advance(TimeSpan.FromMinutes(1));
        keyed.TryAdmit(Organization(3)).ShouldNotBeNull().Dispose();
        keyed.TryAdmit(Organization(4)).ShouldBeNull();

        busy.Dispose();
        foreach (var lease in held.Skip(1))
            lease.Dispose();
    }

    [Fact]
    public void SocialDiscoveryAdmission_FinishCancelOrMinuteBoundary_ReleasesSlotsWithoutRefundingStarts()
    {
        var clock = new ManualClock(Start);
        var admission = new SocialDiscoveryAdmission(
            new SocialDiscoveryOptions { StartsPerOrganizationPerMinute = 3, InFlightGlobally = 1 }, clock);

        // A finished discovery frees both its organization and global slot.
        var finished = admission.TryAdmit(Organization(1)).ShouldNotBeNull();
        admission.TryAdmit(Organization(2)).ShouldBeNull();
        finished.Dispose();

        // A cancelled one, disposed twice, releases once: the other organization takes the only
        // global slot, and a repeat dispose does not open a second.
        var cancelled = admission.TryAdmit(Organization(2)).ShouldNotBeNull();
        cancelled.Dispose();
        var other = admission.TryAdmit(Organization(1)).ShouldNotBeNull();
        cancelled.Dispose();
        admission.TryAdmit(Organization(2)).ShouldBeNull();
        other.Dispose();

        // Released slots never refund starts: organization 1 has two of its three starts behind it.
        admission.TryAdmit(Organization(1)).ShouldNotBeNull().Dispose();
        admission.TryAdmit(Organization(1)).ShouldBeNull();

        // The next UTC minute starts a fresh window, even one second later.
        clock.Advance(TimeSpan.FromSeconds(44));
        admission.TryAdmit(Organization(1)).ShouldBeNull();
        clock.Advance(TimeSpan.FromSeconds(1));
        admission.TryAdmit(Organization(1)).ShouldNotBeNull().Dispose();
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
