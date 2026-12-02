using System.Buffers;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;

/// <summary>
/// Google Places Text Search (New) as the search's source (spec LG-005, rules 5, 6 and 14): one
/// <c>POST /v1/places:searchText</c> per page, the key in <c>X-Goog-Api-Key</c> only, one field mask.
/// </summary>
/// <remarks>
/// <para>
/// Its <see cref="HttpClient"/> carries no resilience handler, because a retry would bill twice,
/// and times out after <see cref="PlacesOptions.RequestTimeout"/>. Every failure but the caller's
/// own cancellation is a <see cref="BusinessSourceUnavailableException"/>; neither the key nor an
/// answer's body is ever logged or put in a message. A field the answer leaves out stays
/// <c>null</c>; a place without an id or a name, which the field mask always asks for, is skipped.
/// </para>
/// <para>
/// A successful answer must be a JSON object (spec LG-021): an empty body, <c>null</c>, an array,
/// a scalar, invalid JSON or a known field of the wrong type rejects the whole page, and nothing of
/// it is returned. An object without <c>places</c>, or with <c>places</c> <c>null</c>, is the
/// provider's empty page; unknown fields are ignored; a <c>null</c> entry is skipped like an
/// unidentified one, and the places kept are ranked one after another.
/// </para>
/// <para>
/// An answer is read within bounds (spec LG-022): one deadline of
/// <see cref="PlacesOptions.RequestTimeout"/>, on the injected clock and linked to the caller's
/// token, covers its headers and its body, and no more than <see cref="PlacesOptions.MaxResponseBytes"/>
/// of its body is accepted. A declared length over the budget refuses the answer before its body is
/// read; otherwise at most the budget plus one byte is read, and that one byte refuses it. The
/// response, its stream and every buffer are disposed on every path; nothing is drained.
/// </para>
/// <para>
/// A failure is classified, not described (spec LG-025): the exception carries only a
/// <see cref="BusinessSourceFailureKind"/>, its fixed message and, for an unsuccessful status, the
/// number, and no transport, parser or provider exception as its inner one. Each failed call logs
/// exactly one <see cref="ProviderRequestFailed"/> event whose only values are the fixed source, the
/// kind and the status, with no exception attached and no scope of its own. The caller's
/// cancellation and an unexpected exception - a programming error - go on unchanged and log nothing.
/// </para>
/// </remarks>
internal sealed class GooglePlacesTextSearch(
    HttpClient httpClient,
    PlacesOptions options,
    TimeProvider clock,
    ILogger<GooglePlacesTextSearch> logger) : IBusinessSource
{
    private const int ReadChunkBytes = 16 * 1024;

    /// <summary>The name of the Places client's registration.</summary>
    public const string HttpClientName = "google-places";

    public const string SearchTextPath = "v1/places:searchText";

    public const string ApiKeyHeader = "X-Goog-Api-Key";

    public const string FieldMaskHeader = "X-Goog-FieldMask";

    /// <summary>The fixed source every failure event names (spec LG-025, R3).</summary>
    public const string SourceName = "google-places";

    /// <summary>The one event a failed call logs (spec LG-025, R3).</summary>
    public static readonly EventId ProviderRequestFailed = new(2101, nameof(ProviderRequestFailed));

    /// <summary>
    /// The place id, the fields of <see cref="FoundBusinessDto"/> with its third-party credits
    /// (spec LG-011, rule 3), and the next page's token.
    /// </summary>
    public const string FieldMask =
        "places.id,places.displayName,places.primaryTypeDisplayName,places.formattedAddress,"
        + "places.internationalPhoneNumber,places.websiteUri,places.googleMapsUri,places.rating,"
        + "places.userRatingCount,places.businessStatus,places.attributions,nextPageToken";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<BusinessSourcePage> SearchAsync(
        BusinessSourceQuery query,
        string? pageToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!options.HasApiKey)
        {
            throw Unavailable(BusinessSourceFailureKind.MissingConfiguration);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, SearchTextPath)
        {
            Content = JsonContent.Create(new TextSearchRequest(query.TextQuery, query.PageSize, pageToken), options: Json),
        };
        request.Headers.Add(ApiKeyHeader, options.ApiKey);
        request.Headers.Add(FieldMaskHeader, FieldMask);

        // HttpClient's own Timeout ends with the headers; this deadline also covers the body.
        using var timeout = new CancellationTokenSource(options.RequestTimeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);

            if (!response.IsSuccessStatusCode)
            {
                throw Failed(response.StatusCode);
            }

            if (response.Content.Headers.ContentLength > options.MaxResponseBytes)
            {
                throw Unavailable(BusinessSourceFailureKind.ResponseTooLarge);
            }

            using var body = new MemoryStream();
            if (!await TryReadBoundedAsync(response.Content, options.MaxResponseBytes, body, deadline.Token))
            {
                throw Unavailable(BusinessSourceFailureKind.ResponseTooLarge);
            }

            // An empty body, an array, a scalar, invalid JSON or a known field of the wrong type
            // throws JsonException here, before any place is mapped; only JSON null comes back null.
            body.Position = 0;
            var answer = JsonSerializer.Deserialize<TextSearchResponse>(body, Json)
                ?? throw Unavailable(BusinessSourceFailureKind.InvalidResponse);

            return Map(answer);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        // None of these is kept as the inner exception: its message can name the URL, quote the
        // body or carry the provider's own words.
        catch (HttpRequestException)
        {
            throw Unavailable(BusinessSourceFailureKind.Transport);
        }
        catch (OperationCanceledException)
        {
            // The caller's token is not cancelled: the request's own deadline, or HttpClient's.
            throw Unavailable(BusinessSourceFailureKind.RequestTimeout);
        }
        catch (JsonException)
        {
            throw Unavailable(BusinessSourceFailureKind.InvalidResponse);
        }
    }

    /// <summary>
    /// Copies <paramref name="content"/>'s body into <paramref name="body"/>, reading at most
    /// <paramref name="budget"/> plus one bytes from its stream; false when that one more byte came.
    /// </summary>
    private static async Task<bool> TryReadBoundedAsync(
        HttpContent content,
        int budget,
        MemoryStream body,
        CancellationToken cancellationToken)
    {
        // In long, so a budget of int.MaxValue still has its one more byte.
        var limit = (long)budget + 1;
        var chunk = ArrayPool<byte>.Shared.Rent(ReadChunkBytes);
        try
        {
            await using var stream = await content.ReadAsStreamAsync(cancellationToken);

            while (body.Length < limit)
            {
                var wanted = (int)Math.Min(chunk.Length, limit - body.Length);
                var read = await stream.ReadAsync(chunk.AsMemory(0, wanted), cancellationToken);
                if (read == 0)
                {
                    return true;
                }

                body.Write(chunk, 0, read);
            }

            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }
    }

    // An unsuccessful status keeps its existing severity: Warning for 429 or a 5xx, Error for any
    // other (3xx and 4xx alike). A number outside HTTP's 100..599 is no status the classification
    // can carry, so it is an invalid answer.
    private BusinessSourceUnavailableException Failed(HttpStatusCode status)
    {
        var code = (int)status;
        if (code is < 100 or > 599)
        {
            return Unavailable(BusinessSourceFailureKind.InvalidResponse);
        }

        var level = status == HttpStatusCode.TooManyRequests || code >= 500 ? LogLevel.Warning : LogLevel.Error;
        logger.Log(level, ProviderRequestFailed, "Provider request failed: {Source} {FailureKind} {StatusCode}.", SourceName, BusinessSourceFailureKind.HttpStatus, code);

        return new BusinessSourceUnavailableException(BusinessSourceFailureKind.HttpStatus, code);
    }

    // Logs the one failure event of every kind but an unsuccessful status, which warns, and builds
    // the exception the caller gets; both carry only the fixed source and the kind.
    private BusinessSourceUnavailableException Unavailable(BusinessSourceFailureKind kind)
    {
        logger.Log(LogLevel.Warning, ProviderRequestFailed, "Provider request failed: {Source} {FailureKind}.", SourceName, kind);

        return new BusinessSourceUnavailableException(kind);
    }

    private static BusinessSourcePage Map(TextSearchResponse answer)
    {
        var businesses = new List<FoundBusinessDto>();

        foreach (var place in answer.Places ?? [])
        {
            if (place is null)
            {
                continue;
            }

            var id = Present(place.Id);
            var name = Present(place.DisplayName?.Text);
            if (id is null || name is null)
            {
                continue;
            }

            businesses.Add(new FoundBusinessDto(
                Rank: businesses.Count + 1,
                SourcePlaceId: id,
                Name: name,
                Category: Present(place.PrimaryTypeDisplayName?.Text),
                Address: Present(place.FormattedAddress),
                Phone: Present(place.InternationalPhoneNumber),
                WebsiteUrl: Present(place.WebsiteUri),
                MapsUrl: Present(place.GoogleMapsUri),
                Rating: place.Rating,
                ReviewCount: place.UserRatingCount,
                BusinessStatus: Present(place.BusinessStatus))
            {
                Attributions = Attributions(place.Attributions),
            });
        }

        return new BusinessSourcePage(businesses, Present(answer.NextPageToken));
    }

    // Every entry in the provider's order, its strings exactly as answered: a client decides how to
    // show a nameless entry or an unusable URI, so nothing is trimmed, repaired or dropped here.
    // A place the answer gives no entries for gets checked, empty credits, never null.
    private static List<PlaceAttributionDto> Attributions(IReadOnlyList<Attribution?>? attributions) =>
        attributions?
            .Select(attribution => new PlaceAttributionDto(attribution?.Provider ?? string.Empty, attribution?.ProviderUri))
            .ToList()
        ?? [];

    private static string? Present(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private sealed record TextSearchRequest(string TextQuery, int PageSize, string? PageToken);

    private sealed record TextSearchResponse(IReadOnlyList<Place?>? Places, string? NextPageToken);

    private sealed record Place(
        string? Id,
        LocalizedText? DisplayName,
        LocalizedText? PrimaryTypeDisplayName,
        string? FormattedAddress,
        string? InternationalPhoneNumber,
        string? WebsiteUri,
        string? GoogleMapsUri,
        double? Rating,
        int? UserRatingCount,
        string? BusinessStatus,
        IReadOnlyList<Attribution?>? Attributions);

    private sealed record LocalizedText(string? Text);

    private sealed record Attribution(string? Provider, string? ProviderUri);
}
