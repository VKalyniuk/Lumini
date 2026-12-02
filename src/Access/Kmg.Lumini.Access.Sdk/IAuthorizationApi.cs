using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.Access.Sdk.Authorization;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

/// <summary>
/// The facts another service's gate asks Access for when the shared cache does not hold them:
/// the caller's context and an organization's ancestry. Facts, never a verdict.
/// </summary>
/// <remarks>
/// A resource of its own so it can be left out of the BFF's proxy route table, like
/// <see cref="ICredentialApi"/>: it is reachable service to service only, carrying the token
/// the asking service received.
/// </remarks>
[RestResource(AuthorizationEndpoints.Resource)]
public interface IAuthorizationApi : IAccessApi
{
    [Get(AuthorizationEndpoints.CallerContext)]
    Task<Result<CallerContextDto>> GetCallerContextAsync(CancellationToken cancellationToken = default);

    [Get(AuthorizationEndpoints.OrganizationAncestry)]
    Task<Result<List<Guid>>> GetOrganizationAncestryAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class AuthorizationEndpoints
{
    public const string Resource = "authorization";

    public const string CallerContext = "/me/context";

    public const string OrganizationAncestry = "/organizations/{id}/ancestry";
}
