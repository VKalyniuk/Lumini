using System.Globalization;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// The applied intent of the Leads list as its address carries it: the status, the saved
/// reference, the order and the first row of the page. Nothing else rides the address.
/// </summary>
/// <remarks>
/// <para>
/// The list address accepts four keys only - <c>status</c>, <c>reference</c>, <c>sort</c> and
/// <c>skip</c> - and omits each one that holds its default. A status is one of <c>new</c>,
/// <c>reviewing</c>, <c>qualified</c> and <c>notInterested</c>; an order one of
/// <c>createdNewest</c>, <c>createdOldest</c> and <c>updatedNewest</c>; Skip is a decimal multiple
/// of <see cref="LeadHistory.PageSize"/>; the reference is normalized as the filter normalizes it
/// - trimmed, blank meaning none, at most <see cref="LeadReferenceFilterState.ReferenceMaxLength"/>
/// long. A known key given twice, an unknown token, a malformed, overflowing or unaligned Skip or
/// a too-long reference rejects the whole address: the list falls back to <see cref="Default"/>
/// and never applies part of it (spec LG-033, R1).
/// </para>
/// <para>
/// Any other key - an organization, a <c>returnUrl</c>, a destination - is ignored and dropped by
/// the canonical address, so it never reaches a request and never chooses where the caller stands
/// or goes. Values are percent-decoded once, the way the framework reads a query (<c>+</c> is a
/// space); the canonical address encodes the reference exactly once (spec LG-033, R2).
/// </para>
/// </remarks>
public sealed record LeadListLocation(LeadStatus? Status, string? Reference, LeadSortOrder Sort, int Skip)
{
    private const string StatusKey = "status";
    private const string ReferenceKey = "reference";
    private const string SortKey = "sort";
    private const string SkipKey = "skip";

    private static readonly Dictionary<LeadStatus, string> StatusTokens = new()
    {
        [LeadStatus.New] = "new",
        [LeadStatus.Reviewing] = "reviewing",
        [LeadStatus.Qualified] = "qualified",
        [LeadStatus.NotInterested] = "notInterested"
    };

    private static readonly Dictionary<LeadSortOrder, string> SortTokens = new()
    {
        [LeadSortOrder.CreatedNewest] = "createdNewest",
        [LeadSortOrder.CreatedOldest] = "createdOldest",
        [LeadSortOrder.UpdatedNewest] = "updatedNewest"
    };

    /// <summary>Every lead, newest saved first, from the first row: the address <c>leads</c>.</summary>
    public static LeadListLocation Default { get; } = new(null, null, LeadSortOrder.CreatedNewest, 0);

    /// <summary>Whether <paramref name="relativeUri"/>, relative to the base, is the list page and not a Lead page under it.</summary>
    public static bool IsList(string relativeUri) =>
        string.Equals(SearchNavigation.PathOf(relativeUri), LeadNavigation.List, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads the intent from a list address relative to the base. <paramref name="canonical"/> is
    /// <c>true</c> only when the address is exactly <see cref="ToRelativeUri"/> of the result, so
    /// the page replaces every other spelling - unknown keys, defaults, a rejected address - with it.
    /// </summary>
    public static LeadListLocation Parse(string relativeUri, out bool canonical)
    {
        ArgumentNullException.ThrowIfNull(relativeUri);

        var location = Read(relativeUri) ?? Default;
        canonical = string.Equals(relativeUri, location.ToRelativeUri(), StringComparison.Ordinal);
        return location;
    }

    /// <summary>This intent with the reference, the status and the order a filter state last applied, from the first row.</summary>
    public static LeadListLocation Applied(LeadReferenceFilterState filters)
    {
        ArgumentNullException.ThrowIfNull(filters);

        return new LeadListLocation(filters.AppliedStatus, filters.AppliedReference, filters.Sort.AppliedOrder, 0);
    }

    /// <summary>The canonical list address, relative to the base: only the keys that differ from the default.</summary>
    public string ToRelativeUri()
    {
        var query = new List<string>(4);

        if (Status is { } status && StatusTokens.TryGetValue(status, out var statusToken))
        {
            query.Add($"{StatusKey}={statusToken}");
        }

        if (!string.IsNullOrEmpty(Reference))
        {
            query.Add($"{ReferenceKey}={Uri.EscapeDataString(Reference)}");
        }

        if (Sort != LeadSortOrder.CreatedNewest && SortTokens.TryGetValue(Sort, out var sortToken))
        {
            query.Add($"{SortKey}={sortToken}");
        }

        if (Skip > 0)
        {
            query.Add($"{SkipKey}={Skip.ToString(CultureInfo.InvariantCulture)}");
        }

        return query.Count == 0 ? LeadNavigation.List : $"{LeadNavigation.List}?{string.Join('&', query)}";
    }

    // The intent the address names, or null when any known key is rejected.
    private static LeadListLocation? Read(string relativeUri)
    {
        var start = relativeUri.IndexOf('?');
        if (start < 0)
        {
            return Default;
        }

        var end = relativeUri.IndexOf('#', start);
        var query = end < 0 ? relativeUri[(start + 1)..] : relativeUri[(start + 1)..end];

        // status, reference, sort, skip - in that order.
        var values = new string?[4];

        foreach (var pair in query.Split('&'))
        {
            if (pair.Length == 0)
            {
                continue;
            }

            var equals = pair.IndexOf('=');
            var key = Decode(equals < 0 ? pair : pair[..equals]).ToLowerInvariant();
            var slot = key switch
            {
                StatusKey => 0,
                ReferenceKey => 1,
                SortKey => 2,
                SkipKey => 3,
                _ => -1
            };

            if (slot < 0)
            {
                // Not list state: dropped, never forwarded or followed.
                continue;
            }

            if (values[slot] is not null)
            {
                return null;
            }

            values[slot] = equals < 0 ? string.Empty : Decode(pair[(equals + 1)..]);
        }

        var (status, reference, sort, skip) = (values[0], values[1], values[2], values[3]);

        LeadStatus? statusValue = null;
        if (status is not null)
        {
            if (!TryToken(StatusTokens, status, out var parsed))
            {
                return null;
            }

            statusValue = parsed;
        }

        var sortValue = LeadSortOrder.CreatedNewest;
        if (sort is not null && !TryToken(SortTokens, sort, out sortValue))
        {
            return null;
        }

        var skipValue = 0;
        if (skip is not null && !TrySkip(skip, out skipValue))
        {
            return null;
        }

        var normalized = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (normalized is { Length: > LeadReferenceFilterState.ReferenceMaxLength })
        {
            return null;
        }

        return new LeadListLocation(statusValue, normalized, sortValue, skipValue);
    }

    private static bool TryToken<T>(Dictionary<T, string> tokens, string value, out T parsed)
        where T : struct, Enum
    {
        foreach (var (key, token) in tokens)
        {
            if (string.Equals(token, value, StringComparison.Ordinal))
            {
                parsed = key;
                return true;
            }
        }

        parsed = default;
        return false;
    }

    // A decimal, without sign or spaces, that fits, is a whole page, and leaves room for the next one.
    private static bool TrySkip(string value, out int skip) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out skip)
        && skip % LeadHistory.PageSize == 0
        && skip <= int.MaxValue - LeadHistory.PageSize;

    // One percent-decoding, with + as a space, as the framework reads a query string.
    private static string Decode(string value) =>
        Uri.UnescapeDataString(value.Replace('+', ' '));
}
