using System.Net;
using System.Text;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-014, rules 5 and 6: every connection resolves anew and reaches only an address that
// resolution validated, the TLS handshake still names the requested host, and every request is
// anonymous, single and bounded.
public sealed class SafeWebsiteHttpClientTests
{
    private static readonly IPAddress PublicV4 = IPAddress.Parse("93.184.215.14");

    private static readonly SocialDiscoveryOptions Options = new();

    [Fact]
    public async Task SafeWebsiteHttpClient_DnsChanges_ConnectsOnlyToValidatedAddressesWithOriginalTlsHost()
    {
        var resolver = new ScriptedResolver(
            [PublicV4],
            [IPAddress.Parse("127.0.0.1")],
            [PublicV4, IPAddress.Parse("::ffff:10.0.0.7")]);
        var connector = new RecordingConnector();
        var policy = new PublicAddressPolicy(Options);
        using var meterFactory = new UnexportedMeterFactory();
        using var http = new HttpClient(SafeWebsiteHttpClient.CreateHandler(resolver, connector, policy, Options, meterFactory));
        var client = new SafeWebsiteHttpClient(http, Options);
        var origin = WebsiteOrigin.Parse("https://Shop.Example.com./about");
        var cancellationToken = TestContext.Current.CancellationToken;

        // The validated address is reached; the server end closes during the handshake.
        await Should.ThrowAsync<HttpRequestException>(() => client.GetAsync(origin.Robots, "text/plain", 1024, cancellationToken));

        // The host now resolves to loopback, then to a mix: neither resolution is connected to.
        var rebound = await Should.ThrowAsync<HttpRequestException>(() => client.GetAsync(origin.Homepage, "text/html", 1024, cancellationToken));
        rebound.InnerException.ShouldBeOfType<WebsiteAddressRefusedException>();
        var mixed = await Should.ThrowAsync<HttpRequestException>(() => client.GetAsync(origin.Homepage, "text/html", 1024, cancellationToken));
        mixed.InnerException.ShouldBeOfType<WebsiteAddressRefusedException>();

        resolver.Hosts.ShouldBe(["shop.example.com", "shop.example.com", "shop.example.com"]);
        connector.Endpoints.ShouldBe([new IPEndPoint(PublicV4, 443)]);

        // The TLS ClientHello sent to the pinned address names the original host (SNI), not the address.
        var hello = connector.Streams.ShouldHaveSingleItem().Written;
        hello[0].ShouldBe((byte)0x16);
        Encoding.ASCII.GetString(hello).ShouldContain("shop.example.com");
        Encoding.ASCII.GetString(hello).ShouldNotContain("93.184.215.14");
    }

    [Fact]
    public async Task SafeWebsiteHttpClient_AnonymousRequest_DisablesCredentialsCookiesProxyRedirectsAndRetries()
    {
        using var meterFactory = new UnexportedMeterFactory();
        using var handler = SafeWebsiteHttpClient.CreateHandler(
            new ScriptedResolver(), new RecordingConnector(), new PublicAddressPolicy(Options), Options, meterFactory);

        handler.AllowAutoRedirect.ShouldBeFalse();
        handler.UseCookies.ShouldBeFalse();
        handler.UseProxy.ShouldBeFalse();
        handler.Proxy.ShouldBeNull();
        handler.Credentials.ShouldBeNull();
        handler.DefaultProxyCredentials.ShouldBeNull();
        handler.PreAuthenticate.ShouldBeFalse();
        handler.AutomaticDecompression.ShouldBe(DecompressionMethods.None);
        handler.ActivityHeadersPropagator.ShouldBeNull();
        handler.MaxResponseHeadersLength.ShouldBe(SocialDiscoveryOptions.MaxResponseHeaderBytes / 1024);
        handler.ConnectCallback.ShouldNotBeNull();
        handler.SslOptions.TargetHost.ShouldBeNull();
        handler.SslOptions.ClientCertificates.ShouldBeNull();
        handler.SslOptions.LocalCertificateSelectionCallback.ShouldBeNull();
        handler.SslOptions.RemoteCertificateValidationCallback.ShouldBeNull();

        var cancellationToken = TestContext.Current.CancellationToken;
        var origin = WebsiteOrigin.Parse("https://example.com/");

        // A redirect is reported, not followed; a failure is not retried; only the identity headers go out.
        var statuses = new Queue<HttpStatusCode>([HttpStatusCode.Found, HttpStatusCode.ServiceUnavailable]);
        var scripted = new ScriptedHandler(_ =>
        {
            var response = new HttpResponseMessage(statuses.Dequeue());
            response.Headers.Location = new Uri("https://internal.example/");
            return response;
        });
        var client = new SafeWebsiteHttpClient(new HttpClient(scripted), Options);

        var redirect = await client.GetAsync(origin.Robots, "text/plain", 1024, cancellationToken);
        redirect.StatusCode.ShouldBe(HttpStatusCode.Found);
        redirect.Body.ShouldBeEmpty();
        var unavailable = await client.GetAsync(origin.Homepage, "text/html", 1024, cancellationToken);
        unavailable.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);

