using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

/// <summary>
/// Where the caller stands. A resource of its own, like <see cref="ICredentialApi"/>, so that
/// it can be left out of the BFF's proxy route table: the BFF sends the switch and moves its
/// session only after the service accepted it, and a browser that reached this directly would
/// move the remembered organization and leave its session behind.
/// </summary>
[RestResource(ActiveOrganizationEndpoints.Resource)]
public interface IActiveOrganizationApi : IAccessApi
{
    [Put(ActiveOrganizationEndpoints.Set)]
    Task<Result> SetAsync([Body] SetActiveOrganizationCommand command, CancellationToken cancellationToken = default);
}

public static class ActiveOrganizationEndpoints
{
    public const string Resource = "active-organization";

    public const string Set = "";
}
