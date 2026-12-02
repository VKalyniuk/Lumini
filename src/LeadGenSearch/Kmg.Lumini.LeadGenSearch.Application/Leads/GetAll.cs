using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;
using DomainLeadStatus = Kmg.Lumini.LeadGenSearch.Domain.Leads.LeadStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// The Leads list page: the leads of the caller's active organization itself, not of the
/// organizations below it, optionally in one status, in the asked order - newest saved first
/// unless named - and then by id, so paging stays stable (spec LG-008, rule 10; LG-032, R2).
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses such
/// a caller before this runs, so that is a guard rather than a path. The total counts the same
/// filtered set the page is cut from.
/// </remarks>
internal sealed class GetAll(IReadDb db, ICallerContext callerContext)
    : IPaginatedQueryHandler<GetLeadsQuery, LeadSummaryDto>
{
    /// <summary>The most leads one page may ask for.</summary>
    public const int MaxTake = 100;

    /// <summary>
    /// The longest trimmed reference filter, in UTF-16 code units: a limit on the query input
    /// only, not on stored references (spec LG-031, R2).
    /// </summary>
    public const int MaxReferenceLength = 256;

    /// <exception cref="ArgumentException">
    /// The paging is out of range, the status or sort order is not defined or the reference is too long. The exception names no
    /// parameter, so its message reaches the caller as written.
    /// </exception>
    public async Task<PaginatedList<LeadSummaryDto>> Handle(GetLeadsQuery request, CancellationToken cancellationToken)
    {
        if (request.Skip < 0)
        {
            throw new ArgumentException("Skip must not be negative.");
        }

        if (request.Take is <= 0 or > MaxTake)
        {
            throw new ArgumentException($"Take must be between 1 and {MaxTake}.");
        }

        if (request.Status is { } wanted && !Enum.IsDefined(wanted))
        {
            throw new ArgumentException("Choose a defined status.");
        }

        // Trimming shapes the filter input only; the stored reference is compared as saved.
        var reference = string.IsNullOrWhiteSpace(request.SourcePlaceId) ? null : request.SourcePlaceId.Trim();
        if (reference is { Length: > MaxReferenceLength })
        {
            throw new ArgumentException($"Reference must be at most {MaxReferenceLength} characters.");
        }

        if (!Enum.IsDefined(request.SortOrder))
        {
            throw new ArgumentException("Choose a defined sort order.");
        }

        var status = (DomainLeadStatus?)(int?)request.Status;
        var active = await callerContext.ActiveOrganizationAsync(cancellationToken);

        var filtered = db.Leads
            .Where(lead => active != null && lead.OrganizationId == active)
            .Where(lead => status == null || lead.Status == status)
            .Join(
                db.BusinessIdentities,
                lead => lead.BusinessId,
                business => business.Id,
                (lead, business) => new
                {
                    lead.Id,
                    lead.OrganizationId,
                    lead.BusinessId,
                    business.Source,
                    business.SourcePlaceId,
                    lead.Status,
                    lead.CreatedAt,
                    lead.UpdatedAt,
                })
            .Where(lead => reference == null || lead.SourcePlaceId == reference);

        // The whole filtered set is ordered before it is counted and cut, never one page alone.
        var ordered = request.SortOrder switch
        {
            LeadSortOrder.CreatedOldest => filtered.OrderBy(lead => lead.CreatedAt),
            LeadSortOrder.UpdatedNewest => filtered.OrderByDescending(lead => lead.UpdatedAt),
            _ => filtered.OrderByDescending(lead => lead.CreatedAt),
        };

        var page = await ordered
            .ThenBy(lead => lead.Id)
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);

        // The link is built after paging, in memory, so the query stays translatable.
        return PaginatedList<LeadSummaryDto>.Create(
            page.Items
                .Select(lead => new LeadSummaryDto(
                    lead.Id,
                    lead.OrganizationId,
                    lead.BusinessId,
                    lead.Source,
                    lead.SourcePlaceId,
                    LeadMapsLink.For(lead.SourcePlaceId),
                    (LeadStatus)(int)lead.Status,
                    lead.CreatedAt,
                    lead.UpdatedAt))
                .ToList(),
            page.Skip,
            page.Take,
            page.TotalCount);
    }
}
