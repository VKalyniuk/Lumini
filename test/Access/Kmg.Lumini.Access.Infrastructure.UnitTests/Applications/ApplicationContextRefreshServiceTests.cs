using Kmg.Lumini.Access.Application.Applications.Contexts;
using Kmg.Lumini.Access.Infrastructure.Applications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Applications;

// The refresh is what puts an application's context back after a restarted cache or a lost
// after-commit write (spec Q-058, R4); the loop must run it at once, every minute, and past a failure.
public sealed class ApplicationContextRefreshServiceTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private sealed class CountingRefresh(Func<int, Task>? onRun = null) : IApplicationContextRefresh
    {
        private int _runs;
        private TaskCompletionSource _next = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Runs => Volatile.Read(ref _runs);

        public Task NextRun => Volatile.Read(ref _next).Task;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var run = Interlocked.Increment(ref _runs);
            var signal = Interlocked.Exchange(ref _next, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            try
            {
                if (onRun is not null)
                {
                    await onRun(run);
                }
            }
            finally
            {
                signal.SetResult();
            }
        }
    }

    private static ApplicationContextRefreshService Service(IApplicationContextRefresh refresh, TimeProvider time)
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => refresh);

        return new ApplicationContextRefreshService(
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            time,
            NullLogger<ApplicationContextRefreshService>.Instance);
    }

    [Fact]
    public async Task ExecuteAsync_Started_RunsRefreshBeforeFirstTick()
    {
        var refresh = new CountingRefresh();
        var firstRun = refresh.NextRun;
        using var service = Service(refresh, new FakeTimeProvider());

        await service.StartAsync(CancellationToken.None);
        await firstRun.WaitAsync(Wait);
        await service.StopAsync(CancellationToken.None);

        refresh.Runs.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsync_OneMinuteLater_RunsRefreshAgain()
    {
        var time = new FakeTimeProvider();
        var refresh = new CountingRefresh();
        var firstRun = refresh.NextRun;
        using var service = Service(refresh, time);

        await service.StartAsync(CancellationToken.None);
        await firstRun.WaitAsync(Wait);
        var secondRun = refresh.NextRun;

        await AdvanceUntil(time, ApplicationContextRefreshService.Interval, secondRun);
        await service.StopAsync(CancellationToken.None);

        refresh.Runs.ShouldBe(2);
    }

    [Fact]
    public async Task ExecuteAsync_RunThrows_RunsAgainNextTick()
    {
        var time = new FakeTimeProvider();
        var refresh = new CountingRefresh(run => run == 1
            ? Task.FromException(new InvalidOperationException("cache away"))
            : Task.CompletedTask);
        var firstRun = refresh.NextRun;
        using var service = Service(refresh, time);

        await service.StartAsync(CancellationToken.None);
        await firstRun.WaitAsync(Wait);
        var secondRun = refresh.NextRun;

        await AdvanceUntil(time, ApplicationContextRefreshService.Interval, secondRun);
        await service.StopAsync(CancellationToken.None);

        refresh.Runs.ShouldBe(2);
    }

    // The loop registers its delay only after the run returns, so the clock is advanced until the
    // next run shows up rather than once.
    private static async Task AdvanceUntil(FakeTimeProvider time, TimeSpan interval, Task run)
    {
        var deadline = DateTime.UtcNow + Wait;
        while (!run.IsCompleted && DateTime.UtcNow < deadline)
        {
            time.Advance(interval);
            await Task.WhenAny(run, Task.Delay(20));
        }

        await run.WaitAsync(Wait);
    }
}
