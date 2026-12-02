using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The pilot host's <see cref="IBusinessSource"/>: deterministic synthetic pages chosen by the
/// first word of the search's query, never a call to Google Places (spec LG-020, Contracts).
/// </summary>
/// <remarks>
/// <para>
/// The production handler builds the text query as <c>"&lt;Query&gt; in &lt;Location&gt;"</c>, so a
/// search whose query starts with one of the script names below runs that script, whatever its
/// location. A query that names no script, or a page token a script did not issue, throws
/// <see cref="ScriptedFixtureException"/>: the run fails visibly rather than fall back to anything.
/// </para>
/// <para>
/// Every business is synthetic: <c>pilot-</c> place ids, no personal contact, no phone but the
/// retention script's generated one, and
/// websites only under <see cref="ScriptedWebsiteSocialDiscovery.FixtureDomain"/>, which never
/// resolves. A fixture success shows the real pipeline around the port, never the Places adapter.
/// </para>
/// </remarks>
internal sealed class ScriptedBusinessSource(PilotCallObserver observer) : IBusinessSource
{
    /// <summary>One empty last page: a completed search with zero results.</summary>
    public const string ZeroResults = "pilot-zero";

    /// <summary>
    /// Two pages repeating place ids within and across pages, with every website case of social
    /// discovery: found, not found, homepage failure, an origin outside the allowlist and none.
    /// </summary>
    public const string DuplicatePages = "pilot-duplicates";

    /// <summary>One page, then a source failure on the second: a partial search, source unavailable.</summary>
    public const string PartialFailure = "pilot-partial";

    /// <summary>A source failure on the first page.</summary>
    public const string SourceError = "pilot-error";

    /// <summary>A page that never answers until the search's deadline or the request is cancelled.</summary>
    public const string DelayedCancellation = "pilot-delay";

    /// <summary>
    /// <see cref="PaginationPages"/> full pages, more than the default per-run caps let a search read.
    /// </summary>
    public const string Pagination = "pilot-pages";

    public const int PaginationPages = 5;

    /// <summary>
    /// One page of two businesses carrying the per-run sentinels of the retention check suite (spec
    /// LG-036, R1), derived from the nonce that is the query's second word; see <see cref="RetentionSentinels"/>.
    /// </summary>
    public const string Retention = RetentionSentinels.Script;

    /// <summary>
    /// One last page of two businesses for the quota suite (spec LG-038), its test call id the
    /// query's second word; every invocation is counted by <see cref="PilotCallObserver"/>.
    /// </summary>
    public const string QuotaPage = "pilot-quota";

    /// <summary>A source failure on the first page, its test call id the query's second word and counted like <see cref="QuotaPage"/>'s.</summary>
    public const string QuotaFailure = "pilot-quota-fail";

    /// <summary>
    /// <see cref="BudgetPageCount"/> full pages of unique businesses, each naming a next page, for the
    /// budgets suite (spec LG-040): more than a search's result and request caps let it read. Like
    /// every budget script, its test call id is the query's second word and each page is counted by
    /// <see cref="PilotCallObserver"/>.
    /// </summary>
    public const string BudgetPages = "pilot-budget-pages";

    /// <summary>
    /// <see cref="BudgetPageCount"/> full pages of the same businesses, each with a fresh page token:
    /// nothing after the first page adds a result.
    /// </summary>
    public const string BudgetDuplicates = "pilot-budget-duplicates";

    /// <summary>One full page of unique businesses, then a source failure on the second.</summary>
    public const string BudgetFailure = "pilot-budget-fail";

    /// <summary>A first page that never answers until the search's deadline or the request is cancelled.</summary>
    public const string BudgetDelay = "pilot-budget-delay";

    /// <summary>The pages <see cref="BudgetPages"/> and <see cref="BudgetDuplicates"/> offer.</summary>
    public const int BudgetPageCount = 4;

    public const string AttributionProvider = "Pilot Fixture Credit";

    public static readonly IReadOnlyList<string> Scripts =
    [
        ZeroResults, DuplicatePages, PartialFailure, SourceError, DelayedCancellation, Pagination, Retention, QuotaPage, QuotaFailure,
        BudgetPages, BudgetDuplicates, BudgetFailure, BudgetDelay,
    ];

    /// <summary>The scripts whose every invocation the observer counts by the test call id of their query.</summary>
    private static readonly IReadOnlyList<string> ObservedScripts =
        [QuotaPage, QuotaFailure, BudgetPages, BudgetDuplicates, BudgetFailure, BudgetDelay];

    private const string PageTokenSeparator = ":page:";

