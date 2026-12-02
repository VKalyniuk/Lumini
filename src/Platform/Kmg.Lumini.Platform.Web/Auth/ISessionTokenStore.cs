namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// Where this browser keeps the session token the BFF issued at sign-in.
/// </summary>
/// <remarks>
/// An interface so that the rules about when a token is kept or forgotten can be tested
/// without a JavaScript runtime. Implementations keep no copy in memory: the delegating
/// handler is resolved by <c>IHttpClientFactory</c> in a scope of its own, and a copy held
/// there would disagree with the one <see cref="AuthState"/> just wrote.
/// </remarks>
public interface ISessionTokenStore
{
    /// <summary>The token held, or <see langword="null"/> when nobody is signed in here.</summary>
    string? Get();

    void Set(string token);

    void Remove();
}
