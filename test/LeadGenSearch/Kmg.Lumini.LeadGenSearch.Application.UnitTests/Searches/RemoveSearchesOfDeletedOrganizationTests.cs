using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class RemoveSearchesOfDeletedOrganizationTests
{
    private static readonly Guid Deleted = new("0a000000-0000-0000-0000-0000000000d1");
    private static readonly Guid Other = new("0b000000-0000-0000-0000-0000000000d2");
    private static readonly DateTimeOffset Now = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Now);

    // Repositories holding these leads and searches, answering by organization as the database would.
    private static ILeadRepository HoldingLeads(params Lead[] all)
    {
        var repository = Substitute.For<ILeadRepository>();
        repository.ListByOrganizationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => all.Where(lead => lead.OrganizationId == call.Arg<Guid>()).ToList());
        return repository;
    }

    private static ISearchRepository HoldingSearches(params Search[] all)
    {
        var repository = Substitute.For<ISearchRepository>();
        repository.ListByOrganizationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => all.Where(search => search.OrganizationId == call.Arg<Guid>()).ToList());
        return repository;
    }

    private Task Handle(ILeadRepository leads, ISearchRepository searches) =>
        new RemoveSearchesOfDeletedOrganization(leads, searches, _clock)
            .Handle(new OrganizationDeletedMessage(Deleted), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Handle_OrganizationDeleted_RemovesItsSearchesOnly()
    {
        var first = Search.Start(Deleted, "dentists", "Utrecht", Now);
        var second = Search.Start(Deleted, "bakers", "Utrecht", Now);
        var kept = Search.Start(Other, "dentists", "Utrecht", Now);
        var repository = HoldingSearches(first, second, kept);

        await Handle(HoldingLeads(), repository);

        repository.Received(1).Remove(first);
        repository.Received(1).Remove(second);
        repository.DidNotReceive().Remove(kept);
    }

    [Fact]
    public async Task OrganizationDeletion_LeadsBeforeSearches_PreservesOtherOrganizationsAndIdentities()
    {
        // One business saved by both organizations, from each one's own search.
        var identity = BusinessIdentity.Create("google-places", "ChIJ-shared");
        var deletedSearch = Search.Start(Deleted, "dentists", "Utrecht", Now);
        var otherSearch = Search.Start(Other, "dentists", "Utrecht", Now);
        var gone = Lead.Create(Deleted, identity.Id, deletedSearch.Id, _clock);
        var kept = Lead.Create(Other, identity.Id, otherSearch.Id, _clock);
        var leads = HoldingLeads(gone, kept);
        var searches = HoldingSearches(deletedSearch, otherSearch);

        await Handle(leads, searches);

        Received.InOrder(() =>
        {
            leads.Remove(gone);
            searches.Remove(deletedSearch);
        });
        gone.DomainEvents.OfType<LeadDeletedDomainEvent>().ShouldHaveSingleItem().OccurredAt.ShouldBe(Now);

        leads.DidNotReceive().Remove(kept);
        searches.DidNotReceive().Remove(otherSearch);
        kept.DomainEvents.OfType<LeadDeletedDomainEvent>().ShouldBeEmpty();

        // The shared identity is not the organization's to remove: the handler holds no port that
        // could, and removes exactly one lead and one search.
        leads.ReceivedWithAnyArgs(1).Remove(default!);
        searches.ReceivedWithAnyArgs(1).Remove(default!);
    }
}