    public async Task<BusinessSourcePage> SearchAsync(
        BusinessSourceQuery query,
        string? pageToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var script = ScriptOf(query.TextQuery);
        var page = PageOf(script, pageToken);

        if (ObservedScripts.Contains(script))
        {
            return await observer.ObserveAsync(
                CallIdOf(script, query.TextQuery),
                () => ObservedAsync(script, page, query.PageSize, cancellationToken),
                cancellationToken);
        }

        switch (script)
        {
            case ZeroResults when page == 1:
                return new BusinessSourcePage([], NextPageToken: null);

            case DuplicatePages when page == 1:
                return new BusinessSourcePage(
                    [
                        Business(1, "pilot-dup-a", "Pilot Duplicate A", ScriptedWebsiteSocialDiscovery.FoundOrigin + "/", withCredit: true),
                        Business(2, "pilot-dup-b", "Pilot Duplicate B", ScriptedWebsiteSocialDiscovery.NotFoundOrigin + "/"),
                        Business(3, "pilot-dup-a", "Pilot Duplicate A", ScriptedWebsiteSocialDiscovery.FoundOrigin + "/", withCredit: true),
                        Business(4, "pilot-dup-c", "Pilot Duplicate C", website: null),
                    ],
                    TokenOf(script, 2));

            case DuplicatePages when page == 2:
                return new BusinessSourcePage(
                    [
                        Business(1, "pilot-dup-b", "Pilot Duplicate B", ScriptedWebsiteSocialDiscovery.NotFoundOrigin + "/"),
                        Business(2, "pilot-dup-d", "Pilot Duplicate D", ScriptedWebsiteSocialDiscovery.HomepageFailureOrigin + "/"),
                        Business(3, "pilot-dup-e", "Pilot Duplicate E", ScriptedWebsiteSocialDiscovery.UnlistedOrigin + "/"),
                    ],
                    NextPageToken: null);

            case PartialFailure when page == 1:
                return new BusinessSourcePage(
                    [
                        Business(1, "pilot-partial-a", "Pilot Partial A", website: null),
                        Business(2, "pilot-partial-b", "Pilot Partial B", website: null),
                    ],
                    TokenOf(script, 2));

            case PartialFailure when page == 2:
            case SourceError when page == 1:
                throw new BusinessSourceUnavailableException(
                    string.Create(CultureInfo.InvariantCulture, $"Scripted source failure ({script}, page {page})."));

            case DelayedCancellation when page == 1:
                // Ends only by cancellation: the search's deadline stops it as a timeout, the
                // request's own cancellation stores nothing.
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                throw new ScriptedFixtureException("The delayed script ended without being cancelled.");

            case Pagination when page <= PaginationPages:
                return new BusinessSourcePage(
                    [.. Enumerable.Range(1, query.PageSize).Select(position => Business(
                        position,
                        string.Create(CultureInfo.InvariantCulture, $"pilot-page-{page}-{position}"),
                        string.Create(CultureInfo.InvariantCulture, $"Pilot Page {page} Business {position}"),
                        website: null))],
                    page < PaginationPages ? TokenOf(script, page + 1) : null);

            case Retention when page == 1:
                var sentinels = RetentionSentinels.For(NonceOf(query.TextQuery));
                return new BusinessSourcePage(
                    [
                        Business(1, RetentionSentinels.LeadPlaceId, sentinels.BusinessName, $"{ScriptedWebsiteSocialDiscovery.FoundOrigin}/{sentinels.Website}") with
                        {
                            Phone = sentinels.PhoneNumber,
                        },
                        Business(2, RetentionSentinels.OtherPlaceId, sentinels.BusinessName + " B", website: null),
                    ],
                    NextPageToken: null);

            default:
                throw new ScriptedFixtureException(
                    string.Create(CultureInfo.InvariantCulture, $"The script '{script}' has no page {page}."));
        }
    }

    /// <summary>The script named by the first word of <paramref name="textQuery"/>.</summary>
    /// <exception cref="ScriptedFixtureException">The query names no script.</exception>
    private static string ScriptOf(string textQuery)
    {
        var firstWord = textQuery.Trim().Split(' ', 2)[0];
        return Scripts.FirstOrDefault(script => string.Equals(script, firstWord, StringComparison.OrdinalIgnoreCase))
            ?? throw new ScriptedFixtureException(
                $"No pilot script matches the query; it must start with one of: {string.Join(", ", Scripts)}.");
    }

