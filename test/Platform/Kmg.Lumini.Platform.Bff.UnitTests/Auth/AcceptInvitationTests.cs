using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.Platform.Bff.Auth;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class AcceptInvitationTests
{
    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000002");

    private static readonly AuthEndpoints.AcceptInvitationRequest Request = new("raw-token", "a long enough one");

    private static ICredentialApi Answering(Result<Guid>? answer)
    {
        var credentials = Substitute.For<ICredentialApi>();
        credentials.AcceptInvitationAsync(Arg.Any<AcceptInvitationCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(answer!));

        return credentials;
    }

    [Fact]
    public async Task AcceptInvitation_Accepted_EndsEveryUserSessionAndReturnsNoContent()
    {
        var credentials = Answering(Result<Guid>.Success(DanaId));
        var sessions = Substitute.For<ISessionStore>();

        var result = await AcceptInvitation.HandleAsync(Request, credentials, sessions, CancellationToken.None);

        result.ShouldBeOfType<NoContent>();
        await credentials.Received(1).AcceptInvitationAsync(
            Arg.Is<AcceptInvitationCommand>(command => command.Token == "raw-token" && command.Password == "a long enough one"),
            Arg.Any<CancellationToken>());
        await sessions.Received(1).RemoveForUserAsync(DanaId, null, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task AcceptInvitation_ServiceRefuses_PassesStatusThroughAndKeepsSessions(HttpStatusCode status)
    {
        var sessions = Substitute.For<ISessionStore>();

        var result = await AcceptInvitation.HandleAsync(
            Request, Answering(Result<Guid>.Failure("refused", status)), sessions, CancellationToken.None);

        result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe((int)status);
        await sessions.DidNotReceive().RemoveForUserAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AcceptInvitation_ServiceGivesNoResult_Answers502()
    {
        var result = await AcceptInvitation.HandleAsync(
            Request, Answering(null), Substitute.For<ISessionStore>(), CancellationToken.None);

        result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status502BadGateway);
    }
}
