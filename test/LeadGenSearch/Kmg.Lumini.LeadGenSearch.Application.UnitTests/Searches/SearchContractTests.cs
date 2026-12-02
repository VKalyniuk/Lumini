using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using ContractIncompleteReason = Kmg.Lumini.LeadGenSearch.Sdk.Searches.IncompleteReason;
using ContractSearchStatus = Kmg.Lumini.LeadGenSearch.Sdk.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class SearchContractTests
{
    // The mapping is a cast, which is right only while both sides agree on every value and name.

    [Fact]
    public void ToContract_EveryStatus_KeepsItsValueAndName()
    {
        Enum.GetValues<SearchStatus>().Select(status => ((int)status, status.ToString()))
            .ShouldBe(Enum.GetValues<ContractSearchStatus>().Select(status => ((int)status, status.ToString())));

        foreach (var status in Enum.GetValues<SearchStatus>())
        {
            SearchContract.ToContract(status).ToString().ShouldBe(status.ToString());
        }
    }

    [Fact]
    public void ToContract_EveryIncompleteReason_KeepsItsValueAndName()
    {
        Enum.GetValues<SearchIncompleteReason>().Select(reason => ((int)reason, reason.ToString()))
            .ShouldBe(Enum.GetValues<ContractIncompleteReason>().Select(reason => ((int)reason, reason.ToString())));

        foreach (var reason in Enum.GetValues<SearchIncompleteReason>())
        {
            SearchContract.ToContract(reason).ToString().ShouldBe(reason.ToString());
        }
    }
}
