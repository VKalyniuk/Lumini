using System.Net;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>Resolves a website's host at connection time; a seam so tests never touch DNS.</summary>
internal interface IWebsiteAddressResolver
{
    Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken);
}
