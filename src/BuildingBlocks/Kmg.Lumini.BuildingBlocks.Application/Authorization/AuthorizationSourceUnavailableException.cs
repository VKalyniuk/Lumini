namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// The service that owns the authorization data could not answer a cache miss: unreachable,
/// failing, or refusing the token it was handed.
/// </summary>
/// <remarks>
/// A platform failure, not a refusal, so no status is mapped for it and the caller gets a 500.
/// Read as a 401 or a 403, a misconfigured audience would look like a working fail-closed
/// system - nobody would be let in, and nobody would be told why. The message names what the
/// owner answered, for the log.
/// </remarks>
public sealed class AuthorizationSourceUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
