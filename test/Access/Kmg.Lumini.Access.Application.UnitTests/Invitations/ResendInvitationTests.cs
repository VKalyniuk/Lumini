using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Invitations;

public class ResendInvitationTests
{
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));
    private static readonly OrganizationId AcmeNetherlands = new(new Guid("00000000-0000-0000-0000-000000000002"));
    private static readonly OrganizationId Globex = new(new Guid("00000000-0000-0000-0000-000000000003"));

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private sealed class Fixture
    {
        public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

        public IInvitationRepository Invitations { get; } = Substitute.For<IInvitationRepository>();

        public User Dana { get; }

        public Invitation? Added { get; private set; }

        public Fixture(string issuer = UserIdentity.LocalIssuer, bool known = true)
        {
            Dana = issuer == UserIdentity.LocalIssuer
                ? User.RegisterLocal(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", Joined)
                : User.Register(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", issuer, "108374", Joined);

            Users.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(known ? Dana : null);
            Invitations.AddAsync(Arg.Do<Invitation>(invitation => Added = invitation), Arg.Any<CancellationToken>());
        }

        public Invitation WithPendingInvitation()
        {
            var invitation = Invitation.Issue(Dana.Id, Dana.FirstMembership.OrganizationId, Dana.Email, "Dana", "old-token", "old-hash", Joined, Lifetime);
            invitation.ClearDomainEvents();
            Invitations.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(invitation);

            return invitation;
        }

        public ResendInvitation Handler(OrganizationId? reach = null)
        {
            var tokens = Substitute.For<IInvitationTokens>();
            tokens.NewToken().Returns("new-token");
            tokens.Hash("new-token").Returns("new-hash");

            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(Now);

            // Acme and what lies below it, unless told otherwise; Globex is beside it.
            ICallerScope scope = CallerScopes.Seeing((reach ?? Acme).Value, AcmeNetherlands.Value);

            return new ResendInvitation(Users, Invitations, tokens, new InvitationOptions { Lifetime = Lifetime }, scope, clock);
        }

        public ResendInvitationCommand Command() => new() { UserId = Dana.Id.Value };
    }

    [Fact]
    public async Task ResendInvitation_PendingInvitation_ReissuesWithNewToken()
    {
        var fixture = new Fixture();
        var invitation = fixture.WithPendingInvitation();

        await fixture.Handler().Handle(fixture.Command(), CancellationToken.None);

        invitation.TokenHash.ShouldBe("new-hash");
        invitation.ExpiresAt.ShouldBe(Now + Lifetime);
        invitation.DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem().Token.ShouldBe("new-token");
        await fixture.Invitations.DidNotReceive().AddAsync(Arg.Any<Invitation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResendInvitation_NoInvitationYet_IssuesOne()
    {
        // Every user who existed before invitations did is in this state.
        var fixture = new Fixture();

        await fixture.Handler().Handle(fixture.Command(), CancellationToken.None);

        var issued = fixture.Added.ShouldNotBeNull();
        issued.Id.ShouldBe(fixture.Dana.Id);
        issued.TokenHash.ShouldBe("new-hash");
        issued.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task ResendInvitation_VerifiedAddress_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.Dana.VerifyEmail(Joined);

        await Should.ThrowAsync<BusinessRuleException>(
            () => fixture.Handler().Handle(fixture.Command(), CancellationToken.None));

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResendInvitation_NoLocalIdentity_ThrowsConflict()
    {
        var fixture = new Fixture(issuer: "https://login.example");

        await Should.ThrowAsync<BusinessRuleException>(
            () => fixture.Handler().Handle(fixture.Command(), CancellationToken.None));

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResendInvitation_MembershipOutsideReach_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler(reach: Globex).Handle(fixture.Command(), CancellationToken.None));

        fixture.Added.ShouldBeNull();
    }

    [Fact]
    public async Task ResendInvitation_UnknownUser_ThrowsNotFound()
    {
        var fixture = new Fixture(known: false);

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler().Handle(fixture.Command(), CancellationToken.None));
    }

    [Fact]
    public async Task ResendInvitation_SeveralMemberships_UsesTheFirstMembershipsOrganization()
    {
        var fixture = new Fixture();
        var billing = Kmg.Lumini.Access.Domain.Applications.Application.Create(
            Acme, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Billing", null);
        fixture.Dana.AddMembership(billing, AcmeNetherlands, [AcmeNetherlands, Acme], Joined.AddDays(1));

        await fixture.Handler().Handle(fixture.Command(), CancellationToken.None);

        fixture.Added.ShouldNotBeNull().DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(Acme);
    }
}
