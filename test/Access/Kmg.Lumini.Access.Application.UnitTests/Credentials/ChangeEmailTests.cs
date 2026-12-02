using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Credentials;

public class ChangeEmailTests
{
    private const string StoredHash = "stored-hash";

    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000001");
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static ChangeEmailCommand Command(
        string currentPassword = "the current one",
        string newEmail = "dana.scully@example.com") =>
        new() { CurrentPassword = currentPassword, NewEmail = newEmail };

    private static IReadDb ReadDb(bool knownIdentity = true, params UserReadModel[] users)
    {
        var db = Substitute.For<IReadDb>();

        db.UserIdentities.Returns(knownIdentity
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

        db.Users.Returns(users.AsQueryable());

        return db;
    }

    private static CallerCredential Caller(IReadDb db, bool authenticated = true)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(authenticated
            ? new Caller(UserIdentity.LocalIssuer, DanaId.ToString())
            : null);

        return new CallerCredential(identity, db);
    }

    private static IPasswordHasher Hasher(PasswordVerification current = PasswordVerification.Succeeded)
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Verify(StoredHash, Arg.Any<string>()).Returns(current);

        return hasher;
    }

    private static ILocalCredentialRepository Credentials()
    {
        var credential = LocalCredential.Issue(new UserId(DanaId), StoredHash);
        var repository = Substitute.For<ILocalCredentialRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(credential);

        return repository;
    }

    private static (IUserRepository Repository, User User) Dana()
    {
        var platform = Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);
        var user = User.Register(
            platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", UserIdentity.LocalIssuer, DanaId.ToString(),
            new DateTimeOffset(2026, 9, 25, 10, 0, 0, TimeSpan.Zero));
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(user);

        return (repository, user);
    }

    [Fact]
    public async Task ChangeEmail_WithTheWrongPassword_ThrowsForbidden()
    {
        var db = ReadDb();
        var (users, user) = Dana();
        var handler = new ChangeEmail(Caller(db), users, Credentials(), Hasher(PasswordVerification.Failed), db);

        await Should.ThrowAsync<ForbiddenException>(
            () => handler.Handle(Command(), CancellationToken.None));

        // A session alone must not be able to move somebody's handle to an address they
        // cannot follow it to.
        user.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task ChangeEmail_WithAnEmailSomebodyElseHolds_Refuses()
    {
        var db = ReadDb(
            knownIdentity: true,
            new UserReadModel
            {
                Id = new Guid("c3000000-0000-0000-0000-000000000001"),
                FirstName = "Somebody Else",
                Email = "dana.scully@example.com"
            });
        var (users, user) = Dana();
        var handler = new ChangeEmail(Caller(db), users, Credentials(), Hasher(), db);

        await Should.ThrowAsync<BusinessRuleException>(
            () => handler.Handle(Command(newEmail: "  Dana.Scully@Example.com "), CancellationToken.None));

        user.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task ChangeEmail_WithNoCallerIdentity_Refuses()
    {
        var db = ReadDb();
        var (users, user) = Dana();
        var handler = new ChangeEmail(Caller(db, authenticated: false), users, Credentials(), Hasher(), db);

        await Should.ThrowAsync<NotAuthenticatedException>(
            () => handler.Handle(Command(), CancellationToken.None));

        user.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task ChangeEmail_WhenValid_ReplacesTheHandleAndLeavesEverythingElse()
    {
        var db = ReadDb();
        var (users, user) = Dana();
        var identityBefore = user.Identities.Single();
        var handler = new ChangeEmail(Caller(db), users, Credentials(), Hasher(), db);

        await handler.Handle(Command(newEmail: "  Dana.Scully@Example.com "), CancellationToken.None);

        user.Email.ShouldBe("dana.scully@example.com");

        var identityAfter = user.Identities.ShouldHaveSingleItem();
        identityAfter.Subject.ShouldBe(identityBefore.Subject);
    }

    [Fact]
    public async Task ChangeEmail_ToTheAddressAlreadyHeld_IsAllowed()
    {
        // Re-submitting the same address differs only in case or whitespace, and the
        // uniqueness check must not refuse somebody their own handle.
        var db = ReadDb();
        var (users, user) = Dana();
        var handler = new ChangeEmail(Caller(db), users, Credentials(), Hasher(), db);

        await handler.Handle(Command(newEmail: "DANA@example.com"), CancellationToken.None);

        user.Email.ShouldBe("dana@example.com");
    }
}
