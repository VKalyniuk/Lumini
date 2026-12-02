using Kmg.Lumini.BuildingBlocks.Domain.Entities;

namespace Kmg.Lumini.LeadGenSearch.Domain.Businesses;

/// <summary>
/// The content-free identity of a business found by a source: an internal id and the exact
/// source and place id it stands for, nothing else (spec LG-008, rules 1 and 6).
/// </summary>
/// <remarks>
/// One identity exists per source and place id pair, shared by every organization that saves
/// a lead for it. It holds no name, address, contact or other provider content, and it is not
/// a tenant's business record. The pair is kept exactly as given, case included, and two
/// identities are the same business only when the pair is equal.
/// </remarks>
public sealed class BusinessIdentity : AggregateRoot<BusinessId>
{
    /// <summary>The source that found the business, such as <c>google-places</c>.</summary>
    public string Source { get; private set; }

    /// <summary>The source's own id for the place, kept as given.</summary>
    public string SourcePlaceId { get; private set; }

    private BusinessIdentity(BusinessId id, string source, string sourcePlaceId)
        : base(id)
    {
        Source = source;
        SourcePlaceId = sourcePlaceId;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private BusinessIdentity()
    {
        Source = null!;
        SourcePlaceId = null!;
    }

    /// <summary>Creates the identity of the place <paramref name="sourcePlaceId"/> of <paramref name="source"/>.</summary>
    /// <exception cref="ArgumentException">The source or the place id is empty or whitespace.</exception>
    public static BusinessIdentity Create(string source, string sourcePlaceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePlaceId);

        return new BusinessIdentity(BusinessId.New(), source, sourcePlaceId);
    }
}
