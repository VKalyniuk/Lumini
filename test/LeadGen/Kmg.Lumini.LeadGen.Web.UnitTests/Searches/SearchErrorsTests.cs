using System.Net;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.LeadGen.Web.Searches;
using Refit;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchErrorsTests
{
    private static async Task<ApiException> Refused(HttpStatusCode status, string? body, string mediaType = "application/json")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://leadgen.test/api/searches");
        using var response = new HttpResponseMessage(status)
        {
            RequestMessage = request,
            Content = body is null ? null : new StringContent(body, Encoding.UTF8, mediaType)
        };

        return await ApiException.Create(request, HttpMethod.Post, response, HttpClientConfiguration.RefitSettings);
    }

    [Fact]
    public async Task SearchErrors_StatusOrTransportFailure_UsesSessionPolicyAndCorrectRecovery()
    {
        // Reads: 401 refreshes the session, 403 the grants; neither claims the search exists.
        SearchErrors.ForLoad(HttpStatusCode.Unauthorized).ShouldBe(new SearchProblem(SearchMessages.SessionEnded, SearchRecovery.RefreshSession));
        SearchErrors.ForLoad(HttpStatusCode.Forbidden).ShouldBe(new SearchProblem(SearchMessages.SearchUnavailable, SearchRecovery.RefreshPermissions));
        SearchErrors.ForLoad(HttpStatusCode.NotFound).ShouldBe(new SearchProblem(SearchMessages.SearchUnavailable, SearchRecovery.None));

        // A read that failed in transport, without an envelope or with a fault is offered again.
        SearchErrors.ForLoad(null).Recovery.ShouldBe(SearchRecovery.Retry);
        SearchErrors.ForLoad(HttpStatusCode.InternalServerError).Recovery.ShouldBe(SearchRecovery.Retry);
        SearchErrors.ForLoad(HttpStatusCode.BadGateway).Message.ShouldBe(SearchMessages.LoadFailed);

        // Runs: the same session policy for a definitive refusal ...
        SearchErrors.ForRun(HttpStatusCode.Unauthorized, null).Recovery.ShouldBe(SearchRecovery.RefreshSession);
        SearchErrors.ForRun(HttpStatusCode.Forbidden, "Forbidden.").ShouldBe(new SearchProblem(SearchMessages.RunForbidden, SearchRecovery.RefreshPermissions));

        // ... the service's validation message kept as text ...
        SearchErrors.ForRun(HttpStatusCode.BadRequest, "Location must be at most 200 characters.")
            .ShouldBe(new SearchProblem("Location must be at most 200 characters.", SearchRecovery.None));
        SearchErrors.ForRun(HttpStatusCode.BadRequest, null).Message.ShouldBe(SearchMessages.RunInvalid);

        // ... and anything without a definitive answer is an unknown outcome, never a retry.
        SearchErrors.ForRun(null, null).Recovery.ShouldBe(SearchRecovery.CheckHistory);
        SearchErrors.ForRun(HttpStatusCode.InternalServerError, "Boom.").Recovery.ShouldBe(SearchRecovery.CheckHistory);
        SearchErrors.ForRun(HttpStatusCode.GatewayTimeout, null).Recovery.ShouldBe(SearchRecovery.CheckHistory);
        SearchErrors.ForRun(HttpStatusCode.GatewayTimeout, null).Message.ShouldBe(SearchMessages.RunOutcomeUnknown);

        // The network gives no status; the SDK's refusal carries the service's envelope ...
        SearchErrors.Read(new HttpRequestException("The network is down.")).ShouldBe((null, null));
        SearchErrors.Read(new TaskCanceledException("The request timed out.")).ShouldBe((null, null));
        var envelope = await Refused(HttpStatusCode.Conflict, """{"isSuccess":false,"statusCode":409,"exceptionMessage":"The daily search quota is used up."}""");
        SearchErrors.Read(envelope).ShouldBe((HttpStatusCode.Conflict, "The daily search quota is used up."));

        // ... and a proxy's page or an empty body carries none: the status alone decides.
        var page = await Refused(HttpStatusCode.BadGateway, "<html>Bad gateway</html>", "text/html");
        SearchErrors.Read(page).ShouldBe((HttpStatusCode.BadGateway, null));
        var bare = await Refused(HttpStatusCode.Unauthorized, null);
        SearchErrors.Read(bare).ShouldBe((HttpStatusCode.Unauthorized, null));
    }
}
