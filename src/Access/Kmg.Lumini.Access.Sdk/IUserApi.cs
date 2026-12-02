using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using Kmg.Lumini.Access.Sdk.Users;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

[RestResource(UserEndpoints.Resource)]
public interface IUserApi : IAccessApi
{
    [Get(UserEndpoints.GetList)]
    Task<Result<PaginatedList<UserDto>>> GetListAsync([Query] GetUsersQuery query, CancellationToken cancellationToken = default);

    [Get(UserEndpoints.GetById)]
    Task<Result<UserDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(UserEndpoints.Create)]
    Task<Result<Guid>> CreateAsync([Body] CreateUserCommand command, CancellationToken cancellationToken = default);

    [Post(UserEndpoints.Invite)]
    Task<Result<Guid>> InviteAsync([Body] InviteUserCommand command, CancellationToken cancellationToken = default);

    [Post(UserEndpoints.ResendInvitation)]
    Task<Result> ResendInvitationAsync(Guid userId, [Body] ResendInvitationCommand command, CancellationToken cancellationToken = default);

    [Put(UserEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateUserCommand command, CancellationToken cancellationToken = default);

    [Get(UserEndpoints.GetCurrent)]
    Task<Result<CurrentUserDto>> GetCurrentAsync(CancellationToken cancellationToken = default);

    [Get(UserEndpoints.ReachableOrganizations)]
    Task<Result<PaginatedList<OrganizationDto>>> GetReachableOrganizationsAsync(
        [Query] GetReachableOrganizationsQuery query,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.ReachableOrganizationChildren)]
    Task<Result<PaginatedList<OrganizationNodeDto>>> GetReachableOrganizationChildrenAsync(
        [Query] GetReachableOrganizationChildrenQuery query,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.ReachableOrganizationPath)]
    Task<Result<List<OrganizationNodeDto>>> GetReachableOrganizationPathAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.ReachableOrganizationSearch)]
    Task<Result<PaginatedList<OrganizationSearchHitDto>>> SearchReachableOrganizationsAsync(
        [Query] SearchReachableOrganizationsQuery query,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.GetRoles)]
    Task<Result<List<RoleDto>>> GetRolesAsync(
        Guid userId,
        Guid applicationId,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.AssignableRoles)]
    Task<Result<List<RoleDto>>> GetAssignableRolesAsync(
        Guid userId,
        Guid applicationId,
        CancellationToken cancellationToken = default);

    [Post(UserEndpoints.AssignRole)]
    Task<Result> AssignRoleAsync(
        Guid userId,
        Guid applicationId,
        [Body] AssignRoleToUserCommand command,
        CancellationToken cancellationToken = default);

    [Delete(UserEndpoints.RemoveRole)]
    Task<Result> RemoveRoleAsync(
        Guid userId,
        Guid applicationId,
        Guid roleId,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.MembershipApplications)]
    Task<Result<List<MembershipApplicationDto>>> GetMembershipApplicationsAsync(
        [Query] GetMembershipApplicationsQuery query,
        CancellationToken cancellationToken = default);

    [Get(UserEndpoints.Memberships)]
    Task<Result<List<UserMembershipDto>>> GetMembershipsAsync(Guid userId, CancellationToken cancellationToken = default);

    [Post(UserEndpoints.Memberships)]
    Task<Result> AddMembershipAsync(Guid userId, [Body] AddUserMembershipCommand command, CancellationToken cancellationToken = default);

    [Put(UserEndpoints.Membership)]
    Task<Result> MoveMembershipAsync(
        Guid userId,
        Guid applicationId,
        [Body] MoveUserMembershipCommand command,
        CancellationToken cancellationToken = default);

    [Delete(UserEndpoints.Membership)]
    Task<Result> RemoveMembershipAsync(
        Guid userId,
        Guid applicationId,
        CancellationToken cancellationToken = default);
}

public static class UserEndpoints
{
    public const string Resource = "users";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Create = "";

    public const string Invite = "/invitations";

    public const string ResendInvitation = "/{userId}/invitation";

    public const string Update = "/{id}";

    public const string GetCurrent = "/me";

    public const string ReachableOrganizations = "/me/organizations";

    public const string ReachableOrganizationChildren = "/me/organizations/children";

    public const string ReachableOrganizationPath = "/me/organizations/{organizationId}/path";

    public const string ReachableOrganizationSearch = "/me/organizations/search";

    public const string GetRoles = "/{userId}/memberships/{applicationId}/roles";

    public const string AssignRole = "/{userId}/memberships/{applicationId}/roles";

    public const string RemoveRole = "/{userId}/memberships/{applicationId}/roles/{roleId}";

    public const string AssignableRoles = "/{userId}/memberships/{applicationId}/assignable-roles";

    public const string MembershipApplications = "/membership-applications";

    public const string Memberships = "/{userId}/memberships";

    public const string Membership = "/{userId}/memberships/{applicationId}";
}
