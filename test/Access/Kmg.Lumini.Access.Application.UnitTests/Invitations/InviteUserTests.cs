using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using IApplicationRepository = Kmg.Lumini.Access.Application.Applications.IApplicationRepository;
using IOrganizationRepository = Kmg.Lumini.Access.Application.Organizations.IOrganizationRepository;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Invitations;

public class InviteUserTests
{
    private static readonly Organization Root = Organization.CreateRoot();
    private static readonly Organization Sales = Organization.CreateChild(Root, "Sales");

    private static readonly DateTimeOffset Now = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(3);

    // Installed in the root, as the Platform is, so every organization qualifies.
    private static readonly DomainApplication Platform =
        DomainApplication.Create(Root.Id, ApplicationType.Platform, "Platform", null);

    private static InviteUserCommand Command(Guid? organizationId = null, string email = "dana@example.com") => new()
    {
        OrganizationId = organizationId,
        FirstName = "Dana",
        LastName = "Scully",
        Email = email
    };

    private sealed class Fixture
    {
        public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

        public IInvitationRepository Invitations { get; } = Substitute.For<IInvitationRepository>();

        public User? Added { get; private set; }

        public Invitation? Issued { get; private set; }

        public Fixture()
        {
            Users.AddAsync(Arg.Do<User>(user => Added = user), Arg.Any<CancellationToken>());
            Invitations.AddAsync(Arg.Do<Invitation>(invitation => Issued = invitation), Arg.Any<CancellationToken>());
        }

        public InviteUser Handler(
            DomainApplication? application = null,
            bool withApplication = true,
            bool organizationExists = true,
            params UserReadModel[] existingUsers)
        {
            var organizations = Substitute.For<IOrganizationRepository>();
            if (organizationExists)
            {
                organizations.GetByIdAsync(Root.Id, Arg.Any<CancellationToken>()).Returns(Root);
                organizations.GetByIdAsync(Sales.Id, Arg.Any<CancellationToken>()).Returns(Sales);
            }

            var applications = Substitute.For<IApplicationRepository>();
            applications.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>())
                .Returns(application ?? Platform);

            var identity = Substitute.For<ICallerIdentity>();
            identity.Current.Returns(new Caller(
                UserIdentity.LocalIssuer,
                "admin",
                withApplication ? (application ?? Platform).Id.Value : null));

            var tokens = Substitute.For<IInvitationTokens>();
            tokens.NewToken().Returns("raw-token");
            tokens.Hash("raw-token").Returns("hash-of-raw-token");

            var db = Substitute.For<IReadDb>();
            db.Users.Returns(existingUsers.AsQueryable());

            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(Now);

            // The caller stands in the root.
            ICallerScope scope = CallerScopes.Seeing(Root.Id.Value, Sales.Id.Value);

            return new InviteUser(
                Users, Invitations, tokens, new InvitationOptions { Lifetime = Lifetime },
                organizations, applications, identity, scope, db, clock);
        }

        public async Task ShouldHaveStagedNothing()
        {
            await Users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
            await Invitations.DidNotReceive().AddAsync(Arg.Any<Invitation>(), Arg.Any<CancellationToken>());
        }
    }

    [Fact]
    public async Task InviteUser_ValidRequest_StagesUserAndInvitationWithoutCredential()
    {
        // No credential repository is even given to the handler: nothing here can issue one.
        var fixture = new Fixture();

        var id = await fixture.Handler().Handle(Command(), CancellationToken.None);

        var user = fixture.Added.ShouldNotBeNull();
        id.ShouldBe(user.Id.Value);
        user.FirstName.ShouldBe("Dana");
        user.Email.ShouldBe("dana@example.com");
        user.Roles.ShouldBeEmpty();
        user.HasLocalIdentity.ShouldBeTrue();
        user.EmailVerifiedAt.ShouldBeNull();

        var invitation = fixture.Issued.ShouldNotBeNull();
        invitation.Id.ShouldBe(user.Id);
        invitation.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task InviteUser_ValidRequest_StoresOnlyTheTokenHash()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Command(), CancellationToken.None);

        var invitation = fixture.Issued.ShouldNotBeNull();
        invitation.TokenHash.ShouldBe("hash-of-raw-token");

        // The raw token leaves in the event, for the outbox, and is held nowhere else.
        invitation.DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem().Token.ShouldBe("raw-token");
    }

    [Fact]
    public async Task InviteUser_ValidRequest_ExpiresAfterConfiguredLifetime()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Command(), CancellationToken.None);

        fixture.Issued.ShouldNotBeNull().ExpiresAt.ShouldBe(Now + Lifetime);
    }

    [Theory]
    [InlineData("dana@example.com")]
    [InlineData("  Dana@Example.COM ")]
    public async Task InviteUser_TakenEmail_ThrowsConflict(string email)
    {
        var fixture = new Fixture();
        var handler = fixture.Handler(existingUsers: new UserReadModel
        {
            Id = Guid.NewGuid(),
            FirstName = "Somebody",
            Email = "dana@example.com"
        });

        await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(Command(email: email), CancellationToken.None));

        await fixture.ShouldHaveStagedNothing();
    }

    [Fact]
    public async Task InviteUser_NoOrganizationNamed_PlacesAtActiveOrganization()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Command(organizationId: null), CancellationToken.None);

        var membership = fixture.Added.ShouldNotBeNull().Memberships.ShouldHaveSingleItem();
        membership.OrganizationId.ShouldBe(Root.Id);
        membership.ApplicationId.ShouldBe(Platform.Id);
    }

    [Fact]
    public async Task InviteUser_OrganizationNamed_PlacesThere()
    {
        var fixture = new Fixture();

        await fixture.Handler().Handle(Command(organizationId: Sales.Id.Value), CancellationToken.None);

        fixture.Added.ShouldNotBeNull().Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(Sales.Id);
    }

    [Fact]
    public async Task InviteUser_CallerHasNoApplication_ThrowsForbidden()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<ForbiddenException>(
            () => fixture.Handler(withApplication: false).Handle(Command(), CancellationToken.None));

        await fixture.ShouldHaveStagedNothing();
    }

    [Fact]
    public async Task InviteUser_UnknownOrganization_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Should.ThrowAsync<NotFoundException>(
            () => fixture.Handler(organizationExists: false).Handle(Command(), CancellationToken.None));

        await fixture.ShouldHaveStagedNothing();
    }

    [Fact]
    public async Task InviteUser_NewUser_IssuesTheInvitationInItsMembershipsOrganization()
    {
        // The email's template follows the membership the invitation was issued in (spec 027).
        var fixture = new Fixture();

        await fixture.Handler().Handle(Command(Sales.Id.Value), CancellationToken.None);

        fixture.Issued.ShouldNotBeNull().DomainEvents.OfType<UserInvitedDomainEvent>().ShouldHaveSingleItem()
            .OrganizationId.ShouldBe(Sales.Id);
    }
}
