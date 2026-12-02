using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.Access.Sdk.Credentials;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

/// <summary>
/// Everything that carries a password. A resource of its own so that it can be left out of
/// the BFF's proxy route table: proxy routes are opt-in per resource, so a resource nobody
/// routes is unreachable from a browser, and every password-carrying call therefore goes
/// through a route the BFF handles itself - which is what lets it end sessions when a
/// password changes.
/// </summary>
[RestResource(CredentialEndpoints.Resource)]
public interface ICredentialApi : IAccessApi
{
    [Post(CredentialEndpoints.Verify)]
    Task<Result<VerifiedCallerDto?>> VerifyAsync([Body] VerifyCredentialCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.ChangePassword)]
    Task<Result> ChangePasswordAsync([Body] ChangePasswordCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.ChangeEmail)]
    Task<Result> ChangeEmailAsync([Body] ChangeEmailCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.AcceptInvitation)]
    Task<Result<Guid>> AcceptInvitationAsync([Body] AcceptInvitationCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.SetInitialPassword)]
    Task<Result> SetInitialPasswordAsync(Guid userId, [Body] SetInitialPasswordCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.RequestPasswordReset)]
    Task<Result> RequestPasswordResetAsync([Body] RequestPasswordResetCommand command, CancellationToken cancellationToken = default);

    [Post(CredentialEndpoints.ResetPassword)]
    Task<Result<Guid>> ResetPasswordAsync([Body] ResetPasswordCommand command, CancellationToken cancellationToken = default);
}

public static class CredentialEndpoints
{
    public const string Resource = "credentials";

    public const string Verify = "/verify";

    public const string ChangePassword = "/password";

    public const string ChangeEmail = "/email";

    public const string SetInitialPassword = "/{userId}/password";

    public const string AcceptInvitation = "/invitation";

    public const string RequestPasswordReset = "/password-reset";

    public const string ResetPassword = "/password-reset/complete";
}
