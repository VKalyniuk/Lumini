using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetUsersQuery : IPaginatedQuery<UserDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
