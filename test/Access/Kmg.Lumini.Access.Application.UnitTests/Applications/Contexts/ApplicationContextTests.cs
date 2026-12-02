using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Application.Applications.Contexts;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Applications.Events;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications.Contexts;

// An application's frontend reads its context from the cache and never asks Access (spec Q-058),
// so Access must write it on every change and on every refresh, with no lifetime.
public class ApplicationContextTests
{
    private static readonly Guid Quant = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");
    private const string Languages = "{\"languages\":[\"en\",\"uk\"]}";

    [Fact]
    public async Task Handle_SettingsChanged_QueuesReplaceWithoutLifetime()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new WriteApplicationContext(invalidation).Handle(
            new DomainEventNotification<ApplicationSettingsChangedDomainEvent>(
                new ApplicationSettingsChangedDomainEvent(new ApplicationId(Quant), Languages)),
            CancellationToken.None);

        invalidation.Received(1).Replace(
            ApplicationCacheKeys.Context(Quant),
            new ApplicationContext(Quant, Languages),
            null);
        invalidation.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public async Task Handle_ApplicationDeleted_QueuesRemove()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new RemoveApplicationContext(invalidation).Handle(
            new DomainEventNotification<ApplicationDeletedDomainEvent>(
                new ApplicationDeletedDomainEvent(new ApplicationId(Quant))),
            CancellationToken.None);

        invalidation.Received(1).Remove(ApplicationCacheKeys.Context(Quant));
    }

    [Fact]
    public async Task RunAsync_TwoApplications_WritesBothWithoutLifetime()
    {
        var db = Substitute.For<IReadDb>();
        db.Applications.Returns(new[]
        {
            new ApplicationReadModel { Id = Platform, Name = "Platform", Settings = "{}" },
            new ApplicationReadModel { Id = Quant, Name = "Quant", Settings = Languages }
        }.AsQueryable());
        var cache = Substitute.For<ICacheService>();

        await new RefreshApplicationContexts(db, cache).RunAsync(CancellationToken.None);

        await cache.Received(1).SetAsync(
            ApplicationCacheKeys.Context(Platform), new ApplicationContext(Platform, "{}"), null, Arg.Any<CancellationToken>());
        await cache.Received(1).SetAsync(
            ApplicationCacheKeys.Context(Quant), new ApplicationContext(Quant, Languages), null, Arg.Any<CancellationToken>());
    }
}
