using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

public class PasswordResetTests
{
    private static readonly UserId Owner = new(new Guid("c2000000-0000-0000-0000-000000000002"));

    private static readonly OrganizationId Placed = new(new Guid("0a000000-0000-0000-0000-000000000001"));

    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    private static PasswordReset Issued() =>
        PasswordReset.Issue(Owner, Placed, "alice@example.com", "Alice", "raw-token", "token-hash", Now, Hour);

    [Fact]
    public void Issue_NewReset_StoresHashAddressAndExpiry()
    {
        var reset = Issued();

        reset.Id.ShouldBe(Owner);
        reset.TokenHash.ShouldBe("token-hash");
        reset.Email.ShouldBe("alice@example.com");
        reset.IssuedAt.ShouldBe(Now);
        reset.ExpiresAt.ShouldBe(Now + Hour);
    }

    [Fact]
    public void Issue_NewReset_RaisesPasswordResetRequestedWithTokenAddressAndName()
    {
        var raised = Issued().DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem();

        raised.UserId.ShouldBe(Owner);
        raised.Email.ShouldBe("alice@example.com");
        raised.FirstName.ShouldBe("Alice");
        raised.Token.ShouldBe("raw-token");
        raised.ExpiresAt.ShouldBe(Now + Hour);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Issue_NonPositiveLifetime_Throws(int minutes) =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(Owner, Placed, "alice@example.com", "Alice", "raw-token", "token-hash", Now, TimeSpan.FromMinutes(minutes)));

    [Fact]
    public void Issue_EmptyToken_Throws() =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(Owner, Placed, "alice@example.com", "Alice", " ", "token-hash", Now, Hour));

    [Fact]
    public void Issue_EmptyAddress_Throws() =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(Owner, Placed, " ", "Alice", "raw-token", "token-hash", Now, Hour));

    [Fact]
    public void Issue_EmptyFirstName_Throws() =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(Owner, Placed, "alice@example.com", " ", "raw-token", "token-hash", Now, Hour));

    [Fact]
    public void Issue_EmptyHash_Throws() =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(Owner, Placed, "alice@example.com", "Alice", "raw-token", " ", Now, Hour));

    [Fact]
    public void Issue_HashTooLong_Throws() =>
        Should.Throw<ArgumentException>(
            () => PasswordReset.Issue(
                Owner, Placed, "alice@example.com", "Alice", "raw-token", new string('h', PasswordReset.TokenHashMaxLength + 1), Now, Hour));

    [Fact]
    public void Reissue_ExistingReset_ReplacesHashAddressAndExpiry()
    {
        var reset = Issued();
        var later = Now.AddMinutes(30);

        reset.Reissue(Placed, "alice@elsewhere.example", "Alice", "new-token", "new-hash", later, Hour);

        reset.TokenHash.ShouldBe("new-hash");
        reset.Email.ShouldBe("alice@elsewhere.example");
        reset.IssuedAt.ShouldBe(later);
        reset.ExpiresAt.ShouldBe(later + Hour);
    }

    [Fact]
    public void Reissue_ExistingReset_RaisesPasswordResetRequestedAgain()
    {
        var reset = Issued();
        reset.ClearDomainEvents();

        reset.Reissue(Placed, "alice@example.com", "Alice", "new-token", "new-hash", Now.AddMinutes(10), Hour);

        var raised = reset.DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem();
        raised.Token.ShouldBe("new-token");
        raised.ExpiresAt.ShouldBe(Now.AddMinutes(10) + Hour);
    }

    [Fact]
    public void IsExpired_BeforeExpiry_ReturnsFalse() =>
        Issued().IsExpired(Now + Hour - TimeSpan.FromTicks(1)).ShouldBeFalse();

    [Fact]
    public void IsExpired_AtExpiry_ReturnsTrue() =>
        Issued().IsExpired(Now + Hour).ShouldBeTrue();

    [Fact]
    public void IsFor_SameAddress_ReturnsTrue() =>
        Issued().IsFor("alice@example.com").ShouldBeTrue();

    [Fact]
    public void IsFor_DifferentAddress_ReturnsFalse() =>
        Issued().IsFor("alice@elsewhere.example").ShouldBeFalse();

    [Fact]
    public void Issue_PasswordReset_RaisesTheEventWithTheOrganization()
    {
        Issued().DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(Placed);
    }

    [Fact]
    public void Reissue_PasswordReset_RaisesTheEventWithTheOrganization()
    {
        var elsewhere = new OrganizationId(new Guid("0b000000-0000-0000-0000-000000000001"));
        var reset = Issued();
        reset.ClearDomainEvents();

        reset.Reissue(elsewhere, "alice@example.com", "Alice", "new-token", "new-hash", Now.AddMinutes(10), Hour);

        reset.DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(elsewhere);
    }
}
