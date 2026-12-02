using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// Fetches a single user by id, or null when the caller cannot see them: a user is visible
/// through any one of their memberships, in any application, within the caller's reach.
/// </summary>
/// <remarks>
/// Not a list page, so not confined to the active organization: it shows any user the caller
/// reaches, which is what a link to a user's detail page needs.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetUserByIdQuery : IQuery<UserDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
