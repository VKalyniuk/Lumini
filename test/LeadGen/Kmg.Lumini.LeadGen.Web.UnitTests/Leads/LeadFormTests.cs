using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadFormTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task LeadForm_InvalidStatusOrNote_DoesNotSendUpdate()
    {
        // Only the defined statuses are offered.
        LeadForm.Statuses.ShouldBe([LeadStatus.New, LeadStatus.Reviewing, LeadStatus.Qualified, LeadStatus.NotInterested]);

        // A status that is not defined, or a note longer than the limit once trimmed, is not valid.
        var form = new LeadForm((LeadStatus)99, null);
        form.ToCommand(LeadId).ShouldBeNull();
        form.StatusError.ShouldBe(LeadMessages.StatusInvalid);
        form.NoteError.ShouldBeNull();

        form.Status = LeadStatus.Qualified;
        form.Note = "  " + new string('a', LeadForm.NoteMaxLength + 1) + "  ";
        form.ToCommand(LeadId).ShouldBeNull();
        form.StatusError.ShouldBeNull();
        form.NoteError.ShouldBe(LeadMessages.NoteTooLong(4000));

        // Exactly the limit after trimming is valid, and is sent trimmed.
        form.Note = "  " + new string('a', LeadForm.NoteMaxLength) + "  ";
        form.ToCommand(LeadId).ShouldNotBeNull().Note.ShouldBe(new string('a', LeadForm.NoteMaxLength));
        form.NoteError.ShouldBeNull();

        // A blank note clears it.
        form.Note = " \t\n ";
        form.ToCommand(LeadId).ShouldNotBeNull().Note.ShouldBeNull();

        // On the page, an invalid draft issues no PUT and stays as it was typed.
        var leads = LeadDetailStateTests.Api(LeadDetailStateTests.Lead());
        using var detail = new LeadDetailState(leads, LeadDetailStateTests.ReadyIn(Acme));
        await detail.LoadAsync(LeadId);
        detail.BeginEdit();
        var draft = detail.Draft.ShouldNotBeNull();
        draft.Note = new string('b', LeadForm.NoteMaxLength + 1);
        (await detail.SaveEditAsync()).ShouldBeNull();
        draft.Status = (LeadStatus)(-1);
        draft.Note = "fine";
        (await detail.SaveEditAsync()).ShouldBeNull();

        await leads.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());
        detail.Draft.ShouldBeSameAs(draft);
        detail.EditProblem.ShouldBeNull();
    }

    [Fact]
    public async Task LeadForm_SaveCancelOrFailure_PreservesDeclaredEditFlow()
    {
        var leads = LeadDetailStateTests.Api(LeadDetailStateTests.Lead());
        leads.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromResult<Result>(LeadDetailStateTests.Failure(HttpStatusCode.BadRequest, "Note must be 4000 characters or fewer.")),
                _ => Task.FromException<Result>(new HttpRequestException("The network is down.")),
                _ => Task.FromResult<Result>(LeadDetailStateTests.Failure(HttpStatusCode.Unauthorized, "Unauthorized.")),
                _ => Task.FromResult(new Result()));
        var context = LeadDetailStateTests.ReadyIn(Acme);
        using var detail = new LeadDetailState(leads, context);
        await detail.LoadAsync(LeadId);

        // Cancel discards the draft without asking and returns to the detail; nothing is sent.
        detail.BeginEdit();
        detail.Draft.ShouldNotBeNull().Note = "Unsaved words.";
        detail.CancelEdit(LeadId).ShouldBe($"leads/{LeadId}");
        detail.Draft.ShouldBeNull();
        await leads.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());

        // A fresh edit starts from the lead as read, not from the discarded draft.
        detail.BeginEdit();
        var draft = detail.Draft.ShouldNotBeNull();
        draft.Note.ShouldBe("Call after the holidays.");
        draft.Status = LeadStatus.NotInterested;
        draft.Note = "Not now.";

        // A refusal keeps the draft with the service's words; nothing is resent by itself.
        (await detail.SaveEditAsync()).ShouldBeNull();
        detail.Draft.ShouldBeSameAs(draft);
        detail.EditProblem.ShouldBe(new LeadProblem("Note must be 4000 characters or fewer.", LeadRecovery.None));

        // A lost answer keeps the draft and says the outcome is unknown.
        (await detail.SaveEditAsync()).ShouldBeNull();
        detail.Draft.ShouldBeSameAs(draft);
        detail.EditProblem.ShouldBe(new LeadProblem(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload));

        // A 401 asks for the session again; the draft is still there.
        (await detail.SaveEditAsync()).ShouldBeNull();
        detail.EditProblem.ShouldBe(new LeadProblem(LeadMessages.SessionEnded, LeadRecovery.RefreshSession));
        detail.Draft.ShouldBeSameAs(draft);

        // Save sends the triage and returns to the detail, where the outcome is announced.
        (await detail.SaveEditAsync()).ShouldBe($"leads/{LeadId}");
        detail.Draft.ShouldBeNull();
        detail.EditProblem.ShouldBeNull();
        context.TakeAnnouncement(LeadId).ShouldBe(LeadMessages.Saved);

        // Every attempt was one explicit Save: four in all, each the same triage.
        await leads.Received(4).UpdateAsync(LeadId, Arg.Is<UpdateLeadCommand>(command =>
            command.Id == LeadId && command.Status == LeadStatus.NotInterested && command.Note == "Not now."), Arg.Any<CancellationToken>());

        // A switch drops an unsaved draft: another organization never inherits its note.
        await detail.LoadAsync(LeadId);
        detail.BeginEdit();
        detail.Draft.ShouldNotBeNull().Note = "Unsaved words.";
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        detail.Draft.ShouldBeNull();
        detail.Lead.ShouldBeNull();
        detail.Load.ShouldBe(LeadDetailLoad.None);
        (await detail.SaveEditAsync()).ShouldBeNull();
        await leads.Received(4).UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());
    }
}
