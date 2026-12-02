using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using NSubstitute;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Components;

// The JS side of Dialog for DialogInteropState: every import is answered by a reply the test
// completes when it chooses, and every call on a module or session lands in one shared log, so a
// test reads the order of JS operations across handles.
internal sealed class FakeDialogInterop
{
    private readonly Queue<TaskCompletionSource<IJSInProcessObjectReference>> replies = new();

    public FakeDialogInterop()
    {
        Runtime = Substitute.For<IJSRuntime>();
        Runtime.InvokeAsync<IJSInProcessObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ =>
            {
                var reply = new TaskCompletionSource<IJSInProcessObjectReference>();
                replies.Enqueue(reply);
                Imports++;
                return new ValueTask<IJSInProcessObjectReference>(reply.Task);
            });
    }

    public IJSRuntime Runtime { get; }

    public int Imports { get; private set; }

    public List<string> Log { get; } = [];

    public List<FakeHandle> Modules { get; } = [];

    public List<FakeHandle> Sessions { get; } = [];

    // Answers the oldest pending import with a fresh module and returns it.
    public FakeHandle CompleteImport()
    {
        var module = new FakeHandle("module", this);
        Modules.Add(module);
        replies.Dequeue().SetResult(module);
        return module;
    }

    public static ElementReference Panel(string id) => new(id);

    internal FakeHandle NewSession()
    {
        var session = new FakeHandle($"session{Sessions.Count + 1}", this);
        Sessions.Add(session);
        return session;
    }
}

// One JS object reference: a module (whose begin returns a new session) or a session.
internal sealed class FakeHandle(string name, FakeDialogInterop owner) : IJSInProcessObjectReference
{
    public Exception? ThrowOnEnd { get; set; }

    public Exception? ThrowOnDispose { get; set; }

    public int Disposals { get; private set; }

    public TValue Invoke<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] TValue>(
        string identifier, params object?[]? args)
    {
        var argument = args is [ElementReference panel] ? $"({panel.Id})" : string.Empty;
        owner.Log.Add($"{name}.{identifier}{argument}");

        if (identifier == "end" && ThrowOnEnd is not null)
        {
            throw ThrowOnEnd;
        }

        return identifier == "begin" ? (TValue)(object)owner.NewSession() : default!;
    }

    public void Dispose() => Release();

    public ValueTask DisposeAsync()
    {
        Release();
        return ValueTask.CompletedTask;
    }

    private void Release()
    {
        owner.Log.Add($"{name}.dispose");
        Disposals++;

        if (ThrowOnDispose is not null)
        {
            throw ThrowOnDispose;
        }
    }

    public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] TValue>(
        string identifier, object?[]? args) => throw new NotSupportedException();

    public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] TValue>(
        string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
}
