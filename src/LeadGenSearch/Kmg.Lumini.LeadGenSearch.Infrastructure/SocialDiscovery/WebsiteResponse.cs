using System.Net;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// One bounded answer of a website: its status and content headers, and the body of a 2xx answer
/// read up to the limit (spec LG-014, rule 6).
/// </summary>
/// <param name="StatusCode">The status as answered; a 3xx is reported, never followed.</param>
/// <param name="MediaType">The <c>Content-Type</c> media type, if any.</param>
/// <param name="CharSet">The <c>Content-Type</c> charset, if any.</param>
/// <param name="ContentEncodings">The <c>Content-Encoding</c> values; nothing is decompressed.</param>
/// <param name="Body">The body of a 2xx answer within the limit; empty otherwise.</param>
/// <param name="ExceededLimit">
/// The headers or the body were larger than allowed; <paramref name="Body"/> is then empty and
/// the answer must not be used.
/// </param>
internal sealed record WebsiteResponse(
    HttpStatusCode StatusCode,
    string? MediaType,
    string? CharSet,
    IReadOnlyList<string> ContentEncodings,
    byte[] Body,
    bool ExceededLimit)
{
    public bool IsSuccess => (int)StatusCode is >= 200 and <= 299;
}
