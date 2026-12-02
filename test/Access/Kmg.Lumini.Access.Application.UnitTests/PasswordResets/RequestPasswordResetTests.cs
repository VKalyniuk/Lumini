using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.PasswordResets;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using static Kmg.Lumini.Access.Application.PasswordResets.PasswordResetThrottle;

namespace Kmg.Lumini.Access.Application.UnitTests.PasswordResets;

public class RequestPasswordResetTests
{
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private const string Address = "dana@example.com";

    private sealed class Fixture
    {
        public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

        public IPasswordResetRepository Resets { get; } = Substitute.For<IPasswordResetRepository>();

        public ICacheService Cache { get; } = Substitute.For<ICacheService>();

        public User Dana { get; }

        public PasswordReset? Added { get; private set; }

        public RequestCount? Counted { get; private set; }

        public TimeSpan? CountLifetime { get; private set; }

        public Fixture(bool known = true, bool verified = true, string issuer = UserIdentity.LocalIssuer)
        {
            Dana = issuer == UserIdentity.LocalIssuer
                ? User.RegisterLocal(Platform, Acme, [Acme], "Dana", "Scully", Address, Joined)
                : User.Register(Platform, Acme, [Acme], "Dana", "Scully", Address, issuer, "108374", Joined);

            if (verified)
            {
                Dana.VerifyEmail(Joined);
            }

            Users.GetByEmailAsync(Address, Arg.Any<CancellationToken>()).Returns(known ? Dana : null);
            Resets.AddAsync(Arg.Do<PasswordReset>(reset => Added = reset), Arg.Any<CancellationToken>());
            Cache.SetAsync(
                Arg.Any<string>(),
                Arg.Do<RequestCount>(count => Counted = count),
                Arg.Do<TimeSpan?>(lifetime => CountLifetime = lifetime),
                Arg.Any<CancellationToken>());
        }

        public void WithCount(int requests, DateTimeOffset windowEndsAt) =>
            Cache.GetAsync<RequestCount>(KeyFor(Address), Arg.Any<CancellationToken>())
                .Returns(new RequestCount(requests, windowEndsAt));

        public PasswordReset WithPendingReset()
        {
            var reset = PasswordReset.Issue(Dana.Id, Dana.FirstMembership.OrganizationId, Dana.Email, "Dana", "old-token", "old-hash", Now.AddMinutes(-20), Lifetime);
            reset.ClearDomainEvents();
            Resets.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(reset);

            return reset;
        }

        public RequestPasswordReset Handler()
        {
            var tokens = Substitute.For<IInvitationTokens>();
            tokens.NewToken().Returns("new-token");
            tokens.Hash("new-token").Returns("new-hash");

            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(Now);

            return new RequestPasswordReset(Users, Resets, tokens, new PasswordResetOptions { Lifetime = Lifetime }, Cache, clock);
        }

        public Task Request(string email = Address) =>
            Handler().Handle(new RequestPasswordResetCommand { Email = email }, CancellationToken.None);
    }

    [Fact]
    public async Task RequestPasswordReset_VerifiedLocalUser_IssuesReset()
    {
        var fixture = new Fixture();

        await fixture.Request();

        fixture.Added.ShouldNotBeNull();
        fixture.Added.Id.ShouldBe(fixture.Dana.Id);
        fixture.Added.Email.ShouldBe(Address);
        var raised = fixture.Added.DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem();
        raised.Token.ShouldBe("new-token");
        raised.FirstName.ShouldBe("Dana");
    }

    [Fact]
    public async Task RequestPasswordReset_VerifiedLocalUser_StoresOnlyTheTokenHash()
    {
        var fixture = new Fixture();

        await fixture.Request();

        fixture.Added.ShouldNotBeNull();
        fixture.Added.TokenHash.ShouldBe("new-hash");
    }

