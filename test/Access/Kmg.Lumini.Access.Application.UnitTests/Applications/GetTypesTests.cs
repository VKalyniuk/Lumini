using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class GetTypesTests
{
    [Fact]
    public async Task Handle_ReturnsPlatformAsCreatable()
    {
        var handler = new GetTypes();

        var result = await handler.Handle(new GetApplicationTypesQuery(), CancellationToken.None);

        result.ShouldContain(type => type.Name == "Platform");
    }

    [Fact]
    public async Task Handle_LeavesOutSingleInstanceTypes()
    {
        var handler = new GetTypes();

        var result = await handler.Handle(new GetApplicationTypesQuery(), CancellationToken.None);

        result.ShouldNotContain(type => type.Id == ApplicationType.Quant.Id);
        result.ShouldContain(type => type.Id == ApplicationType.Platform.Id);
    }

    [Fact]
    public async Task Handle_LeavesOutTheLeadGenType()
    {
        var handler = new GetTypes();

        var result = await handler.Handle(new GetApplicationTypesQuery(), CancellationToken.None);

        result.ShouldNotContain(type => type.Id == ApplicationType.LeadGen.Id);
    }
}
