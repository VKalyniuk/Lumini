using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Credentials;

public class VerifyTests
{
    private const string Dummy = "dummy-hash";
    private const string StoredHash = "stored-hash";

    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    // Head office sits under the root; the branch under head office; elsewhere under the root.
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid HeadOffice = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid Branch = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid Elsewhere = new("00000000-0000-0000-0000-00000000000c");

    private static VerifyCredentialCommand Command(
        string email = "dana@example.com",
        string password = "correct horse") => new() { Email = email, Password = password, ApplicationId = PlatformApp };

    private static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    private static IReadDb ReadDb(
        bool withUser = true,
        bool withLocalIdentity = true,
        UserMembershipReadModel[]? memberships = null,
        Guid? remembered = null)
    {
        var db = Substitute.For<IReadDb>();

        db.UserMemberships.Returns((memberships ?? [Member(HeadOffice)]).AsQueryable());
        db.UserLastActiveOrganizations.Returns((remembered is { } organization
            ? new[] { new UserActiveOrganizationReadModel { UserId = DanaId, ApplicationId = PlatformApp, OrganizationId = organization } }
            : []).AsQueryable());
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Root, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = HeadOffice, DescendantId = HeadOffice, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = HeadOffice, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Branch, DescendantId = Branch, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = HeadOffice, DescendantId = Branch, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Branch, Depth = 2 },
            new OrganizationClosureReadModel { AncestorId = Elsewhere, DescendantId = Elsewhere, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Elsewhere, Depth = 1 }
        }.AsQueryable());

        db.Users.Returns(withUser
            ? new[]
            {
                new UserReadModel
                {
                    Id = DanaId,
                    FirstName = "Dana Scully",
                    Email = "dana@example.com"
                }
            }.AsQueryable()
            : Array.Empty<UserReadModel>().AsQueryable());

        db.UserIdentities.Returns(withLocalIdentity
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

        return db;
    }

    private static IPasswordHasher Hasher(PasswordVerification outcome = PasswordVerification.Succeeded)
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.DummyHash.Returns(Dummy);
        hasher.Hash(Arg.Any<string>()).Returns("rehashed");
        hasher.Verify(StoredHash, Arg.Any<string>()).Returns(outcome);
        hasher.Verify(Dummy, Arg.Any<string>()).Returns(PasswordVerification.Failed);

        return hasher;
    }

    private static ILocalCredentialRepository Credentials(LocalCredential? credential)
    {
        var repository = Substitute.For<ILocalCredentialRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(credential);

        return repository;
    }

    private static LocalCredential Issued(bool ownerHasChangedIt)
    {
        var credential = LocalCredential.Issue(new UserId(DanaId), StoredHash);
        if (ownerHasChangedIt)
        {
            credential.ChangePassword(StoredHash);
        }

        credential.ClearDomainEvents();

        return credential;
    }

    private static ICacheService Cache(int? counted = null)
    {
        var cache = Substitute.For<ICacheService>();
        cache.GetAsync<int?>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(counted);

        return cache;
    }

    [Fact]
    public async Task VerifyCredential_WithAnUnknownEmail_FailsLikeAWrongPassword()
    {
        var handler = new Verify(ReadDb(withUser: false), Credentials(null), Hasher(), Cache());

        var verified = await handler.Handle(Command(), CancellationToken.None);

        // The same answer as a wrong password: anything else tells a caller which addresses
        // have accounts, which is the first half of attacking one.
        verified.ShouldBeNull();
    }

    [Fact]
    public async Task VerifyCredential_WithAnUnknownEmail_StillVerifiesAgainstADummyHash()
    {
        var hasher = Hasher();
        var handler = new Verify(ReadDb(withUser: false), Credentials(null), hasher, Cache());

        await handler.Handle(Command(password: "whatever"), CancellationToken.None);

        // Returning early would make an unknown address measurably faster than a wrong
        // password, so response time alone would enumerate the user list.
        hasher.Received(1).Verify(Dummy, "whatever");
    }

    [Fact]
    public async Task VerifyCredential_WhenThrottled_FailsLikeAWrongPassword()
    {
        var hasher = Hasher();
        var cache = Cache(counted: SignInThrottle.MaxFailedAttempts);
        var handler = new Verify(ReadDb(), Credentials(Issued(ownerHasChangedIt: true)), hasher, cache);

        var verified = await handler.Handle(Command(), CancellationToken.None);

        verified.ShouldBeNull();

        // The stored hash is not even looked at: there is no distinguishable "too many
        // attempts", and a correct password inside the window is refused like a wrong one.
        hasher.DidNotReceive().Verify(StoredHash, Arg.Any<string>());
        hasher.Received(1).Verify(Dummy, Arg.Any<string>());
    }

    [Fact]
    public async Task VerifyCredential_WhenValid_ReturnsTheUserIdIssuerAndSubject()
    {
        var handler = new Verify(ReadDb(), Credentials(Issued(ownerHasChangedIt: true)), Hasher(), Cache());

        var verified = await handler.Handle(Command(email: "  DANA@Example.com  "), CancellationToken.None);

        verified.ShouldNotBeNull();
        verified.UserId.ShouldBe(DanaId);
        verified.Issuer.ShouldBe(UserIdentity.LocalIssuer);
        verified.Subject.ShouldBe(DanaId.ToString());
        verified.MustChangePassword.ShouldBeFalse();
    }

    [Fact]
    public async Task VerifyCredential_WhenValid_ClearsTheThrottleCounter()
    {
        var cache = Cache(counted: 3);
        var handler = new Verify(ReadDb(), Credentials(Issued(ownerHasChangedIt: true)), Hasher(), cache);

        await handler.Handle(Command(), CancellationToken.None);

        // Somebody who mistypes twice and then gets it right should not carry a countdown
        // around for the rest of the window.
        await cache.Received(1).RemoveAsync(
            SignInThrottle.KeyFor("dana@example.com"),
            Arg.Any<CancellationToken>());
        await cache.DidNotReceive().SetAsync(
            Arg.Any<string>(),
            Arg.Any<int>(),
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VerifyCredential_WhenAChangeIsOutstanding_SaysSo()
    {
        var handler = new Verify(ReadDb(), Credentials(Issued(ownerHasChangedIt: false)), Hasher(), Cache());

        var verified = await handler.Handle(Command(), CancellationToken.None);

        // The BFF blocks everything but the change itself on this, so it has to arrive with
        // the sign-in rather than be asked for again on every request.
        verified.ShouldNotBeNull();
        verified.MustChangePassword.ShouldBeTrue();
    }

    [Fact]
    public async Task VerifyCredential_WithAStaleHashFormat_StoresARehashedPassword()
    {
        var credential = Issued(ownerHasChangedIt: true);
        var handler = new Verify(
            ReadDb(),
            Credentials(credential),
            Hasher(PasswordVerification.SucceededNeedsRehash),
            Cache());

        var verified = await handler.Handle(Command(), CancellationToken.None);

        verified.ShouldNotBeNull();
        credential.PasswordHash.ShouldBe("rehashed");

        // A re-hash is not a password change: the forced-change flag stays as it was, and no
        // audit event is raised for something nobody did.
        credential.MustChangePassword.ShouldBeFalse();
        credential.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task VerifyCredential_WithAWrongPassword_CountsTheFailure()
    {
        var cache = Cache(counted: 2);
        var handler = new Verify(
            ReadDb(),
            Credentials(Issued(ownerHasChangedIt: true)),
            Hasher(PasswordVerification.Failed),
            cache);

        var verified = await handler.Handle(Command(), CancellationToken.None);

        verified.ShouldBeNull();
        await cache.Received(1).SetAsync(
            SignInThrottle.KeyFor("dana@example.com"),
            3,
            SignInThrottle.Window,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Verify_AfterTooManyFailures_IsThrottledThroughTheTypedCache()
    {
        // The counter is an int in the cache now, not a string to parse: one failure short of
        // the limit counts up to it, and the limit read back refuses even the right password.
        var cache = Substitute.For<ICacheService>();
        var key = SignInThrottle.KeyFor("dana@example.com");
        cache.GetAsync<int?>(key, Arg.Any<CancellationToken>())
            .Returns(SignInThrottle.MaxFailedAttempts - 1, SignInThrottle.MaxFailedAttempts);
        var hasher = Hasher(PasswordVerification.Failed);
        var handler = new Verify(ReadDb(), Credentials(Issued(ownerHasChangedIt: true)), hasher, cache);

        (await handler.Handle(Command(), CancellationToken.None)).ShouldBeNull();
        (await handler.Handle(Command(), CancellationToken.None)).ShouldBeNull();

        await cache.Received(1).SetAsync(key, SignInThrottle.MaxFailedAttempts, SignInThrottle.Window, Arg.Any<CancellationToken>());
        hasher.Received(1).Verify(StoredHash, Arg.Any<string>());
    }

    [Fact]
    public async Task VerifyCredential_ForAUserWithNoLocalIdentity_Refuses()
    {
        // A credential that verifies while producing no pair the seam can resolve would be a
        // token minted for nobody. Refused the same way as everything else here.
        var handler = new Verify(
            ReadDb(withLocalIdentity: false),
            Credentials(Issued(ownerHasChangedIt: true)),
            Hasher(),
            Cache());

        var verified = await handler.Handle(Command(), CancellationToken.None);

        verified.ShouldBeNull();
    }

    private static async Task<Guid?> StartsAt(IReadDb db)
    {
        var handler = new Verify(db, Credentials(Issued(ownerHasChangedIt: true)), Hasher(), Cache());

        var verified = await handler.Handle(Command(), CancellationToken.None);

        verified.ShouldNotBeNull();
        return verified.ActiveOrganizationId;
    }

    [Fact]
    public async Task Verify_WithNoRememberedOrganization_StandsInTheMembershipOrganization()
    {
        (await StartsAt(ReadDb(memberships: [Member(HeadOffice)]))).ShouldBe(HeadOffice);
    }

    [Fact]
    public async Task Verify_WithARememberedOrganizationStillReached_StandsThere()
    {
        // Remembered below a membership, not at one: anywhere within reach will do.
        (await StartsAt(ReadDb(remembered: Branch))).ShouldBe(Branch);
    }

    [Fact]
    public async Task Verify_WithARememberedOrganizationNoLongerReached_StandsInTheMembershipOrganization()
    {
        // Remembered while a member of elsewhere, the membership moved since.
        (await StartsAt(ReadDb(remembered: Elsewhere))).ShouldBe(HeadOffice);
    }

    [Fact]
    public async Task VerifyCredential_WhenValidAndNotAMember_ReturnsNoActiveOrganization()
    {
        (await StartsAt(ReadDb(memberships: []))).ShouldBeNull();
    }

    [Fact]
    public async Task VerifyCredential_WhenValidAndMemberOnlyOfAnotherApplication_ReturnsNoActiveOrganization()
    {
        (await StartsAt(ReadDb(memberships: [Member(HeadOffice, application: BillingApp)]))).ShouldBeNull();
    }

    [Fact]
    public async Task VerifyCredential_WhenValidAndNotAMember_StillClearsTheThrottleCounter()
    {
        // The password was right; the next attempt must not be counted against it.
        var cache = Cache(counted: 2);
        var handler = new Verify(ReadDb(memberships: []), Credentials(Issued(ownerHasChangedIt: true)), Hasher(), cache);

        await handler.Handle(Command(), CancellationToken.None);

        await cache.Received(1).RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VerifyCredential_WhenValidAndNotAMember_StillRehashesAStaleHash()
    {
        var credential = Issued(ownerHasChangedIt: true);
        var handler = new Verify(
            ReadDb(memberships: []),
            Credentials(credential),
            Hasher(PasswordVerification.SucceededNeedsRehash),
            Cache());

        await handler.Handle(Command(), CancellationToken.None);

        credential.PasswordHash.ShouldBe("rehashed");
    }
}
