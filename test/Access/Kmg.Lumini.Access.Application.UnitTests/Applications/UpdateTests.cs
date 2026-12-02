using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class UpdateTests
{
    private static readonly OrganizationId OrgId = new(new Guid("00000000-0000-0000-0000-000000000001"));

    [Fact]
    public async Task Handle_UpdatesNameAndSettings()
    {
        var application = DomainApplication.Create(OrgId, ApplicationType.Platform, "Billing", null);
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns(application);
        var handler = new Update(repository);

        await handler.Handle(
            new UpdateApplicationCommand { Id = application.Id.Value, Name = "Payments", Settings = """{"x":1}""" },
            CancellationToken.None);

        application.Name.ShouldBe("Payments");
        application.Settings.ShouldBe("""{"x":1}""");
    }

    [Fact]
    public async Task Handle_WhenNotFound_Throws()
    {
        var repository = Substitute.For<IApplicationRepository>();
        repository.GetByIdAsync(Arg.Any<ApplicationId>(), Arg.Any<CancellationToken>()).Returns((DomainApplication?)null);
        var handler = new Update(repository);

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new UpdateApplicationCommand { Id = new Guid("33333333-3333-3333-3333-333333333333"), Name = "X" },
            CancellationToken.None));
    }
}