    [Fact]
    public async Task RequestPasswordReset_VerifiedLocalUser_ExpiresAfterConfiguredLifetime()
    {
        var fixture = new Fixture();

        await fixture.Request();

        fixture.Added.ShouldNotBeNull();
        fixture.Added.ExpiresAt.ShouldBe(Now + Lifetime);
    }

    [Fact]
    public async Task RequestPasswordReset_AddressInOtherCase_FindsTheUser()
    {
        var fixture = new Fixture();

        await fixture.Request(" Dana@Example.COM ");

        fixture.Added.ShouldNotBeNull();
        fixture.Added.Id.ShouldBe(fixture.Dana.Id);
    }

    [Fact]
    public async Task RequestPasswordReset_PendingReset_ReissuesWithNewToken()
    {
        var fixture = new Fixture();
        var reset = fixture.WithPendingReset();

        await fixture.Request();

        fixture.Added.ShouldBeNull();
        reset.TokenHash.ShouldBe("new-hash");
        reset.ExpiresAt.ShouldBe(Now + Lifetime);
        reset.DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem().Token.ShouldBe("new-token");
    }

    [Fact]
    public async Task RequestPasswordReset_UnknownAddress_StoresNothingAndSucceeds()
    {
        var fixture = new Fixture(known: false);

        await fixture.Request();

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_UnverifiedAddress_StoresNothingAndSucceeds()
    {
        var fixture = new Fixture(verified: false);

        await fixture.Request();

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_NoLocalIdentity_StoresNothingAndSucceeds()
    {
        var fixture = new Fixture(issuer: "https://accounts.google.com");

        await fixture.Request();

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_OverThrottle_StoresNothingAndSucceeds()
    {
        var fixture = new Fixture();
        fixture.WithCount(MaxRequests, Now.AddMinutes(30));

        await fixture.Request();

        fixture.Added.ShouldBeNull();
        await fixture.Users.DidNotReceiveWithAnyArgs().GetByEmailAsync(default!, default);
        fixture.Counted.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_IneligibleAddress_StillCountsTowardThrottle()
    {
        var fixture = new Fixture(known: false);

        await fixture.Request();

        fixture.Counted.ShouldBe(new RequestCount(1, Now + Window));
        fixture.CountLifetime.ShouldBe(Window);
    }

    [Fact]
    public async Task RequestPasswordReset_LaterRequestInWindow_KeepsTheWindowsEnd()
    {
        var fixture = new Fixture();
        fixture.WithCount(1, Now.AddMinutes(40));

        await fixture.Request();

        fixture.Counted.ShouldBe(new RequestCount(2, Now.AddMinutes(40)));
        fixture.CountLifetime.ShouldBe(TimeSpan.FromMinutes(40));
    }

    [Fact]
    public async Task RequestPasswordReset_WindowEnded_IssuesResetAgain()
    {
        var fixture = new Fixture();
        fixture.WithCount(MaxRequests, Now);

        await fixture.Request();

        fixture.Added.ShouldNotBeNull();
        fixture.Counted.ShouldBe(new RequestCount(1, Now + Window));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RequestPasswordReset_EmptyAddress_ThrowsArgument(string email)
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<ArgumentException>(() => fixture.Request(email));

        fixture.Counted.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_OverlongAddress_ThrowsArgument()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<ArgumentException>(
            () => fixture.Request(new string('a', User.EmailMaxLength) + "@example.com"));

        fixture.Counted.ShouldBeNull();
    }

    [Fact]
    public async Task RequestPasswordReset_FirstMembershipMoved_UsesItsCurrentOrganization()
    {
        var fixture = new Fixture();
        var acmeNetherlands = new OrganizationId(new Guid("00000000-0000-0000-0000-000000000002"));
        fixture.Dana.MoveMembership(
            Platform, acmeNetherlands, [acmeNetherlands, Acme], new Dictionary<RoleId, IReadOnlyCollection<OrganizationId>>());

        await fixture.Request();

        fixture.Added.ShouldNotBeNull().DomainEvents.OfType<PasswordResetRequestedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(acmeNetherlands);
    }
}
