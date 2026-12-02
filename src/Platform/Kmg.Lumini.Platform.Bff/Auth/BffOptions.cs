namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>Which application this BFF serves.</summary>
/// <remarks>
/// From configuration, never from the request: a browser that could name its own application
/// would pick one. Every application gets its own BFF and its own sign-in form; exactly one
/// exists today, the Platform's.
/// </remarks>
internal sealed class BffOptions
{
    public const string Section = "Bff";

    public Guid ApplicationId { get; set; }

    /// <summary>
    /// Refuses to compose a BFF that does not know which application it serves.
    /// </summary>
    /// <remarks>
    /// Configuration only, and no I/O: whether the id names an application the Access
    /// service actually has is a question this BFF has no caller to ask with, and asking it
    /// anonymously reports every refusal as a wrong id. See spec 003 - nothing validates the
    /// id until the BFF has a service identity of its own.
    /// </remarks>
    public void EnsureConfigured()
    {
        if (ApplicationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No {Section}:ApplicationId is configured, so this BFF does not know which "
                + "application it serves.");
        }
    }
}
