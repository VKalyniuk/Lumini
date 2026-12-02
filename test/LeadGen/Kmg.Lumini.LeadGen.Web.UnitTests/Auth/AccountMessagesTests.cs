using System.Net;
using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Auth;

// The account-flow cases of Platform.Web's UserMessagesTests: the texts are Platform's, and every
// way a link can be wrong reads the same, as the service answers them alike.
public class AccountMessagesTests
{
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public void ForAcceptInvitation_NotFoundOrConflict_SaysInvalidOrExpired(HttpStatusCode status) =>
        AccountMessages.ForAcceptInvitation(status).ShouldBe(AccountMessages.InvalidInvitation);

    [Fact]
    public void ForAcceptInvitation_TooManyRequests_SaysWait() =>
        AccountMessages.ForAcceptInvitation(HttpStatusCode.TooManyRequests).ShouldContain("Wait a minute");

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public void ForResetPassword_NotFoundOrConflict_SaysInvalidOrExpired(HttpStatusCode status) =>
        AccountMessages.ForResetPassword(status).ShouldBe(AccountMessages.InvalidPasswordReset);

    [Fact]
    public void ForResetPassword_BadRequest_UsesPolicyNeutralMessage()
    {
        AccountMessages.ForResetPassword(HttpStatusCode.BadRequest).ShouldBe(AccountMessages.PasswordPolicyRejected);
        AccountMessages.PasswordPolicyRejected.ShouldBe("That password does not meet the password requirements.");
    }

    [Fact]
    public void ForAcceptInvitation_BadRequest_UsesPolicyNeutralMessage()
    {
        AccountMessages.ForAcceptInvitation(HttpStatusCode.BadRequest).ShouldBe(AccountMessages.PasswordPolicyRejected);
        AccountMessages.PasswordPolicyRejected.ShouldBe("That password does not meet the password requirements.");
    }

    // A 400 is the only answer that is about the password policy: every other refusal keeps the
    // text it had, and none of them is mistaken for a policy rejection.
    [Fact]
    public void AccountMessages_KnownNonPolicyRefusals_PreservesExistingDistinctions()
    {
        AccountMessages.ForAcceptInvitation(HttpStatusCode.NotFound).ShouldBe(AccountMessages.InvalidInvitation);
        AccountMessages.ForAcceptInvitation(HttpStatusCode.Conflict).ShouldBe(AccountMessages.InvalidInvitation);
        AccountMessages.ForResetPassword(HttpStatusCode.NotFound).ShouldBe(AccountMessages.InvalidPasswordReset);
        AccountMessages.ForResetPassword(HttpStatusCode.Conflict).ShouldBe(AccountMessages.InvalidPasswordReset);

        const string wait = "Too many attempts. Wait a minute and try again.";
        AccountMessages.ForAcceptInvitation(HttpStatusCode.TooManyRequests).ShouldBe(wait);
        AccountMessages.ForResetPassword(HttpStatusCode.TooManyRequests).ShouldBe(wait);

        AccountMessages.ForAcceptInvitation(HttpStatusCode.InternalServerError).ShouldBe("Your password could not be set.");
        AccountMessages.ForResetPassword(HttpStatusCode.InternalServerError).ShouldBe("Your password could not be set.");
        AccountMessages.ForAcceptInvitation(null).ShouldBe("Your password could not be set.");
        AccountMessages.ForResetPassword(null).ShouldBe("Your password could not be set.");
    }

    // Access configures the minimum length, so neither text may name a number or a length.
    [Fact]
    public void PasswordPolicyHint_ConfigurablePolicy_MakesNoNumericPromise()
    {
        AccountMessages.PasswordPolicyHint.ShouldBe(
            "Choose a new password that meets your organization's password requirements.");

        foreach (var text in new[] { AccountMessages.PasswordPolicyHint, AccountMessages.PasswordPolicyRejected })
        {
            text.Any(char.IsDigit).ShouldBeFalse();
            text.ShouldNotContain("twelve", Case.Insensitive);
            text.ShouldNotContain("characters", Case.Insensitive);
            text.ShouldNotContain("length", Case.Insensitive);
            text.ShouldNotContain("at least", Case.Insensitive);
        }
    }

    [Fact]
    public void ForResetPassword_TooManyRequests_SaysWait() =>
        AccountMessages.ForResetPassword(HttpStatusCode.TooManyRequests).ShouldContain("Wait a minute");

    [Fact]
    public void ForRequestPasswordReset_TooManyRequests_SaysWait() =>
        AccountMessages.ForRequestPasswordReset(HttpStatusCode.TooManyRequests).ShouldContain("Wait a minute");

    [Fact]
    public void PasswordResetSent_AnyAnswer_NamesNoAccount() =>
        AccountMessages.PasswordResetSent.ShouldStartWith("If that address belongs to an account");
}
