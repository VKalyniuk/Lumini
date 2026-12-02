using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using ContractIncompleteReason = Kmg.Lumini.LeadGenSearch.Sdk.Searches.IncompleteReason;
using ContractSearchStatus = Kmg.Lumini.LeadGenSearch.Sdk.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Between the domain's status and reason and the contract's, which are equal by value and name
/// (a unit test pins them).
/// </summary>
internal static class SearchContract
{
    public static ContractSearchStatus ToContract(SearchStatus status) => (ContractSearchStatus)(int)status;

    /// <summary>A defined contract status to the domain's; the caller checks it is defined.</summary>
    public static SearchStatus ToDomain(ContractSearchStatus status) => (SearchStatus)(int)status;

    public static ContractIncompleteReason ToContract(SearchIncompleteReason reason) => (ContractIncompleteReason)(int)reason;
}
