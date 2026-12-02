using System.Threading.Channels;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class MessagingHostTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // A broker that answers each attempt with the next scripted outcome, and reports each attempt.
    private sealed class FakeConnector(params Func<IBrokerConnection>[] outcomes) : IBrokerConnector
    {
        private int _attempts;

        public Channel<int> Attempts { get; } = Channel.CreateUnbounded<int>();

        public Task<IBrokerConnection> ConnectAsync(CancellationToken cancellationToken)
        {
            var attempt = _attempts++;
            Attempts.Writer.TryWrite(attempt + 1);

            return Task.FromResult(outcomes[Math.Min(attempt, outcomes.Length - 1)]());
        }
    }

    private sealed class FakeConnection : IBrokerConnection
    {
        public TaskCompletionSource Lost { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Closed => Lost.Task;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    // Each wait the host asks for, held until the test releases it.
    private sealed class Waits
    {
        public Channel<(TimeSpan Delay, TaskCompletionSource Release)> Requested { get; } =
            Channel.CreateUnbounded<(TimeSpan, TaskCompletionSource)>();

        public Task Delay(TimeSpan delay, CancellationToken cancellationToken)
        {
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            cancellationToken.Register(() => release.TrySetCanceled(cancellationToken));
            Requested.Writer.TryWrite((delay, release));
            return release.Task;
        }
    }

    private static async Task<T> Next<T>(Channel<T> channel)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        return await channel.Reader.ReadAsync(timeout.Token);
    }

    [Fact]
    public async Task Start_WithTheBrokerUnreachable_DoesNotFailTheHost()
    {
        var connector = new FakeConnector(() => throw new InvalidOperationException("Connection refused."));
        var waits = new Waits();
        var options = new MessagingOptions();
        using var host = new MessagingHost(connector, options, NullLogger<MessagingHost>.Instance, waits.Delay);

        await host.StartAsync(CancellationToken.None);

        (await Next(connector.Attempts)).ShouldBe(1);
        (await Next(waits.Requested)).Delay.ShouldBe(options.Reconnect.Delay);
        host.ExecuteTask.ShouldNotBeNull().IsFaulted.ShouldBeFalse();

        await host.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Run_AfterALostConnection_ReconnectsAfterTheConfiguredDelay()
    {
        var first = new FakeConnection();
        var second = new FakeConnection();
        var connections = new Queue<FakeConnection>([first, second]);
        var connector = new FakeConnector(() => connections.Dequeue());
        var waits = new Waits();
        var options = new MessagingOptions();
        options.Reconnect.Delay = TimeSpan.FromSeconds(12);
        using var host = new MessagingHost(connector, options, NullLogger<MessagingHost>.Instance, waits.Delay);

        await host.StartAsync(CancellationToken.None);
        (await Next(connector.Attempts)).ShouldBe(1);

        first.Lost.SetResult();
        var wait = await Next(waits.Requested);

        wait.Delay.ShouldBe(TimeSpan.FromSeconds(12));
        connector.Attempts.Reader.TryRead(out _).ShouldBeFalse();

        wait.Release.SetResult();
        (await Next(connector.Attempts)).ShouldBe(2);

        await host.StopAsync(CancellationToken.None);
    }
}
