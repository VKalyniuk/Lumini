using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Microsoft.Extensions.Time.Testing;
using ContractLeadStatus = Kmg.Lumini.LeadGenSearch.Sdk.Leads.LeadStatus;
using LeadStatus = Kmg.Lumini.LeadGenSearch.Domain.Leads.LeadStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Leads;

public class LeadMutationTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Saved = new(2026, 10, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = new(2026, 10, 31, 15, 30, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Saved);
    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // A lead the repository holds, saved at Saved; the clock then moves on to Later.
    private Lead Holding()
    {
        var search = Search.Start(Acme, "dentists", "Utrecht", Saved);
        var identity = BusinessIdentity.Create("google-places", "ChIJ-acme");
        var lead = Lead.Create(Acme, identity.Id, search.Id, _clock);
        lead.ClearDomainEvents();
        _leads.GetByIdAsync(lead.Id, Arg.Any<CancellationToken>()).Returns(lead);
        _clock.SetUtcNow(Later);
        return lead;
    }

    [Fact]
    public async Task UpdateLead_AuthorizedExistingLead_StagesNormalizedTriageOnly()
    {
        var lead = Holding();
        var (organization, business, source, created) = (lead.OrganizationId, lead.BusinessId, lead.SourceSearchId, lead.CreatedAt);

        await new UpdateLead(_leads, _clock).Handle(
            new UpdateLeadCommand { Id = lead.Id.Value, Status = ContractLeadStatus.NotInterested, Note = "  Called twice, no answer.\n " },
            Token);

        lead.Status.ShouldBe(LeadStatus.NotInterested);
        lead.Note.ShouldBe("Called twice, no answer.");
        lead.UpdatedAt.ShouldBe(Later);
        lead.OrganizationId.ShouldBe(organization);
        lead.BusinessId.ShouldBe(business);
        lead.SourceSearchId.ShouldBe(source);
        lead.CreatedAt.ShouldBe(created);
        lead.DomainEvents.OfType<LeadTriageChangedDomainEvent>().ShouldHaveSingleItem();

        // Changing the loaded lead is the whole change: nothing is added or removed.
        await _leads.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        _leads.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public async Task DeleteLead_AuthorizedExistingLead_RemovesLeadWithoutRemovingIdentityOrSearch()
    {
        var lead = Holding();

        await new DeleteLead(_leads, _clock).Handle(new DeleteLeadCommand { Id = lead.Id.Value }, Token);

        _leads.Received(1).Remove(lead);
        var deleted = lead.DomainEvents.OfType<LeadDeletedDomainEvent>().ShouldHaveSingleItem();
        deleted.LeadId.ShouldBe(lead.Id);
        deleted.OccurredAt.ShouldBe(Later);

        // The handler holds only the lead's port: the identity and the source search cannot go
        // with it, and the lead keeps pointing at both for the deletion event.
        _leads.ReceivedWithAnyArgs(1).Remove(default!);
        deleted.BusinessId.ShouldBe(lead.BusinessId);
    }

    [Fact]
    public async Task LeadMutation_RecordDisappearedAfterAuthorization_ReturnsNotFoundWithoutStaging()
    {
        // The gate found the lead; it was deleted before the handler loaded it.
        var gone = new Guid("0c000000-0000-0000-0000-0000000000ff");
        _leads.GetByIdAsync(Arg.Any<LeadId>(), Arg.Any<CancellationToken>()).Returns((Lead?)null);

        await Should.ThrowAsync<NotFoundException>(() => new UpdateLead(_leads, _clock).Handle(
            new UpdateLeadCommand { Id = gone, Status = ContractLeadStatus.Qualified, Note = "Promising" },
            Token));
        await Should.ThrowAsync<NotFoundException>(() => new DeleteLead(_leads, _clock).Handle(
            new DeleteLeadCommand { Id = gone },
            Token));

        await _leads.Received(2).GetByIdAsync(new LeadId(gone), Arg.Any<CancellationToken>());
        await _leads.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        _leads.DidNotReceiveWithAnyArgs().Remove(default!);
    }
}
