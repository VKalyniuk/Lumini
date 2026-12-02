using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// Fetches a user's memberships in every application, limited to organizations within the
/// caller's reach: an administrator is never shown a membership they would then be refused
/// removing.
/// </summary>
/// <remarks>
/// Deliberately not paginated, for the reason <see cref="GetUserRolesQuery"/> gives: a small
/// bounded set a caller always wants whole.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetUserMembershipsQuery : IQuery<List<UserMembershipDto>>, IScopedRequest
{
    public Guid UserId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
