namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// A website's host resolved to no address, or to an address a connection may not reach
/// (spec LG-014, rule 5). Its message names neither the host nor the addresses.
/// </summary>
internal sealed class WebsiteAddressRefusedException()
    : IOException("The website's host did not resolve to public addresses only.");
