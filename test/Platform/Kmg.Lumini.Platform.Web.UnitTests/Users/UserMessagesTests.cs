using System.Net;
using Kmg.Lumini.Platform.Web.Users;

namespace Kmg.Lumini.Platform.Web.UnitTests.Users;

// What the user pages say on a failure, pinned by status: the texts moved here from the old
// Users page unchanged, and a read failure never tells a refusal from a missing user.
public class UserMessagesTests
{
    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Check the fields: a first name and an address are required.")]
    [InlineData(HttpStatusCode.Conflict, "That address is already registered to a user.")]
    [InlineData(HttpStatusCode.Forbidden, "You may not create users here.")]
    [InlineData(HttpStatusCode.Unauthorized, "You are no longer signed in.")]
    [InlineData(HttpStatusCode.InternalServerError, "The user could not be created.")]
    [InlineData(null, "The user could not be created.")]
    public void ForCreate_EachStatus_ReturnsTheMessage(HttpStatusCode? status, string message)
    {
        UserMessages.ForCreate(status).ShouldBe(message);
    }

    [Fact]
    public void ForCreate_BadRequest_DoesNotMentionPassword() =>
        UserMessages.ForCreate(HttpStatusCode.BadRequest).ShouldNotContain("password", Case.Insensitive);

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public void ForAcceptInvitation_NotFoundOrConflict_SaysInvalidOrExpired(HttpStatusCode status) =>
        UserMessages.ForAcceptInvitation(status).ShouldBe(UserMessages.InvalidInvitation);

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public void ForResetPassword_NotFoundOrConflict_SaysInvalidOrExpired(HttpStatusCode status) =>
        UserMessages.ForResetPassword(status).ShouldBe(UserMessages.InvalidPasswordReset);

    [Fact]
    public void ForResetPassword_BadRequest_SaysPolicy() =>
        UserMessages.ForResetPassword(HttpStatusCode.BadRequest).ShouldBe("That password does not meet the minimum length.");

    [Fact]
    public void ForResetPassword_TooManyRequests_SaysWait() =>
        UserMessages.ForResetPassword(HttpStatusCode.TooManyRequests).ShouldContain("Wait a minute");

    [Fact]
    public void ForRequestPasswordReset_TooManyRequests_SaysWait() =>
        UserMessages.ForRequestPasswordReset(HttpStatusCode.TooManyRequests).ShouldContain("Wait a minute");

