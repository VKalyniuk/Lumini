using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

public class InvitationTests
{
    private static readonly UserId Invitee = new(new Guid("c2000000-0000-0000-0000-000000000002"));

    private static readonly OrganizationId Placed = new(new Guid("0a000000-0000-0000-0000-000000000001"));

    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan Week = TimeSpan.FromDays(7);

    private static Invitation Issued() =>
        Invitation.Issue(Invitee, Placed, "alice@example.com", "Alice", "raw-token", "token-hash", Now, Week);

    [Fact]
    public void Issue_NewInvitation_StoresHashAddressAndExpiry()
    {
        var invitation = Issued();

        invitation.Id.ShouldBe(Invitee);
        invitation.TokenHash.ShouldBe("token-hash");
        invitation.Email.ShouldBe("alice@example.com");
        invitation.IssuedAt.ShouldBe(Now);
        invitation.ExpiresAt.ShouldBe(Now + Week);
    }

    [Fact]
    public void Issue_NewInvitation_RaisesUserInvitedWithTokenAddressAndName()
    {
        var raised = Issued().DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem();

        raised.UserId.ShouldBe(Invitee);
        raised.Email.ShouldBe("alice@example.com");
        raised.FirstName.ShouldBe("Alice");
        raised.Token.ShouldBe("raw-token");
        raised.ExpiresAt.ShouldBe(Now + Week);
    }

    [Fact]
    public void Reissue_ExistingInvitation_ReplacesHashAddressAndExpiry()
    {
        var invitation = Issued();
        var later = Now.AddDays(3);

        invitation.Reissue(Placed, "alice@elsewhere.example", "Alice", "new-token", "new-hash", later, Week);

        invitation.TokenHash.ShouldBe("new-hash");
        invitation.Email.ShouldBe("alice@elsewhere.example");
        invitation.IssuedAt.ShouldBe(later);
        invitation.ExpiresAt.ShouldBe(later + Week);
    }

    [Fact]
    public void Reissue_ExistingInvitation_RaisesUserInvitedAgain()
    {
        var invitation = Issued();
        invitation.ClearDomainEvents();

        invitation.Reissue(Placed, "alice@example.com", "Alice", "new-token", "new-hash", Now.AddDays(1), Week);

        var raised = invitation.DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem();
        raised.Token.ShouldBe("new-token");
        raised.ExpiresAt.ShouldBe(Now.AddDays(1) + Week);
    }

    [Fact]
    public void IsExpired_BeforeExpiry_ReturnsFalse() =>
        Issued().IsExpired(Now + Week - TimeSpan.FromTicks(1)).ShouldBeFalse();

    [Fact]
    public void IsExpired_AtExpiry_ReturnsTrue() =>
        Issued().IsExpired(Now + Week).ShouldBeTrue();

    [Fact]
    public void IsFor_SameAddress_ReturnsTrue() =>
        Issued().IsFor("alice@example.com").ShouldBeTrue();

    [Fact]
    public void IsFor_DifferentAddress_ReturnsFalse() =>
        Issued().IsFor("alice@elsewhere.example").ShouldBeFalse();

    [Fact]
    public void Issue_Invitation_RaisesTheEventWithTheOrganization()
    {
        Issued().DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(Placed);
    }

    [Fact]
    public void Reissue_Invitation_RaisesTheEventWithTheOrganization()
    {
        var elsewhere = new OrganizationId(new Guid("0b000000-0000-0000-0000-000000000001"));
        var invitation = Issued();
        invitation.ClearDomainEvents();

        invitation.Reissue(elsewhere, "alice@example.com", "Alice", "new-token", "new-hash", Now.AddDays(1), Week);

        invitation.DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(elsewhere);
    }
}
