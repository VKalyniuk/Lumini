using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class UpdateTests
{
    [Fact]
    public async Task Handle_RenamesTheExistingOrganization()
    {
        var organization = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        var handler = new Update(repository);

        await handler.Handle(
            new UpdateOrganizationCommand { Id = organization.Id.Value, Name = "Revenue" },
            CancellationToken.None);

        organization.Name.ShouldBe("Revenue");
    }

    [Fact]
    public async Task Handle_WhenOrganizationDoesNotExist_Throws()
    {
        var repository = Substitute.For<IOrganizationRepository>();
        repository.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns((Organization?)null);
        var handler = new Update(repository);

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new UpdateOrganizationCommand { Id = new Guid("33333333-3333-3333-3333-333333333333"), Name = "Revenue" },
            CancellationToken.None));
    }
}
