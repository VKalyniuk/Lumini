using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Sdk.Authorization;
using Kmg.Lumini.Access.Sdk.Authorization.Queries;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Answers another service's cache miss with the caller's own context. Read through the
/// provider, so a miss here is loaded by <see cref="CachingUserContextSource"/> - Access, the
/// owner, writes the entries the asking service will find next time.
/// </summary>
/// <remarks>
/// An identity that maps to no user is refused by the provider (403), exactly as a request to
/// Access itself would be; the asking service reads that as "nobody".
/// </remarks>
internal sealed class GetCallerContext(IUserContextProvider userContext)
    : IQueryHandler<GetCallerContextQuery, CallerContextDto>
{
    public async Task<CallerContextDto> Handle(GetCallerContextQuery request, CancellationToken cancellationToken)
    {
        var context = await userContext.GetAsync(cancellationToken);

        return new CallerContextDto(
            context.UserId,
            context.ApplicationId,
            context.MembershipOrganizationId,
            context.Grants
                .Select(grant => new GrantDto(
                    grant.EntityTypeId,
                    AccessTypeMap.ToContract(grant.Access),
                    grant.RoleOrganizationId))
                .ToList());
    }
}
