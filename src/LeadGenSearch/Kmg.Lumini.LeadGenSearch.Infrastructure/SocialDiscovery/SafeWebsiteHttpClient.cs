using System.Net;
using System.Net.Security;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// The anonymous client that fetches a website's <c>robots.txt</c> and root page (spec LG-014,
/// rules 5 and 6): one GET per call, no retry, no redirect, headers and body bounded.
/// </summary>
/// <remarks>
/// Its <see cref="HttpClient"/> runs over <see cref="CreateHandler"/>'s handler, which sends no
/// cookie, credential, client certificate, proxy or trace header, decompresses nothing, and
/// connects only to an address validated by <see cref="PublicAddressPolicy"/> in the same
/// resolution - the TLS handshake still names the requested host. Every request carries only
/// <see cref="UserAgent"/>, <c>Accept</c> and <c>Accept-Encoding: identity</c>; never a referrer
/// or authorization. Failures surface as the transport's exceptions; the caller maps them to an
/// outcome, and the caller's token carries the one deadline.
/// </remarks>
internal sealed class SafeWebsiteHttpClient(HttpClient httpClient, SocialDiscoveryOptions options)
{
    /// <summary>The name of the client's registration.</summary>
    public const string HttpClientName = "website-social-discovery";

    /// <summary>How discovery identifies itself to a website.</summary>
    public const string UserAgent = "LuminiLeadGen/1.0";

    /// <summary>
    /// The handler every website request goes through: no redirects, cookies, proxy, credentials,
    /// client certificates, decompression or trace propagation; normal certificate validation;
    /// response headers bounded; every connection pinned to a validated address; and its metrics
    /// recorded on <paramref name="meterFactory"/>'s meter, which is not exported (spec LG-041).
    /// </summary>
    public static SocketsHttpHandler CreateHandler(
        IWebsiteAddressResolver resolver,
        IWebsiteConnector connector,
        PublicAddressPolicy policy,
        SocialDiscoveryOptions options,
        UnexportedMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(meterFactory);

        return new SocketsHttpHandler
        {
            // HttpClientFactory sets a handler's factory only when it has none, so this one stays.
            MeterFactory = meterFactory,
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            Proxy = null,
            DefaultProxyCredentials = null,
            Credentials = null,
            PreAuthenticate = false,
            AutomaticDecompression = DecompressionMethods.None,
            ActivityHeadersPropagator = null,

            // The handler counts in KiB; rounding down keeps the bound at or under the configured bytes.
            MaxResponseHeadersLength = Math.Max(1, options.ResponseHeaderBytes / 1024),
            ConnectTimeout = options.Timeout,

            // A connection never outlives one discovery's deadline, so a later discovery resolves anew.
            PooledConnectionLifetime = options.Timeout,

            // No target host override, no client certificate and the default certificate
            // validation: the handler authenticates the server as the requested host.
            SslOptions = new SslClientAuthenticationOptions(),
            ConnectCallback = (context, cancellationToken) =>
                ConnectAsync(context.DnsEndPoint, resolver, connector, policy, cancellationToken),
        };
    }

    /// <summary>
    /// Resolves <paramref name="endpoint"/>'s host now, refuses the whole resolution if any
    /// address is disallowed, and connects to the validated addresses in order until one answers.
    /// </summary>
    /// <exception cref="WebsiteAddressRefusedException">The resolution holds a disallowed address or none.</exception>
    internal static async ValueTask<Stream> ConnectAsync(
        DnsEndPoint endpoint,
        IWebsiteAddressResolver resolver,
        IWebsiteConnector connector,
        PublicAddressPolicy policy,
        CancellationToken cancellationToken)
    {
        var addresses = policy.Validate(await resolver.ResolveAsync(endpoint.Host, cancellationToken));

        Exception? failure = null;
        foreach (var address in addresses)
        {
            try
            {
                return await connector.ConnectAsync(new IPEndPoint(address, endpoint.Port), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failure = ex;
            }
        }

        throw new IOException("The website did not accept a connection.", failure);
    }

    /// <summary>
    /// Sends one anonymous GET to <paramref name="uri"/> and reads a 2xx body up to
    /// <paramref name="maxBodyBytes"/>, consuming at most one byte more.
    /// </summary>
    /// <param name="uri">An origin's <see cref="WebsiteOrigin.Robots"/> or <see cref="WebsiteOrigin.Homepage"/>.</param>
    /// <param name="accept">The <c>Accept</c> media type.</param>
    /// <param name="maxBodyBytes">The most body bytes accepted.</param>
    /// <param name="cancellationToken">The caller's cancellation joined with the discovery's deadline.</param>
    public async Task<WebsiteResponse> GetAsync(Uri uri, string accept, int maxBodyBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentException.ThrowIfNullOrEmpty(accept);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBodyBytes);
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort)
            throw new ArgumentException("Only an HTTPS URL on the default port is fetched.", nameof(uri));

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Accept.ParseAdd(accept);
        request.Headers.AcceptEncoding.ParseAdd("identity");

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        var contentType = response.Content.Headers.ContentType;
        var encodings = response.Content.Headers.ContentEncoding.ToArray();

        WebsiteResponse Answer(byte[] body, bool exceeded) =>
            new(response.StatusCode, contentType?.MediaType, contentType?.CharSet, encodings, body, exceeded);

        if (HeaderBytes(response) > options.ResponseHeaderBytes)
            return Answer([], exceeded: true);

        if (!response.IsSuccessStatusCode)
            return Answer([], exceeded: false);

        if (response.Content.Headers.ContentLength > maxBodyBytes)
            return Answer([], exceeded: true);

        // Content-Length is not trusted: the stream is read to the limit plus one byte.
        var buffer = new byte[maxBodyBytes + 1];
        var read = 0;
        await using (var stream = await response.Content.ReadAsStreamAsync(cancellationToken))
        {
            int count;
            while (read < buffer.Length
                && (count = await stream.ReadAsync(buffer.AsMemory(read), cancellationToken)) > 0)
            {
                read += count;
            }
        }

        return read > maxBodyBytes
            ? Answer([], exceeded: true)
            : Answer(buffer[..read], exceeded: false);
    }

    /// <summary>The size of the response's headers as written on the wire, status line aside.</summary>
    private static long HeaderBytes(HttpResponseMessage response)
    {
        long total = 0;
        foreach (var (name, values) in response.Headers.NonValidated.Concat(response.Content.Headers.NonValidated))
        {
            foreach (var value in values)
                total += name.Length + 2 + value.Length + 2;
        }

        return total;
    }
}
