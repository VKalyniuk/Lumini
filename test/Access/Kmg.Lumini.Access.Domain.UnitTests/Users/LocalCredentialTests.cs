using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

public class LocalCredentialTests
{
    private static readonly UserId Owner = new(new Guid("c1000000-0000-0000-0000-000000000001"));

    private static LocalCredential Issued() => LocalCredential.Issue(Owner, "hash-somebody-else-chose");

    [Fact]
    public void ChangePassword_ByTheOwner_ClearsMustChangePasswordAndRaisesTheEvent()
    {
        var credential = Issued();
        credential.MustChangePassword.ShouldBeTrue();
        credential.ClearDomainEvents();

        credential.ChangePassword("hash-the-owner-chose");

        credential.PasswordHash.ShouldBe("hash-the-owner-chose");

        // Only the owner choosing a password clears the flag: that is the whole point of it,
        // and an administrator setting another one must not satisfy it on their behalf.
        credential.MustChangePassword.ShouldBeFalse();

        var raised = credential.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem();
        raised.UserId.ShouldBe(Owner);
        raised.ChangedByTheOwner.ShouldBeTrue();
    }

    [Fact]
    public void SetPassword_ByAnotherUser_SetsMustChangePasswordAndRaisesTheEvent()
    {
        var credential = Issued();
        credential.ChangePassword("hash-the-owner-chose");
        credential.ClearDomainEvents();

        credential.SetPassword("hash-an-administrator-chose");

        credential.PasswordHash.ShouldBe("hash-an-administrator-chose");
        credential.MustChangePassword.ShouldBeTrue();

        // Recorded as somebody else's choice, which is what makes an administrative reset an
        // auditable act rather than indistinguishable from the owner's own change.
        var raised = credential.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem();
        raised.ChangedByTheOwner.ShouldBeFalse();
    }

    [Fact]
    public void Issue_StartsWithAUsablePasswordAndAForcedChange()
    {
        var credential = Issued();

        credential.HasUsablePassword.ShouldBeTrue();
        credential.MustChangePassword.ShouldBeTrue();
        credential.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem()
            .ChangedByTheOwner.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ChangePassword_WithAnEmptyHash_Throws(string hash)
    {
        // An empty hash is how "nobody can sign in with this" is stored, so it must never
        // arrive through a change: that would silently disable an account.
        var credential = Issued();

        Should.Throw<ArgumentException>(() => credential.ChangePassword(hash));
    }

    [Fact]
    public void Choose_NewCredential_IsNotMustChangePassword()
    {
        var credential = LocalCredential.Choose(Owner, "hash-the-owner-chose");

        credential.PasswordHash.ShouldBe("hash-the-owner-chose");
        credential.MustChangePassword.ShouldBeFalse();
    }

    [Fact]
    public void Choose_NewCredential_RaisesPasswordChangedByTheOwner()
    {
        var credential = LocalCredential.Choose(Owner, "hash-the-owner-chose");

        var raised = credential.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem();
        raised.UserId.ShouldBe(Owner);
        raised.ChangedByTheOwner.ShouldBeTrue();
    }
}
