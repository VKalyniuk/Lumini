using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-014, rules 5 to 9 and 11: robots, then the homepage, composed over a scripted transport
// and a manual clock - no DNS, no network.
public sealed class WebsiteSocialDiscoveryTests
{
    private const string Origin = "https://shop.example.com";

    private const string Homepage = "https://shop.example.com/";

    private static readonly DateTimeOffset Start = new(2026, 11, 6, 9, 30, 15, TimeSpan.Zero);

    [Fact]
    public async Task WebsiteSocialDiscovery_DeadlineCancellationOrSizeOverflow_StopsWithinBoundedAttempt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        // The deadline passes while robots.txt is under way: the request is abandoned, nothing more is sent.
        var clock = new ManualClock(Start);
        var hanging = new Fixture(clock: clock, answer: async (_, token) =>
        {
            clock.Advance(TimeSpan.FromSeconds(11));
            await Task.Delay(Timeout.Infinite, token);
            return Text(HttpStatusCode.OK, "", "text/plain");
        });
        var timedOut = await hanging.Discovery.DiscoverAsync(Input(), cancellationToken);
        ShouldBeFailed(timedOut, SocialDiscoveryReason.Timeout, inspectedHomepage: null);
        hanging.Paths.ShouldBe(["/robots.txt"]);

        // A deadline already passed sends nothing.
        var late = new Fixture(clock: new ManualClock(Start));
        var expired = await late.Discovery.DiscoverAsync(Input(Start.AddSeconds(-1)), cancellationToken);
        ShouldBeFailed(expired, SocialDiscoveryReason.Timeout, inspectedHomepage: null);
        late.Paths.ShouldBeEmpty();

