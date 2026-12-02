using System.Net;
using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>
/// One answer of a BFF as the authorization suite judges it (spec LG-037, Contracts): the HTTP
/// status, the media type and the body. The decisions are pure, so the boundary matrix is unit
/// tested without a fixture; nothing here is ever written to a report.
/// </summary>
/// <param name="Status">The HTTP status code.</param>
/// <param name="MediaType">The response's media type, or null when it named none.</param>
/// <param name="Body">The response body as text.</param>
internal sealed record BffAnswer(int Status, string? MediaType, string Body)
{
    /// <summary>
    /// A successful SDK Result read: HTTP 200 and an envelope whose <c>isSuccess</c> is true. A 200
    /// whose envelope reports a failure is not a successful read.
    /// </summary>
    public bool IsSuccessfulResult => Status == (int)HttpStatusCode.OK && IsSuccessEnvelope;

    /// <summary>Any 2xx whose envelope's <c>isSuccess</c> is true: what a fixture setup step needs.</summary>
    public bool IsSuccessEnvelope =>
        Status is >= 200 and < 300
        && Envelope() is { } envelope
        && envelope.TryGetProperty("isSuccess", out var success)
        && success.ValueKind == JsonValueKind.True;

    /// <summary>The envelope's <c>data</c>, or an undefined element when it has none.</summary>
    public JsonElement Data =>
        Envelope() is { } envelope && envelope.TryGetProperty("data", out var data) ? data : default;

    /// <summary>
    /// A refusal as the decided matrix spells it: HTTP 200, a failed Result envelope whose
    /// <c>statusCode</c> is <paramref name="expected"/>, and no <c>data</c> at all.
    /// </summary>
    public bool IsFailedResult(HttpStatusCode expected)
    {
        if (Status != (int)HttpStatusCode.OK || Envelope() is not { } envelope)
        {
            return false;
        }

        var failed = envelope.TryGetProperty("isSuccess", out var success) && success.ValueKind == JsonValueKind.False;
        var noData = !envelope.TryGetProperty("data", out var data) || data.ValueKind == JsonValueKind.Null;
        return failed && noData && envelope.TryGetProperty("statusCode", out var code) && StatusCode(code) == expected;
    }

    /// <summary>
    /// The answer of <c>GET /auth/session</c> for a bearer that does not hold a session of this
    /// application: HTTP 200 with <c>signedIn</c> and <c>mustChangePassword</c> both false.
    /// </summary>
    public bool IsSignedOutSession => Session(signedIn: false);

    /// <summary>The answer of <c>GET /auth/session</c> for a usable session of this application.</summary>
    public bool IsSignedInSession => Session(signedIn: true);

    /// <summary>
    /// Whether the SPA answered in place of a missing route: any 2xx, or any answer that is an HTML
    /// document by its media type or its first markup.
    /// </summary>
    public bool IsSpaDocument =>
        Status is >= 200 and < 300
        || string.Equals(MediaType, "text/html", StringComparison.OrdinalIgnoreCase)
        || Body.TrimStart().StartsWith("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase)
        || Body.TrimStart().StartsWith("<html", StringComparison.OrdinalIgnoreCase);

    /// <summary>The ids of the items of a successful paginated list, or none when it is not one.</summary>
    public IReadOnlyList<(Guid Id, Guid OrganizationId)> ListItems()
    {
        if (!IsSuccessfulResult
            || Data.ValueKind != JsonValueKind.Object
            || !Data.TryGetProperty("items", out var items)
            || items.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return [.. items.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.Object
                && item.TryGetProperty("id", out var id) && id.TryGetGuid(out _)
                && item.TryGetProperty("organizationId", out var organization) && organization.TryGetGuid(out _))
            .Select(item => (item.GetProperty("id").GetGuid(), item.GetProperty("organizationId").GetGuid()))];
    }

    private bool Session(bool signedIn) =>
        Status == (int)HttpStatusCode.OK
        && Envelope() is { } session
        && session.TryGetProperty("signedIn", out var value)
        && value.ValueKind == (signedIn ? JsonValueKind.True : JsonValueKind.False)
        && session.TryGetProperty("mustChangePassword", out var mustChange)
        && mustChange.ValueKind == JsonValueKind.False;

    /// <summary>The body as a JSON object, or null when it is not one.</summary>
    private JsonElement? Envelope()
    {
        try
        {
            var root = JsonSerializer.Deserialize<JsonElement>(Body);
            return root.ValueKind == JsonValueKind.Object ? root : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>A Result's status code, written as its number or as its name.</summary>
    private static HttpStatusCode? StatusCode(JsonElement code) => code.ValueKind switch
    {
        JsonValueKind.Number when code.TryGetInt32(out var number) => (HttpStatusCode)number,
        JsonValueKind.String when Enum.TryParse<HttpStatusCode>(code.GetString(), ignoreCase: false, out var named) => named,
        _ => null,
    };
}
