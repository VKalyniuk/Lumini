using Kmg.Lumini.LeadGenSearch.Domain.Leads;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;

/// <summary>
/// Read-side projection of a lead row: a reference to a business identity and its triage, never
/// provider content. Its source and place id come from joining
/// <see cref="Businesses.ReadModels.BusinessIdentityReadModel"/> on <see cref="BusinessId"/>.
/// </summary>
public sealed class LeadReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public Guid BusinessId { get; init; }

    public Guid SourceSearchId { get; init; }

    public LeadStatus Status { get; init; }

    public string? Note { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
