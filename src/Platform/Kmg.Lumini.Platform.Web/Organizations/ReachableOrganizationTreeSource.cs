using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.Organizations;

/// <summary>
/// Feeds the organization switcher's tree from the caller's reach, one level at a time.
/// </summary>
/// <remarks>
/// A refusal from the service is thrown rather than answered as an empty page: an empty level
/// would read as "nothing here", when what happened is that nothing could be read.
/// </remarks>
public sealed class ReachableOrganizationTreeSource(IUserApi users) : ITreeSource<OrganizationNodeDto>
{
    public string KeyOf(OrganizationNodeDto item) => item.Id.ToString("D");

    public bool HasChildren(OrganizationNodeDto item) => item.HasChildren;

    public async Task<TreePage<OrganizationNodeDto>> ChildrenAsync(
        OrganizationNodeDto? parent,
        int skip,
        OrganizationNodeDto? include,
        CancellationToken cancellationToken)
    {
        var page = Ensure(await users.GetReachableOrganizationChildrenAsync(
            new GetReachableOrganizationChildrenQuery { ParentId = parent?.Id, Include = include?.Id, Skip = skip },
            cancellationToken));

        return new TreePage<OrganizationNodeDto>(page.Items, page.Skip + page.Items.Count < page.TotalCount);
    }

    public async Task<IReadOnlyList<OrganizationNodeDto>> PathAsync(string key, CancellationToken cancellationToken) =>
        Ensure(await users.GetReachableOrganizationPathAsync(Guid.Parse(key), cancellationToken));

    private static T Ensure<T>(Result<T>? result) =>
        result is { IsSuccess: true, Data: { } data }
            ? data
            : throw new HttpRequestException(
                result?.ExceptionMessage ?? "The organizations could not be read.",
                inner: null,
                result?.StatusCode);
}
