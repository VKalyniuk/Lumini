using Microsoft.JSInterop;

namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>
/// Keeps the session token in <c>localStorage</c>, under one key.
/// </summary>
/// <remarks>
/// Read on every call rather than cached, so every tab of this origin sees the same token: a
/// sign-out in one stops the others sending it on their next request. Synchronous, because
/// WebAssembly runs in the page and <c>localStorage</c> is synchronous there - which is also
/// what lets a delegating handler read it without awaiting script.
/// </remarks>
public sealed class LocalStorageSessionTokenStore(IJSRuntime js) : ISessionTokenStore
{
    public const string Key = "lumini.leadgen.session";

    private readonly IJSInProcessRuntime runtime = (IJSInProcessRuntime)js;

    public string? Get()
    {
        try
        {
            return runtime.Invoke<string?>("localStorage.getItem", Key);
        }
        catch (JSException)
        {
            // Storage blocked by the browser: nothing can be held, so nobody is signed in here.
            return null;
        }
    }

    public void Set(string token) => runtime.InvokeVoid("localStorage.setItem", Key, token);

    public void Remove() => runtime.InvokeVoid("localStorage.removeItem", Key);
}
