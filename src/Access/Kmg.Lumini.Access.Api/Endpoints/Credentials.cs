using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Api.Endpoints;

/// <summary>
/// Everything that carries a password, on a resource of its own.
/// </summary>
/// <remarks>
/// The important property of this file is what happens elsewhere: <c>credentials</c> must
/// never be added to the BFF's YARP route table. Proxy routes are opt-in per resource, so
/// leaving it out is what keeps these routes unreachable from a browser - which in turn is
/// what guarantees a password change always goes through a route the BFF handles itself and
/// can end sessions on. Adding a route here would quietly remove that guarantee.
/// </remarks>
internal class Credentials : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{CredentialEndpoints.Resource}");

        group.MediatePost<VerifyCredentialCommand>(CredentialEndpoints.Verify);
        group.MediatePost<ChangePasswordCommand>(CredentialEndpoints.ChangePassword);
        group.MediatePost<ChangeEmailCommand>(CredentialEndpoints.ChangeEmail);
        group.MediatePost<SetInitialPasswordCommand>(CredentialEndpoints.SetInitialPassword);
        group.MediatePost<AcceptInvitationCommand>(CredentialEndpoints.AcceptInvitation);
        group.MediatePost<RequestPasswordResetCommand>(CredentialEndpoints.RequestPasswordReset);
        group.MediatePost<ResetPasswordCommand>(CredentialEndpoints.ResetPassword);
    }
}
