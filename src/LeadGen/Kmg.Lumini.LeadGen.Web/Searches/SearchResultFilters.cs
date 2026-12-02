using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>Which rows a Website or Phone filter keeps.</summary>
public enum ContactFilter
{
    /// <summary>Every row, whatever the response holds.</summary>
    Any = 0,

    /// <summary>Rows whose response supplied a non-blank value; nothing about whether it works.</summary>
    Available = 1,

    /// <summary>Rows whose response supplied none - missing here, not absent in the real world.</summary>
    NotSupplied = 2
}

/// <summary>
/// The live-result filters a person set on one Search detail, with their validation (spec
/// LG-012, R2-R4).
/// </summary>
/// <remarks>
/// <para>
/// Name and Address match when the provider text contains the trimmed filter text, compared
/// ordinally ignoring case - no culture or accent folding, so every browser culture gives the
/// same answer. An empty filter matches every row; a missing address never matches a nonempty
/// one. Website and Phone test only whether the response supplied a value.
/// </para>
/// <para>
/// The minimum rating is typed text: blank removes it, a decimal from 1.0 to 5.0 sets it, and
/// anything else shows <see cref="RatingError"/> while the last valid minimum keeps applying. A
/// set minimum excludes a row without a rating. Every filter combines with AND.
/// </para>
/// </remarks>
public sealed class SearchResultFilters
{
    public const decimal LowestRating = 1.0m;

    public const decimal HighestRating = 5.0m;

    public string Name { get; set => field = value ?? string.Empty; } = string.Empty;

    public string Address { get; set => field = value ?? string.Empty; } = string.Empty;

    public ContactFilter Website { get; set; }

    public ContactFilter Phone { get; set; }

    /// <summary>The minimum rating as typed, kept so an invalid entry stays in its field.</summary>
    public string MinimumRatingText { get; private set; } = string.Empty;

    /// <summary>The last valid minimum rating, or <c>null</c> when none applies.</summary>
    public decimal? MinimumRating { get; private set; }

    /// <summary>Why the typed minimum rating is not used, or <c>null</c> when it is valid.</summary>
    public string? RatingError { get; private set; }

    /// <summary>Whether no filter narrows the rows.</summary>
    public bool IsEmpty =>
        string.IsNullOrWhiteSpace(Name)
        && string.IsNullOrWhiteSpace(Address)
        && Website == ContactFilter.Any
        && Phone == ContactFilter.Any
        && MinimumRating is null
        && RatingError is null;

    /// <summary>
    /// Takes the typed minimum rating. Returns whether it is valid; an invalid one keeps the last
    /// valid minimum.
    /// </summary>
    public bool SetMinimumRating(string? text)
    {
        MinimumRatingText = text ?? string.Empty;
        var trimmed = MinimumRatingText.Trim();

        if (trimmed.Length == 0)
        {
            MinimumRating = null;
            RatingError = null;
            return true;
        }

        if (decimal.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value is >= LowestRating and <= HighestRating)
        {
            MinimumRating = value;
            RatingError = null;
            return true;
        }

        RatingError = SearchMessages.MinimumRatingInvalid;
        return false;
    }

    /// <summary>Clears every filter.</summary>
    public void Reset()
    {
        Name = string.Empty;
        Address = string.Empty;
        Website = ContactFilter.Any;
        Phone = ContactFilter.Any;
        MinimumRatingText = string.Empty;
        MinimumRating = null;
        RatingError = null;
    }

    /// <summary>Whether <paramref name="business"/> passes every filter.</summary>
    public bool Matches(FoundBusinessDto business)
    {
        ArgumentNullException.ThrowIfNull(business);

        return Contains(business.Name, Name)
            && Contains(business.Address, Address)
            && Passes(business.WebsiteUrl, Website)
            && Passes(business.Phone, Phone)
            && (MinimumRating is not { } minimum || business.Rating is { } rating && rating >= (double)minimum);
    }

    private static bool Contains(string? text, string filter)
    {
        var wanted = filter.Trim();
        return wanted.Length == 0 || text is not null && text.Contains(wanted, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Passes(string? value, ContactFilter filter) => filter switch
    {
        ContactFilter.Available => !string.IsNullOrWhiteSpace(value),
        ContactFilter.NotSupplied => string.IsNullOrWhiteSpace(value),
        _ => true
    };
}
