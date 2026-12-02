using System.Net;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;
using Refit;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadErrorsTests
{
    private static async Task<ApiException> Refused(HttpStatusCode status, string? body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://leadgen.test/api/leads/e1000000-0000-0000-0000-000000000001");
        using var response = new HttpResponseMessage(status)
        {
            RequestMessage = request,
            Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json")
        };

        return await ApiException.Create(request, HttpMethod.Put, response, HttpClientConfiguration.RefitSettings);
    }

    [Fact]
    public async Task LeadErrors_EnvelopeFailureOrReal401_UsesCorrectRecoveryWithoutReplay()
    {
        // An envelope that is not a success is a failure, whatever transport status carried it:
        // its own status decides, and a success carries nothing to read.
        var envelope = new Result { IsSuccess = false, StatusCode = HttpStatusCode.Forbidden, ExceptionMessage = "Forbidden." };
        LeadErrors.Read(envelope).ShouldBe((HttpStatusCode.Forbidden, "Forbidden."));
        LeadErrors.Read(Result<LeadDto?>.Success(null)).ShouldBe((null, null));
        LeadErrors.Read<object>(null).ShouldBe((null, null));

        // A real 401, thrown by the SDK, and one in an envelope both ask for the session again.
        var thrown = await Refused(HttpStatusCode.Unauthorized, null);
        LeadErrors.Read(thrown).ShouldBe((HttpStatusCode.Unauthorized, null));
        LeadErrors.ForChange(LeadErrors.Read(thrown).Status, null).ShouldBe(new LeadProblem(LeadMessages.SessionEnded, LeadRecovery.RefreshSession));
        LeadErrors.ForList(HttpStatusCode.Unauthorized).Recovery.ShouldBe(LeadRecovery.RefreshSession);
        LeadErrors.ForLead(HttpStatusCode.Unauthorized).Recovery.ShouldBe(LeadRecovery.RefreshSession);

        // A 403 refreshes the grants; by id it does not say whether the lead exists.
        LeadErrors.ForList(HttpStatusCode.Forbidden).ShouldBe(new LeadProblem(LeadMessages.ListForbidden, LeadRecovery.RefreshPermissions));
        LeadErrors.ForLead(HttpStatusCode.Forbidden).ShouldBe(new LeadProblem(LeadMessages.LeadUnavailable, LeadRecovery.RefreshPermissions));
        LeadErrors.ForLead(HttpStatusCode.NotFound).ShouldBe(new LeadProblem(LeadMessages.LeadUnavailable, LeadRecovery.None));
        LeadErrors.ForChange(HttpStatusCode.Forbidden, "Forbidden.").ShouldBe(new LeadProblem(LeadMessages.ChangeForbidden, LeadRecovery.RefreshPermissions));
        LeadErrors.ForChange(HttpStatusCode.NotFound, null).ShouldBe(new LeadProblem(LeadMessages.LeadUnavailable, LeadRecovery.None));

        // The service's validation and conflict messages are kept; without words, ours.
        var conflict = await Refused(HttpStatusCode.Conflict, """{"isSuccess":false,"statusCode":409,"exceptionMessage":"The lead was removed. Reload and try again."}""");
        var (conflictStatus, conflictMessage) = LeadErrors.Read(conflict);
        LeadErrors.ForChange(conflictStatus, conflictMessage).ShouldBe(new LeadProblem("The lead was removed. Reload and try again.", LeadRecovery.None));
        LeadErrors.ForChange(HttpStatusCode.Conflict, " ").Message.ShouldBe(LeadMessages.ChangeConflict);
        LeadErrors.ForChange(HttpStatusCode.BadRequest, "Note must be at most 4000 characters.")
            .ShouldBe(new LeadProblem("Note must be at most 4000 characters.", LeadRecovery.None));
        LeadErrors.ForChange(HttpStatusCode.BadRequest, null).Message.ShouldBe(LeadMessages.ChangeInvalid);

        // A refusal the transport carried as a success is still a refusal, and offers nothing to repeat.
        var oddEnvelope = new Result { IsSuccess = false, StatusCode = HttpStatusCode.OK, ExceptionMessage = "Refused." };
        LeadErrors.ForChange(LeadErrors.Read(oddEnvelope).Status, "Refused.").ShouldBe(new LeadProblem(LeadMessages.ChangeRefused, LeadRecovery.None));

        // No answer, or a fault: the change may have been made - reload, never a retry of the write.
        LeadErrors.Read(new HttpRequestException("The network is down.")).ShouldBe((null, null));
        LeadErrors.ForChange(null, null).ShouldBe(new LeadProblem(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload));
        LeadErrors.ForChange(HttpStatusCode.InternalServerError, "Boom.").Recovery.ShouldBe(LeadRecovery.Reload);
        LeadErrors.ForChange(HttpStatusCode.GatewayTimeout, null).Recovery.ShouldBe(LeadRecovery.Reload);
        HttpStatusCode?[] statuses = [null, HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden,
            HttpStatusCode.NotFound, HttpStatusCode.Conflict, HttpStatusCode.InternalServerError, HttpStatusCode.BadGateway];
        statuses.Select(status => LeadErrors.ForChange(status, null).Recovery).ShouldNotContain(LeadRecovery.Retry);

        // Reads that may answer differently next time offer an explicit retry.
        LeadErrors.ForList(null).Recovery.ShouldBe(LeadRecovery.Retry);
        LeadErrors.ForLead(HttpStatusCode.BadGateway).ShouldBe(new LeadProblem(LeadMessages.LeadLoadFailed, LeadRecovery.Retry));

        // The list page reads the envelope, not the transport: a 401 in it is a session problem,
        // and the list does not ask again by itself.
        var api = Substitute.For<ILeadApi>();
        api.GetListAsync(Arg.Any<GetLeadsQuery>(), Arg.Any<CancellationToken>())
            .Returns(Result<PaginatedList<LeadSummaryDto>>.Failure("Unauthorized.", HttpStatusCode.Unauthorized));
        using var history = new LeadHistory(api);
        await history.LoadAsync(Guid.Parse("c2000000-0000-0000-0000-000000000001"));
        history.State.ShouldBe(LeadHistoryState.Error);
        history.Problem.ShouldBe(new LeadProblem(LeadMessages.SessionEnded, LeadRecovery.RefreshSession));
        await api.Received(1).GetListAsync(Arg.Any<GetLeadsQuery>(), Arg.Any<CancellationToken>());
    }
}
