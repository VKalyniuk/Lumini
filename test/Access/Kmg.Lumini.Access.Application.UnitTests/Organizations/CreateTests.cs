using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class CreateTests
{
    [Fact]
    public async Task Handle_CreatesChildUnderTheParentAndReturnsItsId()
    {
        var parent = Organization.CreateRoot();
        Organization? added = null;
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(parent);
        await repository.AddAsync(Arg.Do<Organization>(organization => added = organization), Arg.Any<CancellationToken>());
        var handler = new Create(repository, CallerScopes.Seeing(Organization.RootId.Value));

        var id = await handler.Handle(
            new CreateOrganizationCommand { ParentId = parent.Id.Value, Name = "Sales" },
            CancellationToken.None);

        added.ShouldNotBeNull();
        added.Name.ShouldBe("Sales");
        added.Level.ShouldBe(2);
        id.ShouldBe(added.Id.Value);
    }

    [Fact]
    public async Task Handle_LooksUpTheParentByTheRequestedParentId()
    {
        var parent = Organization.CreateRoot();
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(parent);
        var handler = new Create(repository, CallerScopes.Seeing(Organization.RootId.Value));

        await handler.Handle(
            new CreateOrganizationCommand { ParentId = parent.Id.Value, Name = "Sales" },
            CancellationToken.None);

        await repository.Received(1).GetByIdAsync(new OrganizationId(parent.Id.Value), Arg.Any<CancellationToken>());
        await repository.Received(1).AddAsync(Arg.Any<Organization>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenParentDoesNotExist_ThrowsAndStagesNothing()
    {
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns((Organization?)null);
        var handler = new Create(repository, CallerScopes.Seeing(Organization.RootId.Value));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new CreateOrganizationCommand { ParentId = new Guid("22222222-2222-2222-2222-222222222222"), Name = "Sales" },
            CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<Organization>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNoParent_CreatesTheOrganizationUnderTheActiveOrganization()
    {
        var active = Organization.CreateRoot();
        Organization? added = null;
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(active.Id, Arg.Any<CancellationToken>()).Returns(active);
        await repository.AddAsync(Arg.Do<Organization>(organization => added = organization), Arg.Any<CancellationToken>());
        var handler = new Create(repository, CallerScopes.Seeing(active.Id.Value));

        var id = await handler.Handle(new CreateOrganizationCommand { Name = "Sales" }, CancellationToken.None);

        added.ShouldNotBeNull();
        added.Ancestors.ShouldContain(closure => closure.AncestorId == active.Id && closure.Depth == 1);
        id.ShouldBe(added.Id.Value);
    }

    [Fact]
    public async Task Handle_WithNoParentAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing()
    {
        var repository = Substitute.For<IOrganizationRepository>();
        var scope = CallerScopes.Seeing(Organization.RootId.Value);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);
        var handler = new Create(repository, scope);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(
            new CreateOrganizationCommand { Name = "Sales" },
            CancellationToken.None));

        await repository.DidNotReceive().AddAsync(Arg.Any<Organization>(), Arg.Any<CancellationToken>());
    }
}
