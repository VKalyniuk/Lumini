using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;

namespace Kmg.Lumini.LeadGenSearch.Domain.UnitTests.Leads;

public class LeadTests
{
    private static readonly Guid OrganizationId = new("a1000000-0000-0000-0000-000000000001");
    private static readonly BusinessId BusinessId = new(new Guid("b1000000-0000-0000-0000-000000000001"));
    private static readonly SearchId SourceSearchId = new(new Guid("c1000000-0000-0000-0000-000000000001"));
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = CreatedAt.AddHours(2);

    private static Lead Created() => Lead.Create(OrganizationId, BusinessId, SourceSearchId, new FixedClock(CreatedAt));

    [Fact]
    public void Lead_Create_StartsNewWithoutNoteAndWithImmutableOwnership()
    {
        var lead = Created();

        lead.Id.Value.ShouldNotBe(Guid.Empty);
        lead.OrganizationId.ShouldBe(OrganizationId);
        lead.BusinessId.ShouldBe(BusinessId);
        lead.SourceSearchId.ShouldBe(SourceSearchId);
        lead.Status.ShouldBe(LeadStatus.New);
        lead.Note.ShouldBeNull();
        lead.CreatedAt.ShouldBe(CreatedAt);
        lead.UpdatedAt.ShouldBe(CreatedAt);
        lead.DomainEvents.ShouldHaveSingleItem()
            .ShouldBe(new LeadCreatedDomainEvent(lead.Id, OrganizationId, BusinessId, CreatedAt));

        // Ownership and provenance have no public setter; triage leaves them as created.
        foreach (var name in new[] { nameof(Lead.OrganizationId), nameof(Lead.BusinessId), nameof(Lead.SourceSearchId), nameof(Lead.CreatedAt) })
        {
            typeof(Lead).GetProperty(name)!.SetMethod!.IsPublic.ShouldBeFalse(name);
        }

        lead.UpdateTriage(LeadStatus.Qualified, "call back", new FixedClock(Later));

        lead.OrganizationId.ShouldBe(OrganizationId);
        lead.BusinessId.ShouldBe(BusinessId);
        lead.SourceSearchId.ShouldBe(SourceSearchId);
        lead.CreatedAt.ShouldBe(CreatedAt);
    }

