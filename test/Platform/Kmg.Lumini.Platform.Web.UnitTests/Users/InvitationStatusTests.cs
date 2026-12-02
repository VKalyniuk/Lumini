using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Platform.Web.Users;

namespace Kmg.Lumini.Platform.Web.UnitTests.Users;

public class InvitationStatusTests
{
    private static readonly Guid Id = new("0d000000-0000-0000-0000-000000000001");

    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    private static UserDto Dana(bool verified = false, DateTimeOffset? invitationExpiresAt = null) =>
        new(Id, "Dana", null, "dana@example.com", verified, invitationExpiresAt);

    [Fact]
    public void Describe_Verified_ShowsVerified() =>
        InvitationStatus.Describe(Dana(verified: true), Now).ShouldBe(InvitationStatus.Verified);

    [Fact]
    public void Describe_UnverifiedWithoutInvitation_ShowsNotVerified() =>
        InvitationStatus.Describe(Dana(), Now).ShouldBe(InvitationStatus.NotVerified);

    [Fact]
    public void Describe_PendingBeforeExpiry_ShowsPendingUntil() =>
        InvitationStatus.Describe(Dana(invitationExpiresAt: new DateTimeOffset(2026, 10, 19, 10, 30, 0, TimeSpan.Zero)), Now)
            .ShouldBe("Invitation pending until 19 October 2026, 10:30 UTC");

    [Fact]
    public void Describe_PastExpiry_ShowsExpired() =>
        InvitationStatus.Describe(Dana(invitationExpiresAt: Now), Now).ShouldBe(InvitationStatus.Expired);
}
