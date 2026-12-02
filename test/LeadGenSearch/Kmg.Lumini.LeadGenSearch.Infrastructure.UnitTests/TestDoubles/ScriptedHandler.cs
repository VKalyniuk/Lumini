namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;

/// <summary>
/// An <see cref="HttpMessageHandler"/> that answers with what the test scripts and records each
/// request as it was sent - its URL, its headers and its body read before the request is disposed.
/// </summary>
internal sealed class ScriptedHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
    public List<SentRequest> Sent { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Sent.Add(new SentRequest(
            request.Method,
            request.RequestUri!,
            request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value)),
            body));

        return answer(request);
    }

    public sealed record SentRequest(HttpMethod Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string Body);
}