    [Fact]
    public void Lead_UpdateTriage_AllDefinedTransitionsAndBoundedNotes_AreAllowed()
    {
        var statuses = Enum.GetValues<LeadStatus>();
        statuses.ShouldBe([LeadStatus.New, LeadStatus.Reviewing, LeadStatus.Qualified, LeadStatus.NotInterested]);
        statuses.Select(s => (int)s).ShouldBe([0, 1, 2, 3]);

        foreach (var from in statuses)
        {
            foreach (var to in statuses)
            {
                var lead = Created();
                lead.UpdateTriage(from, "first", new FixedClock(CreatedAt));

                lead.UpdateTriage(to, "second", new FixedClock(Later));

                lead.Status.ShouldBe(to);
                lead.Note.ShouldBe("second");
            }
        }

        // The bound applies after trimming, and a blank note is no note.
        var bounded = Created();
        var longest = new string('n', Lead.NoteMaxLength);

        bounded.UpdateTriage(LeadStatus.Reviewing, $"  \n{longest}\t ", new FixedClock(Later));
        bounded.Note.ShouldBe(longest);

        bounded.UpdateTriage(LeadStatus.Reviewing, " \t\n ", new FixedClock(Later));
        bounded.Note.ShouldBeNull();

        bounded.UpdateTriage(LeadStatus.Reviewing, "  keep inner  spacing ", new FixedClock(Later));
        bounded.Note.ShouldBe("keep inner  spacing");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(99)]
    public void Lead_UpdateTriage_UndefinedStatusOrOverlongTrimmedNote_IsRejected(int status)
    {
        var lead = Created();
        lead.ClearDomainEvents();

        var undefined = Should.Throw<ArgumentException>(
            () => lead.UpdateTriage((LeadStatus)status, "note", new FixedClock(Later)));
        var overlong = Should.Throw<ArgumentException>(
            () => lead.UpdateTriage(LeadStatus.Qualified, $" {new string('n', Lead.NoteMaxLength + 1)} ", new FixedClock(Later)));

        undefined.ParamName.ShouldBeNull();
        overlong.Message.ShouldBe("Note must be 4000 characters or fewer.");
        overlong.ParamName.ShouldBeNull();
        lead.Status.ShouldBe(LeadStatus.New);
        lead.Note.ShouldBeNull();
        lead.UpdatedAt.ShouldBe(CreatedAt);
        lead.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Lead_UpdateTriage_UnchangedNormalizedValues_PreservesTimeAndRaisesNoEvent()
    {
        var fresh = Created();
        fresh.ClearDomainEvents();

        // New with no note equals New with a blank note.
        fresh.UpdateTriage(LeadStatus.New, "   ", new FixedClock(Later));

        fresh.UpdatedAt.ShouldBe(CreatedAt);
        fresh.DomainEvents.ShouldBeEmpty();

        var triaged = Created();
        triaged.UpdateTriage(LeadStatus.Reviewing, "call back", new FixedClock(Later));
        triaged.ClearDomainEvents();

        triaged.UpdateTriage(LeadStatus.Reviewing, "  call back\n", new FixedClock(Later.AddDays(1)));

        triaged.Status.ShouldBe(LeadStatus.Reviewing);
        triaged.Note.ShouldBe("call back");
        triaged.UpdatedAt.ShouldBe(Later);
        triaged.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Lead_UpdateTriage_ChangedValues_UpdatesTimeAndRaisesContentFreeEvent()
    {
        var lead = Created();
        lead.ClearDomainEvents();

        lead.UpdateTriage(LeadStatus.Qualified, "secret note", new FixedClock(Later));

        lead.UpdatedAt.ShouldBe(Later);
        var changed = lead.DomainEvents.ShouldHaveSingleItem();
        changed.ShouldBe(new LeadTriageChangedDomainEvent(lead.Id, OrganizationId, Later));
        ShouldBeContentFree(changed);

        // A note change alone is a change too.
        lead.ClearDomainEvents();
        var noteOnly = Later.AddMinutes(5);

        lead.UpdateTriage(LeadStatus.Qualified, null, new FixedClock(noteOnly));

        lead.Note.ShouldBeNull();
        lead.UpdatedAt.ShouldBe(noteOnly);
        lead.DomainEvents.ShouldHaveSingleItem().ShouldBe(new LeadTriageChangedDomainEvent(lead.Id, OrganizationId, noteOnly));
    }

    [Fact]
    public void Lead_MarkDeleted_RaisesDeletionEventWithoutNoteContent()
    {
        var lead = Created();
        lead.UpdateTriage(LeadStatus.NotInterested, "secret note", new FixedClock(Later));
        lead.ClearDomainEvents();
        var deletedAt = Later.AddHours(1);

        lead.MarkDeleted(new FixedClock(deletedAt));

        var deleted = lead.DomainEvents.ShouldHaveSingleItem();
        deleted.ShouldBe(new LeadDeletedDomainEvent(lead.Id, OrganizationId, BusinessId, deletedAt));
        ShouldBeContentFree(deleted);
        ShouldBeContentFree(new LeadCreatedDomainEvent(lead.Id, OrganizationId, BusinessId, CreatedAt));
    }

    // An event carries ids and times only: no text property could hold a note or provider content.
    private static void ShouldBeContentFree(IDomainEvent domainEvent)
    {
        domainEvent.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.PropertyType)
            .ShouldAllBe(t => t == typeof(LeadId) || t == typeof(BusinessId) || t == typeof(Guid) || t == typeof(DateTimeOffset));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
