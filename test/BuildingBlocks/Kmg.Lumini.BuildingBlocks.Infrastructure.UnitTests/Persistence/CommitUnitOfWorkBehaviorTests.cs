using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Persistence;

// The commit is where a lost optimistic-concurrency race becomes visible, and the only
// place every command passes through. Untranslated, the race reaches the response decorator
// as an EF exception and is reported as an opaque 500 rather than a 409 the caller can retry.
public sealed class CommitUnitOfWorkBehaviorTests
{
    private sealed class TestCommand : ICommand;

    // A context whose commit fails the way the database would have made it fail. No
    // provider is configured, and none is needed: SaveChangesAsync never reaches one.
    private sealed class FailingWriteDbContext(Exception failure)
        : WriteDbContext(new DbContextOptionsBuilder().Options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw failure;
    }

    // A context whose commit succeeds, noting when it ran so a test can tell whether the cache
    // was touched before or after it.
    private sealed class RecordingWriteDbContext(List<string> log)
        : WriteDbContext(new DbContextOptionsBuilder().Options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            log.Add("commit");
            return Task.FromResult(0);
        }
    }

    // The logger the behavior writes through, kept so a test can read what was logged.
    private sealed class RecordingLogger : ILogger<CommitUnitOfWorkBehavior<TestCommand, MediatR.Unit>>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }

    private static CommitUnitOfWorkBehavior<TestCommand, MediatR.Unit> Behavior(
        WriteDbContext context,
        CacheInvalidationQueue? queue = null,
        ICacheService? cache = null,
        RecordingLogger? logger = null) =>
        new(context, queue ?? new CacheInvalidationQueue(), cache ?? Substitute.For<ICacheService>(), logger ?? new RecordingLogger());

    private static Task Commit(Exception failure) =>
        Behavior(new FailingWriteDbContext(failure))
            .Handle(new TestCommand(), _ => Task.FromResult(MediatR.Unit.Value), CancellationToken.None);

    // The handler runs; while the commit saves, its domain-event handlers queue the keys the
    // change makes stale. Modelled here by queueing them inside the handler.
    private static Task<MediatR.Unit> Run(
        CommitUnitOfWorkBehavior<TestCommand, MediatR.Unit> behavior,
        CacheInvalidationQueue queue,
        params string[] keys) =>
        behavior.Handle(
            new TestCommand(),
            _ =>
            {
                foreach (var key in keys)
                {
                    queue.Remove(key);
                }

                return Task.FromResult(MediatR.Unit.Value);
            },
            CancellationToken.None);

    [Fact]
    public async Task Handle_WhenTheCommitSucceeds_RemovesTheQueuedKeysAfterSaving()
    {
        var log = new List<string>();
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                log.Add($"remove {call.Arg<string>()}");
                return Task.CompletedTask;
            });

        await Run(Behavior(new RecordingWriteDbContext(log), queue, cache), queue, "a", "b");

        log.ShouldBe(["commit", "remove a", "remove b"]);
    }

    [Fact]
    public async Task Handle_WhenTheCommitThrows_RemovesNothing()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        var behavior = Behavior(new FailingWriteDbContext(new DbUpdateConcurrencyException("lost")), queue, cache);

        await Should.ThrowAsync<ConcurrencyConflictException>(() => Run(behavior, queue, "a"));

        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        queue.TakeAll().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenAReplaceIsQueued_SetsItAfterSavingWithNoneToken()
    {
        var log = new List<string>();
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        cache.SetAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                log.Add($"set {call.ArgAt<string>(0)}");
                return Task.CompletedTask;
            });
        using var cancellation = new CancellationTokenSource();

        await Behavior(new RecordingWriteDbContext(log), queue, cache).Handle(
            new TestCommand(),
            _ =>
            {
                queue.Replace("a", "value", null);
                cancellation.Cancel();
                return Task.FromResult(MediatR.Unit.Value);
            },
            cancellation.Token);

        log.ShouldBe(["commit", "set a"]);
        await cache.Received(1).SetAsync("a", "value", null, CancellationToken.None);
    }

    [Fact]
    public async Task Handle_WhenTheCommitThrows_SetsNothing()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        var behavior = Behavior(new FailingWriteDbContext(new DbUpdateConcurrencyException("lost")), queue, cache);

        await Should.ThrowAsync<ConcurrencyConflictException>(() => behavior.Handle(
            new TestCommand(),
            _ =>
            {
                queue.Replace("a", "value", null);
                return Task.FromResult(MediatR.Unit.Value);
            },
            CancellationToken.None));

        await cache.DidNotReceiveWithAnyArgs().SetAsync<string>(default!, default!, default, default);
        queue.TakeAll().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenASetThrowsAfterTheCommit_LogsAndReturnsTheResponse()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        cache.SetAsync("a", Arg.Any<string>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("down")));
        var logger = new RecordingLogger();

        var response = await Behavior(new RecordingWriteDbContext([]), queue, cache, logger).Handle(
            new TestCommand(),
            _ =>
            {
                queue.Replace("a", "value", null);
                return Task.FromResult(MediatR.Unit.Value);
            },
            CancellationToken.None);

        response.ShouldBe(MediatR.Unit.Value);
        var logged = logger.Entries.ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Message.ShouldContain("a");
    }

    [Fact]
    public async Task Handle_WithNothingQueued_RemovesNothing()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();

        await Run(Behavior(new RecordingWriteDbContext([]), queue, cache), queue);

        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenARemovalThrowsAfterTheCommit_LogsAndReturnsTheResponse()
    {
        // The change is stored. Failing now would report a failure that did not happen and
        // invite a retry of a command that succeeded.
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        cache.RemoveAsync("a", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("gone")));
        var logger = new RecordingLogger();

        var response = await Run(Behavior(new RecordingWriteDbContext([]), queue, cache, logger), queue, "a");

        response.ShouldBe(MediatR.Unit.Value);
        var logged = logger.Entries.ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Message.ShouldContain("a");
    }

    [Fact]
    public async Task Handle_WhenOneRemovalThrows_StillRemovesTheOtherQueuedKeys()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        cache.RemoveAsync("a", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("gone")));

        await Run(Behavior(new RecordingWriteDbContext([]), queue, cache), queue, "a", "b");

        await cache.Received(1).RemoveAsync("b", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheRequestIsCancelledAfterTheCommit_StillRemovesTheQueuedKeys()
    {
        // The caller went away after the commit. The removal must not inherit that.
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        using var cancellation = new CancellationTokenSource();

        await Behavior(new RecordingWriteDbContext([]), queue, cache).Handle(
            new TestCommand(),
            _ =>
            {
                queue.Remove("a");
                cancellation.Cancel();
                return Task.FromResult(MediatR.Unit.Value);
            },
            cancellation.Token);

        await cache.Received(1).RemoveAsync("a", CancellationToken.None);
    }

    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitLosesARace_ThrowsConcurrencyConflict()
    {
        var race = new DbUpdateConcurrencyException("The database operation was expected to affect 1 row(s).");

        var thrown = await Should.ThrowAsync<ConcurrencyConflictException>(() => Commit(race));

        thrown.Message.ShouldBe(ConcurrencyConflictException.DefaultMessage);
        thrown.InnerException.ShouldBeSameAs(race);
    }

    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitViolatesAForeignKey_ThrowsConcurrencyConflict()
    {
        var failure = new DbUpdateException(
            "An error occurred while saving the entity changes.",
            Postgres(PostgresErrorCodes.ForeignKeyViolation));

        var thrown = await Should.ThrowAsync<ConcurrencyConflictException>(() => Commit(failure));

        thrown.Message.ShouldBe(ConcurrencyConflictException.DefaultMessage);
        thrown.InnerException.ShouldBeSameAs(failure);
    }

    // Two writers storing the same key: the second lost a race, like a stale token (spec 028).
    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_ThrowsConcurrencyConflict()
    {
        var failure = UniqueViolation();

        var thrown = await Should.ThrowAsync<ConcurrencyConflictException>(() => Commit(failure));

        thrown.InnerException.ShouldBeSameAs(failure);
        thrown.Message.ShouldBe(ConcurrencyConflictException.DefaultMessage);
    }

    // A handler that forgot its check fails the same way, so the translation is logged.
    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LogsTheConstraintAtWarning()
    {
        var logger = new RecordingLogger();

        await Should.ThrowAsync<ConcurrencyConflictException>(() =>
            Behavior(new FailingWriteDbContext(UniqueViolation()), logger: logger)
                .Handle(new TestCommand(), _ => Task.FromResult(MediatR.Unit.Value), CancellationToken.None));

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldContain("ix_email_templates_organization_id_kind");
        entry.Message.ShouldContain("email_templates");
    }

    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_RemovesNothing()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();

        await Should.ThrowAsync<ConcurrencyConflictException>(() =>
            Run(Behavior(new FailingWriteDbContext(UniqueViolation()), queue, cache), queue, "stale"));

        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    // Not a race: a check violation is a bug or bad data, and stays the 500 it always was.
    [Fact]
    public async Task CommitUnitOfWorkBehavior_WhenTheCommitViolatesACheckConstraint_LetsTheExceptionThrough()
    {
        var failure = new DbUpdateException(
            "An error occurred while saving the entity changes.",
            Postgres(PostgresErrorCodes.CheckViolation));

        var thrown = await Should.ThrowAsync<DbUpdateException>(() => Commit(failure));

        thrown.ShouldBeSameAs(failure);
    }

    private static DbUpdateException UniqueViolation() =>
        new(
            "An error occurred while saving the entity changes.",
            new PostgresException(
                "duplicate key value violates unique constraint",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.UniqueViolation,
                tableName: "email_templates",
                constraintName: "ix_email_templates_organization_id_kind"));

    private static PostgresException Postgres(string sqlState) =>
        new("violates a constraint", "ERROR", "ERROR", sqlState);
}
