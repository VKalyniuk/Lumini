using Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;

namespace Kmg.Lumini.LeadGenSearch.Application.Database;

/// <summary>
/// Read-side query surface for the LeadGenSearch service. Implemented by the read DbContext in
/// Infrastructure; exposes read models as <see cref="IQueryable{T}"/> so query handlers compose
/// and paginate them without depending on a concrete DbContext.
/// </summary>
public interface IReadDb
{
    IQueryable<SearchReadModel> Searches { get; }

    IQueryable<SearchResultReadModel> SearchResults { get; }

    IQueryable<BusinessIdentityReadModel> BusinessIdentities { get; }

    IQueryable<LeadReadModel> Leads { get; }
}
