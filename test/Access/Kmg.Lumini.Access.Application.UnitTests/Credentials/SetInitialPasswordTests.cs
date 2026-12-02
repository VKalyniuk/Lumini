using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Credentials;

public class SetInitialPasswordTests
{
    private static readonly Guid DanaId = new("c2000000-0000-0000-0000-000000000001");
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));
    private static readonly OrganizationId AcmeNetherlands = new(new Guid("00000000-0000-0000-0000-000000000002"));
    private static readonly OrganizationId Globex = new(new Guid("00000000-0000-0000-0000-000000000003"));

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Billing =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Billing", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);

    // A caller whose reach is Acme and what lies below it; Globex is beside it.
    private static ICallerScope Reaching(OrganizationId membership) =>
        CallerScopes.Seeing(membership.Value, AcmeNetherlands.Value);

    private static SetInitialPasswordCommand Command(string password = "a long enough one") =>
        new() { UserId = DanaId, Password = password };

    private static IPasswordHasher Hasher()
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns("hash-of-the-issued-one");

        return hasher;
    }

    private static PasswordPolicy Policy(int minimumLength = PasswordPolicy.DefaultMinimumLength) =>
        new() { MinimumLength = minimumLength };

    private static (IUserRepository Repository, User User) Dana(string issuer = UserIdentity.LocalIssuer)
    {
        var subject = issuer == UserIdentity.LocalIssuer ? DanaId.ToString() : "108374";
        var user = User.Register(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", issuer, subject, Joined);
        user.ClearDomainEvents();

        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(user);

        return (repository, user);
    }

    private static ILocalCredentialRepository Credentials(LocalCredential? existing)
    {
        var repository = Substitute.For<ILocalCredentialRepository>();
        repository.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(existing);

        return repository;
    }

    [Fact]
    public async Task SetInitialPassword_ByAnAdministrator_MarksThePasswordAsMustChange()
    {
        var existing = LocalCredential.Issue(new UserId(DanaId), "old-hash");
        existing.ChangePassword("a hash the owner chose");
        existing.ClearDomainEvents();
        existing.MustChangePassword.ShouldBeFalse();

        var (users, _) = Dana();
        var handler = new SetInitialPassword(users, Credentials(existing), Hasher(), Policy(), Reaching(Acme));

        await handler.Handle(Command(), CancellationToken.None);

        existing.PasswordHash.ShouldBe("hash-of-the-issued-one");

        // Somebody else chose it, so the owner replaces it before doing anything else - and
        // the event says whose choice it was, which is what makes the reset auditable.
        existing.MustChangePassword.ShouldBeTrue();
        existing.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem()
            .ChangedByTheOwner.ShouldBeFalse();
    }

    [Fact]
    public async Task SetInitialPassword_ForAUserWithNoCredential_IssuesOne()
    {
        LocalCredential? added = null;
        var repository = Credentials(existing: null);
        await repository.AddAsync(Arg.Do<LocalCredential>(credential => added = credential), Arg.Any<CancellationToken>());
        var (users, _) = Dana();
        var handler = new SetInitialPassword(users, repository, Hasher(), Policy(), Reaching(Acme));

        await handler.Handle(Command(), CancellationToken.None);

        added.ShouldNotBeNull();
        added.Id.Value.ShouldBe(DanaId);
        added.PasswordHash.ShouldBe("hash-of-the-issued-one");
        added.MustChangePassword.ShouldBeTrue();
    }

    [Fact]
    public async Task SetInitialPassword_ForAUserWithNoLocalIdentity_AddsOne()
    {
        // Somebody who arrived through an external provider can be given a password. Without
        // this, that password would verify and resolve to no identity at the seam.
        var (users, user) = Dana(issuer: "google");
        var handler = new SetInitialPassword(users, Credentials(existing: null), Hasher(), Policy(), Reaching(Acme));

        await handler.Handle(Command(), CancellationToken.None);

        var local = user.Identities
            .Where(identity => identity.Issuer == UserIdentity.LocalIssuer)
            .ShouldHaveSingleItem();
        local.Subject.ShouldBe(user.Id.Value.ToString());
    }

    [Fact]
    public async Task SetInitialPassword_ForAnUnknownUser_ThrowsNotFound()
    {
        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns((User?)null);
        var handler = new SetInitialPassword(users, Credentials(existing: null), Hasher(), Policy(), Reaching(Acme));

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(Command(), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public async Task SetInitialPassword_WithAnUnacceptablePassword_Throws(string password)
    {
        var (users, _) = Dana();
        var handler = new SetInitialPassword(users, Credentials(existing: null), Hasher(), Policy(), Reaching(Acme));

        await Should.ThrowAsync<ArgumentException>(
            () => handler.Handle(Command(password), CancellationToken.None));
    }

    [Fact]
    public async Task SetInitialPassword_WhenThePolicyIsRelaxed_AcceptsAShortPassword()
    {
        // The administrator handing somebody their first password meets the same floor the
        // owner will meet when replacing it - on Dev, one character.
        var (users, _) = Dana();
        var credentials = Credentials(existing: null);
        var handler = new SetInitialPassword(users, credentials, Hasher(), Policy(minimumLength: 1), Reaching(Acme));

        await handler.Handle(Command("a"), TestContext.Current.CancellationToken);

        await credentials.Received(1).AddAsync(Arg.Any<LocalCredential>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetInitialPassword_WhenEveryMembershipIsWithinTheCallersReach_Sets()
    {
        var (users, user) = Dana();
        user.AddMembership(Billing, AcmeNetherlands, [AcmeNetherlands, Acme], Joined);
        var credentials = Credentials(existing: null);
        var handler = new SetInitialPassword(users, credentials, Hasher(), Policy(), Reaching(Acme));

        await handler.Handle(Command(), CancellationToken.None);

        await credentials.Received(1).AddAsync(Arg.Any<LocalCredential>(), Arg.Any<CancellationToken>());
    }

    // A password opens every membership at once. A caller who reaches only one of them could
    // otherwise take over an account that administers somewhere they cannot reach.
    [Fact]
    public async Task SetInitialPassword_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        var (users, user) = Dana();
        var globexApp = Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Globex, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Globex app", null);
        user.AddMembership(globexApp, Globex, [Globex], Joined);
        var credentials = Credentials(existing: null);
        var handler = new SetInitialPassword(users, credentials, Hasher(), Policy(), Reaching(Acme));

        var thrown = await Should.ThrowAsync<NotFoundException>(() => handler.Handle(Command(), CancellationToken.None));

        thrown.Message.ShouldBe($"User '{DanaId}' was not found.");
        await credentials.DidNotReceive().AddAsync(Arg.Any<LocalCredential>(), Arg.Any<CancellationToken>());
        user.Identities.ShouldHaveSingleItem();
    }
}
