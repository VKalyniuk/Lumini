using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.Organizations;

/// <summary>
/// Feeds the Organizations list page's tree, one level at a time: its roots are the active
/// organization's direct children, and each row's children are read when it is expanded.
/// </summary>
/// <remarks>
/// The list never reveals a path, so <c>include</c> is not passed on and there is no path to
/// give. A refusal from the service is thrown rather than answered as an empty page: an empty
/// level would read as "nothing here", when what happened is that nothing could be read.
/// </remarks>
public sealed class OrganizationTreeSource(IOrganizationApi organizations) : ITreeSource<OrganizationNodeDto>
{
    public string KeyOf(OrganizationNodeDto item) => item.Id.ToString("D");

    public bool HasChildren(OrganizationNodeDto item) => item.HasChildren;

    public async Task<TreePage<OrganizationNodeDto>> ChildrenAsync(
        OrganizationNodeDto? parent,
        int skip,
        OrganizationNodeDto? include,
        CancellationToken cancellationToken)
    {
        var result = await organizations.GetListAsync(
            new GetOrganizationsQuery { ParentId = parent?.Id, Skip = skip },
            cancellationToken);

        var page = result is { IsSuccess: true, Data: { } data }
            ? data
            : throw new HttpRequestException(
                result?.ExceptionMessage ?? "The organizations could not be read.",
                inner: null,
                result?.StatusCode);

        return new TreePage<OrganizationNodeDto>(page.Items, page.Skip + page.Items.Count < page.TotalCount);
    }

    public Task<IReadOnlyList<OrganizationNodeDto>> PathAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OrganizationNodeDto>>([]);
}
