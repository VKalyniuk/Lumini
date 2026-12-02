using Kmg.Lumini.Platform.Web.Auth;

namespace Kmg.Lumini.Platform.Web.UnitTests.Auth;

/// <summary>Stands in for <c>localStorage</c>.</summary>
internal sealed class InMemorySessionTokenStore(string? token = null) : ISessionTokenStore
{
    public string? Token { get; private set; } = token;

    public string? Get() => Token;

    public void Set(string token) => Token = token;

    public void Remove() => Token = null;
}
