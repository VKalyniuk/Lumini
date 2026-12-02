using System.Net;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Authorization;
using SdkEntityType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.EntityType;

namespace Kmg.Lumini.Access.Sdk.Gate;

/// <summary>
/// Where a service's gate gets a caller's context on a cache miss: from Access, which owns users,
/// memberships and roles, and which writes the cache while answering - so the next request
/// finds the entry and asks nobody.
/// </summary>
/// <remarks>
/// <para>
/// It asks about the caller the forwarded token names, not about the issuer and subject it is
/// handed: those come from the same token, so they are the same person.
/// </para>
/// <para>
/// Grants for an entity type this build does not know are dropped here, before anything holds
/// them: what cannot be checked cannot be honoured.
/// </para>
/// </remarks>
internal sealed class AccessUserContextSource(IAuthorizationApi access) : IUserContextSource
{
    public async Task<UserContext?> LoadAsync(
        Guid? applicationId,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default)
    {
        var result = await AccessCall.RunAsync(
            "the caller's context",
            () => access.GetCallerContextAsync(cancellationToken));

        // Access refuses an identity that maps to no user; this side reads it as "nobody".
        if (result.StatusCode == HttpStatusCode.Forbidden)
        {
            return null;
        }

        var context = AccessCall.DataOf(result, "the caller's context");

        return new UserContext(
            context.UserId,
            context.ApplicationId,
            context.MembershipOrganizationId,
            context.Grants
                .Where(grant => Enum.IsDefined((SdkEntityType)grant.EntityTypeId))
                .Select(grant => new Grant(
                    grant.EntityTypeId,
                    AccessTypeMap.ToDomain(grant.Access),
                    grant.RoleOrganizationId))
                .ToList());
    }
}
