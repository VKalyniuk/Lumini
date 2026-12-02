using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Api.Endpoints;

internal class Users : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{UserEndpoints.Resource}");

        group.MediateGet<GetUsersQuery>(UserEndpoints.GetList);
        group.MediateGet<GetUserByIdQuery>(UserEndpoints.GetById);
        group.MediatePost<CreateUserCommand>(UserEndpoints.Create);
        group.MediatePost<InviteUserCommand>(UserEndpoints.Invite);
        group.MediatePost<ResendInvitationCommand>(UserEndpoints.ResendInvitation);
        group.MediatePut<UpdateUserCommand>(UserEndpoints.Update);

        group.MediateGet<GetCurrentUserQuery>(UserEndpoints.GetCurrent);
        group.MediateGet<GetReachableOrganizationsQuery>(UserEndpoints.ReachableOrganizations);
        group.MediateGet<GetReachableOrganizationChildrenQuery>(UserEndpoints.ReachableOrganizationChildren);
        group.MediateGet<GetReachableOrganizationPathQuery>(UserEndpoints.ReachableOrganizationPath);
        group.MediateGet<SearchReachableOrganizationsQuery>(UserEndpoints.ReachableOrganizationSearch);
        group.MediateGet<GetUserRolesQuery>(UserEndpoints.GetRoles);
        group.MediateGet<GetAssignableRolesQuery>(UserEndpoints.AssignableRoles);
        group.MediatePost<AssignRoleToUserCommand>(UserEndpoints.AssignRole);
        group.MediateDelete<RemoveRoleFromUserCommand>(UserEndpoints.RemoveRole);

        group.MediateGet<GetMembershipApplicationsQuery>(UserEndpoints.MembershipApplications);
        group.MediateGet<GetUserMembershipsQuery>(UserEndpoints.Memberships);
        group.MediatePost<AddUserMembershipCommand>(UserEndpoints.Memberships);
        group.MediatePut<MoveUserMembershipCommand>(UserEndpoints.Membership);
        group.MediateDelete<RemoveUserMembershipCommand>(UserEndpoints.Membership);
    }
}