    [Fact]
    public void ForResendInvitation_Conflict_SaysCannotResend() =>
        UserMessages.ForResendInvitation(HttpStatusCode.Conflict).ShouldStartWith("An invitation cannot be sent");

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "That password does not meet the minimum length.")]
    [InlineData(HttpStatusCode.Forbidden, "You may not set this user's password.")]
    [InlineData(HttpStatusCode.NotFound, "You may not set this user's password.")]
    [InlineData(HttpStatusCode.Unauthorized, "You are no longer signed in.")]
    [InlineData(HttpStatusCode.BadGateway, "The password could not be set.")]
    [InlineData(null, "The password could not be set.")]
    public void ForSetPassword_EachStatus_ReturnsTheMessage(HttpStatusCode? status, string message)
    {
        UserMessages.ForSetPassword(status).ShouldBe(message);
    }

    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        UserMessages.ForRead(HttpStatusCode.Forbidden).ShouldBe(UserMessages.ForRead(HttpStatusCode.NotFound));
        UserMessages.ForRead(HttpStatusCode.NotFound).ShouldBe("This user does not exist, or is not yours to see.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded(HttpStatusCode? status)
    {
        UserMessages.ForRead(status).ShouldBe("The user could not be loaded.");
    }

    // ---- Memberships and roles (spec 029)

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "This user's memberships are not yours to see.")]
    [InlineData(HttpStatusCode.NotFound, "This user's memberships are not yours to see.")]
    [InlineData(HttpStatusCode.Unauthorized, "You are no longer signed in.")]
    [InlineData(HttpStatusCode.BadGateway, "The memberships could not be loaded.")]
    [InlineData(null, "The memberships could not be loaded.")]
    public void ForReadMemberships_EachStatus_ReturnsTheMessage(HttpStatusCode? status, string message) =>
        UserMessages.ForReadMemberships(status).ShouldBe(message);

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, false, "You may not change this user's memberships.")]
    [InlineData(HttpStatusCode.NotFound, false, "You may not change this user's memberships.")]
    [InlineData(HttpStatusCode.Forbidden, true, "You may not change this user's roles.")]
    [InlineData(HttpStatusCode.NotFound, true, "You may not change this user's roles.")]
    [InlineData(HttpStatusCode.Unauthorized, false, "You are no longer signed in.")]
    [InlineData(HttpStatusCode.Unauthorized, true, "You are no longer signed in.")]
    [InlineData(HttpStatusCode.BadGateway, false, "The list could not be loaded.")]
    [InlineData(null, true, "The list could not be loaded.")]
    public void ForReadMembershipChoices_EachStatus_ReturnsTheMessage(HttpStatusCode? status, bool forRoles, string message) =>
        UserMessages.ForReadMembershipChoices(status, forRoles).ShouldBe(message);

    private const string ServerMessage = "The user is already a member of this application.";

    [Fact]
    public void ForAddMembership_Conflict_ReturnsTheServerMessage() =>
        UserMessages.ForAddMembership(HttpStatusCode.Conflict, ServerMessage).ShouldBe(ServerMessage);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForAddMembership_ConflictWithoutAMessage_ReturnsTheGeneralFailure(string? serverMessage) =>
        UserMessages.ForAddMembership(HttpStatusCode.Conflict, serverMessage).ShouldBe("The membership could not be added.");

    [Fact]
    public void ForMoveMembership_Conflict_ReturnsTheServerMessage() =>
        UserMessages.ForMoveMembership(HttpStatusCode.Conflict, ServerMessage).ShouldBe(ServerMessage);

    [Fact]
    public void ForRemoveMembership_Conflict_ReturnsTheServerMessage() =>
        UserMessages.ForRemoveMembership(HttpStatusCode.Conflict, "A user must keep at least one membership.")
            .ShouldBe("A user must keep at least one membership.");

    [Fact]
    public void ForAssignRole_Conflict_ReturnsTheServerMessage() =>
        UserMessages.ForAssignRole(HttpStatusCode.Conflict, ServerMessage).ShouldBe(ServerMessage);

    [Fact]
    public void ForRemoveRole_Conflict_ReturnsTheServerMessage() =>
        UserMessages.ForRemoveRole(HttpStatusCode.Conflict, ServerMessage).ShouldBe(ServerMessage);

    // Move's handler refuses with a reason the caller can act on, so it is shown; a bare 403
    // reads like the other changes.
    [Fact]
    public void ForMoveMembership_ForbiddenWithAMessage_ReturnsTheServerMessage()
    {
        const string reason = "Moving a membership that keeps roles requires Write access over Role.";

        UserMessages.ForMoveMembership(HttpStatusCode.Forbidden, reason).ShouldBe(reason);
        UserMessages.ForMoveMembership(HttpStatusCode.Forbidden, null).ShouldBe(UserMessages.MembershipsRefused);
    }

    // The service answers out of reach and not there alike, so the page does too, whatever text
    // the refusal carried.
    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public void ForMembershipChanges_ForbiddenOrNotFound_ReadAlike(HttpStatusCode status)
    {
        UserMessages.ForAddMembership(status, "whatever").ShouldBe("You may not change this user's memberships.");
        UserMessages.ForRemoveMembership(status, "whatever").ShouldBe("You may not change this user's memberships.");
        UserMessages.ForMoveMembership(status, null).ShouldBe("You may not change this user's memberships.");
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public void ForRoleChanges_ForbiddenOrNotFound_ReadAlike(HttpStatusCode status)
    {
        UserMessages.ForAssignRole(status, "whatever").ShouldBe("You may not change this user's roles.");
        UserMessages.ForRemoveRole(status, "whatever").ShouldBe("You may not change this user's roles.");
    }

    [Fact]
    public void ForMembershipAndRoleChanges_Unauthorized_SaysNoLongerSignedIn()
    {
        UserMessages.ForAddMembership(HttpStatusCode.Unauthorized, null).ShouldBe(UserMessages.NoLongerSignedIn);
        UserMessages.ForMoveMembership(HttpStatusCode.Unauthorized, "reason").ShouldBe(UserMessages.NoLongerSignedIn);
        UserMessages.ForRemoveMembership(HttpStatusCode.Unauthorized, null).ShouldBe(UserMessages.NoLongerSignedIn);
        UserMessages.ForAssignRole(HttpStatusCode.Unauthorized, null).ShouldBe(UserMessages.NoLongerSignedIn);
        UserMessages.ForRemoveRole(HttpStatusCode.Unauthorized, null).ShouldBe(UserMessages.NoLongerSignedIn);
    }
}
