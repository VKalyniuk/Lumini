using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.PasswordResets;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.PasswordResets;

public class ResetPasswordTests
{
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Issued = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private sealed class Fixture
    {
        public IPasswordResetRepository Resets { get; } = Substitute.For<IPasswordResetRepository>();

        public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

        public ILocalCredentialRepository Credentials { get; } = Substitute.For<ILocalCredentialRepository>();

        public IInvitationTokens Tokens { get; } = Substitute.For<IInvitationTokens>();

        public User Dana { get; }

        public PasswordReset Reset { get; }

        public LocalCredential? Added { get; private set; }

        public DateTimeOffset Now { get; set; } = Issued.AddMinutes(20);

        public Fixture()
        {
            Dana = User.RegisterLocal(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", Joined);
            Dana.VerifyEmail(Joined);
            Dana.ClearDomainEvents();

            Reset = PasswordReset.Issue(Dana.Id, Dana.FirstMembership.OrganizationId, Dana.Email, "Dana", "raw-token", "hash-of-raw-token", Issued, Lifetime);

            Tokens.Hash(Arg.Any<string>()).Returns(call => "hash-of-" + call.Arg<string>());
            Resets.GetByTokenHashAsync("hash-of-raw-token", Arg.Any<CancellationToken>()).Returns(Reset);
            Users.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(Dana);
            Credentials.AddAsync(Arg.Do<LocalCredential>(credential => Added = credential), Arg.Any<CancellationToken>());
        }

        public LocalCredential WithCredential()
        {
            var existing = LocalCredential.Issue(Dana.Id, "hash-an-administrator-chose");
            existing.ClearDomainEvents();
            Credentials.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(existing);

            return existing;
        }

        public ResetPassword Handler()
        {
            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Hash(Arg.Any<string>()).Returns("hash-of-the-chosen-one");

            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(_ => Now);

            return new ResetPassword(
                Resets, Tokens, Users, Credentials, hasher, new PasswordPolicy { MinimumLength = PasswordPolicy.DefaultMinimumLength }, clock);
        }

        public Task<Guid> Reset_(string token = "raw-token", string password = "a long enough one") =>
            Handler().Handle(new ResetPasswordCommand { Token = token, Password = password }, CancellationToken.None);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_ChangesPasswordAndClearsMustChange()
    {
        var fixture = new Fixture();
        var existing = fixture.WithCredential();

        await fixture.Reset_();

        existing.PasswordHash.ShouldBe("hash-of-the-chosen-one");
        existing.MustChangePassword.ShouldBeFalse();
        existing.DomainEvents.OfType<PasswordChangedDomainEvent>().ShouldHaveSingleItem().ChangedByTheOwner.ShouldBeTrue();
        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_NoCredential_ChoosesOwnersCredential()
    {
        var fixture = new Fixture();

        await fixture.Reset_();

        var credential = fixture.Added.ShouldNotBeNull();
        credential.Id.ShouldBe(fixture.Dana.Id);
        credential.PasswordHash.ShouldBe("hash-of-the-chosen-one");
        credential.MustChangePassword.ShouldBeFalse();
    }

    [Fact]
    public async Task ResetPassword_ValidToken_RemovesReset()
    {
        var fixture = new Fixture();

        await fixture.Reset_();

        fixture.Resets.Received(1).Remove(fixture.Reset);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_ReturnsUserId()
    {
        var fixture = new Fixture();

        var userId = await fixture.Reset_();

        userId.ShouldBe(fixture.Dana.Id.Value);
    }

    [Fact]
    public async Task ResetPassword_UnknownToken_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_(token: "some-other-token"));

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_ExpiredToken_ThrowsNotFound()
    {
        var fixture = new Fixture { Now = Issued + Lifetime };

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_());

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_AddressChangedSinceIssue_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.Dana.ChangeEmail("dana@elsewhere.example");
        fixture.Dana.VerifyEmail(Issued);

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_());

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_AddressNoLongerVerified_ThrowsNotFound()
    {
        // Moved away and back: the address matches again, but it proves nothing any more.
        var fixture = new Fixture();
        fixture.Dana.ChangeEmail("dana@elsewhere.example");
        fixture.Dana.ChangeEmail("dana@example.com");

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_());

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_NoLongerLocalIdentity_ThrowsNotFoundAndAddsNoIdentity()
    {
        var fixture = new Fixture();
        fixture.Dana.AddIdentity("https://accounts.google.com", "108374");
        fixture.Dana.RemoveIdentity(UserIdentity.LocalIssuer, fixture.Dana.Id.Value.ToString());

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_());

        fixture.Dana.HasLocalIdentity.ShouldBeFalse();
        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_UserGone_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.Users.GetByIdAsync(fixture.Dana.Id, Arg.Any<CancellationToken>()).Returns((User?)null);

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_());

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResetPassword_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<ArgumentException>(() => fixture.Reset_(password: "short"));

        await fixture.Resets.DidNotReceive().GetByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        fixture.Added.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ResetPassword_EmptyToken_ThrowsNotFound(string token)
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<NotFoundException>(() => fixture.Reset_(token: token));

        await fixture.Resets.DidNotReceive().GetByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