    /// <summary>
    /// The observed scripts' pages: the quota scripts' one page of two businesses or source failure
    /// (spec LG-038), and the budget scripts' full pages, failure and delay (spec LG-040).
    /// </summary>
    private static async Task<BusinessSourcePage> ObservedAsync(string script, int page, int pageSize, CancellationToken cancellationToken)
    {
        switch (script)
        {
            case QuotaPage when page == 1:
                return new BusinessSourcePage(
                    [
                        Business(1, "pilot-quota-a", "Pilot Quota A", website: null),
                        Business(2, "pilot-quota-b", "Pilot Quota B", website: null),
                    ],
                    NextPageToken: null);

            case BudgetPages when page <= BudgetPageCount:
            case BudgetFailure when page == 1:
                return BudgetPage(script, page, pageSize, unique: true, next: script == BudgetFailure || page < BudgetPageCount);

            case BudgetDuplicates when page <= BudgetPageCount:
                return BudgetPage(script, page, pageSize, unique: false, next: page < BudgetPageCount);

            case QuotaFailure when page == 1:
            case BudgetFailure when page == 2:
                throw new BusinessSourceUnavailableException(
                    string.Create(CultureInfo.InvariantCulture, $"Scripted source failure ({script}, page {page})."));

            case BudgetDelay when page == 1:
                // Ends only by cancellation: the deadline's or the request's, which the observer records.
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                throw new ScriptedFixtureException("The delayed script ended without being cancelled.");

            default:
                throw new ScriptedFixtureException(
                    string.Create(CultureInfo.InvariantCulture, $"The script '{script}' has no page {page}."));
        }
    }

    /// <summary>
    /// One full budget page: <paramref name="pageSize"/> businesses whose place ids are unique to the
    /// page, or the same on every page, and a next page token when <paramref name="next"/>.
    /// </summary>
    private static BusinessSourcePage BudgetPage(string script, int page, int pageSize, bool unique, bool next) =>
        new(
            [.. Enumerable.Range(1, pageSize).Select(position => Business(
                position,
                unique
                    ? string.Create(CultureInfo.InvariantCulture, $"pilot-budget-{page}-{position}")
                    : string.Create(CultureInfo.InvariantCulture, $"pilot-budget-dup-{position}"),
                string.Create(CultureInfo.InvariantCulture, $"Pilot Budget Business {position}"),
                website: null))],
            next ? TokenOf(script, page + 1) : null);

    /// <summary>The test call id: the second word of <paramref name="textQuery"/>, 32 hexadecimal digits.</summary>
    /// <exception cref="ScriptedFixtureException">The second word is not a call id.</exception>
    private static Guid CallIdOf(string script, string textQuery)
    {
        var words = textQuery.Trim().Split(' ', 3);
        return words.Length > 1 && Guid.TryParseExact(words[1], "N", out var callId) && callId != Guid.Empty
            ? callId
            : throw new ScriptedFixtureException(
                $"The '{script}' script needs a test call id of 32 hexadecimal characters as the query's second word.");
    }

    /// <summary>The retention nonce: the second word of <paramref name="textQuery"/>.</summary>
    /// <exception cref="ScriptedFixtureException">The second word is not a nonce.</exception>
    private static string NonceOf(string textQuery)
    {
        var words = textQuery.Trim().Split(' ', 3);
        return words.Length > 1 && RetentionSentinels.IsNonce(words[1])
            ? words[1]
            : throw new ScriptedFixtureException(
                $"The '{Retention}' script needs a nonce of 32 lowercase hexadecimal characters as the query's second word.");
    }

    /// <summary>The page <paramref name="pageToken"/> names, 1 when it is <c>null</c>.</summary>
    /// <exception cref="ScriptedFixtureException">The token was not issued by <paramref name="script"/>.</exception>
    private static int PageOf(string script, string? pageToken)
    {
        if (pageToken is null)
        {
            return 1;
        }

        var prefix = script + PageTokenSeparator;
        if (pageToken.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(pageToken.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var page)
            && page > 1)
        {
            return page;
        }

        throw new ScriptedFixtureException($"The page token was not issued by the script '{script}'.");
    }

    private static string TokenOf(string script, int page) =>
        string.Create(CultureInfo.InvariantCulture, $"{script}{PageTokenSeparator}{page}");

    private static FoundBusinessDto Business(int rank, string placeId, string name, string? website, bool withCredit = false) =>
        new(
            rank,
            placeId,
            name,
            Category: "Synthetic fixture",
            Address: "1 Fixture Way, Pilotville",
            Phone: null,
            WebsiteUrl: website,
            MapsUrl: null,
            Rating: 4.5,
            ReviewCount: 12,
            BusinessStatus: "OPERATIONAL")
        {
            Attributions = withCredit
                ? [new PlaceAttributionDto(AttributionProvider, $"https://credit.{ScriptedWebsiteSocialDiscovery.FixtureDomain}/")]
                : [],
        };
}
