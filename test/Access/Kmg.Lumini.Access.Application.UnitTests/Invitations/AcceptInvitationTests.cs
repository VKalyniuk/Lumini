using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Invitations;

public class AcceptInvitationTests
{
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Issued = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private sealed class Fixture
    {
        public IInvitationRepository Invitations { get; } = Substitute.For<IInvitationRepository>();

        public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

        public ILocalCredentialRepository Credentials { get; } = Substitute.For<ILocalCredentialRepository>();

        public IInvitationTokens Tokens { get; } = Substitute.For<IInvitationTokens>();

        public User Dana { get; }

        public Invitation Invitation { get; }

        public LocalCredential? Added { get; private set; }

        public DateTimeOffset Now { get; set; } = Issued.AddDays(1);

        public Fixture(string issuer = UserIdentity.LocalIssuer)
        {
            Dana = issuer == UserIdentity.LocalIssuer
                ? User.RegisterLocal(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", Issued)
                : User.Register(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", issuer, "108374", Issued);
            Dana.ClearDomainEvents();

            Invitation = Invitation.Issue(Dana.Id, Dana.FirstMembership.OrganizationId, Dana.Email, "Dana", "raw-token", "hash-of-raw-token", Issued, Lifetime);

            Tokens.Hash(Arg.Any<string>()).Returns(call => "hash-of-" + call.Arg<string>());
            Invitations.GetByTokenHashAsync("hash-of-raw-token", Arg.Any<CancellationToken>()).Returns(Invitation);
            Users.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(Dana);
            Credentials.AddAsync(Arg.Do<LocalCredential>(credential => Added = credential), Arg.Any<CancellationToken>());
        }

        public AcceptInvitation Handler(int minimumLength = PasswordPolicy.DefaultMinimumLength)
        {
            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Hash(Arg.Any<string>()).Returns("hash-of-the-chosen-one");

            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(_ => Now);

            return new AcceptInvitation(
                Invitations, Tokens, Users, Credentials, hasher, new PasswordPolicy { MinimumLength = minimumLength }, clock);
        }

        public static AcceptInvitationCommand Command(string token = "raw-token", string password = "a long enough one") =>
            new() { Token = token, Password = password };
    }

    [Fact]
    public async Task AcceptInvitation_ValidToken_IssuesOwnersCredential()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        var credential = fixture.Added.ShouldNotBeNull();
        credential.Id.ShouldBe(fixture.Dana.Id);
        credential.PasswordHash.ShouldBe("hash-of-the-chosen-one");
        credential.MustChangePassword.ShouldBeFalse();
    }

    [Fact]
    public async Task AcceptInvitation_ExistingCredential_ChangesPasswordAndClearsMustChange()
    {
        // An administrator set a password meanwhile; the link still decides.
        var fixture = new Fixture();
        var existing = LocalCredential.Issue(fixture.Dana.Id, "hash-an-administrator-chose");
        existing.ClearDomainEvents();
        fixture.Credentials.GetByIdAsync(fixture.Dana.Id, Arg.Any<CancellationToken>()).Returns(existing);

        await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        existing.PasswordHash.ShouldBe("hash-of-the-chosen-one");
        existing.MustChangePassword.ShouldBeFalse();
        existing.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem().ChangedByTheOwner.ShouldBeTrue();
        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task AcceptInvitation_ValidToken_VerifiesEmail()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        fixture.Dana.EmailVerifiedAt.ShouldBe(fixture.Now);
    }

    [Fact]
    public async Task AcceptInvitation_ValidToken_RemovesInvitation()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        fixture.Invitations.Received(1).Remove(fixture.Invitation);
    }

    [Fact]
    public async Task AcceptInvitation_ValidToken_EnsuresLocalIdentity()
    {
        // Somebody who had only another provider's identity: the password they now hold must
        // resolve at the seam.
        var fixture = new Fixture(issuer: "https://login.example");

        await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        fixture.Dana.HasLocalIdentity.ShouldBeTrue();
    }

    [Fact]
    public async Task AcceptInvitation_ValidToken_ReturnsUserId()
    {
        var fixture = new Fixture();

        var id = await fixture.Handler().Handle(Fixture.Command(), CancellationToken.None);

        id.ShouldBe(fixture.Dana.Id.Value);
    }

    [Theory]
    [InlineData("some-other-token")]
    [InlineData("")]
    public async Task AcceptInvitation_UnknownToken_ThrowsNotFound(string token)
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler().Handle(Fixture.Command(token: token), CancellationToken.None));

        fixture.Added.ShouldBeNull();
        fixture.Dana.EmailVerifiedAt.ShouldBeNull();
    }

    [Fact]
    public async Task AcceptInvitation_ExpiredToken_ThrowsNotFound()
    {
        var fixture = new Fixture { Now = Issued + Lifetime };

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler().Handle(Fixture.Command(), CancellationToken.None));

        fixture.Added.ShouldBeNull();
        fixture.Invitations.DidNotReceive().Remove(Arg.Any<Invitation>());
    }

    [Fact]
    public async Task AcceptInvitation_AddressChangedSinceIssue_ThrowsNotFound()
    {
        // The link went to the old address; following it proves nothing about the new one.
        var fixture = new Fixture();
        fixture.Dana.ChangeEmail("dana@elsewhere.example");

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler().Handle(Fixture.Command(), CancellationToken.None));

        fixture.Added.ShouldBeNull();
        fixture.Dana.EmailVerifiedAt.ShouldBeNull();
    }

    [Fact]
    public async Task AcceptInvitation_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<ArgumentException>(
            () => fixture.Handler().Handle(Fixture.Command(password: "short"), CancellationToken.None));

        await fixture.Invitations.DidNotReceive().GetByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        fixture.Added.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AcceptInvitation_EmptyPassword_ThrowsValidation(string password)
    {
        // However low an environment sets the floor, an empty password is no password.
        var fixture = new Fixture();

        await Should.ThrowAsync<ArgumentException>(
            () => fixture.Handler(minimumLength: 1).Handle(Fixture.Command(password: password), CancellationToken.None));

        fixture.Added.ShouldBeNull();
    }
}
