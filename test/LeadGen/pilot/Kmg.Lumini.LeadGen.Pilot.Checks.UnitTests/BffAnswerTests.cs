using System.Net;

namespace Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests;

public sealed class BffAnswerTests
{
    private const string Json = "application/json";

    [Fact]
    public void IsFailedResult_200EnvelopeWithStatusAndNoData_IsRefusal()
    {
        var answer = new BffAnswer(200, Json, """{"isSuccess":false,"isFailure":true,"statusCode":403,"exceptionMessage":"Forbidden."}""");

        answer.IsFailedResult(HttpStatusCode.Forbidden).ShouldBeTrue();
        answer.IsSuccessfulResult.ShouldBeFalse();
    }

    [Theory]
    [InlineData(403, """{"isSuccess":false,"statusCode":403}""")]
    [InlineData(200, """{"isSuccess":false,"statusCode":401}""")]
    [InlineData(200, """{"isSuccess":true,"statusCode":200}""")]
    [InlineData(200, """{"isSuccess":false,"statusCode":403,"data":{"id":"x"}}""")]
    [InlineData(200, """{"isSuccess":false}""")]
    [InlineData(200, "<!DOCTYPE html><html></html>")]
    [InlineData(200, "")]
    public void IsFailedResult_AnythingElse_IsNotTheDecidedRefusal(int status, string body)
    {
        new BffAnswer(status, Json, body).IsFailedResult(HttpStatusCode.Forbidden).ShouldBeFalse();
    }

    [Fact]
    public void IsFailedResult_StatusCodeByName_IsRead()
    {
        new BffAnswer(200, Json, """{"isSuccess":false,"statusCode":"Unauthorized"}""")
            .IsFailedResult(HttpStatusCode.Unauthorized).ShouldBeTrue();
    }

    [Fact]
    public void IsSuccessfulResult_200WithFailedEnvelope_IsNotASuccessfulRead()
    {
        new BffAnswer(200, Json, """{"isSuccess":false,"statusCode":500}""").IsSuccessfulResult.ShouldBeFalse();
    }

    [Fact]
    public void IsSuccessfulResult_201WithSuccessfulEnvelope_IsOnlyASuccessEnvelope()
    {
        var answer = new BffAnswer(201, Json, """{"isSuccess":true,"statusCode":201,"data":"x"}""");

        answer.IsSuccessfulResult.ShouldBeFalse();
        answer.IsSuccessEnvelope.ShouldBeTrue();
    }

    [Theory]
    [InlineData("""{"signedIn":false,"mustChangePassword":false}""", true)]
    [InlineData("""{"signedIn":true,"mustChangePassword":false}""", false)]
    [InlineData("""{"signedIn":false,"mustChangePassword":true}""", false)]
    [InlineData("""{"signedIn":false}""", false)]
    [InlineData("not json", false)]
    public void IsSignedOutSession_SessionAnswer_MatchesOnlyBothFalse(string body, bool expected)
    {
        new BffAnswer(200, Json, body).IsSignedOutSession.ShouldBe(expected);
    }

    [Fact]
    public void IsSignedOutSession_Non200_IsNotASessionAnswer()
    {
        new BffAnswer(401, Json, """{"signedIn":false,"mustChangePassword":false}""").IsSignedOutSession.ShouldBeFalse();
    }

    [Theory]
    [InlineData(200, Json, "{}", true)]
    [InlineData(404, "text/html", "", true)]
    [InlineData(404, null, "  <!DOCTYPE html><html></html>", true)]
    [InlineData(404, null, "<html lang=\"en\"></html>", true)]
    [InlineData(404, null, "", false)]
    [InlineData(404, Json, """{"title":"Not Found"}""", false)]
    [InlineData(405, null, "", false)]
    public void IsSpaDocument_Answer_DetectsSuccessOrHtml(int status, string? mediaType, string body, bool expected)
    {
        new BffAnswer(status, mediaType, body).IsSpaDocument.ShouldBe(expected);
    }

    [Fact]
    public void ListItems_SuccessfulPage_ReturnsIdsAndOrganizations()
    {
        var answer = new BffAnswer(200, Json, """
            {"isSuccess":true,"statusCode":200,"data":{"skip":0,"take":100,"totalCount":2,"items":[
              {"id":"11111111-1111-1111-1111-111111111111","organizationId":"22222222-2222-2222-2222-222222222222"},
              {"id":"33333333-3333-3333-3333-333333333333","organizationId":"44444444-4444-4444-4444-444444444444"}]}}
            """);

        answer.ListItems().ShouldBe(
        [
            (new Guid("11111111-1111-1111-1111-111111111111"), new Guid("22222222-2222-2222-2222-222222222222")),
            (new Guid("33333333-3333-3333-3333-333333333333"), new Guid("44444444-4444-4444-4444-444444444444")),
        ]);
    }

    [Fact]
    public void ListItems_FailedEnvelope_ReturnsNone()
    {
        new BffAnswer(200, Json, """{"isSuccess":false,"statusCode":403}""").ListItems().ShouldBeEmpty();
    }
}
