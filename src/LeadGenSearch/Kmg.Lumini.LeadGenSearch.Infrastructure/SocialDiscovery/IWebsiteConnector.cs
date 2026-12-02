using System.Net;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>Opens a TCP stream to one validated address; a seam so tests never touch the network.</summary>
internal interface IWebsiteConnector
{
    Task<Stream> ConnectAsync(IPEndPoint endpoint, CancellationToken cancellationToken);
}
