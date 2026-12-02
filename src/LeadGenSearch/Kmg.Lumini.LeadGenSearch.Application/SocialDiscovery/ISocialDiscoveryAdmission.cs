namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// This instance's bounds on social discoveries: in-flight slots per organization and overall,
/// and starts per organization per UTC minute (spec LG-014, rule 10). Process-local, so replicas
/// multiply them.
/// </summary>
public interface ISocialDiscoveryAdmission
{
    /// <summary>
    /// Admits one discovery for <paramref name="organizationId"/>, taking every slot it needs or
    /// none. Disposing the lease releases its in-flight slots; an admitted start is never refunded.
    /// </summary>
    /// <param name="organizationId">The caller's resolved active organization.</param>
    /// <returns>The lease, or <c>null</c> when any bound is reached and the caller should retry later.</returns>
    IDisposable? TryAdmit(Guid organizationId);
}
