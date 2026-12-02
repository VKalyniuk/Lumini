using System.Text;
using System.Text.Json;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class MessageDispatcherTests
{
    private const string Queue = "customer";

    private static readonly Guid MessageId = Guid.Parse("0f6a3a52-6b0e-4d0b-9d7a-6e1f4c6d2b01");

    public sealed record ThingDeletedMessage(string ThingId) : IIntegrationMessage;

    // What is stored: the handlers' changes and the inbox records, only once a commit has run.
    private sealed class Database
    {
        public List<string> Changes { get; } = [];

        public HashSet<(Guid MessageId, string Handler)> Inbox { get; } = [];

        public List<WriteDbContext> Commits { get; } = [];

        public Exception? CommitFailure { get; set; }
    }

    // One message's unit of work: changes and inbox records staged until the context saves.
    private sealed class Staged
    {
        public List<string> Changes { get; } = [];

        public List<(Guid, string)> Inbox { get; } = [];
    }

    private sealed class FakeWriteDbContext(Database database, Staged staged)
        : WriteDbContext(new DbContextOptionsBuilder().Options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (database.CommitFailure is not null)
            {
                throw database.CommitFailure;
            }

            database.Changes.AddRange(staged.Changes);
            foreach (var record in staged.Inbox)
            {
                database.Inbox.Add(record);
            }

            database.Commits.Add(this);
            return Task.FromResult(0);
        }
    }

    private sealed class FakeInboxStore(Database database, Staged staged) : IInboxStore
    {
        public Task<bool> HasHandledAsync(Guid messageId, string handler, CancellationToken cancellationToken) =>
            Task.FromResult(database.Inbox.Contains((messageId, handler)));

        public void Record(Guid messageId, string handler, DateTimeOffset handledAt) =>
            staged.Inbox.Add((messageId, handler));

        public Task DeleteHandledBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    // How the handler behaves in a test, and what it saw.
    private sealed class HandlerScript
    {
        public Exception? Throw { get; set; }

        public string? InvalidateKey { get; set; }

        public List<object> Instances { get; } = [];
    }

    private sealed class ThingDeletedHandler(Staged staged, ICacheInvalidation invalidation, HandlerScript script)
        : IMessageHandler<ThingDeletedMessage>
    {
        public Task Handle(ThingDeletedMessage message, CancellationToken cancellationToken)
        {
            script.Instances.Add(this);
            if (script.Throw is not null)
            {
                throw script.Throw;
            }

            staged.Changes.Add($"deleted {message.ThingId}");
            if (script.InvalidateKey is not null)
            {
                invalidation.Remove(script.InvalidateKey);
            }

            return Task.CompletedTask;
        }
    }

    private readonly Database _database = new();
    private readonly HandlerScript _script = new();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly IRequestAuthorizer _authorizer = Substitute.For<IRequestAuthorizer>();
    private readonly MessagingOptions _options = new();

    private MessageDispatcher Dispatcher()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_database);
        services.AddSingleton(_script);
        services.AddSingleton(_cache);
        services.AddSingleton(_authorizer);
        services.AddScoped<Staged>();
        services.AddScoped<WriteDbContext, FakeWriteDbContext>();
        services.AddScoped<IInboxStore, FakeInboxStore>();
        services.AddScoped<CacheInvalidationQueue>();
        services.AddScoped<ICacheInvalidation>(provider => provider.GetRequiredService<CacheInvalidationQueue>());
        services.AddScoped<ThingDeletedHandler>();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        return new MessageDispatcher(
            provider.GetRequiredService<IServiceScopeFactory>(),
            [new MessageHandlerDescriptor(typeof(ThingDeletedMessage), typeof(ThingDeletedHandler))],
            new ConsumerQueue(Queue),
            _options,
            new FakeTimeProvider(),
            NullLogger<MessageDispatcher>.Instance);
    }

    private static IncomingMessage Message(
        string thingId = "t-1",
        Guid? id = null,
        IReadOnlyDictionary<string, object?>? headers = null) =>
        new(
            id ?? MessageId,
            nameof(ThingDeletedMessage),
            JsonSerializer.Serialize(new ThingDeletedMessage(thingId), JsonSerializerOptions.Web),
            headers);

    private static string HandlerName => typeof(ThingDeletedHandler).FullName!;

    // The x-death header as RabbitMQ.Client delivers it: strings as UTF-8 bytes, counts as longs.
    private static Dictionary<string, object?> Deaths(params (string Queue, string Reason, long Count)[] entries) =>
        new()
        {
            ["x-death"] = entries
                .Select(entry => (object)new Dictionary<string, object>
                {
                    ["queue"] = Encoding.UTF8.GetBytes(entry.Queue),
                    ["reason"] = Encoding.UTF8.GetBytes(entry.Reason),
                    ["count"] = entry.Count,
                    ["exchange"] = Encoding.UTF8.GetBytes(""),
                })
                .ToList(),
        };

    [Fact]
    public async Task Dispatch_CommitsThroughTheSharedUnitOfWork()
    {
        // The commit a command gets: the cache keys the handler queued go once it is stored, and a
        // lost race arrives as the same ConcurrencyConflictException.
        var log = new List<string>();
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                log.Add($"remove {call.Arg<string>()} after {_database.Commits.Count} commit(s)");
                return Task.CompletedTask;
            });
        _script.InvalidateKey = "thing:t-1";

        await Dispatcher().DispatchAsync(Message(), CancellationToken.None);

        log.ShouldBe(["remove thing:t-1 after 1 commit(s)"]);

        _database.CommitFailure = new DbUpdateConcurrencyException("lost");
        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => Dispatcher().DispatchAsync(Message(id: Guid.Parse("0f6a3a52-6b0e-4d0b-9d7a-6e1f4c6d2b02")), CancellationToken.None));
    }

    [Fact]
    public async Task Dispatch_HandlesEachMessageInAScopeOfItsOwn()
    {
        var dispatcher = Dispatcher();

        await dispatcher.DispatchAsync(Message("t-1", Guid.Parse("0f6a3a52-6b0e-4d0b-9d7a-6e1f4c6d2b11")), CancellationToken.None);
        await dispatcher.DispatchAsync(Message("t-2", Guid.Parse("0f6a3a52-6b0e-4d0b-9d7a-6e1f4c6d2b12")), CancellationToken.None);

        _database.Commits.Count.ShouldBe(2);
        _database.Commits[0].ShouldNotBeSameAs(_database.Commits[1]);
        _script.Instances.Count.ShouldBe(2);
        _script.Instances[0].ShouldNotBeSameAs(_script.Instances[1]);
    }

    [Fact]
    public async Task Dispatch_RunsTheHandlerAndRecordsTheMessageInOneCommit()
    {
        await Dispatcher().DispatchAsync(Message("t-1"), CancellationToken.None);

        _database.Commits.ShouldHaveSingleItem();
        _database.Changes.ShouldBe(["deleted t-1"]);
        _database.Inbox.ShouldBe([(MessageId, HandlerName)]);
    }

    [Fact]
    public async Task Dispatch_AMessageAlreadyRecorded_SkipsTheHandlerAndAcknowledges()
    {
        _database.Inbox.Add((MessageId, HandlerName));

        var disposition = await Dispatcher().ConsumeAsync(Message(), CancellationToken.None);

        disposition.ShouldBe(Disposition.Acknowledge);
        _script.Instances.ShouldBeEmpty();
        _database.Changes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Dispatch_WhenTheHandlerThrows_CommitsNothing()
    {
        _script.Throw = new InvalidOperationException("boom");

        await Should.ThrowAsync<InvalidOperationException>(
            () => Dispatcher().DispatchAsync(Message(), CancellationToken.None));

        _database.Commits.ShouldBeEmpty();
        _database.Changes.ShouldBeEmpty();
        _database.Inbox.ShouldBeEmpty();
    }

    // A message has no caller to authorize: the gate is never asked, and no caller identity is
    // registered for the handler to need.
    [Fact]
    public async Task Dispatch_DoesNotGoThroughTheAuthorizationGate()
    {
        await Dispatcher().DispatchAsync(Message(), CancellationToken.None);

        _database.Changes.ShouldBe(["deleted t-1"]);
        _authorizer.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Consume_AfterTheConfiguredAttempts_DeadLettersTheMessage()
    {
        _options.Retry.Attempts = 3;
        _script.Throw = new InvalidOperationException("boom");

        var disposition = await Dispatcher().ConsumeAsync(
            Message(headers: Deaths((Queue, "rejected", 3), (Queue + ".retry", "expired", 3))),
            CancellationToken.None);

        disposition.ShouldBe(Disposition.DeadLetter);
    }

    [Fact]
    public async Task Consume_WhenTheHandlerThrows_SendsTheMessageToTheRetryQueue()
    {
        _script.Throw = new InvalidOperationException("boom");

        var disposition = await Dispatcher().ConsumeAsync(Message(), CancellationToken.None);

        disposition.ShouldBe(Disposition.Retry);
        _database.Commits.ShouldBeEmpty();
    }

    // Only the consumer queue's rejections are retries: the retry queue's expiries and another
    // queue's history do not count.
    [Fact]
    public async Task Consume_CountsTheAttemptFromTheXDeathHeader()
    {
        _options.Retry.Attempts = 3;
        _script.Throw = new InvalidOperationException("boom");
        var dispatcher = Dispatcher();

        var belowTheLimit = await dispatcher.ConsumeAsync(
            Message(headers: Deaths((Queue + ".retry", "expired", 9), ("other", "rejected", 9), (Queue, "rejected", 2))),
            CancellationToken.None);
        var atTheLimit = await dispatcher.ConsumeAsync(
            Message(headers: Deaths((Queue, "rejected", 3))),
            CancellationToken.None);

        belowTheLimit.ShouldBe(Disposition.Retry);
        atTheLimit.ShouldBe(Disposition.DeadLetter);
    }
}
