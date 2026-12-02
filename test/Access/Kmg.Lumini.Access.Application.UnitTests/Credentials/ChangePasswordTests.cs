using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Credentials;

public class ChangePasswordTests
{
    private const string StoredHash = "stored-hash";

    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000001");

    private static ChangePasswordCommand Command(
        string currentPassword = "the current one",
        string newPassword = "a long enough new one") =>
        new() { CurrentPassword = currentPassword, NewPassword = newPassword };

    private static CallerCredential Caller(bool authenticated = true, bool known = true)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(authenticated
            ? new Caller(UserIdentity.LocalIssuer, DanaId.ToString())
            : null);

        var db = Substitute.For<IReadDb>();
        db.UserIdentities.Returns(known
            ? new[]
            {
                new UserIdentityReadModel
                {
                    UserId = DanaId,
                    Issuer = UserIdentity.LocalIssuer,
                    Subject = DanaId.ToString()
                }
            }.AsQueryable()
            : Array.Empty<UserIdentityReadModel>().AsQueryable());

        return new CallerCredential(identity, db);
    }

    private static IPasswordHasher Hasher(PasswordVerification current = PasswordVerification.Succeeded)
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Verify(StoredHash, Arg.Any<string>()).Returns(current);
        hasher.Hash(Arg.Any<string>()).Returns("hash-of-the-new-one");

        return hasher;
    }

    private static PasswordPolicy Policy(int minimumLength = PasswordPolicy.DefaultMinimumLength) =>
        new() { MinimumLength = minimumLength };

    private static (ILocalCredentialRepository Repository, LocalCredential Credential) Issued()
    {
        var credential = LocalCredential.Issue(new UserId(DanaId), StoredHash);
        credential.ClearDomainEvents();

        var repository = Substitute.For<ILocalCredentialRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(credential);

        return (repository, credential);
    }

    [Fact]
    public async Task ChangePassword_WithTheWrongCurrentPassword_ThrowsForbidden()
    {
        var (repository, credential) = Issued();
        var handler = new ChangePassword(Caller(), repository, Hasher(PasswordVerification.Failed), Policy());

        await Should.ThrowAsync<ForbiddenException>(
            () => handler.Handle(Command(), CancellationToken.None));

        // Knowing the current password is the authorization: a stolen session without it
        // must not be able to lock the owner out of their own account.
        credential.PasswordHash.ShouldBe(StoredHash);
        credential.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task ChangePassword_WhenValid_StagesTheNewHashAndRaisesTheEvent()
    {
        var (repository, credential) = Issued();
        var handler = new ChangePassword(Caller(), repository, Hasher(), Policy());

        await handler.Handle(Command(), CancellationToken.None);

        credential.PasswordHash.ShouldBe("hash-of-the-new-one");

        // The owner choosing a password is the only thing that clears a forced change.
        credential.MustChangePassword.ShouldBeFalse();

        var raised = credential.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem();
        raised.UserId.Value.ShouldBe(DanaId);
        raised.ChangedByTheOwner.ShouldBeTrue();
    }

    [Fact]
    public async Task ChangePassword_WithNoCallerIdentity_Refuses()
    {
        var (repository, credential) = Issued();
        var handler = new ChangePassword(Caller(authenticated: false), repository, Hasher(), Policy());

        await Should.ThrowAsync<NotAuthenticatedException>(
            () => handler.Handle(Command(), CancellationToken.None));

        credential.PasswordHash.ShouldBe(StoredHash);
    }

    [Fact]
    public async Task ChangePassword_WhenTheIdentityBelongsToNobody_ThrowsNotFound()
    {
        // A token minted for somebody who has since been removed. Refused rather than
        // resolved to whoever happens to be first.
        var (repository, _) = Issued();
        var handler = new ChangePassword(Caller(known: false), repository, Hasher(), Policy());

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(Command(), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public async Task ChangePassword_WithAnUnacceptableNewPassword_Throws(string newPassword)
    {
        // Checked before anything is loaded or verified: there is no point proving who
        // somebody is in order to refuse what they sent.
        var (repository, _) = Issued();
        var handler = new ChangePassword(Caller(), repository, Hasher(), Policy());

        await Should.ThrowAsync<ArgumentException>(
            () => handler.Handle(Command(newPassword: newPassword), CancellationToken.None));
    }

    [Fact]
    public async Task ChangePassword_WhenThePolicyIsRelaxed_AcceptsAShortNewPassword()
    {
        // What Dev configures. The rule the handler applies is the one it was handed, not
        // one compiled into it.
        var (repository, credential) = Issued();
        var handler = new ChangePassword(Caller(), repository, Hasher(), Policy(minimumLength: 1));

        await handler.Handle(Command(newPassword: "a"), TestContext.Current.CancellationToken);

        credential.PasswordHash.ShouldBe("hash-of-the-new-one");
    }
}
