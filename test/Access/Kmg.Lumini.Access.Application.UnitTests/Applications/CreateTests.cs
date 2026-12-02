using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;
using Create = Kmg.Lumini.Access.Application.Applications.Create;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class CreateTests
{
    private static readonly Guid AnyOrganization = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Handle_WithNoOrganization_CreatesTheApplicationInTheActiveOrganization()
    {
        // The command names nothing, so the only place the organization can come from is the
        // scope: the caller stands in the root.
        var organization = Organization.CreateRoot();
        DomainApplication? added = null;
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(organization.Id, Arg.Any<CancellationToken>()).Returns(organization);
        await applications.AddAsync(Arg.Do<DomainApplication>(application => added = application), Arg.Any<CancellationToken>());
        var handler = new Create(applications, organizations, CallerScopes.Seeing(organization.Id.Value));

        await handler.Handle(
            new CreateApplicationCommand { OrganizationId = null, TypeId = ApplicationType.Platform.Id, Name = "Billing" },
            CancellationToken.None);

        added.ShouldNotBeNull().OrganizationId.ShouldBe(organization.Id);
    }

    [Fact]
    public async Task Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing()
    {
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        var scope = CallerScopes.Seeing(AnyOrganization);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);
        var handler = new Create(applications, organizations, scope);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(
            new CreateApplicationCommand { OrganizationId = null, TypeId = ApplicationType.Platform.Id, Name = "Billing" },
            CancellationToken.None));

        await applications.DidNotReceive().AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreatesApplicationInOrganizationAndReturnsId()
    {
        var organization = Organization.CreateRoot();
        DomainApplication? added = null;
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        await applications.AddAsync(Arg.Do<DomainApplication>(application => added = application), Arg.Any<CancellationToken>());
        var handler = new Create(applications, organizations, CallerScopes.Seeing(AnyOrganization));

        var id = await handler.Handle(
            new CreateApplicationCommand
            {
                OrganizationId = organization.Id.Value,
                TypeId = ApplicationType.Platform.Id,
                Name = "Billing",
                Settings = """{"a":1}"""
            },
            CancellationToken.None);

        added.ShouldNotBeNull();
        added.Name.ShouldBe("Billing");
        added.OrganizationId.ShouldBe(organization.Id);
        added.Type.ShouldBe(ApplicationType.Platform);
        id.ShouldBe(added.Id.Value);
    }

    [Fact]
    public async Task Handle_WithUnknownType_ThrowsAndStagesNothing()
    {
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        var handler = new Create(applications, organizations, CallerScopes.Seeing(AnyOrganization));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new CreateApplicationCommand
            {
                OrganizationId = new Guid("11111111-1111-1111-1111-111111111111"),
                TypeId = new Guid("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                Name = "Billing"
            },
            CancellationToken.None));

        await applications.DidNotReceive().AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithASingleInstanceType_ThrowsAndStagesNothing()
    {
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        var scope = CallerScopes.Seeing(AnyOrganization);
        var handler = new Create(applications, organizations, scope);

        var exception = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new CreateApplicationCommand { OrganizationId = null, TypeId = ApplicationType.Quant.Id, Name = "Quant 2" },
            CancellationToken.None));

        exception.Message.ShouldBe("Quant is a built-in application; another one cannot be created.");
        await scope.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());
        await organizations.DidNotReceive().GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>());
        await applications.DidNotReceive().AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithTheLeadGenType_ThrowsAndStagesNothing()
    {
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        var scope = CallerScopes.Seeing(AnyOrganization);
        var handler = new Create(applications, organizations, scope);

        var exception = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new CreateApplicationCommand { OrganizationId = null, TypeId = ApplicationType.LeadGen.Id, Name = "LeadGen 2" },
            CancellationToken.None));

        exception.Message.ShouldBe("LeadGen is a built-in application; another one cannot be created.");
        await scope.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());
        await organizations.DidNotReceive().GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>());
        await applications.DidNotReceive().AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenOrganizationNotFound_ThrowsAndStagesNothing()
    {
        var applications = Substitute.For<IApplicationRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns((Organization?)null);
        var handler = new Create(applications, organizations, CallerScopes.Seeing(AnyOrganization));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new CreateApplicationCommand
            {
                OrganizationId = new Guid("22222222-2222-2222-2222-222222222222"),
                TypeId = ApplicationType.Platform.Id,
                Name = "Billing"
            },
            CancellationToken.None));

        await applications.DidNotReceive().AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
    }
}
