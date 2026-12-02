using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

// Asked by a service, which reaches nothing: the answer is about configuration, so it is the
// same whoever asks, and nothing about a caller's scope may decide it.
public class GetApplicationExistsTests
{
    private static readonly Guid OrgId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AppId = new("aaaaaaaa-0000-0000-0000-000000000001");

    private static GetExists Handler()
    {
        var db = Substitute.For<IReadDb>();
        db.Applications.Returns(new[]
        {
            new ApplicationReadModel { Id = AppId, OrganizationId = OrgId, Name = "Platform" }
        }.AsQueryable());

        return new GetExists(db);
    }

    [Fact]
    public async Task Handle_ForAnExistingApplication_IsTrue()
    {
        var exists = await Handler().Handle(new GetApplicationExistsQuery { Id = AppId }, TestContext.Current.CancellationToken);

        exists.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ForAnUnknownApplication_IsFalse()
    {
        var exists = await Handler().Handle(
            new GetApplicationExistsQuery { Id = new Guid("55555555-5555-5555-5555-555555555555") },
            TestContext.Current.CancellationToken);

        exists.ShouldBeFalse();
    }

    [Fact]
    public void Handle_AsksNothingOfTheCallerScope()
    {
        // Not a matter of not calling it: the handler cannot, because it is never handed one.
        typeof(GetExists).GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .ShouldNotContain(typeof(ICallerScope));
    }
}
