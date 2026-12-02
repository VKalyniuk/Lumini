namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// Reads the token from a one-time link - an invitation or a password reset. It travels in the
/// fragment, which a browser never sends to a server, so only the page ever sees it - and posts
/// it in a body.
/// </summary>
public static class InvitationToken
{
    /// <summary>The fragment of <paramref name="uri"/>, or <c>null</c> when there is none.</summary>
    public static string? FromUri(string uri)
    {
        var hash = uri.IndexOf('#');
        if (hash < 0)
        {
            return null;
        }

        var token = uri[(hash + 1)..].Trim();

        return token.Length == 0 ? null : token;
    }
}
