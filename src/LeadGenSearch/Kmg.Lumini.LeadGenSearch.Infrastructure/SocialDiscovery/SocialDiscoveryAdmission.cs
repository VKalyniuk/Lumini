using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// This instance's social discovery admission (spec LG-014, rule 10): in-flight slots per
/// organization and overall, and admitted starts per organization per fixed UTC minute, with no
/// queue. One lock makes every admission all-or-nothing.
/// </summary>
/// <remarks>
/// State is kept for at most <see cref="SocialDiscoveryOptions.OrganizationKeys"/> organizations.
/// A new organization evicts only keys with nothing in flight whose minute has passed; when none
/// can go, the new organization is refused. Process-local, so replicas multiply every bound.
/// </remarks>
public sealed class SocialDiscoveryAdmission(SocialDiscoveryOptions options, TimeProvider time) : ISocialDiscoveryAdmission
{
    private readonly int _inFlightPerOrganization = options.InFlightPerOrganization;
    private readonly int _startsPerMinute = options.StartsPerOrganizationPerMinute;
    private readonly int _inFlightGlobally = options.InFlightGlobally;
    private readonly int _organizationKeys = options.OrganizationKeys;

    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, OrganizationState> _organizations = [];
    private int _inFlight;

    public IDisposable? TryAdmit(Guid organizationId)
    {
        var minute = time.GetUtcNow().UtcTicks / TimeSpan.TicksPerMinute;

        lock (_gate)
        {
            if (_inFlight >= _inFlightGlobally)
                return null;

            if (!_organizations.TryGetValue(organizationId, out var state))
            {
                if (_organizations.Count >= _organizationKeys && !EvictIdleExpired(minute))
                    return null;

                state = new OrganizationState();
                _organizations.Add(organizationId, state);
            }

            if (state.Minute != minute)
            {
                state.Minute = minute;
                state.Starts = 0;
            }

            if (state.InFlight >= _inFlightPerOrganization || state.Starts >= _startsPerMinute)
                return null;

            state.Starts++;
            state.InFlight++;
            _inFlight++;
            return new Lease(this, state);
        }
    }

    /// <summary>Removes every key with nothing in flight and a past minute; whether any went.</summary>
    private bool EvictIdleExpired(long minute)
    {
        var count = _organizations.Count;
        foreach (var (organizationId, state) in _organizations)
        {
            if (state.InFlight == 0 && state.Minute != minute)
                _organizations.Remove(organizationId);
        }

        return _organizations.Count < count;
    }

    private void Release(OrganizationState state)
    {
        lock (_gate)
        {
            state.InFlight--;
            _inFlight--;
        }
    }

    private sealed class OrganizationState
    {
        public long Minute = long.MinValue;
        public int Starts;
        public int InFlight;
    }

    /// <summary>Releases its in-flight slots once, however often it is disposed; never refunds the start.</summary>
    private sealed class Lease(SocialDiscoveryAdmission admission, OrganizationState state) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
                admission.Release(state);
        }
    }
}
