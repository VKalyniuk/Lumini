using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.Platform.Bff.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class RequestPasswordResetTests
{
    private static readonly AuthEndpoints.ForgotPasswordRequest Request = new("dana@example.com");

    private static ICredentialApi Answering(Result? answer)
    {
        var credentials = Substitute.For<ICredentialApi>();
        credentials.RequestPasswordResetAsync(Arg.Any<RequestPasswordResetCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(answer!));

        return credentials;
    }

    private static Result Refused(HttpStatusCode status) =>
        new() { IsSuccess = false, StatusCode = status, ExceptionMessage = "refused" };

    private static Task<IResult> Handle(ICredentialApi credentials) =>
        RequestPasswordReset.HandleAsync(Request, credentials, NullLoggerFactory.Instance, CancellationToken.None);

    [Fact]
    public async Task RequestPasswordReset_ServiceSucceeds_ReturnsNoContent()
    {
        var credentials = Answering(new Result());

        var result = await Handle(credentials);

        result.ShouldBeOfType<NoContent>();
        await credentials.Received(1).RequestPasswordResetAsync(
            Arg.Is<RequestPasswordResetCommand>(command => command.Email == "dana@example.com"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RequestPasswordReset_ServiceRefusesEmptyAddress_PassesBadRequestThrough()
    {
        var result = await Handle(Answering(Refused(HttpStatusCode.BadRequest)));

        result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task RequestPasswordReset_NoAnswer_ReturnsBadGateway()
    {
        var result = await Handle(Answering(null));

        result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
    }

    [Fact]
    public async Task RequestPasswordReset_ServiceConflict_ReturnsNoContent()
    {
        // Lost a race to a completion - something only an eligible address can do.
        var result = await Handle(Answering(Refused(HttpStatusCode.Conflict)));

        result.ShouldBeOfType<NoContent>();
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task RequestPasswordReset_ServiceFails_ReturnsNoContent(HttpStatusCode status)
    {
        // Two first requests for one address collide on the primary key: again only eligible.
        var result = await Handle(Answering(Refused(status)));

        result.ShouldBeOfType<NoContent>();
    }
}
