using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadPresentationTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid SearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    private static readonly Guid LeadOne = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    private static readonly Guid LeadTwo = Guid.Parse("e1000000-0000-0000-0000-000000000002");
    private static readonly ProductGrants SaveGrants = new(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: true);

    private static LeadBatchResult Result(LeadBatchStop stop, params LeadBatchItem[] items) =>
        new(items, LeadBatchSummary.Of(items), stop, new LeadTicket(1, Acme));

    [Fact]
    public void LeadPresentation_SelectionAndOutcomes_ExposeKeyboardFocusAndStatusText()
    {
        // Save controls only with Search Read and Lead Write, on a search where the caller stands.
        LeadPresentation.EntryFor(SaveGrants, Acme, Acme).ShouldBe(new LeadSaveEntry(true, true));
        LeadPresentation.EntryFor(SaveGrants, Acme, AcmeNetherlands).ShouldBe(LeadSaveEntry.None);
        LeadPresentation.EntryFor(SaveGrants with { LeadWrite = false }, Acme, Acme).ShouldBe(LeadSaveEntry.None);
        LeadPresentation.EntryFor(SaveGrants with { SearchRead = false }, Acme, Acme).ShouldBe(LeadSaveEntry.None);

        // Each result's checkbox is labelled by rank and reference, and its single save opens the
        // New lead page with ids only.
        var option = LeadPresentation.Option(SearchId, 2, "stored-place-2");
        option.InputId.ShouldBe("lead-select-2");
        option.SelectLabel.ShouldBe("Select result 2, reference stored-place-2");
        option.SaveOneLabel.ShouldBe("Save result 2 as a lead");
        option.SaveOnePath.ShouldBe($"leads/new?searchId={SearchId}&rank=2");

        // The count is a status in words; a refused activation says why, a problem as an alert.
        var count = LeadPresentation.SelectionStatus(2);
        (count.Text, count.Role, count.Live).ShouldBe(("2 results selected.", "status", "polite"));
        LeadPresentation.SelectionStatus(0).Text.ShouldBe("No results selected.");
        LeadPresentation.Refusal(LeadSelectionRefusal.None).ShouldBeNull();
        LeadPresentation.Refusal(LeadSelectionRefusal.Empty).ShouldNotBeNull().Role.ShouldBe("alert");
        LeadPresentation.Refusal(LeadSelectionRefusal.Busy).ShouldNotBeNull().Role.ShouldBe("status");
        LeadPresentation.Refusal(LeadSelectionRefusal.OtherOrganization).ShouldNotBeNull().Text.ShouldBe(LeadMessages.SelectionElsewhere);

        // The confirmation states how many and where.
        LeadMessages.ConfirmBatch(3, "Acme").ShouldStartWith("3 results are saved as leads in Acme");

        // While running, the progress is a polite status and focus stays where it is.
        var running = LeadPresentation.Running(
        [
            new LeadBatchItem(1, LeadBatchItemOutcome.Added, LeadOne, null),
            new LeadBatchItem(2, LeadBatchItemOutcome.NotAttempted, null, null),
            new LeadBatchItem(3, LeadBatchItemOutcome.NotAttempted, null, null)
        ]);
        running.FocusKey.ShouldBe(LeadPresentation.RunningFocusKey);
        running.Announcement.Text.ShouldBe("Saving result 2 of 3...");
        running.Announcement.Role.ShouldBe("status");
        running.Lines.ShouldBeEmpty();

        // Every outcome is said in words, per result and in the counts; a mixed batch is an alert,
        // and its summary takes focus.
        var problem = new LeadProblem("That result is not in this search.", LeadRecovery.None);
        var mixed = LeadPresentation.Finished(
            Result(
                LeadBatchStop.OutcomeUnknown,
                new LeadBatchItem(1, LeadBatchItemOutcome.Added, LeadOne, null),
                new LeadBatchItem(2, LeadBatchItemOutcome.AlreadySaved, LeadTwo, null),
                new LeadBatchItem(3, LeadBatchItemOutcome.Failed, null, problem),
                new LeadBatchItem(4, LeadBatchItemOutcome.Unknown, null, null),
                new LeadBatchItem(5, LeadBatchItemOutcome.NotAttempted, null, null)),
            showsLeads: true);
        mixed.FocusKey.ShouldBe(LeadPresentation.FinishedFocusKey);
        mixed.Announcement.Text.ShouldBe("1 saved as new leads, 1 already saved, 1 not saved, 1 without an answer, 1 not attempted.");
        (mixed.Announcement.Role, mixed.Announcement.Live).ShouldBe(("alert", "assertive"));
        mixed.Stopped.ShouldBe(LeadMessages.BatchStoppedUnknown);
        mixed.Lines.Select(line => line.Text).ShouldBe(
        [
            "Result 1: saved as a new lead.",
            "Result 2: already saved as a lead here. Its status and note are unchanged.",
            "Result 3: not saved. That result is not in this search.",
            LeadMessages.BatchUnknown(4),
            "Result 5: not attempted."
        ]);
        mixed.Lines.Select(line => line.LeadPath).ShouldBe([$"leads/{LeadOne}", $"leads/{LeadTwo}", null, null, null]);

        // A clean batch is a polite status, and without Lead Read no line links to a lead.
        var clean = LeadPresentation.Finished(
            Result(LeadBatchStop.None, new LeadBatchItem(1, LeadBatchItemOutcome.Added, LeadOne, null)),
            showsLeads: false);
        clean.Announcement.Role.ShouldBe("status");
        clean.Stopped.ShouldBeNull();
        clean.Lines.Single().LeadPath.ShouldBeNull();
    }
}
