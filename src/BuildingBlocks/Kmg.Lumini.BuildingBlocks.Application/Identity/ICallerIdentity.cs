namespace Kmg.Lumini.BuildingBlocks.Application.Identity;

/// <summary>
/// Reads who is making the current request. This is the Application-side port for the
/// caller's identity: handlers ask it instead of reaching for <c>HttpContext</c>, which
/// they cannot do anyway — <c>Api → Application → Domain</c> means this layer knows nothing
/// about HTTP. The implementation lives in the Api layer, mirroring
/// <c>IDataBinder</c>/<c>HttpDataBinder</c>.
/// </summary>
/// <remarks>
/// It lives in BuildingBlocks rather than in one service because every service that
/// enforces permissions needs the same thing.
/// </remarks>
public interface ICallerIdentity
{
    /// <summary>
    /// The current caller, or <see langword="null"/> when the request carries no usable
    /// identity.
    /// </summary>
    /// <remarks>
    /// Absent is a real answer, not a failure to look: an unauthenticated request that
    /// reached a handler has no caller, and a caller that cannot be identified must be
    /// refused. There is deliberately no empty or anonymous <see cref="Caller"/> to fall
    /// back to, because a default value is how "we do not know who this is" quietly turns
    /// into "this is somebody".
    /// </remarks>
    Caller? Current { get; }

    /// <summary>
    /// The service calling on its own behalf, or <see langword="null"/> when the request comes
    /// from no service - from a person, or from nobody.
    /// </summary>
    /// <remarks>
    /// Never set together with <see cref="Current"/>: a token that names both a person and a
    /// service is neither, because a caller that is both at once is a forgery or a bug.
    /// </remarks>
    ServiceCaller? Service { get; }
}
