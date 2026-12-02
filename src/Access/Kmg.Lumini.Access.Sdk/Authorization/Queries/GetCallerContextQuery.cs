using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Authorization.Queries;

/// <summary>
/// The caller's own context, for another service whose cache did not hold it. Answering it fills
/// the cache, so that service's next request finds it there.
/// </summary>
/// <remarks>
/// Open: it answers only about the identity the token carries, which is no more than the caller
/// may know about themselves. An identity that maps to no user answers 403.
/// </remarks>
[NoPermissionRequired]
public class GetCallerContextQuery : IQuery<CallerContextDto>
{
}
