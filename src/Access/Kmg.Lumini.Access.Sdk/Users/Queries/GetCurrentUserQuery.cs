using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// Resolves the calling identity to the user it belongs to, with their roles and effective
/// access. Takes no parameters: who is asking comes from the request, never from the body.
/// </summary>
[NoPermissionRequired]
public class GetCurrentUserQuery : IQuery<CurrentUserDto>
{
}
