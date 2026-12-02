using System.Net;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Auth;

// Spec LG-006, rule 3: invitation acceptance, forgot/reset password and change-password as the
// Platform BFF answers them - every session belonging with the old password ends, a refusal's
// status travels back, and asking for a reset link never tells who has an account.
public class AccountRecoveryTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid DanasSession = new("5e000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    private static Result Refused(HttpStatusCode status) =>
        new() { IsSuccess = false, StatusCode = status, ExceptionMessage = "refused" };

    private static int StatusOf(IResult result) => result switch
    {
        NoContent => StatusCodes.Status204NoContent,
        _ => result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode
    };

    [Fact]
    public async Task AccountRecovery_Success_PreservesPlatformRevocationAndStatusRules()
    {
        var credentials = Substitute.For<ICredentialApi>();
        var sessions = Substitute.For<ISessionStore>();
        var cancellation = CancellationToken.None;

        // Following an invitation link or a reset link ends every session the person held:
        // they all belong with the old password, and the page sends them to sign in.
        credentials.AcceptInvitationAsync(Arg.Any<AcceptInvitationCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<Guid>.Success(Dana)));
        credentials.ResetPasswordAsync(Arg.Any<ResetPasswordCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<Guid>.Success(Dana)));

        StatusOf(await AcceptInvitation.HandleAsync(new("invitation-token", "a long enough one"), credentials, sessions, cancellation))
            .ShouldBe(StatusCodes.Status204NoContent);
        StatusOf(await ResetPassword.HandleAsync(new("reset-token", "a long enough one"), credentials, sessions, cancellation))
            .ShouldBe(StatusCodes.Status204NoContent);
        await sessions.Received(2).RemoveForUserAsync(Dana, null, Arg.Any<CancellationToken>());

        // Changing one's own password ends every other session, in every application, and
        // lifts an outstanding forced change from this one.
        sessions.ClearReceivedCalls();
        credentials.ChangePasswordAsync(Arg.Any<ChangePasswordCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new Result()));
        var current = new CurrentSession
        {
            Value = SessionPolicy.Start(DanasSession, Dana, LeadGenApplication, "lumini:local", Dana.ToString(), mustChangePassword: true, activeOrganizationId: null, now: Now)
        };

        StatusOf(await AuthEndpoints.ChangePasswordAsync(new("old one", "a new long one"), credentials, sessions, current, cancellation))
            .ShouldBe(StatusCodes.Status204NoContent);
        await sessions.Received(1).RemoveForUserAsync(Dana, DanasSession, Arg.Any<CancellationToken>());
        await sessions.Received(1).ClearMustChangePasswordAsync(DanasSession, Arg.Any<CancellationToken>());

        // A refusal keeps every session and answers with the service's own status.
        sessions.ClearReceivedCalls();
        credentials.AcceptInvitationAsync(Arg.Any<AcceptInvitationCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<Guid>.Failure("refused", HttpStatusCode.NotFound)));
        credentials.ResetPasswordAsync(Arg.Any<ResetPasswordCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<Guid>.Failure("refused", HttpStatusCode.Conflict)));
        credentials.ChangePasswordAsync(Arg.Any<ChangePasswordCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Refused(HttpStatusCode.BadRequest)));

        StatusOf(await AcceptInvitation.HandleAsync(new("invitation-token", "a long enough one"), credentials, sessions, cancellation))
            .ShouldBe(StatusCodes.Status404NotFound);
        StatusOf(await ResetPassword.HandleAsync(new("reset-token", "a long enough one"), credentials, sessions, cancellation))
            .ShouldBe(StatusCodes.Status409Conflict);
        StatusOf(await AuthEndpoints.ChangePasswordAsync(new("wrong", "a new long one"), credentials, sessions, current, cancellation))
            .ShouldBe(StatusCodes.Status400BadRequest);
        sessions.ReceivedCalls().ShouldBeEmpty();

        // Asking for a reset link: success and every refusal only an eligible address can run
        // into answer alike; a bad address is answered as it is; no answer at all is a 502.
        (Result? Answer, int Status)[] resetRequests =
        [
            (new Result(), StatusCodes.Status204NoContent),
            (Refused(HttpStatusCode.Conflict), StatusCodes.Status204NoContent),
            (Refused(HttpStatusCode.InternalServerError), StatusCodes.Status204NoContent),
            (Refused(HttpStatusCode.BadRequest), StatusCodes.Status400BadRequest),
            (null, StatusCodes.Status502BadGateway)
        ];
        foreach (var (answer, status) in resetRequests)
        {
            credentials.RequestPasswordResetAsync(Arg.Any<RequestPasswordResetCommand>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(answer!));

            StatusOf(await RequestPasswordReset.HandleAsync(new("dana@example.test"), credentials, NullLoggerFactory.Instance, cancellation))
                .ShouldBe(status);
        }

        sessions.ReceivedCalls().ShouldBeEmpty();
    }
}
