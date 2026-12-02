using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using IApplicationRepository = Kmg.Lumini.Access.Application.Applications.IApplicationRepository;
using IOrganizationRepository = Kmg.Lumini.Access.Application.Organizations.IOrganizationRepository;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

public class CreateTests
{
    private static readonly Guid AnyOrganization = new("00000000-0000-0000-0000-000000000001");

    private static CreateUserCommand Command(
        string firstName = "Dana",
        string? lastName = "Scully",
        string email = "dana@example.com") => new()
    {
        OrganizationId = AnyOrganization,
        FirstName = firstName,
        LastName = lastName,
        Email = email,
        Issuer = "lumini:local",
        Subject = "dana"
    };

    private static IOrganizationRepository OrganizationExists()
    {
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations
            .GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>())
            .Returns(Organization.CreateRoot());

        return organizations;
    }

    private static readonly DateTimeOffset Now = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);

    // Installed in the root, as the Platform is, so every organization qualifies.
    private static readonly DomainApplication Platform =
        DomainApplication.Create(new OrganizationId(AnyOrganization), ApplicationType.Platform, "Platform", null);

    private static IApplicationRepository PlatformExists(DomainApplication? application = null)
    {
        var applications = Substitute.For<IApplicationRepository>();
        applications
            .GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>())
            .Returns(application ?? Platform);

        return applications;
    }

    private static ICallerIdentity Calling(Guid? applicationId = null, bool withApplication = true)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(
            "lumini:local",
            "admin",
            withApplication ? applicationId ?? Platform.Id.Value : null));

        return identity;
    }

    private static TimeProvider Clock()
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(Now);
        return clock;
    }

    private static IReadDb ReadDb(params UserIdentityReadModel[] identities)
    {
        var db = Substitute.For<IReadDb>();
        db.UserIdentities.Returns(identities.AsQueryable());
        db.Users.Returns(Array.Empty<UserReadModel>().AsQueryable());

        return db;
    }

    private static IReadDb ReadDbHolding(params UserReadModel[] users)
    {
        var db = Substitute.For<IReadDb>();
        db.UserIdentities.Returns(Array.Empty<UserIdentityReadModel>().AsQueryable());
        db.Users.Returns(users.AsQueryable());

        return db;
    }

    [Fact]
    public async Task Handle_StagesTheRegisteredUserAndReturnsItsId()
    {
        User? added = null;
        var repository = Substitute.For<IUserRepository>();
        await repository.AddAsync(Arg.Do<User>(user => added = user), Arg.Any<CancellationToken>());
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        var id = await handler.Handle(Command(), CancellationToken.None);

        added.ShouldNotBeNull();
        added.Email.ShouldBe("dana@example.com");
        var identity = added.Identities.ShouldHaveSingleItem();
        identity.Issuer.ShouldBe("lumini:local");
        identity.Subject.ShouldBe("dana");
        id.ShouldBe(added.Id.Value);
    }

    [Fact]
    public async Task Handle_AddsExactlyOneUser()
    {
        var repository = Substitute.For<IUserRepository>();
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await handler.Handle(Command("Fox", "Mulder"), CancellationToken.None);

        await repository.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUser_WithNoOrganization_MakesTheUserAMemberAtTheActiveOrganization()
    {
        // The command names nothing, so the only place the organization can come from is the
        // scope: the caller stands in the root, where the Platform is installed.
        User? added = null;
        var repository = Substitute.For<IUserRepository>();
        await repository.AddAsync(Arg.Do<User>(user => added = user), Arg.Any<CancellationToken>());
        var handler = new Create(
            repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        var command = Command();
        command.OrganizationId = null;
        await handler.Handle(command, CancellationToken.None);

        added.ShouldNotBeNull();
        added.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(new OrganizationId(AnyOrganization));
    }

    [Fact]
    public async Task CreateUser_Always_StoresFirstAndLastName()
    {
        User? added = null;
        var repository = Substitute.For<IUserRepository>();
        await repository.AddAsync(Arg.Do<User>(user => added = user), Arg.Any<CancellationToken>());
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await handler.Handle(Command("Dana", "Scully"), CancellationToken.None);

        added.ShouldNotBeNull();
        added.FirstName.ShouldBe("Dana");
        added.LastName.ShouldBe("Scully");
    }

    // The first name is the required one; a blank last name is simply none.
    [Fact]
    public async Task Handle_WithInvalidName_ThrowsAndStagesNothing()
    {
        var repository = Substitute.For<IUserRepository>();
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await Should.ThrowAsync<ArgumentException>(
            () => handler.Handle(Command("  "), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithoutAnIdentity_ThrowsAndStagesNothing()
    {
        // Registration demands an identity, so a caller that forgets one gets an error
        // rather than an account nobody can sign in to.
        var repository = Substitute.For<IUserRepository>();
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());
        var command = Command();
        command.Issuer = string.Empty;

        await Should.ThrowAsync<ArgumentException>(
            () => handler.Handle(command, CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUser_WithUnknownOrganization_ThrowsNotFound()
    {
        // organization_id is a restricted foreign key. Without this check the caller would
        // meet the constraint at commit and be told only that something went wrong.
        var repository = Substitute.For<IUserRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations
            .GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>())
            .Returns((Organization?)null);
        var handler = new Create(repository, organizations, PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(Command(), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUser_WithIdentityAlreadyRegistered_ThrowsBusinessRule()
    {
        // One (issuer, subject) resolves to one person. The unique index enforces it, but
        // reaching the index would report a conflict as a fault.
        var repository = Substitute.For<IUserRepository>();
        var db = ReadDb(new UserIdentityReadModel
        {
            UserId = Guid.NewGuid(),
            Issuer = "lumini:local",
            Subject = "dana"
        });
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), db, Clock());

        await Should.ThrowAsync<BusinessRuleException>(
            () => handler.Handle(Command(), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUser_WithAnEmailSomebodyElseHolds_Refuses()
    {
        // The address is the sign-in handle, so two people holding it is one account nobody
        // can reach predictably. The unique index enforces it; reaching the index would
        // report a conflict as a fault instead of a 409 with a reason.
        var repository = Substitute.For<IUserRepository>();
        var db = ReadDbHolding(new UserReadModel
        {
            Id = Guid.NewGuid(),
            FirstName = "Somebody Else",
            Email = "dana@example.com"
        });
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), db, Clock());

        await Should.ThrowAsync<BusinessRuleException>(
            () => handler.Handle(Command(email: "  DANA@Example.com  "), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheIdentityDiffersOnlyByWhitespace_StillDetectsTheClash()
    {
        // The domain trims, so the check runs against the normalized pair. Checking the raw
        // request would let this past the lookup and into the unique index.
        var repository = Substitute.For<IUserRepository>();
        var db = ReadDb(new UserIdentityReadModel
        {
            UserId = Guid.NewGuid(),
            Issuer = "lumini:local",
            Subject = "dana"
        });
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), db, Clock());
        var command = Command();
        command.Subject = "  dana  ";

        await Should.ThrowAsync<BusinessRuleException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task CreateUser_Always_MakesTheUserAMemberOfTheCallersApplicationAtTheOrganization()
    {
        User? added = null;
        var repository = Substitute.For<IUserRepository>();
        await repository.AddAsync(Arg.Do<User>(user => added = user), Arg.Any<CancellationToken>());
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await handler.Handle(Command(), CancellationToken.None);

        added.ShouldNotBeNull();
        var membership = added.Memberships.ShouldHaveSingleItem();
        membership.ApplicationId.ShouldBe(Platform.Id);
        membership.OrganizationId.Value.ShouldBe(AnyOrganization);
        membership.JoinedAt.ShouldBe(Now);
    }

    // A new user can enter and be administered, and can do nothing until somebody assigns a
    // role on their membership.
    [Fact]
    public async Task CreateUser_Always_AssignsNoRoles()
    {
        User? added = null;
        var repository = Substitute.For<IUserRepository>();
        await repository.AddAsync(Arg.Do<User>(user => added = user), Arg.Any<CancellationToken>());
        var handler = new Create(repository, OrganizationExists(), PlatformExists(), Calling(), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await handler.Handle(Command(), CancellationToken.None);

        added.ShouldNotBeNull();
        added.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateUser_WhenCallerHasNoApplication_ThrowsForbidden()
    {
        var repository = Substitute.For<IUserRepository>();
        var handler = new Create(
            repository, OrganizationExists(), PlatformExists(), Calling(withApplication: false), CallerScopes.Seeing(AnyOrganization), ReadDb(), Clock());

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(Command(), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule()
    {
        // The application lives in a branch; the new user's organization, the root, is above it.
        var branch = Organization.CreateChild(Organization.CreateRoot(), "Branch");
        var branchApplication = DomainApplication.Create(branch.Id, ApplicationType.Platform, "Branch app", null);
        var repository = Substitute.For<IUserRepository>();
        var handler = new Create(
            repository,
            OrganizationExists(),
            PlatformExists(branchApplication),
            Calling(branchApplication.Id.Value),
            CallerScopes.Seeing(AnyOrganization),
            ReadDb(),
            Clock());

        await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(Command(), CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }
}
