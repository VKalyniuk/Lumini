using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadNoteFeedbackTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherLeadId = Guid.Parse("e1000000-0000-0000-0000-000000000002");

    [Fact]
    public void LeadNoteFeedback_NullBlankOrTrimmedText_MatchesDomainNormalization()
    {
        // The bound is the domain's Lead.NoteMaxLength, mirrored: the client does not reference the domain.
        LeadNoteFeedback.MaxLength.ShouldBe(4000);
        LeadForm.NoteMaxLength.ShouldBe(LeadNoteFeedback.MaxLength);

        // Null and blank count zero and are sent as null, as Lead.UpdateTriage keeps them.
        foreach (var blank in new[] { null, string.Empty, " ", " \t\r\n ", "  " })
        {
            LeadNoteFeedback.Normalize(blank).ShouldBeNull();
            LeadNoteFeedback.Count(blank).ShouldBe(0);
            LeadNoteFeedback.IsValid(blank).ShouldBeTrue();
        }

        // Anything else is trimmed with string.Trim and counted after trimming.
        LeadNoteFeedback.Normalize("  Call back.\t\n").ShouldBe("Call back.");
        LeadNoteFeedback.Count("  Call back.\t\n").ShouldBe(10);
        LeadNoteFeedback.CountText("  Call back.\t\n").ShouldBe(LeadMessages.NoteCount(10, 4000));
        LeadNoteFeedback.CountText(null).ShouldBe("0 / 4000 characters");

        // The form sends what the helper normalizes, not a second rule of its own.
        LeadForm.Normalize("  Call back.\t\n").ShouldBe(LeadNoteFeedback.Normalize("  Call back.\t\n"));
        new LeadForm(LeadStatus.New, " \n ").ToCommand(LeadId).ShouldNotBeNull().Note.ShouldBeNull();
        new LeadForm(LeadStatus.New, "  Call back.  ").ToCommand(LeadId).ShouldNotBeNull().Note.ShouldBe("Call back.");
    }

    [Fact]
    public void LeadNoteFeedback_EmojiAndInteriorNewlines_CountsUtf16WithoutRewriting()
    {
        // A surrogate pair counts two code units, as string.Length does on the service.
        LeadNoteFeedback.Count("\U0001F600").ShouldBe(2);

        // Interior newlines and spaces stay as typed: no newline rewriting, no Unicode normalization.
        const string note = " Line one\r\n\r\n  Line \U0001F44D two \n";
        LeadNoteFeedback.Normalize(note).ShouldBe("Line one\r\n\r\n  Line \U0001F44D two");
        LeadNoteFeedback.Count(note).ShouldBe("Line one\r\n\r\n  Line \U0001F44D two".Length);
        LeadNoteFeedback.Count(note).ShouldBe(25);

        // A decomposed accent is two code units and is not composed into one.
        LeadNoteFeedback.Normalize("é").ShouldBe("é");
        LeadNoteFeedback.Count("é").ShouldBe(2);

        // At the bound, an emoji that pushes past it makes the note too long.
        var atBound = new string('a', LeadNoteFeedback.MaxLength - 2) + "\U0001F600";
        LeadNoteFeedback.IsValid(atBound).ShouldBeTrue();
        LeadNoteFeedback.IsValid(atBound + "a").ShouldBeFalse();
    }

    [Fact]
    public void LeadNoteFeedback_BoundaryOrOversizedDraft_PreservesRawInputAndBlocksInvalidSave()
    {
        var form = new LeadForm(LeadStatus.Reviewing, null);

        // 3999 and 4000 code units are valid; 4000 is sent trimmed.
        form.Note = new string('a', 3999);
        form.NoteError.ShouldBeNull();
        form.ToCommand(LeadId).ShouldNotBeNull();

        form.Note = "   " + new string('a', 4000) + "\n\n";
        form.NoteError.ShouldBeNull();
        form.NoteFeedback.Valid.ShouldBeTrue();
        form.ToCommand(LeadId).ShouldNotBeNull().Note.ShouldBe(new string('a', 4000));

        // A whitespace-heavy paste longer than the bound raw is still valid once trimmed.
        var padded = new string(' ', 3000) + new string('b', 4000) + new string('\n', 3000);
        form.Note = padded;
        form.NoteError.ShouldBeNull();
        form.Note.ShouldBe(padded);

        // 4001 is kept as pasted, shows the error and issues no update.
        var oversized = "  " + new string('c', 4001) + "  ";
        form.Note = oversized;
        form.Note.ShouldBe(oversized);
        form.NoteFeedback.Valid.ShouldBeFalse();
        form.NoteError.ShouldBe(LeadMessages.NoteTooLong(4000));
        form.ToCommand(LeadId).ShouldBeNull();
        form.Note.ShouldBe(oversized);

        // The status rule from LG-009 still applies on its own.
        form.Note = "fine";
        form.Status = (LeadStatus)42;
        form.ToCommand(LeadId).ShouldBeNull();
        form.StatusError.ShouldBe(LeadMessages.StatusInvalid);
        form.NoteError.ShouldBeNull();
    }

    [Fact]
    public void LeadNoteFeedback_ValidityTransitions_AnnouncesOnlyStateChanges()
    {
        var valid = new string('a', 4000);
        var invalid = new string('a', 4001);
        var feedback = new LeadNoteFeedback("start");
        feedback.Announcement.ShouldBeNull();

        // Typing within the bound says nothing.
        feedback.Observe("start and more").ShouldBeNull();
        feedback.Observe(valid).ShouldBeNull();
        feedback.Announcement.ShouldBeNull();

        // Crossing over is announced once; further keystrokes over the bound add nothing.
        feedback.Observe(invalid).ShouldBe(LeadMessages.NoteOverLimit(4000));
        feedback.Valid.ShouldBeFalse();
        feedback.Observe(invalid + "a").ShouldBeNull();
        feedback.Observe(invalid + "aa").ShouldBeNull();
        feedback.Announcement.ShouldBe(LeadMessages.NoteOverLimit(4000));

        // Coming back is announced once too.
        feedback.Observe(valid).ShouldBe(LeadMessages.NoteWithinLimit(4000));
        feedback.Valid.ShouldBeTrue();
        feedback.Observe("short").ShouldBeNull();
        feedback.Announcement.ShouldBe(LeadMessages.NoteWithinLimit(4000));

        // A draft that opens invalid starts invalid and announces nothing until it changes state.
        var opened = new LeadNoteFeedback(invalid);
        opened.Valid.ShouldBeFalse();
        opened.Observe(invalid + "b").ShouldBeNull();
        opened.Announcement.ShouldBeNull();

        // The form feeds every note change to its own feedback.
        var form = new LeadForm(LeadStatus.New, null);
        form.Note = invalid;
        form.NoteFeedback.Announcement.ShouldBe(LeadMessages.NoteOverLimit(4000));
        form.Note = "ok";
        form.NoteFeedback.Announcement.ShouldBe(LeadMessages.NoteWithinLimit(4000));
    }

    [Fact]
    public async Task LeadNoteFeedback_InvalidOrBusySubmit_DoesNotDispatchPut()
    {
        var late = new TaskCompletionSource<Result>();
        var leads = LeadDetailStateTests.Api(LeadDetailStateTests.Lead());
        leads.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>()).Returns(late.Task);
        using var detail = new LeadDetailState(leads, LeadDetailStateTests.ReadyIn(Acme));
        await detail.LoadAsync(LeadId);
        detail.BeginEdit();
        var draft = detail.Draft.ShouldNotBeNull();

        // An oversized note sends nothing and keeps the draft as typed.
        var oversized = new string('x', 4001);
        draft.Note = oversized;
        (await detail.SaveEditAsync()).ShouldBeNull();
        await leads.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());
        detail.Draft.ShouldBeSameAs(draft);
        draft.Note.ShouldBe(oversized);

        // A valid note is sent once, normalized; a second Save while it is in flight sends nothing.
        draft.Note = "  " + new string('x', 4000) + "  ";
        var first = detail.SaveEditAsync();
        detail.IsBusy.ShouldBeTrue();
        (await detail.SaveEditAsync()).ShouldBeNull();
        await leads.Received(1).UpdateAsync(LeadId, Arg.Is<UpdateLeadCommand>(command =>
            command.Note == new string('x', 4000)), Arg.Any<CancellationToken>());

        late.SetResult(new Result());
        (await first).ShouldBe($"leads/{LeadId}");
        detail.IsBusy.ShouldBeFalse();
        await leads.Received(1).UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadNoteFeedback_FailureCancelOrContextChange_PreservesOrDiscardsCorrectDraft()
    {
        var leads = LeadDetailStateTests.Api(LeadDetailStateTests.Lead());
        leads.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(LeadDetailStateTests.Failure(HttpStatusCode.ServiceUnavailable, "Down.")));
        var context = LeadDetailStateTests.ReadyIn(Acme);
        using var detail = new LeadDetailState(leads, context);
        await detail.LoadAsync(LeadId);

        // A failed write keeps the raw draft, whitespace and all.
        detail.BeginEdit();
        var draft = detail.Draft.ShouldNotBeNull();
        draft.Note = "  Keep\r\nthis.  ";
        (await detail.SaveEditAsync()).ShouldBeNull();
        detail.EditProblem.ShouldNotBeNull();
        detail.Draft.ShouldBeSameAs(draft);
        draft.Note.ShouldBe("  Keep\r\nthis.  ");

        // Cancel discards it at once; a new edit starts from the lead with fresh feedback.
        draft.Note = new string('y', 4001);
        detail.CancelEdit(LeadId).ShouldBe($"leads/{LeadId}");
        detail.Draft.ShouldBeNull();
        detail.BeginEdit();
        var fresh = detail.Draft.ShouldNotBeNull();
        fresh.ShouldNotBeSameAs(draft);
        fresh.Note.ShouldBe("Call after the holidays.");
        fresh.NoteFeedback.ShouldNotBeSameAs(draft.NoteFeedback);
        fresh.NoteFeedback.Announcement.ShouldBeNull();
        fresh.NoteError.ShouldBeNull();

        // A switch of organization drops the draft and its feedback.
        fresh.Note = new string('y', 4001);
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        detail.Draft.ShouldBeNull();
        (await detail.SaveEditAsync()).ShouldBeNull();
        await leads.Received(1).UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());

        // A save still in flight when another lead is opened lands nowhere: the new lead's draft is untouched.
        var late = new TaskCompletionSource<Result>();
        var slow = LeadDetailStateTests.Api(LeadDetailStateTests.Lead());
        slow.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>()).Returns(late.Task);
        var slowContext = LeadDetailStateTests.ReadyIn(Acme);
        using var moving = new LeadDetailState(slow, slowContext);
        await moving.LoadAsync(LeadId);
        moving.BeginEdit();
        moving.Draft.ShouldNotBeNull().Note = "For the first lead.";
        var pending = moving.SaveEditAsync();

        await moving.LoadAsync(OtherLeadId);
        moving.BeginEdit();
        var other = moving.Draft.ShouldNotBeNull();
        other.Note = "For the second lead.";

        late.SetResult(LeadDetailStateTests.Failure(HttpStatusCode.ServiceUnavailable, "Down."));
        (await pending).ShouldBeNull();
        moving.Draft.ShouldBeSameAs(other);
        other.Note.ShouldBe("For the second lead.");
        moving.EditProblem.ShouldBeNull();
        slowContext.TakeAnnouncement(LeadId).ShouldBeNull();
    }
}
