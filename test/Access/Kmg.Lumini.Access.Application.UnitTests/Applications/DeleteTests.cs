using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Applications.Events;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class DeleteTests
{
    private static readonly OrganizationId OrgId = new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static IReadDb Members(params UserMembershipReadModel[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.UserMemberships.Returns(memberships.AsQueryable());
        return db;
    }

    [Fact]
    public async Task DeleteApplication_WhenItHasMembers_ThrowsBusinessRule()
    {
        var application = DomainApplication.Create(OrgId, ApplicationType.Platform, "Billing", null);
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns(application);
        var handler = new Delete(
            repository,
            Members(new UserMembershipReadModel
            {
                UserId = Guid.NewGuid(),
                ApplicationId = application.Id.Value,
                OrganizationId = OrgId.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteApplicationCommand { Id = application.Id.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("An application with members cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<DomainApplication>());
    }

    [Fact]
    public async Task Handle_RemovesApplicationAndMarksItDeleted()
    {
        var application = DomainApplication.Create(OrgId, ApplicationType.Platform, "Billing", null);
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns(application);
        var handler = new Delete(repository, Members());

        await handler.Handle(new DeleteApplicationCommand { Id = application.Id.Value }, CancellationToken.None);

        repository.Received(1).Remove(application);
        application.DomainEvents.OfType<ApplicationDeletedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenNotFound_Throws()
    {
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns((DomainApplication?)null);
        var handler = new Delete(repository, Members());

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new DeleteApplicationCommand { Id = new Guid("44444444-4444-4444-4444-444444444444") },
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenApplicationIsQuant_ThrowsAndRemovesNothing()
    {
        // A membership exists as well, so only a built-in refusal that comes first produces
        // this message.
        var application = DomainApplication.Create(OrgId, ApplicationType.Platform, "Quant", null);
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns(application);
        var handler = new Delete(
            repository,
            Members(new UserMembershipReadModel
            {
                UserId = Guid.NewGuid(),
                ApplicationId = DomainApplication.QuantApplicationId.Value,
                OrganizationId = OrgId.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteApplicationCommand { Id = DomainApplication.QuantApplicationId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("Quant is built in and cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<DomainApplication>());
        application.DomainEvents.OfType<ApplicationDeletedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenApplicationIsLeadGen_ThrowsAndRemovesNothing()
    {
        // A membership exists as well, so only a built-in refusal that comes first produces
        // this message.
        var application = DomainApplication.Create(OrgId, ApplicationType.Platform, "LeadGen", null);
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns(application);
        var handler = new Delete(
            repository,
            Members(new UserMembershipReadModel
            {
                UserId = new Guid("11111111-1111-1111-1111-111111111111"),
                ApplicationId = DomainApplication.LeadGenApplicationId.Value,
                OrganizationId = OrgId.Value
            }));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteApplicationCommand { Id = DomainApplication.LeadGenApplicationId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("LeadGen is built in and cannot be deleted.");
        repository.DidNotReceive().Remove(Arg.Any<DomainApplication>());
        application.DomainEvents.OfType<ApplicationDeletedDomainEvent>().ShouldBeEmpty();
    }
}
