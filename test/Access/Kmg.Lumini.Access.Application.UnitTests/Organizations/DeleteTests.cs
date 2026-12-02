using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

// Aliased, not imported: the Applications namespace has its own Delete handler, which
// would make the `Delete` under test ambiguous.
using IApplicationRepository = Kmg.Lumini.Access.Application.Applications.IApplicationRepository;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class DeleteTests
{
    private static IReadDb Members(params UserMembershipReadModel[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.UserMemberships.Returns(memberships.AsQueryable());
        return db;
    }

    [Fact]
    public async Task DeleteOrganization_WhenItHasMembers_ThrowsBusinessRule()
    {
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        var handler = new Delete(
            repository,
            applications,
            Members(new UserMembershipReadModel
            {
                UserId = Guid.NewGuid(),
                ApplicationId = Guid.NewGuid(),
                OrganizationId = organization.Id.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = organization.Id.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("An organization with members cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<Organization>());
    }

    [Fact]
    public async Task Handle_RemovesALeafOrganizationAndMarksItDeleted()
    {
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        repository.HasDescendantsAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(false);
        var handler = new Delete(repository, applications, Members());

        await handler.Handle(
            new DeleteOrganizationCommand { Id = organization.Id.Value },
            CancellationToken.None);

        repository.Received(1).Remove(organization);
        organization.DomainEvents.OfType<OrganizationDeletedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenOrganizationIsRoot_ThrowsAndRemovesNothing()
    {
        var root = Organization.CreateRoot();
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(root);
        var handler = new Delete(repository, applications, Members());

        await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = root.Id.Value },
            CancellationToken.None));

        repository.DidNotReceive().Remove(Arg.Any<Organization>());
    }

    [Fact]
    public async Task Handle_WhenOrganizationHasDescendants_ThrowsAndRemovesNothing()
    {
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        repository.HasDescendantsAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new Delete(repository, applications, Members());

        await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = organization.Id.Value },
            CancellationToken.None));

        repository.DidNotReceive().Remove(Arg.Any<Organization>());
    }

    [Fact]
    public async Task Handle_WhenOrganizationDoesNotExist_Throws()
    {
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns((Organization?)null);
        var handler = new Delete(repository, applications, Members());

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = new Guid("44444444-4444-4444-4444-444444444444") },
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenOrganizationStillHasApplications_ThrowsAndRemovesNothing()
    {
        // The applications foreign key restricts organization deletes; catching it here
        // turns what the database would report as an opaque server error into a rule.
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        repository.HasDescendantsAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(false);
        applications.ExistsForOrganizationAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new Delete(repository, applications, Members());

        await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = organization.Id.Value },
            CancellationToken.None));

        repository.DidNotReceive().Remove(Arg.Any<Organization>());
    }

    [Fact]
    public async Task Handle_WhenOrganizationIsQuantPlatform_ThrowsAndRemovesNothing()
    {
        // Every later check refuses as well, so only a built-in refusal that comes first
        // produces this message.
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Quant Platform");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        repository.HasDescendantsAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        applications.ExistsForOrganizationAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new Delete(
            repository,
            applications,
            Members(new UserMembershipReadModel
            {
                UserId = Guid.NewGuid(),
                ApplicationId = Guid.NewGuid(),
                OrganizationId = Organization.QuantPlatformId.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = Organization.QuantPlatformId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("Quant Platform is built in and cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<Organization>());
        organization.DomainEvents.OfType<OrganizationDeletedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenOrganizationIsLeadGenPlatform_ThrowsAndRemovesNothing()
    {
        // Every later check refuses as well, so only a built-in refusal that comes first
        // produces this message.
        var organization = Organization.CreateChild(Organization.CreateRoot(), "LeadGen Platform");
        var repository = Substitute.For<IOrganizationRepository>();
        var applications = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        repository.HasDescendantsAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        applications.ExistsForOrganizationAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new Delete(
            repository,
            applications,
            Members(new UserMembershipReadModel
            {
                UserId = new Guid("11111111-1111-1111-1111-111111111111"),
                ApplicationId = new Guid("22222222-2222-2222-2222-222222222222"),
                OrganizationId = Organization.LeadGenPlatformId.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteOrganizationCommand { Id = Organization.LeadGenPlatformId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("LeadGen Platform is built in and cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<Organization>());
        organization.DomainEvents.OfType<OrganizationDeletedDomainEvent>().ShouldBeEmpty();
    }
}
