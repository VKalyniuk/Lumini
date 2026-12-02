namespace Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;

/// <summary>
/// Read-side projection of a business identity row: an internal id and a source and place id,
/// nothing else. Only joined to a lead the caller may read; never listed or looked up on its own.
/// </summary>
public sealed class BusinessIdentityReadModel
{
    public Guid Id { get; init; }

    public string Source { get; init; } = string.Empty;

    public string SourcePlaceId { get; init; } = string.Empty;
}
