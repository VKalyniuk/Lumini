using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

public class UpdateTests
{
    private static readonly OrganizationId Acme = new(new Guid("00000000-0000-0000-0000-000000000001"));
    private static readonly OrganizationId Globex = new(new Guid("00000000-0000-0000-0000-000000000003"));

    private static readonly DomainApplication Platform =
        DomainApplication.Create(Acme, ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 30, 10, 0, 0, TimeSpan.Zero);

    private static User Dana()
    {
        var user = User.Register(Platform, Acme, [Acme], "Dana", "Scully", "dana@example.com", UserIdentity.LocalIssuer, "dana", Joined);
        user.ClearDomainEvents();

        return user;
    }

    private static IUserRepository Holding(User? user)
    {
        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(user);

        return users;
    }

    private static UpdateUserCommand Command(Guid id) => new() { Id = id, FirstName = "Dana K.", LastName = "Mulder" };

    [Fact]
    public async Task UpdateUser_WhenEveryMembershipIsWithinTheCallersReach_Renames()
    {
        var user = Dana();
        var handler = new Update(Holding(user));

        await handler.Handle(Command(user.Id.Value), CancellationToken.None);

        user.FirstName.ShouldBe("Dana K.");
        user.LastName.ShouldBe("Mulder");
        user.DomainEvents.OfType<UserRenamedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_Renames()
    {
        // The gate admitted the caller through the membership they reach; a name grants
        // nothing, so the membership they do not reach does not stop the rename.
        var user = Dana();
        var globexApp = DomainApplication.Create(Globex, ApplicationType.Platform, "Globex app", null);
        user.AddMembership(globexApp, Globex, [Globex], Joined);
        user.ClearDomainEvents();
        var handler = new Update(Holding(user));

        await handler.Handle(Command(user.Id.Value), CancellationToken.None);

        user.FirstName.ShouldBe("Dana K.");
        user.LastName.ShouldBe("Mulder");
        user.DomainEvents.OfType<UserRenamedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UpdateUser_ForAnUnknownUser_ThrowsNotFound()
    {
        var id = new Guid("c2000000-0000-0000-0000-000000000009");
        var handler = new Update(Holding(null));

        var thrown = await Should.ThrowAsync<NotFoundException>(() => handler.Handle(Command(id), CancellationToken.None));

        thrown.Message.ShouldBe($"User '{id}' was not found.");
    }

    [Fact]
    public async Task UpdateUser_Always_LeavesTheEmailAndTheCredentialUntouched()
    {
        var user = Dana();
        var handler = new Update(Holding(user));

        await handler.Handle(Command(user.Id.Value), CancellationToken.None);

        user.Email.ShouldBe("dana@example.com");
        user.Identities.ShouldHaveSingleItem().Subject.ShouldBe("dana");

        // The address and the password are the owner's; the handler is not even handed the
        // credential store, so an edit cannot reach it.
        typeof(Update).GetConstructors().ShouldHaveSingleItem().GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ShouldNotContain(typeof(ILocalCredentialRepository));
    }
}
