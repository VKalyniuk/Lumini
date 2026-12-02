using System.Text;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// Inspects one allowed website's <c>robots.txt</c>, then its root page, for social profile links
/// (spec LG-014, rules 3 to 9 and 11): at most two sequential requests, both within the input's one
/// deadline.
/// </summary>
/// <remarks>
/// <para>
/// A malformed URL is refused with <see cref="WebsiteOrigin.InvalidUrlMessage"/> before anything
/// else. A disabled feature or an origin not on the allowlist is not checked, without a request. A
/// <c>robots.txt</c> that refuses or that this reader cannot decide stops before the homepage. Every
/// redirect, timeout, transport failure, oversized or unsupported answer and unreadable markup is a
/// failure; only a whole homepage read with no supported link is reported as not found.
/// </para>
/// <para>
/// Nothing is kept after the call returns. The one log line names the outcome, the reason, the
/// duration and the counts - never a URL, a host, a body or an exception message.
/// </para>
/// </remarks>
internal sealed class WebsiteSocialDiscovery(
    SafeWebsiteHttpClient client,
    SocialDiscoveryOptions options,
    TimeProvider time,
    ILogger<WebsiteSocialDiscovery> logger) : IWebsiteSocialDiscovery
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly SocialPlatform[] Platforms =
        [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube];

    public async Task<SocialDiscoveryResult> DiscoverAsync(SocialDiscoveryInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var origin = WebsiteOrigin.Parse(input.WebsiteUrl);

        var started = time.GetTimestamp();
        var attempt = new Attempt();
        var result = await InspectAsync(origin, input.Deadline, attempt, cancellationToken);

        logger.LogInformation(
            "Social discovery finished: {Outcome}/{Reason} in {ElapsedMs} ms, {Requests} requests, {Candidates} candidates.",
            result.Outcome,
            result.Reason,
            (long)time.GetElapsedTime(started).TotalMilliseconds,
            attempt.Requests,
            result.Platforms.Sum(platform => platform.Candidates.Count));

        return result;
    }

    private async Task<SocialDiscoveryResult> InspectAsync(
        WebsiteOrigin origin,
        DateTimeOffset deadline,
        Attempt attempt,
        CancellationToken cancellationToken)
    {
        if (!options.Enabled || options.AllowedOrigins.Length == 0)
            return SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.FeatureDisabled);
        if (!origin.IsAllowedBy(options.AllowedOrigins))
            return SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.OriginNotAllowed);

        cancellationToken.ThrowIfCancellationRequested();
        var remaining = deadline - time.GetUtcNow();
        if (remaining <= TimeSpan.Zero)
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.Timeout);

        using var timeout = new CancellationTokenSource(remaining, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        var homepage = origin.Homepage.AbsoluteUri;
        string? inspected = null;

        try
        {
            attempt.Requests++;
            var robots = await client.GetAsync(origin.Robots, "text/plain", options.RobotsBytes, linked.Token);
            var refusal = RobotsRefusal(robots);
            if (refusal is not null)
                return refusal;

            inspected = homepage;
            attempt.Requests++;
            var page = await client.GetAsync(origin.Homepage, "text/html", options.HomepageBytes, linked.Token);
            return Inspect(page, origin, homepage);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            // The deadline passed, or the client's own timeout did.
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.Timeout, inspected);
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.SizeLimit, inspected);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            // DNS, a refused address, TLS or the connection: the message may name the host, so it is dropped.
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.FetchFailed, inspected);
        }
    }

    /// <summary>The result that stops before the homepage, or <c>null</c> when it may be fetched.</summary>
    private static SocialDiscoveryResult? RobotsRefusal(WebsiteResponse robots)
    {
        var failure = AnswerFailure(robots);
        if (failure is not null)
            return SocialDiscoveryResult.Failed(failure.Value);

        string? body = null;
        if (robots.IsSuccess)
        {
            if ((robots.MediaType is not null && !IsMediaType(robots.MediaType, "text/plain"))
                || !TryDecode(robots, out body))
            {
                return SocialDiscoveryResult.Failed(SocialDiscoveryReason.UnsupportedContent);
            }
        }

        return ConservativeRobotsPolicy.Decide(robots.StatusCode, body) switch
        {
            RobotsVerdict.Allowed => null,
            RobotsVerdict.Denied => SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.RobotsDenied),
            RobotsVerdict.Unsupported => SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.UnsupportedRobots),
            _ => SocialDiscoveryResult.Failed(SocialDiscoveryReason.FetchFailed),
        };
    }

    private SocialDiscoveryResult Inspect(WebsiteResponse page, WebsiteOrigin origin, string homepage)
    {
        var failure = AnswerFailure(page);
        if (failure is not null)
            return SocialDiscoveryResult.Failed(failure.Value, homepage);
        if (!page.IsSuccess)
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.FetchFailed, homepage);
        if (page.MediaType is null || !IsMediaType(page.MediaType, "text/html") || !TryDecode(page, out var html))
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.UnsupportedContent, homepage);
        if (!HomepageLinkTokenizer.TryExtract(html, origin.Homepage, out var links))
            return SocialDiscoveryResult.Failed(SocialDiscoveryReason.ParseFailed, homepage);

        // Every link of the whole document is judged before anything is reported.
        var observed = Platforms.ToDictionary(platform => platform, _ => new SortedSet<string>(StringComparer.Ordinal));
        foreach (var link in links)
        {
            if (SocialProfileLinks.TryNormalize(link, out var platform, out var canonical))
                observed[platform].Add(canonical);
        }

        var checks = Platforms
            .Select(platform =>
            {
                var found = observed[platform];
                return new SocialPlatformCheck(
                    platform,
                    found.Count > 0 ? SocialCheckStatus.Found : SocialCheckStatus.NotFound,
                    [.. found.Take(SocialDiscoveryResult.MaxCandidatesPerPlatform)],
                    Truncated: found.Count > SocialDiscoveryResult.MaxCandidatesPerPlatform);
            })
            .ToList();

        return SocialDiscoveryResult.Completed(homepage, time.GetUtcNow(), checks);
    }

    /// <summary>The failure an answer is regardless of its body: too large, or a redirect.</summary>
    private static SocialDiscoveryReason? AnswerFailure(WebsiteResponse response)
    {
        if (response.ExceededLimit)
            return SocialDiscoveryReason.SizeLimit;
        if ((int)response.StatusCode is >= 300 and <= 399)
            return SocialDiscoveryReason.RedirectRefused;
        return null;
    }

    private static bool IsMediaType(string mediaType, string expected) =>
        string.Equals(mediaType.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Decodes an uncompressed UTF-8 or ASCII body, dropping one leading UTF-8 byte order mark;
    /// any other content encoding or charset, or an invalid byte, is unsupported.
    /// </summary>
    private static bool TryDecode(WebsiteResponse response, out string text)
    {
        text = string.Empty;

        if (response.ContentEncodings.Any(encoding => !string.Equals(encoding.Trim(), "identity", StringComparison.OrdinalIgnoreCase)))
            return false;

        var charset = response.CharSet?.Trim().Trim('"');
        var ascii = string.Equals(charset, "us-ascii", StringComparison.OrdinalIgnoreCase)
            || string.Equals(charset, "ascii", StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(charset) && !ascii && !string.Equals(charset, "utf-8", StringComparison.OrdinalIgnoreCase))
            return false;

        ReadOnlySpan<byte> body = response.Body;
        if (body.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
            body = body[3..];
        if (ascii && body.ContainsAnyExceptInRange((byte)0x00, (byte)0x7F))
            return false;

        try
        {
            text = StrictUtf8.GetString(body);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>What one inspection did, for its log line.</summary>
    private sealed class Attempt
    {
        public int Requests { get; set; }
    }
}