        scripted.Sent.Count.ShouldBe(2);
        scripted.Sent.Select(sent => sent.Uri.ToString()).ShouldBe(["https://example.com/robots.txt", "https://example.com/"]);
        foreach (var sent in scripted.Sent)
        {
            sent.Method.ShouldBe(HttpMethod.Get);
            sent.Headers.Keys.Order(StringComparer.Ordinal).ShouldBe(["Accept", "Accept-Encoding", "User-Agent"]);
            sent.Headers["User-Agent"].ShouldBe(SafeWebsiteHttpClient.UserAgent);
            sent.Headers["Accept-Encoding"].ShouldBe("identity");
        }

        // The body is read to the limit plus one byte, whatever Content-Length claims; headers are bounded too.
        (await Fetch(new LyingLengthContent(new byte[11], claimedLength: 4), 10)).ExceededLimit.ShouldBeTrue();
        var exact = await Fetch(new ByteArrayContent(Encoding.ASCII.GetBytes("0123456789")), 10);
        exact.ExceededLimit.ShouldBeFalse();
        Encoding.ASCII.GetString(exact.Body).ShouldBe("0123456789");

        var bloated = new ByteArrayContent([]);
        bloated.Headers.Add("X-Padding", new string('a', SocialDiscoveryOptions.MaxResponseHeaderBytes));
        (await Fetch(bloated, 10)).ExceededLimit.ShouldBeTrue();

        // A compressed answer is passed on as is, never decompressed.
        var gzip = new ByteArrayContent([1, 2, 3]);
        gzip.Headers.ContentEncoding.Add("gzip");
        var compressed = await Fetch(gzip, 10);
        compressed.ContentEncodings.ShouldBe(["gzip"]);
        compressed.Body.ShouldBe(new byte[] { 1, 2, 3 });

        async Task<WebsiteResponse> Fetch(HttpContent content, int maxBytes)
        {
            var single = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            return await new SafeWebsiteHttpClient(new HttpClient(single), Options)
                .GetAsync(origin.Homepage, "text/html", maxBytes, cancellationToken);
        }
    }

    private sealed class ScriptedResolver(params IReadOnlyList<IPAddress>[] answers) : IWebsiteAddressResolver
    {
        private int _next;

        public List<string> Hosts { get; } = [];

        public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken)
        {
            Hosts.Add(host);
            return Task.FromResult(answers[_next++]);
        }
    }

    private sealed class RecordingConnector : IWebsiteConnector
    {
        public List<IPEndPoint> Endpoints { get; } = [];

        public List<ClosingStream> Streams { get; } = [];

        public Task<Stream> ConnectAsync(IPEndPoint endpoint, CancellationToken cancellationToken)
        {
            Endpoints.Add(endpoint);
            var stream = new ClosingStream();
            Streams.Add(stream);
            return Task.FromResult<Stream>(stream);
        }
    }

    /// <summary>A server end that records what the client writes and closes at its first read.</summary>
    private sealed class ClosingStream : Stream
    {
        private readonly MemoryStream _written = new();

        public byte[] Written => _written.ToArray();

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count) => 0;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ValueTask.FromResult(0);

        public override void Write(byte[] buffer, int offset, int count) => _written.Write(buffer, offset, count);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            _written.Write(buffer.Span);
            return ValueTask.CompletedTask;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();
    }

    /// <summary>Content whose Content-Length understates its body.</summary>
    private sealed class LyingLengthContent : HttpContent
    {
        private readonly byte[] _body;

        public LyingLengthContent(byte[] body, long claimedLength)
        {
            _body = body;
            Headers.ContentLength = claimedLength;
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(_body).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