        // The caller's cancellation is propagated, never turned into a result.
        using var caller = new CancellationTokenSource();
        var cancelled = new Fixture(answer: async (_, token) =>
        {
            await caller.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);
            return Text(HttpStatusCode.OK, "", "text/plain");
        });
        await Should.ThrowAsync<OperationCanceledException>(() => cancelled.Discovery.DiscoverAsync(Input(), caller.Token));

        // An oversized robots.txt stops before the homepage; an oversized homepage stops the inspection.
        var options = Options(robotsBytes: 32, homepageBytes: 64);
        var bigRobots = new Fixture(options, answer: Answer(robots: Text(HttpStatusCode.OK, new string('#', 33), "text/plain")));
        ShouldBeFailed(await bigRobots.Discovery.DiscoverAsync(Input(), cancellationToken), SocialDiscoveryReason.SizeLimit, inspectedHomepage: null);
        bigRobots.Paths.ShouldBe(["/robots.txt"]);

        var bigPage = new Fixture(options, answer: Answer(home: Text(HttpStatusCode.OK, new string('x', 65), "text/html")));
        ShouldBeFailed(await bigPage.Discovery.DiscoverAsync(Input(), cancellationToken), SocialDiscoveryReason.SizeLimit, Homepage);
        bigPage.Paths.ShouldBe(["/robots.txt", "/"]);
    }

    [Fact]
    public async Task WebsiteSocialDiscovery_UnsupportedResponseOrRedirect_DoesNotReportAbsence()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        const string html = "<a href=\"https://instagram.com/acme\">ig</a>";

        HttpResponseMessage Redirect()
        {
            var response = new HttpResponseMessage(HttpStatusCode.MovedPermanently);
            response.Headers.Location = new Uri("https://elsewhere.example/");
            return response;
        }

        HttpResponseMessage Gzip()
        {
            var response = Text(HttpStatusCode.OK, html, "text/html");
            response.Content.Headers.ContentEncoding.Add("gzip");
            return response;
        }

        HttpResponseMessage InvalidUtf8()
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([0x3C, 0x61, 0xC3, 0x28, 0x3E]) };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/html");
            return response;
        }

        var cases = new (string Name, Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Answer, SocialDiscoveryReason Reason, string? Inspected)[]
        {
            ("robots redirect", Answer(robots: Redirect()), SocialDiscoveryReason.RedirectRefused, null),
            ("robots server error", Answer(robots: Text(HttpStatusCode.InternalServerError, "", "text/plain")), SocialDiscoveryReason.FetchFailed, null),
            ("robots as html", Answer(robots: Text(HttpStatusCode.OK, "<html></html>", "text/html")), SocialDiscoveryReason.UnsupportedContent, null),
            ("homepage redirect", Answer(home: Redirect()), SocialDiscoveryReason.RedirectRefused, Homepage),
            ("homepage not found", Answer(home: Text(HttpStatusCode.NotFound, html, "text/html")), SocialDiscoveryReason.FetchFailed, Homepage),
            ("homepage json", Answer(home: Text(HttpStatusCode.OK, html, "application/json")), SocialDiscoveryReason.UnsupportedContent, Homepage),
            ("homepage latin-1", Answer(home: Text(HttpStatusCode.OK, html, "text/html", "iso-8859-1")), SocialDiscoveryReason.UnsupportedContent, Homepage),
            ("homepage gzip", Answer(home: Gzip()), SocialDiscoveryReason.UnsupportedContent, Homepage),
            ("homepage invalid utf-8", Answer(home: InvalidUtf8()), SocialDiscoveryReason.UnsupportedContent, Homepage),
            ("homepage unreadable markup", Answer(home: Text(HttpStatusCode.OK, html + "<!-- open", "text/html")), SocialDiscoveryReason.ParseFailed, Homepage),
            ("transport failure", (_, _) => throw new HttpRequestException("TLS failed"), SocialDiscoveryReason.FetchFailed, null),
            ("refused address", (_, _) => throw new HttpRequestException("refused", new WebsiteAddressRefusedException()), SocialDiscoveryReason.FetchFailed, null),
            ("header limit", (_, _) => throw new HttpRequestException(HttpRequestError.ConfigurationLimitExceeded), SocialDiscoveryReason.SizeLimit, null),
        };

        foreach (var (name, answer, reason, inspected) in cases)
        {
            var fixture = new Fixture(answer: answer);
            var result = await fixture.Discovery.DiscoverAsync(Input(), cancellationToken);

            ShouldBeFailed(result, reason, inspected, name);
            fixture.Paths.Count.ShouldBeLessThanOrEqualTo(2, name);
        }

        // A disabled feature or an origin off the allowlist is not checked, and nothing is fetched.
        var disabled = new Fixture(new SocialDiscoveryOptions { AllowedOrigins = [Origin] });
        var off = await disabled.Discovery.DiscoverAsync(Input(), cancellationToken);
        off.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
        off.Reason.ShouldBe(SocialDiscoveryReason.FeatureDisabled);
        off.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.NotChecked);
        disabled.Paths.ShouldBeEmpty();

        var unlisted = new Fixture();
        var other = await unlisted.Discovery.DiscoverAsync(Input(url: "https://www.shop.example.com/"), cancellationToken);
        other.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
        other.Reason.ShouldBe(SocialDiscoveryReason.OriginNotAllowed);
        other.InspectedHomepage.ShouldBeNull();
        unlisted.Paths.ShouldBeEmpty();

        // A malformed URL is refused before any request, with a message that does not echo it.
        var malformed = new Fixture();
        var refused = await Should.ThrowAsync<ArgumentException>(
            () => malformed.Discovery.DiscoverAsync(Input(url: "http://user:secret@shop.example.com:8443/"), cancellationToken));
        refused.Message.ShouldNotContain("secret");
        malformed.Paths.ShouldBeEmpty();
    }

    [Fact]
    public async Task WebsiteSocialDiscovery_RobotsRefusal_DoesNotFetchHomepage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var cases = new (HttpResponseMessage Robots, SocialDiscoveryReason Reason)[]
        {
            (Text(HttpStatusCode.Forbidden, "", "text/plain"), SocialDiscoveryReason.RobotsDenied),
            (Text(HttpStatusCode.Unauthorized, "", "text/plain"), SocialDiscoveryReason.RobotsDenied),
            (Text(HttpStatusCode.OK, "User-agent: *\nDisallow: /private\nAllow: /\n", "text/plain"), SocialDiscoveryReason.RobotsDenied),
            (Text(HttpStatusCode.OK, "User-agent: luminileadgen\nDisallow: /\n\nUser-agent: *\nDisallow:\n", "text/plain"), SocialDiscoveryReason.RobotsDenied),
            (Text(HttpStatusCode.OK, "User-agent: *\nCrawl-delay: 5\n", "text/plain"), SocialDiscoveryReason.UnsupportedRobots),
        };

        foreach (var (robots, reason) in cases)
        {
            var fixture = new Fixture(answer: Answer(robots: robots));
            var result = await fixture.Discovery.DiscoverAsync(Input(), cancellationToken);

            result.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
            result.Reason.ShouldBe(reason);
            result.InspectedHomepage.ShouldBeNull();
            result.CheckedAt.ShouldBeNull();
            result.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.NotChecked && platform.Candidates.Count == 0);
            fixture.Paths.ShouldBe(["/robots.txt"]);
        }
    }

    [Fact]
    public async Task WebsiteSocialDiscovery_ValidHomepage_SeparatesFoundFromHomepageOnlyNotFound()
    {
        const string html =
            "<!doctype html><html><head><title>Shop</title><base href=\"https://evil.example/\"></head><body>" +
            "<a href=\"https://www.instagram.com/acme.shop/?igsh=1\">Instagram</a>" +
            "<a href='//m.facebook.com/AcmeShop#reviews'>Facebook</a>" +
            "<a href=\"https://www.linkedin.com/in/jane-doe\">Owner</a>" +
            "<a href=\"https://twitter.com/acme\">X</a>" +
            "<a href=\"/menu\">Menu</a>" +
            "<script>var s = '<a href=\"https://youtube.com/@Hidden\">';</script>" +
            "</body></html>";
        var clock = new ManualClock(Start);
        var fixture = new Fixture(
            clock: clock,
            answer: Answer(
                robots: Text(HttpStatusCode.NotFound, "", "text/html"),
                home: Bytes(HttpStatusCode.OK, [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(html)], "text/html", "utf-8")));

        var result = await fixture.Discovery.DiscoverAsync(Input(url: "https://Shop.Example.com./menu?table=4#top"), TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(SocialDiscoveryOutcome.Completed);
        result.Reason.ShouldBe(SocialDiscoveryReason.None);
        result.InspectedHomepage.ShouldBe(Homepage);
        result.CheckedAt.ShouldBe(Start);
        result.Platforms.Select(platform => platform.Platform).ShouldBe(
            [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube]);

        Check(result, SocialPlatform.Instagram).Status.ShouldBe(SocialCheckStatus.Found);
        Check(result, SocialPlatform.Instagram).Candidates.ShouldBe(["https://instagram.com/acme.shop"]);
        Check(result, SocialPlatform.Facebook).Status.ShouldBe(SocialCheckStatus.Found);
        Check(result, SocialPlatform.Facebook).Candidates.ShouldBe(["https://facebook.com/AcmeShop"]);

        // A personal profile, another platform and a link inside a script are not evidence: the
        // platforms without a supported link on this homepage are not found - here, not anywhere.
        Check(result, SocialPlatform.LinkedIn).Status.ShouldBe(SocialCheckStatus.NotFound);
        Check(result, SocialPlatform.LinkedIn).Candidates.ShouldBeEmpty();
        Check(result, SocialPlatform.YouTube).Status.ShouldBe(SocialCheckStatus.NotFound);
        Check(result, SocialPlatform.YouTube).Candidates.ShouldBeEmpty();

        // Robots first, then the root page only - the submitted path, query and fragment are discarded.
        fixture.Sent.Select(request => request.Uri.AbsoluteUri).ShouldBe(["https://shop.example.com/robots.txt", Homepage]);
    }

    [Fact]
    public async Task WebsiteSocialDiscovery_DuplicateOrExcessLinks_DeduplicatesOrdersAndMarksTruncation()
    {
        var links = new StringBuilder();
        foreach (var name in new[] { "k9", "k1", "Zed", "k5", "k3", "k8", "k2", "k7", "k4", "k6" })
            links.Append($"<a href=\"https://instagram.com/{name}\">{name}</a>");

        // Aliases of links already seen: www host, http, trailing slash, query and fragment.
        links.Append("<a href=\"http://www.instagram.com/k1/\">again</a>");
        links.Append("<a href=\"https://instagram.com/Zed?utm_source=site#footer\">again</a>");
        links.Append("<a href=\"https://www.youtube.com/@AcmeTV\">yt</a><a href=\"https://youtube.com/@AcmeTV/\">yt</a>");
        links.Append("<a href=\"https://facebook.com/acme\">fb</a><a href=\"https://facebook.com/Acme\">fb</a>");

        var fixture = new Fixture(answer: Answer(home: Text(HttpStatusCode.OK, $"<body>{links}</body>", "text/html")));
        var result = await fixture.Discovery.DiscoverAsync(Input(), TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(SocialDiscoveryOutcome.Completed);

        // Eleven distinct Instagram profiles: the first eight in ordinal order, and the flag.
        var instagram = Check(result, SocialPlatform.Instagram);
        instagram.Status.ShouldBe(SocialCheckStatus.Found);
        instagram.Candidates.ShouldBe(
        [
            "https://instagram.com/Zed",
            "https://instagram.com/k1",
            "https://instagram.com/k2",
            "https://instagram.com/k3",
            "https://instagram.com/k4",
            "https://instagram.com/k5",
            "https://instagram.com/k6",
            "https://instagram.com/k7",
        ]);
        instagram.Truncated.ShouldBeTrue();

        // Paths keep their case, so these are two profiles; aliases of one profile count once.
        var facebook = Check(result, SocialPlatform.Facebook);
        facebook.Candidates.ShouldBe(["https://facebook.com/Acme", "https://facebook.com/acme"]);
        facebook.Truncated.ShouldBeFalse();
        var youtube = Check(result, SocialPlatform.YouTube);
        youtube.Candidates.ShouldBe(["https://youtube.com/@AcmeTV"]);
        youtube.Truncated.ShouldBeFalse();
        Check(result, SocialPlatform.LinkedIn).Truncated.ShouldBeFalse();
    }

    [Fact]
    public async Task WebsiteSocialDiscovery_ResultsAndDiagnostics_DoNotPersistOrLogUrlsBodiesOrCredentials()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        const string html = "<body><p>SECRET-BODY-MARKER</p><a href=\"https://instagram.com/acme\">ig</a></body>";
        string[] forbidden = ["shop.example.com", "private-path", "token", "SECRET-BODY-MARKER", "robots", "instagram", "https://"];

        // A completed and a failing inspection each log one line of codes and counts only.
        var logs = new CapturingLoggerProvider();
        var completed = new Fixture(logs: logs, answer: Answer(home: Text(HttpStatusCode.OK, html, "text/html")));
        var result = await completed.Discovery.DiscoverAsync(Input(url: "https://shop.example.com/private-path?token=abc"), cancellationToken);

        var failing = new Fixture(logs: logs, answer: (_, _) => throw new HttpRequestException("No such host is known. (shop.example.com:443)"));
        await failing.Discovery.DiscoverAsync(Input(url: "https://shop.example.com/private-path?token=abc"), cancellationToken);

        logs.Entries.Count.ShouldBe(2);
        logs.Entries[0].Message.ShouldContain("Completed");
        logs.Entries[1].Message.ShouldContain("FetchFailed");
        foreach (var (_, message) in logs.Entries)
            forbidden.ShouldAllBe(text => !message.Contains(text, StringComparison.OrdinalIgnoreCase));

        // The result carries the canonical homepage and candidates only - no submitted path, query or body.
        result.InspectedHomepage.ShouldBe(Homepage);
        result.Platforms.SelectMany(platform => platform.Candidates).ShouldBe(["https://instagram.com/acme"]);
        result.ToString().ShouldNotContain("private-path");
        result.ToString().ShouldNotContain("SECRET-BODY-MARKER");

        // Requests are anonymous: no credential, cookie or referrer, only the product's user agent.
        completed.Sent.ShouldAllBe(request =>
            !request.Headers.ContainsKey("Authorization")
            && !request.Headers.ContainsKey("Cookie")
            && !request.Headers.ContainsKey("Referer")
            && request.Headers["User-Agent"] == SafeWebsiteHttpClient.UserAgent);

        // Nothing to persist into: the inspection depends on no database, repository or cache.
        typeof(WebsiteSocialDiscovery).GetConstructors().ShouldHaveSingleItem().GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ShouldBe([typeof(SafeWebsiteHttpClient), typeof(SocialDiscoveryOptions), typeof(TimeProvider), typeof(ILogger<WebsiteSocialDiscovery>)]);

        // As composed: no HttpClientFactory logging (it writes request URLs) and no retrying handler.
        using var host = ComposedHost();
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IWebsiteSocialDiscovery>().ShouldBeOfType<WebsiteSocialDiscovery>();
        host.Services.GetRequiredService<ISocialDiscoveryAdmission>()
            .ShouldBeSameAs(host.Services.GetRequiredService<ISocialDiscoveryAdmission>());
        host.Services.GetRequiredService<SocialDiscoveryOptions>().Enabled.ShouldBeFalse();
        host.Services.GetRequiredService<SocialDiscoveryOptions>().AllowedOrigins.ShouldBeEmpty();

        var chain = Handlers(host.Services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(SafeWebsiteHttpClient.HttpClientName));
        chain.ShouldNotContain(handler => handler is ResilienceHandler);
        chain.ShouldNotContain(handler => handler.GetType().Namespace == "Microsoft.Extensions.Http.Logging");
        var primary = chain[^1].ShouldBeOfType<SocketsHttpHandler>();
        primary.AllowAutoRedirect.ShouldBeFalse();
        primary.UseCookies.ShouldBeFalse();
        primary.ConnectCallback.ShouldNotBeNull();
        host.Services.GetRequiredService<IHttpClientFactory>().CreateClient(SafeWebsiteHttpClient.HttpClientName)
            .Timeout.ShouldBe(SocialDiscoveryOptions.MaxTimeout);
    }

    private static IHost ComposedHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:leadgensearch"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=leadgensearch",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672",
        });
        builder.Services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());
        builder.AddInfrastructure();
        return builder.Build();
    }

    private static List<HttpMessageHandler> Handlers(HttpMessageHandler handler)
    {
        var chain = new List<HttpMessageHandler>();
        for (HttpMessageHandler? current = handler; current is not null; current = (current as DelegatingHandler)?.InnerHandler)
            chain.Add(current);

        return chain;
    }

    private static SocialDiscoveryOptions Options(int robotsBytes = SocialDiscoveryOptions.MaxRobotsBytes, int homepageBytes = SocialDiscoveryOptions.MaxHomepageBytes) =>
        new() { Enabled = true, AllowedOrigins = [Origin], RobotsBytes = robotsBytes, HomepageBytes = homepageBytes };

    private static SocialDiscoveryInput Input(DateTimeOffset? deadline = null, string url = "https://shop.example.com/") =>
        SocialDiscoveryInput.Create(url, deadline ?? Start.AddSeconds(10));

    private static SocialPlatformCheck Check(SocialDiscoveryResult result, SocialPlatform platform) =>
        result.Platforms.Single(check => check.Platform == platform);

    private static void ShouldBeFailed(SocialDiscoveryResult result, SocialDiscoveryReason reason, string? inspectedHomepage, string? because = null)
    {
        result.Outcome.ShouldBe(SocialDiscoveryOutcome.Failed, because);
        result.Reason.ShouldBe(reason, because);
        result.InspectedHomepage.ShouldBe(inspectedHomepage, because);
        result.CheckedAt.ShouldBeNull(because);
        result.Platforms.Count.ShouldBe(4, because);
        result.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.Failed && platform.Candidates.Count == 0, because);
    }

    /// <summary>Answers robots.txt with <paramref name="robots"/> (an empty policy if null) and the root page with <paramref name="home"/>.</summary>
    private static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Answer(
        HttpResponseMessage? robots = null,
        HttpResponseMessage? home = null) =>
        (request, _) => Task.FromResult(request.RequestUri!.AbsolutePath == "/robots.txt"
            ? robots ?? Text(HttpStatusCode.OK, "User-agent: *\nDisallow:\n", "text/plain")
            : home ?? Text(HttpStatusCode.OK, "<body></body>", "text/html"));

    private static HttpResponseMessage Text(HttpStatusCode status, string body, string mediaType, string? charset = null) =>
        Bytes(status, Encoding.UTF8.GetBytes(body), mediaType, charset);

    private static HttpResponseMessage Bytes(HttpStatusCode status, byte[] body, string mediaType, string? charset = null)
    {
        var response = new HttpResponseMessage(status) { Content = new ByteArrayContent(body) };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType) { CharSet = charset };
        return response;
    }

    /// <summary>A discovery over a scripted transport, recording what it sent.</summary>
    private sealed class Fixture
    {
        private readonly AsyncScriptedHandler _handler;

        public Fixture(
            SocialDiscoveryOptions? options = null,
            ManualClock? clock = null,
            CapturingLoggerProvider? logs = null,
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? answer = null)
        {
            options ??= Options();
            _handler = new AsyncScriptedHandler(answer ?? Answer());
            var client = new SafeWebsiteHttpClient(new HttpClient(_handler), options);
            Discovery = new WebsiteSocialDiscovery(
                client,
                options,
                clock ?? new ManualClock(Start),
                (logs ?? new CapturingLoggerProvider()).CreateLogger<WebsiteSocialDiscovery>());
        }

        public WebsiteSocialDiscovery Discovery { get; }

        public List<ScriptedHandler.SentRequest> Sent => _handler.Sent;

        public List<string> Paths => [.. _handler.Sent.Select(request => request.Uri.AbsolutePath)];
    }

    private sealed class AsyncScriptedHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        public List<ScriptedHandler.SentRequest> Sent { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add(new ScriptedHandler.SentRequest(
                request.Method,
                request.RequestUri!,
                request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value)),
                string.Empty));

            return answer(request, cancellationToken);
        }
    }

    /// <summary>A clock that moves only when told, and fires its timers when it passes them.</summary>
    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        private readonly List<ManualTimer> _timers = [];
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public override long GetTimestamp() => _now.UtcTicks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, callback, state);
            timer.Change(dueTime, period);
            lock (_timers)
                _timers.Add(timer);
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            _now += by;
            ManualTimer[] due;
            lock (_timers)
                due = [.. _timers.Where(timer => timer.Due is { } at && at <= _now)];
            foreach (var timer in due)
                timer.Fire();
        }

        private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
        {
            public DateTimeOffset? Due { get; private set; }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : clock._now + dueTime;
                return true;
            }

            public void Fire()
            {
                Due = null;
                callback(state);
            }

            public void Dispose() => Due = null;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
